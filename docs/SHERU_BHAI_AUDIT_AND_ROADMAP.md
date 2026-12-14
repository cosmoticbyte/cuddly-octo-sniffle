# Sheru Bhai — Repository audit and eight-phase roadmap

Date: 2026-12-14
Status: Planning only. Awaiting explicit phase-specific approval before implementation.
Repository: cosmoticbyte/cuddly-octo-sniffle
Branch: arena/ce4486f6-cuddly-octo-sniffle
Inspected baseline: de7547cc7332de38cf10b8e8fbd48b6a4e6947a1

## 1. Audit scope and evidence

Inspected the complete tracked baseline inventory, all nine C# scripts, package manifest, editor-version file, ignore rules and both historical documents using Git object reads. Inspected current working-tree files, Git status/history and available executable tools. GitHub repository lookup succeeded and confirmed main as the default branch. The current session branch was not yet published on GitHub at inspection time (branch lookup returned 404); this is not an authentication failure.

The user's preceding request explicitly deleted all previous project files. Those 41 deletions are intentional, not accidental missing dependencies. Before this audit document, the working tree contained only .git. Historical contents below are NOT active implementations and have not been restored. The old documents' completion claims are not adopted as verified results.

### Inventory

| Category | Historical baseline | Current working tree before this document |
|---|---|---|
| Unity version | ProjectVersion.txt specifies 6000.0.32f1 (Unity 6, 6000.0 LTS line) | No Unity project/version file |
| Packages | URP 17.0.3, Input System 1.11.2, uGUI 2.0.0 and engine modules | No manifest or package lock |
| Scenes | Zero .unity files; MainMenu, City, Village and TestArea folders held .gitkeep only | None |
| Scripts | Nine C# files, listed below | None |
| Assets | No models, textures, audio, animation clips, materials, prefabs or ScriptableObject instances; 27 .gitkeep files | None |
| Settings | Only ProjectVersion.txt; no serialized Player/Graphics/Quality/Build settings | None |
| Tests/automation | No test sources, test asmdefs, test reports or CI workflows in tracked baseline | None |
| Documentation | README.md and DEVELOPMENT_STATUS.md, branded APNA SHEHAR | Deleted per prior request |
| Metadata/licensing | No Unity .meta files, project LICENSE or third-party license register | None |

### Historical scripts and limitations

- Core/GameManager.cs: singleton high-level state and time-scale pause; no menu scene loading.
- Core/EventManager.cs: string-keyed event hub with generic payloads and subsystem reset; mixed payload subscriptions to one name can throw during Delegate.Combine.
- Core/GameBootstrapper.cs: creates missing manager/controls and requests Android 30 FPS; requesting a frame cap is not performance evidence.
- Player/PlayerInputHandler.cs: keyboard/mouse plus mobile input adapter; interact signal has no implemented interaction consumer.
- Player/PlayerMovement.cs: CharacterController movement, jump/gravity and optional Animator parameters; no actual model/controller/clips.
- Player/PlayerCameraFollow.cs: follow/orbit and non-alloc collision cast; not runtime verified.
- UI/MobileControls.cs: runtime rectangle joystick/buttons and raw touch handling; not professional final UI.
- Editor/AndroidProjectConfigurator.cs: attempts Android/input configuration, historical package ID com.apnashehar.game, IL2CPP, ARM64+ARMv7 and landscape. These are intentions in code, not persisted build settings.
- Editor/TestSceneBuilder.cs: generates a primitive 200 x 200 m test area, player, camera, controls and build-scene entry when run in Unity. No resulting scene is committed. Warns about missing URP assignment instead of fully configuring it.

### Current blockers, errors and static-review risks

**Confirmed current blockers:** no importable Unity project, no enabled build scene, no render pipeline assets, no playable content, no APK/AAB. Unity/unity-editor, dotnet, adb and java were not found on PATH; no Unity installation was found in the inspected /opt locations. Therefore Unity compilation, package resolution, Play Mode, Android builds and device profiling were NOT RUN. No current compiler/runtime log exists from which actual Unity errors can be enumerated. This is not a zero-error result.

**Historical static findings, not runtime reproductions:**

1. MobileControls, PlayerInputHandler and PlayerMovement have no explicit relative update ordering. Input consumption can lag; one-shot input while paused can be lost before movement resumes. Define and test the input pipeline rather than inheriting historical order-independence claims.
2. Camera LateUpdate applies touch look without a game-state pause guard; timeScale alone does not stop Update/LateUpdate.
3. Ground detection accepts any nearby non-self collider, including a vertical surface. Test against wall-assisted airborne jumping and use ground normals/vertical-motion rules.
4. Extra fingers can replace existing joystick/look/run ownership. Focus loss and screen-safe-area handling need explicit behavior and tests.
5. Android configurator returns true even if Android target switching fails. Its allowedAutorotateTo* accesses are qualified under PlayerSettings.Android rather than the usual PlayerSettings API; treat these as suspected compile blockers requiring Unity verification if code is ever reused.
6. Fixed-size physics buffers can omit relevant results in dense scenes; camera minimum collision distance can still clip close obstacles. Reproduce and handle these cases.
7. No URP renderer/pipeline asset, graphics assignment, quality tiers, package lock or stable asset GUID metadata was committed.
8. Historical branding/namespaces are ApnaShehar, not Sheru Bhai. Do not silently restore the old product identity.

All requested gameplay beyond the deleted movement prototype is missing: motorcycle, NPC behaviors/dialogue, mission progression, economy, ownership/interiors, day/night, weather, save/load, streaming, settings and release packaging.

## 2. Proposed architecture (not implemented)

- Assets/SheruBhai/{Runtime,Editor,Tests,Scenes,Prefabs,Data,Art,Audio,UI}; third-party content isolated under Assets/ThirdParty.
- Runtime modules: Core, Input, Player, Interaction, Vehicles, NPC, Missions, Economy, Properties, World, Persistence and UI. Use namespace SheruBhai with responsibility-focused assemblies; Editor and test assemblies isolated from runtime builds.
- A single composition/bootstrap root owns service lifetimes; avoid duplicate persistent managers. Modules depend on narrow interfaces and typed events, not string names or repeated scene searches.
- ScriptableObjects hold tuning and content definitions (player, bike, missions, property, economy, weather and quality). Mutable runtime state and save DTOs stay separate from authored assets.
- Stable content/entity IDs connect missions, rewards and saves; no asset references or Unity instance IDs in serialized save data. Versioned save migrations, backup and corruption recovery are required.
- Bootstrap + MainMenu + one compact World initially. Separate village/town chunks and additive loading only once measurements justify them. Do not promise a huge map before a stable vertical slice.
- Input actions feed a single ordered input snapshot, shared by touch and editor controls. One interaction contract supports NPCs, bike and property prompts with distance/state validation.
- Blender-compatible original source assets (.blend and/or exported FBX/glTF as appropriate); import optimized runtime meshes into Unity. Track author, source, license, attribution and modification rights for every external asset before inclusion.
- Mobile baseline: URP forward rendering, restrained shadows, no unnecessary post effects, pooled effects/NPCs, LODs, compressed textures and limited active simulation. Bake static indirect lighting; make day/night direct light and ambient changes deliberate rather than relying on incompatible baked sun assumptions.

## 3. Eight-phase delivery roadmap

Each phase repeats: inspect current state → record bounded plan → implement and wire real content → run automated/static checks → run required Unity/device checks → fix defects → update setup/status/test evidence → commit and push the current branch. No phase is complete with a blocked mandatory acceptance test. Static checks never substitute for Unity compilation or device testing.

### Phase 1 — Reproducible Unity/URP foundation

**Deliver:** Pin an available Unity 6 LTS patch and compatible packages; establish Sheru Bhai naming, folder/assembly boundaries, Unity ignore rules and .meta tracking. Create URP pipeline/renderer and Android quality configuration, Bootstrap/MainMenu/TestArea scenes, composition root, configuration assets and setup/build validation. Add Unity Test Framework and test assemblies immediately, not at the end. Configure landscape, Input System, IL2CPP/ARM64 and provisional package identifier; finalize API/device support against the chosen editor and distribution requirements. Document editor/module installation and package resolution. Never commit secrets or signing keys.

**Acceptance:** Fresh clone imports with no compiler errors; URP renders without pink materials; one bootstrap/service set; scenes included; EditMode smoke tests pass; development APK launches on a declared baseline Android device. Record exact editor/package versions and device details.

**Gate:** Requires Unity Editor + Android SDK/NDK/OpenJDK modules and a device. No gameplay expansion until the foundation gate passes.

### Phase 2 — Playable third-person character and mobile controls

**Deliver:** Camera-relative walk/run, grounded jump/gravity, slope/step behavior, acceleration/deceleration, orbit camera obstruction handling, placeholder original character and integrated animation. Multi-touch move/look/run/jump/interact, UI pointer ownership, safe area, pause/resume and focus-loss reset. Tune data via ScriptableObjects; keyboard/mouse remains a development fallback.

**Acceptance:** Player prefab wired into TestArea; no airborne repeat jump, wall-ground exploit, stuck touch or camera self-collision. Simultaneous move/look/action works on device; speeds do not depend on frame rate; pause freezes gameplay input. PlayMode and device evidence required.

### Phase 3 — Compact original village and town world

**Deliver:** One connected, bounded walkable slice: village homes, fields, road and a small market/town block. Modular original/licensed placeholders, colliders, spawn/safe recovery points, landmarks and interaction anchors. Establish material/texture budgets, LODs, lighting and visibility boundaries; record asset provenance. Provide navigation-ready geometry for later NPCs.

**Acceptance:** Complete on-foot route between village and market without falling through geometry or getting trapped; consistent scale; valid spawn/recovery; no missing references/materials. Measure memory, draw calls and frame time on the baseline device before increasing map scope.

### Phase 4 — Motorcycle vertical slice

**Deliver:** One original motorcycle prefab with tuned physics, steering, acceleration, braking/reverse policy, speed-based lean, low-speed stabilization, wheel visuals, sound and vehicle camera. Interaction-based mount/dismount, safe exit-space checks, dedicated touch controls and recovery from overturn/out-of-bounds. Character and bike input are mutually exclusive.

**Acceptance:** Mount → ride village-to-market → brake → dismount on real device. Verify collisions, slopes, high-speed behavior, blocked exits, repeated mounting and pause/resume; no duplicated player/camera/audio listener. Profile fixed-step physics cost.

### Phase 5 — NPCs, missions and economy

**Deliver:** Distance-limited NPC spawning/pooling and navigation, simple schedules/idle behaviors, dialogue/interaction UI and data-driven missions. Implement at least three original activities covering delivery, conversation and location travel. Wallet, transaction validation, rewards and purchase foundations with explicit mission states and stable IDs. Minimal real HUD/objective UI accompanies these systems now.

**Acceptance:** Three activities playable end to end using on-foot and bike travel; rewards granted exactly once; insufficient funds and repeated interactions handled correctly; blocked routes recover safely. Automated mission/transaction state tests plus device interaction tests. No fake balances or hardcoded success screens.

### Phase 6 — Persistence, home ownership and living world

**Deliver:** Versioned file-based save/load with temporary-write promotion, last-known-good backup, migration policy and invalid-data validation. Persist player safe pose, bike, wallet, mission progress, property ownership and world clock/weather. Add one purchasable usable home with entry/exit/sleep/save interaction. Day/night lighting, timed weather transitions, lightweight pooled rain and bounded ambient audio.

**Acceptance:** Save → exit/relaunch → restore meaningful state on device; test missing/truncated/corrupt saves, backup recovery, migrations, app suspension and repeated rewards across reload. Property spending/ownership remains consistent. Weather and time changes do not break visibility, interiors or performance.

### Phase 7 — Presentation, accessibility and Android optimization

**Deliver:** Polish existing menus/HUD/dialogue, settings, touch layout, typography, audio mixing, character/bike animation and original branding. Add objective navigation/minimap if within measured budget. Implement persisted sensitivity/graphics/audio settings and low/medium quality tiers. Optimize visible content, LODs, batching, pooling, texture compression, GC allocations, AI update frequency and load times using profiling evidence.

**Acceptance:** Define supported device matrix and test a repeatable 20-minute route with NPCs, bike, missions, rain and time changes. Target 30 FPS (33.3 ms frame budget), report median/p95 frame times, sustained thermal behavior, memory and GC spikes; disclose loading spikes separately. No 30 FPS claim based only on targetFrameRate. Safe-area/UI readability and interruption tests pass across chosen aspect ratios.

### Phase 8 — Release candidate and distribution readiness

**Deliver:** Regression suite, clean-clone reproducible build instructions, version/build numbering, release build validation, signed ARM64 AAB/APK process, icon/splash/screenshots, attribution/legal/privacy materials matching actual game behavior and current distribution requirements. Keep private signing material outside Git. Record known issues and remaining scope honestly.

**Acceptance:** Unity compilation, EditMode/PlayMode suites, device mission/save/property/bike regressions and sustained performance gate pass. Test fresh installation, upgrade without save loss, offline launch and release-build behavior. Validate AAB through an authorized internal-testing track where available; store submission requires account access and explicit authorization. No assertion of store approval before actual approval.

## 4. Required manual/editor work and reporting

This environment can create source/configuration assets, editor builders, tests and documentation and use authenticated git/gh. It cannot currently execute Unity or attach an Android device. For each approved phase, automated scene generation may be provided, but generated scenes/prefabs must be opened, saved and verified by Unity before being called integrated/tested.

When Phase 1 is authorized, the external validation steps will be:
1. Install the selected Unity 6 LTS editor through Unity Hub with Android Build Support, SDK/NDK tools and OpenJDK.
2. Open the reconstructed project, allow package import, run its documented setup/validation entry point and save generated settings/assets/scenes with .meta files.
3. Resolve every Console compile/import error; run EditMode and PlayMode tests and retain test reports.
4. Build/install the development APK on a USB-debug-enabled supported phone; capture device model, Android version, logs and profiler results.
5. Return error logs and test evidence for fixes/review. Do not proceed past a required gate on assumption.

Future status entries must distinguish Implemented, Static checks passed, Unity compile passed, PlayMode tested, Device tested and Blocked. Historical syntax-check claims are not current test runs.

## 5. Decision pending

Wait for the user to authorize a specific phase. Recommended next instruction: “Start Phase 1.” No old project files have been restored and no game implementation has begun during this audit.
