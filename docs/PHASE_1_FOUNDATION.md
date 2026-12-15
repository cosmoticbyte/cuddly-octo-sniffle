# Phase 1 — Unity project foundation (2026-12-15)

> Continuation of the repository's original Phase 1 (07-14 December). The earlier
> `PHASE_1_ARCHITECTURE.md` / `PHASE_1_STATUS.md` are kept unchanged as historical snapshots.
> This pass audited the existing Unity 6 project against the foundation checklist and added
> only what was missing, preserving all Phase 2–8 gameplay systems.

## 1. Audit result: what already existed

| Requirement | Existing implementation | Action taken |
|---|---|---|
| URP configured | `Assets/Game/Settings/Mobile{,Low,High}URP.asset`, `MobileRenderer.asset`, `GraphicsSettings.asset` | Kept (3 tiers, High intact) |
| Android platform / landscape | `ProjectSettings.asset` (API 26–34, ARM64, IL2CPP, landscape-only), `AndroidManifest.xml` (`sensorLandscape`, 0 permissions) | Kept |
| Input System | `activeInputHandler: 1`, `InputManager` builds actions in code | Kept; `InputManager.cs` / `InputFrameEnd.cs` moved to `Scripts/Input/` |
| Physics / time / audio / quality | `DynamicsManager.asset`, `TimeManager.asset` (50 Hz, 0.0667 s cap), `AudioManager`, 3 quality tiers | Kept; `FoundationSetup` no longer overwrites them on Editor load |
| Composition root | `GameManager` (only singleton) + 14 owned services | Kept; split state machine into `GameStateController` |
| Scene management | `SceneManagerController` | Extended: stages every transition through the new `Loading` scene |
| Scenes | `Bootstrap`, `MainMenu`, `TestArea`, `SaanjhValley` | Added `Loading.unity`; build order `Bootstrap → MainMenu → Loading → TestArea → SaanjhValley` |
| Main menu | Play, Continue, Settings, About, Exit | Added `New Game`, `Language`, `Credits` and the Sheru Bhai logo |
| Centralized configuration | `Resources/FoundationSettings.asset` | Added `loadingScene`, `loadingScreenMinSeconds` |

## 2. What was added / changed

### Core systems (`Assets/Game/Scripts/Core/`)
- **`GameBootstrap.cs`** — scene entry point serialized in `Bootstrap.unity`. `Awake` guarantees the `GameManager` root exists (`EnsureRoot`), `Start` calls `GameManager.BootInitial()`.
- **`GameStateController.cs`** — owns the state machine (`MainMenu`, `Playing`, `Paused`, `Loading`), applies `Time.timeScale`, gameplay input gating and audio pause, exposes `TogglePause()`. Pause management is isolated here; `GameManager.SetState` remains as a thin delegate for tests/back-compat.
- **`SceneManagerController.cs`** — now carries `TargetScene`; when the Loading scene is in build settings every transition loads `Loading` first (display-only, no EventSystem), streams the target with `allowSceneActivation = false` while a progress value (0–1) is published, holds for `FoundationSettings.loadingScreenMinSeconds`, then activates. `IsLoading` stays `true` for the whole sequence. If Loading is missing from a custom build list it falls back to the previous direct load. Invalid scene names still throw before any state change.
- **`Localization.cs`** — `GameLanguage` enum + static `Localization.Get(key, fallback)` table (English / Roman-Hindi) for menu, language, credits and loading strings. Full Devanagari localisation stays Roadmap Phase 11.
- **`GameManager.cs`** — exposes `States` (state controller), `BootInitial()`, keeps `State`/`StateChanged`/`SetState`/`TogglePause` API, ignores pause/new-game/load while `IsLoading` or `Loading` state.
- **`GameSettings.cs`** — persisted `Language` (`PlayerPrefs` key `SheruBhai.Language`), applied in `Load`/`ApplyAll`/`ResetDefaults`, raises `Changed`.
- **`FoundationSettings.cs` + `.asset`** — `loadingScene = Loading`, `loadingScreenMinSeconds = 0.6`.

### Input (`Assets/Game/Scripts/Input/`)
- `InputManager.cs` and `InputFrameEnd.cs` moved from `Core/` (GUIDs unchanged); namespace remains `SheruBhai.Core`.

### Vehicles / Missions folders
- `Scripts/Vehicle` → `Scripts/Vehicles`, `Scripts/Mission` → `Scripts/Missions` (plural, per the target layout). GUIDs preserved; namespace unchanged.

### UI (`Assets/Game/Scripts/UI/`)
- **`UIManager.cs`** — main menu card rebuilt (760×640) with a runtime-generated original Sheru Bhai sunset-road emblem (`BuildLogoTexture`, 128 px, procedural), localized subtitle, and eight buttons: **Play, Continue, New Game, Settings, Language, Credits, About, Exit**. Play keeps the Phase 7 behavior (Continue when a save exists, otherwise New Game; modal confirmation when overwriting). New Game always starts fresh (confirmation modal when a save exists). Language/Credits/About/Settings are mutually exclusive overlays. `Language`, `Credits`, `NewGameButton`, `LogoSprite` properties added; existing properties unchanged.
- **`LanguagePanel.cs`** — English / Hindi (Roman) selector; persists through `GameSettings.SetLanguage`, refreshes on open.
- **`CreditsPanel.cs`** — localized credits card with `BodyText`, `CloseButton`; `Refresh()` called on language change.
- **`LoadingScreen.cs`** — presenter for `Loading.unity`: title, progress bar bound to `GameManager.Instance.Scenes.Progress`, localized status and rotating tips; no EventSystem; pressing Play directly on `Loading.unity` continues the boot to the main menu.
- `RefreshLocalizedText()` updates every localized label when settings change.

### Scenes & build settings
- **`Assets/Game/Scenes/Loading.unity`** (+ `.meta`, GUID `47948145c7e451008cf0ec3906799fa5`) — single root with `LoadingScreen`.
- **`Bootstrap.unity`** now references **`GameBootstrap`** (GUID `528b9837df71506bb7718740ec402be9`).
- **`ProjectSettings/EditorBuildSettings.asset`** — `Bootstrap, MainMenu, Loading, TestArea, SaanjhValley`, all enabled.
- `MainMenu.unity`, `TestArea.unity`, `SaanjhValley.unity` unchanged.

### Editor tooling (`Assets/Game/Editor/`)
- **`FoundationSetup.cs`** — no longer applies configuration automatically on Editor load. It now runs a read-only `CheckConfiguration()` (URP pipeline + 3 tier assets + renderer, `FoundationSettings`, all scenes existing, player/world definitions, 3 quality tiers, Input System only, landscape, build scene order) and logs one warning per Editor session if something is off. `Configure()` is explicit (menu) and now writes the committed Phase 8 values: 3 URP pipelines (Low 0.75/18 m/512 MSAA 1, Medium 0.9/35 m/1024 MSAA 2, High 1.0/50 m/2048 MSAA 2 + soft shadows + 2 cascades), per-tier quality (shadow 18/35/50, LOD 0.65/1.0/1.25, mipmap limit 1/0/0, anti-aliasing 0/2/2, anisotropy/skin weights per tier), target SDK 34, `maximumDeltaTime = 0.0666667`, URP light-mode/shadowmap/soft-shadow fields via `SerializedObject`, and the five-scene build list. `Validate()` and `FoundationBuildGuard` use the same audit.
- **`AndroidReleaseBuilder.cs`** — `BuildScenes` aligned with `EditorBuildSettings` (includes `Loading.unity`, `TestArea` before `SaanjhValley`).

### Tests
- **`Tests/EditMode/Phase1FoundationTests.cs`** — localization table (English/Hindi, missing-key fallback), `SceneManagerController` rejects invalid names without leaving `IsLoading` set, `FoundationSettings` loading fields, `GameState` enum values.
- **`Tests/PlayMode/Phase1FoundationPlayTests.cs`** — boot through `Bootstrap → Loading → MainMenu` (asserts the Loading scene is actually visited), main menu buttons/logo present; Language panel switches the persisted language; Credits opens/closes; New Game button enters `SaanjhValley` through Loading, plays, and returns to the menu (test save removed afterwards).

### Validators
- `validate_foundation.py` — build order now expects the 5 scenes; checks `GameBootstrap` in `Bootstrap.unity`, `LoadingScreen` in `Loading.unity`, `loadingScene: Loading` in `FoundationSettings`, presence of the new Phase 1 classes, absence of auto-`Configure()` on Editor load, aligned `AndroidReleaseBuilder` order; added a tree-sitter cross-reference check that test calls to `game.<Service>.<Method>()` exist on the repository types. Paths updated for `Input/`, `Vehicles/`, `Missions/`.
- `validate_ui_inventory_save.py` — asserts the main menu exposes New Game, Language, Credits, logo generation, and that `LanguagePanel`/`CreditsPanel`/`LoadingScreen`/`Localization` contain the expected members.

## 3. Validation status

| Check | Result |
|---|---|
| 7 static validator suites | PASS (2026-12-15): `validate_foundation` 101 C# files parsed, 54 serialized files, 1302 checks; other 6 suites OK |
| `git diff --check` | PASS |
| Unity Editor compile / open project | **NOT RUN** — no Unity in sandbox |
| EditMode + PlayMode Test Runner | **WRITTEN, NOT RUN** |
| Android build / device test | **NOT RUN** |

Per the rule "do not mark incomplete/untested features complete", Phase 1 is **implemented and statically validated**, with the Unity compile, Test Runner and device gates still open. See `docs/KNOWN_ISSUES.md` §4.

## 4. Acceptance checklist

| Acceptance criterion | Status |
|---|---|
| Project opens without configuration errors | Audit code in place (`CheckConfiguration`, no auto-overwrite) — opening in Unity still to be confirmed externally |
| Main menu loads | Flow implemented (`Bootstrap → Loading → MainMenu`) — PlayMode test written, not run |
| Game scene can be opened | `SaanjhValley` via New Game / Continue, `TestArea` directly — PlayMode tests written, not run |
| Scene transitions work | All transitions via `SceneManagerController` + `Loading` — PlayMode tests written, not run |
| Core managers initialize | Unchanged wiring + `GameStateController` + `GameBootstrap` — tests written, not run |
| No broken references | Static GUID/fileID/meta/syntax checks PASS; Unity import still required |
