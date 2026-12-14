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
