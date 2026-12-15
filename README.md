# Sheru Bhai

An original Android third-person Indian open-world life simulator, built with **Unity 6 LTS, C# and URP**. The intended world includes a village and small town; characters, missions and branding must be original.

**Current milestone: Phases 1–8 implemented in source/assets (optimization & Android release preparation complete; Unity Editor compilation, Test Runner, physical Android 30 FPS profiling, and APK/AAB build execution remain pending external Unity/Android verification).** Complete playable Indian open-world life simulator set in **Saanjh Valley** featuring on-foot exploration, the **Raahi 125** motorcycle, 5 scheduled NavMesh NPCs, Dialogue & Shops, 3 multi-step missions with Indian Rupee (`₹`) economy & progression unlocks, 12-slot Inventory, functional Mini-Map, Settings (Low/Medium/High URP tiers), checksummed Android Save/Load, and automated Android APK/AAB release tooling. See [Build Instructions](docs/BUILD_INSTRUCTIONS.md), [Known Issues](docs/KNOWN_ISSUES.md), and [Phase 8 Optimization & Android Release](docs/PHASE_8_OPTIMIZATION_AND_ANDROID_RELEASE.md).

## Requirements and dependencies

- **Unity 6000.0.32f1** (Unity 6 / 6000.0 LTS line), pinned in `ProjectSettings/ProjectVersion.txt`.
- Through Unity Hub, install **Android Build Support**, **Android SDK & NDK Tools**, and **OpenJDK** for that Editor. Use its bundled toolchain.
- Packages pinned in `Packages/manifest.json`: **Universal RP 17.0.3**, **Input System 1.11.2**, **uGUI 2.0.0**, **Unity Test Framework 1.4.5**, and listed Unity engine modules, now including Terrain, Terrain Physics and Umbra occlusion support.
- Internet access to Unity's package registry is required on first import. A package lock has intentionally not been fabricated: Unity must resolve dependencies and generate `Packages/packages-lock.json`, which should then be committed.
- Initial Android configuration: **API 26+**, **ARM64**, **IL2CPP**, **OpenGL ES 3**, linear color, landscape, Input System only. Supported devices and shipping target SDK will be validated against real hardware and release requirements, not assumed from these defaults.

## Open and run

1. Clone this branch, then Unity Hub → **Add project from disk** → choose the repository root.
2. Open with the pinned Editor and wait for package resolution and script compilation.
3. Configuration is committed and `FoundationSetup` does **not** modify anything automatically on Editor load: it only runs a read-only audit and logs a warning if something is missing (run **Sheru Bhai → Foundation → Apply Project Configuration** explicitly if you want it to re-apply the Low/Medium/High URP, quality, Android, physics and build-scene settings). Serialized scenes, settings, renderer/pipeline assets and stable `.meta` GUIDs are already committed. Unity normalizes missing default fields and reloads package-owned renderer resources on import. Review and commit the resulting native serialization changes after verification.
4. If asked to restart for the input backend change, restart the Editor. This project uses **Input System only**, not the legacy input manager.
5. Run **Sheru Bhai → Foundation → Validate Foundation**. If configuration was changed, run **Apply Project Configuration** first. This menu validates foundation assets/build scenes, not gameplay or compilation.
6. Open `Assets/Game/Scenes/Bootstrap.unity` and press **Play**. `GameBootstrap` starts the game, which loads the `Loading` scene and then the Main Menu. The Main Menu offers a procedural Sheru Bhai logo and **Play**, **Continue**, **New Game**, **Settings**, **Language**, **Credits**, **About**, **Exit**; every transition is staged through the `Loading` scene. **New Game** (or **Play** with no save) loads SaanjhValley: native Terrain, village spawn, existing player/touch HUD, and the connected town. TestArea remains a separate development scene.
7. **Pause → Save Game → Main Menu → Continue** exercises the persistent save (wallet, totals, clock, needs, player/bike pose, inventory, mission state, tracked mission). A first-time Continue with no save displays an error rather than inventing progress. Pickups and door state are not persisted yet. Escape also pauses/resumes on desktop; touch/click menu buttons work through Input System UI.

Loading/MainMenu/TestArea/SaanjhValley can also be entered directly: the runtime bootstrap installs the same composition root if missing. Avoid adding additional UI EventSystems or manager prefabs; foundation UI owns one persistent EventSystem. Only GameManager is a MonoBehaviour singleton; the other services (including `GameStateController`) are owned plain instances.

If Console reports compile/import errors, stop and retain the complete logs. Unity is **not installed in the coding sandbox**, so a successful Editor import is still a mandatory external validation gate. No Unity compilation, Play Mode, APK launch or device FPS result has been claimed.


## Phase 2 controls

| Action | Desktop | Android touchscreen |
|---|---|---|
| Walk | WASD | Small left joystick deflection |
| Run | Shift + WASD | Hold **RUN**, or push the joystick almost fully |
| Sprint | Ctrl + WASD | Hold **SPRINT** while moving |
| Jump | Space | JUMP |
| Look | Hold right mouse and drag | Drag the right-side background |
| Camera distance | Mouse wheel | Two-finger pinch on the look area |
| Interact | E | USE when a nearby target is shown |
| Pause | Escape | Top-right II button |
| Sensitivity | Pause menu +/− | Same; saved as a user preference |

**Character animation:** the player is an original primitive-rigged placeholder (`ProceduralCharacter`) with procedural idle/walk/run/sprint/turn/jump/fall/land motion. After opening the project in Unity, run **Sheru Bhai → Animation → Build Player Animator** once to generate real `.anim` clips + an `AnimatorController` for that rig and switch the player to Animator-driven animation (`PlayerAnimatorDriver`). No third-party model or mocap is bundled.

New Game now starts in Peepalgaon at `(0, 0.22, -112)`, facing north. Visit Babli Chai west of the road, accept its errand, then follow the road to Saanjh Bazaar's bus stop. Houses have hinged entrances and walkable ground floors; Kirana counters sell items; the well supplies water. Garage/fuel landmarks expose inspection information, not vehicle servicing or driving. To use the earlier controller course, open TestArea directly in Unity and press Play. Sample inventory is session-only: saving the wallet does not yet save purchased items or pickup existence. Treat shop/pickup interactions as a prototype until the full persistence schema lands.

## Phase 8 optimization, Android release & deliverables

- **Performance Optimizations:** Runtime static batching (`StaticWorldBatch` + per-house batching), non-solid shadow culling, 3 URP quality tiers (**Mobile Low / Medium / High** with `MobileLowURP`, `MobileURP`, `MobileHighURP`), dynamic terrain/camera/LOD scaling, distance-based NPC AI LOD, `ObjectPool<T>` UI row pooling in Shops & Missions, cached/throttled HUD & Mini-Map ticks, and zero-alloc `PerformanceMonitor` for real FPS measurement.
- **Android Release Config:** Package `com.sherubhai.game`, landscape-only (`sensorLandscape`), ARM64 IL2CPP, API 26–34, Optimized Frame Pacing, minimal `AndroidManifest.xml` (zero unnecessary permissions), original 512×512 App Icon (`SheruBhaiIcon.png`) & 1024×512 Splash Logo (`SheruBhaiSplash.png`), and one-click Editor/CLI build commands (`Sheru Bhai → Android → Build Testing APK / Build Release AAB`).
- **Release Docs:** [Android Build Instructions](docs/BUILD_INSTRUCTIONS.md) · [Known Issues & Validation Report](docs/KNOWN_ISSUES.md) · [Phase 8 Summary](docs/PHASE_8_OPTIMIZATION_AND_ANDROID_RELEASE.md). *(Note: No `.apk` or `.aab` binary is committed or claimed generated in this headless sandbox; build in Unity `6000.0.32f1` with Android Build Support.)*

## Phase 7 UI, inventory, settings & save/load

- **Main Menu & Pause Menu:** Styled Indian open-world **Main Menu** (**Play**, **Continue**, **Settings**, **About**, **Exit** with New Game overwrite confirmation) and **Pause Menu** (**Resume**, **Settings**, **Save Game**, **Load Save**, **Main Menu**).
- **HUD & Mini-Map:** Safe-area mobile HUD displaying **₹** money, day/night clock, needs, **functional 2D Saanjh Valley Mini-Map** (player heading, parked bike, live mission marker), active mission objective, **BAG** (Inventory), **MISSIONS**, and **Pause**.
- **Inventory & Settings:** 12-slot **Inventory Screen** with procedural icons, names, quantities, descriptions, **USE ITEM** (consumables) and **REMOVE 1** (mission items protected). **Settings** cover Graphics Quality, Audio Volume, Music Volume, Camera Sensitivity and Control Sensitivity.
- **Save & Load:** Atomic SHA-256 checksummed JSON + `.bak` recovery in `Application.persistentDataPath` storing player position, rotation, money, inventory, completed/active missions, in-game time, needs and bike position with zero sensitive personal data.

## Phase 6 missions, economy (`₹`) & progression

- **Three original playable missions:**
  1. **Village Delivery** (*Ramesh Kirana* → deliver ration sack to Neem House 3 within 10 in-game hrs → **₹180** + *10% Kirana Discount*).
  2. **Mechanic Job** (*Ustad Rafiq* at Raahi Garage → fetch Clutch & Spanner crate near bus stop → service at Garage Repair Bay → **₹260** + *+10% Raahi 125 Acceleration*).
  3. **Town Errand** (*Kamla Chachi* → pick up spice parcel at Saanjh Haat → return to Kamla Chachi → **₹220** + *+₹25 Trusted Courier Job Bonus*).
- **HUD & Panels:** Top-left displays **₹** wallet, clock and needs; top-center tracks the active mission objective, reward and live meter distance; tap **MISSIONS** (top-right) to view the Mission List, history, player rank and unlocked perks.

## Phase 5 NPCs, dialogue, shops & life simulation

- **Five interactable NPCs** with unique identities, routines and runtime Unity NavMesh navigation/obstacle avoidance: **Ramesh Kirana** (Shopkeeper), **Ustad Rafiq** (Mechanic at Raahi Garage), **Kamla Chachi** (Village Resident), **Hariram Kisan** (Farmer) and **Sarpanch Meera Devi** (Mission Giver for *Gaon Ki Baatcheet*, ₹150 reward).
- **Dialogue & Shop UI:** Tap **USE** (`E`) near an NPC to open the touch-ready Dialogue UI (**CONTINUE**, **CLOSE**, **ACCEPT MISSION**, **OPEN SHOP**). Shops show live money, item lists, **BUY** buttons and purchase confirmations.
- **Life Simulation:** Configurable via `Resources/LifeSimulationSettings.asset`. HUD displays `HH:MM DAY/NIGHT` plus **Energy / Food / Water** percentages. Enter **Sheru's Home** (first west courtyard house in Peepalgaon) to **Sleep (+7 hrs, Full Energy)** on the charpai bed or **Freshen Up** at the home matka.

## Phase 4 motorcycle controls

A drivable original **Raahi 125** motorcycle is parked by the Peepalgaon village road ahead of spawn (and in TestArea). Approach and tap **USE** (`E`) to mount; driving controls replace on-foot controls automatically while riding.

| Action | Desktop | Android touchscreen |
|---|---|---|
| Enter / Exit | E | USE (on foot) / EXIT (while riding) |
| Engine Start / Stop | F | ENGINE |
| Accelerate | W / Up Arrow | Hold GAS |
| Brake / Reverse | S / Down Arrow / Space | Hold BRAKE / REV (reverses when stopped) |
| Steer Left / Right | A / D or Left / Right Arrow | Hold < LEFT / RIGHT > |
| Camera Look | Hold right mouse and drag | Drag upper/right background |

While riding, the HUD displays a live **speedometer (`km/h`)**, speed bar and **vehicle status** (engine state, gear, braking/reverse).

## Phase 3 map and editing

**Saanjh Valley** is fictional: **Peepalgaon village → connected north road → Saanjh Bazaar** on one bounded 320 × 320 m Terrain. The road is a continuous shallow raised mesh over flat Terrain; hills and a fence define the perimeter. Content includes 18 configured sites, farms, fields, neem-style tree LODs, irrigation water, a temple exterior, tea/market stalls, houses, grocery shops, a garage, fuel canopy/pumps, bus shelter and marked parking.

The committed scene has a wired `WorldBootstrap` root. It builds the real Terrain/collider and original geometry at runtime if no materialized content exists. **World → Materialize Terrain and World Scene** writes actual native geometry/Terrain assets in Unity for scene editing and build-time stripping/static batching. It does not delete/rebuild existing materialized edits. Parametric environment prefabs and their resource catalog are already committed. Native occlusion is an explicit optional bake, not a fabricated data file.

Day/night uses the existing saved clock, one directional sun/moon approximation, custom URP sky transitions, ambient/fog and emissive street bulbs. Clear/haze/overcast modes transition over up to 35 seconds; there are no rain particles or wet-surface simulation yet. Original synthesized wind/bird/cricket-style loops crossfade; they are not realistic field recordings. Use **World → Play Mode QA** menus to inspect time/weather once the world is running.

Materials use original rough albedo textures; architecture/vegetation remains procedural placeholder art requiring visual review. Terrain GPU instancing, house/tree LOD, shared/instancing-enabled materials, native static flags and ETC2 texture import settings are implemented. Sustained 30 FPS, occlusion benefit and final realistic art quality are not verified. Full world/inventory/property/vehicle persistence is still later-phase work.

## Phase 1 foundation pass (2026-12-15)

The existing Unity project was audited against the foundation checklist instead of being recreated. Added: `GameBootstrap` (Bootstrap scene entry), `GameStateController` (`MainMenu / Playing / Paused / Loading`), the `Loading` scene with `LoadingScreen` and Loading-staged transitions in `SceneManagerController`, `Localization` (English + Roman-Hindi menu strings), `LanguagePanel` and `CreditsPanel`, and a main menu with a procedural Sheru Bhai logo plus **Play, Continue, New Game, Settings, Language, Credits, About, Exit**. See [Phase 1 Foundation](docs/PHASE_1_FOUNDATION.md).

## Folder architecture

```text
Assets/
  Game/
    Art/{Characters,Environment,Vehicles,Props,Materials,Textures}/
    Audio/
    Animations/
    Prefabs/{Player,Vehicles,NPCs,Environment,UI}/
    Scenes/                         Bootstrap, MainMenu, Loading, TestArea, SaanjhValley
    Scripts/
      Core/                         composition, state machine, scenes, localization, preview/config
      Input/                        InputManager, InputFrameEnd
      Player/                       actor registration and teleport boundary
      Vehicles/  Camera/  World/  NPC/
      Missions/  Economy/  Inventory/  Interaction/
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

| System | Current responsibility |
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
| WorldManager | Existing wrapping world clock; WorldEnvironment consumes it for sun, sky, ambient/fog, weather transitions and day/night audio |

These are functional foundation services, **not** claims of finished game content. Phase 2 adds sample dialogue, doors, shopping, a pickup, vehicle inspection and a real jump-based controls tutorial. Full mission content, advanced rain/weather simulation and coherent player/inventory/property/vehicle persistence belong to later phases. No third-party character/animation assets are bundled. Save checksums detect corruption, not deliberate cheating.

`Resources/FoundationSettings.asset` configures frame cap, wallet, time, audio and scene names. `Resources/PlayerDefinition.asset` references `Prefabs/Player/SheruPlayer.prefab`; `ScriptableObjects/PlayerControllerSettings.asset` tunes movement and camera. `MissionDefinition` is a ScriptableObject definition type; runtime progress lives separately. See [architecture](docs/PHASE_1_ARCHITECTURE.md) and [test status](docs/PHASE_1_STATUS.md).

## Android build

1. Install the Hub Android modules above and finish the open/import checks.
2. Run **Apply Project Configuration**, then **Switch To Android**. Missing Android support fails explicitly. Allow reimport/domain reload to finish.
3. Run **Validate Foundation** and the tests below.
4. Run **Build Development APK**. It builds enabled scenes in order (Bootstrap first) to `Builds/SheruBhai-Development.apk`, or throws on build failure. Output is ignored by Git.
   The build command first materializes SaanjhValley into native scene geometry/Terrain assets. For scene editing, run **Sheru Bhai → World → Materialize Terrain and World Scene** yourself. This is idempotent and preserves other open scenes. Review/commit Unity-generated Terrain/scene changes; no native Terrain binary has been fabricated in this sandbox. For actual occlusion data, save all open scenes and run **World → Bake Native Occlusion** separately. Until baked, the scene uses normal frustum culling/LOD but no claimed baked occlusion benefit.
5. Install via Unity Build and Run or `adb install -r Builds/SheruBhai-Development.apk` with USB debugging enabled. Capture logs and verify menu → village spawn → walk to town → interactions → pause → save → quit/relaunch → continue.
6. For a future release, use Android Build Profiles/Player Publishing Settings, a private keystore outside Git and an AAB. The development command is not a store-release/signing pipeline. No signing credentials are required or stored here.

Batch build on a licensed machine (adjust the Editor path):

```sh
"$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget Android \
  -executeMethod SheruBhai.Editor.FoundationSetup.BuildAndroid -logFile Builds-Android.log
```

The game requests **30 FPS**. The mobile pipeline disables HDR, extra per-pixel lights, opaque/depth copies and post effects; it uses SRP batching, 2x MSAA and one directional shadow cascade. Low/Medium/High each have a separate pipeline asset: 0.75/0.9/1.0 render scale, 18/35/50 m shadow distance and 0.65/1.0/1.25 LOD bias; actual sustained device performance remains unmeasured. Physics uses 50 Hz fixed updates and a 0.0667 s catch-up limit. Do not lower physics frequency blindly; the motorcycle depends on it.

## Tests

### Source/asset checks (no Unity license needed)

```sh
python3 -m venv .venv
.venv/bin/pip install -r tools/requirements-validation.txt
.venv/bin/python tools/validate_foundation.py
.venv/bin/python tools/validate_world_assets.py
.venv/bin/python tools/validate_vehicle_assets.py
.venv/bin/python tools/validate_npc_life_assets.py
.venv/bin/python tools/validate_missions_economy_assets.py
.venv/bin/python tools/validate_ui_inventory_save.py
.venv/bin/python tools/validate_android_release.py
git diff --check
```

Checks parse every C# syntax tree; validate JSON and serialized YAML, metadata uniqueness/reference resolution, scene ordering, Android settings, manager uniqueness and runtime/editor separation. GitHub Actions runs this same **static-only** suite. This is **not C# compilation** and cannot catch every Unity API or runtime problem.

### Unity tests (mandatory, not yet executed here)

Use **Window → General → Test Runner** → EditMode → Run All, then PlayMode → Run All. Test sources cover wallet validation/overflow, one-time mission rewards, restore isolation, clock rollover, valid/invalid/corrupt saves and backup preservation; integration tests exercise bootstrap services, duplicate rejection, scene transitions, player registration, pause and mobile-input reset. Phase 2 adds animation-state selection, motor speed/jump/grounding/collision/recovery, orbit collision, synthetic multi-pointer controls, occlusion and sample-interaction tests. Phase 3 adds catalog/height/weather tests and native Terrain/physical route/house/lighting tests. All Unity tests remain unexecuted in this environment. PlayMode tests reset persistent managers and load foundation scenes; run them in a clean test session.

```sh
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode \
  -testResults TestResults/editmode.xml -logFile TestResults/editmode.log
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform PlayMode \
  -testResults TestResults/playmode.xml -logFile TestResults/playmode.log
```

Save location: `Application.persistentDataPath/foundation-save.json`, plus `.bak`. New Game resets the current session; it replaces the saved foundation profile only when a later save occurs. Tests for storage use isolated temporary directories. Keep personal save data, test outputs, generated libraries and builds out of Git.

## Phase 0 audit documents (2026-12-15)

- [Game Design Document](docs/GAME_DESIGN_DOCUMENT.md) — vision, world map, loops, content catalogues, controls, persistence, implemented-vs-planned.
- [Technical Architecture](docs/TECHNICAL_ARCHITECTURE.md) — assemblies, composition root, module designs, data flow, update-order contracts, validation pipeline.
- [Development Roadmap](docs/DEVELOPMENT_ROADMAP.md) — slice-first strategy, external Phase 1 gate, Phases 9–14 plan and risk register.
- [Known Issues](docs/KNOWN_ISSUES.md) §3 — Phase 0 technical audit findings with file evidence.

## Delivery status and asset policy

The prior project deletion was requested before this phase; the audit remains preserved in [the roadmap](docs/SHERU_BHAI_AUDIT_AND_ROADMAP.md). This phase does not restore the old Apna Shehar branding/code or remove existing working files. Phases 2–7 were explicitly authorized while earlier Editor/device validation remained pending. These authorizations do not turn blocked tests into passes. Do not mark Phase 7 (or any earlier phase) acceptance-complete without required Unity/Android save/load and device validation.

All included geometry, textures, procedural animation, sky shader and synthesized ambience are original project definitions; no downloaded character/map/texture/audio packs are present. Phase 3 adds six original 256 px textures and two original 8-second synthesized ambience loops, with reproducible generation source. The male placeholder is not a production-realistic skinned character or mocap animation set. Before adding external content, record source, author, license and attribution in `docs/ASSET_LICENSES.md`. Unity package licenses remain governed by the packages themselves; this repository does not relicense them.
