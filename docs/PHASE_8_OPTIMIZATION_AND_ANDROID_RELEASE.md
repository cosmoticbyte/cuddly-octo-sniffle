# Phase 8 — Final optimization and Android release preparation

Date: 2026-12-14
Status: **Optimizations, Android configuration, bug audit, build tooling, tests and release docs implemented and statically validated; Unity Editor compilation, Test Runner, physical Android 30 FPS profiling, and APK/AAB generation remain PENDING external Unity/Android execution (no APK/AAB generated here).**

## 1. Performance optimizations implemented

| Area | Optimization Implemented | Files |
|---|---|---|
| **Draw calls & Batching** | Grouped static roads, road centre dashes, farm crop rows, irrigation tank, street-light poles and rural boundary fences into `StaticWorldBatch` combined via `StaticBatchingUtility.Combine` at runtime (alongside per-house `ModularBuilding` static batching). | `WorldBootstrap.cs`, `ModularBuilding.cs` |
| **Lighting & Shadows** | Automatically disabled `ShadowCastingMode` on non-solid decorative primitives (`!solid`) and far tree LOD canopies; configured 1-light URP SRP Batcher across all 3 presets (`512 / 1024 / 2048` shadow maps, `18 / 35 / 50 m` shadow distances). | `WorldGeometry.cs`, `ModularTree.cs`, `MobileLowURP.asset`, `MobileURP.asset`, `MobileHighURP.asset` |
| **Texture memory & Mesh/LOD** | Mobile Low sets `globalTextureMipmapLimit = 1` (half-res textures), `MSAA = Off`, `RenderScale = 0.75`, `lodBias = 0.65`; all world/branding PNGs use Android ETC2 compression; trees and buildings use `LODGroup` proxies. | `QualitySettings.asset`, `GameSettings.cs`, `Art/Textures/World/*.png.meta`, `Art/Icons/*.png.meta` |
| **Terrain & Camera** | `GameSettings.ApplySceneGraphics()` dynamically tunes `Camera.main.farClipPlane` (`155 / 200 / 245 m`) and `Terrain.activeTerrain` (`heightmapPixelError` `14 / 8 / 5`, `basemapDistance` `55 / 80 / 110`, `detailObjectDensity` `0.15 / 0.35 / 0.50`) on quality change and scene load. | `GameSettings.cs`, `GameManager.cs` |
| **NPC AI** | Distance-aware AI & animation LOD in `NpcController.Update()`: full rate `< 35 m` or while talking, `10 Hz` at `35–85 m`, `4 Hz` with visual limb animation skipped `> 85 m` while native C++ `NavMeshAgent` keeps moving. | `NpcController.cs` |
| **Object Pooling & UI Rendering** | Added bounded generic `ObjectPool<T>` and refactored `ShopPanel` & `MissionPanel` to pool & reuse UI rows (eliminating per-open `Destroy`/`new GameObject` GC spikes). Eliminated per-frame `FindObjectsByType` in `MobileHud.ResolveMarkerTarget`, throttled Objective Tracker & Mini-Map updates to `10 Hz`, and avoided redundant `Text.text` assignments (`SetText`). | `ObjectPool.cs`, `ShopPanel.cs`, `MissionPanel.cs`, `MobileHud.cs` |
| **Physics** | Reduced `Maximum Allowed Timestep` from `0.1s` to `0.0667s` (`TimeManager.asset`) alongside `m_AutoSyncTransforms: 0` and `m_ReuseCollisionCallbacks: 1` (`DynamicsManager.asset`) to prevent physics spiral-of-death on low-end CPUs. | `TimeManager.asset`, `DynamicsManager.asset` |
| **Audio** | Bounded 8-source SFX pool in `AudioManager`; fixed `WorldEnvironment` day/night ambience so it scales dynamically with `AudioManager.MusicVolume`. | `AudioManager.cs`, `WorldEnvironment.cs` |
| **Measurement** | Added zero-allocation `PerformanceMonitor` (`AverageFps`, `MinFps`, `AverageFrameTimeMs`, `Summary()`) owned by `GameManager` for real runtime FPS measurement on Android. | `PerformanceMonitor.cs`, `GameManager.cs` |

## 2. Android compatibility & release configuration

- **ProjectSettings (`ProjectSettings/ProjectSettings.asset`):**
  - Application Name: **Sheru Bhai** (`companyName: Sheru Bhai Studio`, version `1.0.0`, versionCode `1`)
  - Package Identifier: **`com.sherubhai.game`**
  - Orientation: **Landscape Left & Landscape Right ONLY** (`allowedAutorotateToPortrait: 0`)
  - Input: **Unity Input System (`activeInputHandler: 1`)** with safe-area multi-touch UI
  - Android Target: **IL2CPP**, **ARM64 (`arm64-v8a`)**, **Min SDK 26 (Android 8.0)**, **Target SDK 34 (Android 14)**, **Optimized Frame Pacing enabled**, **Engine Code Stripping enabled**
  - Permissions: **`forceInternetPermission: 0`**, **`forceSDCardPermission: 0`** + minimal `Assets/Plugins/Android/AndroidManifest.xml` declaring **0 unnecessary permissions**
  - Branding: Original 512×512 App Icon (`Assets/Game/Art/Icons/SheruBhaiIcon.png`) and 1024×512 Splash Logo (`Assets/Game/Art/Icons/SheruBhaiSplash.png`) wired cleanly via GUIDs
- **Release Automation (`Assets/Game/Editor/AndroidReleaseBuilder.cs`):**
  - **Sheru Bhai → Android → Pre-Release Project Audit**
  - **Sheru Bhai → Android → Build Testing APK**
  - **Sheru Bhai → Android → Build Release AAB**

## 3. Audit & bug fixes completed in Phase 8

1. Added missing 3rd quality tier (`Mobile High` + `MobileHighURP.asset`) so Low / Medium / High map 1:1 to real URP pipelines and quality levels.
2. Fixed per-frame `FindObjectsByType<NpcController>()` allocation inside `MobileHud.ResolveMarkerTarget`.
3. Fixed `WorldEnvironment` ambient day/night loop volumes ignoring `GameSettings.MusicVolume`.
4. Eliminated UI `Destroy`/`Instantiate` GC spikes in `ShopPanel` and `MissionPanel` via `ObjectPool<T>`.
5. Verified zero deprecated `FindObjectOfType`, zero `FindObjectsByType` inside `Update()`, zero missing `.meta` files, and 100% valid serialized GUIDs across all 90+ C# scripts and 53+ serialized Unity assets.

## 4. Deliverables summary

1. Updated Unity `6000.0.32f1` project (`Assets/`, `Packages/`, `ProjectSettings/`).
2. Complete original C# codebase across Core, Player, Camera, Interaction, World, Vehicle, NPC, Mission, Economy, Inventory, SaveSystem, Audio, UI, Editor & Tests.
3. All original textures, procedural audio, prefabs, ScriptableObjects, App Icon & Splash Screen assets.
4. `README.md` documentation.
5. `docs/BUILD_INSTRUCTIONS.md` (Testing APK & Release AAB steps).
6. `docs/KNOWN_ISSUES.md` (transparent list of environment-blocked validations & known limitations).
7. **Android APK & AAB:** Build pipeline ready (`AndroidReleaseBuilder.cs`); **binary `.apk` / `.aab` NOT generated in this sandbox** (requires Unity `6000.0.32f1` + Android SDK/NDK).
