# Dustfall Atlas — 12-Chapter Product Explorer & Arcade

**Dustfall Atlas** launches directly into the **12-Chapter Product Explorer** (24 interactive 3D scenarios + 3:30 narrated Guided Tour + Public Sources) with seamless access to the **Dustfall Arcade** flight mode. It is engineered for **Apple TV (tvOS)** with a **PlayStation 5 DualSense controller**, **Android phones** (landscape touch + optional Bluetooth controller), and **macOS**.

The twelve chapters cover selected themes from the supplied Anduril materials. The models use artistic proportions, and all stories, logistics flows, service figures, and arcade statistics are fictional.

---

## PlayStation 5 DualSense Controls (Apple TV / Bluetooth)

Pair your PS5 DualSense controller in **Apple TV Settings → Remotes and Devices → Bluetooth** (hold **Create + PS** on the controller until the light bar blinks). The UI automatically displays DualSense button glyphs (`✕`, `○`, `□`, `△`, `L1/R1`, `L2/R2`, `OPTIONS`, `CREATE`) and subtle haptic feedback.

### Product Explorer Catalog
| Input | Action |
| --- | --- |
| **D-Pad / Left Stick Up & Down** | Browse all 12 chapters |
| **L1 / R1** or **D-Pad Left / Right** | Switch Scenario 01 / Scenario 02 |
| **Right Stick** / **L2 & R2** | Orbit & zoom the live 3D preview |
| **✕ (Cross)** | Explore in 3D |
| **□ (Square)** | Play Chapter Challenge |
| **△ (Triangle)** | Open Dustfall Arcade |
| **OPTIONS** | Start 3:30 Narrated Guided Tour |
| **CREATE** | Open Public Sources |
| **R3** | Toggle Audio Mute |
| **○ (Circle)** / **Menu** | Return to Apple TV Home (on root Catalog) |

### Explore in 3D & Guided Tour
| Input | Action |
| --- | --- |
| **Left / Right Stick** | Orbit camera (or Fly / Look in Free Flight) |
| **L2 / R2** | Zoom out / Zoom in (or Descend / Ascend in Free Flight) |
| **L1 / R1** | Previous / Next Chapter (or Tour Segment) |
| **D-Pad Left / Right** | Jump between 3 story stages |
| **D-Pad Up / Down** | Switch Scenario 01/02 · Cycle playback speed (`0.25×–2×`) |
| **✕ (Cross)** | Launch Challenge (or Take Control during Tour) |
| **□ (Square)** | Pause / Resume animation or Tour |
| **△ (Triangle)** | Field Notes (or Toggle Captions during Tour) |
| **L3 / R3** | Toggle Orbit / Free Flight · Reset Camera View |
| **OPTIONS** | Hide / Restore HUD |
| **○ (Circle)** | Back to Catalog |

### 12 Interactive Challenges (24 Scenarios)
| Chapter | Product | PS5 DualSense Controls |
| --- | --- | --- |
| 01 | **Ghost-X** | **✕** or **R2** when landmark window opens |
| 02 | **Omen** | Hold **✕** or **R2** over each island pad |
| 03 | **Dive-LD** | **Left Stick** or **D-Pad** to steer through cyan rings |
| 04 | **Dive-XL** | **✕** or **R2** inside cyan alignment window |
| 05 | **Sentry** | **□** ECO · **✕** NORMAL · **△** HIGH (or **L1/R1**) |
| 06 | **Menace-X** | **□ / L1** LEFT · **✕ / R1** RIGHT |
| 07 | **EagleEye** | **Right Stick** orbit, **L2/R2** zoom · **□ / ✕ / △** pick crossing |
| 08 | **Lattice** | **□** Air · **✕** Ground · **△** Island dispatch |
| 09 | **Wisp** | **Left/Right Stick** orbit, **L2/R2** zoom · **✕** take photo |
| 10 | **Seabed Sentry** | **Left/Right Stick** orbit, **L2/R2** zoom · **✕** take photo |
| 11 | **Voyager** | **□** Left · **✕** Center · **△** Right panel flip |
| 12 | **Arsenal-1** | **□ / ✕ / △** pick Bay 1–3 (or **L-Stick / L1 / R1** slide carriage) |

Press **OPTIONS** during any challenge to pause, restart, or return to chapters.

### Dustfall Arcade (Flight & Menus)
| Input | Action |
| --- | --- |
| **Left Stick** (or **D-Pad**) | Fly across the valley |
| **Right Stick** | Aim targeting reticle (gentle target magnetism) |
| **R2** | Manual Pulse Fire (+1 to +24 consecutive hit bonus) |
| **✕ (Cross)** (Hold) | Assisted Auto-Fire at leading enemy |
| **L2** or **L3** | Boost speed |
| **□ (Square)** or **R1** | Equipped Craft Ability (Shockwave / Time Warp / Restoration / Overdrive) |
| **△ (Triangle)** or **L1** | Sky Pulse (clears airborne drone swarms) |
| **R3** | Switch Chase / Overhead camera |
| **CREATE** | Toggle Tactical HUD |
| **OPTIONS** or **○ (Circle)** | Pause mission |

Callsign entry on Apple TV features a built-in DualSense virtual keyboard (`D-Pad` + `✕` type, `□` delete, `△` quick preset callsign, `OPTIONS` confirm).

---

## Android Phone Optimization

- **Safe-Area & Responsive 600p Canvas**: Respects display cutouts, camera notches, and gesture bars while scaling fonts and touch targets for comfortable landscape thumb play.
- **Scrollable 12-Chapter Rail**: Drag vertically to browse all 12 chapters; drag on the 3D viewport to orbit and pinch with two fingers to zoom.
- **Dedicated Touch Controls for All 24 Scenarios**: Continuous multi-touch hold buttons for Hover (Omen), Steer Left/Right (Dive-LD), Capture & Zoom (Ghost-X, Wisp, Seabed Sentry), Crane Align (Dive-XL), and big choice buttons for Sentry, Menace-X, EagleEye, Lattice, Voyager, and Arsenal-1.
- **Multi-Touch Arcade Flight**: Floating bottom-left virtual analog stick, bottom-right `FIRE` / `BOOST` / `ABILITY` / `PULSE` cluster, plus direct tap/drag aiming on the 3D battleground.
- **Android Mobile Performance**: Automatically disables unused URP depth/opaque/SSAO passes, scales planar sea reflection (`512×320`), caps mobile render height to `1080p` with `2× MSAA` and 2 shadow cascades, and locks to smooth 60 FPS with screen sleep disabled.
- **Bluetooth Controller Hot-Plug**: Pairing a PS5/Xbox controller on Android seamlessly switches prompts and controls to Gamepad mode.

---

## Build & Deploy

Open the project in **Unity 6** (`6000.7.0f1` or `6000.3.29f1`) with **tvOS Build Support** and **Android Build Support** installed.

### Apple TV (tvOS)
- Unity Menu: **Dustfall → Build Apple TV (tvOS) Xcode Project**
- Or CLI:
  ```sh
  ./Tests/deploy-tvos.sh
  # Pass OPEN_XCODE=1 to launch Xcode automatically
  OPEN_XCODE=1 ./Tests/deploy-tvos.sh
  ```
- Exports `Builds/DustfallAtlas-tvOS` with Metal + IL2CPP, tvOS 16.0 target, App Icon & Top Shelf assets, and patched `Info.plist` (`GCSupportsControllerUserInteraction = true`, `ExtendedGamepad` + `MicroGamepad` profiles). Open `Unity-iPhone.xcodeproj` in Xcode, choose your Apple Developer Team + Apple TV device, and Run or Archive for TestFlight.

### Android Phone (APK / AAB)
- Unity Menu: **Dustfall → Build Android APK** or **Dustfall → Build Android AAB (Play Store)**
- Or CLI (builds ARM64 IL2CPP Vulkan/OpenGLES3 APK and uploads to Firebase App Distribution):
  ```sh
  ./Tests/deploy-android.sh
  ```

### macOS
- Unity Menu: **Dustfall → Build Mac app**
- Verification smoke test: `./Tests/verify-mac.sh`
