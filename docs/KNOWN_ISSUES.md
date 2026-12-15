# Sheru Bhai — Known Issues & Pending External Validation Report

Date: 2026-12-14

## 1. Environment-Blocked Verification (Critical — Must Run Before Store Release)

This repository was developed and statically audited in a headless Linux sandbox without Unity Editor (`6000.0.32f1`), Android SDK/NDK, or a connected Android device. Consequently, the following items are **NOT RUN** and **MUST** be executed in Unity/Android before declaring release sign-off:

1. **No APK or AAB binary has been generated in this sandbox.** `Assets/Game/Editor/AndroidReleaseBuilder.cs` provides one-click Editor menu & CLI build commands (`BuildTestingApk`, `BuildReleaseAab`), but producing the actual `.apk` and `.aab` artifacts requires Unity `6000.0.32f1` with Android Build Support installed.
2. **Unity C# compilation & EditMode/PlayMode Test Runner have not executed.** All 90 C# files pass full tree-sitter C# grammar parsing and static reference/GUID checks, but compiler/runtime verification in Unity `6000.0.32f1` is still required.
3. **Android 30 FPS performance has not yet been measured on physical hardware.** All performance optimizations (3 URP quality tiers, static world batching, non-solid shadow culling, NPC distance AI LOD, UI row object pooling, cached HUD markers, throttled HUD/MiniMap ticks, `PerformanceMonitor`) are implemented, and real FPS must be measured on mid-range Android devices before claiming 30 FPS compliance.
4. **Native scene Terrain materialization & static Occlusion Culling bake are pending.** `SaanjhValley.unity` builds its terrain and world deterministically at runtime via `WorldBootstrap`; running **World → Materialize Saanjh Valley in Scene** and **World → Bake Occlusion Culling** inside Unity Editor is recommended to enable baked occlusion culling in release builds.

## 2. Known Gameplay & Technical Limitations

- **Procedural visual geometry:** Characters, NPCs, Raahi 125 motorcycle, and Saanjh Valley buildings are built from articulated Unity primitives sharing original procedural textures and URP Lit materials for predictable low draw calls and zero third-party license risk. Higher-detail custom 3D meshes can be swapped into `PlayerAvatar`, `NpcVisual`, `MotorcycleVisuals`, and `ModularBuilding` without changing gameplay code.
- **Unicode Rupee glyph (`₹`) rendering:** Currency strings use `\u20B9` (`₹`) rendered with Unity's `LegacyRuntime.ttf`. On some custom Android ROMs or minimal Linux fonts lacking U+20B9, verify the `₹` glyph renders cleanly in the APK; if a target device font omits it, swap `UIManager` to a bundled open-license Devanagari/Latin font (e.g., Noto Sans) or TextMeshPro SDF asset.
- **Android Keystore signing:** Release `.aab` uploads to Google Play require configuring a developer signing keystore locally in Unity Publishing Settings (intentionally omitted from Git for security).
- **Single local save slot:** The checksummed Android save system currently maintains one primary save (`foundation-save.json`) plus one automatic rollback backup (`foundation-save.json.bak`). Multiple manual save slots can be added cleanly on top of `SaveManager` in a future update.
- **Unity `UnityPlayerGameActivity` vs `UnityPlayerActivity`:** `Assets/Plugins/Android/AndroidManifest.xml` targets Unity 6's `UnityPlayerGameActivity` (default in Unity 6000.0). If you switch Player Settings → Application Entry Point to legacy `Activity`, update the manifest activity class name to `com.unity3d.player.UnityPlayerActivity`.

---

## 3. Phase 0 technical-audit findings (2026-12-15)

Static inspection only (no Unity/Android in sandbox). All 7 validator suites pass (`validate_foundation` 93 C# parsed, 53 serialized files, 1143 checks). Findings below are **not** compiler-verified; each cites file evidence.

### 3.1 Compilation / dependency risks (cannot be proven without Unity)
- **No Unity compile, Test Runner run, or build has ever been executed for Phases 1–8.** 93 C# files pass tree-sitter parsing and a cross-file namespace/using heuristic (0 missing-usings found; 0 `UnityEditor` references in `Assets/Game/Scripts`), but real API signature errors cannot be ruled out. `packages-lock.json` is absent by design until Unity resolves packages.
- `Assets/Game/Editor/FoundationSetup.cs` uses `pipeline.msaaSampleCount`, `pipeline.renderScale`, `pipeline.shadowDistance`, `pipeline.supportsCameraDepthTexture`, `pipeline.supportsCameraOpaqueTexture`, `EditorUtility.CopySerialized` — verify against URP 17.0.3 API during the external gate (comments note setters are internal for main/additional light modes, handled via `SerializedObject`).
- `ProjectSettings/ProjectSettings.asset` is a minimal 1.5 KB file (no `m_BuildTargetGraphicsAPIs`, `scriptingDefineSymbols`, `managedStrippingLevel`, keystore fields). Unity normally rewrites/normalises these on import; `FoundationSetup` sets graphics API to OpenGL ES 3 in code. Expect Unity to add fields; review and commit them after external import.
- `Assets/Game/Scripts/UI/UIManager.cs:84` calls `uiInput.AssignDefaultActions()` — confirm this exists on `InputSystemUIInputModule` in Input System 1.11.2.

### 3.2 Missing / broken references and data inconsistencies
- **Shop ids missing from `ItemCatalog`** (fall back to generic “Carried item”): `masala_biscuits` (KiranaShop), `road_water`, `spare_bulb`, `workshop_chai` (GarageShop). Catalog has names intended for them (`parle_biscuits`, `rider_water`, `headlight_bulb`, `garage_chai`) and other unused entries (`tea`, `water`, `rice`).
- **12-slot inventory not enforced in data:** `InventoryPanel.SlotCapacity = 12`, but `PlayerInventory.TryAdd` only enforces `MaxStack = 99` per id; >12 distinct item ids would be invisible in the UI. Fix in Phase 9.
- **Stale in-world strings:** `World/WorldBootstrap.cs:226` fuel pump says “Vehicle fuel transactions are not enabled before the vehicle phase” (motorcycle now exists); `:195` garage workshop says “workshop repairs come in a later phase”; `World/ModularBuilding.cs:36` house notice says “Property ownership arrives in a later phase”.
- **Scene order drift:** `Editor/AndroidReleaseBuilder.cs` `BuildScenes` lists `Bootstrap, MainMenu, SaanjhValley, TestArea`, while `ProjectSettings/EditorBuildSettings.asset` (and `FoundationSetup`) order `Bootstrap, MainMenu, TestArea, SaanjhValley`. Scene 0 is `Bootstrap` in both; align them.
- **`FoundationSetup` auto-configuration overwrites committed Phase 8 settings:** `[InitializeOnLoad]` `FirstImport()` runs `Configure()` on the first domain load of every Editor session. `Configure()` writes Phase-1/2-era values: only 2 pipelines (Low for tier 0, Medium for all other tiers — **Mobile High loses `MobileHighURP`**), low `renderScale 0.8` / `shadowDistance 20` / `lodBias 0.7` (vs committed 0.75 / 18 / 0.65), `anisotropicFiltering = Disable`, `skinWeights = TwoBones` on all tiers, `Time.maximumDeltaTime = 0.1` (vs committed `0.0666667` in `TimeManager.asset`), `Android.targetSdkVersion = Auto` (vs committed 34), `EditorUserBuildSettings.buildAppBundle = false`. **Must be fixed or disabled before opening the project in Unity** to avoid silently reverting Phase 8 configuration.
- **Docs/README drift:** `README.md:23` says player position/inventory/pickups/door state are not persisted (position + inventory + missions are persisted since Phase 7; pickups/doors are still not); `README.md:161` says physics catch-up is 0.1 s (committed is 0.0667 s); `README.md:140` calls the controls tutorial part of Phase 2 content (it lives in TestArea only); `docs/KNOWN_ISSUES.md:10` and PHASE_8 say “90 C# files” (actual 93: 74 runtime + 3 editor + 16 test).

### 3.3 Systems incomplete or unused (not bugs, tracked as scope)
- **Home ownership / property** — `ModularBuilding` notice only; no purchase flow, no owned-state persistence. `village.house.w0` is always “Sheru’s Home”, free sleep/freshen.
- **Fuel, vehicle repair/upgrade, tool-item consumption** — fuel pumps are info-only; `engine_oil`, `puncture_kit`, `headlight_bulb` (or id variants) are buyable but have no use; Raahi Garage workbench is info-only.
- **Weather** — `Clear / Haze / Overcast` only; no rain particles, no wet surfaces (`World/WeatherModel.cs`).
- **Needs** — `PlayerNeeds.Status` and hunger/thirst values are display-only; only Energy affects movement (`SpeedMultiplier`); no other gameplay penalty for hunger/thirst.
- **Audio** — `AudioManager.PlayMusic` and `PlayEffect` have **no callers**; only `WorldEnvironment` ambience and `MotorcycleAudio` produce sound. UI/purchases/pickups/doors have no SFX.
- **Persistence gaps** — door open state, pickup-taken state, weather, shop ledger/history and multiple save slots are not saved (see `SaveData` v1).
- **HUD/tests using `NeedsStatus`** — no callers.
- **Empty folders by design:** `Assets/Game/Animations`, `Art/Characters`, `Art/Props`, `Art/Vehicles`, `Prefabs/NPCs`, `Prefabs/UI`, `ThirdParty` contain only `.gitkeep`; characters/NPCs/UI are generated procedurally in code. Not an error, but these are the intended homes for future real assets.

### 3.4 Android compatibility review (static)
- Package `com.sherubhai.game`; ARM64 only; IL2CPP; min API 26 / target 34 (committed); optimized frame pacing; landscape-only; Input System only; 0 permissions in `Assets/Plugins/Android/AndroidManifest.xml`; `UnityPlayerGameActivity` (Unity 6 default).
- 3 quality tiers committed (`Mobile Low/Medium/High`) with matching URP assets and Android default tier = Medium (`QualitySettings m_PerPlatformDefaultQuality.Android = 1`).
- World textures (6) and branding PNGs (2) have Android ETC2 overrides via `.meta` / `WorldTextureImport`. Audio is 16 kHz mono PCM WAV (generated).
- Risks to verify on device: `₹` glyph in `LegacyRuntime.ttf`; actual 30 FPS and thermal behaviour; touch safe-area on notched devices; startup time of runtime-built world (Terrain + 54 trees + 21 lights + NavMesh + 5 NPCs); memory of static batching; OpenGL ES 3 only (FoundationSetup sets GLES3; `ProjectSettings.asset` has no explicit API list).
- No obfuscation/stripping config beyond `stripEngineCode: 1`; IL2CPP build size and startup not measured.

### 3.5 Duplicates / structure
- No duplicate class names across the 93 files; namespaces group cleanly (`SheruBhai.Core`, `.Player`, `.CameraSystem`, `.Interaction`, `.Vehicle`, `.World`, `.NPC`, `.Mission`, `.Economy`, `.Inventory`, `.SaveSystem`, `.UI`, `.Audio`, `.Editor`, `.Tests`).
- Folder structure matches the documented architecture; only `Assets/Game/ScriptableObjects/` holds a single tuning asset (`PlayerControllerSettings.asset`) while most data lives under `Resources/` — acceptable, just note for new assets.
- Legacy single-item `ShopInteractable` is still used for world stalls (tea/water/rice) alongside `ShopCatalogInteractable` — intentional two paths, consider unifying in a later cleanup.

---

## 4. Phase 1 foundation pass — open items (2026-12-15)

Static validators pass (101 C# files, 54 serialized files, 1304 checks; 7 suites OK). Nothing below has been verified in Unity.

- **Unity import/compile not run.** The new `GameBootstrap`, `GameStateController`, `Localization`, `LanguagePanel`, `CreditsPanel`, `LoadingScreen`, rewritten `UIManager`/`GameManager` and `FoundationSetup` changes pass tree-sitter parsing and cross-reference checks only. Confirm 0 compile errors on import.
- **Unity version of `UIManager.cs`** was authored without the Editor; verify `LogoRect`/`BuildLogoTexture` rendering, the 760×640 menu card fit on 16:9 / 19.5:9 / 20:9 / 16:10, and that button captions do not overflow at larger font sizes.
- **`SceneManagerController` Loading staging** uses `LoadSceneAsync` with `allowSceneActivation = false`; verify on device that loading `SaanjhValley` (runtime-built Terrain/NavMesh/NPCs) never stalls at 0.9 progress, that `loadingScreenMinSeconds` (0.6 s) feels right, and that `IsLoading` stays true until activation. `FoundationSettings.loadingScene` must keep matching `Assets/Game/Scenes/Loading.unity`.
- **`FoundationSetup` no longer auto-applies configuration.** On first import in Unity, the committed `Mobile*.asset` files may still be reserialized by URP; run **Sheru Bhai → Foundation → Validate Foundation** and only run **Apply Project Configuration** if the audit reports missing/outdated assets (it rewrites the three URP pipeline assets and the five-scene build list).
- **`CheckConfiguration()` adds a warning log** when something is missing; it is read-only and runs once per Editor session (`SessionState`).
- **Text-only localisation.** The `Language` button switches English / Roman-Hindi menu strings stored in `Localization.cs`; there is no Devanagari font yet and gameplay/HUD strings remain English. Full Hindi follows `docs/DEVELOPMENT_ROADMAP.md` Phase 11.
- **`TestArea.unity`/`SaanjhValley.unity` direct Play** still self-bootstrap through `GameManager.EnsureBootstrap`; if `Loading.unity` is entered directly, `LoadingScreen.Start` calls `BootInitial()` to continue to the main menu — verify in the Editor.
- **`validate_foundation.py` cross-reference check** is heuristic (regex over test calls `game.<Service>.<Method>()`); it cannot replace the C# compiler.

---

## 5. Phase 2 player controller / mobile camera pass — open items (2026-12-15)

Static validators pass (103 C# files, 54 serialized files, 1348 checks; 7 suites OK). Nothing below has been verified in Unity.

- **Unity import/compile not run.** The new `PlayerAnimatorDriver`, `PlayerAnimationSetup`, zoom changes in `InputManager`/`ThirdPersonCamera`/`PlayerControllerSettings`, the HUD RUN button and pinch logic pass tree-sitter parsing and cross-reference checks only. Confirm 0 compile errors on import.
- **Animator generator not executed.** `Sheru Bhai → Animation → Build Player Animator` has never run. In Unity, run it once, review the generated `Assets/Game/Animations/Player/*.anim` + `PlayerAnimator.controller`, commit them (and their `.meta` files), and confirm the Animator idle/walk/run/sprint/jump/fall/land transitions look correct on the placeholder rig. Until then `PlayerDefinition.animatorController` is `{fileID: 0}` and `ProceduralCharacter` animates the joints procedurally as documented.
- **Generated clips drive the placeholder's joint names** (`Hips/Torso/...`, flat joint transforms built in `ProceduralCharacter.Build`). If the joint hierarchy names change, regenerate. These are placeholder clip poses, not mocap; a proper skinned rig/mocap pass remains Roadmap Phase 13.
- **Zoom/pinch feel unverified on device.** Desktop wheel normalisation assumes 120/notch (Windows) or ~1.0/notch (other platforms); pinch gain `5f` and `zoomStep = 1.2` need a physical Android check and may be retuned in `PlayerControllerSettings.asset`.
- **RUN button placement** (reference 1280×720: `(-207, 190)`) needs a visual check against the mini-map/safe-area on 19.5:9/20:9 notched devices — the PlayMode safe-area test only asserts the buttons stay inside the safe area and are ≥44 px, not that they never cover the mini-map on the shortest 16:9 layout.
- **Vehicle mode** still ignores the user zoom offset (camera distance remains the vehicle speed-based `Lerp(4.5, 5.6)`); the zoom offset persists across mount/dismount.
- **Existing Phase 2 placeholder note still applies:** no external character mesh/animations are bundled; `ProceduralCharacter` is an original primitive rig.
