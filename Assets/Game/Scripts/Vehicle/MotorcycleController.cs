using System;
using SheruBhai.CameraSystem;
using SheruBhai.Core;
using SheruBhai.Interaction;
using SheruBhai.Player;
using UnityEngine;
using UnityEngine.AI;

namespace SheruBhai.Vehicle
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    [DefaultExecutionOrder(110)]
    public sealed class MotorcycleController : MonoBehaviour
    {
        [SerializeField] private MotorcycleDefinition definition;

        private Rigidbody body;
        private BoxCollider chassisCollider;
        private PhysicsMaterial chassisMaterial;
        private MotorcycleVisuals visuals;
        private MotorcycleAudio audioRig;
        private GameManager game;
        private ThirdPersonCamera followCamera;

        private Transform rider;
        private Transform riderOriginalParent;
        private PlayerMotor riderMotor;
        private CharacterController riderController;
        private PlayerInteractor riderInteractor;
        private ProceduralCharacter riderCharacter;
        private Action<string> notifyCallback;

        private Vector3 spawnPosition, lastSafePosition;
        private Quaternion spawnRotation, lastSafeRotation;
        private Vector3 transitionStartPos, transitionEndPos;
        private Quaternion transitionStartRot, transitionEndRot;
        private float transitionElapsed, engineStartTimer;
        private float currentSteerInput;
        private Vector3 groundNormal = Vector3.up;
        private readonly RaycastHit[] rayHits = new RaycastHit[16];
        private readonly Collider[] exitOverlaps = new Collider[16];

        public MotorcycleDefinition Definition => definition;
        public Rigidbody Body => body;
        public MotorcycleVisuals Visuals => visuals;
        public EngineState Engine { get; private set; } = EngineState.Off;
        public RiderState Rider { get; private set; } = RiderState.Vacant;
        public Transform CurrentRider => rider;
        public bool Grounded { get; private set; }
        public float ForwardSpeed { get; private set; }
        public float SpeedKmh => MotorcycleState.ComputeSpeedKmh(ForwardSpeed);
        public DriveGear Gear => MotorcycleState.ComputeGear(Engine, ForwardSpeed);
        public bool IsBraking { get; private set; }
        public bool IsReversing { get; private set; }
        public float CurrentLeanAngle { get; private set; }
        public float CurrentSteerAngle { get; private set; }
        public float EngineRpmNormalized { get; private set; }
        public int CollisionCount { get; private set; }
        public float LastImpactSpeed { get; private set; }
        public string StatusText => MotorcycleState.FormatStatus(Engine, Rider, Gear, IsBraking, IsReversing, SpeedKmh);

        public event Action<EngineState> EngineChanged;
        public event Action<RiderState> RiderChanged;

        private void Awake()
        {
            if (definition == null) definition = Resources.Load<MotorcycleDefinition>("Vehicles/Raahi125");
            if (definition == null) throw new InvalidOperationException("Missing Resources/Vehicles/Raahi125 MotorcycleDefinition asset.");
            definition.Validate();

            body = GetComponent<Rigidbody>();
            chassisCollider = GetComponent<BoxCollider>();
            chassisCollider.center = new Vector3(0f, 0.58f, 0f);
            chassisCollider.size = new Vector3(0.56f, 0.94f, 1.88f);
            chassisMaterial = new PhysicsMaterial("RaahiChassisPhysics")
            {
                dynamicFriction = 0.04f,
                staticFriction = 0.04f,
                bounciness = 0.05f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            chassisCollider.sharedMaterial = chassisMaterial;

            body.mass = definition.mass;
            body.automaticCenterOfMass = false;
            body.centerOfMass = definition.centerOfMass;
            body.linearDamping = 0.08f;
            body.angularDamping = 4.5f;
            body.useGravity = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.constraints = RigidbodyConstraints.None;

            visuals = GetComponent<MotorcycleVisuals>();
            if (visuals == null) visuals = gameObject.AddComponent<MotorcycleVisuals>();
            visuals.EnsureBuilt();

            audioRig = GetComponent<MotorcycleAudio>();
            if (audioRig == null) audioRig = gameObject.AddComponent<MotorcycleAudio>();
            audioRig.Initialize(definition);

            if (GetComponent<MotorcycleInteractable>() == null)
            {
                var interactable = gameObject.AddComponent<MotorcycleInteractable>();
                interactable.displayName = definition.vehicleName;
                interactable.localPromptPoint = new Vector3(0f, 0.95f, 0f);
            }

            // Carve NavMesh while parked so walking NPCs smoothly steer around the motorcycle.
            var obstacle = GetComponent<NavMeshObstacle>();
            if (obstacle == null) obstacle = gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0f, 0.58f, 0f);
            obstacle.size = new Vector3(0.85f, 1.1f, 2.05f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;

            spawnPosition = lastSafePosition = transform.position;
            spawnRotation = lastSafeRotation = transform.rotation;
        }

        private void Start()
        {
            game = GameManager.Instance;
            if (UnityEngine.Camera.main != null)
                followCamera = UnityEngine.Camera.main.GetComponent<ThirdPersonCamera>();
        }

        public bool TryMount(Transform actor, Action<string> notify = null)
        {
            if (Rider != RiderState.Vacant || actor == null) return false;
            var motor = actor.GetComponent<PlayerMotor>();
            var cc = actor.GetComponent<CharacterController>();
            if (motor == null || cc == null) return false;

            if (game == null) game = GameManager.Instance;
            if (followCamera == null && UnityEngine.Camera.main != null)
                followCamera = UnityEngine.Camera.main.GetComponent<ThirdPersonCamera>();

            rider = actor;
            riderOriginalParent = actor.parent;
            riderMotor = motor;
            riderController = cc;
            riderInteractor = actor.GetComponent<PlayerInteractor>();
            riderCharacter = actor.GetComponentInChildren<ProceduralCharacter>();
            notifyCallback = notify;

            riderMotor.ResetMotion();
            riderMotor.enabled = false;
            riderController.enabled = false;
            if (riderInteractor != null) riderInteractor.enabled = false;

            if (game != null)
            {
                game.Input.SetVehicleMode(true);
                game.Players.SetActiveVehicle(this);
            }
            followCamera?.EnterVehicle(transform, () => ForwardSpeed);

            transitionStartPos = rider.position;
            transitionStartRot = rider.rotation;
            transitionElapsed = 0f;
            SetRiderState(RiderState.Mounting);
            riderCharacter?.SetVehiclePose(true, CharacterMotion.MountBike, 0f, 0f, 0f, 0f);
            notifyCallback?.Invoke("Mounting " + definition.vehicleName + "...");
            return true;
        }

        public bool TryDismount(Action<string> notify = null)
        {
            if (Rider != RiderState.Riding || rider == null) return false;
            var messenger = notify ?? notifyCallback;
            if (Mathf.Abs(ForwardSpeed) > definition.maxExitSpeed)
            {
                messenger?.Invoke("Slow down to exit " + definition.vehicleName + ".");
                return false;
            }

            Vector3 safePos = FindSafeExitPosition();
            StopEngine(false);

            rider.SetParent(riderOriginalParent, true);
            transitionStartPos = rider.position;
            transitionStartRot = rider.rotation;
            transitionEndPos = safePos;
            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
            transitionEndRot = Quaternion.LookRotation(flatForward.normalized, Vector3.up);
            transitionElapsed = 0f;
            SetRiderState(RiderState.Dismounting);
            riderCharacter?.SetVehiclePose(true, CharacterMotion.DismountBike, 0f, 0f, 0f, 0f);
            messenger?.Invoke("Dismounting " + definition.vehicleName + ".");
            return true;
        }

        public void StartEngine(bool notify = true)
        {
            if (Engine == EngineState.Running || Engine == EngineState.Starting) return;
            engineStartTimer = 0f;
            SetEngineState(EngineState.Starting);
            audioRig?.PlayEngineStart();
            if (notify) notifyCallback?.Invoke(definition.vehicleName + " engine starting...");
        }

        public void StopEngine(bool notify = true)
        {
            if (Engine == EngineState.Off) return;
            engineStartTimer = 0f;
            SetEngineState(EngineState.Off);
            if (notify) notifyCallback?.Invoke(definition.vehicleName + " engine stopped.");
        }

        public void ToggleEngine()
        {
            if (Engine == EngineState.Off || Engine == EngineState.Stopping) StartEngine();
            else StopEngine();
        }

        private void Update()
        {
            if (game == null) game = GameManager.Instance;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (game != null && game.State != GameState.Playing) return;

            UpdateEngineState(dt);
            UpdateRiderTransition(dt);

            if (Rider == RiderState.Riding && game != null && game.Input.GameplayEnabled)
            {
                if (game.Input.VehicleEnginePressed) ToggleEngine();
                if (game.Input.VehicleExitPressed) TryDismount();
            }

            UpdateVisualsAndAudio(dt);
        }

        private void FixedUpdate()
        {
            if (game == null) game = GameManager.Instance;
            if (game != null && game.State != GameState.Playing) return;
            SimulatePhysics(Time.fixedDeltaTime, ReadCurrentInput());
        }

        public MotorcycleInput ReadCurrentInput()
        {
            if (Rider != RiderState.Riding || game == null || !game.Input.GameplayEnabled)
                return default;
            return new MotorcycleInput(
                game.Input.VehicleThrottle,
                game.Input.VehicleBrake,
                game.Input.VehicleSteer,
                game.Input.VehicleExitPressed,
                game.Input.VehicleEnginePressed);
        }

        public void SimulatePhysics(float dt, MotorcycleInput input)
        {
            if (dt <= 0f || body == null || definition == null) return;

            currentSteerInput = Rider == RiderState.Riding ? input.Steer : 0f;
            bool frontHit = ProbeWheel(new Vector3(0f, 0.45f, definition.wheelbase * 0.5f), out Vector3 frontNormal);
            bool rearHit = ProbeWheel(new Vector3(0f, 0.45f, -definition.wheelbase * 0.5f), out Vector3 rearNormal);
            Grounded = frontHit || rearHit;

            if (frontHit && rearHit) groundNormal = (frontNormal + rearNormal).normalized;
            else if (frontHit) groundNormal = frontNormal;
            else if (rearHit) groundNormal = rearNormal;
            else groundNormal = Vector3.up;

            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, groundNormal);
            if (forward.sqrMagnitude < 0.001f) forward = transform.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(groundNormal, forward).normalized;

            Vector3 velocity = body.linearVelocity;
            ForwardSpeed = Vector3.Dot(velocity, forward);
            float lateralSpeed = Vector3.Dot(velocity, right);

            if (Grounded)
            {
                float throttle = Rider == RiderState.Riding ? input.Throttle : 0f;
                float brake = Rider == RiderState.Riding ? input.Brake : 0.75f; // Parked brake
                float accel = MotorcycleState.EvaluateLongitudinal(
                    Engine, ForwardSpeed, throttle, brake, definition, out bool braking, out bool reversing);
                IsBraking = braking;
                IsReversing = reversing;

                // Stop cleanly at very low speed when coasting or braking to prevent creep.
                if (Rider != RiderState.Riding && Mathf.Abs(ForwardSpeed) < 0.15f)
                {
                    body.linearVelocity = new Vector3(0f, velocity.y, 0f);
                    ForwardSpeed = 0f;
                }
                else if (Mathf.Abs(accel) > 0.001f)
                {
                    float tuning = accel > 0f && game != null && game.Progression != null ? game.Progression.BikeTuningMultiplier : 1f;
                    body.AddForce(forward * (accel * tuning * body.mass), ForceMode.Force);
                }

                // Clamp overspeed softly along forward axis
                if (ForwardSpeed > definition.maxForwardSpeed)
                {
                    float excess = ForwardSpeed - definition.maxForwardSpeed;
                    body.linearVelocity -= forward * excess;
                    ForwardSpeed = definition.maxForwardSpeed;
                }
                else if (ForwardSpeed < -definition.maxReverseSpeed)
                {
                    float excess = -definition.maxReverseSpeed - ForwardSpeed;
                    body.linearVelocity += forward * excess;
                    ForwardSpeed = -definition.maxReverseSpeed;
                }

                // Lateral tyre grip eliminates sideways drift/sliding
                float lateralAccel = Mathf.Clamp(-lateralSpeed * definition.lateralGrip, -28f, 28f);
                body.AddForce(right * (lateralAccel * body.mass), ForceMode.Force);

                // Speed-sensitive yaw steering
                float steerFactor = MotorcycleState.ComputeSteerFactor(ForwardSpeed, definition.maxForwardSpeed);
                float dirSign = ForwardSpeed >= -0.05f ? 1f : -1f;
                float targetYawRad = currentSteerInput * dirSign * steerFactor * definition.maxTurnRate * Mathf.Deg2Rad;
                Vector3 angVel = body.angularVelocity;
                float currentYaw = Vector3.Dot(angVel, groundNormal);
                float nextYaw = Mathf.Lerp(currentYaw, targetYawRad, 1f - Mathf.Exp(-14f * dt));
                body.angularVelocity = angVel + groundNormal * (nextYaw - currentYaw);

                if (transform.position.y > definition.recoveryHeight + 2f && Vector3.Dot(groundNormal, Vector3.up) > 0.85f)
                {
                    lastSafePosition = transform.position + Vector3.up * 0.1f;
                    Vector3 flat = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                    if (flat.sqrMagnitude > 0.001f) lastSafeRotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
                }
            }
            else
            {
                IsBraking = false;
                IsReversing = false;
            }

            StabilizeUpright(dt);

            if (transform.position.y < definition.recoveryHeight) Recover();
        }

        private bool ProbeWheel(Vector3 localAxleTop, out Vector3 normal)
        {
            normal = Vector3.up;
            Vector3 origin = transform.TransformPoint(localAxleTop);
            Vector3 down = -transform.up;
            float restDistance = localAxleTop.y;
            float maxDistance = restDistance + 0.18f;

            int count = Physics.RaycastNonAlloc(origin, down, rayHits, maxDistance, definition.groundMask, QueryTriggerInteraction.Ignore);
            var hits = count == rayHits.Length
                ? Physics.RaycastAll(origin, down, maxDistance, definition.groundMask, QueryTriggerInteraction.Ignore)
                : rayHits;
            if (hits != rayHits) count = hits.Length;

            float bestDistance = float.PositiveInfinity;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider == null || IsSelfOrRider(hit.collider.transform)) continue;
                if (hit.distance < bestDistance)
                {
                    bestDistance = hit.distance;
                    normal = hit.normal;
                    found = true;
                }
            }
            if (!found || bestDistance > restDistance + 0.08f) return false;

            // Spring-damper suspension with equilibrium preload so ride height sits cleanly on the road.
            float compression = Mathf.Clamp(restDistance - bestDistance, -0.08f, 0.30f);
            float wheelVelUp = Vector3.Dot(body.GetPointVelocity(origin), transform.up);
            float preload = 0.5f * body.mass * Physics.gravity.magnitude;
            float force = Mathf.Max(0f, preload + compression * definition.suspensionSpring - wheelVelUp * definition.suspensionDamper);
            body.AddForceAtPosition(transform.up * force, origin, ForceMode.Force);
            return true;
        }

        private void StabilizeUpright(float dt)
        {
            // Keep the two-wheeled physics chassis upright and aligned with terrain slopes without world-axis gimbal lock.
            Vector3 desiredUp = Grounded ? Vector3.RotateTowards(Vector3.up, groundNormal, 26f * Mathf.Deg2Rad, 0f) : Vector3.up;
            Quaternion correction = Quaternion.FromToRotation(transform.up, desiredUp);
            correction.ToAngleAxis(out float angleDeg, out Vector3 axis);
            if (angleDeg > 180f) angleDeg -= 360f;
            if (Mathf.Abs(angleDeg) > 0.25f && axis.sqrMagnitude > 0.0001f)
            {
                axis.Normalize();
                Vector3 localVel = transform.InverseTransformDirection(body.angularVelocity);
                localVel.x *= Mathf.Exp(-10f * dt);
                localVel.z *= Mathf.Exp(-12f * dt);
                body.angularVelocity = transform.TransformDirection(localVel);
                body.AddTorque(axis * (angleDeg * Mathf.Deg2Rad * definition.mass * 24f), ForceMode.Force);
            }
        }

        private void UpdateEngineState(float dt)
        {
            if (Engine != EngineState.Starting) return;
            engineStartTimer += dt;
            if (engineStartTimer >= definition.engineStartDuration)
            {
                engineStartTimer = definition.engineStartDuration;
                SetEngineState(EngineState.Running);
                notifyCallback?.Invoke(definition.vehicleName + " engine running.");
            }
        }

        private void UpdateRiderTransition(float dt)
        {
            if (Rider == RiderState.Mounting && rider != null)
            {
                transitionElapsed += dt;
                float t = Mathf.Clamp01(transitionElapsed / definition.mountDuration);
                float eased = t * t * (3f - 2f * t);
                Transform seat = visuals.SeatAnchor;
                rider.position = Vector3.Lerp(transitionStartPos, seat.position, eased);
                rider.rotation = Quaternion.Slerp(transitionStartRot, seat.rotation, eased);
                riderCharacter?.SetVehiclePose(true, CharacterMotion.MountBike, eased, 0f, 0f, 0f);
                if (t >= 1f)
                {
                    rider.SetParent(seat, false);
                    rider.localPosition = Vector3.zero;
                    rider.localRotation = Quaternion.identity;
                    SetRiderState(RiderState.Riding);
                    StartEngine();
                }
            }
            else if (Rider == RiderState.Riding && rider != null)
            {
                float leanNorm = definition.maxLeanAngle > 0.1f ? CurrentLeanAngle / definition.maxLeanAngle : 0f;
                var motion = Mathf.Abs(currentSteerInput) > 0.12f ? CharacterMotion.SteerBike : CharacterMotion.RideBike;
                riderCharacter?.SetVehiclePose(true, motion, 1f, currentSteerInput, leanNorm, Mathf.Abs(ForwardSpeed));
            }
            else if (Rider == RiderState.Dismounting && rider != null)
            {
                transitionElapsed += dt;
                float t = Mathf.Clamp01(transitionElapsed / definition.dismountDuration);
                float eased = t * t * (3f - 2f * t);
                rider.position = Vector3.Lerp(transitionStartPos, transitionEndPos, eased);
                rider.rotation = Quaternion.Slerp(transitionStartRot, transitionEndRot, eased);
                riderCharacter?.SetVehiclePose(true, CharacterMotion.DismountBike, eased, 0f, 0f, 0f);
                if (t >= 1f) CompleteDismount();
            }
        }

        private void CompleteDismount()
        {
            if (rider != null)
            {
                rider.SetParent(riderOriginalParent, true);
                rider.SetPositionAndRotation(transitionEndPos, transitionEndRot);
            }
            riderCharacter?.ClearVehiclePose();
            if (riderController != null) riderController.enabled = true;
            if (riderMotor != null) { riderMotor.ResetMotion(); riderMotor.enabled = true; }
            if (riderInteractor != null) riderInteractor.enabled = true;
            followCamera?.ExitVehicle();
            if (game != null)
            {
                game.Input.SetVehicleMode(false);
                game.Players.SetActiveVehicle(null);
            }
            rider = null;
            riderOriginalParent = null;
            riderMotor = null;
            riderController = null;
            riderInteractor = null;
            riderCharacter = null;
            SetRiderState(RiderState.Vacant);
            Physics.SyncTransforms();
        }

        private void UpdateVisualsAndAudio(float dt)
        {
            float targetSteer = currentSteerInput * definition.maxSteerAngle;
            CurrentSteerAngle = Mathf.Lerp(CurrentSteerAngle, targetSteer, 1f - Mathf.Exp(-12f * dt));

            float targetLean = Rider == RiderState.Riding
                ? MotorcycleState.ComputeTargetLean(currentSteerInput, ForwardSpeed, definition.maxForwardSpeed, definition.maxLeanAngle)
                : Rider == RiderState.Vacant ? 5.5f : 0f; // Gentle parked kickstand tilt
            CurrentLeanAngle = Mathf.Lerp(CurrentLeanAngle, targetLean, 1f - Mathf.Exp(-definition.leanSpeed * dt));

            float spinDelta = MotorcycleState.ComputeWheelSpinDelta(ForwardSpeed, definition.wheelRadius, dt);
            visuals?.ApplyVisuals(CurrentLeanAngle, CurrentSteerAngle, spinDelta, Engine == EngineState.Running, IsBraking, Rider == RiderState.Vacant);

            float startProgress = definition.engineStartDuration > 0f ? engineStartTimer / definition.engineStartDuration : 1f;
            float throttle = Rider == RiderState.Riding && game != null ? game.Input.VehicleThrottle : 0f;
            EngineRpmNormalized = MotorcycleState.ComputeEngineRpm(Engine, ForwardSpeed, definition.maxForwardSpeed, throttle, startProgress);
            audioRig?.UpdateEngine(Engine, EngineRpmNormalized, dt);
        }

        public Vector3 FindSafeExitPosition()
        {
            Vector3 flatRight = Vector3.ProjectOnPlane(transform.right, Vector3.up);
            if (flatRight.sqrMagnitude < 0.001f) flatRight = Vector3.right;
            flatRight.Normalize();
            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
            flatForward.Normalize();

            Vector3[] offsets =
            {
                -flatRight * 1.15f,
                flatRight * 1.15f,
                -flatForward * 1.65f,
                flatForward * 1.65f,
                -flatRight * 1.55f - flatForward * 0.6f,
                flatRight * 1.55f - flatForward * 0.6f
            };

            foreach (var offset in offsets)
            {
                Vector3 probeTop = transform.position + offset + Vector3.up * 1.5f;
                if (TryGroundAt(probeTop, 3.5f, out float groundY))
                {
                    Vector3 candidate = new Vector3(probeTop.x, groundY + 0.05f, probeTop.z);
                    if (IsClearForRider(candidate)) return candidate;
                }
            }

            // Last-resort guaranteed safe spot above the seat so the player can never become trapped.
            return transform.position + Vector3.up * 1.25f;
        }

        private bool TryGroundAt(Vector3 top, float maxDist, out float groundY)
        {
            groundY = transform.position.y;
            int count = Physics.RaycastNonAlloc(top, Vector3.down, rayHits, maxDist, definition.groundMask, QueryTriggerInteraction.Ignore);
            float best = float.PositiveInfinity;
            bool hitAny = false;
            for (int i = 0; i < count; i++)
            {
                var hit = rayHits[i];
                if (hit.collider == null || IsSelfOrRider(hit.collider.transform)) continue;
                if (hit.distance < best && Vector3.Dot(hit.normal, Vector3.up) >= 0.65f)
                {
                    best = hit.distance;
                    groundY = hit.point.y;
                    hitAny = true;
                }
            }
            return hitAny;
        }

        private bool IsClearForRider(Vector3 feetPosition)
        {
            Vector3 p0 = feetPosition + Vector3.up * 0.36f;
            Vector3 p1 = feetPosition + Vector3.up * 1.56f;
            int count = Physics.OverlapCapsuleNonAlloc(p0, p1, 0.30f, exitOverlaps, ~0, QueryTriggerInteraction.Ignore);
            if (count == exitOverlaps.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var col = exitOverlaps[i];
                if (col == null || IsSelfOrRider(col.transform)) continue;
                return false;
            }
            return true;
        }

        private bool IsSelfOrRider(Transform candidate)
        {
            if (candidate == null) return true;
            if (candidate.IsChildOf(transform)) return true;
            if (rider != null && candidate.IsChildOf(rider)) return true;
            return false;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision == null || collision.collider == null || IsSelfOrRider(collision.collider.transform)) return;
            // Ignore gentle vertical wheel-downward terrain touches
            float speed = collision.relativeVelocity.magnitude;
            if (speed < 1.2f) return;
            CollisionCount++;
            LastImpactSpeed = speed;
            audioRig?.PlayImpact(speed);

            // Prevent physics bounce spikes from flipping or launching the bike on hard wall hits.
            Vector3 v = body.linearVelocity;
            if (v.y > 2.5f) { v.y = 2.5f; body.linearVelocity = v; }
            if (Rider == RiderState.Riding && speed > 7.5f)
                notifyCallback?.Invoke("Heavy impact! Watch the road.");
        }

        public void Recover()
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(lastSafePosition, lastSafeRotation);
            ForwardSpeed = 0f;
            notifyCallback?.Invoke(definition.vehicleName + " recovered to road.");
        }

        private void SetEngineState(EngineState next)
        {
            if (Engine == next) return;
            Engine = next;
            EngineChanged?.Invoke(next);
        }

        private void SetRiderState(RiderState next)
        {
            if (Rider == next) return;
            Rider = next;
            RiderChanged?.Invoke(next);
        }

        private void OnDestroy()
        {
            if (Rider != RiderState.Vacant && game != null)
            {
                if (game.Players.ActiveVehicle == this) game.Players.SetActiveVehicle(null);
                game.Input?.SetVehicleMode(false);
            }
            if (chassisMaterial != null) Destroy(chassisMaterial);
        }
    }
}
