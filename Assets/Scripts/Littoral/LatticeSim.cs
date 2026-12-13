using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustfall.Littoral
{
    public enum Domain { Air, Land, Sea, Undersea }
    public enum Faction { Friendly, Hostile, Neutral }
    public enum TrackState { Unknown, Suspect, Hostile, Friendly }
    public enum TaskKind { Track, Jam, Intercept, RTB }
    public enum TaskStatus { Queued, Executing, Succeeded, Failed, Cancelled }

    public sealed class SimEntity
    {
        public string id;
        public string displayName;
        public string classification;
        public Faction faction;
        public Domain domain;
        public Transform tr;
        public Vector3 position;
        public Vector3 velocity;
        public float hp;
        public float maxHp;
        public float speed;
        public bool jammable;
        public bool jammed;
        public float jamTimer;
        public bool alive = true;
        public float thermalSignature = 0.7f;
    }

    public sealed class FusedTrack
    {
        public string trackId;
        public SimEntity entity;
        public TrackState state = TrackState.Unknown;
        public float confidence;
        public string sourceSensor = "WISP IR";
        public float lastSeenTime;
        public bool authPending;
        public bool authorized;
    }

    public sealed class ActiveTask
    {
        public string id;
        public TaskKind kind;
        public string assetName;
        public FusedTrack target;
        public TaskStatus status = TaskStatus.Executing;
        public float elapsed;
        public float duration;
        public Transform projectile;
        public Vector3 origin;
    }

    public sealed class SplashFx
    {
        public Transform tr;
        public float age;
        public float maxAge;
        public Vector3 velocity;
        public float startScale;
        public float endScale;
    }

    /// <summary>
    /// Core Lattice Autonomous Defense Simulation:
    /// EntityRegistry + SensorSystem + TrackFusion + TaskManager + AuthorizationGate + AdversaryDirector.
    /// </summary>
    public sealed class LatticeSim
    {
        public readonly List<SimEntity> friendlies = new List<SimEntity>();
        public readonly List<SimEntity> hostiles = new List<SimEntity>();
        public readonly List<FusedTrack> tracks = new List<FusedTrack>();
        public readonly List<ActiveTask> tasks = new List<ActiveTask>();
        public readonly List<SplashFx> effects = new List<SplashFx>();

        public int wave = 1;
        public int commandPoints = 28;
        public int threatsDefeated;
        public int baseIntegrity = 100;
        public bool autoEngageRoe;
        public string lastEvent = "LATTICE MESH ONLINE · PASSIVE SENSORS ACTIVE";

        Transform root;
        LittoralEnvironment env;
        LittoralWater water;
        Material warmMat, steelMat, fxMat;
        float simTime;
        float waveTimer = 2.0f;
        int nextTrackNum = 101;
        int nextTaskNum = 1;

        public Transform patrolBoat, patrolCamAnchor, sentryHead, ghostX, ghostRotor, diveLD, diveXL, seabedSentry, roadrunnerNest, pulsarEW;
        Vector3 patrolHeading = Vector3.forward;

        // First-person Wisp Patrol Vessel Helm State
        public bool manualHelm;
        public float helmThrottle = 0.55f;
        public float helmSpeedMps = 8.5f;
        public float helmHeadingDeg = 38f;
        public float helmRudder;
        Vector3 manualBoatPos = new Vector3(44f, 0f, 44f);
        public float BoatSpeedNorm => Clamp01(Abs(helmSpeedMps) / 18f);
        public float BoatKnots => helmSpeedMps * 1.94384f;

        LittoralAudio audioSys;
        LittoralVfx vfxSys;

        public void BindFx(LittoralAudio audio, LittoralVfx vfx)
        {
            audioSys = audio;
            vfxSys = vfx;
        }

        public void SetManualHelm(bool enable)
        {
            if (manualHelm == enable) return;
            manualHelm = enable;
            if (enable && patrolBoat != null)
            {
                manualBoatPos = new Vector3(patrolBoat.position.x, 0f, patrolBoat.position.z);
                helmHeadingDeg = patrolBoat.eulerAngles.y;
                helmThrottle = 0.55f;
                helmSpeedMps = 9.5f;
                lastEvent = "WISP-01 HELM ENGAGED · W/S THROTTLE · A/D RUDDER · SHIFT FLANK";
            }
            else
            {
                lastEvent = "WISP-01 AUTONOMOUS PATROL RESUMED";
            }
        }

        public void StepHelmInputs(float dt, float throttleAxis, float steerAxis, bool flankBoost)
        {
            if (!manualHelm) return;
            if (Abs(throttleAxis) > 0.01f)
                helmThrottle = Clamp(helmThrottle + throttleAxis * dt * 0.85f, -0.35f, 1.0f);
            helmRudder = Lerp(helmRudder, steerAxis, dt * 5.5f);

            float maxSpd = flankBoost ? 19.5f : 14.0f; // ~38 kts flank / ~27 kts cruise
            float targetSpd = helmThrottle * maxSpd;
            helmSpeedMps = Lerp(helmSpeedMps, targetSpd, dt * 1.45f);

            // Rudder authority scales realistically with water flow past hull/jets
            float turnRate = Lerp(16f, 44f, Clamp01(Abs(helmSpeedMps) / 10f)) * (helmSpeedMps >= -0.2f ? 1f : -0.7f);
            helmHeadingDeg = (helmHeadingDeg + helmRudder * turnRate * dt + 360f) % 360f;

            Vector3 fwd = new Vector3(Sin(helmHeadingDeg * Deg2Rad), 0f, Cos(helmHeadingDeg * Deg2Rad));
            Vector3 nextPos = manualBoatPos + fwd * (helmSpeedMps * dt);

            // Water depth & harbor quay collision guard so the boat cannot clip into concrete piers or rocks
            bool hitsPier = nextPos.x > -44f && nextPos.x < -1.5f && nextPos.z > -42f && nextPos.z < 31f;
            float depthAhead = LittoralEnvironment.SampleTerrainHeight(nextPos.x + fwd.x * 6f, nextPos.z + fwd.z * 6f);
            bool tooShallow = depthAhead > -1.35f;
            if (!hitsPier && !tooShallow && nextPos.magnitude < 540f)
            {
                manualBoatPos = nextPos;
            }
            else
            {
                helmSpeedMps *= 0.45f;
                helmHeadingDeg = (helmHeadingDeg + (helmRudder >= 0f ? 28f : -28f) * dt + 360f) % 360f;
            }
        }

        public void Initialize(Transform parent, LittoralEnvironment environment, LittoralWater ocean)
        {
            root = new GameObject("LatticeEntities").transform;
            root.SetParent(parent, false);
            env = environment;
            water = ocean;
            warmMat = env.warmHardwareMat;
            steelMat = env.paintedHardwareMat;

            fxMat = new Material(Resources.Load<Shader>("Plume"));

            DeployFriendlyAssets();
            SpawnOpeningContacts();
        }

        void DeployFriendlyAssets()
        {
            // 1. Wisp Patrol Vessel cruising offshore in open swells
            var boatObj = LittoralModels.CreateWispPatrolBoat(warmMat, root, out patrolCamAnchor);
            patrolBoat = boatObj.transform;
            patrolBoat.position = new Vector3(36f, 0f, 34f);
            AddFriendly("WISP-01", "Wisp Patrol Craft", "Surface Vessel > Autonomous Sensor Boat", Domain.Sea, patrolBoat, 300);

            // 2. Hilltop Maritime Sentry Tower overlooking the bay & strait
            Vector3 sentryPos = env.FobCenter + new Vector3(14f, 0f, 16f);
            sentryPos.y = LittoralEnvironment.SampleTerrainHeight(sentryPos.x, sentryPos.z);
            var sentryObj = LittoralModels.CreateSentryTower(steelMat, root, out sentryHead);
            sentryObj.transform.position = sentryPos;
            AddFriendly("SENTRY-01", "Maritime Sentry", "Fixed Sensor > EO/IR + Radar Tower", Domain.Land, sentryObj.transform, 200);

            // 3. Secondary Sentry on the rocky breakwater spur
            Vector3 spurPos = new Vector3(-58f, LittoralEnvironment.SampleTerrainHeight(-58f, 12f), 12f);
            var sentry2 = LittoralModels.CreateSentryTower(steelMat, root, out _);
            sentry2.transform.position = spurPos;
            AddFriendly("SENTRY-02", "Breakwater Sentry", "Fixed Sensor > Coastal Tower", Domain.Land, sentry2.transform, 200);

            // 4. Pulsar-L Electronic Warfare unit at FOB
            Vector3 pulsarPos = env.FobCenter + new Vector3(-2f, 0f, 14f);
            pulsarPos.y = LittoralEnvironment.SampleTerrainHeight(pulsarPos.x, pulsarPos.z);
            pulsarEW = LittoralModels.CreatePulsarEW(steelMat, root).transform;
            pulsarEW.position = pulsarPos;
            AddFriendly("PULSAR-01", "Pulsar-L EW", "Electronic Warfare > RF Denial", Domain.Land, pulsarEW, 150);

            // 5. Roadrunner Nest launcher beside FOB helipad
            Vector3 nestPos = env.FobCenter + new Vector3(16f, 0f, -4f);
            nestPos.y = LittoralEnvironment.SampleTerrainHeight(nestPos.x, nestPos.z);
            roadrunnerNest = LittoralModels.CreateRoadrunnerNest(steelMat, root).transform;
            roadrunnerNest.position = nestPos;
            AddFriendly("NEST-01", "Roadrunner Nest", "Interceptor > Twin-Jet VTOL Launcher", Domain.Land, roadrunnerNest, 240);

            // 6. Ghost-X ISR rotorcraft orbiting above harbor & headland
            var gx = LittoralModels.CreateGhostX(warmMat, root, out ghostRotor);
            ghostX = gx.transform;
            ghostX.position = new Vector3(12f, 44f, 18f);
            AddFriendly("GHOST-X1", "Ghost-X ISR", "Air Vehicle > Group 2 Rotorcraft", Domain.Air, ghostX, 120);

            // 7. Dive-XL extra-large AUV moored beside the harbor crane quay
            diveXL = LittoralModels.CreateDiveXL(steelMat, root).transform;
            diveXL.position = new Vector3(2.8f, -0.35f, 8f);
            AddFriendly("DIVE-XL1", "Dive-XL XLAUV", "Subsurface > Extra-Large AUV", Domain.Undersea, diveXL, 400);

            // 8. Dive-LD actively patrolling the deep subsea cable canyon
            diveLD = LittoralModels.CreateDiveLD(warmMat, root).transform;
            Vector3 canyonPt = env.SubseaCableMid;
            diveLD.position = new Vector3(canyonPt.x - 4f, canyonPt.y + 4.8f, canyonPt.z - 12f);
            AddFriendly("DIVE-LD1", "Dive-LD Survey", "Subsurface > Autonomous UUV", Domain.Undersea, diveLD, 220);

            // 9. Seabed Sentry resting directly on the rocky ocean floor next to the armored cable
            seabedSentry = LittoralModels.CreateSeabedSentry(steelMat, root).transform;
            float sbY = LittoralEnvironment.SampleTerrainHeight(44f, 88f);
            seabedSentry.position = new Vector3(44f, sbY, 88f);
            seabedSentry.rotation = Quaternion.Euler(0f, 28f, 0f);
            AddFriendly("SEABED-01", "Seabed Sentry", "Subsurface > Passive Acoustic Node", Domain.Undersea, seabedSentry, 300);
        }

        void AddFriendly(string id, string name, string cls, Domain dom, Transform tr, float hp)
        {
            friendlies.Add(new SimEntity
            {
                id = id,
                displayName = name,
                classification = cls,
                faction = Faction.Friendly,
                domain = dom,
                tr = tr,
                position = tr.position,
                hp = hp,
                maxHp = hp
            });
        }

        void SpawnOpeningContacts()
        {
            // Immediate multi-domain coastal threats so the theater feels alive from frame 1!
            SpawnBarbUSV(new Vector3(145f, 0f, 165f));
            SpawnBarbUSV(new Vector3(172f, 0f, 122f));
            SpawnLampreySub(new Vector3(68f, -18f, 134f));
            SpawnAerialThreat(new Vector3(210f, 38f, 145f), false);
        }

        public void SpawnBarbUSV(Vector3 pos)
        {
            var go = LittoralModels.CreateHostileBarbUSV(warmMat, root);
            go.transform.position = pos;
            var e = new SimEntity
            {
                id = "TRK-" + nextTrackNum++,
                displayName = "Barb USV",
                classification = "Surface Vessel > Fast Attack Craft",
                faction = Faction.Hostile,
                domain = Domain.Sea,
                tr = go.transform,
                position = pos,
                hp = 100f,
                maxHp = 100f,
                speed = 11.5f,
                jammable = true,
                thermalSignature = 0.94f
            };
            hostiles.Add(e);
            RegisterTrack(e, "WISP IR");
        }

        public void SpawnLampreySub(Vector3 pos)
        {
            var go = LittoralModels.CreateHostileLampreySub(warmMat, root);
            go.transform.position = pos;
            var e = new SimEntity
            {
                id = "TRK-" + nextTrackNum++,
                displayName = "Lamprey Sub",
                classification = "Subsurface > Midget Submarine",
                faction = Faction.Hostile,
                domain = Domain.Undersea,
                tr = go.transform,
                position = pos,
                hp = 160f,
                maxHp = 160f,
                speed = 3.2f,
                jammable = false,
                thermalSignature = 0.72f
            };
            hostiles.Add(e);
            RegisterTrack(e, "SEABED SENTRY ACOUSTIC");
        }

        public void SpawnAerialThreat(Vector3 pos, bool cruiseMissile)
        {
            var go = LittoralModels.CreateHostileAerialThreat(warmMat, root, cruiseMissile);
            go.transform.position = pos;
            var e = new SimEntity
            {
                id = "TRK-" + nextTrackNum++,
                displayName = cruiseMissile ? "Spear Cruise" : "Kestrel UAS",
                classification = cruiseMissile ? "Air Vehicle > Sea-Skimming Missile" : "Air Vehicle > Group 3 OWA",
                faction = Faction.Hostile,
                domain = Domain.Air,
                tr = go.transform,
                position = pos,
                hp = cruiseMissile ? 75f : 60f,
                maxHp = cruiseMissile ? 75f : 60f,
                speed = cruiseMissile ? 28f : 15f,
                jammable = !cruiseMissile,
                thermalSignature = 0.98f
            };
            hostiles.Add(e);
            RegisterTrack(e, "SENTRY EO/RADAR");
        }

        void RegisterTrack(SimEntity e, string source)
        {
            tracks.Add(new FusedTrack
            {
                trackId = e.id,
                entity = e,
                state = TrackState.Suspect,
                confidence = 0.58f,
                sourceSensor = source,
                lastSeenTime = simTime,
                authPending = false
            });
        }

        public void UpdateSimulation(float dt)
        {
            simTime += dt;
            water.ClearWakes();

            UpdateFriendlyMotion(dt);
            UpdateHostilesAndSensors(dt);
            UpdateTasks(dt);
            UpdateEffects(dt);
            UpdateWaveDirector(dt);
        }

        void UpdateFriendlyMotion(float dt)
        {
            // 1. Wisp Patrol Vessel: real multi-point Gerstner buoyancy (manual helm OR autonomous offshore patrol)
            if (patrolBoat != null)
            {
                Vector3 targetPos;
                float rollBias = 0f;
                float trimPitch = 0f;

                if (manualHelm)
                {
                    targetPos = manualBoatPos;
                    patrolHeading = new Vector3(Sin(helmHeadingDeg * Deg2Rad), 0f, Cos(helmHeadingDeg * Deg2Rad));
                    // Realistic planing bow-rise at high speed & lean into turns
                    trimPitch = -Clamp01(helmSpeedMps / 16f) * 5.2f;
                    rollBias = -helmRudder * Clamp01(Abs(helmSpeedMps) / 14f) * 11.5f;
                }
                else
                {
                    float circuitAngle = simTime * 0.105f + 0.45f;
                    targetPos = new Vector3(44f + Cos(circuitAngle) * 34f, 0f, 44f + Sin(circuitAngle) * 28f);
                    Vector3 nextPos = new Vector3(44f + Cos(circuitAngle + 0.05f) * 34f, 0f, 44f + Sin(circuitAngle + 0.05f) * 28f);
                    patrolHeading = (nextPos - targetPos).normalized;
                    helmSpeedMps = 9.2f;
                    helmThrottle = 0.62f;
                    helmHeadingDeg = Atan2(patrolHeading.x, patrolHeading.z) * Rad2Deg;
                }

                // 4-point hydrodynamic buoyancy sampling (bow, stern, port, starboard)
                Vector3 right = Vector3.Cross(Vector3.up, patrolHeading).normalized;
                float hBow   = water.SampleWave(targetPos.x + patrolHeading.x * 5.2f, targetPos.z + patrolHeading.z * 5.2f, out _);
                float hStern = water.SampleWave(targetPos.x - patrolHeading.x * 5.2f, targetPos.z - patrolHeading.z * 5.2f, out _);
                float hPort  = water.SampleWave(targetPos.x - right.x * 1.9f, targetPos.z - right.z * 1.9f, out _);
                float hStbd  = water.SampleWave(targetPos.x + right.x * 1.9f, targetPos.z + right.z * 1.9f, out _);
                float heave  = (hBow + hStern + hPort + hStbd) * 0.25f;

                float pitch = Atan2(hStern - hBow, 10.4f) * Rad2Deg * 0.85f + trimPitch;
                float roll  = Atan2(hPort - hStbd, 3.8f) * Rad2Deg * 0.80f + rollBias;

                patrolBoat.position = new Vector3(targetPos.x, heave - 0.14f, targetPos.z);
                patrolBoat.rotation = Quaternion.LookRotation(patrolHeading, Vector3.up) * Quaternion.Euler(pitch, 0f, roll);
                water.RegisterWake(patrolBoat.position, patrolHeading, Max(0.15f, BoatSpeedNorm), Lerp(16f, 52f, BoatSpeedNorm), 2.5f);
            }

            // 2. Dive-XL gently heaving in sheltered harbor beside pier crane
            if (diveXL != null)
            {
                float h = water.SampleWave(diveXL.position.x, diveXL.position.z, out Vector3 n);
                diveXL.position = new Vector3(2.8f, h - 0.55f, 8f);
                diveXL.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, n, 0.35f));
            }

            // 3. Sentry head continuous 360° maritime sweep
            if (sentryHead != null)
                sentryHead.localRotation = Quaternion.Euler(0f, simTime * 28f, 0f);

            // 4. Ghost-X ISR orbit over harbor & strait + high-RPM rotor
            if (ghostX != null)
            {
                float ga = simTime * 0.24f;
                Vector3 gp = new Vector3(18f + Cos(ga) * 58f, 38f + Sin(simTime * 0.45f) * 2.5f, 24f + Sin(ga) * 52f);
                Vector3 gpNext = new Vector3(18f + Cos(ga + 0.04f) * 58f, 38f, 24f + Sin(ga + 0.04f) * 52f);
                Vector3 fwd = (gpNext - gp).normalized;
                ghostX.position = gp;
                ghostX.rotation = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(6f, 0f, -14f);
            }
            if (ghostRotor != null)
                ghostRotor.Rotate(0f, dt * 1450f, 0f, Space.Self);

            // 5. Dive-LD smooth underwater patrol along the rocky subsea cable canyon
            if (diveLD != null)
            {
                float u = 0.5f + 0.42f * Sin(simTime * 0.11f);
                float z = Lerp(54f, 128f, u);
                float x = Lerp(28f, 62f, u) + Sin(u * PI * 2.2f) * 6.5f;
                float uNext = 0.5f + 0.42f * Sin((simTime + 0.15f) * 0.11f);
                float zn = Lerp(54f, 128f, uNext);
                float xn = Lerp(28f, 62f, uNext) + Sin(uNext * PI * 2.2f) * 6.5f;

                float floorY = LittoralEnvironment.SampleTerrainHeight(x, z);
                Vector3 pos = new Vector3(x, Min(-5.5f, floorY + 4.4f), z);
                Vector3 next = new Vector3(xn, Min(-5.5f, LittoralEnvironment.SampleTerrainHeight(xn, zn) + 4.4f), zn);
                Vector3 dir = (next - pos).normalized;
                if (dir.sqrMagnitude > 0.001f)
                    diveLD.rotation = Quaternion.Slerp(diveLD.rotation, Quaternion.LookRotation(dir, Vector3.up), dt * 3f);
                diveLD.position = pos;
            }

            foreach (var f in friendlies)
                if (f.tr != null) f.position = f.tr.position;
        }

        void UpdateHostilesAndSensors(float dt)
        {
            Vector3 harborTarget = env.PierCenter;
            Vector3 cableTarget = env.SubseaCableMid;

            for (int i = hostiles.Count - 1; i >= 0; i--)
            {
                var h = hostiles[i];
                if (!h.alive || h.tr == null) continue;

                if (h.jammed)
                {
                    h.jamTimer -= dt;
                    if (h.jamTimer <= 0f) h.jammed = false;
                }

                Vector3 dest = h.domain == Domain.Undersea ? cableTarget : harborTarget;
                Vector3 toDest = dest - h.position;
                toDest.y = 0f;
                float dHoriz = toDest.magnitude;
                Vector3 dir = dHoriz > 0.1f ? toDest / dHoriz : Vector3.forward;

                float spd = h.jammed ? h.speed * 0.22f : h.speed;
                if (h.domain == Domain.Sea)
                {
                    // Carve weaving attack approach across real swells + register Kelvin wake!
                    Vector3 right = Vector3.Cross(Vector3.up, dir);
                    Vector3 moveDir = (dir + right * Sin(simTime * 0.55f + i * 2.1f) * 0.35f).normalized;
                    h.position += moveDir * (spd * dt);
                    float wy = water.SampleWave(h.position.x, h.position.z, out Vector3 wn);
                    h.position.y = wy - 0.12f;
                    h.velocity = moveDir * spd;
                    h.tr.position = h.position;
                    h.tr.rotation = Quaternion.LookRotation(moveDir, Vector3.Lerp(Vector3.up, wn, 0.55f));
                    water.RegisterWake(h.position, moveDir, h.jammed ? 0.25f : 0.95f, 32f, 1.5f);
                }
                else if (h.domain == Domain.Undersea)
                {
                    h.position += dir * (spd * dt);
                    float floorY = LittoralEnvironment.SampleTerrainHeight(h.position.x, h.position.z);
                    h.position.y = Lerp(h.position.y, Min(-7.5f, floorY + 5.2f), dt * 2f);
                    h.velocity = dir * spd;
                    h.tr.position = h.position;
                    h.tr.rotation = Quaternion.LookRotation(dir, Vector3.up);
                }
                else // Air
                {
                    Vector3 right = Vector3.Cross(Vector3.up, dir);
                    Vector3 moveDir = (dir + right * Sin(simTime * 0.8f + i) * 0.25f).normalized;
                    h.position += moveDir * (spd * dt);
                    float desiredAlt = h.displayName.Contains("Spear") ? 7.5f : 34f;
                    float terrainY = Max(0f, LittoralEnvironment.SampleTerrainHeight(h.position.x, h.position.z));
                    h.position.y = Lerp(h.position.y, terrainY + desiredAlt, dt * 1.8f);
                    h.velocity = moveDir * spd;
                    h.tr.position = h.position;
                    h.tr.rotation = Quaternion.LookRotation(moveDir, Vector3.up);
                }

                // If threat reaches pier/cable, deal damage & respawn outside perimeter
                if (dHoriz < 14f)
                {
                    baseIntegrity = Max(0, baseIntegrity - (h.domain == Domain.Undersea ? 12 : 8));
                    SpawnImpactBurst(h.position, h.domain != Domain.Air);
                    lastEvent = "PERIMETER IMPACT: " + h.displayName.ToUpperInvariant() + " REACHED " + (h.domain == Domain.Undersea ? "SUBSEA CABLE" : "HARBOR QUAY");
                    EliminateHostile(h, false);
                }
            }

            // Sensor Track Fusion & Confidence Growth
            for (int i = tracks.Count - 1; i >= 0; i--)
            {
                var trk = tracks[i];
                if (trk.entity == null || !trk.entity.alive)
                {
                    tracks.RemoveAt(i);
                    continue;
                }
                trk.confidence = Clamp01(trk.confidence + dt * 0.08f);
                trk.lastSeenTime = simTime;
                if (trk.confidence > 0.76f && trk.state == TrackState.Suspect)
                {
                    trk.state = TrackState.Hostile;
                    trk.authPending = !autoEngageRoe;
                    if (autoEngageRoe)
                        IssueInterceptTask(trk);
                }
            }
        }

        public void IssueJamTask(FusedTrack track)
        {
            if (track == null || track.entity == null || !track.entity.alive) return;
            if (!track.entity.jammable)
            {
                lastEvent = "PULSAR EW: " + track.entity.displayName.ToUpperInvariant() + " IMMUNE TO RF JAMMING (USE KINETIC INTERCEPT)";
                return;
            }
            track.entity.jammed = true;
            track.entity.jamTimer = 14f;
            tasks.Add(new ActiveTask
            {
                id = "TSK-" + nextTaskNum++,
                kind = TaskKind.Jam,
                assetName = "PULSAR-01",
                target = track,
                duration = 14f
            });
            lastEvent = "PULSAR-01 JAMMING " + track.trackId + " (" + track.entity.displayName.ToUpperInvariant() + ")";
            audioSys?.PlayJamPulse();
        }

        public void IssueInterceptTask(FusedTrack track)
        {
            if (track == null || track.entity == null || !track.entity.alive) return;
            // Prevent duplicate simultaneous interceptors on the same target
            foreach (var existing in tasks)
                if (existing.kind == TaskKind.Intercept && existing.target == track && existing.status == TaskStatus.Executing)
                    return;

            track.authorized = true;
            track.authPending = false;
            commandPoints = Max(0, commandPoints - 2);

            bool subsea = track.entity.domain == Domain.Undersea;
            GameObject projObj = subsea
                ? LittoralModels.CreateDiveLD(warmMat, root)
                : LittoralModels.CreateRoadrunnerAirframe(warmMat, root);
            if (subsea) projObj.transform.localScale = Vector3.one * 0.55f;

            Vector3 launchPos = subsea
                ? (diveLD != null ? diveLD.position : env.SubseaCableMid)
                : (roadrunnerNest != null ? roadrunnerNest.position + Vector3.up * 3.2f : env.FobCenter + Vector3.up * 4f);
            projObj.transform.position = launchPos;
            if (!subsea) vfxSys?.AttachExhaustTrail(projObj.transform);
            audioSys?.PlayLaunchRoar();

            tasks.Add(new ActiveTask
            {
                id = "TSK-" + nextTaskNum++,
                kind = TaskKind.Intercept,
                assetName = subsea ? "COPPERHEAD-M" : "ROADRUNNER-M",
                target = track,
                duration = 20f,
                projectile = projObj.transform,
                origin = launchPos
            });
            lastEvent = (subsea ? "COPPERHEAD-M" : "ROADRUNNER-M") + " AUTHORIZED -> INTERCEPTING " + track.trackId;
        }

        public void CancelTask(ActiveTask task)
        {
            if (task == null || task.status != TaskStatus.Executing) return;
            task.status = TaskStatus.Cancelled;
            if (task.kind == TaskKind.Jam && task.target?.entity != null)
                task.target.entity.jammed = false;
            if (task.projectile != null)
            {
                // Reusable Roadrunner recovery refund!
                if (task.assetName == "ROADRUNNER-M") commandPoints += 2;
                UnityEngine.Object.Destroy(task.projectile.gameObject);
            }
            lastEvent = "TASK CANCELLED: " + task.assetName + " RTB";
        }

        void UpdateTasks(float dt)
        {
            for (int i = tasks.Count - 1; i >= 0; i--)
            {
                var t = tasks[i];
                if (t.status != TaskStatus.Executing)
                {
                    if (t.elapsed > t.duration + 2f) tasks.RemoveAt(i);
                    else t.elapsed += dt;
                    continue;
                }

                t.elapsed += dt;
                if (t.target == null || t.target.entity == null || !t.target.entity.alive)
                {
                    t.status = TaskStatus.Succeeded;
                    if (t.projectile != null) UnityEngine.Object.Destroy(t.projectile.gameObject);
                    continue;
                }

                if (t.kind == TaskKind.Jam)
                {
                    if (t.elapsed >= t.duration)
                    {
                        t.status = TaskStatus.Succeeded;
                        t.target.entity.jammed = false;
                    }
                }
                else if (t.kind == TaskKind.Intercept && t.projectile != null)
                {
                    Vector3 tgt = t.target.entity.position;
                    float spd = t.target.entity.domain == Domain.Undersea ? 26f : 74f;
                    // Vertical boost climb for first 1.2s on Roadrunner launch
                    Vector3 aimPt = (t.elapsed < 1.1f && t.target.entity.domain != Domain.Undersea)
                        ? t.origin + Vector3.up * 42f
                        : tgt;
                    Vector3 diff = aimPt - t.projectile.position;
                    float d = diff.magnitude;
                    if (d > 0.1f)
                    {
                        Vector3 dir = diff / d;
                        t.projectile.position += dir * (spd * dt);
                        t.projectile.rotation = Quaternion.LookRotation(dir, Vector3.up);
                    }

                    if (Vector3.Distance(t.projectile.position, tgt) < 5.5f)
                    {
                        SpawnImpactBurst(tgt, t.target.entity.domain != Domain.Air);
                        EliminateHostile(t.target.entity, true);
                        t.status = TaskStatus.Succeeded;
                        UnityEngine.Object.Destroy(t.projectile.gameObject);
                    }
                }
            }
        }

        void EliminateHostile(SimEntity e, bool counted)
        {
            e.alive = false;
            if (e.tr != null) UnityEngine.Object.Destroy(e.tr.gameObject);
            hostiles.Remove(e);
            if (counted)
            {
                threatsDefeated++;
                commandPoints += 3;
                lastEvent = "INTERCEPT CONFIRMED: " + e.displayName.ToUpperInvariant() + " NEUTRALIZED";
            }
        }

        void SpawnImpactBurst(Vector3 pos, bool waterPlume)
        {
            audioSys?.PlayImpactBoom();
            var g = new SmoothMesh();
            g.OrganicBoulder(Vector3.zero, 1.0f, waterPlume ? 1.8f : 1.0f, 1.0f,
                waterPlume ? new Color(0.84f, 0.90f, 0.92f, 1f) : new Color(1.0f, 0.62f, 0.24f, 0.0f),
                (int)(simTime * 100f), 10, 6);
            var go = g.CreateObject("ImpactPlume", waterPlume ? env.concreteMat : warmMat, root, false, true);
            go.transform.position = pos;
            effects.Add(new SplashFx
            {
                tr = go.transform,
                maxAge = waterPlume ? 2.2f : 1.35f,
                velocity = Vector3.up * (waterPlume ? 6.5f : 2.5f),
                startScale = 0.8f,
                endScale = waterPlume ? 7.5f : 6.2f
            });
        }

        void UpdateEffects(float dt)
        {
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                var fx = effects[i];
                fx.age += dt;
                if (fx.age >= fx.maxAge)
                {
                    if (fx.tr != null) UnityEngine.Object.Destroy(fx.tr.gameObject);
                    effects.RemoveAt(i);
                    continue;
                }
                float u = fx.age / fx.maxAge;
                fx.tr.position += fx.velocity * (dt * (1f - u * 0.7f));
                float s = Lerp(fx.startScale, fx.endScale, 1f - Pow(1f - u, 2.5f));
                fx.tr.localScale = Vector3.one * s * (1f - u * 0.45f);
            }
        }

        void UpdateWaveDirector(float dt)
        {
            if (hostiles.Count >= 4) return;
            waveTimer -= dt;
            if (waveTimer > 0f) return;

            waveTimer = 11f;
            wave++;
            int pick = wave % 3;
            if (pick == 0)
                SpawnBarbUSV(new Vector3(155f + (wave * 17) % 45, 0f, 175f));
            else if (pick == 1)
                SpawnAerialThreat(new Vector3(230f, 12f, 165f), wave >= 4);
            else
                SpawnLampreySub(new Vector3(78f, -19f, 156f));
        }

        public void Dispose()
        {
            if (fxMat != null) UnityEngine.Object.Destroy(fxMat);
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
