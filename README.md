# APNA SHEHAR — Indian Open World Life Simulator

Original Android 3D open-world life simulation built with **Unity 6 LTS (URP)** and **C#**.
Single-player, offline-first.

> This repository contains the Unity project (Assets, Packages, ProjectSettings).
> See `DEVELOPMENT_STATUS.md` for the live feature status and next milestone.

---

## 1. Requirements

| Tool | Version |
|---|---|
| Unity | **6000.0 LTS (Unity 6)** with modules: **Android Build Support + Android SDK & NDK + OpenJDK** |
| Unity Hub | Latest (manages the above modules) |
| IDE | Visual Studio 2022 / Rider / VS Code with C# support |
| Device (testing) | Android 8.0+ phone with USB debugging, or any Android emulator |

Install the Android modules through **Unity Hub → Installs → (your Unity 6) → Add modules → Android Build Support**.

## 2. First-time setup

1. Clone/open this repository as a Unity project (Unity Hub → *Add* → select repo root → open with Unity 6).
2. Let Unity import packages (URP, Input System, uGUI) — first import takes a few minutes.
3. In the menu bar run **`Apna Shehar → Step 1 - Configure Android && Input`**
   - Sets *Active Input Handling* to **Both** (required — the game reads Input System devices).
   - Switches the active platform to **Android**, sets the application id
     `com.apnashehar.game`, IL2CPP, ARM64+ARMv7, landscape-only.
   - ⚠ If keyboard/touch does not respond afterwards, **restart the Unity Editor once**.
4. Run **`Apna Shehar → Step 2 - Build Test Scene`** — generates
   `Assets/_Project/Scenes/TestArea/TestArea.unity` (ground, road, blockout
   buildings, trees, light, player, camera, mobile controls) and adds it to
   Build Settings.
5. Press **Play**.

## 3. Controls

### In the Unity Editor
| Action | Input |
|---|---|
| Move | `W A S D` / arrow keys |
| Look | Hold **right mouse button** and drag |
| Jump | `Space` |
| Run | Hold `Shift` |
| Interact | `E` (hook exists; interactions arrive in a later phase) |

The on-screen joystick/buttons are also visible in the Editor and work with the
**left mouse button** (drag the joystick, click the buttons) if you want to preview touch UI.

### On Android
- Bottom-left **joystick** — move (camera-relative).
- Drag on the **right half of the screen** — look around.
- **JUMP** / **RUN** (hold) / **USE** buttons, bottom-right.

## 4. Project structure

```
Assets/
  _Project/
    Art/            Characters, Vehicles, Buildings, Environment, Materials, Textures
    Animations/
    Audio/          Music, SFX
    Prefabs/
    Scenes/         MainMenu, City, Village, TestArea
    Scripts/
      Core/         GameManager, EventManager, GameBootstrapper
      Player/       PlayerInputHandler, PlayerMovement, PlayerCameraFollow
      Vehicles/     (Phase 4)
      NPC/          (Phase 5)
      Missions/     (Phase 5)
      World/        (Phase 6: day/night, weather, world manager)
      UI/           MobileControls (+ menus/HUD later)
      SaveSystem/   (Phase 6)
      Utilities/
      Editor/       TestSceneBuilder, AndroidProjectConfigurator (editor-only)
    ScriptableObjects/
    UI/
  ThirdParty/       Third-party assets stay here — never mixed with _Project
Packages/           manifest.json (URP 17, Input System 1.11, uGUI)
ProjectSettings/
```

## 5. Architecture rules

- **No giant GameManager.** Each system owns its responsibility and talks to
  others through `EventManager` (see `GameEvents` for names).
- **Data-driven:** missions, config and content use ScriptableObjects (from Phase 5).
- **Modular scenes:** keep the playable world small; expand with additive
  loading only when a system exists to manage it.
- **Mobile-first:** target stable 30 FPS on the minimum device; prefer baked
  lighting, LODs, object pooling and texture compression over real-time effects.

## 6. Building for Android

Full step-by-step guide (test APK → signed release → Google Play / Play
Protect reality check): **[BUILD_AND_RELEASE.md](BUILD_AND_RELEASE.md)**.

1. `File → Build Settings → Android` (already switched by Step 1).
2. Development build: **Build** → `.apk`.
3. Release: switch to **App Bundle (AAB)** (`EditorUserBuildSettings.buildAppBundle`),
   sign with your keystore in *Project Settings → Publishing Settings*.
4. Landscape orientation and offline operation are pre-configured; no server or
   Firebase is required for the MVP.

## 7. Documentation

- `README.md` — this file: setup and structure.
- `DEVELOPMENT_STATUS.md` — completed / in-progress / pending features,
  known bugs, next milestone. **Update it every milestone.**
