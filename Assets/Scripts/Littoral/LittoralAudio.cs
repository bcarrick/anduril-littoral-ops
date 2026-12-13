using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustfall.Littoral
{
    /// <summary>
    /// Procedural spatial coastal, underwater hydrophone, marine engine, and tactical acoustics engine.
    /// Zero external audio asset dependencies; dynamically crossfades between surface surf/wind and
    /// deep underwater hydrophone rumble + sonar pings based on live camera submersion.
    /// </summary>
    public sealed class LittoralAudio : MonoBehaviour
    {
        const int SampleRate = 22050;

        AudioSource surfLoop;
        AudioSource windLoop;
        AudioSource underwaterLoop;
        AudioSource boatEngine;
        AudioSource rotorLoop;
        AudioSource oneShotSrc;

        AudioClip sonarPingClip;
        AudioClip hullSlamClip;
        AudioClip launchRoarClip;
        AudioClip boomClip;
        AudioClip jamPulseClip;

        float sonarTimer = 3.5f;
        float slamCooldown;
        public bool muted;

        public void Initialize(Transform parent, Transform patrolBoat, Transform ghostX)
        {
            surfLoop = MakeLoop("SurfAmbience", parent, SynthesizeSurfClip(6.0f), 0.34f, false);
            windLoop = MakeLoop("CoastalWind", parent, SynthesizeWindClip(5.0f), 0.22f, false);
            underwaterLoop = MakeLoop("HydrophoneRumble", parent, SynthesizeUnderwaterClip(5.0f), 0.0f, false);

            if (patrolBoat != null)
            {
                boatEngine = MakeLoop("WispMarineEngine", patrolBoat, SynthesizeEngineClip(2.0f), 0.26f, true);
                boatEngine.minDistance = 8f;
                boatEngine.maxDistance = 120f;
            }
            if (ghostX != null)
            {
                rotorLoop = MakeLoop("GhostXRotor", ghostX, SynthesizeRotorClip(1.2f), 0.20f, true);
                rotorLoop.minDistance = 10f;
                rotorLoop.maxDistance = 160f;
            }

            oneShotSrc = new GameObject("TacticalOneShots").AddComponent<AudioSource>();
            oneShotSrc.transform.SetParent(parent, false);
            oneShotSrc.spatialBlend = 0f;
            oneShotSrc.playOnAwake = false;

            sonarPingClip = SynthesizeSonarPing();
            hullSlamClip = SynthesizeHullSlam();
            launchRoarClip = SynthesizeLaunchRoar();
            boomClip = SynthesizeImpactBoom();
            jamPulseClip = SynthesizeJamPulse();
        }

        AudioSource MakeLoop(string name, Transform parent, AudioClip clip, float vol, bool spatial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.volume = vol;
            src.spatialBlend = spatial ? 0.85f : 0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.Play();
            return src;
        }

        public void UpdateAcoustics(Camera cam, float dt, float seaState, float boatThrottleNorm, bool underwater, bool paused)
        {
            float master = (muted || paused) ? 0f : 1f;
            slamCooldown = Max(0f, slamCooldown - dt);

            float alt = cam != null ? Max(0f, cam.transform.position.y) : 10f;
            float surfProximity = Exp(-alt * 0.014f);
            float windBoost = Lerp(0.55f, 1.35f, Clamp01(alt / 70f)) * Lerp(0.75f, 1.35f, Clamp01(seaState * 0.75f));

            float uwTarget = underwater ? 1f : 0f;
            if (surfLoop != null)
                surfLoop.volume = Lerp(surfLoop.volume, (1f - uwTarget) * 0.36f * surfProximity * seaState * master, dt * 4f);
            if (windLoop != null)
                windLoop.volume = Lerp(windLoop.volume, (1f - uwTarget) * 0.22f * windBoost * master, dt * 4f);
            if (underwaterLoop != null)
                underwaterLoop.volume = Lerp(underwaterLoop.volume, uwTarget * 0.48f * master, dt * 4f);

            if (boatEngine != null)
            {
                boatEngine.pitch = Lerp(0.76f, 1.62f, Clamp01(boatThrottleNorm));
                boatEngine.volume = (1f - uwTarget * 0.65f) * Lerp(0.14f, 0.34f, Clamp01(boatThrottleNorm)) * master;
            }
            if (rotorLoop != null)
                rotorLoop.volume = (1f - uwTarget * 0.9f) * 0.22f * master;

            // Periodic authentic passive/active sonar ping when submerged underwater
            if (underwater && !muted && !paused)
            {
                sonarTimer -= dt;
                if (sonarTimer <= 0f)
                {
                    sonarTimer = 4.8f;
                    oneShotSrc.PlayOneShot(sonarPingClip, 0.30f);
                }
            }
        }

        public void PlayHullSlam(float strength)
        {
            if (muted || slamCooldown > 0f || oneShotSrc == null) return;
            slamCooldown = 0.85f;
            oneShotSrc.PlayOneShot(hullSlamClip, Clamp01(strength) * 0.45f);
        }

        public void PlayLaunchRoar()
        {
            if (muted || oneShotSrc == null) return;
            oneShotSrc.PlayOneShot(launchRoarClip, 0.48f);
        }

        public void PlayImpactBoom()
        {
            if (muted || oneShotSrc == null) return;
            oneShotSrc.PlayOneShot(boomClip, 0.52f);
        }

        public void PlayJamPulse()
        {
            if (muted || oneShotSrc == null) return;
            oneShotSrc.PlayOneShot(jamPulseClip, 0.32f);
        }

        // ---- Procedural Audio Synthesizers (Filtered Noise, Formants, Hydrophone Harmonics) ----

        static AudioClip SynthesizeSurfClip(float seconds)
        {
            int n = (int)(SampleRate * seconds);
            var data = new float[n];
            var rng = new System.Random(101);
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)n;
                // Smooth periodic swell surge envelope
                float swell = 0.55f + 0.45f * Sin(2f * PI * u) * 0.7f + 0.2f * Sin(4f * PI * u + 1.1f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 = Lerp(lp1, white, 0.08f + 0.09f * swell);
                lp2 = Lerp(lp2, lp1, 0.04f);
                float foamHiss = (lp1 - lp2) * 0.85f * swell;
                data[i] = Clamp((lp2 * 2.1f + foamHiss) * 0.45f, -0.95f, 0.95f);
            }
            return MakeClip("Surf", data);
        }

        static AudioClip SynthesizeWindClip(float seconds)
        {
            int n = (int)(SampleRate * seconds);
            var data = new float[n];
            var rng = new System.Random(202);
            float bp1 = 0f, bp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float gust = 0.65f + 0.35f * Sin(2f * PI * u + 0.7f);
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                bp1 = Lerp(bp1, w, 0.032f * gust);
                bp2 = Lerp(bp2, bp1, 0.012f);
                data[i] = Clamp((bp1 - bp2 * 0.65f) * 1.45f * gust, -0.9f, 0.9f);
            }
            return MakeClip("Wind", data);
        }

        static AudioClip SynthesizeUnderwaterClip(float seconds)
        {
            int n = (int)(SampleRate * seconds);
            var data = new float[n];
            var rng = new System.Random(303);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Lerp(lp, w, 0.014f);
                lp2 = Lerp(lp2, lp, 0.008f);
                float deepSub = Sin(2f * PI * 36f * t) * 0.09f + Sin(2f * PI * 54f * t) * 0.05f;
                data[i] = Clamp(lp2 * 3.8f + deepSub, -0.9f, 0.9f);
            }
            return MakeClip("Hydrophone", data);
        }

        static AudioClip SynthesizeEngineClip(float seconds)
        {
            int n = (int)(SampleRate * seconds);
            var data = new float[n];
            var rng = new System.Random(404);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Lerp(lp, w, 0.09f);
                // Twin diesel / waterjet fundamental + harmonics
                float throb = Sin(2f * PI * 42f * t) * 0.38f
                            + Sin(2f * PI * 84f * t) * 0.24f
                            + Sin(2f * PI * 126f * t) * 0.14f;
                data[i] = Clamp((throb + lp * 0.42f) * 0.55f, -0.95f, 0.95f);
            }
            return MakeClip("Engine", data);
        }

        static AudioClip SynthesizeRotorClip(float seconds)
        {
            int n = (int)(SampleRate * seconds);
            var data = new float[n];
            var rng = new System.Random(505);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float blade = Pow(0.5f + 0.5f * Sin(2f * PI * 11f * t), 3f);
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Lerp(lp, w, 0.12f);
                data[i] = Clamp((lp * (0.25f + 0.95f * blade) + Sin(2f * PI * 68f * t) * 0.18f * blade) * 0.55f, -0.9f, 0.9f);
            }
            return MakeClip("Rotor", data);
        }

        static AudioClip SynthesizeSonarPing()
        {
            int n = (int)(SampleRate * 1.85f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = SmoothStep(0f, 0.008f, t) * Exp(-t * 2.4f);
                float echo = t > 0.42f ? Exp(-(t - 0.42f) * 3.1f) * 0.32f : 0f;
                float tone = Sin(2f * PI * 1380f * t) * 0.72f + Sin(2f * PI * 2765f * t) * 0.18f;
                data[i] = tone * (env + echo) * 0.55f;
            }
            return MakeClip("SonarPing", data);
        }

        static AudioClip SynthesizeHullSlam()
        {
            int n = (int)(SampleRate * 0.75f);
            var data = new float[n];
            var rng = new System.Random(606);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float thump = Sin(2f * PI * Lerp(74f, 28f, Clamp01(t * 3.5f)) * t) * Exp(-t * 8.5f);
                float spray = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Lerp(lp, spray, 0.14f);
                float splash = lp * SmoothStep(0f, 0.04f, t) * Exp(-t * 4.2f);
                data[i] = Clamp((thump * 0.78f + splash * 0.65f) * 0.85f, -0.95f, 0.95f);
            }
            return MakeClip("HullSlam", data);
        }

        static AudioClip SynthesizeLaunchRoar()
        {
            int n = (int)(SampleRate * 1.9f);
            var data = new float[n];
            var rng = new System.Random(707);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = SmoothStep(0f, 0.08f, t) * Exp(-t * 1.45f);
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Lerp(lp, w, 0.22f);
                float jet = Sin(2f * PI * Lerp(220f, 780f, Clamp01(t * 0.8f)) * t) * 0.16f;
                data[i] = Clamp((lp * 1.4f + jet) * env * 0.75f, -0.95f, 0.95f);
            }
            return MakeClip("LaunchRoar", data);
        }

        static AudioClip SynthesizeImpactBoom()
        {
            int n = (int)(SampleRate * 1.6f);
            var data = new float[n];
            var rng = new System.Random(808);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float sub = Sin(2f * PI * Lerp(62f, 22f, Clamp01(t * 2f)) * t) * Exp(-t * 4.5f);
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Lerp(lp, w, 0.10f);
                data[i] = Clamp((sub * 0.85f + lp * 1.6f * Exp(-t * 2.6f)) * 0.85f, -0.95f, 0.95f);
            }
            return MakeClip("ImpactBoom", data);
        }

        static AudioClip SynthesizeJamPulse()
        {
            int n = (int)(SampleRate * 0.65f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = SmoothStep(0f, 0.03f, t) * (1f - SmoothStep(0.45f, 0.65f, t));
                float mod = Sin(2f * PI * (310f + 160f * Sin(2f * PI * 18f * t)) * t);
                data[i] = mod * env * 0.35f;
            }
            return MakeClip("JamPulse", data);
        }

        static AudioClip MakeClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
