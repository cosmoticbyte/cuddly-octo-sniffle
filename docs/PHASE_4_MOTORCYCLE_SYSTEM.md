# Phase 4 — Vehicle and motorcycle system

Date: 2026-12-14
Status: **Implemented in source/assets and statically tested; Unity/Android acceptance BLOCKED, not claimed complete.**

## Scope and integration

Phase 4 adds a complete, drivable Indian commuter-style motorcycle (**Raahi 125**) integrated into **SaanjhValley** (parked along the Peepalgaon village road right ahead of player spawn at `(2.7, 0.09, -106.5)`) and replacing the previous decorative-only vehicle placeholder in **TestArea**. No duplicate managers, cameras, EventSystems or AudioListeners were introduced.

The user explicitly authorized Phase 4 while earlier Unity Editor and physical Android validation gates remained pending. No Unity Editor or Android device is installed in this sandbox; static syntax, YAML, GUID and binary audio checks do **not** verify Unity C# compilation, physics behavior or device frame rate.

## 1. Original motorcycle (`Raahi 125`)

- **Config asset:** `Assets/Game/Resources/Vehicles/Raahi125.asset` (`MotorcycleDefinition` ScriptableObject with `Validate()` guards).
- **Prefab:** `Assets/Game/Prefabs/Vehicles/Raahi125.prefab` containing `Rigidbody`, `BoxCollider`, `MotorcycleController`, `MotorcycleInteractable`, `MotorcycleVisuals` and `MotorcycleAudio`.
- **Visual hierarchy (`MotorcycleVisuals.cs`):** Original articulated placeholder built from URP instancing-enabled materials: tubular frame, 125cc air-cooled engine block & chrome muffler, deep maroon commuter fuel tank with gold trim, flat bench seat, grab rail, saree guard, rear shocks, articulated front fork/handlebars/mirrors/headlight, spoked front and rear wheels, retractable kickstand, emissive headlight/brake lamp, rider pose anchors and a two-level `LODGroup` (far proxy never disables physics colliders).

## 2. Vehicle mechanics & Unity Rigidbody physics

Implemented in `MotorcycleController.cs` and pure state/math helper `MotorcycleState.cs`:

- **Unity 6 Rigidbody setup:** Non-kinematic `Rigidbody` (`mass = 135 kg`, low `centerOfMass = (0, 0.28, 0)`, `CollisionDetectionMode.ContinuousDynamic`, `RigidbodyInterpolation.Interpolate`, `linearVelocity`/`angularVelocity`/`linearDamping`/`angularDamping` APIs) with low-friction `PhysicsMaterial` on the chassis `BoxCollider`.
- **Suspension & ground contact:** Dual axle ground probes (front and rear) compute spring-damper vertical support with equilibrium weight preload and blended ground normals over Terrain and road meshes.
- **Enter & exit vehicle:** Entered via existing `PlayerInteractor` range and line-of-sight checks (`MotorcycleInteractable`). Exiting checks speed (`<= 3.5 m/s` / ~12.6 km/h) and searches left, right, rear, front and diagonal candidate positions using ground raycasts + `Physics.OverlapCapsuleNonAlloc` clearance before placing the rider, falling back above the seat if fully hemmed in so the player is never trapped.
- **Engine start & stop:** Explicit state machine (`Off → Starting → Running → Off`). Mounting automatically starts the engine (`0.55 s` starter crank + catch); the **ENGINE** button (`F` on desktop) toggles the engine manually at any time. Throttle will not accelerate while the engine is off.
- **Acceleration, braking & reverse:** Smooth commuter torque curve up to `19 m/s` (~68 km/h) with simulated 5-gear shifts; strong braking deceleration (`13.5 m/s²`) with lit brake lamp while moving forward; holding Brake while stopped or nearly stopped engages controlled walk-back reverse up to `1.8 m/s` (~6.5 km/h). Natural coasting deceleration when no pedal is held, and automatic parking brake when vacant.
- **Steering, leaning & wheel rotation:** Speed-sensitive yaw steering (ramping up smoothly from rest and tapering at high speed for stability), lateral tyre grip forces, visual front fork/handlebar yaw (`±32°`), speed-and-steer banking lean on `LeanPivot` (up to `±26°`), and true wheel rotation (`forwardSpeed * dt / wheelRadius`).
- **Collisions & stabilization:** Real `Rigidbody` collisions with walls, terrain, buildings and props; upright pitch/roll stabilization prevents uncontrollable flipping or world-axis gimbal lock; upward impact bounce is clamped; heavy impacts trigger audio and HUD feedback; falling below `recoveryHeight` restores the bike to its last safe grounded road position.

## 3. Procedural rider animations

Extended `ProceduralCharacter.cs` cleanly (`CharacterMotion.MountBike`, `RideBike`, `SteerBike`, `DismountBike`):

- **Mounting:** Smooth ease-in-out transition from beside the bike onto `SeatAnchor` with a right-leg swing arc over the saddle.
- **Riding:** Seated commuter posture with knees bent onto footpegs, speed-proportional torso tuck and hands reaching forward to the grips.
- **Steering:** Asymmetric left/right shoulder & elbow push-pull matching handlebar steer input plus head turn looking into the corner.
- **Dismounting:** Reversed leg-swing step-off onto the verified safe ground exit spot, cleanly returning to Phase 2 on-foot locomotion.

## 4. Android controls, camera & UI

- **Strict input mutual exclusivity (`InputManager.cs`):** Entering a vehicle sets `InVehicle = true` and resets all mobile pointer states. On-foot `Move`/`Jump`/`Sprint`/`Interact` return neutral while driving; vehicle controls return zero while on foot. Pause and app focus/pause reset all held touch buttons immediately.
- **Android touch controls (`TouchControlSurface.cs`, `MobileHud.cs`):**
  - Left side: **< LEFT** (`Steer Left`) and **RIGHT >** (`Steer Right`)
  - Right side: **GAS** (`Accelerator`), **BRAKE / REV** (`Brake`), **EXIT** (`Exit Vehicle`) and **ENGINE** (`Engine Toggle`)
  - Upper/right background: **DRAG TO LOOK** camera orbit
  - Multi-touch pointer ownership locks each button to one `pointerId` so steering, gas/brake and camera look work simultaneously.
- **Desktop development fallback:** `W`/`↑` accelerate, `S`/`↓`/`Space` brake/reverse, `A`/`D`/`←`/`→` steer, `E` enter/exit, `F` toggle engine, right-mouse drag look, `Esc` pause.
- **Vehicle camera (`ThirdPersonCamera.cs`):** Reuses the single `Main Camera` and single `AudioListener`. Smoothly follows the bike with speed-reactive pullback (`4.5 m → 5.6 m`), auto-aligns behind travel heading when the player is not dragging manual look, and runs full `SphereCast` wall retraction ignoring both player and motorcycle colliders.
- **Vehicle HUD (`MobileHud.cs`):** Switches cleanly from `OnFootControls` to `VehicleControls`, displaying a live numeric **Speedometer (`km/h`)**, dynamic speed bar, bike title (`RAAHI 125`), and **Vehicle Status** (`ENGINE ON · GEAR 1–5`, `BRAKING`, `REVERSE`, `STARTING ENGINE...`, `ENGINE OFF · TAP ENGINE`).

## 5. Audio

Three original 16 kHz mono 16-bit PCM WAV files generated deterministically by `tools/generate_vehicle_assets.py` (total ~95 KB):

- `Assets/Game/Audio/Vehicles/RaahiEngineLoop.wav` (2.0 s seamless zero-crossing loop; pitch and volume modulate smoothly with simulated engine RPM)
- `Assets/Game/Audio/Vehicles/RaahiEngineStart.wav` (0.65 s electric starter + combustion catch)
- `Assets/Game/Audio/Vehicles/RaahiImpact.wav` (0.35 s velocity-scaled collision thud)

`MotorcycleAudio` uses local 3D `AudioSource`s that automatically respect `AudioManager`'s `AudioListener.volume` and `AudioListener.pause`.

## 6. Tests and verification status

| Check | Actual result here |
|---|---|
| 57 C# files grammar parsed (`tools/validate_foundation.py`) | PASS — syntax only, not Unity compilation |
| 40 serialized YAML/GUID/prefab/scene checks (851 checks) | PASS |
| 6 world asset/layout checks (`tools/validate_world_assets.py`) | PASS |
| 5 vehicle asset/prefab/tuning/audio/spawn checks (`tools/validate_vehicle_assets.py`) | PASS |
| EditMode `MotorcycleStateTests` (definition, engine/accel/cap, brake/reverse, steer/lean, gears/status, input exclusivity) | WRITTEN, NOT RUN |
| PlayMode `MotorcyclePlayTests` (enter/start/stop/accel/brake/reverse/exit, steer/lean/rider animation, wall collision, follow camera & obstruction, multi-touch HUD & pause, blocked-side safe exit) | WRITTEN, NOT RUN |
| Unity 6000.0.32f1 compilation & Test Runner execution | NOT RUN — blocker |
| Physical Android riding, touch feel & sustained 30 FPS profiling | NOT RUN — blocker |

## 7. Required Unity / Android acceptance steps

1. Open the repo in **Unity 6000.0.32f1**, let packages resolve and confirm zero Console compile errors.
2. Run **EditMode → Run All** (`MotorcycleStateTests` + earlier suites) and **PlayMode → Run All** (`MotorcyclePlayTests`, `WorldRouteTests`, `PlayerControllerTests`, `FoundationPlayTests`).
3. Play `Bootstrap → New Game`, walk 5 m north-east to the parked **Raahi 125** in Peepalgaon, press **USE / E** to mount, test **ENGINE** off/on, ride the full road to **Saanjh Bazaar**, test braking, reverse, tight turns, wall bump, camera orbit and dismounting near walls/buildings.
4. Re-run **Sheru Bhai → World → Materialize Terrain and World Scene** if updating a previously materialized scene so the linked `Raahi125` prefab instance is saved cleanly (kept non-static).
5. Build and test the development APK on an Android phone with multi-touch driving controls, checking responsiveness, pause/background resume and frame-time stability.
