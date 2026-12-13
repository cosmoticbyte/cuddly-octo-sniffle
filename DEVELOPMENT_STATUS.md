# APNA SHEHAR — Development Status

> Maintained per project rule 14. Update this file at the end of every milestone.

**Last updated:** 2026-12-13
**Current phase:** Phase 1 (Project Setup) complete → Phase 2 (Player Prototype) in progress

---

## ✅ Completed

- [x] **Phase 1 — Project setup**
  - Unity 6 LTS URP project skeleton in repo (`Packages/manifest.json` with URP 17.0.3,
    Input System 1.11.2, uGUI; `ProjectSettings/ProjectVersion.txt`; Unity `.gitignore`).
  - Full folder structure per spec §19 (`Assets/_Project/...`, `Assets/ThirdParty/`).
  - One-click configurator: `Apna Shehar → Step 1` (Active Input Handling = Both,
    Android target, `com.apnashehar.game`, IL2CPP, ARM64+ARMv7, landscape).
  - One-click test scene builder: `Apna Shehar → Step 2`
    (`Assets/_Project/Scenes/TestArea/TestArea.unity` — ground, road, blockout
    buildings, trees, directional light, ambient setup, player, camera, systems).
- [x] **Core systems**
  - `GameManager` — MainMenu/Playing/Paused states, pause time scale, event publish.
  - `EventManager` / `GameEvents` — typed static event hub (no cross-system coupling).
  - `GameBootstrapper` — auto-creates GameManager + MobileControls, applies
    30 FPS Android target, vsync off, screen-awake.
- [x] **Phase 2 — Player prototype (code complete)**
  - `PlayerInputHandler` — keyboard/mouse (editor) + touch (Android) merged input,
    single source of truth for move/look/jump/run/interact.
  - `PlayerMovement` — CharacterController locomotion: camera-relative walk/run,
    jump with gravity, ground check, smoothing rotation, optional Animator hooks
    (Speed/Grounded/Jump params, auto-disabled when absent).
  - `PlayerCameraFollow` — third-person orbit camera: smooth follow, pitch clamp,
    sphere-cast wall collision, adjustable sensitivity + distance (settings hooks).
  - `MobileControls` — runtime-built overlay UI: virtual joystick, JUMP/RUN/USE
    buttons, right-half drag-to-look, raw-touch reading (no EventSystem dependency),
    mouse fallback for editor testing.

## 🚧 In progress

- [ ] **Phase 2 — verification inside Unity**: compile, enter Play Mode, tune
  movement/camera feel, first Android device run (Steps 7–10 of the master plan).

## ⏳ Pending (by phase)

- **Phase 3 — Environment:** modular Indian town blockout → City/Village scenes,
  roads/sidewalks, shops, vegetation, baked lighting.
- **Phase 4 — Vehicles:** one vehicle (motorcycle) with WheelColliders, enter/exit,
  vehicle camera + audio, then scooter/hatchback/sedan.
- **Phase 5 — Gameplay:** NPC system (NavMesh, pooling), interaction framework,
  ScriptableObject mission system, rewards/economy, progression.
- **Phase 6 — World systems:** day/night cycle, weather, minimap, home/property
  interactions, save/load (versioned, corruption-safe — not PlayerPrefs).
- **Phase 7 — Polish:** audio manager, animation pass, UI menus (main menu,
  HUD, pause, settings), performance optimization (LOD, occlusion, pooling).
- **Phase 8 — Release:** device matrix testing, APK/AAB, icon, screenshots,
  Google Play materials.

## 🐞 Known issues / risks

1. **Unity is not installed in the current development sandbox**, so scripts have
   *not* been compiled by the editor yet. A static syntax check was run
   (tree-sitter C#), but the first open in Unity 6 may still surface compile
   errors — fix these before starting the next milestone (rule 16).
2. Package versions in `Packages/manifest.json` (URP 17.0.3, Input System 1.11.2)
   target Unity 6000.0 LTS; if the Package Manager reports a mismatch for your
   exact editor version, pick the nearest available version.
3. After running Step 1, **restart the Unity Editor** if Input System devices
   read as null (active-input changes apply on reload).
4. `MobileControls` draws rectangles (no sprites yet) — placeholder visuals by
   design; replace with proper UI art in Phase 7.
5. No animation clips exist yet (no art assets in repo); `PlayerMovement` runs
   fine without an Animator.

## ▶️ Next development task

1. Open the project in Unity 6 LTS → let it import → run menu **Step 1**, then
   **Step 2** → press Play → verify: move, look, jump, run, wall collision,
   mobile UI with mouse.
2. Fix any compile errors that surface (rule 16), then test on a real Android
   device (development build, USB debugging).
3. Update this file, then begin **Phase 3 — Environment** (modular town blockout).

## 📎 Missing dependencies (manual, cannot be created here)

| Asset | Needed for | Source guidance |
|---|---|---|
| Unity 6 LTS + Android module | everything | Unity Hub |
| Character model + animations (idle/walk/run/jump) | Phase 2 polish | Original/licensed asset store item |
| Vehicle models & audio | Phase 4 | Original/licensed only |
| UI art (joystick, buttons, icons) | Phase 7 | Original/licensed only |
| Ambient SFX, music | Phase 7 | Original/licensed only |

All assets must be original or properly licensed (rule 18) — no copyrighted
characters, maps, logos, textures or music from existing games.
