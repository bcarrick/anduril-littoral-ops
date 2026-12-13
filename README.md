# Dustfall Atlas 3.0

Launch **Dustfall Atlas.app** from the Builds directory or extract the Mac ZIP. It opens in the Product Explorer with **Headland Light** selected. Choose **Explore in 3D**, then press **B** for the best first look at a reference beside the moving scene. The original Dustfall arcade game is available from the lower left. The two modes share a local save file.

The twelve chapters cover selected themes from the supplied Anduril materials. The models use artistic proportions. The boat, reef, emergency response stories, logistics flow, service figures and display layouts are invented. The activities cover visual design, photography, geography, computing and logistics. This internal prototype does not provide operational training or validate real performance. The Mac build is locally signed and has not been notarized by Apple.

## Product Explorer

Click a chapter to see a live preview. Select **Explore in 3D** to follow its 24-second loop or **Play Challenge** for its interactive level. Each demo has three stages. Press **I** for its field notes and the activity brief. Click the three stage bars or drag the timeline to move through the story. The speed button cycles through quarter, half, double and normal speed. Move your pointer to the top or bottom edge to recall the controls when they fade. **Enter** starts the challenge from the demo. Cleared chapters are saved to the local profile. The arcade leaderboard tracks arcade results separately.

| Product | Chapter | Activity |
| --- | --- | --- |
| Ghost-X | Canyon Crossing | Time three landmark photo opportunities on a circular path. |
| Omen | Island Run | Pause over each island to deliver a parcel. |
| Dive-LD | Blue Canyon | Use A and D to fill a six-strip relief chart. |
| Dive-XL | Harbor Shift | Match shifting markers to complete a crane puzzle. |
| Sentry | Power After Dark | Balance simulated demand and battery reserve over a daylight cycle. |
| Menace-X | Field Office | Choose the open road at each of four shelter crossings. |
| EagleEye | Rising Water | Compare relief and elevation on a 3D tabletop as floodwater rises. |
| Lattice | Storm Response | Coordinate three teams to complete six concurrent and sequential deliveries. |
| Wisp | Headland Light | Photograph three coastal compositions. Drag or use A and D to orbit and Space to take a picture. |
| Seabed Sentry | Below the Surface | Photograph the exhibit from the side, from above and from the end. Use the drag, scroll and WASD controls to compose each shot. |
| Voyager | Weather Window | Press 1, 2 or 3 or click a panel to flip the corresponding contour. Match each turquoise ridge to the dotted guide. |
| Arsenal-1 | Night Dispatch | Move a transfer carriage with A and D, choose a numbered bay or click a bay. Match its color and bar count before the parcel leaves the carriage. |

The three photography chapters show the pictures from your current run together on a contact sheet. Pictures are kept in memory until you leave the result. You can retry a chapter without affecting the arcade leaderboard. The underwater player controls the camera. Fish are background scenery.

### Camera and playback

- Drag to orbit and scroll to zoom. **R** returns to the starting view.
- **F** switches between orbit and independent free flight. Drag to look around, use **WASD** to fly, **Q/E** to descend and ascend, **Shift** to accelerate and scroll to move forward or back. During the underwater challenge, A and D steer the vehicle.
- **P** freezes the scene while leaving camera controls available. The demo also accepts Space. **H** hides or restores the interface in demos and challenges. The left and right arrows change chapters while browsing a demo. **I** recalls the challenge brief.
- **Esc** returns to the previous view. From the chapter menu it opens the arcade, and from the arcade menu it returns to chapters.

### Photos

The explorer has 34 photo entries across 11 chapters, including reused factory context. Press **V** for the full photo viewer. **B** pins a photo next to the live model so you can orbit, zoom and fly while comparing the two. The left and right arrows cycle the photos while a reference is pinned. **B** also unpins the image. The files are read from `~/Downloads/anduril-context-pack/model_ready` on demand. They stay outside the exported app and source. The 3D chapters work independently of the local photo viewer. The original ZIP remains unchanged.

### What the references establish

- **Wisp** uses the boat photograph for the wheelhouse setting and the tripod photograph for comparison. The islands, lights, sea state and timing are illustrative.
- **Seabed Sentry** uses the dock photos for the long exterior form and pale bands. The stand, coral, light patterns and schools of fish are artistic staging.
- **Voyager** appears in the written brief as modular field computing equipment. There is no matching photograph in the supplied pack. The entire workbench, three-panel display and landscape puzzle are concepts.
- **Arsenal-1** is a facility. The numbered bays and repeating work areas draw on the supplied factory visuals. The parcel line is a fictional sorting activity.

## Arcade

The default flight view has a small pointer and intermittent cues. Results, damage totals and eliminations appear after the run. Press **H** for optional instruments.

Select **Launch Mission** and enter a callsign. On the next turn, use the pencil next to the callsign to change players. Callsigns are shared within a single macOS user account. The scoreboard uses no online service.

The **Hangar** offers 22 variations of a fictional airframe. Drag to rotate the model, use the arrows to browse, then choose **Equip Craft**. View preferences, craft selection and chapter progress are shared across callsigns on this Mac.

| Input | Action |
| --- | --- |
| WASD or arrows | Move |
| Hold Shift while moving | Boost |
| Point and hold left click | Pulse fire with a manual hit bonus |
| Hold Space | Slower assisted fire at the leading vehicle |
| Q | Sky Pulse, a fictional arcade effect that makes airborne NPCs tumble. Recharges after 12 seconds. |
| E or right click | Use the equipped ability |
| H | Toggle instruments and unit markers |
| C or Tab | Switch between chase and overhead cameras |
| Esc | Pause, resume or go back |
| M | Toggle sound |
| F11 or the main menu window icon | Toggle full screen |

Keep your hull and the outpost above zero. Vehicles reaching the end of the valley damage the outpost. The optional instruments mark that line in blue in overhead view. Leave the red circles before they close. Switch to overhead view to see the entire field. The pause menu includes a camera shake toggle. A standard run has 60 ground vehicles and 47 fictional drones across four waves. Each ground vehicle or drone counts as one elimination. A surviving outpost unlocks optional **Overtime** for that run. Each overtime wave gets faster. The game saves the win first and updates that entry when overtime ends. Abandoning overtime preserves the original win.

## Scoring

- Each point of actual NPC health removed earns one point. Excess damage earns nothing.
- Eliminations earn 100 points each, or 1,000 for the Colossus. Eliminate another vehicle within 4.2 seconds to increase the multiplier up to 5×. Hull damage and a breached outpost interrupt the streak.
- Consecutive manual hits add 1 to 24 bonus points per hit. Misses and assisted shots reset that bonus.
- Clearing the first four waves earns 20 points per remaining outpost health and 5 per remaining hull health.

**Leaderboard** ranks each callsign's best run independently for score, damage and eliminations. Ties use total score and then the newer result. The three columns on a row always come from the same run. Names match without regard to capitalization. Completed wins and losses count. Abandoned regular runs do not.

The local JSON file is named `dustfall-scores.json` in Unity's `Application.persistentDataPath` for this build. It has a previous-save backup. The game does not authenticate callsigns or provide tamper resistance.

## Edit or rebuild

Open the folder containing `Assets`, `Packages` and `ProjectSettings` with Unity 6 **6000.3.29f1**. Open `Assets/Scenes/Dustfall.unity` and press Play. The scene contains a single bootstrap component that constructs the world, models, cameras, audio and interface at runtime. Use **Dustfall → Build Mac app** to rebuild `Builds/Dustfall Atlas.app`. The project uses Unity's built-in render pipeline, custom Metal-compatible shaders, standard input axes, IMGUI and the Mono backend.

The command-line equivalent from the project root is

```sh
/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -quit -projectPath "$PWD" -executeMethod MacBuild.Build -logFile "$PWD/Build.log"
```

The Mac build contains Apple silicon and Intel binaries. The native smoke test ran on Apple silicon. Run `Tests/verify-mac.sh` from the project root to start the built app, exercise the game logic and capture screenshots in a new folder inside Builds. This test uses isolated scores. It runs with accelerated game time and muted audio. It does not assess audio quality or simulate a full human playthrough.

## Contents

- `Assets/Scripts/Academy.cs` manages the twelve chapters, camera and main challenge loop.
- `Coast.cs`, `Workspaces.cs` and `Atlas.cs` add the boat, reef, workstation and factory scenes, contact sheets and interactive activities.
- `Exhibits.cs` and `ChapterWorld.cs` construct the illustrative models, relief tables, water, piers, islands and other props.
- `LessonUI.cs` and `Story.cs` display demonstrations, stage descriptions, local photos and the interactive chapter library.
- `Swarm.cs` adds two fictional flying enemy classes and the falling animation.
- `Assets/Scripts/Game.cs` controls movement, NPCs, abilities, wave progression, overtime and scoring.
- `Roster.cs` defines craft choices, ranking and local save data.
- `Geometry.cs`, `Vehicles.cs` and `Basin.cs` create the 3D world, preview turntable and vehicles.
- `Effects.cs` creates the procedural audio, energy trails, dust and explosions.
- `Interface.cs` and `Panels.cs` draw menus, control prompts, HUD, results and rankings.
- `Verification.cs` drives the optional native smoke test. The extra `-checkReferences` flag requires the supplied pack and saves a comparison screenshot locally.
- `Walkthrough.cs` records a silent scripted tour at 24 frames per second if `-film` is used alongside `-dustfallVerify` with a fresh output directory. The test mode leaves player saves alone.

The supplied context pack and original media informed the visual palette, terrain, staging, opposing faction and four-wave structure. The separate arcade mode’s 22 hangar entries share an original fictional design and use invented arcade statistics. The game contains no operational replicas of Anduril products, real weapon data, targeting procedures or supplied reference media. See [ArtDirection.md](ArtDirection.md) for the original visual asset prompts.
