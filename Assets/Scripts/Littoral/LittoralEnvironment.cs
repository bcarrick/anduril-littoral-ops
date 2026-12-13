using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Dustfall.Littoral
{
    /// <summary>
    /// High-detail M4-grade Littoral Coastal Defense Theater:
    /// - 384x384 (294K tris) eroded coastal headland, jagged volcanic sea stacks & deep subsea canyon
    /// - Real 2K photographic PBR textures (DarkBasalt, WetConcrete, MarineSteel, NavalHull) + 1024px derived Normal & Roughness/AO maps
    /// - 512x512 HDR Cubemap ReflectionProbe so wet submarine hulls, concrete & glass catch real storm sky & sodium light reflections
    /// - Heavy industrial naval harbor quay (steel H-beam substructure, ladders, chained fenders, ribbed ISO containers, crane cab & cables, warm spot floodlights)
    /// </summary>
    public sealed class LittoralEnvironment : MonoBehaviour
    {
        public Material terrainMat;
        public Material concreteMat;
        public Material darkSteelMat;
        public Material paintedHardwareMat;
        public Material warmHardwareMat;
        public Material foliageMat;

        public readonly List<Light> harborLights = new List<Light>();
        public readonly List<Transform> buoys = new List<Transform>();
        public readonly List<Vector3> buoyHomes = new List<Vector3>();
        public ReflectionProbe envProbe;

        public Vector3 FobCenter => new Vector3(-92f, SampleTerrainHeight(-92f, -108f), -108f);
        public Vector3 PierCenter => new Vector3(-22f, 2.75f, -12f);
        public Vector3 SubseaCableMid => new Vector3(48f, SampleTerrainHeight(48f, 92f), 92f);

        Texture2D groundNorm, cliffNorm;
        Texture2D concNorm, concRough, steelNorm, steelRough, hullNorm, hullRough;

        public void Initialize(Transform parent)
        {
            BuildMaterials();
            BuildTerrain(parent);
            BuildHarborQuay(parent);
            BuildFobOutpost(parent);
            BuildCoastalRocksAndFoliage(parent);
            BuildSubseaInfrastructure(parent);
            BuildMaritimeBuoys(parent);
            BuildReflectionProbe(parent);
        }

        void BuildMaterials()
        {
            var hardpan = Resources.Load<Texture2D>("Hardpan");
            var darkBasalt = Resources.Load<Texture2D>("DarkBasalt") ?? Resources.Load<Texture2D>("Sandstone");
            var wetConc = Resources.Load<Texture2D>("WetConcrete");
            var marineSteel = Resources.Load<Texture2D>("MarineSteel");
            var navalHull = Resources.Load<Texture2D>("NavalHull");

            groundNorm = SmoothMesh.DeriveNormalMap(hardpan, 2.8f);
            cliffNorm = SmoothMesh.DeriveNormalMap(darkBasalt, 3.8f);

            SmoothMesh.DerivePbrMaps(wetConc, 2.8f, out concNorm, out concRough);
            SmoothMesh.DerivePbrMaps(marineSteel, 2.6f, out steelNorm, out steelRough);
            SmoothMesh.DerivePbrMaps(navalHull, 2.9f, out hullNorm, out hullRough);

            terrainMat = new Material(Resources.Load<Shader>("LittoralTerrain"));
            terrainMat.SetTexture("_GroundTex", hardpan);
            terrainMat.SetTexture("_GroundNorm", groundNorm);
            terrainMat.SetTexture("_CliffTex", darkBasalt);
            terrainMat.SetTexture("_CliffNorm", cliffNorm);
            terrainMat.SetColor("_SandColor", new Color(0.24f, 0.24f, 0.23f, 1f));
            terrainMat.SetColor("_BasaltColor", new Color(0.14f, 0.15f, 0.17f, 1f));
            terrainMat.SetColor("_PlateauColor", new Color(0.30f, 0.26f, 0.22f, 1f));

            var hwShader = Resources.Load<Shader>("LittoralHardware");

            concreteMat = new Material(hwShader);
            concreteMat.SetTexture("_MainTex", wetConc);
            concreteMat.SetTexture("_BumpMap", concNorm);
            concreteMat.SetTexture("_RoughMap", concRough);
            concreteMat.SetFloat("_Metallic", 0.04f);
            concreteMat.SetFloat("_Smoothness", 0.34f);
            concreteMat.SetFloat("_BumpScale", 1.35f);
            concreteMat.SetFloat("_DetailScale", 0.42f);
            concreteMat.SetFloat("_ThermalHeat", 0.22f);

            darkSteelMat = new Material(hwShader);
            darkSteelMat.SetTexture("_MainTex", marineSteel);
            darkSteelMat.SetTexture("_BumpMap", steelNorm);
            darkSteelMat.SetTexture("_RoughMap", steelRough);
            darkSteelMat.SetFloat("_Metallic", 0.72f);
            darkSteelMat.SetFloat("_Smoothness", 0.52f);
            darkSteelMat.SetFloat("_BumpScale", 1.15f);
            darkSteelMat.SetFloat("_DetailScale", 0.65f);
            darkSteelMat.SetFloat("_ThermalHeat", 0.34f);

            // Photographic dark naval hull anechoic/riveted steel for submarines & military hardware
            paintedHardwareMat = new Material(hwShader);
            paintedHardwareMat.SetTexture("_MainTex", navalHull);
            paintedHardwareMat.SetTexture("_BumpMap", hullNorm);
            paintedHardwareMat.SetTexture("_RoughMap", hullRough);
            paintedHardwareMat.SetFloat("_Metallic", 0.42f);
            paintedHardwareMat.SetFloat("_Smoothness", 0.56f);
            paintedHardwareMat.SetFloat("_BumpScale", 1.25f);
            paintedHardwareMat.SetFloat("_DetailScale", 0.85f);
            paintedHardwareMat.SetFloat("_ThermalHeat", 0.62f);

            warmHardwareMat = new Material(hwShader);
            warmHardwareMat.SetTexture("_MainTex", navalHull);
            warmHardwareMat.SetTexture("_BumpMap", hullNorm);
            warmHardwareMat.SetTexture("_RoughMap", hullRough);
            warmHardwareMat.SetFloat("_Metallic", 0.52f);
            warmHardwareMat.SetFloat("_Smoothness", 0.60f);
            warmHardwareMat.SetFloat("_BumpScale", 1.10f);
            warmHardwareMat.SetFloat("_DetailScale", 0.80f);
            warmHardwareMat.SetFloat("_ThermalHeat", 0.90f);

            foliageMat = new Material(hwShader);
            foliageMat.SetTexture("_MainTex", darkBasalt);
            foliageMat.SetTexture("_BumpMap", cliffNorm);
            foliageMat.SetTexture("_RoughMap", concRough);
            foliageMat.SetFloat("_Metallic", 0.0f);
            foliageMat.SetFloat("_Smoothness", 0.22f);
            foliageMat.SetFloat("_BumpScale", 0.95f);
            foliageMat.SetFloat("_ThermalHeat", 0.16f);
        }

        void BuildReflectionProbe(Transform parent)
        {
            var go = new GameObject("LittoralReflectionProbe");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(10f, 18f, 18f);
            envProbe = go.AddComponent<ReflectionProbe>();
            envProbe.mode = ReflectionProbeMode.Realtime;
            envProbe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            envProbe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            envProbe.resolution = 512;
            envProbe.hdr = true;
            envProbe.size = new Vector3(1600f, 400f, 1600f);
            envProbe.cullingMask = ~(1 << 4);
            envProbe.clearFlags = ReflectionProbeClearFlags.Skybox;
            envProbe.nearClipPlane = 2f;
            envProbe.farClipPlane = 1800f;
            envProbe.RenderProbe();
        }

        public void ApplyWeather(Color fogColor, float fogDensity, float nightAmount, float rainWetness, int thermalMode)
        {
            Material[] mats = { terrainMat, concreteMat, darkSteelMat, paintedHardwareMat, warmHardwareMat, foliageMat };
            foreach (var m in mats)
            {
                if (m == null) continue;
                m.SetColor("_FogColor", fogColor);
                m.SetFloat("_FogDensity", fogDensity);
                m.SetFloat("_ThermalMode", thermalMode);
                if (m.HasProperty("_RainWetness"))
                    m.SetFloat("_RainWetness", rainWetness);
            }
            float lampIntensity = Lerp(28f, 240f, Clamp01(nightAmount * 1.25f + rainWetness * 0.45f));
            foreach (var l in harborLights)
                if (l != null) l.intensity = thermalMode > 0 ? 0f : lampIntensity;

            if (envProbe != null)
                envProbe.RenderProbe();
        }

        public void UpdateBuoys(LittoralWater water)
        {
            if (water == null) return;
            for (int i = 0; i < buoys.Count; i++)
            {
                Vector3 home = buoyHomes[i];
                float wy = water.SampleWave(home.x, home.z, out Vector3 n);
                buoys[i].position = new Vector3(home.x, wy + 0.08f, home.z);
                Vector3 up = Vector3.Lerp(Vector3.up, n, 0.72f).normalized;
                buoys[i].rotation = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, i * 47f, 0);
            }
        }

        static float Hermite(float edge0, float edge1, float x)
        {
            float t = Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        public static float SampleTerrainHeight(float x, float z)
        {
            float coastLine = -z * 0.78f - x * 0.56f - 28f;
            float bayCarve = 34f * Exp(-((x + 12f) * (x + 12f) + (z + 6f) * (z + 6f)) / 2400f);
            float distInland = coastLine - bayCarve;

            float fbm1 = PerlinNoise(x * 0.0055f + 17.3f, z * 0.0055f + 29.1f);
            float fbm2 = PerlinNoise(x * 0.017f + 41.7f, z * 0.017f + 63.2f);
            float fbm3 = PerlinNoise(x * 0.044f + 77.2f, z * 0.044f + 19.6f);
            float ridge1 = 1f - Abs(PerlinNoise(x * 0.011f + 91.4f, z * 0.011f + 14.8f) * 2f - 1f);
            float ridge2 = 1f - Abs(PerlinNoise(x * 0.029f + 12.1f, z * 0.029f + 53.7f) * 2f - 1f);
            ridge1 *= ridge1;
            ridge2 *= ridge2;
            float micro = PerlinNoise(x * 0.068f + 5.1f, z * 0.068f + 8.7f) - 0.5f;

            float landMask = Hermite(-46f, 56f, distInland + (fbm1 - 0.5f) * 42f);
            float seabed = -26f + fbm1 * 9f + fbm2 * 3.8f + micro * 1.6f;
            float canyonDist = Abs((x - 42f) * 0.85f - (z - 88f) * 0.52f);
            float canyonCut = 11.5f * Exp(-(canyonDist * canyonDist) / 980f) * (1f - landMask);
            seabed -= canyonCut;

            float landHeight = 2.6f + Hermite(0f, 185f, distInland) * 46f
                             + (ridge1 * 28f + ridge2 * 9f) * Hermite(14f, 150f, distInland)
                             + fbm2 * 8.5f + fbm3 * 3.2f + micro * 1.8f;

            float h = Lerp(seabed, landHeight, landMask);

            // Rugged dark basalt breakwater spur protecting the west side of the harbor
            float spurDx = (x + 62f) / 18f;
            float spurDz = (z - 12f) / 44f;
            float spur = Exp(-(spurDx * spurDx + spurDz * spurDz));
            h = Max(h, Lerp(-18f, 9.6f + ridge2 * 5.2f + fbm3 * 2.2f, spur));

            // Hilltop FOB plateau at (-92, -108)
            float fobDist = Sqrt((x + 92f) * (x + 92f) + (z + 108f) * (z + 108f));
            float fobFlat = 1f - Hermite(24f, 58f, fobDist);
            h = Lerp(h, 31.5f, fobFlat);

            // Coastal harbor staging apron behind quay
            float apronDist = Sqrt((x + 38f) * (x + 38f) + (z + 28f) * (z + 28f));
            float apronFlat = 1f - Hermite(14f, 34f, apronDist);
            h = Lerp(h, 2.9f, apronFlat);

            // Dredged deep-draft harbor basin next to concrete pier
            float dockDx = (x - 4f) / 34f;
            float dockDz = (z - 8f) / 36f;
            float dredge = Exp(-(dockDx * dockDx + dockDz * dockDz));
            h = Lerp(h, Min(h, -11.5f), dredge * 0.88f);

            // Craggy volcanic North Atlantic sea stacks & rocky islets (jagged multi-peak ridges, zero smooth cones!)
            h = Max(h, JaggedSeaStack(x, z, 245f, 275f, 68f, 44f, ridge1, ridge2, fbm3));
            h = Max(h, JaggedSeaStack(x, z, -255f, 225f, 78f, 56f, ridge2, ridge1, fbm3));
            h = Max(h, JaggedSeaStack(x, z, 360f, -110f, 88f, 62f, ridge1, fbm2, fbm3));
            h = Max(h, JaggedSeaStack(x, z, 115f, 395f, 68f, 36f, ridge2, fbm3, ridge1));

            return h;
        }

        static float JaggedSeaStack(float x, float z, float cx, float cz, float rad, float peakH, float r1, float r2, float r3)
        {
            float dx = (x - cx) * 0.78f, dz = (z - cz) * 1.24f;
            float warp = (r1 - 0.5f) * rad * 0.85f + (r3 - 0.5f) * rad * 0.45f;
            float d = (Sqrt(dx * dx + dz * dz) + warp) / rad;
            if (d > 1.95f) return -50f;
            float shelf = Exp(-d * d * 2.1f);
            float spire = Exp(-d * d * 6.5f);
            float crags = 0.42f + 0.65f * r1 + 0.48f * r2 + 0.25f * r3;
            return Lerp(-28f, peakH * (shelf * 0.65f + spire * 0.55f) * crags, shelf);
        }

        static float SampleRoadMask(float x, float z)
        {
            float t = Clamp01(((-z) - 28f) / 80f);
            float roadX = Lerp(-38f, -92f, t) + Sin(t * PI) * 14f;
            float d = Abs(x - roadX);
            if (z > -20f || z < -118f) return 0f;
            return 1f - Hermite(2.6f, 5.4f, d);
        }

        void BuildTerrain(Transform parent)
        {
            // M4 10-core GPU resolution bump: 384x384 = 294,912 triangles!
            const int res = 384;
            const float size = 1480f;
            const float half = size * 0.5f;
            int stride = res + 1;

            var verts = new Vector3[stride * stride];
            var cols = new Color[stride * stride];
            var tris = new int[res * res * 6];

            int ti = 0;
            for (int iz = 0; iz < stride; iz++)
            {
                float vz = -half + (iz / (float)res) * size;
                for (int ix = 0; ix < stride; ix++)
                {
                    float vx = -half + (ix / (float)res) * size;
                    float y = SampleTerrainHeight(vx, vz);
                    int vi = iz * stride + ix;
                    verts[vi] = new Vector3(vx, y, vz);

                    float road = SampleRoadMask(vx, vz);
                    float hL = SampleTerrainHeight(vx - 2.5f, vz);
                    float hR = SampleTerrainHeight(vx + 2.5f, vz);
                    float hD = SampleTerrainHeight(vx, vz - 2.5f);
                    float hU = SampleTerrainHeight(vx, vz + 2.5f);
                    float avg = (hL + hR + hD + hU) * 0.25f;
                    float ao = Clamp01(0.68f + (y - avg) * 0.16f);
                    cols[vi] = new Color(road, ao, 0f, 1f);

                    if (ix < res && iz < res)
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
                name = "LittoralCoastalTerrain384",
                indexFormat = IndexFormat.UInt32,
                vertices = verts,
                colors = cols,
                triangles = tris
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("CoastalTerrain", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = terrainMat;
            go.GetComponent<MeshCollider>().sharedMesh = mesh;
        }

        void BuildHarborQuay(Transform parent)
        {
            var harbor = new GameObject("NavalHarbor").transform;
            harbor.SetParent(parent, false);

            var conc = new SmoothMesh();
            var steel = new SmoothMesh();
            Color wetConc = new Color(0.46f, 0.46f, 0.45f, 1f);
            Color darkConc = new Color(0.28f, 0.29f, 0.29f, 1f);
            Color curbWarn = new Color(0.58f, 0.46f, 0.18f, 1f);
            Color rustSteel = new Color(0.24f, 0.22f, 0.21f, 1f);
            Color craneOchre = new Color(0.52f, 0.36f, 0.15f, 1f);
            Color navyGrey = new Color(0.20f, 0.24f, 0.28f, 1f);
            Color oliveDrab = new Color(0.22f, 0.25f, 0.20f, 1f);
            Color rustRed = new Color(0.35f, 0.17f, 0.13f, 1f);
            Color tireBlack = new Color(0.08f, 0.09f, 0.10f, 1f);
            Color sodiumGlow = new Color(1.0f, 0.72f, 0.34f, 0.0f);

            // Concrete coastal quay apron + deep-water pier + apron overhang coping
            conc.Box(new Vector3(-26f, 2.2f, -18f), new Vector3(32f, 1.35f, 44f), wetConc);
            conc.Box(new Vector3(-11f, 2.2f, 4f), new Vector3(13f, 1.25f, 48f), wetConc);
            conc.Box(new Vector3(-4.65f, 2.94f, 4f), new Vector3(0.52f, 0.26f, 47.6f), curbWarn);
            conc.Box(new Vector3(-17.35f, 2.94f, 16f), new Vector3(0.52f, 0.26f, 23f), curbWarn);

            // Concrete pilings + cross-braced steel H-beam substructure + heavy rubber fenders + access ladders
            for (int z = -18; z <= 26; z += 5)
            {
                conc.SmoothTube(new Vector3(-5.5f, -12.5f, z), new Vector3(-5.5f, 1.65f, z), 0.44f, 0.44f, darkConc, 18);
                conc.SmoothTube(new Vector3(-16.5f, -12.5f, z), new Vector3(-16.5f, 1.65f, z), 0.44f, 0.44f, darkConc, 18);
                // Cross-brace steel girders beneath pier deck
                steel.Beam(new Vector3(-5.5f, 1.35f, z), new Vector3(-16.5f, 1.35f, z), 0.34f, rustSteel);
                if (z < 26) steel.Beam(new Vector3(-5.5f, 0.4f, z), new Vector3(-5.5f, 1.55f, z + 5), 0.14f, rustSteel);
                // Heavy cylindrical rubber fenders + top mounting chains
                steel.SmoothTube(new Vector3(-4.28f, -0.15f, z), new Vector3(-4.28f, 2.38f, z), 0.38f, 0.38f, tireBlack, 16);
                steel.Box(new Vector3(-4.48f, 2.48f, z), new Vector3(0.24f, 0.14f, 0.24f), rustSteel);
            }

            // Rusted steel maintenance ladders climbing out of the harbor water at two stations
            float[] ladderZ = { -4f, 19f };
            foreach (float lz in ladderZ)
            {
                steel.SmoothTube(new Vector3(-4.35f, -1.2f, lz - 0.26f), new Vector3(-4.35f, 3.1f, lz - 0.26f), 0.035f, 0.035f, rustSteel, 8);
                steel.SmoothTube(new Vector3(-4.35f, -1.2f, lz + 0.26f), new Vector3(-4.35f, 3.1f, lz + 0.26f), 0.035f, 0.035f, rustSteel, 8);
                for (float ly = -0.8f; ly <= 2.8f; ly += 0.42f)
                    steel.SmoothTube(new Vector3(-4.35f, ly, lz - 0.26f), new Vector3(-4.35f, ly, lz + 0.26f), 0.022f, 0.022f, rustSteel, 8);
            }

            // Heavy cast-iron double-horn bollards & coiled hawser cable reels
            for (int z = -14; z <= 24; z += 9)
            {
                steel.Box(new Vector3(-5.35f, 2.92f, z), new Vector3(0.72f, 0.14f, 1.15f), rustSteel);
                steel.SmoothTube(new Vector3(-5.35f, 2.96f, z - 0.28f), new Vector3(-5.35f, 3.56f, z - 0.28f), 0.16f, 0.14f, rustSteel, 14);
                steel.SmoothTube(new Vector3(-5.35f, 2.96f, z + 0.28f), new Vector3(-5.35f, 3.56f, z + 0.28f), 0.16f, 0.14f, rustSteel, 14);
                steel.SmoothTube(new Vector3(-5.35f, 3.44f, z - 0.36f), new Vector3(-5.35f, 3.44f, z + 0.36f), 0.09f, 0.09f, rustSteel, 12);
            }

            // Detailed weathered ISO containers with structural corner frames & vertical door lock bars
            Color[] containerCols = { navyGrey, oliveDrab, rustRed, new Color(0.28f, 0.28f, 0.27f, 1f) };
            for (int i = 0; i < 6; i++)
            {
                float cz = -30f + i * 6.8f;
                AddDetailedContainer(steel, new Vector3(-34f, 4.25f, cz), containerCols[i % containerCols.Length], rustSteel);
                if (i == 1 || i == 4)
                    AddDetailedContainer(steel, new Vector3(-34f, 6.84f, cz), containerCols[(i + 2) % containerCols.Length], rustSteel);
            }

            // Industrial cable reels & equipment crates near pier base
            for (int r = 0; r < 2; r++)
            {
                Vector3 rp = new Vector3(-23f, 3.7f, -4f + r * 3.2f);
                steel.SmoothTube(rp + new Vector3(-0.55f, 0, 0), rp + new Vector3(0.55f, 0, 0), 0.78f, 0.78f, tireBlack, 20);
                steel.SmoothTube(rp + new Vector3(-0.62f, 0, 0), rp + new Vector3(-0.52f, 0, 0), 1.05f, 1.05f, rustSteel, 20);
                steel.SmoothTube(rp + new Vector3( 0.52f, 0, 0), rp + new Vector3( 0.62f, 0, 0), 1.05f, 1.05f, rustSteel, 20);
            }

            // Concrete Jersey perimeter barriers
            for (int i = 0; i < 8; i++)
                conc.Box(new Vector3(-41.2f, 3.35f, -34f + i * 4.4f), new Vector3(0.68f, 1.08f, 3.85f), darkConc);

            // Heavy trussed steel harbor gantry crane (operator cab, hoist trolley, steel cables, spreader hook, work lights!)
            float cx = -11.5f, czCrane = 8f;
            for (int s = -1; s <= 1; s += 2)
            {
                steel.Box(new Vector3(cx - 3.6f, 9.2f, czCrane + s * 4.8f), new Vector3(0.72f, 13.0f, 0.72f), craneOchre);
                steel.Box(new Vector3(cx + 3.6f, 9.2f, czCrane + s * 4.8f), new Vector3(0.72f, 13.0f, 0.72f), craneOchre);
                steel.Beam(new Vector3(cx - 3.6f, 15.6f, czCrane + s * 4.8f), new Vector3(cx + 3.6f, 15.6f, czCrane + s * 4.8f), 0.62f, craneOchre);
                steel.Beam(new Vector3(cx - 3.6f, 3.6f, czCrane + s * 4.8f), new Vector3(cx + 3.6f, 14.5f, czCrane + s * 4.8f), 0.24f, rustSteel);
                steel.Beam(new Vector3(cx + 3.6f, 3.6f, czCrane + s * 4.8f), new Vector3(cx - 3.6f, 14.5f, czCrane + s * 4.8f), 0.24f, rustSteel);
            }
            // Cantilevered boom, operator cabin, trolley & hanging hoist cables above Dive-XL!
            steel.Box(new Vector3(cx + 5.5f, 15.9f, czCrane), new Vector3(22.5f, 0.92f, 1.42f), craneOchre);
            steel.Box(new Vector3(cx + 2.4f, 14.3f, czCrane + 1.35f), new Vector3(2.2f, 2.0f, 1.65f), rustSteel); // Operator cab
            steel.Box(new Vector3(cx + 3.52f, 14.35f, czCrane + 1.35f), new Vector3(0.06f, 1.25f, 1.28f), new Color(0.06f, 0.10f, 0.13f, 1f));
            steel.Box(new Vector3(cx + 14.2f, 15.15f, czCrane), new Vector3(1.65f, 0.65f, 1.45f), rustRed); // Trolley
            steel.Box(new Vector3(cx + 14.2f, 7.6f, czCrane), new Vector3(0.9f, 0.45f, 5.4f), craneOchre); // Spreader beam
            for (int s = -1; s <= 1; s += 2)
            {
                steel.Beam(new Vector3(cx + 14.2f, 14.9f, czCrane + s * 0.45f), new Vector3(cx + 14.2f, 7.7f, czCrane + s * 2.1f), 0.05f, rustSteel);
                steel.Beam(new Vector3(cx - 3.6f, 15.6f, czCrane + s * 4.8f), new Vector3(cx - 3.6f, 20.6f, czCrane), 0.46f, craneOchre);
            }
            steel.Beam(new Vector3(cx - 3.6f, 20.6f, czCrane), new Vector3(cx + 15.8f, 16.2f, czCrane), 0.12f, rustSteel);
            steel.Beam(new Vector3(cx - 3.6f, 20.6f, czCrane), new Vector3(cx - 5.4f, 16.2f, czCrane), 0.12f, rustSteel);
            // Crane work floodlight illuminating Dive-XL moored directly below!
            steel.Box(new Vector3(cx + 13.5f, 15.2f, czCrane), new Vector3(0.55f, 0.22f, 0.95f), sodiumGlow);
            AddHarborSpot(harbor, new Vector3(cx + 13.5f, 14.8f, czCrane), Quaternion.Euler(78f, 0f, 0f), new Color(1.0f, 0.80f, 0.52f), 58f, 56f);

            // Warm sodium vapor harbor floodlight towers (Point + Spot pools reflecting off rain-slicked concrete!)
            Vector3[] lightPosts = { new Vector3(-20f, 2.85f, -18f), new Vector3(-16.2f, 2.85f, 22f), new Vector3(-28f, 2.85f, 2f), new Vector3(-7.2f, 2.85f, -10f) };
            foreach (var lp in lightPosts)
            {
                steel.SmoothTube(lp, lp + Vector3.up * 11.8f, 0.17f, 0.11f, rustSteel, 14);
                steel.Box(lp + new Vector3(0.45f, 11.8f, 0f), new Vector3(1.35f, 0.30f, 0.52f), rustSteel);
                steel.Box(lp + new Vector3(0.65f, 11.62f, 0f), new Vector3(0.85f, 0.14f, 0.38f), sodiumGlow);
                AddHarborSpot(harbor, lp + new Vector3(1.2f, 11.2f, 0f), Quaternion.Euler(68f, 65f, 0f), new Color(1.0f, 0.72f, 0.36f), 72f, 44f);
            }

            conc.CreateObject("HarborQuayConcrete", concreteMat, harbor, true);
            steel.CreateObject("HarborStructuresSteel", darkSteelMat, harbor, true);
        }

        void AddDetailedContainer(SmoothMesh g, Vector3 center, Color paint, Color frame)
        {
            g.Box(center, new Vector3(2.44f, 2.59f, 6.06f), paint);
            // Structural corner posts & end locking bars
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    g.Box(center + new Vector3(sx * 1.22f, 0, sz * 3.03f), new Vector3(0.14f, 2.64f, 0.14f), frame);
            for (int i = -1; i <= 1; i += 2)
                g.SmoothTube(center + new Vector3(i * 0.42f, -1.15f, 3.06f), center + new Vector3(i * 0.42f, 1.15f, 3.06f), 0.03f, 0.03f, frame, 8);
        }

        void AddHarborSpot(Transform parent, Vector3 pos, Quaternion rot, Color col, float spotAngle, float range)
        {
            var lgo = new GameObject("HarborSodiumSpot");
            lgo.transform.SetParent(parent, false);
            lgo.transform.SetPositionAndRotation(pos, rot);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = col;
            l.spotAngle = spotAngle;
            l.innerSpotAngle = spotAngle * 0.45f;
            l.range = range;
            l.intensity = 65f;
            l.shadows = LightShadows.None;
            harborLights.Add(l);
        }

        void BuildFobOutpost(Transform parent)
        {
            var fob = new GameObject("HilltopFOB").transform;
            fob.SetParent(parent, false);
            Vector3 c = FobCenter;

            var conc = new SmoothMesh();
            var steel = new SmoothMesh();
            Color padConc = new Color(0.40f, 0.39f, 0.37f, 1f);
            Color hescoTan = new Color(0.42f, 0.38f, 0.31f, 1f);
            Color darkMat = new Color(0.16f, 0.18f, 0.20f, 1f);
            Color helipadMark = new Color(0.68f, 0.64f, 0.54f, 1f);
            Color beaconRed = new Color(1.0f, 0.20f, 0.12f, 0.0f);

            conc.Box(c + new Vector3(8f, 0.25f, 6f), new Vector3(18f, 0.6f, 18f), padConc);
            conc.Box(c + new Vector3(5.6f, 0.58f, 6f), new Vector3(0.65f, 0.04f, 6.2f), helipadMark);
            conc.Box(c + new Vector3(10.4f, 0.58f, 6f), new Vector3(0.65f, 0.04f, 6.2f), helipadMark);
            conc.Box(c + new Vector3(8.0f, 0.58f, 6f), new Vector3(4.8f, 0.04f, 0.65f), helipadMark);

            for (int i = -5; i <= 5; i++)
            {
                conc.Box(c + new Vector3(i * 4.2f, 1.1f, 22f), new Vector3(3.9f, 2.2f, 1.5f), hescoTan);
                conc.Box(c + new Vector3(-24f, 1.1f, i * 4.2f), new Vector3(1.5f, 2.2f, 3.9f), hescoTan);
            }

            steel.Box(c + new Vector3(-11f, 1.9f, -6f), new Vector3(8.5f, 3.4f, 12f), new Color(0.24f, 0.26f, 0.24f, 1f));
            steel.Box(c + new Vector3(-11f, 3.72f, -6f), new Vector3(8.9f, 0.24f, 12.4f), darkMat);
            steel.Box(c + new Vector3(-5.6f, 1.15f, -9f), new Vector3(2.1f, 1.85f, 3.2f), new Color(0.28f, 0.30f, 0.26f, 1f));

            Vector3 mastBase = c + new Vector3(-15f, 0.2f, 5f);
            steel.SmoothTube(mastBase, mastBase + Vector3.up * 22f, 0.34f, 0.14f, darkMat, 14);
            steel.SmoothDome(mastBase + new Vector3(0, 17.5f, 0.55f), 0.72f, 0.85f, new Color(0.68f, 0.70f, 0.69f, 1f), 20, 10);
            steel.Box(mastBase + Vector3.up * 22.25f, Vector3.one * 0.34f, beaconRed);

            AddHarborSpot(fob, c + new Vector3(-4f, 11f, 2f), Quaternion.Euler(65f, 35f, 0f), new Color(1.0f, 0.76f, 0.44f), 78f, 52f);

            conc.CreateObject("FOBConcreteAndHesco", concreteMat, fob, true);
            steel.CreateObject("FOBStructures", darkSteelMat, fob, true);
        }

        void BuildCoastalRocksAndFoliage(Transform parent)
        {
            var rocks = new SmoothMesh();
            var scrub = new SmoothMesh();
            var rng = new System.Random(2026);
            Color basalt = new Color(0.16f, 0.17f, 0.19f, 1f);
            Color slateRock = new Color(0.26f, 0.24f, 0.22f, 1f);
            Color drySage = new Color(0.18f, 0.21f, 0.14f, 1f);
            Color kelpCol = new Color(0.10f, 0.17f, 0.12f, 1f);

            // Dense fractured basalt boulders lining the breakwater, rocky headland, cliffs & deep seabed canyon
            for (int i = 0; i < 480; i++)
            {
                float rx = Lerp(-230f, 230f, (float)rng.NextDouble());
                float rz = Lerp(-220f, 230f, (float)rng.NextDouble());
                if (rx > -43f && rx < -3f && rz > -42f && rz < 30f) continue;
                if (Vector2.Distance(new Vector2(rx, rz), new Vector2(-92f, -108f)) < 26f) continue;

                float y = SampleTerrainHeight(rx, rz);
                bool nearShore = Abs(y) < 5.5f;
                bool subsea = y < -4.5f && rz > 10f && rx > -30f && rx < 135f && rz < 180f;
                bool ridge = y > 10f && (float)rng.NextDouble() < 0.38f;
                if (!nearShore && !subsea && !ridge) continue;

                float scale = nearShore ? Lerp(1.1f, 4.4f, (float)rng.NextDouble())
                            : subsea ? Lerp(1.3f, 4.8f, (float)rng.NextDouble())
                            : Lerp(0.8f, 2.8f, (float)rng.NextDouble());
                Color c = y < 6f ? basalt : slateRock;
                rocks.At(new Vector3(rx, y - scale * 0.25f, rz), (float)rng.NextDouble() * 360f);
                rocks.OrganicBoulder(Vector3.zero, scale * Lerp(0.8f, 1.45f, (float)rng.NextDouble()),
                    scale * Lerp(0.55f, 1.15f, (float)rng.NextDouble()),
                    scale * Lerp(0.8f, 1.45f, (float)rng.NextDouble()), c, i * 17 + 5, 12, 8);
            }

            for (int i = 0; i < 320; i++)
            {
                float x = Lerp(-210f, 145f, (float)rng.NextDouble());
                float z = Lerp(-195f, 165f, (float)rng.NextDouble());
                if (x > -44f && x < -2f && z > -42f && z < 30f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-92f, -108f)) < 26f) continue;

                float y = SampleTerrainHeight(x, z);
                if (y > 6f && y < 48f && SampleRoadMask(x, z) < 0.1f)
                {
                    scrub.At(new Vector3(x, y - 0.05f, z), (float)rng.NextDouble() * 360f);
                    float h = Lerp(0.35f, 1.15f, (float)rng.NextDouble());
                    for (int b = 0; b < 5; b++)
                    {
                        float a = b * 1.256f + (float)rng.NextDouble() * 0.4f;
                        scrub.Beam(Vector3.zero, new Vector3(Cos(a) * h * 0.7f, h * Lerp(0.6f, 1.15f, (float)rng.NextDouble()), Sin(a) * h * 0.7f),
                            h * 0.14f, drySage * Lerp(0.75f, 1.2f, (float)rng.NextDouble()));
                    }
                }
                else if (y < -6f && y > -28f && x > 5f && x < 110f && z > 30f && z < 165f)
                {
                    scrub.At(new Vector3(x, y - 0.1f, z), (float)rng.NextDouble() * 360f);
                    float h = Lerp(1.5f, 4.4f, (float)rng.NextDouble());
                    for (int b = 0; b < 3; b++)
                    {
                        float ox = (b - 1) * 0.25f;
                        scrub.SmoothTube(new Vector3(ox, 0, 0), new Vector3(ox + 0.35f, h, 0.25f), 0.07f, 0.02f, kelpCol, 6, false, false);
                    }
                }
            }

            rocks.CreateObject("CoastalAndSubseaBoulders", foliageMat, parent, true, true);
            scrub.CreateObject("CoastalScrubAndKelp", foliageMat, parent, false);
        }

        void BuildSubseaInfrastructure(Transform parent)
        {
            var g = new SmoothMesh();
            Color cableSheath = new Color(0.22f, 0.20f, 0.16f, 1f);
            Color collarSteel = new Color(0.42f, 0.44f, 0.46f, 1f);

            Vector3 prev = Vector3.zero;
            for (int i = 0; i <= 96; i++)
            {
                float u = i / 96f;
                float z = Lerp(14f, 188f, u);
                float x = Lerp(10f, 76f, u) + Sin(u * PI * 2.5f) * 9.5f;
                float y = SampleTerrainHeight(x, z) + 0.18f;
                Vector3 pt = new Vector3(x, y, z);
                if (i > 0)
                    g.SmoothTube(prev, pt, 0.15f, 0.15f, i % 9 == 0 ? collarSteel : cableSheath, 10, false, false);
                prev = pt;
            }
            g.CreateObject("SubseaArmoredCable", darkSteelMat, parent, false);
        }

        void BuildMaritimeBuoys(Transform parent)
        {
            Vector3[] positions =
            {
                new Vector3(24f, 0f, 44f),
                new Vector3(-16f, 0f, 64f),
                new Vector3(72f, 0f, 118f),
                new Vector3(12f, 0f, 138f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                bool starboard = i % 2 == 0;
                Color bodyCol = starboard ? new Color(0.14f, 0.28f, 0.18f, 1f) : new Color(0.42f, 0.14f, 0.12f, 1f);
                Color lightCol = starboard ? new Color(0.22f, 1.0f, 0.50f, 0.0f) : new Color(1.0f, 0.26f, 0.16f, 0.0f);

                var g = new SmoothMesh();
                g.SmoothTube(new Vector3(0, -1.2f, 0), new Vector3(0, 0.85f, 0), 0.92f, 0.84f, bodyCol, 22);
                g.SmoothTube(new Vector3(0, 0.85f, 0), new Vector3(0, 1.02f, 0), 0.84f, 0.45f, bodyCol, 22);
                for (int k = 0; k < 4; k++)
                {
                    float a = k * PI * 0.5f;
                    g.Beam(new Vector3(Cos(a) * 0.42f, 0.98f, Sin(a) * 0.42f), new Vector3(Cos(a) * 0.22f, 2.85f, Sin(a) * 0.22f), 0.065f, bodyCol);
                }
                g.SmoothTube(new Vector3(0, 2.85f, 0), new Vector3(0, 3.15f, 0), 0.24f, 0.24f, new Color(0.18f, 0.20f, 0.22f, 1f), 14);
                g.SmoothDome(new Vector3(0, 3.15f, 0), 0.16f, 1.1f, lightCol, 12, 8);

                var obj = g.CreateObject("MaritimeBuoy_" + i, paintedHardwareMat, parent, true);
                obj.transform.position = positions[i];
                buoys.Add(obj.transform);
                buoyHomes.Add(positions[i]);
            }
        }

        void OnDestroy()
        {
            if (groundNorm) Destroy(groundNorm);
            if (cliffNorm) Destroy(cliffNorm);
            if (concNorm) Destroy(concNorm);
            if (concRough) Destroy(concRough);
            if (steelNorm) Destroy(steelNorm);
            if (steelRough) Destroy(steelRough);
            if (hullNorm) Destroy(hullNorm);
            if (hullRough) Destroy(hullRough);
            if (terrainMat) Destroy(terrainMat);
            if (concreteMat) Destroy(concreteMat);
            if (darkSteelMat) Destroy(darkSteelMat);
            if (paintedHardwareMat) Destroy(paintedHardwareMat);
            if (warmHardwareMat) Destroy(warmHardwareMat);
            if (foliageMat) Destroy(foliageMat);
        }
    }
}
