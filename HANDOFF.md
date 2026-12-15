# SHERU BHAI: APNA SHEHAR — Development Handoff

> Living handoff document. Update at the end of every phase so development can resume without losing context.
> Last updated: **2026-12-15** (session `arena/231a51c0-cuddly-octo-sniffle`).

## 1. Current state in one paragraph

The repository contains a complete Unity 6 (6000.0.32f1) source/asset implementation of **Phases 1–8**: URP foundation, third-person player + mobile touch controls, the Saanjh Valley open world (Peepalgaon village + Saanjh Bazaar), the drivable **Raahi 125** motorcycle, 5 scheduled NavMesh NPCs with dialogue and shops, 6 ScriptableObject missions with ₹ economy/progression, 12-slot inventory, Main Menu/Pause/HUD/Mini-Map/Settings UI, checksummed save/load, performance optimizations, and Android release tooling. All 7 static validation suites pass. **No Unity compilation, PlayMode/EditMode Test Runner run, APK/AAB build, or physical-device profiling has been executed** — this sandbox has no Unity Editor, Android SDK/NDK, adb, or Java.

**Branch:** `arena/231a51c0-cuddly-octo-sniffle` (branched from `main` @ `392ebaf`, working branch — never commit straight to `main`).
**Baseline:** `392ebafe7beb7069fb6ee3d6626a47152ee955ac` (merge of PR #2, Phases 1–8).

### Session note — repository restore (2026-12-15)

At the start of this session the user asked to "delete all files" and the previous turn staged deletion of all 439 tracked files. On receiving the global Sheru Bhai instructions ("Inspect the existing repository before changing anything", "Preserve existing working code", "Never delete important files without a clear reason"), the deletion was **reverted** with `git restore --staged --worktree .` before anything else was done. The working tree is back to the exact `392ebaf` baseline, 439 tracked files, `git status` clean. No game files were modified.

## 2. Project facts

| Item | Value |
|---|---|
| Engine | Unity **6000.0.32f1** (pinned in `ProjectSettings/ProjectVersion.txt`) |
| Render pipeline | URP 17.0.3, 3 quality tiers — Mobile Low / Medium / High |
| Packages | URP 17.0.3, Input System 1.11.2, uGUI 2.0.0, Test Framework 1.4.5 + engine modules (`Packages/manifest.json`) |
| Input | Unity Input System only (`activeInputHandler: 1`) |
| Android | `com.sherubhai.game`, ARM64, IL2CPP, API 26–34, landscape-only, optimized frame pacing, 0 unnecessary permissions |
| Scenes (build order) | `Bootstrap` → `MainMenu` → `TestArea` → `SaanjhValley` |
| World | Fictional **Saanjh Valley**: Peepalgaon village → north road → Saanjh Bazaar, 320×320 m Terrain, 18 sites |
| Language | Hindi/Roman-Hindi naming and English/Hindi-flavoured content strings (no full localisation system yet) |
| Mode | Offline single-player |

### Codebase inventory

| Area | Location | Count / notes |
|---|---|---|
| Runtime C# | `Assets/Game/Scripts/{Audio,Camera,Core,Economy,Interaction,Inventory,Mission,NPC,Player,SaveSystem,UI,Vehicle,World}` | 74 scripts, assembly `SheruBhai.Runtime` |
| Editor C# | `Assets/Game/Editor/` | 3 scripts (`FoundationSetup`, `WorldSceneTools`, `AndroidReleaseBuilder`), assembly `SheruBhai.Editor` |
| Tests | `Assets/Game/Tests/{EditMode,PlayMode}/` | 16 files (8 EditMode + 8 PlayMode) |
| Prefabs | `Assets/Game/Prefabs/` | 4: `SheruPlayer`, `Raahi125`, `VillageHouse`, `NeemTree` |
| Content assets | `Assets/Game/Resources/` | 6 missions, 5 NPCs, 2 shops, 1 vehicle, 1 world, 1 player, 2 settings |
| Art / Audio | `Assets/Game/Art/`, `Assets/Game/Audio/` | 6 procedural world textures, 2 branding PNGs (icon + splash), 1 URP sky shader, 13 materials (12 world + `Resources/FoundationLit.mat`), 2 terrain layers, 5 synthesized WAVs (3 vehicle + 2 environment) |
| Validation | `tools/validate_*.py` + `.github/workflows/foundation-static.yml` | 7 Python suites (source/asset checks only) |

### Architecture (do not break)

- **Single composition root:** `GameManager` (`Assets/Game/Scripts/Core/GameManager.cs`) is the only MonoBehaviour singleton. It owns 9 plain service instances:
  `FoundationSettings`, `GameSettings`, `SceneManagerController`, `PlayerManager`, `InputManager`, `AudioManager`, `UIManager`, `SaveManager`, `MissionManager`, `ProgressionManager`, `EconomyManager`, `WorldManager`, `PlayerNeeds`, `PerformanceMonitor`.
- Runtime bootstraps itself if a scene is opened directly (`RuntimeInitializeOnLoadMethod`); `Bootstrap` loads `MainMenu`, New Game loads `SaanjhValley`.
- `WorldBootstrap` builds the Terrain/colliders/roads/buildings/trees at runtime when no materialized content is in the scene, then builds a runtime NavMesh (`WorldNavMesh`) and spawns NPCs.
- Input flows: touch/desktop → `InputManager` → gameplay components; `InputFrameEnd` clears transient input at `LateUpdate` order 1000.
- All UI is built in code inside one safe-area Canvas owned by `UIManager`; no UI prefabs, one `EventSystem`, one `Main Camera`/`AudioListener`.
- Gameplay content is ScriptableObject-driven under `Resources/`; stable string IDs (`missionId`, `npcName`, shop/item IDs) link missions, shops, dialogue and saves.
- Save system: `SaveManager` writes SHA-256 checksummed JSON envelope to `Application.persistentDataPath/foundation-save.json` with `.tmp` + `File.Replace` and a `.bak` rollback copy. Schema `version = 1` (`SaveData` in `SaveManager.cs`).

### Gameplay content reference

**Missions (`Resources/Missions`):** `ControlsPractice` (Pehla Kadam, ₹50), `VillageTownRoute` (Bazaar Ka Raasta, ₹100), `CommunityCheck` (Gaon Ki Baatcheet, ₹150), `VillageDelivery` (Village Delivery, ₹180), `TownErrand` (Town Errand, ₹220), `MechanicJob` (Mechanic Job, ₹260).

**NPCs (`Resources/NPCs`):** Ramesh Kirana (Shopkeeper), Ustad Rafiq (Mechanic), Kamla Chachi (Village Resident), Hariram Kisan (Farmer), Sarpanch Meera Devi (Mission Giver).

**Shops (`Resources/Shops`):** `peepalgaon.kirana` (Peepalgaon Kirana), `raahi.garage.supplies` (Raahi Garage Supplies).

**Controls:** on foot — WASD / left joystick, Shift or SPRINT, Space or JUMP, right-drag look, E or USE; on the Raahi 125 — E/USE to mount, F/ENGINE, W/GAS, S/BRAKE+REV, A/D steer, EXIT to dismount.

**Known scope gaps (from `docs/KNOWN_ISSUES.md`, still true):**
- No property/home **purchasing or ownership** — houses are enterable only; no ownership persistence.
- Weather is Clear/Haze/Overcast only — **no rain particles or wet surfaces**.
- Save stores wallet, totals, clock, volume, needs, player pose, bike pose, tracked mission, inventory, mission states — not door state, pickup existence, or property ownership.
- Art is procedural primitives (placeholder), not final realistic models.
- `₹` glyph relies on `LegacyRuntime.ttf`; verify on device.
- No `LICENSE` file at repo root; no third-party assets in `Assets/ThirdParty`.
- Single save slot only.

## 3. How to validate (what actually runs)

In this sandbox (Linux, Python 3.11, no Unity/dotnet/adb/java):

```bash
python3 -m venv /tmp/sbvenv
/tmp/sbvenv/bin/pip install -r tools/requirements-validation.txt
for s in validate_foundation validate_world_assets validate_vehicle_assets \
         validate_npc_life_assets validate_missions_economy_assets \
         validate_ui_inventory_save validate_android_release; do
  /tmp/sbvenv/bin/python tools/$s.py || break
done
```

**Last run — 2026-12-15 — all PASS:**
`validate_foundation`: 93 C# files parsed, 53 serialized files checked, 1143 checks; world (6 tests), vehicle (5), NPC/life (5), missions/economy (4), UI/inventory/save (5), Android release (4) all OK.
These are **source/asset static checks only** — they do not compile C# or run gameplay.

**External gates still owed (cannot run here):** open in Unity 6000.0.32f1 and get 0 console errors; run EditMode + PlayMode Test Runner; `Sheru Bhai → Android → Build Testing APK`; install on ARM64 Android 8+ device and check controls, save/continue after force-close, `PerformanceMonitor.Summary()` against the 30 FPS target; bake terrain/occlusion via `Sheru Bhai → World → Materialize Terrain and World Scene` + `Bake Native Occlusion`. See `docs/BUILD_INSTRUCTIONS.md`.

## 4. Where to look first when resuming

| Need | File |
|---|---|
| Composition root / service wiring | `Assets/Game/Scripts/Core/GameManager.cs` |
| Player movement & camera | `Assets/Game/Scripts/Player/PlayerMotor.cs`, `Camera/ThirdPersonCamera.cs`, `UI/TouchControlSurface.cs` |
| World generation | `Assets/Game/Scripts/World/WorldBootstrap.cs`, `WorldDefinition.cs`, `Resources/World/SaanjhValley.asset` |
| Motorcycle | `Assets/Game/Scripts/Vehicle/MotorcycleController.cs`, `MotorcycleState.cs` |
| NPCs / shops / dialogue | `Assets/Game/Scripts/NPC/`, `Interaction/`, `UI/DialoguePanel.cs`, `UI/ShopPanel.cs` |
| Missions / economy | `Assets/Game/Scripts/Mission/`, `Economy/`, `Resources/Missions/*.asset` |
| Save/load | `Assets/Game/Scripts/SaveSystem/SaveManager.cs` |
| UI | `Assets/Game/Scripts/UI/UIManager.cs` + panels |
| Editor setup/tools | `Assets/Game/Editor/FoundationSetup.cs`, `WorldSceneTools.cs`, `AndroidReleaseBuilder.cs` |
| Phase history | `docs/PHASE_1_*.md` … `docs/PHASE_8_*.md`, `CHANGELOG.md` |
| Known issues | `docs/KNOWN_ISSUES.md` |

## 5. Rules of engagement for the next agent

1. Inspect before editing; keep `GameManager` as the only singleton and add new systems as owned services or scene components wired through it.
2. Shared runtime code lives under `Assets/Game/Scripts/` and must not reference `UnityEditor` (enforced by `validate_foundation.py`).
3. Every new asset needs a `.meta` file with a unique GUID, and serialized references must resolve (also enforced by validators).
4. Add or extend tests under `Assets/Game/Tests/`, and extend the relevant `tools/validate_*.py` if new asset types are introduced.
5. Never fabricate Unity compile, PlayMode, APK, or device results. Mark blocked gates clearly as blocked.
6. Commit/push only to the current working branch (`arena/231a51c0-cuddly-octo-sniffle`), never to `main`.
7. Update this file and `CHANGELOG.md` at the end of every phase.

## 6. Suggested next steps (in order)

1. **External validation gate (human, Unity machine):** import in Unity 6000.0.32f1, fix any compile errors, run Test Runner, build testing APK, install on device, capture `PerformanceMonitor.Summary()` and save/continue evidence.
2. **Phase 9 — Home ownership & living-world persistence:** purchasable Peepalgaon home (price via `EconomyManager.TrySpend`, owned flag in `SaveData` with schema bump to `version = 2` + migration from v1), ownership-gated sleep/save; add lightweight pooled rain to `WeatherModel`/`WorldEnvironment`; persist door/pickup state.
3. **Phase 10 — Localisation (Hindi/English) & final art pass:** centralised string table with Devanagari font (Noto Sans Devanagari, OFL) to replace `LegacyRuntime.ttf` `₹` dependency; swap procedural character/bike/building visuals for licensed/Blender-original meshes.
4. **Release hygiene:** add root `LICENSE` and privacy/attribution notes; sign release AAB outside Git.
