using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace Dustfall.Littoral
{
    public enum AppMode { MainMenu, GuidedDemo, AppGuide, LiveOps }
    public enum WeatherPreset { StormDusk, OvercastPacific, GoldenHourSquall, NightOps }
    public enum OpticsMode { EO, FlirWhot, FlirBhot }
    public enum CameraRig { WispPatrolDeck, HarborDiveXL, SubseaCanyon, HilltopFOB, GhostXGimbal, TacticalCOP }

    /// <summary>
    /// Flagship Littoral Coastal Defense Theater controller (URP 17, M4 GPU tuned).
    /// Features:
    /// - AAA Dark-Glass Launch Main Menu over live storm-lit 3D harbor & Dive-XL submarine
    /// - Separate Guided Demo & Learning mode (clean documentary view) vs. Play Live Operations
    /// - Clean full-app How to Play & Controls Guide
    /// - Storm Dusk default atmosphere with falling rain, 512px HDR reflection probe, 2K PBR textures & FLIR thermal optics
    /// </summary>
    public sealed class LittoralTheater : MonoBehaviour
    {
        public static LittoralTheater Instance { get; private set; }
        public Action onSwitchToLegacy;

        Camera mainCam;
        Light sunLight;
        Material skyMat;
        Volume postVolume;
        LittoralWater water;
        LittoralEnvironment env;
        LatticeSim sim;
        LittoralAudio audioSys;
        LittoralVfx vfxSys;
        Transform worldRoot;

        public AppMode mode = AppMode.MainMenu;
        public WeatherPreset weather = WeatherPreset.StormDusk;
        public OpticsMode optics = OpticsMode.EO;
        public CameraRig activeRig = CameraRig.HarborDiveXL;

        // Guided Learning Demo state
        int demoSlide;
        float demoTimer;
        bool demoPaused;
        float menuOrbitTime;

        // Camera & exploration controls
        bool freeFlight;
        bool helmFirstPerson = true;
        float helmLookYaw;
        bool paused;
        bool hideHud;
        bool showRefPhoto;
        Texture2D refPhotoTex;
        string refPhotoLabel = "";
        int refPhotoIdx;
        float orbitYaw = -126f, orbitPitch = 12f, orbitDist = 22f;
        Vector3 freePos, freeEuler;
        int selectedTrackIdx;
        Vector2 lastMouse;
        bool dragging;
        float uiScale = 1f, uiW = 1440f, uiH = 900f;
        float uiSafeX, uiSafeTopGui;
        float touchThr, touchStr;
        bool touchFlank;
        bool isPhone, isTV, hasGamepad;
        bool phoneCopOpen;
        int phoneGuideTab;
        int menuFocusIdx;
        float navRepeatTimer;

        // Automated verification screenshot runner (-littoralVerify <dir>)
        bool verifying;
        string verifyDir;
        int verifyStep;
        float verifyWait;

        // Sleek AAA custom UI textures & typography (zero ugly default grey Unity buttons!)
        Texture2D pixelTex, leftGradTex, bottomGradTex;
        Font uiFont, monoFont;
        GUIStyle heroTitleStyle, sectionTitleStyle, subTitleStyle, bodyStyle, monoStyle, kickerStyle, btnTextStyle, btnCenterStyle;
        bool stylesReady;

        static readonly string[] RigNames = { "1 WISP BOAT", "2 DIVE-XL PIER", "3 SUBSEA", "4 FOB / SENTRY", "5 GHOST-X", "6 TACTICAL" };
        static readonly string[] WeatherNames = { "STORM DUSK", "OVERCAST", "GOLDEN HOUR", "NIGHT OPS" };
        static readonly string[] OpticsNames = { "EO DAY", "FLIR WHOT", "FLIR BHOT" };

        struct DemoChapter
        {
            public string kicker, title, summary, detail;
            public CameraRig rig;
            public WeatherPreset weather;
            public OpticsMode optics;
            public float yaw, pitch, dist;
        }

        static readonly DemoChapter[] DemoChapters =
        {
            new DemoChapter {
                kicker = "01  /  SUBSURFACE AUTONOMY",
                title = "Dive-XL Extra-Large AUV",
                summary = "Moored beneath the storm-lit harbor crane before deploying into deep coastal lanes.",
                detail = "Features a hydrodynamic Albacore hull, free-flood ballast louvers, flank sonar arrays, hydrofoil conning sail, and shrouded 7-blade propulsor.",
                rig = CameraRig.HarborDiveXL, weather = WeatherPreset.StormDusk, optics = OpticsMode.EO, yaw = -128f, pitch = 11f, dist = 16.5f
            },
            new DemoChapter {
                kicker = "02  /  PASSIVE MARITIME IR",
                title = "Wisp Patrol Interceptor",
                summary = "14-meter deep-V patrol craft carrying a 360-degree passive infrared dome on the wheelhouse roof.",
                detail = "Wisp detects boats, drones, and missiles without emitting radar—making it invisible to enemy electronic surveillance. Press G in Live Ops to take the helm.",
                rig = CameraRig.WispPatrolDeck, weather = WeatherPreset.StormDusk, optics = OpticsMode.EO, yaw = -38f, pitch = 9f, dist = 14.5f
            },
            new DemoChapter {
                kicker = "03  /  SEABED INFRASTRUCTURE",
                title = "Dive-LD & Seabed Sentry",
                summary = "Deep-water autonomous survey vehicle patrolling the armored subsea power and communications cable.",
                detail = "Paired with stationary Seabed Sentry acoustic nodes resting on the canyon floor to detect hostile Lamprey midget submarines in near-zero visibility.",
                rig = CameraRig.SubseaCanyon, weather = WeatherPreset.StormDusk, optics = OpticsMode.EO, yaw = -46f, pitch = -3f, dist = 10.5f
            },
            new DemoChapter {
                kicker = "04  /  COASTAL FORWARD BASE",
                title = "Maritime Sentry & Roadrunner Nest",
                summary = "Hilltop surveillance tower, Pulsar electronic warfare tripod, and twin-turbojet VTOL interceptor launcher.",
                detail = "Sentry maintains continuous solar-powered watch over the strait while Roadrunner-M launches vertically to intercept fast aerial threats.",
                rig = CameraRig.HilltopFOB, weather = WeatherPreset.OvercastPacific, optics = OpticsMode.EO, yaw = -132f, pitch = 14f, dist = 36f
            },
            new DemoChapter {
                kicker = "05  /  AIRBORNE RECONNAISSANCE",
                title = "Ghost-X Autonomous Rotorcraft",
                summary = "Quiet single-rotor tactical helicopter orbiting above the harbor and coastal headlands.",
                detail = "Extends line-of-sight optical and infrared tracking over cliffs and waves while relaying Lattice mesh telemetry to the coastal command post.",
                rig = CameraRig.GhostXGimbal, weather = WeatherPreset.GoldenHourSquall, optics = OpticsMode.EO, yaw = 148f, pitch = 11f, dist = 8.5f
            },
            new DemoChapter {
                kicker = "06  /  ALL-WEATHER SENSOR OPTICS",
                title = "FLIR White-Hot Thermal Imaging",
                summary = "Long-wave infrared mode cuts directly through coastal storm rain, darkness, and sea mist.",
                detail = "Hot engines, outboards, navigation beacons, and incoming fast attack vessels stand out sharply against the thermally cold ocean surface.",
                rig = CameraRig.WispPatrolDeck, weather = WeatherPreset.NightOps, optics = OpticsMode.FlirWhot, yaw = -32f, pitch = 11f, dist = 16.5f
            }
        };

        public void Activate(Camera existingCam, Action legacyCallback)
        {
            Instance = this;
            onSwitchToLegacy = legacyCallback;
            mainCam = existingCam;

            worldRoot = new GameObject("LittoralTheaterRoot").transform;
            worldRoot.SetParent(transform, false);

            SetupLightingAndPost();

            water = worldRoot.gameObject.AddComponent<LittoralWater>();
            water.Initialize(worldRoot);

            env = worldRoot.gameObject.AddComponent<LittoralEnvironment>();
            env.Initialize(worldRoot);

            sim = new LatticeSim();
            sim.Initialize(worldRoot, env, water);

            audioSys = worldRoot.gameObject.AddComponent<LittoralAudio>();
            audioSys.Initialize(worldRoot, sim.patrolBoat, sim.ghostX);
            vfxSys = worldRoot.gameObject.AddComponent<LittoralVfx>();
            vfxSys.Initialize(worldRoot, sim.patrolBoat);
            sim.BindFx(audioSys, vfxSys);

            ConfigureCameraForURP();
            EnterMainMenu();
            CheckVerifyArgs();
        }

        public void EnterMainMenu()
        {
            mode = AppMode.MainMenu;
            sim?.SetManualHelm(false);
            freeFlight = false;
            paused = false;
            hideHud = false;
            weather = WeatherPreset.StormDusk;
            optics = OpticsMode.EO;
            activeRig = CameraRig.HarborDiveXL;
            ApplyWeatherAndOptics();
        }

        public void StartGuidedDemo(int startIdx = 0)
        {
            mode = AppMode.GuidedDemo;
            sim?.SetManualHelm(false);
            freeFlight = false;
            paused = false;
            demoPaused = false;
            ApplyDemoChapter(startIdx);
        }

        void ApplyDemoChapter(int idx)
        {
            demoSlide = (idx + DemoChapters.Length) % DemoChapters.Length;
            demoTimer = 0f;
            var ch = DemoChapters[demoSlide];
            weather = ch.weather;
            optics = ch.optics;
            activeRig = ch.rig;
            orbitYaw = ch.yaw;
            orbitPitch = ch.pitch;
            orbitDist = ch.dist;
            ApplyWeatherAndOptics();
        }

        public void StartLiveOps()
        {
            mode = AppMode.LiveOps;
            paused = false;
            freeFlight = false;
            weather = WeatherPreset.StormDusk;
            optics = OpticsMode.EO;
            SelectRig(CameraRig.HarborDiveXL);
            ApplyWeatherAndOptics();
        }

        void ConfigureCameraForURP()
        {
            if (mainCam == null)
                mainCam = new GameObject("LittoralMainCamera", typeof(AudioListener)).AddComponent<Camera>();

            mainCam.clearFlags = CameraClearFlags.Skybox;
            mainCam.nearClipPlane = 0.25f;
            mainCam.farClipPlane = 2600f;
            mainCam.fieldOfView = 46f;
            mainCam.allowHDR = true;
            mainCam.allowMSAA = true;

            var urpData = mainCam.GetComponent<UniversalAdditionalCameraData>();
            if (urpData == null) urpData = mainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urpData.renderPostProcessing = true;
            urpData.requiresDepthOption = CameraOverrideOption.On;
            urpData.requiresColorOption = CameraOverrideOption.On;
            urpData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            urpData.antialiasingQuality = AntialiasingQuality.High;
        }

        void SetupLightingAndPost()
        {
            var sunGo = new GameObject("LittoralSun");
            sunGo.transform.SetParent(worldRoot, false);
            sunLight = sunGo.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.shadows = LightShadows.Soft;
            sunLight.shadowBias = 0.035f;
            sunLight.shadowNormalBias = 0.30f;
            sunLight.shadowStrength = 0.96f;

            var skyShader = Resources.Load<Shader>("LittoralSky");
            skyMat = new Material(skyShader);
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = false;

            var volGo = new GameObject("LittoralPostVolume");
            volGo.transform.SetParent(worldRoot, false);
            postVolume = volGo.AddComponent<Volume>();
            postVolume.isGlobal = true;
            postVolume.priority = 10f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true; bloom.threshold.value = 1.05f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.34f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.72f;
            bloom.highQualityFiltering.overrideState = true; bloom.highQualityFiltering.value = true;

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.overrideState = true; color.postExposure.value = 0.02f;
            color.contrast.overrideState = true; color.contrast.value = 18f;
            color.saturation.overrideState = true; color.saturation.value = -16f;

            var vig = profile.Add<Vignette>(true);
            vig.intensity.overrideState = true; vig.intensity.value = 0.28f;
            vig.smoothness.overrideState = true; vig.smoothness.value = 0.48f;

            var grain = profile.Add<FilmGrain>(true);
            grain.type.overrideState = true; grain.type.value = FilmGrainLookup.Thin1;
            grain.intensity.overrideState = true; grain.intensity.value = 0.12f;

            postVolume.profile = profile;
        }

        public void SetTheaterActive(bool active)
        {
            if (worldRoot != null) worldRoot.gameObject.SetActive(active);
            if (active)
            {
                RenderSettings.skybox = skyMat;
                ConfigureCameraForURP();
                EnterMainMenu();
            }
            enabled = active;
        }

        float CurrentRainAmount() => weather == WeatherPreset.StormDusk ? 1.0f : (weather == WeatherPreset.OvercastPacific ? 0.35f : 0f);

        Color CurrentFogColor()
        {
            switch (weather)
            {
                case WeatherPreset.StormDusk:       return new Color(0.11f, 0.145f, 0.19f);
                case WeatherPreset.OvercastPacific: return new Color(0.32f, 0.37f, 0.42f);
                case WeatherPreset.NightOps:        return new Color(0.03f, 0.048f, 0.075f);
                default:                            return new Color(0.46f, 0.41f, 0.38f);
            }
        }

        float CurrentSkyExposure()
        {
            switch (weather)
            {
                case WeatherPreset.StormDusk:       return 0.42f;
                case WeatherPreset.OvercastPacific: return 0.72f;
                case WeatherPreset.NightOps:        return 0.20f;
                default:                            return 0.92f;
            }
        }

        void ApplyWeatherAndOptics()
        {
            Color zenith, horizon, ground, sunCol, cloudLit, cloudShad, fogCol;
            float sunIntensity, cloudCov, fogDens, nightAmt, seaAmp, skyExp, rainWet;
            Vector3 sunAngles;

            switch (weather)
            {
                case WeatherPreset.StormDusk:
                    // Raw dark brooding North Atlantic storm dusk (deep contrast, wet reflections, glowing amber harbor lights)
                    sunAngles = new Vector3(11f, 134f, 0f);
                    sunCol = new Color(0.68f, 0.74f, 0.84f);
                    sunIntensity = 1.05f;
                    zenith = new Color(0.032f, 0.048f, 0.075f);
                    horizon = new Color(0.14f, 0.18f, 0.23f);
                    ground = new Color(0.025f, 0.035f, 0.048f);
                    cloudLit = new Color(0.24f, 0.28f, 0.34f);
                    cloudShad = new Color(0.045f, 0.058f, 0.078f);
                    fogCol = CurrentFogColor();
                    cloudCov = 0.88f; fogDens = 0.0024f; nightAmt = 0.48f; seaAmp = 1.52f; skyExp = 0.42f; rainWet = 0.92f;
                    break;
                case WeatherPreset.OvercastPacific:
                    sunAngles = new Vector3(24f, 148f, 0f);
                    sunCol = new Color(0.76f, 0.82f, 0.88f);
                    sunIntensity = 1.35f;
                    zenith = new Color(0.12f, 0.16f, 0.22f);
                    horizon = new Color(0.36f, 0.41f, 0.46f);
                    ground = new Color(0.09f, 0.12f, 0.15f);
                    cloudLit = new Color(0.56f, 0.60f, 0.65f);
                    cloudShad = new Color(0.18f, 0.21f, 0.26f);
                    fogCol = CurrentFogColor();
                    cloudCov = 0.80f; fogDens = 0.0021f; nightAmt = 0.10f; seaAmp = 1.32f; skyExp = 0.72f; rainWet = 0.55f;
                    break;
                case WeatherPreset.NightOps:
                    sunAngles = new Vector3(19f, 132f, 0f);
                    sunCol = new Color(0.26f, 0.38f, 0.62f);
                    sunIntensity = 0.40f;
                    zenith = new Color(0.010f, 0.018f, 0.036f);
                    horizon = new Color(0.038f, 0.062f, 0.098f);
                    ground = new Color(0.008f, 0.014f, 0.022f);
                    cloudLit = new Color(0.08f, 0.11f, 0.16f);
                    cloudShad = new Color(0.014f, 0.020f, 0.032f);
                    fogCol = CurrentFogColor();
                    cloudCov = 0.55f; fogDens = 0.0020f; nightAmt = 0.94f; seaAmp = 1.15f; skyExp = 0.20f; rainWet = 0.65f;
                    break;
                default: // GoldenHourSquall
                    sunAngles = new Vector3(11f, 126f, 0f);
                    sunCol = new Color(1.0f, 0.68f, 0.38f);
                    sunIntensity = 2.35f;
                    zenith = new Color(0.07f, 0.14f, 0.26f);
                    horizon = new Color(0.56f, 0.44f, 0.35f);
                    ground = new Color(0.12f, 0.11f, 0.12f);
                    cloudLit = new Color(0.86f, 0.68f, 0.50f);
                    cloudShad = new Color(0.18f, 0.20f, 0.26f);
                    fogCol = CurrentFogColor();
                    cloudCov = 0.62f; fogDens = 0.0015f; nightAmt = 0.05f; seaAmp = 1.25f; skyExp = 0.92f; rainWet = 0.35f;
                    break;
            }

            sunLight.transform.rotation = Quaternion.Euler(sunAngles);
            sunLight.color = sunCol;
            sunLight.intensity = sunIntensity;

            RenderSettings.ambientSkyColor = zenith * 1.3f;
            RenderSettings.ambientEquatorColor = horizon * 0.65f;
            RenderSettings.ambientGroundColor = ground * 0.5f;

            int tMode = (int)optics;
            skyMat.SetColor("_ZenithColor", zenith);
            skyMat.SetColor("_HorizonColor", horizon);
            skyMat.SetColor("_GroundColor", ground);
            skyMat.SetColor("_SunColor", sunCol);
            skyMat.SetColor("_CloudColor", cloudLit);
            skyMat.SetColor("_CloudShadow", cloudShad);
            skyMat.SetFloat("_CloudCoverage", cloudCov);
            skyMat.SetFloat("_NightAmount", nightAmt);
            skyMat.SetFloat("_ThermalMode", tMode);

            water.seaState = seaAmp;
            env.ApplyWeather(fogCol, fogDens, nightAmt, rainWet, tMode);
            Shader.SetGlobalFloat("_SkyExposure", skyExp);

            if (postVolume != null && postVolume.profile != null)
            {
                if (postVolume.profile.TryGet<ColorAdjustments>(out var ca))
                {
                    ca.saturation.value = tMode > 0 ? -100f : (weather == WeatherPreset.StormDusk ? -18f : -10f);
                    ca.contrast.value = tMode > 0 ? 20f : (weather == WeatherPreset.StormDusk ? 20f : 14f);
                    ca.postExposure.value = tMode > 0 ? 0.08f : (weather == WeatherPreset.StormDusk ? 0.08f : (weather == WeatherPreset.NightOps ? 0.24f : 0.06f));
                }
                if (postVolume.profile.TryGet<FilmGrain>(out var fg))
                    fg.intensity.value = tMode > 0 ? 0.28f : 0.12f;
            }
        }

        void SelectRig(CameraRig rig)
        {
            activeRig = rig;
            freeFlight = false;
            switch (rig)
            {
                case CameraRig.WispPatrolDeck: orbitYaw = -36f; orbitPitch = 10f; orbitDist = 14.5f; break;
                case CameraRig.HarborDiveXL:   orbitYaw = -126f; orbitPitch = 11f; orbitDist = 17.5f; break;
                case CameraRig.SubseaCanyon:   orbitYaw = -44f; orbitPitch = -3f; orbitDist = 11f; break;
                case CameraRig.HilltopFOB:     orbitYaw = -135f; orbitPitch = 14f; orbitDist = 38f; break;
                case CameraRig.GhostXGimbal:   orbitYaw = 152f; orbitPitch = 11f; orbitDist = 9f; break;
                case CameraRig.TacticalCOP:    orbitYaw = 32f; orbitPitch = 30f; orbitDist = 150f; break;
            }
        }

        void Update()
        {
            if (verifying)
            {
                StepVerification();
                return;
            }

            HandleInputs();

            float dt = paused ? 0f : Min(Time.deltaTime, 0.05f);
            if (mode == AppMode.LiveOps && sim.manualHelm && !paused)
            {
                var gp = Gamepad.current;
                float gpThr = gp != null ? (gp.rightTrigger.ReadValue() - gp.leftTrigger.ReadValue() + (Abs(gp.leftStick.y.ReadValue()) > 0.18f ? gp.leftStick.y.ReadValue() : 0f)) : 0f;
                float gpStr = gp != null && Abs(gp.leftStick.x.ReadValue()) > 0.15f ? gp.leftStick.x.ReadValue() : 0f;
                bool gpFlank = gp != null && (gp.rightTrigger.ReadValue() > 0.85f || gp.leftStickButton.isPressed);
                float thr = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                          - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f)
                          + touchThr + gpThr;
                float str = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                          - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f)
                          + touchStr + gpStr;
                bool flank = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || touchFlank || gpFlank;
                sim.StepHelmInputs(dt, Clamp(thr, -1f, 1f), Clamp(str, -1f, 1f), flank);
            }
            touchThr = 0f; touchStr = 0f; touchFlank = false;

            if (mode == AppMode.GuidedDemo && !demoPaused)
            {
                demoTimer += dt;
                orbitYaw += dt * 4.2f;
                if (demoTimer >= 12f) ApplyDemoChapter(demoSlide + 1);
            }

            sim.UpdateSimulation(dt);
            env.UpdateBuoys(water);
            UpdateCameraRig(Time.deltaTime);

            water.UpdateOcean(mainCam, dt, CurrentFogColor(), CurrentSkyExposure(), (int)optics);
            bool uw = mainCam != null && mainCam.transform.position.y < water.SampleWave(mainCam.transform.position.x, mainCam.transform.position.z, out _) - 0.08f;
            vfxSys?.UpdateVfx(mainCam, sim.patrolBoat, dt, sim.BoatSpeedNorm, water.seaState, CurrentRainAmount(), uw, (int)optics, audioSys);
            audioSys?.UpdateAcoustics(mainCam, dt, water.seaState, sim.BoatSpeedNorm, uw, paused || mode == AppMode.AppGuide);
        }

        void HandleInputs()
        {
            var gp = Gamepad.current;
            hasGamepad = gp != null;
            if (navRepeatTimer > 0f) navRepeatTimer -= Time.unscaledDeltaTime;

            bool gpBack = gp != null && (gp.buttonEast.wasPressedThisFrame || gp.startButton.wasPressedThisFrame);
            bool gpConfirm = gp != null && gp.buttonSouth.wasPressedThisFrame;
            bool gpWest = gp != null && gp.buttonWest.wasPressedThisFrame;
            bool gpNorth = gp != null && gp.buttonNorth.wasPressedThisFrame;
            bool gpL1 = gp != null && gp.leftShoulder.wasPressedThisFrame;
            bool gpR1 = gp != null && gp.rightShoulder.wasPressedThisFrame;
            bool gpR3 = gp != null && gp.rightStickButton.wasPressedThisFrame;

            int navY = 0, navX = 0;
            if (gp != null)
            {
                if (gp.dpad.up.wasPressedThisFrame) navY = -1;
                else if (gp.dpad.down.wasPressedThisFrame) navY = 1;
                else if (navRepeatTimer <= 0f && Abs(gp.leftStick.y.ReadValue()) > 0.55f)
                {
                    navY = gp.leftStick.y.ReadValue() > 0f ? -1 : 1;
                    navRepeatTimer = 0.24f;
                }

                if (gp.dpad.left.wasPressedThisFrame) navX = -1;
                else if (gp.dpad.right.wasPressedThisFrame) navX = 1;
                else if (mode != AppMode.LiveOps && navRepeatTimer <= 0f && Abs(gp.leftStick.x.ReadValue()) > 0.55f)
                {
                    navX = gp.leftStick.x.ReadValue() > 0f ? 1 : -1;
                    navRepeatTimer = 0.24f;
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape) || gpBack)
            {
                if (mode != AppMode.MainMenu) EnterMainMenu();
                return;
            }
            if (Input.GetKeyDown(KeyCode.M) && audioSys != null)
                audioSys.muted = !audioSys.muted;

            if (mode == AppMode.MainMenu)
            {
                if (Input.GetKeyDown(KeyCode.DownArrow) || navY > 0) menuFocusIdx = (menuFocusIdx + 1) % 4;
                if (Input.GetKeyDown(KeyCode.UpArrow) || navY < 0) menuFocusIdx = (menuFocusIdx + 3) % 4;
                if (gpL1) { weather = (WeatherPreset)(((int)weather + 3) % 4); ApplyWeatherAndOptics(); }
                if (gpR1) { weather = (WeatherPreset)(((int)weather + 1) % 4); ApplyWeatherAndOptics(); }
                if (Input.GetKeyDown(KeyCode.Return) || gpConfirm)
                {
                    if (menuFocusIdx == 0) StartLiveOps();
                    else if (menuFocusIdx == 1) StartGuidedDemo(0);
                    else if (menuFocusIdx == 2) mode = AppMode.AppGuide;
                    else onSwitchToLegacy?.Invoke();
                }
                return;
            }

            if (mode == AppMode.AppGuide)
            {
                if (navX != 0) phoneGuideTab = (phoneGuideTab + navX + 3) % 3;
                if (gpConfirm) StartLiveOps();
                else if (gpNorth) StartGuidedDemo(0);
                return;
            }

            if (mode == AppMode.GuidedDemo)
            {
                if (Input.GetKeyDown(KeyCode.RightArrow) || gpR1 || navX > 0) ApplyDemoChapter(demoSlide + 1);
                if (Input.GetKeyDown(KeyCode.LeftArrow) || gpL1 || navX < 0)  ApplyDemoChapter(demoSlide - 1);
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.P) || gpWest) demoPaused = !demoPaused;
                if (gpConfirm) { mode = AppMode.LiveOps; demoPaused = false; }
                if (Input.GetKeyDown(KeyCode.H)) hideHud = !hideHud;
                return;
            }

            // Live Operations interactive controls (Keyboard + PS4/Xbox/MFi Gamepad)
            if (Input.GetKeyDown(KeyCode.Alpha1)) { sim.SetManualHelm(false); SelectRig(CameraRig.WispPatrolDeck); }
            if (Input.GetKeyDown(KeyCode.Alpha2)) { sim.SetManualHelm(false); SelectRig(CameraRig.HarborDiveXL); }
            if (Input.GetKeyDown(KeyCode.Alpha3)) { sim.SetManualHelm(false); SelectRig(CameraRig.SubseaCanyon); }
            if (Input.GetKeyDown(KeyCode.Alpha4)) { sim.SetManualHelm(false); SelectRig(CameraRig.HilltopFOB); }
            if (Input.GetKeyDown(KeyCode.Alpha5)) { sim.SetManualHelm(false); SelectRig(CameraRig.GhostXGimbal); }
            if (Input.GetKeyDown(KeyCode.Alpha6)) { sim.SetManualHelm(false); SelectRig(CameraRig.TacticalCOP); }

            if (gpL1) { sim.SetManualHelm(false); SelectRig((CameraRig)(((int)activeRig + 5) % 6)); }
            if (gpR1) { sim.SetManualHelm(false); SelectRig((CameraRig)(((int)activeRig + 1) % 6)); }

            if (Input.GetKeyDown(KeyCode.G) || gpNorth)
            {
                bool next = !sim.manualHelm;
                sim.SetManualHelm(next);
                if (next) { activeRig = CameraRig.WispPatrolDeck; freeFlight = false; helmLookYaw = 0f; }
            }
            if ((Input.GetKeyDown(KeyCode.C) || gpR3) && sim.manualHelm) helmFirstPerson = !helmFirstPerson;

            if (Input.GetKeyDown(KeyCode.T) || navX < 0)
            {
                weather = (WeatherPreset)(((int)weather + 1) % 4);
                ApplyWeatherAndOptics();
            }
            if (Input.GetKeyDown(KeyCode.N) || navX > 0)
            {
                optics = (OpticsMode)(((int)optics + 1) % 3);
                ApplyWeatherAndOptics();
            }
            if (navY != 0 && sim.tracks.Count > 0)
                selectedTrackIdx = (selectedTrackIdx + navY + sim.tracks.Count) % sim.tracks.Count;

            if (Input.GetKeyDown(KeyCode.P)) paused = !paused;
            if (Input.GetKeyDown(KeyCode.H)) hideHud = !hideHud;
            if (Input.GetKeyDown(KeyCode.R)) SelectRig(activeRig);
            if (Input.GetKeyDown(KeyCode.F))
            {
                freeFlight = !freeFlight;
                if (freeFlight && mainCam != null) { freePos = mainCam.transform.position; freeEuler = mainCam.transform.eulerAngles; }
            }
            if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.V)) ToggleReferencePhoto();
            if (Input.GetKeyDown(KeyCode.L)) onSwitchToLegacy?.Invoke();

            if ((Input.GetKeyDown(KeyCode.Space) || gpConfirm) && sim.tracks.Count > 0)
                sim.IssueInterceptTask(sim.tracks[Clamp(selectedTrackIdx, 0, sim.tracks.Count - 1)]);
            if ((Input.GetKeyDown(KeyCode.J) || gpWest) && sim.tracks.Count > 0)
                sim.IssueJamTask(sim.tracks[Clamp(selectedTrackIdx, 0, sim.tracks.Count - 1)]);
        }

        void UpdateCameraRig(float dt)
        {
            if (mainCam == null) return;

            // Cinematic slow harbor showcase camera behind the AAA Main Menu & Guide
            if (mode == AppMode.MainMenu || mode == AppMode.AppGuide)
            {
                menuOrbitTime += dt;
                Vector3 subFocus = sim.diveXL != null ? sim.diveXL.position + new Vector3(-2.5f, 1.4f, 0.5f) : new Vector3(0f, 1.4f, 8f);
                float ang = -126f + Sin(menuOrbitTime * 0.14f) * 18f;
                Quaternion q = Quaternion.Euler(10f + Sin(menuOrbitTime * 0.22f) * 2.5f, ang, 0f);
                Vector3 camPos = subFocus - q * Vector3.forward * 16.5f;
                mainCam.transform.position = camPos;
                mainCam.transform.LookAt(subFocus + new Vector3(-3.2f, 0.4f, 0f), Vector3.up);
                return;
            }

            UpdateUiMetrics();
            Vector2 pointer = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            float ptrUiX = (pointer.x - uiSafeX) / uiScale;
            float ptrUiY = ((Screen.height - pointer.y) - uiSafeTopGui) / uiScale;
            bool copOpen = !isPhone || phoneCopOpen;
            float copW = isPhone ? 290f : 335f;
            bool overUi = (mode == AppMode.LiveOps && ((copOpen && ptrUiX > uiW - copW) || ptrUiY < (isPhone ? 58f : 50f) || ptrUiY > uiH - (sim.manualHelm ? 120f : 44f)))
                       || (mode == AppMode.GuidedDemo && (ptrUiY > uiH - (isPhone ? 155f : 180f) || ptrUiY < 54f));

            Vector2 delta = Vector2.zero;
            if (Input.touchCount == 2)
            {
                dragging = false;
                Touch t0 = Input.GetTouch(0), t1 = Input.GetTouch(1);
                Vector2 prev0 = t0.position - t0.deltaPosition;
                Vector2 prev1 = t1.position - t1.deltaPosition;
                float prevDist = Vector2.Distance(prev0, prev1);
                float curDist = Vector2.Distance(t0.position, t1.position);
                if (prevDist > 1f)
                {
                    float pinch = (curDist - prevDist) / Max(1f, Screen.height * 0.35f);
                    orbitDist = Clamp(orbitDist * (1f - pinch * 0.9f), 4.5f, 340f);
                }
            }
            else if (Input.touchCount == 1)
            {
                UnityEngine.Touch t = Input.GetTouch(0);
                if (t.phase == UnityEngine.TouchPhase.Began && !overUi) dragging = true;
                else if (t.phase == UnityEngine.TouchPhase.Ended || t.phase == UnityEngine.TouchPhase.Canceled) dragging = false;
                if (dragging && t.phase == UnityEngine.TouchPhase.Moved)
                    delta = t.deltaPosition / Max(0.75f, uiScale);
            }
            else
            {
                if (Input.GetMouseButtonDown(0) && !overUi) { dragging = true; lastMouse = Input.mousePosition; }
                if (Input.GetMouseButtonUp(0)) dragging = false;
                if (dragging)
                {
                    delta = ((Vector2)Input.mousePosition - lastMouse) / Max(0.75f, uiScale);
                    lastMouse = Input.mousePosition;
                }
            }

            if (freeFlight && mode == AppMode.LiveOps)
            {
                freeEuler.y += delta.x * 0.24f;
                freeEuler.x = Clamp(NormalizeAngle(freeEuler.x) - delta.y * 0.24f, -82f, 82f);
                Quaternion rot = Quaternion.Euler(freeEuler.x, freeEuler.y, 0f);
                float spd = (Input.GetKey(KeyCode.LeftShift) ? 62f : 22f) * dt;
                Vector3 move = Vector3.zero;
                if (Input.GetKey(KeyCode.W)) move += rot * Vector3.forward;
                if (Input.GetKey(KeyCode.S)) move -= rot * Vector3.forward;
                if (Input.GetKey(KeyCode.D)) move += rot * Vector3.right;
                if (Input.GetKey(KeyCode.A)) move -= rot * Vector3.right;
                if (Input.GetKey(KeyCode.E)) move += Vector3.up;
                if (Input.GetKey(KeyCode.Q)) move -= Vector3.up;
                freePos += move * spd;
                mainCam.transform.SetPositionAndRotation(freePos, rot);
                return;
            }

            if (sim.manualHelm && !freeFlight && sim.patrolBoat != null && mode == AppMode.LiveOps)
            {
                helmLookYaw = Clamp(helmLookYaw + delta.x * 0.25f, -110f, 110f);
                if (helmFirstPerson)
                {
                    Vector3 camPos = sim.patrolBoat.TransformPoint(new Vector3(0.68f, 3.72f, 1.95f));
                    Quaternion lookRot = sim.patrolBoat.rotation * Quaternion.Euler(4.0f, helmLookYaw, 0f);
                    mainCam.transform.SetPositionAndRotation(camPos, lookRot);
                }
                else
                {
                    Vector3 camPos = sim.patrolBoat.TransformPoint(new Vector3(0f, 5.2f, -13.5f));
                    Vector3 lookAt = sim.patrolBoat.TransformPoint(new Vector3(0f, 2.5f, 8.5f));
                    mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, camPos, dt > 0f ? Clamp01(dt * 7f) : 1f);
                    mainCam.transform.LookAt(lookAt, Vector3.up);
                }
                return;
            }

            var gp = Gamepad.current;
            if (gp != null)
            {
                Vector2 rs = gp.rightStick.ReadValue();
                if (rs.sqrMagnitude > 0.02f)
                {
                    orbitYaw += rs.x * 110f * dt;
                    orbitPitch = Clamp(orbitPitch - rs.y * 75f * dt, -35f, 82f);
                    if (sim.manualHelm) helmLookYaw = Clamp(helmLookYaw + rs.x * 95f * dt, -110f, 110f);
                }
                if (!sim.manualHelm)
                {
                    Vector2 ls = gp.leftStick.ReadValue();
                    if (ls.sqrMagnitude > 0.04f)
                    {
                        orbitYaw += ls.x * 85f * dt;
                        orbitPitch = Clamp(orbitPitch - ls.y * 55f * dt, -35f, 82f);
                    }
                    float zoomTrig = gp.rightTrigger.ReadValue() - gp.leftTrigger.ReadValue();
                    if (Abs(zoomTrig) > 0.05f)
                        orbitDist = Clamp(orbitDist * (1f - zoomTrig * 1.15f * dt), 4.5f, 340f);
                }
            }

            orbitYaw += delta.x * 0.28f;
            orbitPitch = Clamp(orbitPitch - delta.y * 0.24f, -35f, 82f);
            if (mode == AppMode.LiveOps)
            {
                if (Input.GetKey(KeyCode.A)) orbitYaw -= 52f * dt;
                if (Input.GetKey(KeyCode.D)) orbitYaw += 52f * dt;
                if (Input.GetKey(KeyCode.W)) orbitPitch = Clamp(orbitPitch + 34f * dt, -35f, 82f);
                if (Input.GetKey(KeyCode.S)) orbitPitch = Clamp(orbitPitch - 34f * dt, -35f, 82f);
            }

            float scroll = Input.mouseScrollDelta.y;
            if (Abs(scroll) > 0.01f)
                orbitDist = Clamp(orbitDist * (1f - scroll * 0.08f), 4.5f, 340f);

            Vector3 target = GetRigFocusPoint();
            Quaternion qOrbit = Quaternion.Euler(orbitPitch, orbitYaw, 0f);
            Vector3 desiredPos = target - qOrbit * Vector3.forward * orbitDist;

            float floorH = LittoralEnvironment.SampleTerrainHeight(desiredPos.x, desiredPos.z);
            if (desiredPos.y < floorH + 1.2f) desiredPos.y = floorH + 1.2f;

            float sway = activeRig == CameraRig.WispPatrolDeck ? 0.06f : 0.018f;
            Vector3 vib = new Vector3(Sin(Time.time * 2.1f), Cos(Time.time * 1.7f), 0f) * sway;

            mainCam.transform.position = desiredPos + vib;
            mainCam.transform.LookAt(target, Vector3.up);
        }

        Vector3 GetRigFocusPoint()
        {
            switch (activeRig)
            {
                case CameraRig.WispPatrolDeck:
                    return sim.patrolBoat != null ? sim.patrolBoat.position + Vector3.up * 2.2f : new Vector3(36f, 2f, 34f);
                case CameraRig.HarborDiveXL:
                    return sim.diveXL != null ? sim.diveXL.position + new Vector3(-1.5f, 1.2f, 0.5f) : new Vector3(0f, 1.5f, 8f);
                case CameraRig.SubseaCanyon:
                    return sim.diveLD != null ? sim.diveLD.position : env.SubseaCableMid + Vector3.up * 2.5f;
                case CameraRig.HilltopFOB:
                    return env.FobCenter + Vector3.up * 5.5f;
                case CameraRig.GhostXGimbal:
                    return sim.ghostX != null ? sim.ghostX.position : new Vector3(12f, 40f, 18f);
                default:
                    return new Vector3(18f, 6f, 28f);
            }
        }

        static float NormalizeAngle(float a) => a > 180f ? a - 360f : a;

        void ToggleReferencePhoto()
        {
            if (showRefPhoto) { showRefPhoto = false; return; }
            string rootDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads/anduril-context-pack/model_ready");
            string[] candidates =
            {
                "dive-xl/dive-xl_image_05.png", "wisp/wisp_image_03.png",
                "seabed-sentry/seabed-sentry_image_01.png", "sentry/sentry_image_03.png", "roadrunner/image_01.png"
            };
            for (int tries = 0; tries < candidates.Length; tries++)
            {
                string p = Path.Combine(rootDir, candidates[(refPhotoIdx + tries) % candidates.Length]);
                if (!File.Exists(p)) continue;
                refPhotoIdx = (refPhotoIdx + tries + 1) % candidates.Length;
                if (refPhotoTex == null) refPhotoTex = new Texture2D(2, 2);
                refPhotoTex.LoadImage(File.ReadAllBytes(p));
                refPhotoLabel = Path.GetFileName(p);
                showRefPhoto = true;
                return;
            }
        }

        // ---- Automated Visual QA Screenshot Suite (-littoralVerify <dir>) ----
        void CheckVerifyArgs()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-littoralVerify")
                {
                    verifying = true;
                    Application.runInBackground = true;
                    verifyDir = args[i + 1];
                    Directory.CreateDirectory(verifyDir);
                    verifyStep = 0;
                    verifyWait = 0.65f;
                    break;
                }
            }
        }

        void StepVerification()
        {
            sim.UpdateSimulation(0.03f);
            env.UpdateBuoys(water);

            if (verifyStep == 0) { EnterMainMenu(); menuOrbitTime = 1.5f; }
            else if (verifyStep == 1) { mode = AppMode.LiveOps; sim.SetManualHelm(false); weather = WeatherPreset.StormDusk; optics = OpticsMode.EO; SelectRig(CameraRig.HarborDiveXL); orbitYaw = -126f; orbitPitch = 10f; orbitDist = 14.5f; ApplyWeatherAndOptics(); }
            else if (verifyStep == 2) { mode = AppMode.LiveOps; sim.SetManualHelm(false); weather = WeatherPreset.StormDusk; optics = OpticsMode.EO; SelectRig(CameraRig.WispPatrolDeck); orbitYaw = -36f; orbitPitch = 9f; orbitDist = 14.5f; ApplyWeatherAndOptics(); }
            else if (verifyStep == 3) { mode = AppMode.LiveOps; sim.SetManualHelm(false); weather = WeatherPreset.StormDusk; optics = OpticsMode.EO; SelectRig(CameraRig.SubseaCanyon); orbitYaw = -46f; orbitPitch = -3f; orbitDist = 9.8f; ApplyWeatherAndOptics(); }
            else if (verifyStep == 4) { mode = AppMode.LiveOps; weather = WeatherPreset.StormDusk; optics = OpticsMode.EO; sim.SetManualHelm(true); sim.helmSpeedMps = 14.5f; sim.helmThrottle = 0.92f; helmFirstPerson = true; helmLookYaw = 0f; ApplyWeatherAndOptics(); }
            else if (verifyStep == 5) { StartGuidedDemo(0); }
            else if (verifyStep == 6) { mode = AppMode.AppGuide; weather = WeatherPreset.StormDusk; optics = OpticsMode.EO; ApplyWeatherAndOptics(); }
            else if (verifyStep == 7) { mode = AppMode.LiveOps; sim.SetManualHelm(false); weather = WeatherPreset.NightOps; optics = OpticsMode.FlirWhot; SelectRig(CameraRig.WispPatrolDeck); orbitYaw = -30f; orbitPitch = 12f; orbitDist = 17.5f; ApplyWeatherAndOptics(); }
            else if (verifyStep == 8) { mode = AppMode.LiveOps; sim.SetManualHelm(false); weather = WeatherPreset.StormDusk; optics = OpticsMode.EO; SelectRig(CameraRig.TacticalCOP); orbitYaw = 32f; orbitPitch = 30f; orbitDist = 152f; ApplyWeatherAndOptics(); }

            UpdateCameraRig(0f);
            water.UpdateOcean(mainCam, 0.03f, CurrentFogColor(), CurrentSkyExposure(), (int)optics);
            bool uw = mainCam != null && mainCam.transform.position.y < water.SampleWave(mainCam.transform.position.x, mainCam.transform.position.z, out _) - 0.08f;
            vfxSys?.UpdateVfx(mainCam, sim.patrolBoat, 0.03f, sim.BoatSpeedNorm, water.seaState, CurrentRainAmount(), uw, (int)optics, null);

            verifyWait -= Time.deltaTime;
            if (verifyWait > 0f) return;

            string[] names =
            {
                "00-aaa-main-menu.png",
                "01-divexl-storm-closeup.png",
                "02-wisp-patrol-storm.png",
                "03-subsea-diveld-spotlight.png",
                "04-wisp-first-person-helm-storm.png",
                "05-guided-learning-demo.png",
                "06-app-guide-screen.png",
                "07-flir-whot-thermal.png",
                "08-tactical-cop-overview.png"
            };
            if (verifyStep < names.Length)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(verifyDir, names[verifyStep]));
                Debug.Log("LITTORAL SHOT: " + names[verifyStep]);
                verifyStep++;
                verifyWait = 0.50f;
            }
            else
            {
                Debug.Log("LITTORAL VERIFICATION COMPLETE");
                Application.Quit(0);
            }
        }

        // ---- AAA Custom Dark-Glass UI System (Responsive Desktop + Mobile Safe Area) ----
        static Font LoadCrossPlatformFont(string[] preferred, int size)
        {
            var installed = new HashSet<string>(Font.GetOSInstalledFontNames(), StringComparer.OrdinalIgnoreCase);
            var available = new List<string>();
            for (int i = 0; i < preferred.Length; i++)
                if (installed.Contains(preferred[i])) available.Add(preferred[i]);

            Font f = available.Count > 0 ? Font.CreateDynamicFontFromOSFont(available.ToArray(), size) : null;
            if (f == null) f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }

        void UpdateUiMetrics()
        {
            isTV = Application.platform == RuntimePlatform.tvOS;
            isPhone = Application.isMobilePlatform && !isTV;

            Rect safe = Screen.safeArea;
            if (safe.width < 100f || safe.height < 100f) safe = new Rect(0f, 0f, Screen.width, Screen.height);

            // Add 4% TV overscan safe inset on Apple TV so UI never clips TV bezels
            if (isTV)
            {
                float mx = Screen.width * 0.04f;
                float my = Screen.height * 0.04f;
                safe = new Rect(mx, my, Screen.width - mx * 2f, Screen.height - my * 2f);
            }

            // Device-specific virtual canvas:
            // - Phone (Android/iOS): 840x440 (big readable text & thumb targets)
            // - Apple TV (10-foot):  1000x562 (large living-room typography & focus cards)
            // - Desktop (Mac/PC):    1380x760 (full tactical workstation layout)
            float refW = isPhone ? 840f : (isTV ? 1000f : 1380f);
            float refH = isPhone ? 440f : (isTV ? 562f : 760f);

            uiScale = Clamp(Min(safe.width / refW, safe.height / refH), 0.25f, 5f);
            uiSafeX = safe.x;
            uiSafeTopGui = Screen.height - (safe.y + safe.height);
            uiW = safe.width / uiScale;
            uiH = safe.height / uiScale;
        }

        Rect FullScreenUiRect() => new Rect(-uiSafeX / uiScale, -uiSafeTopGui / uiScale, Screen.width / uiScale, Screen.height / uiScale);

        void InitStyles()
        {
            if (stylesReady) return;
            pixelTex = new Texture2D(1, 1); pixelTex.SetPixel(0, 0, Color.white); pixelTex.Apply();

            leftGradTex = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 256; x++)
            {
                float u = x / 255f;
                float a = Pow(1f - u, 1.45f) * 0.94f;
                leftGradTex.SetPixel(x, 0, new Color(0.025f, 0.035f, 0.048f, a));
            }
            leftGradTex.Apply();

            bottomGradTex = new Texture2D(1, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 128; y++)
            {
                float u = y / 127f;
                float a = Pow(1f - u, 1.5f) * 0.92f;
                bottomGradTex.SetPixel(0, y, new Color(0.025f, 0.035f, 0.048f, a));
            }
            bottomGradTex.Apply();

            uiFont = LoadCrossPlatformFont(new[] { "Helvetica Neue", "SF Pro Display", "Roboto", "Noto Sans", "Droid Sans", "Arial" }, 28);
            monoFont = LoadCrossPlatformFont(new[] { "Menlo", "SF Mono", "Monaco", "Roboto Mono", "Droid Sans Mono", "DejaVu Sans Mono", "Roboto" }, 18);

            heroTitleStyle = new GUIStyle { font = uiFont, fontSize = 46, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.95f, 0.96f, 0.98f) } };
            sectionTitleStyle = new GUIStyle { font = uiFont, fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.94f, 0.96f, 0.98f) } };
            subTitleStyle = new GUIStyle { font = uiFont, fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.92f, 0.94f, 0.96f) } };
            bodyStyle = new GUIStyle { font = uiFont, fontSize = 13, wordWrap = true, normal = { textColor = new Color(0.74f, 0.79f, 0.84f) } };
            kickerStyle = new GUIStyle { font = monoFont, fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.94f, 0.48f, 0.20f) } };
            monoStyle = new GUIStyle { font = monoFont, fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.60f, 0.80f, 0.88f) } };
            btnTextStyle = new GUIStyle { font = uiFont, fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(0.90f, 0.93f, 0.96f) } };
            btnCenterStyle = new GUIStyle { font = monoFont, fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.88f, 0.92f, 0.95f) } };
            stylesReady = true;
        }

        static readonly Color AccentOrange = new Color(0.92f, 0.44f, 0.16f, 1f);
        static readonly Color PanelObsidian = new Color(0.035f, 0.048f, 0.065f, 0.86f);
        static readonly Color BorderHairline = new Color(0.32f, 0.42f, 0.52f, 0.42f);

        void RectFill(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, pixelTex);
            GUI.color = prev;
        }

        void DrawBorder(Rect r, Color c)
        {
            RectFill(new Rect(r.x, r.y, r.width, 1), c);
            RectFill(new Rect(r.x, r.yMax - 1, r.width, 1), c);
            RectFill(new Rect(r.x, r.y, 1, r.height), c);
            RectFill(new Rect(r.xMax - 1, r.y, 1, r.height), c);
        }

        bool SleekButton(Rect r, string label, bool active = false, bool primary = false)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Color bg = primary
                ? (hover ? new Color(0.96f, 0.48f, 0.19f, 0.96f) : new Color(0.88f, 0.40f, 0.14f, 0.92f))
                : active
                    ? new Color(0.14f, 0.21f, 0.28f, 0.94f)
                    : hover
                        ? new Color(0.11f, 0.16f, 0.22f, 0.90f)
                        : new Color(0.055f, 0.075f, 0.10f, 0.84f);

            RectFill(r, bg);
            DrawBorder(r, active || primary ? AccentOrange : (hover ? new Color(0.55f, 0.68f, 0.80f, 0.7f) : BorderHairline));
            if (active && !primary)
                RectFill(new Rect(r.x, r.yMax - 2, r.width, 2), AccentOrange);

            var prevCol = btnCenterStyle.normal.textColor;
            btnCenterStyle.normal.textColor = primary ? new Color(0.05f, 0.06f, 0.08f) : (active ? AccentOrange : new Color(0.90f, 0.93f, 0.96f));
            GUI.Label(r, label, btnCenterStyle);
            btnCenterStyle.normal.textColor = prevCol;
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        bool MenuCard(Rect r, string tag, string title, string desc, bool primary = false, bool focused = false)
        {
            bool hover = r.Contains(Event.current.mousePosition) || focused;
            Color bg = focused
                ? new Color(0.20f, 0.14f, 0.09f, 0.96f)
                : primary
                    ? (hover ? new Color(0.16f, 0.12f, 0.09f, 0.94f) : new Color(0.09f, 0.08f, 0.08f, 0.90f))
                    : (hover ? new Color(0.09f, 0.13f, 0.18f, 0.92f) : new Color(0.045f, 0.062f, 0.085f, 0.84f));

            RectFill(r, bg);
            DrawBorder(r, focused || primary || hover ? AccentOrange : BorderHairline);
            if (focused)
            {
                RectFill(new Rect(r.x, r.y, r.width, 2), AccentOrange);
                RectFill(new Rect(r.x, r.yMax - 2, r.width, 2), AccentOrange);
            }
            RectFill(new Rect(r.x, r.y, focused ? 6 : (primary ? 4 : 3), r.height), focused || primary || hover ? AccentOrange : new Color(0.32f, 0.50f, 0.64f, 0.75f));

            string displayTitle = focused ? "▶  " + title : title;
            GUI.Label(new Rect(r.x + 16, r.y + 8, r.width - 28, 16), tag, focused || primary ? kickerStyle : monoStyle);
            GUI.Label(new Rect(r.x + 16, r.y + 24, r.width - 28, 24), displayTitle, subTitleStyle);
            GUI.Label(new Rect(r.x + 16, r.y + 48, r.width - 24, r.height - 54), desc, bodyStyle);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void OnGUI()
        {
            InitStyles();
            UpdateUiMetrics();
            Matrix4x4 prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(uiSafeX, uiSafeTopGui, 0f), Quaternion.identity, new Vector3(uiScale, uiScale, 1f));
            try
            {
                if (mode == AppMode.MainMenu) { DrawMainMenu(); return; }
                if (mode == AppMode.AppGuide) { DrawAppGuide(); return; }
                if (hideHud) return;
                if (mode == AppMode.GuidedDemo) { DrawGuidedDemo(); return; }
                DrawLiveOpsHud();
            }
            finally
            {
                GUI.matrix = prevMatrix;
            }
        }

        void DrawMainMenu()
        {
            float w = uiW, h = uiH;
            Rect fs = FullScreenUiRect();
            GUI.DrawTexture(new Rect(fs.x, fs.y, fs.width * (isPhone ? 0.88f : 0.68f), fs.height), leftGradTex);

            bool showFocus = isTV || hasGamepad;

            if (isPhone)
            {
                // Phone-optimized 2x2 big-button layout (large readable text + thumb targets)
                float pad = 20f;
                RectFill(new Rect(pad, 18, 36, 3), AccentOrange);
                GUI.Label(new Rect(pad + 44, 12, w - pad * 2f - 44, 18), "ANDURIL  //  AUTONOMOUS MARITIME SIM", kickerStyle);
                GUI.Label(new Rect(pad, 30, w - pad * 2f, 44), "LITTORAL OPS", sectionTitleStyle);

                float gap = 12f;
                float cw = (w - pad * 2f - gap) * 0.5f;
                float ch = Clamp((h - 140f) * 0.5f, 92f, 128f);
                float r1 = 80f, r2 = r1 + ch + gap;

                if (MenuCard(new Rect(pad, r1, cw, ch), "LIVE GAMEPLAY", "PLAY LIVE OPERATIONS",
                    "Command Lattice, jam/intercept threats, or helm the Wisp boat.", true, showFocus && menuFocusIdx == 0))
                    StartLiveOps();
                if (MenuCard(new Rect(pad + cw + gap, r1, cw, ch), "WATCH & LEARN", "GUIDED DEMO TOUR",
                    "Cinematic 6-part tour of Dive-XL, Wisp, Dive-LD, FOB & FLIR.", false, showFocus && menuFocusIdx == 1))
                    StartGuidedDemo(0);
                if (MenuCard(new Rect(pad, r2, cw, ch), "ORIENTATION", "HOW TO PLAY & GUIDE",
                    "Touch controls, optics, camera rigs, and coastal hardware.", false, showFocus && menuFocusIdx == 2))
                    mode = AppMode.AppGuide;
                if (MenuCard(new Rect(pad + cw + gap, r2, cw, ch), "ARCHIVE", "12-CHAPTER EXPLORER",
                    "Original Dustfall Atlas 12-chapter showcase & arcade.", false, showFocus && menuFocusIdx == 3))
                    onSwitchToLegacy?.Invoke();

                float by = h - 42f;
                float bw = (w - pad * 2f - 30f) / 4f;
                for (int i = 0; i < WeatherNames.Length; i++)
                {
                    if (SleekButton(new Rect(pad + i * (bw + 10f), by, bw, 32), WeatherNames[i], weather == (WeatherPreset)i))
                    {
                        weather = (WeatherPreset)i;
                        ApplyWeatherAndOptics();
                    }
                }
                return;
            }

            float lx = isTV ? 32f : 48f;
            float top = isTV ? 18f : 36f;
            RectFill(new Rect(lx, top, 44, 3), AccentOrange);
            GUI.Label(new Rect(lx + 56, top - 6, 440, 18), "ANDURIL  //  AUTONOMOUS MARITIME & COASTAL SIM", kickerStyle);

            GUI.Label(new Rect(lx - 2, top + 16, 520, 52), "LITTORAL OPS", isTV ? sectionTitleStyle : heroTitleStyle);
            if (!isTV)
                GUI.Label(new Rect(lx, top + 74, 480, 42),
                    "Raw real-world coastal defense theater. Watch guided autonomous demonstrations or take direct tactical and helm command.", bodyStyle);

            float cy = isTV ? top + 64f : top + 132f;
            float cardW = isTV ? 500f : 480f;
            float cardH = isTV ? 90f : 88f;
            float cardGap = isTV ? 10f : 12f;

            if (MenuCard(new Rect(lx, cy, cardW, cardH), "INTERACTIVE GAMEPLAY", "PLAY LIVE OPERATIONS",
                "Command Lattice sensors, jam or intercept threats, or take first-person helm of the Wisp boat.", true, showFocus && menuFocusIdx == 0))
                StartLiveOps();
            cy += cardH + cardGap;

            if (MenuCard(new Rect(lx, cy, cardW, cardH), "WATCH & LEARN", "GUIDED DEMO & LEARNING",
                "Relaxed cinematic tour through Dive-XL, Wisp, Dive-LD underwater, Sentry, Ghost-X, and FLIR.", false, showFocus && menuFocusIdx == 1))
                StartGuidedDemo(0);
            cy += cardH + cardGap;

            if (MenuCard(new Rect(lx, cy, cardW, cardH), "ORIENTATION", "HOW TO PLAY & APP GUIDE",
                "Breakdown of modes, controller & keyboard controls, thermal sensors, and autonomous hardware.", false, showFocus && menuFocusIdx == 2))
                mode = AppMode.AppGuide;
            cy += cardH + cardGap;

            if (MenuCard(new Rect(lx, cy, cardW, cardH), "PRESERVED ARCHIVE", "12-CHAPTER PRODUCT EXPLORER & ARCADE",
                "Open the original Dustfall Atlas 12-chapter interactive catalog and flight arcade.", false, showFocus && menuFocusIdx == 3))
                onSwitchToLegacy?.Invoke();

            // Clean bottom atmosphere & controller/quit bar
            float barY = h - 46f;
            GUI.Label(new Rect(lx, barY + 6, 112, 20), "ATMOSPHERE:", monoStyle);
            float wx = lx + 110f;
            for (int i = 0; i < WeatherNames.Length; i++)
            {
                if (SleekButton(new Rect(wx, barY, 108, 30), WeatherNames[i], weather == (WeatherPreset)i))
                {
                    weather = (WeatherPreset)i;
                    ApplyWeatherAndOptics();
                }
                wx += 114f;
            }

            if (showFocus)
                GUI.Label(new Rect(w - 390, barY + 6, 370, 22), "D-PAD / STICK: SELECT  ·  ✕: CONFIRM  ·  L1/R1: WEATHER", monoStyle);
            else
                if (SleekButton(new Rect(w - 110, barY, 80, 30), "QUIT")) Application.Quit();

            // Subtle live scene caption bottom-right
            if (!isTV)
            {
                GUI.Label(new Rect(w - 380, h - 94, 350, 18), "LIVE REAL-TIME SCENE  ·  NORTH ATLANTIC HARBOR", monoStyle);
                GUI.Label(new Rect(w - 380, h - 74, 350, 20), "Dive-XL XLAUV moored at floodlit concrete quay", bodyStyle);
            }
        }

        void DrawAppGuide()
        {
            float w = uiW, h = uiH;
            RectFill(FullScreenUiRect(), new Color(0.025f, 0.036f, 0.050f, 0.92f));

            string modesTxt =
                "GUIDED DEMO & LEARNING\nSit back and watch an automated 6-part tour of Dive-XL, the Wisp patrol boat, Dive-LD underwater, the hilltop FOB, Ghost-X, and FLIR thermal optics.\n\n" +
                "PLAY LIVE OPERATIONS\nCommand the coastal sector in real time: monitor threats on Lattice, jam RF links with Pulsar EW, authorize Roadrunner-M intercepts, or drive the Wisp patrol boat.\n\n" +
                "12-CHAPTER EXPLORER & ARCADE\nAccess all 12 preserved Dustfall Atlas chapters from the Main Menu.";
            string controlsTxt = (isTV || hasGamepad)
                ? "PS4 / GAMEPAD CONTROLS\nD-PAD / L-STICK   Select Menu Cards / Tracks\n✕ (CROSS)         Confirm / Launch Intercept\n□ (SQUARE)        Jam Selected Threat / Pause Demo\n△ (TRIANGLE)      Toggle First-Person Wisp Boat Helm\n○ (CIRCLE)        Back to Main Menu\nL1 / R1           Switch Camera Rigs / Demo Chapters\nR-STICK           Orbit Camera / Helm Look\nL2 / R2           Zoom In/Out (or Boat Reverse / Throttle)\nD-PAD L / R       Cycle Weather & EO / FLIR Optics"
                : "DRAG / PINCH   Orbit camera & pinch to zoom\n" +
                  "TOP BAR / 1–6  Switch rigs (Boat, Dive-XL, Subsea, FOB, Ghost-X, COP)\n" +
                  "HELM (G)       Take First-Person Helm of Wisp Patrol Boat\n" +
                  "W/S or ▲/▼     Throttle forward / reverse (in Helm)\n" +
                  "A/D or ◀/▶     Steer rudder (in Helm) or Orbit camera\n" +
                  "JAM (J)        Jam selected threat with Pulsar-L EW\n" +
                  "INTERCEPT      Authorize Roadrunner-M / Copperhead-M launch\n" +
                  "T / N          Cycle Weather & Optics (EO / FLIR)\n" +
                  "ESC / BACK     Return cleanly to Main Menu anytime";
            string assetsTxt =
                "DIVE-XL (Harbor Quay)\nExtra-large autonomous submarine moored under the gantry crane.\n\n" +
                "WISP PATROL VESSEL (Offshore)\n14 m coastal craft with passive 360° infrared turret.\n\n" +
                "DIVE-LD & SEABED SENTRY (Underwater)\nAutonomous UUV & seafloor acoustic node guarding the subsea cable.\n\n" +
                "MARITIME SENTRY, PULSAR & ROADRUNNER (Hilltop FOB)\nSolar tower, RF jammer, and twin-turbojet VTOL interceptor Nest.\n\n" +
                "HOSTILE THREATS\nBarb fast attack USVs, Lamprey midget sub, Kestrel drones, and Spear missiles.";

            if (isPhone || isTV)
            {
                float pad = 20f;
                GUI.Label(new Rect(pad, 14, 340, 28), "HOW TO PLAY & GUIDE", sectionTitleStyle);
                if (SleekButton(new Rect(w - 150, 12, 130, 32), isTV ? "○  MENU" : "BACK TO MENU", false, true)) EnterMainMenu();

                string[] tabLabels = { "01 MODES", "02 CONTROLS", "03 HARDWARE" };
                float tw = (w - pad * 2f - 20f) / 3f;
                for (int i = 0; i < 3; i++)
                    if (SleekButton(new Rect(pad + i * (tw + 10f), 52, tw, 32), tabLabels[i], phoneGuideTab == i))
                        phoneGuideTab = i;

                Rect card = new Rect(pad, 92, w - pad * 2f, h - 148f);
                RectFill(card, PanelObsidian); DrawBorder(card, BorderHairline);
                string body = phoneGuideTab == 0 ? modesTxt : (phoneGuideTab == 1 ? controlsTxt : assetsTxt);
                GUI.Label(new Rect(card.x + 18, card.y + 16, card.width - 36, card.height - 32), body, bodyStyle);

                if (SleekButton(new Rect(pad, h - 46, 220, 36), isTV ? "✕  PLAY LIVE OPS" : "PLAY LIVE OPERATIONS", false, true)) StartLiveOps();
                if (SleekButton(new Rect(pad + 232, h - 46, 210, 36), isTV ? "△  GUIDED DEMO" : "START GUIDED DEMO")) StartGuidedDemo(0);
                return;
            }

            float dpad = 44f;
            RectFill(new Rect(dpad, 34, 44, 3), AccentOrange);
            GUI.Label(new Rect(dpad + 56, 28, 360, 18), "LITTORAL OPS  //  ORIENTATION & CONTROLS", kickerStyle);
            GUI.Label(new Rect(dpad, 52, 520, 40), "How to Play & Explore", sectionTitleStyle);

            if (SleekButton(new Rect(w - 210, 42, 166, 36), "BACK TO MENU", false, true))
                EnterMainMenu();

            float colW = (w - dpad * 2f - 32f) / 3f;
            float top = 108f, cardH = h - 182f;

            Rect c1 = new Rect(dpad, top, colW, cardH);
            RectFill(c1, PanelObsidian); DrawBorder(c1, BorderHairline);
            GUI.Label(new Rect(c1.x + 18, c1.y + 16, colW - 36, 20), "01  /  TWO WAYS TO EXPERIENCE", kickerStyle);
            GUI.Label(new Rect(c1.x + 18, c1.y + 38, colW - 36, 24), "Learning vs. Live Gameplay", subTitleStyle);
            GUI.Label(new Rect(c1.x + 18, c1.y + 70, colW - 36, cardH - 86), modesTxt, bodyStyle);

            Rect c2 = new Rect(dpad + colW + 16f, top, colW, cardH);
            RectFill(c2, PanelObsidian); DrawBorder(c2, BorderHairline);
            GUI.Label(new Rect(c2.x + 18, c2.y + 16, colW - 36, 20), "02  /  CONTROLS & OPTICS", kickerStyle);
            GUI.Label(new Rect(c2.x + 18, c2.y + 38, colW - 36, 24), "Touch, Gamepad & Keyboard", subTitleStyle);
            GUI.Label(new Rect(c2.x + 18, c2.y + 70, colW - 36, cardH - 86), controlsTxt, bodyStyle);

            Rect c3 = new Rect(dpad + (colW + 16f) * 2f, top, colW, cardH);
            RectFill(c3, PanelObsidian); DrawBorder(c3, BorderHairline);
            GUI.Label(new Rect(c3.x + 18, c3.y + 16, colW - 36, 20), "03  /  MULTI-DOMAIN ASSETS", kickerStyle);
            GUI.Label(new Rect(c3.x + 18, c3.y + 38, colW - 36, 24), "Hardware in This Theater", subTitleStyle);
            GUI.Label(new Rect(c3.x + 18, c3.y + 70, colW - 36, cardH - 86), assetsTxt, bodyStyle);

            if (SleekButton(new Rect(dpad, h - 56, 236, 38), "LAUNCH LIVE OPERATIONS", false, true)) StartLiveOps();
            if (SleekButton(new Rect(dpad + 252, h - 56, 236, 38), "START GUIDED DEMO")) StartGuidedDemo(0);
        }

        void DrawGuidedDemo()
        {
            float w = uiW, h = uiH;
            Rect fs = FullScreenUiRect();
            var ch = DemoChapters[demoSlide];

            float gradH = isPhone ? 170f : 210f;
            GUI.DrawTexture(new Rect(fs.x, h - gradH, fs.width, fs.yMax - (h - gradH)), bottomGradTex);

            if (SleekButton(new Rect(16, 12, 108, 34), isTV ? "○  MENU" : "MENU")) { EnterMainMenu(); return; }
            GUI.Label(new Rect(w - 230, 18, 214, 20), $"GUIDED  ·  0{demoSlide + 1} / 0{DemoChapters.Length}", monoStyle);

            float lx = 24f, ly = isPhone ? h - 144f : h - 156f;
            float btnBlockW = isPhone ? 344f : 460f;
            float maxTextW = Max(320f, w - btnBlockW - 44f);
            RectFill(new Rect(lx, ly, 36, 3), AccentOrange);
            GUI.Label(new Rect(lx + 44, ly - 6, maxTextW, 18), ch.kicker, kickerStyle);
            GUI.Label(new Rect(lx, ly + 14, maxTextW, 30), ch.title, sectionTitleStyle);
            GUI.Label(new Rect(lx, ly + 46, maxTextW, 24), ch.summary, subTitleStyle);
            if (!isPhone)
                GUI.Label(new Rect(lx, ly + 72, maxTextW, 40), ch.detail, bodyStyle);

            float prog = Clamp01(demoTimer / 12f);
            RectFill(new Rect(lx, h - 24f, maxTextW, 3f), new Color(1, 1, 1, 0.18f));
            RectFill(new Rect(lx, h - 24f, maxTextW * prog, 3f), AccentOrange);

            float rx = w - btnBlockW - 16f, ry = h - 52f;
            float bw = isPhone ? 62f : 76f;
            if (SleekButton(new Rect(rx, ry, bw, 36), isTV ? "L1" : "PREV")) ApplyDemoChapter(demoSlide - 1);
            if (SleekButton(new Rect(rx + bw + 6, ry, bw + 12, 36), demoPaused ? "RESUME" : "PAUSE", demoPaused)) demoPaused = !demoPaused;
            if (SleekButton(new Rect(rx + bw * 2 + 24, ry, bw, 36), isTV ? "R1" : "NEXT")) ApplyDemoChapter(demoSlide + 1);
            if (SleekButton(new Rect(rx + bw * 3 + 32, ry, isPhone ? 124f : 180f, 36), isTV ? "✕  PLAY" : "TAKE CONTROL", false, true))
            {
                mode = AppMode.LiveOps;
                demoPaused = false;
            }
        }

        void DrawLiveOpsHud()
        {
            float w = uiW, h = uiH;
            Rect fs = FullScreenUiRect();

            // FLIR Thermal Center Reticle
            if (optics != OpticsMode.EO)
            {
                Color ret = optics == OpticsMode.FlirWhot ? new Color(0.28f, 1f, 0.50f, 0.85f) : new Color(0.08f, 0.12f, 0.10f, 0.85f);
                float cx = w * 0.5f, cy = h * 0.5f;
                RectFill(new Rect(cx - 26, cy - 1, 18, 2), ret);
                RectFill(new Rect(cx + 8, cy - 1, 18, 2), ret);
                RectFill(new Rect(cx - 1, cy - 26, 2, 18), ret);
                RectFill(new Rect(cx - 1, cy + 8, 2, 18), ret);
                GUI.Label(new Rect(cx - 110, cy + 36, 260, 22),
                    $"SENSOR: {OpticsNames[(int)optics]}   ALT: {mainCam.transform.position.y:F1}m", monoStyle);
            }

            // Sleek Dark-Obsidian Top Command Bar (bleeds edge-to-edge behind notch)
            float topBarH = isPhone ? 50f : 46f;
            RectFill(new Rect(fs.x, fs.y, fs.width, topBarH - fs.y), PanelObsidian);
            RectFill(new Rect(fs.x, topBarH - 1, fs.width, 1), BorderHairline);

            if (isPhone || isTV)
            {
                float bh = isPhone ? 36f : 32f;
                float by = (topBarH - bh) * 0.5f;
                if (SleekButton(new Rect(8, by, 78, bh), isTV ? "○ MENU" : "MENU")) { EnterMainMenu(); return; }

                // Compact Rig Switcher (< RIG >) so buttons stay big and legible on Phone & Apple TV
                if (SleekButton(new Rect(92, by, 38, bh), isTV ? "L1" : "◀"))
                {
                    sim.SetManualHelm(false);
                    SelectRig((CameraRig)(((int)activeRig + 5) % 6));
                }
                SleekButton(new Rect(134, by, 140, bh), RigNames[(int)activeRig], !sim.manualHelm);
                if (SleekButton(new Rect(278, by, 38, bh), isTV ? "R1" : "▶"))
                {
                    sim.SetManualHelm(false);
                    SelectRig((CameraRig)(((int)activeRig + 1) % 6));
                }

                if (SleekButton(new Rect(324, by, 86, bh), sim.manualHelm ? "HELM ON" : (isTV ? "△ HELM" : "HELM"), sim.manualHelm, sim.manualHelm))
                {
                    bool next = !sim.manualHelm;
                    sim.SetManualHelm(next);
                    if (next) { activeRig = CameraRig.WispPatrolDeck; freeFlight = false; helmLookYaw = 0f; }
                }

                if (SleekButton(new Rect(w - (isPhone ? 298 : 226), by, 102, bh), WeatherNames[(int)weather]))
                {
                    weather = (WeatherPreset)(((int)weather + 1) % 4);
                    ApplyWeatherAndOptics();
                }
                if (SleekButton(new Rect(w - (isPhone ? 190 : 118), by, 92, bh), OpticsNames[(int)optics], optics != OpticsMode.EO))
                {
                    optics = (OpticsMode)(((int)optics + 1) % 3);
                    ApplyWeatherAndOptics();
                }
                if (isPhone)
                {
                    if (SleekButton(new Rect(w - 92, by, 84, bh), phoneCopOpen ? "HIDE COP" : $"COP ({sim.tracks.Count})", phoneCopOpen, !phoneCopOpen && sim.tracks.Count > 0))
                        phoneCopOpen = !phoneCopOpen;
                }
            }
            else
            {
                if (SleekButton(new Rect(10, 8, 84, 30), "MENU")) { EnterMainMenu(); return; }

                float bx = 100f;
                for (int i = 0; i < RigNames.Length; i++)
                {
                    bool on = activeRig == (CameraRig)i && !freeFlight && !sim.manualHelm;
                    if (SleekButton(new Rect(bx, 8, 96, 30), RigNames[i], on))
                    {
                        sim.SetManualHelm(false);
                        SelectRig((CameraRig)i);
                    }
                    bx += 100f;
                }

                if (SleekButton(new Rect(bx + 4, 8, 86, 30), sim.manualHelm ? "HELM ON" : "G: HELM", sim.manualHelm, sim.manualHelm))
                {
                    bool next = !sim.manualHelm;
                    sim.SetManualHelm(next);
                    if (next) { activeRig = CameraRig.WispPatrolDeck; freeFlight = false; helmLookYaw = 0f; }
                }

                if (SleekButton(new Rect(w - 396, 8, 112, 30), "T: " + WeatherNames[(int)weather]))
                {
                    weather = (WeatherPreset)(((int)weather + 1) % 4);
                    ApplyWeatherAndOptics();
                }
                if (SleekButton(new Rect(w - 278, 8, 98, 30), "N: " + OpticsNames[(int)optics], optics != OpticsMode.EO))
                {
                    optics = (OpticsMode)(((int)optics + 1) % 3);
                    ApplyWeatherAndOptics();
                }
                if (SleekButton(new Rect(w - 174, 8, 82, 30), freeFlight ? "F: FREE" : "F: ORBIT", freeFlight))
                {
                    freeFlight = !freeFlight;
                    if (freeFlight && mainCam != null) { freePos = mainCam.transform.position; freeEuler = mainCam.transform.eulerAngles; }
                }
                if (SleekButton(new Rect(w - 86, 8, 76, 30), "GUIDE")) mode = AppMode.AppGuide;
            }

            // Right-Hand Sleek Lattice Track Details & Tasks Panel (collapsible drawer on Phone)
            bool showCop = !isPhone || phoneCopOpen;
            if (showCop)
            {
                float pw = isPhone ? 286f : 316f;
                float px = w - pw - 10f, py = topBarH + 8f, ph = h - topBarH - 52f;
                RectFill(new Rect(px, py, pw, ph), PanelObsidian);
                DrawBorder(new Rect(px, py, pw, ph), BorderHairline);

                float y = py + 10f;
                GUI.Label(new Rect(px + 12, y, pw - 24, 20), $"LATTICE COP  ·  WAVE {sim.wave}", subTitleStyle); y += 21f;
                GUI.Label(new Rect(px + 12, y, pw - 24, 18), $"BASE {sim.baseIntegrity}%  ·  CP {sim.commandPoints}  ·  KILLS {sim.threatsDefeated}", monoStyle); y += 22f;

                if (SleekButton(new Rect(px + 10, y, pw - 20, 28), sim.autoEngageRoe ? "ROE: AUTO-ENGAGE" : "ROE: MANUAL AUTH", sim.autoEngageRoe))
                    sim.autoEngageRoe = !sim.autoEngageRoe;
                y += 34f;

                int maxTracks = Clamp(FloorToInt((ph - 230f) / 44f), 2, isPhone ? 3 : 6);
                GUI.Label(new Rect(px + 12, y, pw - 24, 18), $"FUSED TRACKS ({sim.tracks.Count})", monoStyle); y += 19f;
                for (int i = 0; i < sim.tracks.Count && i < maxTracks; i++)
                {
                    var trk = sim.tracks[i];
                    bool sel = i == selectedTrackIdx;
                    Rect rowR = new Rect(px + 10, y, pw - 20, 40);
                    RectFill(rowR, sel ? new Color(0.14f, 0.21f, 0.28f, 0.92f) : new Color(0.06f, 0.085f, 0.115f, 0.78f));
                    DrawBorder(rowR, sel ? AccentOrange : new Color(0.24f, 0.32f, 0.40f, 0.35f));
                    Color dot = trk.state == TrackState.Hostile ? new Color(0.95f, 0.24f, 0.20f) : new Color(0.95f, 0.76f, 0.22f);
                    RectFill(new Rect(rowR.x + 6, rowR.y + 6, 4, 28), dot);
                    if (GUI.Button(rowR, "", GUIStyle.none)) selectedTrackIdx = i;

                    GUI.Label(new Rect(rowR.x + 15, rowR.y + 2, pw - 40, 18), $"{trk.trackId} · {trk.entity.displayName.ToUpperInvariant()}", btnTextStyle);
                    GUI.Label(new Rect(rowR.x + 15, rowR.y + 20, pw - 40, 18), $"{trk.entity.classification} ({RoundToInt(trk.confidence * 100)}%)", bodyStyle);
                    y += 44f;
                }

                if (sim.tracks.Count > 0)
                {
                    selectedTrackIdx = Clamp(selectedTrackIdx, 0, sim.tracks.Count - 1);
                    var sel = sim.tracks[selectedTrackIdx];
                    y += 4f;
                    RectFill(new Rect(px + 10, y, pw - 20, 1), BorderHairline); y += 8f;
                    GUI.Label(new Rect(px + 12, y, pw - 24, 18), $"{sel.trackId} · {sel.state.ToString().ToUpperInvariant()} · {sel.sourceSensor}", monoStyle); y += 20f;

                    float halfW = (pw - 26f) * 0.5f;
                    if (SleekButton(new Rect(px + 10, y, halfW, 34), isTV ? "□  JAM" : "JAM (PULSAR)")) sim.IssueJamTask(sel);
                    if (SleekButton(new Rect(px + 16 + halfW, y, halfW, 34), isTV ? "✕  INTERCEPT" : "INTERCEPT", false, true)) sim.IssueInterceptTask(sel);
                    y += 40f;
                }

                if (!isPhone && y < py + ph - 44f)
                {
                    RectFill(new Rect(px + 10, y, pw - 20, 1), BorderHairline); y += 8f;
                    GUI.Label(new Rect(px + 12, y, pw - 24, 18), "ACTIVE AUTONOMOUS TASKS", monoStyle); y += 19f;
                    int shownTasks = 0;
                    for (int i = 0; i < sim.tasks.Count && shownTasks < 3 && y < py + ph - 26f; i++)
                    {
                        var t = sim.tasks[i];
                        if (t.status != TaskStatus.Executing) continue;
                        shownTasks++;
                        GUI.Label(new Rect(px + 12, y, pw - 96, 20), $"{t.assetName} · {t.kind} ({t.elapsed:F0}s)", bodyStyle);
                        if (SleekButton(new Rect(px + pw - 78, y - 2, 68, 24), "STOP")) sim.CancelTask(t);
                        y += 26f;
                    }
                    if (shownTasks == 0)
                        GUI.Label(new Rect(px + 12, y, pw - 24, 18), "Standing by · Autonomous watch active", bodyStyle);
                }
            }

            // Bottom-Left 2D Tactical Radar Minimap (hidden on phone while helming so thumbs have space)
            if (!isPhone || !sim.manualHelm)
                DrawTacticalMinimap(new Rect(12, h - (isPhone ? 168 : 220), isPhone ? 154 : 210, isPhone ? 124 : 172));

            // Optional Reference Photo
            if (showRefPhoto && refPhotoTex != null)
            {
                Rect pr = new Rect(14, topBarH + 8, 340, 212);
                RectFill(pr, PanelObsidian); DrawBorder(pr, BorderHairline);
                GUI.DrawTexture(new Rect(pr.x + 6, pr.y + 6, pr.width - 12, pr.height - 30), refPhotoTex, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(pr.x + 8, pr.y + pr.height - 22, 260, 18), "LOCAL REF: " + refPhotoLabel, monoStyle);
                if (SleekButton(new Rect(pr.x + pr.width - 42, pr.y + pr.height - 22, 36, 18), "X")) showRefPhoto = false;
            }

            // Marine Bridge Telemetry Strip + Touch Helm Controls when manually helming
            if (sim.manualHelm)
            {
                int hdg = RoundToInt((sim.helmHeadingDeg + 360f) % 360f);
                if (isPhone)
                {
                    Rect hr = new Rect(12, topBarH + 8, 340, 34);
                    RectFill(hr, PanelObsidian); DrawBorder(hr, AccentOrange);
                    GUI.Label(new Rect(hr.x + 10, hr.y + 8, hr.width - 20, 20),
                        $"HELM · HDG {hdg:000}° · {sim.BoatKnots:F1} KTS · THR {RoundToInt(sim.helmThrottle * 100)}%", monoStyle);

                    float ty = h - 104f;
                    if (TouchHoldButton(new Rect(16, ty, 64, 56), "◀")) touchStr -= 1f;
                    if (TouchHoldButton(new Rect(88, ty, 64, 56), "▶")) touchStr += 1f;
                    if (TouchHoldButton(new Rect(w - 224, ty, 66, 56), "▲")) { touchThr += 1f; touchFlank = true; }
                    if (TouchHoldButton(new Rect(w - 150, ty, 66, 56), "▼")) touchThr -= 1f;
                    if (SleekButton(new Rect(w - 76, ty, 64, 56), helmFirstPerson ? "3RD" : "1ST")) helmFirstPerson = !helmFirstPerson;
                }
                else
                {
                    float mw = isTV ? 420f : 540f;
                    float hx = isTV ? 232f : 236f;
                    Rect hr = new Rect(hx, h - 88f, mw, 40f);
                    RectFill(hr, PanelObsidian); DrawBorder(hr, AccentOrange);
                    GUI.Label(new Rect(hr.x + 12, hr.y + 11, hr.width - 24, 22),
                        $"HELM · HDG {hdg:000}° · {sim.BoatKnots:F1} KTS · THR {RoundToInt(sim.helmThrottle * 100)}%",
                        monoStyle);

                    if (!isTV)
                    {
                        float tx = hx + mw + 10f, ty = h - 92f;
                        if (TouchHoldButton(new Rect(tx, ty, 44, 44), "◀")) touchStr -= 1f;
                        if (TouchHoldButton(new Rect(tx + 48, ty, 44, 44), "▶")) touchStr += 1f;
                        if (TouchHoldButton(new Rect(tx + 98, ty, 52, 44), "▲")) { touchThr += 1f; touchFlank = true; }
                        if (TouchHoldButton(new Rect(tx + 154, ty, 52, 44), "▼")) touchThr -= 1f;
                        if (SleekButton(new Rect(tx + 212, ty, 58, 44), helmFirstPerson ? "3RD" : "1ST")) helmFirstPerson = !helmFirstPerson;
                    }
                }
            }

            // Bottom Status Telemetry Strip (bleeds edge-to-edge)
            RectFill(new Rect(fs.x, h - 36, fs.width, fs.yMax - (h - 36)), PanelObsidian);
            RectFill(new Rect(fs.x, h - 36, fs.width, 1), BorderHairline);
            GUI.Label(new Rect(12, h - 27, w * 0.48f, 22), sim.lastEvent, monoStyle);
            string hint = (isTV || hasGamepad)
                ? "R-STICK: ORBIT · L2/R2: ZOOM/THR · L1/R1: RIGS · △: HELM · □: JAM · ✕: INTERCEPT"
                : (isPhone ? "DRAG ORBIT · PINCH ZOOM · TAP COP FOR TRACKS" : "DRAG ORBIT · SCROLL ZOOM · G HELM · J JAM · SPACE INTERCEPT");
            GUI.Label(new Rect(w - (isPhone ? 360 : 540), h - 27, isPhone ? 348 : 528, 22), hint, bodyStyle);
        }

        bool TouchHoldButton(Rect r, string label)
        {
            bool pressed = GUI.RepeatButton(r, GUIContent.none, GUIStyle.none);
            bool hover = r.Contains(Event.current.mousePosition);
            RectFill(r, pressed ? AccentOrange : (hover ? new Color(0.14f, 0.21f, 0.28f, 0.94f) : PanelObsidian));
            DrawBorder(r, pressed ? AccentOrange : BorderHairline);
            var prevCol = btnCenterStyle.normal.textColor;
            btnCenterStyle.normal.textColor = pressed ? new Color(0.05f, 0.06f, 0.08f) : new Color(0.92f, 0.95f, 0.98f);
            GUI.Label(r, label, btnCenterStyle);
            btnCenterStyle.normal.textColor = prevCol;
            return pressed;
        }

        void DrawTacticalMinimap(Rect r)
        {
            RectFill(r, PanelObsidian);
            DrawBorder(r, BorderHairline);
            GUI.Label(new Rect(r.x + 8, r.y + 5, 190, 16), "COP // 500M LITTORAL SECTOR", monoStyle);

            Vector2 MapPt(Vector3 wp)
            {
                float u = Clamp01((wp.x + 180f) / 420f);
                float v = Clamp01(1f - (wp.z + 150f) / 380f);
                return new Vector2(r.x + 8 + u * (r.width - 16), r.y + 22 + v * (r.height - 30));
            }

            RectFill(new Rect(r.x + r.width * 0.5f, r.y + 22, 1, r.height - 30), new Color(0.24f, 0.42f, 0.48f, 0.25f));
            RectFill(new Rect(r.x + 8, r.y + 22 + (r.height - 30) * 0.5f, r.width - 16, 1), new Color(0.24f, 0.42f, 0.48f, 0.25f));

            foreach (var f in sim.friendlies)
            {
                Vector2 pt = MapPt(f.position);
                RectFill(new Rect(pt.x - 3, pt.y - 3, 6, 6), new Color(0.22f, 0.68f, 1.0f, 0.95f));
            }
            foreach (var trk in sim.tracks)
            {
                Vector2 pt = MapPt(trk.entity.position);
                Color c = trk.state == TrackState.Hostile ? new Color(1f, 0.24f, 0.20f) : new Color(1f, 0.78f, 0.22f);
                RectFill(new Rect(pt.x - 3.5f, pt.y - 3.5f, 7, 7), c);
            }
        }

        void OnDestroy()
        {
            sim?.Dispose();
            if (skyMat) Destroy(skyMat);
            if (pixelTex) Destroy(pixelTex);
            if (leftGradTex) Destroy(leftGradTex);
            if (bottomGradTex) Destroy(bottomGradTex);
            if (refPhotoTex) Destroy(refPhotoTex);
        }
    }
}
