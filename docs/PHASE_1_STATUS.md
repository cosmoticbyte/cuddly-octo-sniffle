# Phase 1 — implementation and validation status

> Historical Phase 1 delivery snapshot; current player implementation and cumulative validation status are in PHASE_2_PLAYER_AND_CONTROLS.md. The blocked Unity/device results below have not been promoted to PASS.

Date: 2026-12-14
Status: **Implemented in source/assets; acceptance BLOCKED pending Unity and Android execution.** Do not mark Phase 1 complete or start Phase 2 on static-check evidence alone.

## Initial re-audit

At phase start, `git status` was clean and only `docs/SHERU_BHAI_AUDIT_AND_ROADMAP.md` existed outside .git. Previous project files had already been intentionally deleted and committed at the user's request. No existing working Unity files were removed or overwritten by Phase 1. The prior audit was preserved.

Unity/unity-editor and dotnet/csc are not available on PATH. The earlier tool audit also found no adb/Java toolchain. The sandbox cannot run the Unity import/build/test acceptance tests or connect to the user's phone. Unity package registry resolution is also not available through this sandbox's network allowlist; it must occur in the Editor environment.

## Delivered

- Requested Assets/Game modular directory tree, with additional isolated Editor/Tests folders and ThirdParty asset boundary.
- Ten concrete foundation manager systems; only the composition root is a singleton. No empty manager implementations.
- Bootstrap, MainMenu and TestArea serialized scene assets with correct script references, scene roots and build order. Runtime scene preview and touch-capable menu integration.
- Configurable ScriptableObjects, serialized settings/material/URP assets, stable .meta files and assembly definitions.
- Android IL2CPP/ARM64/API26+, landscape, Input System, mobile URP quality tiers, physics/time configuration, automatic Editor normalization and explicit build/validation commands.
- EditMode service/storage regression tests and PlayMode composition/scene/input tests.
- Static validator and GitHub Actions static-only workflow; README setup/build steps, architecture, provenance and this status log.

## Checks and honest acceptance matrix

| Check | Result |
|---|---|
| C# grammar parsing of all 17 source/test/editor files | PASS using tree-sitter; not a C# compiler |
| JSON/assembly definitions, YAML serialization syntax | PASS |
| Stable metadata uniqueness, serialized asset GUID references | PASS; three package-owned GUIDs cross-checked against Unity Graphics 6000.0/staging |
| Build scene order and basic Android/Input/orientation settings | PASS in static validator |
| Exactly one declaration per required manager; runtime/editor separation | PASS in static validator |
| `git diff --check` | PASS |
| Unity package resolution / native asset reserialization | NOT RUN — requires Unity installation and package-registry access |
| Unity Editor C# compilation / project opens without errors | NOT RUN — mandatory acceptance blocker |
| EditMode test suite | WRITTEN, NOT RUN |
| PlayMode all managers initialize / no runtime duplicates | WRITTEN, NOT RUN — static uniqueness is not runtime proof |
| Android APK build/install/menu/save/relaunch | NOT RUN — mandatory device gate |
| Sustained device 30 FPS / thermal behavior | NOT RUN — no performance claim |

The URP17 main/additional-light mode properties were checked against package source: their setters are internal. Setup uses SerializedObject instead of illegal public assignments. Orientation and API compatibility names were checked against Unity 6000.0 C# reference source. The uGUI assembly reference was corrected to UnityEngine.UI (the actual assembly name, not the com.unity.ugui package name), and Input System action/UI APIs were checked against its 1.11.2 source. This narrows API risk but is not compilation evidence.

## Remaining exact validation steps

1. Install pinned Editor + Android modules, open repository, let package import and automatic setup finish; restart if input backend requests it.
2. Inspect Console and fix ALL compile/import errors. Record Editor version, resolved package lock and complete logs. Commit Unity-normalized settings/renderer assets, generated metadata changes and packages-lock.json after reviewing them.
3. Run Foundation/Validate Foundation and both Test Runner suites. Export XML/log evidence. If a test fails, reproduce/fix/rerun before marking acceptance.
4. Open Bootstrap, press Play: menu appears, New Game loads lit primitives/HUD; Pause disables gameplay and freezes clock; Resume works; save/menu/continue restores foundation state; repeated scene transitions leave one root/EventSystem/listener and one registered player in TestArea.
5. Switch To Android, wait for imports, build Development APK. Missing modules/build failures must surface, not be bypassed.
6. On a physical API26+ ARM64 GLES3 phone, verify touchscreen menus, safe area, pause/focus interruption, app suspension save, clean restart/continue and file-replacement/backup behavior. Record device/OS/build identity and logcat. The current phase has no walking controls to test.
7. Update this acceptance matrix with actual results. Only then call Phase 1 complete and request/await the next phase instruction.

## Known scope/risks

- Seed Unity YAML was authored outside the Editor; native deserialization/resource initialization remains unverified.
- No dependency lock or Unity-generated shader/resource upgrade output is invented.
- The local save is a foundation profile, not final world persistence; one slot, no arbitrary-version migration, no encryption/anti-cheat.
- Placeholder capsule is stationary; mission state services have tests but no playable mission content. World clock has no day/night lighting/weather yet.
- Player/graphics/build setup intentionally enforces foundation defaults when applied. Extend it as later features mature.
- Package identifier/company name are provisional original branding; confirm ownership before store release. The chosen LTS patch follows the inspected baseline and can be upgraded deliberately with the full test gate.
