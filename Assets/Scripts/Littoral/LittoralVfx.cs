using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustfall.Littoral
{
    /// <summary>
    /// High-craft URP maritime & tactical particle VFX (using bundled Plume shader):
    /// - Dynamic port/starboard bow sea-spray bursts driven by vessel speed & wave-slam pitch
    /// - Stern prop-wash mist ribbon behind the Wisp patrol vessel
    /// - Rocky shoreline & breakwater breaking-surf spray plumes
    /// - Roadrunner-M vertical launch exhaust smoke trails
    /// </summary>
    public sealed class LittoralVfx : MonoBehaviour
    {
        Texture2D mistTex;
        Material sprayMat;
        Material smokeMat;

        ParticleSystem bowPortSpray, bowStbdSpray, sternMist, stormRain;
        readonly List<ParticleSystem> surfPlumes = new List<ParticleSystem>();
        float lastBowY;

        public void Initialize(Transform parent, Transform patrolBoat)
        {
            mistTex = BuildSoftMistTexture(128);
            var sh = Resources.Load<Shader>("Plume");

            sprayMat = new Material(sh);
            sprayMat.mainTexture = mistTex;
            sprayMat.SetFloat("_Dst", 10f); // SrcAlpha OneMinusSrcAlpha

            smokeMat = new Material(sh);
            smokeMat.mainTexture = mistTex;
            smokeMat.SetFloat("_Dst", 10f);

            if (patrolBoat != null)
            {
                bowPortSpray = CreateBowEmitter("BowSprayPort", patrolBoat, new Vector3(-1.15f, 0.85f, 4.9f), new Vector3(-1.35f, 1.15f, -0.5f));
                bowStbdSpray = CreateBowEmitter("BowSprayStbd", patrolBoat, new Vector3( 1.15f, 0.85f, 4.9f), new Vector3( 1.35f, 1.15f, -0.5f));
                sternMist = CreateSternMist("SternWakeMist", patrolBoat, new Vector3(0f, 0.35f, -6.6f));
                lastBowY = patrolBoat.position.y;
            }

            CreateShorelineSurfPlumes(parent);
            stormRain = CreateStormRain(parent);
        }

        ParticleSystem CreateStormRain(Transform parent)
        {
            var go = new GameObject("StormRainStreaks");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.85f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.06f);
            main.startColor = new Color(0.68f, 0.76f, 0.84f, 0.26f);
            main.maxParticles = 1400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-5.5f);
            vel.y = new ParticleSystem.MinMaxCurve(-34f);
            vel.z = new ParticleSystem.MinMaxCurve(-3.2f);

            var em = ps.emission;
            em.rateOverTime = 950f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(38f, 12f, 38f);

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.velocityScale = 0.045f;
            rend.lengthScale = 3.2f;
            rend.sharedMaterial = sprayMat;
            return ps;
        }

        ParticleSystem CreateBowEmitter(string name, Transform boat, Vector3 localPos, Vector3 localVel)
        {
            var go = new GameObject(name);
            go.transform.SetParent(boat, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.LookRotation(localVel.normalized, Vector3.up);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.65f);
            main.startColor = new Color(0.86f, 0.91f, 0.94f, 0.42f);
            main.gravityModifier = 0.85f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 240;

            var em = ps.emission;
            em.rateOverTime = 24f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 26f;
            shape.radius = 0.35f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.45f), new Keyframe(0.45f, 1.2f), new Keyframe(1f, 1.8f)));

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.92f, 0.95f, 0.97f), 0f), new GradientColorKey(new Color(0.75f, 0.82f, 0.86f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.44f, 0.18f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = grad;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = sprayMat;
            return ps;
        }

        ParticleSystem CreateSternMist(string name, Transform boat, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(boat, false);
            go.transform.localPosition = localPos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
            main.startColor = new Color(0.84f, 0.90f, 0.93f, 0.28f);
            main.gravityModifier = 0.12f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 180;

            var em = ps.emission;
            em.rateOverTime = 22f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.8f, 0.3f, 0.6f);

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.9f, 0.94f, 0.96f), 0f), new GradientColorKey(new Color(0.7f, 0.78f, 0.82f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.32f, 0.2f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = grad;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = sprayMat;
            return ps;
        }

        void CreateShorelineSurfPlumes(Transform parent)
        {
            var surfRoot = new GameObject("ShorelineSurfSpray").transform;
            surfRoot.SetParent(parent, false);

            // Place breaking surf spray plumes along the rocky breakwater & headland waterline
            Vector3[] spots =
            {
                new Vector3(-52f, 0.4f, 38f),
                new Vector3(-47f, 0.4f, 24f),
                new Vector3(-56f, 0.4f, 52f),
                new Vector3(-72f, 0.4f, 18f),
                new Vector3(-4f,  0.4f, -34f),
                new Vector3(18f,  0.4f, -44f),
                new Vector3(44f,  0.4f, -58f)
            };

            for (int i = 0; i < spots.Length; i++)
            {
                var go = new GameObject("SurfPlume_" + i);
                go.transform.SetParent(surfRoot, false);
                go.transform.position = spots[i];

                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3.0f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.4f);
                main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 4.2f);
                main.startColor = new Color(0.84f, 0.89f, 0.92f, 0.24f);
                main.gravityModifier = 0.28f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 80;

                var em = ps.emission;
                em.rateOverTime = 7.5f;

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Hemisphere;
                shape.radius = 2.8f;

                var colOverLife = ps.colorOverLifetime;
                colOverLife.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(new Color(0.88f, 0.92f, 0.94f), 0f), new GradientColorKey(new Color(0.68f, 0.74f, 0.78f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.28f, 0.24f), new GradientAlphaKey(0f, 1f) }
                );
                colOverLife.color = grad;

                var rend = go.GetComponent<ParticleSystemRenderer>();
                rend.sharedMaterial = sprayMat;
                surfPlumes.Add(ps);
            }
        }

        public void AttachExhaustTrail(Transform projectile)
        {
            if (projectile == null || smokeMat == null) return;
            var go = new GameObject("TurbineExhaustTrail");
            go.transform.SetParent(projectile, false);
            go.transform.localPosition = new Vector3(0f, 0f, -1.3f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = 1.5f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 1.45f);
            main.startColor = new Color(0.78f, 0.76f, 0.72f, 0.48f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 140;

            var em = ps.emission;
            em.rateOverTime = 55f;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1.0f, 0.78f, 0.45f), 0f), new GradientColorKey(new Color(0.55f, 0.56f, 0.58f), 0.25f), new GradientColorKey(new Color(0.42f, 0.45f, 0.48f), 1f) },
                new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0.38f, 0.35f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = grad;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = smokeMat;
        }

        public void UpdateVfx(Camera cam, Transform patrolBoat, float dt, float speedNorm, float seaState, float rainAmount, bool underwater, int thermalMode, LittoralAudio audio)
        {
            bool visible = thermalMode == 0;
            if (stormRain != null && cam != null)
            {
                bool rainOn = visible && !underwater && rainAmount > 0.1f;
                stormRain.transform.position = cam.transform.position + cam.transform.forward * 12f + Vector3.up * 12f;
                var re = stormRain.emission;
                re.rateOverTime = rainOn ? 1100f * rainAmount : 0f;
            }
            if (patrolBoat != null && bowPortSpray != null && bowStbdSpray != null && sternMist != null)
            {
                Vector3 bowWorld = patrolBoat.TransformPoint(new Vector3(0f, 0.2f, 5.8f));
                float bowDropVel = dt > 0.001f ? (lastBowY - bowWorld.y) / dt : 0f;
                lastBowY = bowWorld.y;

                // Trigger dramatic bow-slam spray burst & hull thump when bow plunges into a trough at speed!
                bool slam = bowDropVel > 1.35f && speedNorm > 0.35f;
                if (slam && visible)
                {
                    int burst = Clamp((int)(bowDropVel * speedNorm * 14f), 8, 28);
                    bowPortSpray.Emit(burst);
                    bowStbdSpray.Emit(burst);
                    audio?.PlayHullSlam(Clamp01(bowDropVel * 0.32f * speedNorm));
                }

                float sprayRate = visible ? Lerp(4f, 42f, Clamp01(speedNorm)) * seaState : 0f;
                var ep = bowPortSpray.emission; ep.rateOverTime = sprayRate;
                var es = bowStbdSpray.emission; es.rateOverTime = sprayRate;
                var em = sternMist.emission; em.rateOverTime = visible ? Lerp(3f, 34f, Clamp01(speedNorm)) : 0f;
            }

            float surfRate = visible ? 6.5f * seaState : 0f;
            foreach (var p in surfPlumes)
            {
                if (p == null) continue;
                var em = p.emission;
                em.rateOverTime = surfRate;
            }
        }

        static Texture2D BuildSoftMistTexture(int n)
        {
            var px = new Color[n * n];
            float half = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Sqrt(dx * dx + dy * dy);
                    float radial = Clamp01(1f - r);
                    float noise = PerlinNoise(x * 0.08f + 4.3f, y * 0.08f + 9.1f) * 0.65f
                                + PerlinNoise(x * 0.19f + 12.7f, y * 0.19f + 2.4f) * 0.35f;
                    float a = Pow(radial, 1.55f) * Lerp(0.55f, 1.25f, noise);
                    px[y * n + x] = new Color(1f, 1f, 1f, Clamp01(a));
                }
            }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            tex.SetPixels(px);
            tex.Apply(true, true);
            return tex;
        }

        void OnDestroy()
        {
            if (mistTex) Destroy(mistTex);
            if (sprayMat) Destroy(sprayMat);
            if (smokeMat) Destroy(smokeMat);
        }
    }
}
