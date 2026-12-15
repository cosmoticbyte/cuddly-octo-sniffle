# Changelog

All notable changes to **Sheru Bhai: Apna Shehar** are recorded here.
Format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versions refer to game phases until first release.

## [Unreleased]

### Added — 2026-12-15 (Phase 2 — player controller, mobile camera and touch HUD pass)
- `Assets/Game/Scripts/Player/PlayerAnimatorDriver.cs` — optional runtime bridge driving an `Animator` from `PlayerMotor` state (`Speed`, `VerticalSpeed`, `Grounded`, `Sprinting`, `Land`), with shared `const` parameter/state names.
- `Assets/Game/Editor/PlayerAnimationSetup.cs` — menu **Sheru Bhai → Animation → Build Player Animator**: generates Idle/Walk/Run/Sprint/Jump/Fall/Land placeholder `.anim` clips + `PlayerAnimator.controller` for the procedural rig and assigns the controller to `Resources/PlayerDefinition.asset` (Editor-only; not yet executed in this sandbox).
- `PlayerDefinition.animatorController` optional field; `PlayerAvatar` wires an `Animator` + driver only when a controller is assigned; `ProceduralCharacter.UseAnimator` lets procedural joints step aside.
- **Explicit mobile RUN button** (`TouchControlKind.Run`) on the HUD (hold-to-run via `InputManager.SetMobileRun`); movement status line now shows `IDLE/WALKING/RUNNING/SPRINTING`.
- **User camera distance adjustment (zoom)**: `InputManager.Zoom` (mouse wheel + touch pinch via `AddMobileZoom`), `PlayerControllerSettings.minCameraDistance = 2.4`, `maxCameraDistance = 6.2`, `zoomStep = 1.2`, `ClampCameraDistance()`; `ThirdPersonCamera` applies it through the same collision sphere-cast (`RequestedDistance`, `ZoomOffset`).
- Two-finger pinch on the look surface adjusts the camera distance; releasing the pinch finger keeps the look pointer.
- Tests: EditMode `CameraDistanceRangeClampsAndAlwaysContainsTheConfiguredDistance`; PlayMode `RunButtonRaisesSpeedOnTopOfJoystickWithoutReplacingIt`, `CameraDistanceZoomAdjustsWithinTunableRangeAndObeysInputGating`, `TwoFingerPinchOnLookSurfaceFeedsCameraZoom`, `TouchControlsStayInsideSafeAreaAcrossAndroidResolutions`.
- Docs: `docs/PHASE_2_PLAYER_CONTROLLER.md` (audit, changes, validation status, acceptance checklist).

### Changed — 2026-12-15 (Phase 2 — player controller, mobile camera and touch HUD pass)
- `MobileHud` layout: RUN button added above SPRINT; look hint now reads `DRAG TO LOOK · PINCH TO ZOOM`.
- Validators extended: `validate_foundation.py` (RUN control, pinch zoom, zoom input, camera range, Animator generator/driver, reference API names, new tests; 103 C# files, 1348 checks) and `validate_ui_inventory_save.py` (7 tests). All 7 suites PASS.
- `README.md`, `HANDOFF.md`, `docs/KNOWN_ISSUES.md` (§5), `docs/GAME_DESIGN_DOCUMENT.md`, `docs/TECHNICAL_ARCHITECTURE.md`, `docs/BUILD_INSTRUCTIONS.md` updated for the Phase 2 pass.
- Historical `docs/PHASE_2_PLAYER_AND_CONTROLS.md` left untouched.

### Added — 2026-12-15 (Phase 1 — Unity project foundation pass)
- `Assets/Game/Scripts/Core/GameBootstrap.cs` — Bootstrap scene entry point (ensures the single `GameManager` root, then calls `BootInitial`).
- `Assets/Game/Scripts/Core/GameStateController.cs` — state machine `MainMenu / Playing / Paused / Loading` with time-scale, input gating, audio pause and pause toggling.
- `Assets/Game/Scripts/Core/Localization.cs` — English + Roman-Hindi menu/language/credits/loading table (`Localization.Get`).
- `Assets/Game/Scripts/UI/LanguagePanel.cs`, `CreditsPanel.cs`, `LoadingScreen.cs` — language picker, credits card, loading-scene presenter (progress bar, status, tips).
- `Assets/Game/Scenes/Loading.unity` (+ `.meta`) — Loading scene; `SceneManagerController` stages every transition through it (`TargetScene`, `Progress`, `IsLoading`).
- Main menu now has a procedural Sheru Bhai logo and eight buttons: Play, Continue, New Game, Settings, Language, Credits, About, Exit; localized captions; `GameSettings.Language` persisted in `PlayerPrefs`.
- `FoundationSettings`: `loadingScene = Loading`, `loadingScreenMinSeconds = 0.6`.
- Tests: `Tests/EditMode/Phase1FoundationTests.cs` (4 cases) and `Tests/PlayMode/Phase1FoundationPlayTests.cs` (2 cases).
- Docs: `docs/PHASE_1_FOUNDATION.md` (audit, changes, validation status, acceptance checklist).

### Changed — 2026-12-15 (Phase 1 — Unity project foundation pass)
- Folder structure adapted to the target layout: `Scripts/Input/` (InputManager, InputFrameEnd), `Scripts/Vehicles/` (was `Vehicle`), `Scripts/Missions/` (was `Mission`); GUIDs unchanged.
- `Bootstrap.unity` now serializes `GameBootstrap`; `EditorBuildSettings.asset` order is `Bootstrap → MainMenu → Loading → TestArea → SaanjhValley`.
- `FoundationSetup`: removed the automatic `Configure()` on Editor load (it overwrote Phase 8 URP/quality/time/SDK settings); now performs a read-only `CheckConfiguration()` audit and logs one warning per Editor session. Explicit `Apply Project Configuration` writes the 3-tier Phase 8 values (Low/Medium/High URP assets, shadow 18/35/50, LOD 0.65/1.0/1.25, MSAA 0/2/2, target SDK 34, `maximumDeltaTime` 0.0666667) and the 5-scene build list; `Validate()`/`FoundationBuildGuard` share the audit.
- `AndroidReleaseBuilder.BuildScenes` aligned with `EditorBuildSettings` (adds `Loading.unity`, `TestArea` before `SaanjhValley`).
- Validators updated: `validate_foundation.py` (5-scene order, new class/scene/config checks, test cross-reference check, new paths), `validate_ui_inventory_save.py` (menu + presenters). All 7 suites PASS (101 C# files, 54 serialized files, 1302 checks).
- `HANDOFF.md`, `README.md` updated for Phase 1.

### Added — 2026-12-15 (Phase 0 audit & planning)
- `docs/GAME_DESIGN_DOCUMENT.md` — game vision, Saanjh Valley site map, loops, mission/NPC/shop/item catalogues, controls, UI, persistence, localisation status, implemented-vs-planned table.
- `docs/TECHNICAL_ARCHITECTURE.md` — assemblies, composition root, all 14 runtime module designs, data flow, update-order contracts, validation pipeline, change rules, audit warnings (`FoundationSetup` config drift).
- `docs/DEVELOPMENT_ROADMAP.md` — slice-first strategy, external Phase 1 validation gate, Phases 9–14 plan (correctness fixes, home ownership, Hindi/English localisation, weather/fuel/repairs, art/audio pass, release), risk register.
- `docs/ASSET_LICENSES.md` — appended Phase 0 audit section (no root LICENSE yet; no third-party assets; font/package/license notes).
- `docs/KNOWN_ISSUES.md` — appended Phase 0 technical-audit findings (with file evidence) and a stale-docs list.

### Changed — 2026-12-15 (Phase 0 audit)
- No gameplay code changed. Repository inspected end-to-end (93 C# files, 4 scenes, 4 prefabs, 23 `.asset` files, 13 materials, 5 WAVs, 8 project-settings assets, 12 tool scripts); all 7 static validator suites re-run and pass.
- `CHANGELOG.md` and `HANDOFF.md` updated with the Phase 0 baseline and recommended next actions (Phase 9 quick fixes, then external Unity/Android gate).

### Added — 2026-12-15
- `HANDOFF.md` — resumable development handoff (architecture, inventory, validation commands, rules, next steps).
- `CHANGELOG.md` — this changelog.

### Changed — 2026-12-15
- Repository working tree restored to the `main` baseline `392ebaf` after a staged "delete all files" request: all 439 tracked files recovered via `git restore --staged --worktree .` (no file contents changed). Re-ran all 7 static validation suites — all pass.

## Phase 8 — Optimization & Android release preparation (2026-12-14) — statically validated, external Unity/Android gates pending

### Added
- `ObjectPool<T>` generic UI row pooling; `PerformanceMonitor` owned by `GameManager`.
- Third URP quality tier `Mobile High` + `MobileHighURP.asset` (Low/Medium/High map 1:1 to URP pipelines).
- `AndroidReleaseBuilder` editor menus: Pre-Release Project Audit, Build Testing APK, Build Release AAB.
- Android branding: 512×512 app icon `SheruBhaiIcon.png`, 1024×512 splash `SheruBhaiSplash.png`, minimal `AndroidManifest.xml`.
- `docs/BUILD_INSTRUCTIONS.md`, `docs/KNOWN_ISSUES.md`, `docs/PHASE_8_OPTIMIZATION_AND_ANDROID_RELEASE.md`.
- `tools/validate_android_release.py` and `Phase8OptimizationReleaseTests` / `Phase8ReleasePlayTests`.

### Changed / Fixed
- Runtime static batching for roads, fences, poles, crops and houses; non-solid shadow caster culling.
- Dynamic terrain/camera/LOD scaling per quality tier; NPC AI LOD by distance (full / 10 Hz / 4 Hz).
- HUD and Mini-Map updates throttled to 10 Hz; removed per-frame `FindObjectsByType`.
- `WorldEnvironment` ambience respects `MusicVolume`; physics timestep tightened to `0.0667s`.
- Android: package `com.sherubhai.game`, landscape-only, ARM64 IL2CPP, API 26–34, optimized frame pacing, zero unnecessary permissions.

## Phase 7 — UI, inventory & save system (2026-12-14) — statically validated, external gates pending

### Added
- Main Menu (Play, Continue, Settings, About, Exit with overwrite confirmation) and Pause Menu.
- Safe-area HUD: ₹ wallet, day/night clock, needs, 2D Saanjh Valley Mini-Map, objective tracker, BAG/MISSIONS/Pause buttons.
- 12-slot Inventory screen with procedural icons, USE ITEM / REMOVE 1.
- Settings panel: Graphics Quality, Audio Volume, Music Volume, Camera Sensitivity, Control Sensitivity (PlayerPrefs-persisted).
- `SaveManager`: SHA-256 checksummed JSON envelope, atomic write, `.bak` recovery, versioned `SaveData` (v1).
- `SaveInventorySettingsTests`, `Phase7UiInventorySavePlayTests`, `tools/validate_ui_inventory_save.py`.

## Phase 6 — Missions, economy & progression (2026-12-14) — statically validated, external gates pending

### Added
- `MissionManager` multi-step objectives, 3D world markers, failure/retry, history; `MissionDefinition` ScriptableObjects.
- `EconomyManager` (₹) with transaction ledger and reward calculation; `ProgressionManager` with rank, stats and unlocks.
- Missions: Village Delivery (₹180), Mechanic Job (₹260), Town Errand (₹220); Mission List, Objective Tracker, Mission Complete panels.
- `MissionEconomyProgressionTests`, `Phase6MissionsPlayTests`, `tools/validate_missions_economy_assets.py`.

## Phase 5 — NPCs, dialogue, shops & life simulation (2026-12-14) — statically validated, external gates pending

### Added
- 5 NPCs with schedules and runtime Unity NavMesh navigation (`NpcController`, `NpcSchedule`, `NpcVisual`).
- `DialoguePanel`/`DialogueSession`, `ShopPanel` with live prices and purchase confirmation.
- `PlayerNeeds` (Energy/Food/Water), sleep & freshen-up at Sheru's Home, day/night clock in HUD.
- `NpcAndLifeSimulationTests`, `NpcLifeSimulationPlayTests`, `tools/validate_npc_life_assets.py`.

## Phase 4 — Motorcycle system (2026-12-14) — statically validated, external gates pending

### Added
- Drivable original **Raahi 125** (`MotorcycleController`, `MotorcycleState`, `MotorcycleVisuals`, `MotorcycleAudio`, `MotorcycleInteractable`) with physics, lean, reverse, engine start/stop and synthesized engine audio.
- Mount/dismount interaction, riding HUD (speedometer, engine/gear status), dedicated touch controls.
- `MotorcycleStateTests`, `MotorcyclePlayTests`, `tools/validate_vehicle_assets.py`.

## Phase 3 — Saanjh Valley environment (2026-12-14) — statically validated, external gates pending

### Added
- 320×320 m Terrain world with Peepalgaon village, north road and Saanjh Bazaar (18 sites), runtime world builder `WorldBootstrap` + `WorldNavMesh`.
- Procedural houses, trees (LOD), farms, temple exterior, stalls, garage, fuel canopy, bus stop; `SaanjhSky.shader`; day/night + Clear/Haze/Overcast `WeatherModel`; synthesized day/night ambience.
- 6 generated world textures (Plaster, Brick, Grass, Soil, Road, Wood), 2 terrain layers and 12 project materials; `WorldDefinitionTests`, `WorldRouteTests`, `tools/validate_world_assets.py`.
- Editor `WorldSceneTools` (materialize world, bake occlusion, play-mode QA menus).

## Phase 2 — Player character & mobile controls (2026-12-14) — statically validated, external gates pending

### Added
- Wired `SheruPlayer` prefab with `PlayerMotor`, third-person `ThirdPersonCamera`, `ProceduralCharacter` placeholder visual.
- `TouchControlSurface` mobile joystick/buttons + `InputManager` snapshot pipeline and `InputFrameEnd` cleanup.
- TestArea obstacle course; `PlayerStateTests`, `PlayerControllerTests`, `docs/PHASE_2_PLAYER_AND_CONTROLS.md`.

## Phase 1 — Reproducible Unity/URP foundation (2026-12-14) — statically validated, external gates pending

### Added
- Unity 6000.0.32f1 project, URP 17.0.3 renderer/pipeline assets, Input System, uGUI, Test Framework packages.
- `GameManager` composition root and owned services; scenes `Bootstrap`, `MainMenu`, `TestArea`, `SaanjhValley`.
- `FoundationSetup` editor menu and validators (`tools/validate_foundation.py`), CI workflow `.github/workflows/foundation-static.yml`.
- `FoundationTests`, `FoundationPlayTests`, `docs/PHASE_1_ARCHITECTURE.md`, `docs/PHASE_1_STATUS.md`.

## Earlier history

- 2026-12-14 — `docs/SHERU_BHAI_AUDIT_AND_ROADMAP.md` produced after the baseline repository was intentionally cleared; Phases 1–8 rebuilt the project from that baseline. See `docs/PHASE_*` documents for full per-phase details and blocked external validation gates.
