using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Dustfall
{
    public partial class Game
    {
        enum InputStyle { KeyboardMouse, Gamepad, Touch }

        InputStyle inputStyle;
        bool hasGamepad, hasLocalRefPack;
        float uiSafeX, uiSafeTop, uiFullX, uiFullY, uiFullW, uiFullH;

        // Unified per-frame gamepad & navigation state
        int navX, navY;
        float navHoldX, navHoldY;
        bool gpConfirm, gpBack, gpSquare, gpTriangle, gpL1, gpR1, gpL2Down, gpR2Down, gpL3, gpR3, gpStart, gpSelect;
        bool gpConfirmHeld, gpSquareHeld, gpBoostHeld, gpL2Prev, gpR2Prev;
        Vector2 gpLeftStick, gpRightStick;
        float gpL2, gpR2;
        bool inBack, inConfirm;
        bool padAnyAction;

        // DualSense rumble / haptics & tvOS exit grace timer
        float rumbleTime, rumbleLow, rumbleHigh;
        float tvExitGrace;
        bool tvWasAtRoot;
        Color lastLightBarColor = Color.clear;

        // Touch gesture & virtual control state (Android phone)
        int orbitFingerId = -1;
        Vector2 orbitFingerStart;
        bool orbitFingerMoved;
        bool touchSceneTap;
        int joyFingerId = -1;
        Vector2 joyOriginUi, touchMoveVec;
        int aimFingerId = -1;
        bool touchAimFire;
        float catalogScroll, sourceScroll;
        int listScrollFingerId = -1;
        float listScrollLastY, listScrollTravel;
        bool listSuppressClick;

        // Controller focus indices across menus & overlays
        int homeFocus, pauseFocus, debriefFocus, challengePauseFocus;
        bool flightPointerInitialized;
        TouchScreenKeyboard mobileKeyboard;

        // Built-in Apple TV / PS5 virtual keyboard for Callsign entry
        static readonly string[] KbRows = { "ABCDEFGH", "IJKLMNOP", "QRSTUVWX", "YZ012345", "6789-_ " };
        static readonly string[] PresetCallsigns = { "ATLAS", "VANGUARD", "KESTREL", "WARDEN", "FINCH", "EMBER" };
        int kbRow, kbCol, presetIndex;

        bool IsTV => Application.platform == RuntimePlatform.tvOS;
        bool IsPhone => Application.isMobilePlatform && !IsTV;
        bool CanQuit => !IsTV && !Application.isMobilePlatform;
        bool CanToggleWindow => !IsTV && !Application.isMobilePlatform;
        bool CanOpenUrls => !IsTV;
        bool PadUI => !qa && !filming && (IsTV || inputStyle == InputStyle.Gamepad);
        bool TouchUI => !qa && !filming && IsPhone && inputStyle != InputStyle.Gamepad;
        string DeviceLabel => IsTV ? "Apple TV" : Application.platform == RuntimePlatform.Android ? "Android device" : Application.isMobilePlatform ? "device" : "Mac";

        void InitPlatformAndControls()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            if (IsTV)
            {
                inputStyle = InputStyle.Gamepad;
                QualitySettings.vSyncCount = 1;
                Application.targetFrameRate = 60;
                detailHud = true;
#if UNITY_TVOS && !UNITY_EDITOR
                UnityEngine.tvOS.Remote.touchesEnabled = false;
                UnityEngine.tvOS.Remote.reportAbsoluteDpadValues = false;
#endif
            }
            else if (IsPhone)
            {
                inputStyle = InputStyle.Touch;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 60;
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
                detailHud = true;
            }
            else
            {
                inputStyle = InputStyle.KeyboardMouse;
                QualitySettings.vSyncCount = 1;
                Application.targetFrameRate = 90;
            }

            hasLocalRefPack = CheckLocalRefPack();
            ApplyPlatformRenderTuning();
            UpdateLayout();
            SyncTvOSRemote();
        }

        static bool CheckLocalRefPack()
        {
            if (Application.platform == RuntimePlatform.tvOS || Application.isMobilePlatform)
                return false;
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "anduril-context-pack", "model_ready");
                return Directory.Exists(dir);
            }
            catch { return false; }
        }

        void ApplyPlatformRenderTuning()
        {
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (urp == null) return;

            if (IsPhone)
            {
                // Cap effective mobile render height near 1080p with 2x MSAA & 2 shadow cascades for cool, locked 60 FPS on Android phones.
                float scale = Screen.height > 1080 ? Clamp(1080f / Screen.height, 0.72f, 1f) : 1f;
                urp.renderScale = scale;
                urp.msaaSampleCount = 2;
                urp.shadowCascadeCount = 2;
                urp.shadowDistance = 115f;
                if (cam) cam.allowHDR = false;
            }
            else if (IsTV)
            {
                // Keep Apple TV 4K & Apple TV HD locked at 60 FPS on Metal without unused HDR FP16 buffers.
                bool is4K = Screen.height > 1440;
                urp.renderScale = is4K ? 0.85f : 1f;
                urp.msaaSampleCount = is4K ? 2 : 4;
                urp.shadowCascadeCount = 2;
                urp.shadowDistance = 150f;
                if (cam) cam.allowHDR = false;
            }
        }

        void UpdateLayout()
        {
            float sw = Max(1f, Screen.width);
            float sh = Max(1f, Screen.height);
            Rect safe = (qa || filming) ? new Rect(0f, 0f, sw, sh) : Screen.safeArea;
            if (safe.width < 100f || safe.height < 100f) safe = new Rect(0f, 0f, sw, sh);

            // Apply 4.5% Apple TV overscan safe inset so nothing clips living-room bezels.
            if (IsTV && !qa && !filming)
            {
                float mx = sw * 0.045f;
                float my = sh * 0.045f;
                float xMin = Max(safe.xMin, mx);
                float yMin = Max(safe.yMin, my);
                float xMax = Min(safe.xMax, sw - mx);
                float yMax = Min(safe.yMax, sh - my);
                safe = Rect.MinMaxRect(xMin, yMin, Max(xMin + 100f, xMax), Max(yMin + 100f, yMax));
            }

            float refW = (IsPhone && !qa && !filming) ? 1040f : (IsTV && !qa && !filming) ? 1360f : 1440f;
            float refH = (IsPhone && !qa && !filming) ? 600f : (IsTV && !qa && !filming) ? 765f : 850f;

            S = Clamp(Min(safe.width / refW, safe.height / refH), 0.25f, 6f);
            uiSafeX = safe.x;
            uiSafeTop = sh - (safe.y + safe.height);
            W = safe.width / S;
            H = safe.height / S;
            L = W * ((IsPhone && !qa && !filming) ? 0.036f : 0.052f);

            uiFullX = -uiSafeX / S;
            uiFullY = -uiSafeTop / S;
            uiFullW = sw / S;
            uiFullH = sh / S;
        }

        Vector2 ScreenTopLeftToUi(Vector2 topLeft) => new Vector2((topLeft.x - uiSafeX) / S, (topLeft.y - uiSafeTop) / S);

        Vector2 TouchPosToUi(Vector2 bottomLeftPos) => new Vector2((bottomLeftPos.x - uiSafeX) / S, ((Screen.height - bottomLeftPos.y) - uiSafeTop) / S);

        Vector3 WorldToUi(Vector3 worldPos)
        {
            var p = cam.WorldToScreenPoint(worldPos);
            return new Vector3((p.x - uiSafeX) / S, ((Screen.height - p.y) - uiSafeTop) / S, p.z);
        }

        void FullBox(Color c) => Box(uiFullX, uiFullY, uiFullW, uiFullH, c);

        static bool IsSiriOrMicroRemote(Gamepad gp)
        {
            if (gp == null) return false;
            string n = (gp.name + " " + gp.displayName + " " + gp.layout).ToLowerInvariant();
            return n.Contains("remote") || n.Contains("microgamepad") || n.Contains("siri");
        }

        static bool HasGamepadActivity(Gamepad gp)
        {
            if (gp == null || !gp.enabled) return false;
            return gp.buttonSouth.isPressed || gp.buttonEast.isPressed || gp.buttonWest.isPressed || gp.buttonNorth.isPressed
                || gp.leftShoulder.isPressed || gp.rightShoulder.isPressed || gp.startButton.isPressed || gp.selectButton.isPressed
                || gp.leftStickButton.isPressed || gp.rightStickButton.isPressed
                || gp.dpad.ReadValue().sqrMagnitude > 0.04f
                || gp.leftStick.ReadValue().sqrMagnitude > 0.06f
                || gp.rightStick.ReadValue().sqrMagnitude > 0.06f
                || gp.leftTrigger.ReadValue() > 0.15f || gp.rightTrigger.ReadValue() > 0.15f;
        }

        static Gamepad ActiveGamepad()
        {
            var all = Gamepad.all;
            // 1. Prefer any real DualSense / Extended controller that has live input this frame
            for (int i = 0; i < all.Count; i++)
            {
                var g = all[i];
                if (g != null && g.enabled && !IsSiriOrMicroRemote(g) && HasGamepadActivity(g))
                    return g;
            }
            // 2. Next prefer Gamepad.current if it is a real controller (PS5 DualSense / Xbox / MFi)
            var cur = Gamepad.current;
            if (cur != null && cur.enabled && !IsSiriOrMicroRemote(cur))
                return cur;
            // 3. Next prefer any connected DualSense / Extended controller over a Siri Remote
            for (int i = 0; i < all.Count; i++)
            {
                var g = all[i];
                if (g != null && g.enabled && !IsSiriOrMicroRemote(g))
                    return g;
            }
            // 4. Fallback to Siri Remote / MicroGamepad if no controller is paired yet
            if (cur != null && cur.enabled) return cur;
            for (int i = 0; i < all.Count; i++)
                if (all[i] != null && all[i].enabled) return all[i];
            return null;
        }

        void UpdateDualSenseLightBar(Gamepad gp)
        {
            if (gp == null || qa || filming) return;
            if (gp is UnityEngine.InputSystem.DualShock.IDualShockHaptics ds)
            {
                Color target = Playing
                    ? (hurt > 0.25f ? new Color(1f, 0.15f, 0.1f) : new Color(1f, 0.42f, 0.08f))
                    : (Academy ? new Color(0.18f, 0.78f, 0.92f) : new Color(0.92f, 0.45f, 0.15f));
                if ((target - lastLightBarColor).maxColorComponent > 0.04f)
                {
                    lastLightBarColor = target;
                    try { ds.SetLightBarColor(target); } catch { }
                }
            }
        }

        static Vector2 ApplyDeadzone(Vector2 v, float dead = 0.16f)
        {
            float m = v.magnitude;
            if (m <= dead) return Vector2.zero;
            return v / m * Clamp01((m - dead) / (1f - dead));
        }

        void Rumble(float low, float high, float duration)
        {
            if (qa || filming || book == null || book.reducedMotion) return;
            var gp = ActiveGamepad();
            if (gp == null) return;
            rumbleLow = Max(rumbleLow, Clamp01(low));
            rumbleHigh = Max(rumbleHigh, Clamp01(high));
            rumbleTime = Max(rumbleTime, duration);
            try { gp.SetMotorSpeeds(rumbleLow, rumbleHigh); } catch { }
        }

        void StopRumble()
        {
            rumbleTime = rumbleLow = rumbleHigh = 0f;
            var gp = ActiveGamepad();
            if (gp != null) { try { gp.SetMotorSpeeds(0f, 0f); } catch { } }
        }

        void StepRumble(float dt)
        {
            if (rumbleTime <= 0f) return;
            rumbleTime -= dt;
            if (rumbleTime <= 0f)
            {
                StopRumble();
                return;
            }
            var gp = ActiveGamepad();
            if (gp != null)
            {
                float fade = Clamp01(rumbleTime * 6f);
                try { gp.SetMotorSpeeds(rumbleLow * fade, rumbleHigh * fade); } catch { }
            }
        }

        void SyncTvOSRemote()
        {
            bool atRoot = page == ScreenId.Chapters && lesson == Lesson.Catalog && !showing && !indexOpen;
            if (atRoot && !tvWasAtRoot) tvExitGrace = 0.38f;
            tvWasAtRoot = atRoot;
#if UNITY_TVOS && !UNITY_EDITOR
            // Delay allowExitToHome briefly after returning to Catalog so the ○ press that went Back never exits the app.
            UnityEngine.tvOS.Remote.allowExitToHome = atRoot && tvExitGrace <= 0f && !gpBack && !Input.GetKey(KeyCode.Escape);
#endif
        }

        void PollInput(float dt)
        {
            UpdateLayout();
            if (tvExitGrace > 0f) tvExitGrace = Max(0f, tvExitGrace - dt);
            StepRumble(dt);

            var gp = ActiveGamepad();
            hasGamepad = gp != null && !IsSiriOrMicroRemote(gp);
            UpdateDualSenseLightBar(gp);

            gpConfirm = gpBack = gpSquare = gpTriangle = gpL1 = gpR1 = gpL2Down = gpR2Down = gpL3 = gpR3 = gpStart = gpSelect = false;
            gpConfirmHeld = gpSquareHeld = gpBoostHeld = false;
            gpLeftStick = gpRightStick = Vector2.zero;
            gpL2 = gpR2 = 0f;
            padAnyAction = false;
            navX = navY = 0;

            int rawNavX = 0, rawNavY = 0;
            bool instantNavX = false, instantNavY = false;

            if (gp != null)
            {
                gpConfirm = gp.buttonSouth.wasPressedThisFrame;
                gpBack = gp.buttonEast.wasPressedThisFrame;
                gpSquare = gp.buttonWest.wasPressedThisFrame;
                gpTriangle = gp.buttonNorth.wasPressedThisFrame;
                gpL1 = gp.leftShoulder.wasPressedThisFrame;
                gpR1 = gp.rightShoulder.wasPressedThisFrame;
                gpL3 = gp.leftStickButton.wasPressedThisFrame;
                gpR3 = gp.rightStickButton.wasPressedThisFrame;
                gpStart = gp.startButton.wasPressedThisFrame;
                gpSelect = gp.selectButton.wasPressedThisFrame;

                gpConfirmHeld = gp.buttonSouth.isPressed;
                gpSquareHeld = gp.buttonWest.isPressed;

                gpLeftStick = ApplyDeadzone(gp.leftStick.ReadValue(), 0.17f);
                gpRightStick = ApplyDeadzone(gp.rightStick.ReadValue(), 0.16f);
                gpL2 = gp.leftTrigger.ReadValue();
                gpR2 = gp.rightTrigger.ReadValue();
                bool l2Now = gpL2 > 0.45f;
                bool r2Now = gpR2 > 0.45f;
                gpL2Down = l2Now && !gpL2Prev;
                gpR2Down = r2Now && !gpR2Prev;
                gpL2Prev = l2Now;
                gpR2Prev = r2Now;
                gpBoostHeld = gpL2 > 0.35f || gp.leftStickButton.isPressed;

                if (gp.dpad.up.wasPressedThisFrame) { rawNavY = -1; instantNavY = true; }
                else if (gp.dpad.down.wasPressedThisFrame) { rawNavY = 1; instantNavY = true; }
                else if (gp.dpad.up.isPressed || gpLeftStick.y > 0.55f) rawNavY = -1;
                else if (gp.dpad.down.isPressed || gpLeftStick.y < -0.55f) rawNavY = 1;

                if (gp.dpad.left.wasPressedThisFrame) { rawNavX = -1; instantNavX = true; }
                else if (gp.dpad.right.wasPressedThisFrame) { rawNavX = 1; instantNavX = true; }
                else if (gp.dpad.left.isPressed || gpLeftStick.x < -0.55f) rawNavX = -1;
                else if (gp.dpad.right.isPressed || gpLeftStick.x > 0.55f) rawNavX = 1;

                padAnyAction = gpConfirm || gpBack || gpSquare || gpTriangle || gpL1 || gpR1 || gpL2Down || gpR2Down
                    || gpL3 || gpR3 || gpStart || gpSelect || instantNavX || instantNavY
                    || gpLeftStick.sqrMagnitude > 0.08f || gpRightStick.sqrMagnitude > 0.08f || gpL2 > 0.2f || gpR2 > 0.2f;
                if (padAnyAction) inputStyle = InputStyle.Gamepad;
            }
            else
            {
                gpL2Prev = gpR2Prev = false;
            }

            // Detect keyboard/mouse vs touch style cleanly without clobbering tvOS gamepad mode.
            if (Input.touchCount > 0 && !IsTV)
                inputStyle = InputStyle.Touch;
            else if (!IsTV && !IsPhone && (Input.anyKeyDown || Input.GetMouseButtonDown(0) || Abs(Input.GetAxisRaw("Mouse X")) > 0.2f || Abs(Input.GetAxisRaw("Mouse Y")) > 0.2f))
                inputStyle = InputStyle.KeyboardMouse;

            // Debounced repeat for D-Pad / Left Stick navigation
            if (instantNavY) { navY = rawNavY; navHoldY = 0.34f; }
            else if (rawNavY != 0)
            {
                navHoldY -= dt;
                if (navHoldY <= 0f) { navY = rawNavY; navHoldY = 0.13f; }
            }
            else navHoldY = 0f;

            if (instantNavX) { navX = rawNavX; navHoldX = 0.34f; }
            else if (rawNavX != 0)
            {
                navHoldX -= dt;
                if (navHoldX <= 0f) { navX = rawNavX; navHoldX = 0.13f; }
            }
            else navHoldX = 0f;

            bool keyBack = Input.GetKeyDown(KeyCode.Escape) || (IsTV && Input.GetKeyDown(KeyCode.Menu));
            bool keyConfirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            inBack = keyBack || gpBack;
            inConfirm = keyConfirm || gpConfirm;
            SyncTvOSRemote();
        }

        // Returns true if ANY current touch (or mouse button on desktop) is pressing inside the UI rect.
        bool IsUiRectHeld(Rect r, float pad = 10f)
        {
            Rect expanded = new Rect(r.x - pad, r.y - pad, r.width + pad * 2f, r.height + pad * 2f);
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase == UnityEngine.TouchPhase.Ended || t.phase == UnityEngine.TouchPhase.Canceled) continue;
                    if (expanded.Contains(TouchPosToUi(t.position))) return true;
                }
                return false;
            }
            return Input.GetMouseButton(0) && expanded.Contains(ScreenTopLeftToUi(pointer));
        }

        // Smooth 1-finger orbit + 2-finger pinch zoom for touchscreens (Android phone).
        void StepTouchOrbit(bool allow, Func<Vector2, bool> isOverScene, out Vector2 orbitDelta, out float zoomFactor, out bool tapped)
        {
            orbitDelta = Vector2.zero;
            zoomFactor = 1f;
            tapped = false;
            if (!allow || Input.touchCount == 0)
            {
                orbitFingerId = -1;
                return;
            }

            if (Input.touchCount >= 2)
            {
                orbitFingerId = -1;
                var t0 = Input.GetTouch(0);
                var t1 = Input.GetTouch(1);
                if (isOverScene(TouchPosToUi(t0.position)) && isOverScene(TouchPosToUi(t1.position)))
                {
                    float prevDist = Vector2.Distance(t0.position - t0.deltaPosition, t1.position - t1.deltaPosition);
                    float curDist = Vector2.Distance(t0.position, t1.position);
                    if (prevDist > 12f && curDist > 12f)
                        zoomFactor = Clamp(prevDist / curDist, 0.85f, 1.18f);
                }
                return;
            }

            var t = Input.GetTouch(0);
            Vector2 uiPos = TouchPosToUi(t.position);
            if (t.phase == UnityEngine.TouchPhase.Began)
            {
                if (isOverScene(uiPos))
                {
                    orbitFingerId = t.fingerId;
                    orbitFingerStart = t.position;
                    orbitFingerMoved = false;
                }
                else orbitFingerId = -1;
            }
            else if (t.fingerId == orbitFingerId)
            {
                if (t.phase == UnityEngine.TouchPhase.Moved || t.phase == UnityEngine.TouchPhase.Stationary)
                {
                    if ((t.position - orbitFingerStart).sqrMagnitude > 144f) orbitFingerMoved = true;
                    if (t.phase == UnityEngine.TouchPhase.Moved) orbitDelta = t.deltaPosition / Max(0.7f, S);
                }
                else if (t.phase == UnityEngine.TouchPhase.Ended || t.phase == UnityEngine.TouchPhase.Canceled)
                {
                    if (t.phase == UnityEngine.TouchPhase.Ended && !orbitFingerMoved) tapped = true;
                    orbitFingerId = -1;
                }
            }
        }

        // Vertical touch drag scroll for phone lists (Catalog chapters & Public Sources).
        void StepTouchListScroll(Rect listRect, ref float scroll, float maxScroll)
        {
            listSuppressClick = false;
            if (maxScroll <= 0f) { scroll = 0f; listScrollFingerId = -1; return; }
            if (Input.touchCount == 0) { listScrollFingerId = -1; scroll = Clamp(scroll, 0f, maxScroll); return; }

            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                Vector2 uiPos = TouchPosToUi(t.position);
                if (t.phase == UnityEngine.TouchPhase.Began && listRect.Contains(uiPos))
                {
                    listScrollFingerId = t.fingerId;
                    listScrollLastY = uiPos.y;
                    listScrollTravel = 0f;
                }
                else if (t.fingerId == listScrollFingerId)
                {
                    if (t.phase == UnityEngine.TouchPhase.Moved)
                    {
                        float dy = uiPos.y - listScrollLastY;
                        listScrollLastY = uiPos.y;
                        listScrollTravel += Abs(dy);
                        scroll = Clamp(scroll - dy, 0f, maxScroll);
                        if (listScrollTravel > 12f) listSuppressClick = true;
                    }
                    else if (t.phase == UnityEngine.TouchPhase.Ended || t.phase == UnityEngine.TouchPhase.Canceled)
                    {
                        if (listScrollTravel > 12f) listSuppressClick = true;
                        listScrollFingerId = -1;
                    }
                }
            }
        }

        // Virtual joystick + viewport aim-touch for Android Phone Arcade Flight.
        void StepTouchFlight(out Vector2 moveVec, out bool manualAimFire)
        {
            moveVec = Vector2.zero;
            manualAimFire = false;
            touchAimFire = false;

            if (!TouchUI || Input.touchCount == 0)
            {
                joyFingerId = -1;
                aimFingerId = -1;
                touchMoveVec = Vector2.zero;
                return;
            }

            float joyRadius = 74f;
            Vector2 defaultCenter = new Vector2(118f, H - 118f);

            bool foundJoy = false, foundAim = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                Vector2 ui = TouchPosToUi(t.position);

                if (t.fingerId == joyFingerId)
                {
                    if (t.phase == UnityEngine.TouchPhase.Ended || t.phase == UnityEngine.TouchPhase.Canceled)
                    {
                        joyFingerId = -1;
                        touchMoveVec = Vector2.zero;
                    }
                    else
                    {
                        foundJoy = true;
                        Vector2 diff = ui - joyOriginUi;
                        Vector2 clamped = Vector2.ClampMagnitude(diff, joyRadius) / joyRadius;
                        touchMoveVec = new Vector2(clamped.x, -clamped.y);
                    }
                    continue;
                }

                if (t.fingerId == aimFingerId)
                {
                    if (t.phase == UnityEngine.TouchPhase.Ended || t.phase == UnityEngine.TouchPhase.Canceled)
                    {
                        aimFingerId = -1;
                    }
                    else
                    {
                        foundAim = true;
                        pointer = new Vector2(t.position.x, Screen.height - t.position.y);
                        touchAimFire = true;
                    }
                    continue;
                }

                if (t.phase == UnityEngine.TouchPhase.Began)
                {
                    // Bottom-left quadrant claims virtual flight stick
                    if (joyFingerId < 0 && ui.x < W * 0.42f && ui.y > H * 0.36f)
                    {
                        joyFingerId = t.fingerId;
                        joyOriginUi = new Vector2(Clamp(ui.x, 86f, W * 0.34f), Clamp(ui.y, H * 0.48f, H - 86f));
                        touchMoveVec = Vector2.zero;
                        foundJoy = true;
                    }
                    // Open battleground (not top utility bar, not bottom-right action cluster) claims direct tap/drag manual fire
                    else if (aimFingerId < 0 && ui.y > 76f && !(ui.x > W - 300f && ui.y > H - 235f))
                    {
                        aimFingerId = t.fingerId;
                        pointer = new Vector2(t.position.x, Screen.height - t.position.y);
                        touchAimFire = true;
                        foundAim = true;
                    }
                }
            }

            if (!foundJoy) { joyFingerId = -1; joyOriginUi = defaultCenter; touchMoveVec = Vector2.zero; }
            if (!foundAim) aimFingerId = -1;

            moveVec = touchMoveVec;
            manualAimFire = touchAimFire;
        }

        // Keyboard + Gamepad + Touch movement helper for Arcade & Challenges
        Vector2 ReadFlightMove(Vector2 touchMove)
        {
            Vector2 kb = new Vector2(
                (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f),
                (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f));

            Vector2 pad = gpLeftStick;
            var gp = ActiveGamepad();
            if (gp != null && pad.sqrMagnitude < 0.01f)
            {
                Vector2 d = gp.dpad.ReadValue();
                if (d.sqrMagnitude > 0.01f) pad = d;
            }

            Vector2 sum = kb + pad + touchMove;
            return Vector2.ClampMagnitude(sum, 1f);
        }

        float ReadSteerAxis(float touchSteer = 0f)
        {
            float kb = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                     - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float pad = gpLeftStick.x;
            var gp = ActiveGamepad();
            if (gp != null && Abs(pad) < 0.05f) pad = gp.dpad.ReadValue().x;
            return Clamp(kb + pad + touchSteer, -1f, 1f);
        }

        float ReadVerticalAxis()
        {
            float kb = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                     - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            float pad = Abs(gpRightStick.y) > 0.05f ? gpRightStick.y : gpLeftStick.y;
            return Clamp(kb + pad, -1f, 1f);
        }

        void UpdateConsoleKeyboardInput()
        {
            if (mobileKeyboard != null)
            {
                editName = Records.Clean(mobileKeyboard.text);
                if (mobileKeyboard.status == TouchScreenKeyboard.Status.Done)
                {
                    mobileKeyboard = null;
                    if (!string.IsNullOrWhiteSpace(editName)) Confirm();
                    return;
                }
                if (mobileKeyboard.status == TouchScreenKeyboard.Status.Canceled || mobileKeyboard.status == TouchScreenKeyboard.Status.LostFocus)
                {
                    mobileKeyboard = null;
                }
            }

            if (!PadUI && !IsTV) return;

            int ky = navY != 0 ? navY : (Input.GetKeyDown(KeyCode.DownArrow) ? 1 : Input.GetKeyDown(KeyCode.UpArrow) ? -1 : 0);
            int kx = navX != 0 ? navX : (Input.GetKeyDown(KeyCode.RightArrow) ? 1 : Input.GetKeyDown(KeyCode.LeftArrow) ? -1 : 0);

            if (ky != 0)
            {
                kbRow = (kbRow + ky + 6) % 6; // rows 0..4 are letters/digits, row 5 is [PRESET] [DEL] [DONE]
                kbCol = Clamp(kbCol, 0, kbRow < 5 ? KbRows[kbRow].Length - 1 : 2);
                fx.Play(3, 0.16f);
            }
            if (kx != 0)
            {
                int cols = kbRow < 5 ? KbRows[kbRow].Length : 3;
                kbCol = (kbCol + kx + cols) % cols;
                fx.Play(3, 0.16f);
            }

            if (gpSquare || Input.GetKeyDown(KeyCode.Backspace))
            {
                if (editName.Length > 0) { editName = editName.Substring(0, editName.Length - 1); fx.Play(3, 0.18f); }
            }
            else if (gpTriangle)
            {
                editName = PresetCallsigns[presetIndex % PresetCallsigns.Length];
                presetIndex++;
                fx.Play(3, 0.22f);
            }
            else if (gpStart && !string.IsNullOrWhiteSpace(editName))
            {
                Confirm();
                return;
            }
            else if (inConfirm)
            {
                if (kbRow < 5)
                {
                    if (editName.Length < 14)
                    {
                        char ch = KbRows[kbRow][Clamp(kbCol, 0, KbRows[kbRow].Length - 1)];
                        editName = Records.Clean(editName + ch);
                        fx.Play(3, 0.2f);
                    }
                }
                else
                {
                    if (kbCol == 0) { editName = PresetCallsigns[presetIndex++ % PresetCallsigns.Length]; fx.Play(3, 0.22f); }
                    else if (kbCol == 1 && editName.Length > 0) { editName = editName.Substring(0, editName.Length - 1); fx.Play(3, 0.18f); }
                    else if (kbCol == 2 && !string.IsNullOrWhiteSpace(editName)) { Confirm(); return; }
                }
            }
        }
    }
}
