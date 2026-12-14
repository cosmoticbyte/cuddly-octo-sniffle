# Phase 2 — player character and mobile controls

> Historical Phase 2 snapshot. New Game now targets SaanjhValley (Phase 3); TestArea is preserved for controller regression tests. Current cumulative environment status: PHASE_3_SAANJH_VALLEY.md.

Date: 2026-12-14
Status: **Source/assets implemented and statically checked. Unity compile, PlayMode and Android acceptance NOT RUN.**

The user explicitly authorized this phase while Phase 1 native verification remained blocked. This authorization permits implementation; it does not convert either phase's unexecuted tests to passes. No existing working systems or scenes were deleted, no duplicate managers were added, and the same Bootstrap/MainMenu/TestArea route is retained.

## Delivered integration

```
TestArea / FoundationPreview
  bounded original practice course + interaction samples
  PlayerDefinition (Resources) → Prefabs/Player/SheruPlayer.prefab
    CharacterController: 1.9 m, centre 0.95 m, radius 0.34 m,
      step 0.30 m, slope limit 45°, skin 0.025 m
    PlayerRegistration → existing PlayerManager (one actor)
    PlayerMotor → existing InputManager + camera frame + settings
    PlayerAvatar → original ProceduralCharacter visual and explicit binding
    PlayerInteractor → context (actor, economy, missions, feedback)
    PlayerInventory → bounded, session-only item stacks
  scene main camera → ThirdPersonCamera (same camera/listener, no extra rig camera)
GameManager / UIManager
  single persistent EventSystem with explicit multi-touch pointer behavior
  MobileHud → independent TouchControlSurface pointer owners
  InputFrameEnd → transient input cleanup AFTER camera LateUpdate
```

Movement and camera tuning lives in `Assets/Game/ScriptableObjects/PlayerControllerSettings.asset`. Player catalog reference lives in `Assets/Game/Resources/PlayerDefinition.asset`. Prefab, ScriptableObjects, scene script references and metadata are committed rather than left as loose code snippets. Scene geometry and visual rig are constructed by scene/avatar scripts when the existing scene runs, without a manual object-wiring step.

## Character and animations

An **original articulated Indian male placeholder** wears a teal shirt and brown trousers, with dark hair/moustache. It is assembled from Unity primitives. No external character, animation library, copyrighted likeness or downloaded asset license is being assumed.

`ProceduralCharacter` actually animates joint transforms: breathing idle, walk, run, sprint, left/right in-place turning, rising jump, falling and compressed landing. Arms, elbows, hips, knees, ankles, torso and head blend toward their poses exponentially. A two-bone leg solution keeps the default flat-ground stance dimensionally consistent. In-place turns begin when idle camera heading diverges over 85°, then finish facing it. Locomotion turns also drive torso/head lean.

**Art limitation:** this is not a realistic skinned mesh, mocap clip set, Animator Controller or production terrain foot-IK solution. There are no fabricated `.anim` clips. Slope/stair foot contact, gait quality and transition feel must be inspected in Unity and later replaced/refined with an original/properly licensed final rig. Player collision/grounding is independent of this replaceable visual adapter.

## Movement implementation

- Camera-relative planar movement with clamped diagonal input, acceleration/deceleration and reduced airborne steering.
- Default walk/run/sprint: 2 / 4 / 6.3 m/s; smooth RotateTowards facing, slower idle alignment.
- Gravity −24 m/s²; 1.1 m jump; terminal fall speed 42 m/s; 0.09 s coyote time and 0.12 s jump buffer. Grounded jumping still works if coyote/buffer settings are zero.
- CharacterController sweep collision, 0.30 m step height and a 45° slope limit. Ceiling hits cancel upward velocity.
- Downward sphere support query ignores self/triggers, checks surface normals and does not count vertical walls as ground. Rising characters cannot regain support for a repeat airborne jump. Full query buffers use a correctness fallback instead of silently omitting ground.
- Landing notification/short pose window; actual displacement drives animation speed so pressing into a wall does not pretend the character is running in place.
- Pause freezes simulation rather than advancing gravity; mobile state is reset on focus loss/pause. Input release decelerates the motor instead of leaving a latched velocity command.
- Falling below the yard's recovery height returns to the recorded spawn and clears motion; normal teleport also clears velocity and snaps the orbit rig. Recovery is a safety mechanism, not evidence that collision bugs cannot occur.

## Camera

Orbit follows a smoothed upper-body pivot with bounded pitch, configurable distance and adjustable sensitivity. Mouse look requires right mouse; touch look uses screen-height-normalized deltas, without multiplying pixel motion by deltaTime.

Sphere casts ignore the player's hierarchy and retract immediately on obstruction; returning to full distance is smoothed. There is no unsafe minimum distance that forces the camera through a near wall. Overlapping or wall-crossing smoothed pivots fall back to the actual actor pivot. The placeholder is hidden when the camera must retract inside its body. Near clip is 0.08 m and collision radius defaults to 0.2 m. Crowded cast buffers have a complete-query fallback.

Sensitivity +/− controls are in Pause and are stored in PlayerPrefs as a **user preference only**. Save-game data still uses the existing validated file store, not PlayerPrefs. NaN/infinite sensitivity values fall back to 1.0.

## Touch HUD and input ordering

- Anchored safe-area HUD, original rounded/circular translucent controls, gold accent, identity/wallet/time panel, contextual USE prompt, movement status and top-right Pause.
- Left joystick: dead zone 0.12, remapped/clamped magnitude; small deflection walks, larger deflection runs.
- Right background: drag to orbit. Jump and Use are press pulses; Sprint is held, not an accidental persistent toggle.
- Each surface owns exactly one pointer ID. A second finger cannot replace it, and another finger's release cannot stop it. OnDisable/focus loss/suspension clears ownership and held commands.
- EventSystem processes pointer input before PlayerMotor.Update (100) and PlayerInteractor.Update (120). Animation is LateUpdate (150), camera LateUpdate (200), transient cleanup LateUpdate (1000).
- Fixed a foundation integration defect: the previous GameManager LateUpdate at order −1000 would have cleared touch look before the new orbit camera could consume it. Cleanup is now an owned InputFrameEnd component, not another manager singleton.
- Only one persistent EventSystem, canvas root, registered player and scene camera/listener are used. The existing foundation duplicate-root guard is preserved.

### Controls

| Action | Desktop | Touch |
|---|---|---|
| Walk | WASD | Small left-stick deflection |
| Run | Shift + WASD | Larger deflection |
| Sprint | Ctrl + WASD | Hold SPRINT + move |
| Jump | Space | JUMP |
| Orbit | Hold RMB + drag | Right background drag |
| Interact | E | USE |
| Pause | Escape | II |

Gamepad left stick retains the input boundary's movement support; a full gamepad action/UI profile is not this phase's acceptance target.

## Reusable interactions and sample course

`Interactable` defines world prompt position, eligibility and execution. PlayerInteractor performs bounded nearest/forward-weighted selection, a 2.6 m reach check and line-of-sight validation. It revalidates on the actual press, so cached prompts cannot activate objects through walls or after moving out of range. Colliders resolve to their parent target; non-interactable environment geometry can block line of sight. Target scanning is throttled to 0.08 s, while presses force a fresh scan.

Samples in TestArea (spawn `(0, 0.06, -8)`, facing +Z):

| Target | Location | Actual implemented effect |
|---|---|---|
| Notebook | `(2, 0.12, -5)` | Adds notebook once to actor inventory; deactivates pickup |
| Controls marker | `(-5, 0.5, -6)` | Starts original Pehla Kadam practice; requires a real motor jump after acceptance, then grants Rs 50 once |
| House door | around `(-3, 0, -1)` | Opens/closes a hinged collidable leaf; requires space to close/swing |
| Mohan | `(3, 0, -1)` | Cycles original guide dialogue in feedback UI |
| Water counter | `(6, 0.55, 6)` | Validates funds/capacity, charges Rs 20 and adds a water stack item; rejects failed purchases |
| Raahi prototype bike | `(-6, 0, 7)` | Inspectable original vehicle placeholder and feedback; **no mounting/driving claim** |

The same context/base contract can be implemented by final NPCs, vehicles, doors, shops, mission points and other objects without adding a global InteractionManager. Inventory stacks reject invalid IDs and cap at 99 per item. Mission completion uses the existing one-time reward path.

Course includes 18° ramp, raised platform, five 0.18 m steps, a camera wall, overhead jump-clearance beam and perimeter boundaries. This is a controller test yard, not the final village/town.

**Persistence limitation:** wallet and mission progress retain Phase 1 file-save support; position, inventory, door state and pickup existence are session-only. Shopping/pickup content is demonstrative, not a release-ready persistent economy. Reload respawns the player and resets those scene objects/items. A restored active controls practice requires a fresh jump in the current scene; the tutorial's already-completed reward remains protected by saved mission completion. Full coherent world/inventory persistence belongs to Phase 6.

## Tests and actual results

| Check | Result in this environment |
|---|---|
| C# grammar parse (37 runtime/editor/test files) | PASS — tree-sitter syntax, **not C# compilation** |
| Serialized YAML/JSON, prefab local fileIDs, GUID resolution/uniqueness, manager uniqueness, prefab wiring and input cleanup order | PASS — static validator |
| Existing source/asset checks | PASS (453 checks total at delivery) |
| Git whitespace checks | PASS after staged-file review |
| Unity import/compiler/serialized prefab deserialization | NOT RUN — Unity not installed |
| EditMode foundation + new 10 player state/normal cases | WRITTEN, NOT RUN |
| New 11 PlayMode player/control/interaction tests + existing foundation tests | WRITTEN, NOT RUN |
| Physical Android touchscreen, rendering, sustained FPS and thermal tests | NOT RUN |

New automated test sources cover: all animation-state selections; steep-normal/wall rejection; distinct speeds/deceleration/pause; jump→fall→land and left/right turning; no repeated airborne jump; wall collision; ramp/stair support; camera wall retraction/look delta; one-finger ownership and four concurrent synthetic UI pointers; pause release; occlusion/range interaction path, real inventory/wallet effects, door movement, dialogue/inspection, pickup uniqueness, tutorial reward and out-of-bounds recovery. Direct pointer-handler tests are **not physical touch hardware tests**. Physics tests use actual Unity CharacterController and queries when run, not Python approximations.

Run the README static command and Unity EditMode/PlayMode suites. The foundation build validator now also requires a wired PlayerDefinition, player prefab and tuning asset. No new packages are required by Phase 2.

## Mandatory acceptance before marking complete

1. Open pinned Unity version, finish package resolution/normalization, run Apply Project Configuration and Validate Foundation. Resolve every Console compile/import error; review resulting native asset changes. Phase 1's pending gate still applies.
2. Run all EditMode and PlayMode tests; export XML + full logs. Review failures, fix and rerun. No unexecuted case may be marked PASS.
3. Start Bootstrap → New Game. Verify character feet/collider on flat floor, ramp, steps and raised platform at 30/60 FPS. Check walk/run/sprint starts/stops/diagonals, reversal turns, idle turn, jump ascent, apex/fall, landing blend, ceiling hit and repeated jump attempts near walls. Record any visible foot floating/sliding; procedural placeholder polish is not certified.
4. Orbit through full yaw/pitch range near walls, door frames, beam and ramps, including backing into geometry and fast cornering. Confirm no near-plane clipping, self-collision, drift while paused, or touch delta loss. Tune settings based on actual evidence.
5. On physical Android, hold joystick + look + sprint and press jump/use with separate fingers. Drag off controls, lift in varied order, interrupt with system UI, suspend/resume and pause while holding all controls. Verify zero stuck commands and readable safe-area HUD on supported aspect ratios.
6. Exercise every target, insufficient funds, item cap, pickup repeat, mission report before/after a real jump, duplicate reward attempts, and wall-occluded/out-of-range presses. Inspect the prototype door from both sides and during movement; it is not a final physics-door system.
7. Build/install a development APK and profile a repeatable course. Record phone model/OS, Editor/package versions, logs, frame/memory data and test results. Do not claim stable 30 FPS from the configured cap.
8. Update this document with evidence. Await user authorization before Phase 3; no final realistic-character or runtime correctness claim is made by this source delivery.
