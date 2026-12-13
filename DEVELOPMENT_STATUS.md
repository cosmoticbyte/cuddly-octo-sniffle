# APNA SHEHAR — Development Status

> Maintained per project rule 14. Update this file at the end of every milestone.

**Last updated:** 2026-12-13 (post-review revision)
**Current phase:** Phase 1 (Project Setup) complete → Phase 2 (Player Prototype) code-complete and reviewed; **awaiting in-editor verification before Phase 3**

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
  - `EventManager` / `GameEvents` — typed static event hub; resets on play-mode load
    so stale subscribers cannot survive domain-reload-off sessions.
  - `GameBootstrapper` — auto-creates GameManager + MobileControls **only when no
    scene instance exists** (FindFirstObjectByType guard), 30 FPS Android target,
    vsync off, screen-awake.
- [x] **Phase 2 — Player prototype (code complete)**
  - `PlayerInputHandler` — keyboard/mouse (editor) + touch (Android) merged input.
  - `PlayerMovement` — CharacterController locomotion: camera-relative walk/run,
    jump with gravity, **corrected ground check** (feet-level overlap query that
    ignores the player's own body), optional Animator hooks.
  - `PlayerCameraFollow` — orbit camera: smooth follow, pitch clamp, wall collision
    via non-alloc sphere cast that **filters out the player's own collider**,
    adjustable sensitivity + distance (settings hooks).
  - `MobileControls` — runtime overlay UI: joystick, JUMP/RUN/USE, drag-to-look,
    raw touch + mouse fallback, no EventSystem dependency.
- [x] **Full feature review (this revision)** — see "Review log" below; 4 defects
  found and fixed; static test suite passes.

## 🚧 In progress

- [ ] **Phase 2 — verification inside Unity**: compile, enter Play Mode, tune
  movement/camera feel, first Android device run (Steps 7–10 of the master plan).
  **Do not start Phase 3 until this passes** (rule: current feature must work
  before moving on).

## 📋 Review log (2026-12-13)

All 9 scripts re-read line-by-line; cross-file references, dependencies and
performance paths inspected. Defects found and fixed in this revision:

| # | Severity | Defect | Fix |
|---|---|---|---|
| 1 | **Critical** | `PlayerMovement.CheckGrounded` placed the check sphere 0.5 m above the feet (capsule hemisphere centre — never touches flat ground) **and** inside the player's own capsule, so `Physics.CheckSphere` always reported "grounded" → infinite mid-air jumps, capped fall speed | Feet-level check point + `OverlapSphereNonAlloc` (preallocated buffer) that skips any collider in the player's own hierarchy |
| 2 | **Critical** | Camera collision `SphereCast` starts inside the player's own capsule → an initial-overlap hit at distance 0 would pin the camera inside the player's head | `SphereCastNonAlloc` with preallocated buffer; hits belonging to the target hierarchy filtered out; closest remaining hit wins |
| 3 | **Medium** | `GameBootstrapper` (execution order −1000) checked only `Instance == null`, but scene instances' `Awake` runs *later* → it spawned default `MobileControls`/`GameManager` and the scene's configured instance destroyed itself, silently dropping inspector settings | Guard now also does `FindFirstObjectByType<T>() == null` before creating anything |
| 4 | **High (rendering)** | URP package installed but no pipeline asset assigned (project not created from URP template) → all URP Lit materials would render **magenta**; `LoadOrCreateMaterial` also never upgraded existing materials when the pipeline changed | Materials now pick the shader matching the **active** pipeline (`GraphicsSettings.currentRenderPipeline`) and self-heal on re-run; Step 2 logs exact one-time URP setup instructions when no pipeline is assigned |
| 5 | Low | `EventManager` statics survive play sessions when domain reload is disabled → stale subscribers | `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` reset |

Also verified during review: no runtime `UnityEditor` references (assembly
boundary clean), no per-frame heap allocations after fixes (physics buffers and
touch state are preallocated), one `AudioListener` per scene, no EventSystem
dependency, keyboard/mouse correctly overrides touch when active, jump press
consumed exactly once regardless of script update order.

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

## 🧪 Test results (2026-12-13)

| Test | Tool | Result |
|---|---|---|
| C# syntax of all 9 scripts | tree-sitter C# grammar | **PASS** (0 errors) |
| Cross-file API consistency (every cross-file member usage matches a declaration; namespaces resolve) | custom checker | **PASS** |
| `Packages/manifest.json` validity | Python json | **PASS** |
| Unity editor compile | — | **NOT RUN** — Unity not installed in this sandbox (rule 8: not claimed) |
| Play Mode / device tests | — | **NOT RUN** — requires Unity; blocking gate for Phase 3 |
| Unity Test Framework unit tests | — | **None exist** — UTF requires putting runtime code into an asmdef (asmdefs cannot reference the predefined `Assembly-CSharp`); deferred as a deliberate structural change, tracked under Phase 7 |

## 🐞 Known issues / risks

1. **Unity is not installed in the current development sandbox** — scripts pass
   static checks but have **not** been compiled by the editor. First open in
   Unity 6 may still surface compile errors; fix before Phase 3 (rule 16).
2. **URP pipeline asset must be assigned once** (Step 2 logs the exact steps).
   Until then the scene renders with the built-in pipeline; re-running Step 2
   after assignment auto-upgrades all blockout materials to URP Lit.
3. Package versions in `Packages/manifest.json` (URP 17.0.3, Input System 1.11.2)
   target Unity 6000.0 LTS; pick the nearest available version if the Package
   Manager reports a mismatch for your exact editor build.
4. After running Step 1, **restart the Unity Editor** if Input System devices
   read as null (active-input changes apply on reload).
5. `MobileControls` draws rectangles (no sprites yet) — placeholder visuals by
   design; replace with proper UI art in Phase 7.
6. No animation clips exist yet (no art assets in repo); `PlayerMovement` runs
   fine without an Animator.
7. Editor API usages that could not be verified without Unity and are the most
   likely first-compile-fix items: `AndroidArchitecture` enum namespace,
   `PlayerSettings.defaultInterfaceOrientation` setter,
   `activeInputHandler` serialized property name. All are standard documented
   APIs; each is isolated to editor-only scripts.

## ▶️ Next development task

1. Open the project in Unity 6 LTS → let it import → run menu **Step 1**, then
   **Step 2** → follow the URP prompt if logged → press Play → verify: move,
   look, jump (**must NOT be able to jump mid-air**), run, wall collision
   (camera must not clip into the player), mobile UI with mouse.
2. Fix any compile errors that surface (rule 16), then test on a real Android
   device (development build, USB debugging).
3. Update this file; only then begin **Phase 3 — Environment**.

## 📎 Missing dependencies (manual, cannot be created here)

| Asset | Needed for | Source guidance |
|---|---|---|
| Unity 6 LTS + Android module | everything | Unity Hub |
| URP pipeline asset (1-time project setting) | correct rendering | created via Step 2 instructions |
| Character model + animations (idle/walk/run/jump) | Phase 2 polish | Original/licensed asset store item |
| Vehicle models & audio | Phase 4 | Original/licensed only |
| UI art (joystick, buttons, icons) | Phase 7 | Original/licensed only |
| Ambient SFX, music | Phase 7 | Original/licensed only |

All assets must be original or properly licensed (rule 18) — no copyrighted
characters, maps, logos, textures or music from existing games.
