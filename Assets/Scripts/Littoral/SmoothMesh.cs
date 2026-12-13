using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Dustfall.Littoral
{
    /// <summary>
    /// High-detail smooth-shaded, UV-mapped, normal-welded mechanical & organic mesh builder
    /// with compound-curved spline lathes (submarines, nacelles), NACA hydrofoil fins/sails/propeller blades,
    /// beveled hulls, and 1024px Sobel Normal + Roughness/AO texture derivation from real 2K PBR photos.
    /// </summary>
    public sealed class SmoothMesh
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> norms = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> tris = new List<int>();

        public Vector3 offset;
        public Quaternion rotation = Quaternion.identity;

        public void ResetTransform() { offset = Vector3.zero; rotation = Quaternion.identity; }
        public void At(Vector3 pos, float yaw = 0f, float pitch = 0f, float roll = 0f)
        {
            offset = pos;
            rotation = Quaternion.Euler(pitch, yaw, roll);
        }

        int AddVert(Vector3 localPos, Vector3 localNorm, Vector2 uv, Color col)
        {
            int idx = verts.Count;
            verts.Add(offset + rotation * localPos);
            norms.Add((rotation * localNorm).normalized);
            uvs.Add(uv);
            colors.Add(col);
            return idx;
        }

        void Tri(int a, int b, int c) { tris.Add(a); tris.Add(b); tris.Add(c); }

        /// <summary>
        /// High-resolution compound-curved lathe along local Z axis (ideal for teardrop Albacore submarine hulls,
        /// sonar nose domes, torpedo shrouds, and contoured engine cowlings). Welds normals seamlessly across stations.
        /// </summary>
        public void SmoothLatheZ(float[] zStations, float[] radii, Color[] stationColors, int segs = 44, float aspectY = 1.0f, float uvScaleZ = 0.28f)
        {
            int rings = zStations.Length;
            if (rings < 2) return;
            int start = verts.Count;

            for (int r = 0; r < rings; r++)
            {
                float z = zStations[r];
                float rad = radii[r];
                Color col = stationColors != null && r < stationColors.Length ? stationColors[r] : Color.gray;

                // Estimate longitudinal slope dr/dz for smooth welded tangent normals
                float dz, dr;
                if (r == 0) { dz = zStations[1] - zStations[0]; dr = radii[1] - radii[0]; }
                else if (r == rings - 1) { dz = zStations[r] - zStations[r - 1]; dr = radii[r] - radii[r - 1]; }
                else { dz = zStations[r + 1] - zStations[r - 1]; dr = radii[r + 1] - radii[r - 1]; }
                float slopeZ = Abs(dz) > 0.0001f ? -dr / dz : 0f;

                for (int i = 0; i <= segs; i++)
                {
                    float u = i / (float)segs;
                    float ang = u * PI * 2f;
                    float ca = Cos(ang), sa = Sin(ang);
                    Vector3 p = new Vector3(ca * rad, sa * rad * aspectY, z);
                    Vector3 n = (rad < 0.002f)
                        ? new Vector3(0, 0, r == 0 ? -1f : 1f)
                        : new Vector3(ca, sa / Max(0.25f, aspectY), slopeZ).normalized;
                    AddVert(p, n, new Vector2(u * 3f, z * uvScaleZ), col);
                }
            }

            int row = segs + 1;
            for (int r = 0; r < rings - 1; r++)
            {
                for (int i = 0; i < segs; i++)
                {
                    int a = start + r * row + i;
                    int b = a + 1;
                    int c = a + row;
                    int d = c + 1;
                    Tri(a, b, d);
                    Tri(a, d, c);
                }
            }
        }

        /// <summary>
        /// True streamlined NACA-0018 hydrofoil blade/fin/sail extruded from root to tip (tapered chord & thickness).
        /// </summary>
        public void Hydrofoil(Vector3 rootCenter, Vector3 tipCenter, Vector3 chordDir, float rootChord, float tipChord, float thicknessRatio, Color col, int profilePts = 18)
        {
            Vector3 span = tipCenter - rootCenter;
            float spanLen = span.magnitude;
            if (spanLen < 0.0001f) return;
            Vector3 sDir = span / spanLen;
            Vector3 cDir = (chordDir - sDir * Vector3.Dot(chordDir, sDir)).normalized;
            Vector3 tDir = Vector3.Cross(sDir, cDir).normalized;

            int start = verts.Count;
            // Build closed symmetrical NACA-style loop around foil cross-section
            int ringCount = profilePts * 2 + 1;
            for (int side = 0; side <= 1; side++)
            {
                Vector3 center = side == 0 ? rootCenter : tipCenter;
                float chord = side == 0 ? rootChord : tipChord;
                float v = side == 0 ? 0f : spanLen * 0.5f;

                for (int i = 0; i < ringCount; i++)
                {
                    float frac = i / (float)(ringCount - 1); // 0 = trailing edge, 0.5 = leading edge, 1 = trailing edge
                    bool upper = frac <= 0.5f;
                    float x01 = upper ? (1f - frac * 2f) : ((frac - 0.5f) * 2f); // 0 = LE, 1 = TE
                    // NACA symmetrical thickness distribution
                    float yt = 5f * thicknessRatio * (0.2969f * Sqrt(Max(0.0001f, x01)) - 0.1260f * x01 - 0.3516f * x01 * x01 + 0.2843f * x01 * x01 * x01 - 0.1015f * x01 * x01 * x01 * x01);
                    float yOff = (upper ? yt : -yt) * chord;
                    float cOff = (0.35f - x01) * chord; // center around 35% chord
                    Vector3 p = center + cDir * cOff + tDir * yOff;
                    Vector3 n = (tDir * (upper ? 1f : -1f) + cDir * (x01 < 0.15f ? 0.65f : -0.15f)).normalized;
                    AddVert(p, n, new Vector2(frac * 2f, v), col);
                }
            }

            for (int i = 0; i < ringCount - 1; i++)
            {
                int a = start + i;
                int b = a + 1;
                int c = start + ringCount + i;
                int d = c + 1;
                Tri(a, b, d);
                Tri(a, d, c);
            }

            // Cap tip cleanly
            int tipCenterIdx = AddVert(tipCenter, sDir, new Vector2(0.5f, 0.5f), col);
            for (int i = 0; i < ringCount - 1; i++)
                Tri(tipCenterIdx, start + ringCount + i, start + ringCount + i + 1);
        }

        /// <summary>
        /// Smooth-shaded tapered cylinder/tube segment with welded radial normals and cylindrical UVs.
        /// </summary>
        public void SmoothTube(Vector3 a, Vector3 b, float rA, float rB, Color col, int segs = 28, bool capA = true, bool capB = true, float aspectY = 1f)
        {
            Vector3 axis = b - a;
            float len = axis.magnitude;
            if (len < 0.0001f) return;
            Vector3 d = axis / len;
            Vector3 right = Vector3.Cross(d, Abs(d.y) > 0.92f ? Vector3.right : Vector3.up).normalized;
            Vector3 up = Vector3.Cross(d, right).normalized;

            int baseIdx = verts.Count;
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float ang = u * PI * 2f;
                float ca = Cos(ang), sa = Sin(ang);
                Vector3 radDir = right * ca + up * (sa * aspectY);
                Vector3 nDir = (right * ca + up * (sa / Max(0.25f, aspectY))).normalized;
                float dr = (rA - rB) / len;
                Vector3 sideNorm = (nDir + d * dr).normalized;

                AddVert(a + radDir * rA, sideNorm, new Vector2(u * 2f, 0f), col);
                AddVert(b + radDir * rB, sideNorm, new Vector2(u * 2f, len * 0.45f), col);
            }

            for (int i = 0; i < segs; i++)
            {
                int i0 = baseIdx + i * 2;
                int i1 = i0 + 1;
                int i2 = i0 + 2;
                int i3 = i0 + 3;
                Tri(i0, i2, i3);
                Tri(i0, i3, i1);
            }

            if (capA && rA > 0.001f)
            {
                int center = AddVert(a, -d, new Vector2(0.5f, 0.5f), col);
                int rimStart = verts.Count;
                for (int i = 0; i <= segs; i++)
                {
                    float ang = i * PI * 2f / segs;
                    Vector3 radDir = right * Cos(ang) + up * (Sin(ang) * aspectY);
                    AddVert(a + radDir * rA, -d, new Vector2(0.5f + 0.5f * Cos(ang), 0.5f + 0.5f * Sin(ang)), col);
                }
                for (int i = 0; i < segs; i++) Tri(center, rimStart + i + 1, rimStart + i);
            }

            if (capB && rB > 0.001f)
            {
                int center = AddVert(b, d, new Vector2(0.5f, 0.5f), col);
                int rimStart = verts.Count;
                for (int i = 0; i <= segs; i++)
                {
                    float ang = i * PI * 2f / segs;
                    Vector3 radDir = right * Cos(ang) + up * (Sin(ang) * aspectY);
                    AddVert(b + radDir * rB, d, new Vector2(0.5f + 0.5f * Cos(ang), 0.5f + 0.5f * Sin(ang)), col);
                }
                for (int i = 0; i < segs; i++) Tri(center, rimStart + i, rimStart + i + 1);
            }
        }

        /// <summary>
        /// Hollow cylindrical shroud/ring nozzle (ideal for shrouded submarine propulsors & ducted thrusters).
        /// </summary>
        public void ShroudRing(Vector3 center, float innerR, float outerR, float length, Color col, int segs = 32)
        {
            float hz = length * 0.5f;
            int start = verts.Count;
            // 4 loop points per radial segment: outer-back, outer-front, inner-front, inner-back
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float ang = u * PI * 2f;
                float ca = Cos(ang), sa = Sin(ang);
                Vector3 rad = new Vector3(ca, sa, 0f);
                AddVert(center + rad * outerR + new Vector3(0, 0, -hz), rad, new Vector2(u * 2f, 0f), col);
                AddVert(center + rad * outerR + new Vector3(0, 0,  hz), rad, new Vector2(u * 2f, 0.4f), col);
                AddVert(center + rad * innerR + new Vector3(0, 0,  hz), -rad, new Vector2(u * 2f, 0.6f), col);
                AddVert(center + rad * innerR + new Vector3(0, 0, -hz), -rad, new Vector2(u * 2f, 1.0f), col);
            }
            for (int i = 0; i < segs; i++)
            {
                int a = start + i * 4;
                int b = start + (i + 1) * 4;
                for (int k = 0; k < 4; k++)
                {
                    int k1 = (k + 1) % 4;
                    Tri(a + k, b + k, b + k1);
                    Tri(a + k, b + k1, a + k1);
                }
            }
        }

        public void SmoothDome(Vector3 center, float radius, float heightScale, Color col, int lon = 36, int lat = 16)
        {
            int start = verts.Count;
            for (int y = 0; y <= lat; y++)
            {
                float v = y / (float)lat;
                float phi = v * (PI * 0.5f);
                float sp = Sin(phi), cp = Cos(phi);
                for (int x = 0; x <= lon; x++)
                {
                    float u = x / (float)lon;
                    float th = u * PI * 2f;
                    Vector3 n = new Vector3(cp * Cos(th), sp, cp * Sin(th));
                    Vector3 p = center + new Vector3(n.x * radius, n.y * radius * heightScale, n.z * radius);
                    Vector3 sn = new Vector3(n.x, n.y / Max(0.25f, heightScale), n.z).normalized;
                    AddVert(p, sn, new Vector2(u * 2f, v), col);
                }
            }
            int row = lon + 1;
            for (int y = 0; y < lat; y++)
            {
                for (int x = 0; x < lon; x++)
                {
                    int a = start + y * row + x;
                    int b = a + 1;
                    int c = a + row;
                    int d = c + 1;
                    Tri(a, c, d);
                    Tri(a, d, b);
                }
            }
        }

        public void Box(Vector3 pos, Vector3 size, Color col, Quaternion q = default)
        {
            if (q == default) q = Quaternion.identity;
            Vector3 hx = q * Vector3.right * (size.x * 0.5f);
            Vector3 hy = q * Vector3.up * (size.y * 0.5f);
            Vector3 hz = q * Vector3.forward * (size.z * 0.5f);
            Quad(pos + hx, hy, hz, q * Vector3.right, size.y, size.z, col);
            Quad(pos - hx, hz, hy, q * -Vector3.right, size.z, size.y, col);
            Quad(pos + hy, hz, hx, q * Vector3.up, size.z, size.x, col);
            Quad(pos - hy, hx, hz, q * -Vector3.up, size.x, size.z, col);
            Quad(pos + hz, hx, hy, q * Vector3.forward, size.x, size.y, col);
            Quad(pos - hz, hy, hx, q * -Vector3.forward, size.y, size.x, col);
        }

        public void Quad(Vector3 center, Vector3 uVec, Vector3 vVec, Vector3 normal, float uScale, float vScale, Color col)
        {
            int i0 = AddVert(center - uVec - vVec, normal, new Vector2(0, 0), col);
            int i1 = AddVert(center + uVec - vVec, normal, new Vector2(uScale * 0.35f, 0), col);
            int i2 = AddVert(center + uVec + vVec, normal, new Vector2(uScale * 0.35f, vScale * 0.35f), col);
            int i3 = AddVert(center - uVec + vVec, normal, new Vector2(0, vScale * 0.35f), col);
            Tri(i0, i1, i2);
            Tri(i0, i2, i3);
        }

        public void Beam(Vector3 a, Vector3 b, float width, Color col, float height = 0f)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.0001f) return;
            Quaternion q = Quaternion.LookRotation(d / len, Abs(d.y / len) > 0.98f ? Vector3.forward : Vector3.up);
            Box((a + b) * 0.5f, new Vector3(width, height <= 0f ? width : height, len), col, q);
        }

        /// <summary>
        /// High-detail angular fractured volcanic basalt rock / coastal boulder with crisp strata planes.
        /// </summary>
        public void OrganicBoulder(Vector3 pos, float rx, float ry, float rz, Color col, int seed, int lon = 16, int lat = 10)
        {
            int start = verts.Count;
            float s1 = (seed % 97) * 0.37f;
            float s2 = ((seed / 7) % 89) * 0.43f;
            for (int y = 0; y <= lat; y++)
            {
                float v = y / (float)lat;
                float phi = (v - 0.5f) * PI;
                float cp = Cos(phi), sp = Sin(phi);
                for (int x = 0; x <= lon; x++)
                {
                    float u = x / (float)lon;
                    float th = u * PI * 2f;
                    Vector3 dir = new Vector3(cp * Cos(th), sp, cp * Sin(th));
                    float n1 = PerlinNoise(dir.x * 2.4f + s1, dir.z * 2.4f + s2);
                    float ridge = 1f - Abs(PerlinNoise(dir.y * 4.2f + s2, (dir.x - dir.z) * 3.1f + s1) * 2f - 1f);
                    float disp = 0.64f + n1 * 0.42f + ridge * 0.34f;
                    float py = dir.y < 0f ? dir.y * 0.55f : dir.y;
                    Vector3 p = pos + new Vector3(dir.x * rx * disp, py * ry * disp, dir.z * rz * disp);
                    Color vc = col * Lerp(0.58f, 1.12f, Clamp01(v * 0.72f + ridge * 0.4f));
                    vc.a = 1f;
                    AddVert(p, dir, new Vector2(u * 2.5f, v * 2.5f), vc);
                }
            }
            int row = lon + 1;
            for (int y = 0; y < lat; y++)
            {
                for (int x = 0; x < lon; x++)
                {
                    int a = start + y * row + x;
                    int b = a + 1;
                    int c = a + row;
                    int d = c + 1;
                    Tri(a, c, d);
                    Tri(a, d, b);
                }
            }
        }

        public void LoftSection(Vector3[][] rings, Color col)
        {
            if (rings.Length < 2) return;
            int n = rings[0].Length;
            int start = verts.Count;

            for (int r = 0; r < rings.Length; r++)
            {
                float v = r / (float)(rings.Length - 1);
                for (int i = 0; i < n; i++)
                {
                    float u = i / (float)(n - 1);
                    AddVert(rings[r][i], Vector3.up, new Vector2(u * 2.2f, v * 3.4f), col);
                }
            }

            for (int r = 0; r < rings.Length - 1; r++)
            {
                for (int i = 0; i < n - 1; i++)
                {
                    int a = start + r * n + i;
                    int b = a + 1;
                    int c = a + n;
                    int d = c + 1;
                    Tri(a, c, d);
                    Tri(a, d, b);
                }
            }
        }

        public Mesh BuildMesh(string name, bool recalculateNormals = false)
        {
            var mesh = new Mesh
            {
                name = name,
                indexFormat = verts.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            if (recalculateNormals) mesh.RecalculateNormals();
            else mesh.SetNormals(norms);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        public GameObject CreateObject(string name, Material mat, Transform parent, bool castShadows = true, bool recalcNormals = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = BuildMesh(name, recalcNormals);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        /// <summary>
        /// Derives crisp 1024px tangent-space Sobel normal map AND roughness/AO mask from any photographic albedo texture.
        /// </summary>
        public static void DerivePbrMaps(Texture2D src, float normalStrength, out Texture2D normalMap, out Texture2D roughAoMap)
        {
            if (src == null)
            {
                var tmp = GenerateWeatheredSurface(512, 113, Color.gray, 0.55f);
                DerivePbrMaps(tmp, normalStrength, out normalMap, out roughAoMap);
                Object.Destroy(tmp);
                return;
            }

            int w = Min(1024, src.width);
            int h = Min(1024, src.height);

            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var readable = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            readable.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            readable.Apply(false, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            var px = readable.GetPixels32();
            Object.Destroy(readable);

            var lum = new float[w * h];
            for (int i = 0; i < px.Length; i++)
                lum[i] = (px[i].r * 0.299f + px[i].g * 0.587f + px[i].b * 0.114f) / 255f;

            float L(int x, int y) => lum[((y + h) % h) * w + ((x + w) % w)];

            var nPx = new Color[w * h];
            var rPx = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float tl = L(x - 1, y + 1), t = L(x, y + 1), tr = L(x + 1, y + 1);
                    float l = L(x - 1, y), c = L(x, y), r = L(x + 1, y);
                    float bl = L(x - 1, y - 1), b = L(x, y - 1), br = L(x + 1, y - 1);

                    float dx = (tr + 2f * r + br) - (tl + 2f * l + bl);
                    float dy = (tl + 2f * t + tr) - (bl + 2f * b + br);
                    Vector3 n = new Vector3(-dx * normalStrength, -dy * normalStrength, 1f).normalized;
                    nPx[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);

                    // Derive crevice AO (dark spots / recessed seams) & micro-roughness variation
                    float avg = (tl + t + tr + l + r + bl + b + br) * 0.125f;
                    float ao = Clamp01(0.55f + (c - avg) * 3.2f + c * 0.55f);
                    float edgeRough = Clamp01(Sqrt(dx * dx + dy * dy) * 2.4f);
                    float smoothness = Clamp01(0.72f - edgeRough * 0.45f - (1f - ao) * 0.35f);
                    rPx[y * w + x] = new Color(smoothness, ao, c, 1f);
                }
            }

            normalMap = new Texture2D(w, h, TextureFormat.RGBA32, true, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 16
            };
            normalMap.SetPixels(nPx);
            normalMap.Apply(true, true);

            roughAoMap = new Texture2D(w, h, TextureFormat.RGBA32, true, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 16
            };
            roughAoMap.SetPixels(rPx);
            roughAoMap.Apply(true, true);
        }

        public static Texture2D DeriveNormalMap(Texture2D src, float strength = 2.6f)
        {
            DerivePbrMaps(src, strength, out var n, out var r);
            Object.Destroy(r);
            return n;
        }

        public static Texture2D GenerateWeatheredSurface(int n, int seed, Color baseCol, float grit)
        {
            var px = new Color[n * n];
            float ox = (seed % 113) * 1.7f;
            float oy = ((seed / 5) % 97) * 2.3f;
            for (int y = 0; y < n; y++)
            {
                float v = y / (float)n;
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n;
                    float n1 = PerlinNoise(u * 7f + ox, v * 7f + oy);
                    float n2 = PerlinNoise(u * 23f + ox * 2f, v * 23f + oy * 2f);
                    float streak = PerlinNoise(u * 18f + ox, v * 3f + oy);
                    float wear = (n1 * 0.5f + n2 * 0.3f + streak * 0.2f - 0.5f) * grit;
                    float f = Clamp(1f + wear, 0.5f, 1.35f);
                    px[y * n + x] = new Color(Clamp01(baseCol.r * f), Clamp01(baseCol.g * f), Clamp01(baseCol.b * f), 1f);
                }
            }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            tex.SetPixels(px);
            tex.Apply(true, true);
            return tex;
        }
    }
}
