# Phase 2 — Player controller and mobile camera (2026-12-15 pass)

> Continuation of the repository's original Phase 2 (14 December). The original
> `docs/PHASE_2_PLAYER_AND_CONTROLS.md` is kept unchanged as the historical snapshot.
> This pass audited the existing third-person controller, camera and touch HUD against the
> Phase 2 checklist, added only what was missing, extended the tests, and did **not** start any
> later phase. Existing Phases 1–8 systems were preserved.

## 1. Audit result: what already existed vs. what was missing

| Requirement | Existing implementation | Action taken |
|---|---|---|
| Character movement: walk / run / sprint, smooth accel & stop | `PlayerMotor` (`walk 2 / run 4 / sprint 6.3 m/s`, accel 16, decel 22) | Kept |
| Jump, gravity, coyote, buffer, terminal speed | `PlayerMotor` (jump 1.1 m, gravity −24, coyote 0.09 s, buffer 0.12 s) | Kept |
| Ground detection / slope / step / collision | `CharacterController` + sphere ground probe + `IsWalkable`; 0.30 m step, 45° slope | Kept |
| Character rotation & camera-relative movement | `PlayerMotor.RotateToward`, `cameraFrame` forward/right basis; idle re-align | Kept |
| Third-person camera: smooth follow, orbit, pitch limits, collision, no wall clipping | `ThirdPersonCamera` (`SmoothDamp` pivot, pitch −25..65, `SphereCast` retract, overlap fallback, near clip 0.08) | Kept |
| Camera sensitivity | `GameSettings.CameraSensitivity` → `InputManager.LookSensitivity`; Settings panel ± steppers | Kept |
| Camera **distance adjustment** | Only a fixed `cameraDistance` (vehicle mode varied it slightly); **no user input** | **Added** (see §2.2) |
| Touch: left joystick, right look, jump, run, interact | Joystick, look area, JUMP, SPRINT, USE existed; `InputManager.SetMobileRun` existed but **no RUN button on the HUD** and no `TouchControlKind.Run` | **Added** explicit RUN button + surface kind (see §2.1) |
| Different screen resolutions | Safe-area CanvasScaler 1280×720 match 0.45–0.65; anchors on controls | Kept; added resolution/tap-target test (see §2.4) |
| Animator + Idle/Walk/Run/Jump clips | `ProceduralCharacter` animated joints directly; **no Animator Controller or clips** | **Added** optional Animator path + Editor generator, placeholder retained (see §2.3) |
| Input/camera must not conflict | `InputFrameEnd` order 1000; `TouchControlSurface` single pointer owner; camera `LateUpdate` 200 | Kept; zoom shares the same transient-input cleanup |
| Tests | `PlayerStateTests` (motion resolve, walkable), `PlayerControllerTests` (11 PlayMode cases) | Extended (see §2.4) |

## 2. What was added / changed

### 2.1 Explicit mobile RUN button (`TouchControlKind.Run`)
- `UI/TouchControlSurface.cs`: new `TouchControlKind.Run`. Press → `InputManager.SetMobileRun(true)`, release → `SetMobileRun(false)` (hold-to-run, not a sticky toggle). Each surface still owns exactly one pointer id, so joystick + look + jump + run + sprint + use can be held by different fingers at once. The `Look` surface additionally accepts a **second finger as a pinch** (see §2.2).
- `UI/MobileHud.cs`: **RUN** button (90 px circle) added above SPRINT (`(-207, 190)` in the reference 1280×720 layout); JUMP, SPRINT, USE unchanged. The movement status line now reads `IDLE / WALKING / RUNNING / SPRINTING` instead of a static `WALK / RUN`. The look hint reads `DRAG TO LOOK · PINCH TO ZOOM`.
- `Input/InputManager.cs`: `RunHeld` already combined `Run` (Shift / gamepad), touch RUN and joystick deflection > 0.65; no change needed there — the new control simply drives the existing flag.

### 2.2 User camera distance adjustment (zoom) + pinch
- `Player/PlayerControllerSettings.cs` + `ScriptableObjects/PlayerControllerSettings.asset`: new tunables `minCameraDistance = 2.4`, `maxCameraDistance = 6.2`, `zoomStep = 1.2` (metres per unit of zoom input), plus `ClampCameraDistance(float)` which always keeps the configured `cameraDistance` inside the range.
- `Input/InputManager.cs`: new transient `Zoom` input — desktop mouse wheel (`Mouse.current.scroll`, normalised so one notch ≈ 1.0) and touch pinch (`AddMobileZoom`) both feed it. Positive = zoom in (camera closer). Cleared in `EndFrame()` (after the camera's `LateUpdate`) and `ResetMobile()`; returns 0 while paused/overlay/in vehicle.
- `Camera/ThirdPersonCamera.cs`: consumes `input.Zoom` and adjusts a persistent `zoomOffset`, clamped to the settings range, applied in `DesiredDistance()` — the same collision sphere-cast still governs the actual distance, so zooming out cannot push the camera through a wall. New read-only `RequestedDistance` / `ZoomOffset` properties; `Bind()` resets the offset to 0.
- `UI/TouchControlSurface.cs`: on the `Look` surface, a second simultaneous pointer acts as a pinch: the distance between the two fingers (normalised by screen height) is fed to `AddMobileZoom`. The primary look pointer keeps ownership; releasing the pinch finger does not steal or drop it.

### 2.3 Animator configuration + generated clips (with documented placeholder fallback)
The repository ships **no external character mesh or mocap clips** (no downloads allowed), so the character stays the original articulated Indian male placeholder (`ProceduralCharacter`). To satisfy "configure Animator, idle, walking, running, jump animations" without external assets:

- `Player/PlayerAnimatorDriver.cs` (new, order 160): optional runtime bridge. When an `Animator` with a controller is attached it writes `Speed`, `VerticalSpeed`, `Grounded`, `Sprinting` parameters and fires the `Land` trigger from real `PlayerMotor` state. Parameter/state names are `public const` shared with the generator so they cannot drift. Idle when no controller is assigned.
- `Player/PlayerDefinition.cs` + `Resources/PlayerDefinition.asset`: new optional `RuntimeAnimatorController animatorController` field (currently `{fileID: 0}` — empty until the generator is run in the Unity Editor).
- `Player/PlayerAvatar.cs`: if `PlayerDefinition.animatorController` is assigned, the placeholder child gets an `Animator` (`applyRootMotion = false`, `AlwaysAnimate`), the `PlayerAnimatorDriver`, and `ProceduralCharacter.UseAnimator(animator)`. If it is empty, behaviour is exactly as before.
- `Player/ProceduralCharacter.cs`: `UseAnimator` + `IsVehiclePoseActive`; when an Animator is present and has a controller, procedural joint poses step aside (vehicle poses still win and temporarily disable the Animator, re-enabling it on dismount).
- `Editor/PlayerAnimationSetup.cs` (new, menu **Sheru Bhai → Animation → Build Player Animator**): generates the seven placeholder clips — **Idle, Walk, Run, Sprint, Jump, Fall, Land** — as real `.anim` assets under `Assets/Game/Animations/Player/` (curves on `m_LocalPosition`/`localEulerAnglesRaw` for the placeholder joint hierarchy: Hips, Torso, Head, shoulders/elbows, hips/knees/ankles), builds `PlayerAnimator.controller` with parameters `Speed/Float`, `VerticalSpeed/Float`, `Grounded/Bool`, `Sprinting/Bool`, `Land/Trigger` and a full state machine (default `Idle`; grounded ladder Idle↔Walk↔Run↔Sprint; AnyState→Jump/Fall/Land; Jump→Fall→Land→Idle/Walk/Run). Loop clips use cyclic tangents so the loop seam does not hitch. The controller is then assigned to `Resources/PlayerDefinition.asset`. API names were checked against the Unity 6000.0 reference source (`AnimatorController.CreateAnimatorControllerAtPath`, `AnimatorStateMachine.AddState/AddTransition/AddAnyStateTransition/defaultState`, `AnimatorStateTransition.AddCondition`, `AnimationUtility.SetEditorCurve/SetAnimationClipSettings`).
- **This generator is Editor-only and has not been executed in this sandbox (no Unity).** Until someone runs the menu item in Unity and commits the generated `.anim`/`.controller` assets, the shipped runtime continues to animate the placeholder procedurally. That limitation is tracked in `docs/KNOWN_ISSUES.md` §5.

### 2.4 Tests
- `Tests/EditMode/PlayerStateTests.cs`: + `CameraDistanceRangeClampsAndAlwaysContainsTheConfiguredDistance`.
- `Tests/PlayMode/PlayerControllerTests.cs`: + `RunButtonRaisesSpeedOnTopOfJoystickWithoutReplacingIt`, + `CameraDistanceZoomAdjustsWithinTunableRangeAndObeysInputGating`, + `TwoFingerPinchOnLookSurfaceFeedsCameraZoom`, + `TouchControlsStayInsideSafeAreaAcrossAndroidResolutions` (16:9, 19.5:9 notched, 20:9, 16:10; ≥44 px tap targets; look backdrop allowed full-bleed).

### 2.5 Validators
- `tools/validate_foundation.py`: + checks for the RUN touch control (`TouchControlKind.Run`, `SetMobileRun(true/false)`), pinch zoom (`AddMobileZoom`, `PinchZoomGain`), the transient `Zoom` input, the camera distance range + zoom wiring, the Animator generator + driver + optional `animatorController` field, the reference API names, and the four new tests.
- `tools/validate_ui_inventory_save.py`: + `test_hud_exposes_explicit_run_and_zoom_controls`.

## 3. Validation status

| Check | Result |
|---|---|
| 7 static validator suites | PASS (2026-12-15): `validate_foundation` 103 C# files parsed, 54 serialized files, **1348 checks**; other 6 suites OK (UI/inventory/save now 7 tests) |
| `git diff --check` | PASS |
| Unity Editor compile / open project | **NOT RUN** — no Unity in sandbox |
| EditMode + PlayMode Test Runner | **WRITTEN, NOT RUN** |
| `Sheru Bhai → Animation → Build Player Animator` | **WRITTEN, NOT RUN** (Editor only) |
| Android build / device test | **NOT RUN** |

Per the rule "do not mark incomplete/untested features complete", Phase 2 is **implemented and statically validated**, with the Unity compile, Test Runner, animation-generator run and device gates still open. See `docs/KNOWN_ISSUES.md` §5.

## 4. Acceptance checklist

| Acceptance criterion | Status |
|---|---|
| Player spawns correctly | `PlayerAvatar`/`FoundationPreview`/`WorldBootstrap` spawn unchanged; PlayMode test `WalkRunSprintStopAndPauseAreDistinct` asserts grounded spawn — written, not run |
| Walks | `PlayerMotor` walk speed; `RunButtonRaisesSpeed…` + existing `WalkRunSprint…` — written, not run |
| Runs | `RunHeld` (Shift, joystick deflection, new RUN touch button) — tests written, not run |
| Jumps | `PlayerMotor` jump/coyote/buffer; `JumpCannotRepeatInAir…` — written, not run |
| Rotates | `PlayerMotor.RotateToward`; `JumpFallLandAndIdleTurningTransitionsOccur` — written, not run |
| Collides with environment | `CharacterController` + ground probe; `WallBlocksMovement…`, `WalkableRampAndSteps…` — written, not run |
| Controlled through mobile UI | Joystick, look, JUMP, **RUN**, SPRINT, USE; touch-ownership & resolution tests — written, not run |
| Followed smoothly by camera | `ThirdPersonCamera` smooth pivot + retract; `CameraRetractsBeforeWall…`, `CameraDistanceZoom…`, `TwoFingerPinch…` — written, not run |
| Camera distance adjustment | New zoom input + range in settings + pinch/wheel — tests written, not run |
| Camera sensitivity + vertical angle limits | Existing sensitivity setting + pitch clamp (−25..65) — unchanged |
| Camera must not clip through buildings | Sphere-cast retraction + overlap fallback + near clip 0.08 — existing test written, not run |
| Animator configured with idle/walk/run/jump | Generator + driver + optional field written; **requires running the menu item in Unity** (placeholder procedural animation remains active until then) |
| No new packages / no external downloads / stable GUIDs | Preserved — verify `.meta` sync + validators PASS |
| Earlier-phase systems not broken | `InputManager`, `ThirdPersonCamera`, `TouchControlSurface`, `MobileHud`, `ProceduralCharacter`, `PlayerAvatar` changed additively; all 7 validators PASS |

## 5. Files touched in this pass

- New: `Assets/Game/Scripts/Player/PlayerAnimatorDriver.cs` (+ `.meta`), `Assets/Game/Editor/PlayerAnimationSetup.cs` (+ `.meta`), this document.
- Modified: `Input/InputManager.cs`, `Camera/ThirdPersonCamera.cs`, `Player/PlayerControllerSettings.cs`, `Player/PlayerDefinition.cs`, `Player/PlayerAvatar.cs`, `Player/ProceduralCharacter.cs`, `UI/MobileHud.cs`, `UI/TouchControlSurface.cs`, `ScriptableObjects/PlayerControllerSettings.asset`, `Resources/PlayerDefinition.asset`, `Tests/EditMode/PlayerStateTests.cs`, `Tests/PlayMode/PlayerControllerTests.cs`, `tools/validate_foundation.py`, `tools/validate_ui_inventory_save.py`, `CHANGELOG.md`, `HANDOFF.md`, `README.md`, `docs/KNOWN_ISSUES.md`, `docs/GAME_DESIGN_DOCUMENT.md`, `docs/TECHNICAL_ARCHITECTURE.md`, `docs/BUILD_INSTRUCTIONS.md`.
