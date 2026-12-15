# Sheru Bhai — Android Build & Testing Instructions

## Prerequisites

1. **Unity Editor:** `6000.0.32f1` (exact version in `ProjectSettings/ProjectVersion.txt`).
2. **Unity Modules (via Unity Hub):**
   - Android Build Support
   - Android SDK & NDK Tools
   - OpenJDK
3. **Android Device (for real-device QA & FPS profiling):**
   - Android 8.0+ (API 26 minimum; API 34 target)
   - ARM64 (`arm64-v8a`) CPU
   - USB Debugging enabled (`adb devices`)

---

## 1. Open Project & Verify Zero Console Errors

1. Clone/checkout the repository and open the root folder in **Unity Hub (`6000.0.32f1`)**.
2. Allow Unity Package Manager to resolve `Packages/manifest.json` (URP `17.0.3`, Input System `1.11.2`, uGUI `2.0.0`, Test Framework `1.4.5`).
3. Confirm the Console shows **0 compile errors**.

---

## 2. Run Pre-Release Audit & Automated Unity Tests

1. **Pre-Release Project Audit:**
   - Unity Menu: **Sheru Bhai → Android → Pre-Release Project Audit**
   - Confirms build scenes, 3 quality tiers, Android package ID, `SaanjhValley` world, shops, 6+ missions, life settings, and branding icons.
2. **Test Runner (`Window → General → Test Runner`):**
   - Click **EditMode → Run All** (`FoundationTests`, `PlayerStateTests`, `WorldDefinitionTests`, `MotorcycleStateTests`, `NpcAndLifeSimulationTests`, `MissionEconomyProgressionTests`, `SaveInventorySettingsTests`, `Phase8OptimizationReleaseTests`, `Phase1FoundationTests`).
   - Click **PlayMode → Run All** (`FoundationPlayTests`, `Phase1FoundationPlayTests`, `PlayerControllerTests`, `WorldRouteTests`, `MotorcyclePlayTests`, `NpcLifeSimulationPlayTests`, `Phase6MissionsPlayTests`, `Phase7UiInventorySavePlayTests`, `Phase8ReleasePlayTests`).
   - Phase 2 controller notes: `PlayerStateTests` now also covers the camera distance range; `PlayerControllerTests` adds the RUN touch button, camera zoom (range/gating), two-finger pinch and safe-area/tap-target checks across 16:9 / 19.5:9 / 20:9 / 16:10. To verify Animator-driven animation, run **Sheru Bhai → Animation → Build Player Animator** once before Play Mode (it writes `Assets/Game/Animations/Player/*` and assigns the controller to `Resources/PlayerDefinition.asset`); without it the placeholder procedural animation runs.
3. **Bake Native Terrain & Occlusion Culling (Recommended before release builds):**
   - Open `Assets/Game/Scenes/SaanjhValley.unity`.
   - Run **World → Materialize Saanjh Valley in Scene** and **World → Bake Occlusion Culling** (`Assets/Game/Editor/WorldSceneTools.cs`), then save the scene.

---

## 3. Build Testing APK (Development / QA)

### Via Unity Editor Menu
- Click **Sheru Bhai → Android → Build Testing APK**
- Output: `Builds/Android/SheruBhai-v1.0.0-test.apk`

### Via Command Line (CI / Headless Unity)
```bash
Unity -batchmode -nographics -quit \
  -projectPath /path/to/cuddly-octo-sniffle \
  -buildTarget Android \
  -executeMethod SheruBhai.Editor.AndroidReleaseBuilder.BuildTestingApk \
  -logFile Builds/Android/apk-build.log
```

### Install & Run on Android via ADB
```bash
adb install -r Builds/Android/SheruBhai-v1.0.0-test.apk
adb shell monkey -p com.sherubhai.game -c android.intent.category.LAUNCHER 1
adb logcat -s Unity
```

---

## 4. Build Release Android App Bundle (AAB for Google Play)

1. Configure your release keystore in **Edit → Project Settings → Player → Android → Publishing Settings** (do **not** commit keystore files or passwords into Git).
2. Click **Sheru Bhai → Android → Build Release AAB** (or via CLI):
```bash
Unity -batchmode -nographics -quit \
  -projectPath /path/to/cuddly-octo-sniffle \
  -buildTarget Android \
  -executeMethod SheruBhai.Editor.AndroidReleaseBuilder.BuildReleaseAab \
  -logFile Builds/Android/aab-build.log
```
3. Output: `Builds/Android/SheruBhai-v1.0.0-release.aab` (ARM64 IL2CPP, API 26–34, landscape-only, minimal permissions).

---

## 5. Multi-Resolution & Performance Verification Checklist

- Test on **16:9 (1280×720)**, **19.5:9 notched phone (2340×1080)**, **20:9 phone (2400×1080)**, and **16:10 tablet (1920×1200)** using Unity Device Simulator and physical Android hardware.
- Verify **Low / Medium / High** presets in **Settings** and measure real FPS using Unity Profiler (`adb forward tcp:34999 localabstract:Unity-com.sherubhai.game`) and `GameManager.Instance.Performance.Summary()` against the **30 FPS target** on mid-range Android devices.
- Verify Save → force-close app → relaunch → **Continue** restores player position, rotation, ₹ wallet, inventory, missions, time, and needs accurately.
