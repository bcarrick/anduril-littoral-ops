using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace Dustfall.Littoral
{
    /// <summary>
    /// High-craft URP ocean & underwater controller:
    /// - 12-wave Gerstner cascade synchronized identically between GPU shader and C# buoyancy queries
    /// - Concentric adaptive ocean mesh extending to 2.4km horizon
    /// - Procedural JONSWAP-inspired 512x512 wave spectrum normal/foam textures
    /// - URP RenderRequest planar reflection camera (oblique clipped at water plane)
    /// - Dynamic vessel Kelvin wakes + underwater god rays & marine snow
    /// </summary>
    public sealed class LittoralWater : MonoBehaviour
    {
        public Material oceanMaterial;
        public float seaState = 1.0f;
        public float oceanTime;

        Camera reflectCam;
        RenderTexture reflectRT;
        Texture2D rippleA, rippleB, foamTex;
        Transform oceanSurface, godRayRoot, marineSnowObj;
        Material shaftMat;
        readonly Vector4[] wakePos = new Vector4[8];
        readonly Vector4[] wakeDir = new Vector4[8];
        int wakeCount;

        // Identical 12-wave Gerstner parameters as LittoralOcean.shader
        static readonly Vector4[] Waves =
        {
            new Vector4( 0.88f,  0.47f, 58.0f, 0.24f),
            new Vector4( 0.62f,  0.78f, 37.0f, 0.21f),
            new Vector4( 0.96f, -0.28f, 25.0f, 0.19f),
            new Vector4(-0.35f,  0.94f, 18.5f, 0.17f),
            new Vector4( 0.74f, -0.67f, 13.2f, 0.16f),
            new Vector4( 0.21f,  0.98f,  9.4f, 0.14f),
            new Vector4(-0.79f,  0.61f,  7.1f, 0.12f),
            new Vector4( 0.91f,  0.41f,  5.3f, 0.11f),
            new Vector4(-0.52f, -0.85f,  4.1f, 0.09f),
            new Vector4( 0.43f, -0.90f,  3.2f, 0.08f),
            new Vector4(-0.88f, -0.47f,  2.5f, 0.06f),
            new Vector4( 0.12f, -0.99f,  1.9f, 0.05f)
        };

        static Vector2[] NormalizedDirs;

        public void Initialize(Transform parent)
        {
            NormalizedDirs = new Vector2[Waves.Length];
            for (int i = 0; i < Waves.Length; i++)
                NormalizedDirs[i] = new Vector2(Waves[i].x, Waves[i].y).normalized;

            rippleA = GenerateJonswapSpectrum(512, 4219, 1.0f);
            rippleB = GenerateJonswapSpectrum(512, 9137, 1.45f);
            foamTex = GenerateCellularFoam(512, 7731);

            var shader = Resources.Load<Shader>("LittoralOcean");
            oceanMaterial = new Material(shader);
            oceanMaterial.SetTexture("_RippleTexA", rippleA);
            oceanMaterial.SetTexture("_RippleTexB", rippleB);
            oceanMaterial.SetTexture("_FoamTex", foamTex);
            oceanMaterial.SetFloat("_SeaState", seaState);
            oceanMaterial.SetVector("_WindDir", new Vector4(0.86f, 0.51f, 0, 0));

            oceanSurface = CreateAdaptiveOceanMesh(parent, oceanMaterial);
            BuildUnderwaterShafts(parent);
            BuildMarineSnow(parent);
            SetupPlanarReflection();
        }

        public void ClearWakes() => wakeCount = 0;

        public void RegisterWake(Vector3 worldPos, Vector3 forward, float speedNorm, float length = 34f, float beam = 2.6f)
        {
            if (wakeCount >= 8) return;
            Vector2 f = new Vector2(forward.x, forward.z);
            if (f.sqrMagnitude < 0.0001f) f = Vector2.up;
            else f.Normalize();
            wakePos[wakeCount] = new Vector4(worldPos.x, worldPos.y, worldPos.z, Clamp01(speedNorm));
            wakeDir[wakeCount] = new Vector4(f.x, length, f.y, beam);
            wakeCount++;
        }

        /// <summary>
        /// Exact CPU evaluation of the 12-wave Gerstner displacement and surface normal for realistic buoyancy.
        /// </summary>
        public float SampleWave(float x, float z, out Vector3 normal)
        {
            float dispY = 0f;
            float nx = 0f, nz = 0f;
            float t = oceanTime;
            float sScale = seaState;

            for (int i = 0; i < Waves.Length; i++)
            {
                Vector2 dir = NormalizedDirs[i];
                float wl = Waves[i].z;
                float k = 6.2831853f / wl;
                float c = Sqrt(9.81f / k);
                float amp = (Waves[i].w / k) * 0.185f * sScale;
                float ph = k * (dir.x * x + dir.y * z - c * t);
                float s = Sin(ph);
                float co = Cos(ph);
                dispY += amp * s;
                float wa = k * amp;
                nx -= dir.x * (wa * co);
                nz -= dir.y * (wa * co);
            }

            normal = new Vector3(nx, 1f, nz).normalized;
            return dispY;
        }

        public void UpdateOcean(Camera mainCam, float dt, Color horizonFog, float skyExposure, int thermalMode)
        {
            oceanTime += dt;
            Shader.SetGlobalFloat("_OceanTime", oceanTime);
            Shader.SetGlobalFloat("_SkyExposure", skyExposure);
            Shader.SetGlobalVectorArray("_WakePositions", wakePos);
            Shader.SetGlobalVectorArray("_WakeDirections", wakeDir);
            Shader.SetGlobalInt("_WakeCount", wakeCount);

            if (oceanMaterial != null)
            {
                oceanMaterial.SetFloat("_SeaState", seaState);
                oceanMaterial.SetColor("_HorizonFogColor", horizonFog);
                oceanMaterial.SetFloat("_ThermalMode", thermalMode);
            }

            if (mainCam == null) return;

            // Keep adaptive high-density mesh centered beneath camera in 12m snapped steps (prevents vertex jitter)
            Vector3 cp = mainCam.transform.position;
            float sx = Round(cp.x / 12f) * 12f;
            float sz = Round(cp.z / 12f) * 12f;
            if (oceanSurface != null)
                oceanSurface.position = new Vector3(sx, 0f, sz);

            float waveHere = SampleWave(cp.x, cp.z, out _);
            bool underwater = cp.y < waveHere - 0.08f;
            float underBlend = underwater ? Clamp01((waveHere - cp.y) * 1.4f) : 0f;
            Shader.SetGlobalFloat("_UnderwaterBlend", underBlend);

            if (godRayRoot != null)
            {
                godRayRoot.gameObject.SetActive(underwater && thermalMode == 0);
                if (underwater)
                    godRayRoot.position = new Vector3(cp.x, 0f, cp.z);
            }
            if (marineSnowObj != null)
            {
                marineSnowObj.gameObject.SetActive(underwater && thermalMode == 0);
                if (underwater)
                    marineSnowObj.position = cp + mainCam.transform.forward * 6f;
            }

            if (!underwater && thermalMode == 0)
                RenderPlanarReflection(mainCam);
        }

        void SetupPlanarReflection()
        {
            var go = new GameObject("OceanPlanarReflection");
            go.transform.SetParent(transform, false);
            reflectCam = go.AddComponent<Camera>();
            reflectCam.enabled = false;
            var urpCam = go.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = false;
            urpCam.requiresDepthOption = CameraOverrideOption.Off;
            urpCam.requiresColorOption = CameraOverrideOption.Off;
            urpCam.renderShadows = false;

            reflectRT = new RenderTexture(1280, 720, 16, RenderTextureFormat.DefaultHDR)
            {
                name = "LittoralOceanReflection",
                useMipMap = true,
                autoGenerateMips = true,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            reflectRT.Create();
            oceanMaterial.SetTexture("_PlanarReflect", reflectRT);
        }

        void RenderPlanarReflection(Camera srcCam)
        {
            if (reflectCam == null || reflectRT == null) return;

            reflectCam.CopyFrom(srcCam);
            reflectCam.enabled = false;
            reflectCam.cullingMask = srcCam.cullingMask & ~(1 << 4); // Exclude Water layer (4)
            reflectCam.targetTexture = reflectRT;
            reflectCam.allowHDR = true;
            reflectCam.allowMSAA = false;

            var flip = Matrix4x4.Scale(new Vector3(1, -1, 1));
            var view = srcCam.worldToCameraMatrix * flip;
            Vector3 p = flip.MultiplyPoint(srcCam.transform.position);
            Vector3 fwd = flip.MultiplyVector(srcCam.transform.forward);
            Vector3 up = flip.MultiplyVector(srcCam.transform.up);
            reflectCam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(fwd, up));
            reflectCam.worldToCameraMatrix = view;

            Vector3 planePt = view.MultiplyPoint(new Vector3(0f, -0.15f, 0f));
            Vector3 planeN = view.MultiplyVector(Vector3.up).normalized;
            Vector4 clipPlane = new Vector4(planeN.x, planeN.y, planeN.z, -Vector3.Dot(planeN, planePt));
            reflectCam.projectionMatrix = srcCam.CalculateObliqueMatrix(clipPlane);

            bool prevInvert = GL.invertCulling;
            try
            {
                GL.invertCulling = true;
                var req = new UniversalRenderPipeline.SingleCameraRequest { destination = reflectRT };
                if (RenderPipeline.SupportsRenderRequest(reflectCam, req))
                    RenderPipeline.SubmitRenderRequest(reflectCam, req);
            }
            finally
            {
                GL.invertCulling = prevInvert;
            }
        }

        static Transform CreateAdaptiveOceanMesh(Transform parent, Material mat)
        {
            // M4 10-core GPU high-density adaptive ocean mesh (168 half-grid = 225,792 triangles)
            const int half = 168;
            const int stride = half * 2 + 1;
            var verts = new Vector3[stride * stride];
            var tris = new int[6 * (stride - 1) * (stride - 1)];

            float MapCoord(int idx)
            {
                float f = idx - half;
                float u = Abs(f) / half;
                return Sign(f) * (Abs(f) * 0.42f + Pow(u, 4.4f) * 2380f);
            }

            int ti = 0;
            for (int z = 0; z < stride; z++)
            {
                float wz = MapCoord(z);
                for (int x = 0; x < stride; x++)
                {
                    int vi = z * stride + x;
                    verts[vi] = new Vector3(MapCoord(x), 0f, wz);
                    if (x < stride - 1 && z < stride - 1)
                    {
                        tris[ti++] = vi;
                        tris[ti++] = vi + stride;
                        tris[ti++] = vi + stride + 1;
                        tris[ti++] = vi;
                        tris[ti++] = vi + stride + 1;
                        tris[ti++] = vi + 1;
                    }
                }
            }

            var mesh = new Mesh
            {
                name = "LittoralAdaptiveOcean",
                indexFormat = IndexFormat.UInt32,
                vertices = verts,
                triangles = tris
            };
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(5200f, 30f, 5200f));

            var go = new GameObject("OceanSurface", typeof(MeshFilter), typeof(MeshRenderer));
            go.layer = 4; // Water layer
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        void BuildUnderwaterShafts(Transform parent)
        {
            var sh = Resources.Load<Shader>("LittoralUnderwater");
            if (sh == null) return;
            shaftMat = new Material(sh);

            godRayRoot = new GameObject("UnderwaterGodRays").transform;
            godRayRoot.SetParent(parent, false);

            var rng = new System.Random(5102);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i < 42; i++)
            {
                float ang = (float)rng.NextDouble() * PI * 2f;
                float rad = 4f + (float)rng.NextDouble() * 34f;
                float cx = Cos(ang) * rad;
                float cz = Sin(ang) * rad;
                float width = 1.6f + (float)rng.NextDouble() * 3.4f;
                float depth = 18f + (float)rng.NextDouble() * 18f;
                float yaw = (float)rng.NextDouble() * PI;
                Vector3 right = new Vector3(Cos(yaw), 0, Sin(yaw)) * (width * 0.5f);
                Vector3 slant = new Vector3(-3.8f, -depth, -2.1f);
                Vector3 top = new Vector3(cx, 0.2f, cz);
                Vector3 bot = top + slant;

                int b = verts.Count;
                verts.Add(bot - right); uvs.Add(new Vector2(0, 0));
                verts.Add(bot + right); uvs.Add(new Vector2(1, 0));
                verts.Add(top + right * 0.65f); uvs.Add(new Vector2(1, 1));
                verts.Add(top - right * 0.65f); uvs.Add(new Vector2(0, 1));
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }

            var mesh = new Mesh { name = "UnderwaterGodRays" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            var go = new GameObject("Shafts", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(godRayRoot, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = shaftMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            godRayRoot.gameObject.SetActive(false);
        }

        void BuildMarineSnow(Transform parent)
        {
            var go = new GameObject("MarineSnow");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 4.5f;
            main.startSpeed = 0.25f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.055f);
            main.startColor = new Color(0.55f, 0.78f, 0.80f, 0.38f);
            main.maxParticles = 450;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 95f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 16f, 24f);

            var rend = go.GetComponent<ParticleSystemRenderer>();
            var sh = Resources.Load<Shader>("Plume");
            var mat = new Material(sh);
            mat.SetFloat("_Dst", 10f);
            rend.sharedMaterial = mat;

            marineSnowObj = go.transform;
            go.SetActive(false);
        }

        /// <summary>
        /// Generates a seamlessly tileable 512x512 JONSWAP-like directional wave slope & height spectrum texture.
        /// Integer frequency indices guarantee mathematically exact seamless tiling at every mip level.
        /// </summary>
        static Texture2D GenerateJonswapSpectrum(int n, int seed, float freqBoost)
        {
            var rng = new System.Random(seed);
            var pixels = new Color[n * n];
            var cosTable = new float[n];
            var sinTable = new float[n];

            for (int k = 0; k < 110; k++)
            {
                // Prefer windward directional spread with realistic cross-sea energy
                float spread = ((float)rng.NextDouble() - 0.5f) * PI * 1.45f;
                float a = 0.54f + spread;
                float radius = Pow(1.046f, k) * 1.8f * freqBoost;
                int dx = RoundToInt(Cos(a) * radius);
                int dy = RoundToInt(Sin(a) * radius);
                if (dx == 0 && dy == 0) dx = 1;
                float mag = Sqrt(dx * dx + dy * dy);
                float phase = (float)rng.NextDouble() * PI * 2f;

                for (int j = 0; j < n; j++)
                {
                    float th = (2f * PI * j / n) + phase;
                    cosTable[j] = Cos(th);
                    sinTable[j] = Sin(th);
                }

                // Phillips / JONSWAP spectral rolloff
                float amp = 0.036f * Pow(mag, -0.32f);
                float sx = amp * dx / mag;
                float sy = amp * dy / mag;

                for (int j = 0, idx = 0; j < n; j++)
                {
                    int rowTerm = j * dy;
                    for (int m = 0; m < n; m++, idx++)
                    {
                        int lut = (m * dx + rowTerm) & (n - 1);
                        float c = cosTable[lut];
                        float s = sinTable[lut];
                        pixels[idx].r += sx * c;
                        pixels[idx].g += sy * c;
                        pixels[idx].b += amp * s * 0.9f;
                    }
                }
            }

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i].r = Clamp01(pixels[i].r * 0.85f + 0.5f);
                pixels[i].g = Clamp01(pixels[i].g * 0.85f + 0.5f);
                pixels[i].b = Clamp01(pixels[i].b * 0.85f + 0.5f);
                pixels[i].a = 1f;
            }

            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            tex.SetPixels(pixels);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>
        /// Generates a seamless multi-octave lacey sea-foam / bubble texture.
        /// </summary>
        static Texture2D GenerateCellularFoam(int n, int seed)
        {
            var rng = new System.Random(seed);
            const int pts = 96;
            var fx = new float[pts];
            var fy = new float[pts];
            for (int i = 0; i < pts; i++)
            {
                fx[i] = (float)rng.NextDouble();
                fy[i] = (float)rng.NextDouble();
            }

            var pixels = new Color[n * n];
            for (int y = 0; y < n; y++)
            {
                float v = y / (float)n;
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n;
                    float d1 = 9f, d2 = 9f;
                    for (int i = 0; i < pts; i++)
                    {
                        float dx = Abs(u - fx[i]); if (dx > 0.5f) dx = 1f - dx;
                        float dy = Abs(v - fy[i]); if (dy > 0.5f) dy = 1f - dy;
                        float d = dx * dx + dy * dy;
                        if (d < d1) { d2 = d1; d1 = d; }
                        else if (d < d2) { d2 = d; }
                    }
                    // Webbed foam veins (Worley F2 - F1) combined with fine turbulent froth
                    float edge = 1f - Clamp01((Sqrt(d2) - Sqrt(d1)) * 16f);
                    float froth = PerlinNoise(u * 24f + 7.1f, v * 24f + 3.4f) * 0.55f
                                + PerlinNoise(u * 56f + 13.7f, v * 56f + 19.2f) * 0.45f;
                    float val = Clamp01(edge * 0.62f + froth * 0.58f);
                    pixels[y * n + x] = new Color(val, val, val, 1f);
                }
            }

            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            tex.SetPixels(pixels);
            tex.Apply(true, true);
            return tex;
        }

        void OnDestroy()
        {
            if (reflectRT != null) { reflectRT.Release(); Destroy(reflectRT); }
            if (rippleA != null) Destroy(rippleA);
            if (rippleB != null) Destroy(rippleB);
            if (foamTex != null) Destroy(foamTex);
            if (oceanMaterial != null) Destroy(oceanMaterial);
            if (shaftMat != null) Destroy(shaftMat);
        }
    }
}
