# SHERU BHAI: APNA SHEHAR — Technical Architecture

Date: 2026-12-15 (Phase 0 audit baseline)
Audience: developer/AI continuing work on this repository.
Companion docs: `docs/GAME_DESIGN_DOCUMENT.md`, `docs/DEVELOPMENT_ROADMAP.md`, historical `docs/PHASE_1_ARCHITECTURE.md` … `docs/PHASE_8_OPTIMIZATION_AND_ANDROID_RELEASE.md`, `docs/KNOWN_ISSUES.md`, `HANDOFF.md`.

> This document describes the architecture **as built** (Phases 1–8) and the extension points for the missing systems. It does not propose a rewrite: the existing composition root, assemblies, data assets and validators are kept.

## 1. Runtime toolchain and assemblies

| Item | Value |
|---|---|
| Unity | `6000.0.32f1` (`ProjectSettings/ProjectVersion.txt`) |
| Render pipeline | URP `17.0.3`; assets `Assets/Game/Settings/Mobile{Low,}URP.asset`, `MobileHighURP.asset`, shared `MobileRenderer.asset` |
| Packages | `com.unity.inputsystem 1.11.2`, `com.unity.ugui 2.0.0`, `com.unity.test-framework 1.4.5`, engine modules `ai, androidjni, animation, audio, imgui, jsonserialize, particlesystem, physics, ui, uielements, terrain, terrainphysics, umbra` (`Packages/manifest.json`; `packages-lock.json` intentionally absent until Unity resolves packages) |
| Input | Input System only (`activeInputHandler: 1`); no legacy Input Manager |

### Assemblies (must stay separated)

| Assembly | Path | References | Notes |
|---|---|---|---|
| `SheruBhai.Runtime` | `Assets/Game/Scripts/SheruBhai.Runtime.asmdef` | `Unity.InputSystem`, `UnityEngine.UI` | All gameplay/runtime code; **must never reference `UnityEditor`** (enforced by `tools/validate_foundation.py`) |
| `SheruBhai.Editor` | `Assets/Game/Editor/SheruBhai.Editor.asmdef` | `SheruBhai.Runtime`, `Unity.RenderPipelines.Universal.Runtime`, `Unity.RenderPipelines.Core.Runtime`, editor-only platform | `FoundationSetup`, `WorldSceneTools`, `AndroidReleaseBuilder` |
| `SheruBhai.EditModeTests` | `Assets/Game/Tests/EditMode/...asmdef` | `SheruBhai.Runtime`, test assemblies | 8 files, 39 `[Test]` (+9 `[TestCase]` rows) |
| `SheruBhai.PlayModeTests` | `Assets/Game/Tests/PlayMode/...asmdef` | `SheruBhai.Runtime`, `Unity.InputSystem`, `UnityEngine.UI`, test assemblies | 9 files, 39 `[UnityTest]`, 5 `[UnitySetUp]` |

Runtime code does **not** use URP namespaces (consequence: runtime asmdef needs no URP reference). The sky shader `Art/Shaders/SaanjhSky.shader` includes URP `Core.hlsl` at shader level only.

## 2. Composition root and service ownership

Single MonoBehaviour singleton: `SheruBhai.Core.GameManager` (`[DefaultExecutionOrder(-1000)]`, `DontDestroyOnLoad`), auto-created by `RuntimeInitializeOnLoadMethod` if absent, duplicate instances destroy themselves.

### Owned services (plain C# objects, receive explicit dependencies)

| Property | Type | Responsibility |
|---|---|---|
| `Settings` | `FoundationSettings` (SO in `Resources/`) | target FPS 30, starting money 500, starting hour 8, day length 24 min, volume, scene names |
| `UserSettings` | `GameSettings` | Quality tier, audio/music volume, camera/control sensitivity; persisted in `PlayerPrefs` |
| `Scenes` | `SceneManagerController` | Validated async single-scene loads, `IsLoading` guard |
| `Players` | `PlayerManager` | Exclusive actor registration, `ActiveVehicle`, safe teleport boundary (CharacterController toggle) |
| `Input` | `InputManager` | Code-built Input System actions (desktop + gamepad), mobile touch state, pause/overlay/vehicle mode gating, `EndFrame` cleanup |
| `Audio` | `AudioManager` | Master/music volume, bounded 8-source SFX pool, pause |
| `UI` | `UIManager` | One Canvas + safe-area + EventSystem, all panels, overlays, HUD, toast |
| `Saves` | `SaveManager` | Versioned checksummed JSON, atomic replace, `.bak` recovery |
| `Missions` | `MissionManager` | Mission registry, states, ordered objectives, single payout, timed failure, history |
| `Progression` | `ProgressionManager` | Stats, ranks, unlocks (discount, bike tuning, courier bonus), reward calculator |
| `Economy` | `EconomyManager` | ₹ balance, totals, 64-entry ledger, validated credit/spend, reward math |
| `World` | `WorldManager` | Wrapping 24 h clock |
| `Needs` | `PlayerNeeds` | Energy/Hunger/Thirst simulation, sleep/consume, speed multiplier |
| `Performance` | `PerformanceMonitor` | Rolling average/min FPS and frame time summary |

`GameManager` lifecycle: `Awake` builds all services in a try/catch → `GameBootstrap.Start` (Bootstrap scene) calls `BootInitial()`, which loads `MainMenu` through `SceneManagerController` (staged via the `Loading` scene) → `OnSceneLoaded` sets state (`Loading` for the Loading scene, `MainMenu`, `Playing` for `worldScene` or `TestArea`) → `Update` records frame, handles pause input, ticks clock/needs/missions while `Playing`, ticks UI → `OnApplicationPause/Focus/Quit` pause + save. `GameStateController` (`States`) owns the `MainMenu / Playing / Paused / Loading` state machine and pause toggling; `SetState` delegates to it and drives `Time.timeScale`, `Input.SetGameplayEnabled`, `Audio.SetPaused` and `StateChanged`.

### Scene composition (runtime-built by design)

| Scene | Root | What it does |
|---|---|---|
| `Bootstrap.unity` | `GameBootstrap` | Ensures the persistent `GameManager` root and calls `BootInitial()` → `Loading` → `MainMenu` |
| `Loading.unity` | `LoadingScreen` | Display-only loading canvas (progress bar, status, tips) reading `GameManager.Instance.Scenes.Progress` / `TargetScene`; no EventSystem |
| `MainMenu.unity` | `FoundationPreview (buildTestArea=0)` | Creates fallback `Main Camera` + `AudioListener` for the menu backdrop; `UIManager` overlays menus |
| `TestArea.unity` | `FoundationPreview (buildTestArea=1)` | Builds a 40×40 m practice yard (`PlayerTestYard`: ramp, steps, walls, door, sample dialogue/shop/pickup/tutorial mission, bike) + player |
| `SaanjhValley.unity` | `WorldBootstrap` (`definition = SaanjhValley.asset`, `content = null`) | Calls `WorldBootstrap.Awake` → builds Terrain, roads, prefab houses, 18 sites, props, farms, vegetation, lights; builds runtime NavMesh; spawns 5 NPCs; adds `MissionMarkerHost`, `Main Camera`+`AudioListener`, `WorldEnvironment`; spawns player prefab at `definition.spawn` |

`WorldBootstrap.Build()` is idempotent and skips rebuilding if `content` is already assigned (i.e., after `World → Materialize Terrain and World Scene`). Unity build order in `ProjectSettings/EditorBuildSettings.asset` (aligned with `FoundationSetup.SceneNames` and `AndroidReleaseBuilder.BuildScenes` since Phase 1): `Bootstrap`, `MainMenu`, `Loading`, `TestArea`, `SaanjhValley`. Scene 0 is `Bootstrap`. Every `SceneManagerController.Load` transition goes `Loading` → target (with `allowSceneActivation = false` until progress reaches 0.9 and `FoundationSettings.loadingScreenMinSeconds` elapses); direct loads are used only when the Loading scene is not in a custom build list.

### Update-order contracts (do not break)

| Order | Component | Purpose |
|---|---|---|
| −1000 | `GameManager` | Services ready before scene objects; `Awake` runs before `WorldBootstrap` (−500) |
| −500 | `WorldBootstrap` | World and cameras exist before player `Start` binds |
| 100 | `PlayerMotor` | Consumes input snapshot |
| 120 | `PlayerInteractor` | Scan/interact after movement |
| 200 | `ThirdPersonCamera.LateUpdate` | Orbit camera after movement |
| 1000 | `InputFrameEnd.LateUpdate` | Clears one-shot touch input **after** all consumers |

## 3. Module designs (the 14 requested areas)

### 3.1 Core game management
`Core/GameManager.cs`, `Core/GameBootstrap.cs`, `Core/GameStateController.cs`, `Core/FoundationSettings.cs`, `Core/SceneManagerController.cs`, `Core/GameSettings.cs`, `Core/Localization.cs`, `Core/PerformanceMonitor.cs`, `Core/ObjectPool.cs`, `Input/InputManager.cs`, `Input/InputFrameEnd.cs`.
Extension rule: new global systems are added as owned services or scene components wired through `GameManager`; no additional `MonoBehaviour` singletons. Events: `StateChanged`, plus service events (`MissionCompleted`, `BalanceChanged`, `Players.Changed`, `Input` properties).

### 3.2 Player controller
`Player/PlayerMotor.cs` — CharacterController kinematic motor driven by `InputManager` (camera-relative); ground probing with `IsWalkable` (normal threshold), coyote time, jump buffer, landing timer, `TurnRate`, `IsSprinting`, `ResetMotion`, `Recovered` on fall below `recoveryHeight`. `Player/PlayerAvatar.cs` wires motor, camera, interactor, visual and (when `PlayerDefinition.animatorController` is assigned) an `Animator` + `PlayerAnimatorDriver`. `Player/PlayerRegistration.cs` registers with `PlayerManager`. `Player/ProceduralCharacter.cs` renders placeholder poses from `CharacterMotion` state, or defers to the Animator once `UseAnimator` has been called. `Player/PlayerAnimatorDriver.cs` writes `Speed/VerticalSpeed/Grounded/Sprinting/Land` to the generated controller; `Editor/PlayerAnimationSetup.cs` (menu **Sheru Bhai → Animation → Build Player Animator**) generates the placeholder clips + controller. `Player/PlayerMotor` reads `GameManager.Instance.Needs.SpeedMultiplier`. Tuning lives in `ScriptableObjects/PlayerControllerSettings.asset` (now also `minCameraDistance`, `maxCameraDistance`, `zoomStep`).

### 3.3 Camera controller
`Camera/ThirdPersonCamera.cs` (namespace `SheruBhai.CameraSystem`): follows `PlayerMotor`, orbit from `InputManager.Look`, pitch clamp, **user distance adjustment from `InputManager.Zoom`** (wheel / pinch → persistent `zoomOffset` clamped by `PlayerControllerSettings.ClampCameraDistance`, exposed as `RequestedDistance`/`ZoomOffset`), sphere-cast retraction with non-alloc buffers + fallback `SphereCastAll` when buffer saturates, `EnterVehicle/ExitVehicle` for bike mode, `Snap()` on teleport/recovery. Driven in `LateUpdate`; paused gameplay returns early via `InputManager` gating.

### 3.4 Mobile input
`Input/InputManager.cs` builds Input System actions in code (`Move`, `Look`, `Jump`, `Interact`, `Run`, `Sprint`, `VehicleThrottle/Brake/Steer/Engine`, `Pause`), exposes unified read-only properties with gating (`CanControl`, `InVehicle`, `UiOverlayOpen`), plus mobile setters/queues (`SetMobileMove/Look/Run/Sprint`, `AddMobileZoom`, `QueueMobileJump/Interaction`, …). `Zoom` is transient like `Look` (mouse wheel + `AddMobileZoom`, cleared by `EndFrame`/`ResetMobile`). `UI/TouchControlSurface.cs` (IMGUI-free, uGUI pointer handlers) binds a control kind per UI element and tracks one pointer id per surface; the `Look` surface also reads a second pointer as a two-finger pinch. `InputFrameEnd` clears transient flags at order 1000. Adding a control = new `TouchControlKind` + setter in `InputManager` + button in `MobileHud`.

### 3.5 World environment
`World/WorldDefinition.cs` — SO holding world seed, spawn points, prefab/material/terrain-layer/audio/shop/NPC references, `WorldSite[]`, height function `HeightAt`, `RegionAt`. `World/WorldBootstrap.cs` — procedural-but-deterministic builder (Terrain `129²` heights, splat maps, roads, sites, mission props, farms, 54 trees, 21 street lights, signs, fence; static batch). `World/WorldGeometry.cs` — primitive `Part`, `Label` (TextMesh), `Lod`, shadow/collider handling. `World/ModularBuilding.cs`, `World/ModularTree.cs` — prefab shells with LODs and doors/notices. `World/WorldNavMesh.cs` — runtime `NavMeshBuilder` over physics colliders (ignores bike). `World/WorldEnvironment.cs` + `World/WeatherModel.cs` — sun/sky/fog/ambient/street bulbs/ambience driven by `WorldManager.Hour`; weather target `Clear|Haze|Overcast` (no rain). `World/PlayerTestYard.cs` — TestArea content. `World/WorldManager.cs` — clock.
Editor: `Editor/WorldSceneTools.cs` — materialize world into scene/Terrain asset, bake native occlusion, play-mode time/weather QA menus; `WorldTextureImport` postprocessor sets Android ETC2 + 256 max size for `Art/Textures/World`.
Extension rule: new props/sites are added in `WorldDefinition` data + `WorldBootstrap.Site(...)` branches, not hard-coded in scenes; new nav-blocking objects are ordinary colliders.

### 3.6 Vehicle framework
`Vehicle/VehicleDefinition` → `MotorcycleDefinition.cs` (tuning asset `Resources/Vehicles/Raahi125.asset`); `Vehicle/MotorcycleState.cs` — pure static functions (gear, speed, steer factor, lean, longitudinal force model, wheel spin, RPM, status text) unit-tested in EditMode; `Vehicle/MotorcycleController.cs` — Rigidbody + BoxCollider physics, mount/dismount state machine with safe-exit search, engine start/stop timing, upright stabilization, ground normal alignment, impact handling, recovery; `MotorcycleVisuals.cs` — articulated placeholder + lights + LOD; `MotorcycleAudio.cs` — engine loop/start/impact AudioSources; `MotorcycleInteractable.cs` — E/USE prompt that mounts. Input mutual exclusivity is enforced by `InputManager.SetVehicleMode`.
To add vehicles later: generalise `VehicleDefinition` and swap `MotorcycleInteractable` for an `Interactable` that calls the vehicle controller; do not add a second input path — extend `InputManager` vehicle fields.

### 3.7 NPC framework
`NPC/NpcDefinition.cs` — SO: id, name, role, interaction range/speed, colours, schedule slots, dialogue arrays per state, assigned shop, offered/assigned mission, flags. `NPC/NpcSchedule.cs` — pure helpers (slot resolution incl. overnight wrap, night check, idle cycle, role label). `NPC/NpcController.cs` — `NavMeshAgent` movement, AI update throttling by distance, schedule/hours driving `TickAi`, conversation lock, visual limb animation toggle. `NPC/NpcVisual.cs` — procedural placeholder. `NPC/NpcInteractable.cs` — builds a `DialogueSession` with mission logic (offer, retry, turn-in, community-check progress) and opens shop or mission actions. NPCs are spawned in `WorldBootstrap.BuildRuntimeNavMeshAndNpcs` from `WorldDefinition.npcs`.
To add NPCs: new `NpcDefinition` asset under `Resources/NPCs`, add to `WorldDefinition.npcs`; validators require ≥ 5 unique IDs.

### 3.8 Interaction system
`Interaction/Interactable.cs` — abstract base (`displayName`, `localPromptPoint`, `CustomRange`, `Prompt`, `CanInteract`, `Interact`) + `InteractionContext` (`Actor`, `Economy`, `Missions`, `Notify`). `Interaction/PlayerInteractor.cs` — 0.08 s scan of overlap sphere, scoring by distance + facing, line-of-sight check, prompt cache. Concrete interactables: `DoorInteractable`, `HomeBedInteractable`, `InfoInteractable`, `MissionObjectiveInteractable`, `MissionPointInteractable`, `PickupInteractable`, `RefillInteractable`, `ShopCatalogInteractable` (opens catalog shop UI), `ShopInteractable` (legacy single-item counter), `TravelMissionInteractable` (route board), `MotorcycleInteractable` (vehicle). New interactables inherit `Interactable`, use `context.Notify`, never call UI directly except when opening overlays via `GameManager.Instance.UI`.

### 3.9 Mission system
`Mission/MissionDefinition.cs` — SO with `id`, `title`, `description`, `category`, `giverNpcId`, `requiredProgress` (must equal `objectives.Length` when defined), `reward`, `bonusReward`, `timeLimitGameHours`, `startGrantItemId`, `unlockActivityId/Title`, `objectives[]` (`objectiveId`, `description`, `hasMarker`, `markerPosition`, `targetNpcId`, `requiredItemId`, `consumeRequiredItem`, `grantItemId`). `Mission/MissionManager.cs` — register/start/retry/track, ordered `TryCompleteObjective`, `Advance` (for talk-based missions), `Tick` (time limits), `Fail`, `Capture/Restore`, completion history, `RewardCalculator` hook, single-payout guarantee. `Mission/ProgressionManager.cs` — recalculates ranks/unlocks from mission states. `Mission/MissionMarkerHost.cs` — 3D beacon at tracked objective. UI: `MissionPanel`, `MissionCompletePanel`, `MobileHud` objective tracker. Data assets: `Resources/Missions/*.asset` (auto-loaded in `GameManager.Awake`).
Extension rule: new missions are data (SO asset) + optional world interactable via `MissionObjectiveInteractable`; do not branch on mission IDs inside `MissionManager`.

### 3.10 Economy and inventory
`Economy/EconomyManager.cs` — validated `TrySpend`/`TryCredit`, totals, capped ledger, `BalanceChanged`/`TransactionRecorded`, `FormatRupees`, static reward math. `Economy/ShopCatalog.cs` — SO shop (`shopId`, `shopName`, `items[]` with restore values), `EffectivePrice` (discount clamp 0–50%), `TryPurchase` (affordability → inventory add → spend → restore needs → confirmation text). `Inventory/PlayerInventory.cs` — MonoBehaviour on player prefab: dictionary id→qty, `MaxStack 99`, `TryAdd/TryRemove/TryUse`, `Capture/Restore/Clear`. `Inventory/ItemCatalog.cs` — static metadata table + procedural 32 px icon generator. UI: `ShopPanel` (pooled rows with `ObjectPool<T>`), `InventoryPanel` (12-slot grid + detail + USE/REMOVE).
Known data inconsistencies to resolve (Phase 9): shop ids not present in `ItemCatalog` (`masala_biscuits`, `road_water`, `spare_bulb`, `workshop_chai`) and unused catalog ids (`garage_chai`, `headlight_bulb`, `rider_water`, `parle_biscuits`, `tea`, `water`, `rice`); no hard 12-distinct-item cap in `PlayerInventory`.

### 3.11 House and life simulation
- Housing shells: `World/ModularBuilding.cs` (openable door, walkable interior, notice board), instantiated per `House`/`Grocery` site.
- Home interactions: `Interaction/HomeBedInteractable.cs` on the charpai and matka in `village.house.w0` (`SleepBed`, `HomeFreshenUp`).
- Needs: `Player/PlayerNeeds.cs` + `Resources/LifeSimulationSettings.asset`.
- Clock/environment: `World/WorldManager.cs` + `World/WorldEnvironment.cs`.
- **Missing:** ownership state, purchase flow, owned-property persistence, rent/upkeep, furniture; `ModularBuilding` notice text says “Property ownership arrives in a later phase.”
Proposed extension (Phase 10, no rewrite): `House/HousingManager` plain service owned by `GameManager` (owns `OwnedHomeId`, `TryPurchaseHome(id, price)` via `EconomyManager.TrySpend`, raises `Changed`), `HouseOwnership` saved in `SaveData` v2 with migration from v1; `HomeBedInteractable` and `ModularBuilding` query the service; shop/notice UI displays price/owned state.

### 3.12 UI and audio
`UI/UIManager.cs` builds everything in code under one `Foundation UI` canvas (`CanvasScaler` 1280×720, match 0.45–0.65 by aspect) + one `EventSystem` with `InputSystemUIInputModule`. Main menu (Phase 1): procedural Sheru Bhai logo + Play, Continue, New Game, Settings, Language, Credits, About, Exit, localized through `Localization` (`Core/Localization.cs`, English + Roman-Hindi) and refreshed when `GameSettings.Changed` fires. Panels: `MobileHud` (with `MiniMapWidget`, `TouchControlSurface` controls), `DialoguePanel` + `DialogueSession` (pure logic, unit-tested), `ShopPanel`, `MissionPanel`, `MissionCompletePanel`, `InventoryPanel`, `SettingsPanel`, `AboutPanel`, `LanguagePanel`, `CreditsPanel`; the `Loading` scene is presented by `LoadingScreen`. `UIManager.Tick` applies safe area each frame and calls `MobileHud.Tick`; overlays notify `InputManager.SetUiOverlayOpen` so gameplay input is suppressed while open.
Audio: `Audio/AudioManager.cs` (master/music, SFX pool — **currently no callers of `PlayMusic`/`PlayEffect`**), `World/WorldEnvironment.cs` (day/night ambience loops scaled by music volume), `Vehicle/MotorcycleAudio.cs` (engine/impact). Phase 9 wires `AudioManager.PlayEffect` into UI feedback/shutter/impact events.

### 3.13 Save/load
`SaveSystem/SaveManager.cs` — `SaveData` (version 1), checksum envelope, `Save`, `TryLoad` (primary → `.bak` recovery), `Validate` (bounds, finite floats, unique ids, stack limits), `DeleteSave`, `HasValidSave`. `GameManager.CaptureSaveData/ApplyCoreSaveState/ApplySceneSaveState` orchestrate collection and application; `PlayerManager.Teleport` used for player pose restore; `PlayerInventory`/`MissionManager`/`EconomyManager`/`PlayerNeeds`/`WorldManager`/`AudioManager` expose capture/restore methods.
Future-proofing rule: any schema change bumps `SaveData.version` and adds an explicit migration path in `SaveManager.Read` (v1 → v2) with tests in `SaveInventorySettingsTests`.

### 3.14 Android optimization and release
- Quality: `GameSettings.ApplyGraphics` (QualitySettings level, shadow distance, LOD bias, mipmap limit) + `ApplySceneGraphics` (camera far clip, terrain pixel error/basemap/detail density) per Low/Medium/High; separate URP pipelines (`renderScale` 0.75/0.9/1.0, MSAA 1/2/2, shadowmap 512/1024/2048, shadow distance 18/35/50); `QualitySettings.asset` tiers; Android default tier = 1 (Medium).
- Runtime perf: `StaticBatchingUtility.Combine` in `WorldBootstrap`, `ModularBuilding`; non-solid shadow/collider culling in `WorldGeometry`; LODs on trees/buildings; NPC distance LOD; 10 Hz HUD/mini-map/objective updates; `ObjectPool<T>` in `ShopPanel`/`MissionPanel`; `PerformanceMonitor`; `Time.maximumDeltaTime` 0.0667 committed; physics autoSync off; texture ETC2 import postprocessor for world textures; sprites/icons procedural.
- Android config: `com.sherubhai.game`, ARM64, IL2CPP, min API 26, target 34, optimized frame pacing, landscape-only, Input System only, 0 permissions in `Assets/Plugins/Android/AndroidManifest.xml`, custom icon/splash in `ProjectSettings.asset`.
- Build tooling: `Editor/AndroidReleaseBuilder.cs` (Pre-Release Audit, Build Testing APK, Build Release AAB), `Editor/FoundationSetup.cs` (Apply Project Configuration, Switch To Android, Validate Foundation, Build Development APK), `FoundationBuildGuard` preprocess. See `docs/BUILD_INSTRUCTIONS.md`.
- **Audit warning:** `FoundationSetup.Configure()` runs automatically on the first domain load of every Editor session (`[InitializeOnLoad]` + `SessionState`) and writes Phase-1/2-era values that **conflict with committed Phase 8 values** (High tier gets the Medium pipeline, low-tier renderScale 0.8/shadow 20/lodBias 0.7 instead of 0.75/18/0.65, `maximumDeltaTime` 0.1, `targetSdkVersion` Auto, `buildAppBundle=false`, High anisotropic/skinWeights disabled). Fix in Phase 9 before any Editor session re-saves settings.

## 4. Data flow briefing

```
Scenes ──▶ GameManager (singleton, persists)
              ├─ owns 14 services (plain C#)
              ├─ builds UIManager (Canvas + EventSystem) and AudioManager
              ├─ loads Resources: FoundationSettings, LifeSimulationSettings, Missions/*
              └─ scene objects resolve systems via GameManager.Instance / Bind(...)

WorldBootstrap ──▶ reads WorldDefinition (Resources/World/SaanjhValley.asset)
                    ├─ creates Terrain/geometry/prefabs/sites/mission props
                    ├─ WorldNavMesh.Build(content)  ──▶ NpcController agents use it
                    ├─ spawns NpcController for each definition.npcs (NpcDefinition)
                    ├─ WorldEnvironment (driven by WorldManager.Hour)
                    └─ MissionMarkerHost (driven by MissionManager.TrackedMissionId)

Player prefab (SheruPlayer) ──▶ PlayerMotor, PlayerAvatar, PlayerRegistration,
                                 PlayerInteractor, PlayerInventory (+ ProceduralCharacter child)
Raahi125 prefab ──▶ MotorcycleController, MotorcycleInteractable, MotorcycleVisuals, MotorcycleAudio

Interaction: PlayerInteractor ──▶ Interactable.Interact(InteractionContext)
             ──▶ MissionManager / EconomyManager / PlayerInventory / UIManager / SaveManager
```

## 5. Validation pipeline

Static (run in any Python env, also in CI `.github/workflows/foundation-static.yml`):
`tools/validate_foundation.py` (C# tree-sitter syntax, JSON, Unity YAML parse, GUID/meta consistency, fileID resolution, scene order, Android settings, manager uniqueness), `validate_world_assets.py`, `validate_vehicle_assets.py`, `validate_npc_life_assets.py`, `validate_missions_economy_assets.py`, `validate_ui_inventory_save.py`, `validate_android_release.py`, plus `git diff --check`.
Unity-side (must be run by a human with the Editor): compile, `Foundation → Validate Foundation`, EditMode + PlayMode Test Runner, materialize world/occlusion, build APK, device test and FPS measurement. **None of these have been executed in this sandbox.**

## 6. Rules for future changes

1. One singleton (`GameManager`); add systems as owned services or scene components wired through it or scene roots.
2. Runtime code never references `UnityEditor`.
3. Every new asset needs a `.meta` with a unique GUID; serialized references must resolve (validators enforce).
4. Content is data-driven via ScriptableObjects in `Resources/`; stable string IDs are used in saves and cross-references.
5. Keep `InputFrameEnd` at order 1000 and never clear one-shot input earlier.
6. Don’t add duplicate cameras/AudioListeners/EventSystems; `WorldBootstrap`/`FoundationPreview` own them.
7. Any save-schema change bumps `SaveData.version` with migration + tests.
8. Do not introduce paid packages; new dependencies must be free and recorded in `docs/ASSET_LICENSES.md`.
9. Update `CHANGELOG.md`, `HANDOFF.md`, `docs/KNOWN_ISSUES.md` and the phase doc at the end of every phase.
