# Sheru Bhai

An original Android third-person Indian open-world life simulator, built with **Unity 6 LTS, C# and URP**. The intended world includes a village and small town; characters, missions and branding must be original.

**Current milestone: Phase 2 player/controller implementation delivered; Unity/Android acceptance for Phases 1–2 is pending.** This is not yet a complete life simulator. Source/assets now integrate a moving articulated placeholder, third-person camera, multi-touch gameplay HUD and a bounded interaction/collision practice yard. Motorcycle driving and the actual open world remain later phases. See [Phase 2 status, controls and acceptance checklist](docs/PHASE_2_PLAYER_AND_CONTROLS.md).

## Requirements and dependencies

- **Unity 6000.0.32f1** (Unity 6 / 6000.0 LTS line), pinned in `ProjectSettings/ProjectVersion.txt`.
- Through Unity Hub, install **Android Build Support**, **Android SDK & NDK Tools**, and **OpenJDK** for that Editor. Use its bundled toolchain.
- Packages pinned in `Packages/manifest.json`: **Universal RP 17.0.3**, **Input System 1.11.2**, **uGUI 2.0.0**, **Unity Test Framework 1.4.5**, and listed Unity engine modules.
- Internet access to Unity's package registry is required on first import. A package lock has intentionally not been fabricated: Unity must resolve dependencies and generate `Packages/packages-lock.json`, which should then be committed.
- Initial Android configuration: **API 26+**, **ARM64**, **IL2CPP**, **OpenGL ES 3**, linear color, landscape, Input System only. Supported devices and shipping target SDK will be validated against real hardware and release requirements, not assumed from these defaults.

## Open and run

1. Clone this branch, then Unity Hub → **Add project from disk** → choose the repository root.
2. Open with the pinned Editor and wait for package resolution and script compilation.
3. On the first domain load of each Editor session, `FoundationSetup` applies the actual URP/Android/input/physics/quality configuration. Serialized scenes, settings, renderer/pipeline seed assets and stable `.meta` GUIDs are already committed. Unity normalizes missing default fields and reloads package-owned renderer resources on import. Review and commit the resulting native serialization changes after verification.
4. If asked to restart for the input backend change, restart the Editor. This project uses **Input System only**, not the legacy input manager.
5. Run **Sheru Bhai → Foundation → Validate Foundation**. If configuration was changed, run **Apply Project Configuration** first. This menu validates foundation assets/build scenes, not gameplay or compilation.
6. Open `Assets/Game/Scenes/Bootstrap.unity` and press **Play**. It loads MainMenu. **New Game** loads TestArea: the player prefab, original articulated male placeholder, orbit camera, touch HUD, obstacles and interaction samples.
7. **Pause → Save Progress → Main Menu → Continue Save** exercises persistent wallet, clock, volume and mission-state data. A first-time Continue with no save displays an error rather than inventing progress. Player position, demo inventory, pickups and door state are not yet persisted; Continue respawns at the yard entrance. Escape also pauses/resumes on desktop; touch/click menu buttons work through Input System UI.

MainMenu/TestArea can also be entered directly: the runtime bootstrap installs the same composition root if missing. Avoid adding additional UI EventSystems or manager prefabs; foundation UI owns one persistent EventSystem. Only GameManager is a MonoBehaviour singleton; the other nine managers are owned service instances.

If Console reports compile/import errors, stop and retain the complete logs. Unity is **not installed in the coding sandbox**, so a successful Editor import is still a mandatory external validation gate. No Unity compilation, Play Mode, APK launch or device FPS result has been claimed.


## Phase 2 controls

| Action | Desktop | Android touchscreen |
|---|---|---|
| Walk | WASD | Small left joystick deflection |
| Run | Shift + WASD | Larger joystick deflection |
| Sprint | Ctrl + WASD | Hold SPRINT while moving |
| Jump | Space | JUMP |
| Look | Hold right mouse and drag | Drag the right-side background |
| Interact | E | USE when a nearby target is shown |
| Pause | Escape | Top-right II button |
| Sensitivity | Pause menu +/− | Same; saved as a user preference |

Start at `(0, 0.06, -8)`, facing forward. Try the notebook to your front-right, practice marker to the front-left, door and guide ahead, stairs/ramp on opposite sides, water counter ahead-right and parked motorcycle inspection ahead-left. The bike is inspectable, **not drivable** in Phase 2. Sample inventory is session-only: saving the wallet does not yet save purchased items or pickup existence. Treat shop/pickup interactions as a prototype until the full persistence schema lands.

## Folder architecture

```text
Assets/
  Game/
    Art/{Characters,Environment,Vehicles,Props,Materials,Textures}/
    Audio/
    Animations/
    Prefabs/{Player,Vehicles,NPCs,Environment,UI}/
    Scenes/                         Bootstrap, MainMenu, TestArea
    Scripts/
      Core/                         composition, input, scenes, preview/config
      Player/                       actor registration and teleport boundary
      Vehicle/  Camera/  World/  NPC/
      Mission/  Economy/  Inventory/  Interaction/
      SaveSystem/  UI/  Audio/
    ScriptableObjects/              authored game data (future content)
    Settings/                       URP pipeline and renderer
    Resources/                      foundation settings and shader-retaining material
    Editor/                         setup, build guard and Android build command
    Tests/{EditMode,PlayMode}/
  ThirdParty/                       isolated licensed external content only
Packages/                           pinned dependencies
ProjectSettings/                    Android, graphics, quality, physics, time, scenes
```

Empty future-content folders deliberately contain `.gitkeep`; no empty manager scripts were created. Runtime, Editor, EditMode and PlayMode code have separate assembly definitions.

## Foundation systems

| System | Implemented Phase 1 responsibility |
|---|---|
| GameManager | Single composition/lifetime root; duplicate-root rejection, startup, pause/focus behavior and session orchestration |
| SceneManagerController | Validated asynchronous scene loading, progress and overlapping-request protection |
| PlayerManager | Exclusive actor registration, unregister and safe CharacterController teleport boundary |
| InputManager | Owned Input System maps, keyboard/gamepad and multi-touch boundary, late frame cleanup and pause/reset behavior |
| AudioManager | Music source, bounded eight-source effects pool, volume and pause; no unlicensed sample audio |
| UIManager | Functional touch-capable main menu, HUD, pause/save/continue flow, safe-area container and feedback |
| SaveManager | Versioned foundation snapshot, JSON/checksum validation, temp-write/replace, backup recovery and invalid-write rejection |
| MissionManager | Definition registry, start/progress/complete state machine, copied snapshots and one-time validated reward |
| EconomyManager | Validated credit/spend, no negative balances or integer overflow, balance-change event |
| WorldManager | Validated, wrapping configurable world clock that advances only during play |

These are functional foundation services, **not** claims of finished game content. Phase 2 adds sample dialogue, doors, shopping, a pickup, vehicle inspection and a real jump-based controls tutorial. Full mission activities, day/night/weather and player/vehicle persistence belong to later phases. No third-party character/animation assets are bundled. Save checksums detect corruption, not deliberate cheating.

`Resources/FoundationSettings.asset` configures frame cap, wallet, time, audio and scene names. `Resources/PlayerDefinition.asset` references `Prefabs/Player/SheruPlayer.prefab`; `ScriptableObjects/PlayerControllerSettings.asset` tunes movement and camera. `MissionDefinition` is a ScriptableObject definition type; runtime progress lives separately. See [architecture](docs/PHASE_1_ARCHITECTURE.md) and [test status](docs/PHASE_1_STATUS.md).

## Android build

1. Install the Hub Android modules above and finish the open/import checks.
2. Run **Apply Project Configuration**, then **Switch To Android**. Missing Android support fails explicitly. Allow reimport/domain reload to finish.
3. Run **Validate Foundation** and the tests below.
4. Run **Build Development APK**. It builds enabled scenes in order (Bootstrap first) to `Builds/SheruBhai-Development.apk`, or throws on build failure. Output is ignored by Git.
5. Install via Unity Build and Run or `adb install -r Builds/SheruBhai-Development.apk` with USB debugging enabled. Capture logs and verify menu → TestArea → pause → save → quit/relaunch → continue.
6. For a future release, use Android Build Profiles/Player Publishing Settings, a private keystore outside Git and an AAB. The development command is not a store-release/signing pipeline. No signing credentials are required or stored here.

Batch build on a licensed machine (adjust the Editor path):

```sh
"$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget Android \
  -executeMethod SheruBhai.Editor.FoundationSetup.BuildAndroid -logFile Builds-Android.log
```

The game requests **30 FPS**. The mobile pipeline disables HDR, extra per-pixel lights, opaque/depth copies and post effects; it uses SRP batching, 2x MSAA and one directional shadow cascade. Low/Medium have separate pipeline assets: 0.8/0.9 render scale, 20/35 m shadow distance and 0.7/1.0 LOD bias; actual sustained device performance remains unmeasured. Physics uses 50 Hz fixed updates and a 0.1 s catch-up limit. Do not lower physics frequency blindly when the motorcycle is introduced.

## Tests

### Source/asset checks (no Unity license needed)

```sh
python3 -m venv .venv
.venv/bin/pip install -r tools/requirements-validation.txt
.venv/bin/python tools/validate_foundation.py
git diff --check
```

Checks parse every C# syntax tree; validate JSON and serialized YAML, metadata uniqueness/reference resolution, scene ordering, Android settings, manager uniqueness and runtime/editor separation. GitHub Actions runs this same **static-only** suite. This is **not C# compilation** and cannot catch every Unity API or runtime problem.

### Unity tests (mandatory, not yet executed here)

Use **Window → General → Test Runner** → EditMode → Run All, then PlayMode → Run All. Test sources cover wallet validation/overflow, one-time mission rewards, restore isolation, clock rollover, valid/invalid/corrupt saves and backup preservation; integration tests exercise bootstrap services, duplicate rejection, scene transitions, player registration, pause and mobile-input reset. Phase 2 adds animation-state selection, motor speed/jump/grounding/collision/recovery, orbit collision, synthetic multi-pointer controls, occlusion and sample-interaction tests. All Unity tests remain unexecuted in this environment. PlayMode tests reset persistent managers and load foundation scenes; run them in a clean test session.

```sh
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode \
  -testResults TestResults/editmode.xml -logFile TestResults/editmode.log
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform PlayMode \
  -testResults TestResults/playmode.xml -logFile TestResults/playmode.log
```

Save location: `Application.persistentDataPath/foundation-save.json`, plus `.bak`. New Game resets the current session; it replaces the saved foundation profile only when a later save occurs. Tests for storage use isolated temporary directories. Keep personal save data, test outputs, generated libraries and builds out of Git.

## Delivery status and asset policy

The prior project deletion was requested before this phase; the audit remains preserved in [the roadmap](docs/SHERU_BHAI_AUDIT_AND_ROADMAP.md). This phase does not restore the old Apna Shehar branding/code or remove existing working files. Phase 2 was explicitly authorized while Phase 1 Editor/device validation was still pending. Neither phase is acceptance-complete; do not advance to Phase 3 until both validation gates pass and you authorize it.

All included test/character geometry and procedural animation are original Unity primitive/transform compositions; no downloaded models, textures, animation clips, sound or music are present. The male placeholder is not a production-realistic skinned character or mocap animation set. Before adding external content, record source, author, license and attribution in `docs/ASSET_LICENSES.md`. Unity package licenses remain governed by the packages themselves; this repository does not relicense them.
