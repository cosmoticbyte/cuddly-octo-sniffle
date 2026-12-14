using System;
using SheruBhai.Core;
using UnityEngine;

namespace SheruBhai.Player
{
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(100)]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private PlayerControllerSettings settings;
        private CharacterController controller;
        private InputManager input;
        private Transform cameraFrame;
        private readonly RaycastHit[] supportHits = new RaycastHit[32];
        private Vector3 horizontal, spawnPosition;
        private Quaternion spawnRotation;
        private float vertical, coyote, bufferedJump, airborneTime, landingTime, groundStepOffset;
        private bool jumpConsumed, turningIdle;
        public bool Grounded { get; private set; }
        public float Speed { get; private set; }
        public float VerticalSpeed => vertical;
        public float TurnRate { get; private set; }
        public float LandingTime => landingTime;
        public int JumpCount { get; private set; }
        public bool IsSprinting => input != null && input.SprintHeld && Speed > settings.runSpeed;
        public PlayerControllerSettings Settings => settings;
        public event Action Jumped;
        public event Action Landed;
        public event Action Recovered;
        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            groundStepOffset = controller.stepOffset;
            spawnPosition = transform.position; spawnRotation = transform.rotation;
        }
        public void Bind(InputManager source, Transform cameraTransform)
        {
            if (settings == null || settings.gravity >= 0f || settings.walkSpeed <= 0f || settings.runSpeed < settings.walkSpeed
                || settings.sprintSpeed < settings.runSpeed || settings.jumpHeight <= 0f)
                throw new InvalidOperationException("PlayerMotor requires valid speeds, jump height and negative gravity.");
            input = source ?? throw new ArgumentNullException(nameof(source));
            cameraFrame = cameraTransform;
        }
        private void Update()
        {
            if (input == null || !input.GameplayEnabled || !controller.enabled) { Speed = 0f; TurnRate = 0f; return; }
            Simulate(Time.deltaTime);
        }
        public void Simulate(float deltaTime)
        {
            if (input == null || !input.GameplayEnabled || !controller.enabled || deltaTime <= 0f) return;
            float dt = Mathf.Min(deltaTime, 0.1f);
            bool wasGrounded = Grounded;
            Grounded = vertical <= 0f && ProbeGround();
            if (Grounded)
            {
                if (!wasGrounded && airborneTime > 0.08f) { landingTime = 0.17f; Landed?.Invoke(); }
                airborneTime = 0f;
                coyote = settings.coyoteTime;
                jumpConsumed = false;
                vertical = -2f;
            }
            else { airborneTime += dt; coyote -= dt; }
            landingTime = Mathf.Max(0f, landingTime - dt);
            bufferedJump = input.JumpPressed ? Mathf.Max(settings.jumpBuffer, dt) : bufferedJump - dt;
            if (bufferedJump > 0f && (Grounded || coyote > 0f) && !jumpConsumed)
            {
                vertical = Mathf.Sqrt(settings.jumpHeight * -2f * settings.gravity);
                bufferedJump = coyote = 0f;
                jumpConsumed = true; Grounded = false; JumpCount++; Jumped?.Invoke();
            }
            Vector2 move = input.Move;
            Vector3 forward = cameraFrame != null ? cameraFrame.forward : Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 direction = forward * move.y + Vector3.Cross(Vector3.up, forward) * move.x;
            float tiredness = GameManager.Instance != null && GameManager.Instance.Needs != null
                ? GameManager.Instance.Needs.SpeedMultiplier
                : 1f;
            float maximumSpeed = (input.SprintHeld ? settings.sprintSpeed : input.RunHeld ? settings.runSpeed : settings.walkSpeed) * tiredness;
            Vector3 desired = direction * maximumSpeed;
            float acceleration = desired.sqrMagnitude < horizontal.sqrMagnitude ? settings.deceleration : settings.acceleration;
            horizontal = Vector3.MoveTowards(horizontal, desired, acceleration * (Grounded ? 1f : settings.airControl) * dt);
            float previousYaw = transform.eulerAngles.y;
            if (direction.sqrMagnitude > 0.001f)
            {
                turningIdle = false;
                RotateToward(direction, dt);
            }
            else if (Grounded)
            {
                float yaw = Vector3.SignedAngle(transform.forward, forward, Vector3.up);
                if (Mathf.Abs(yaw) > 85f) turningIdle = true;
                if (turningIdle) { RotateToward(forward, dt, 0.45f); if (Mathf.Abs(yaw) < 4f) turningIdle = false; }
            }
            TurnRate = Mathf.DeltaAngle(previousYaw, transform.eulerAngles.y) / dt;
            vertical = Mathf.Max(vertical + settings.gravity * dt, -settings.terminalSpeed);
            float stepOffset = Grounded ? groundStepOffset : 0f;
            if (controller.stepOffset != stepOffset) controller.stepOffset = stepOffset;
            Vector3 before = transform.position;
            CollisionFlags flags = controller.Move((horizontal + Vector3.up * vertical) * dt);
            if ((flags & CollisionFlags.Above) != 0 && vertical > 0f) vertical = 0f;
            Vector3 displacement = transform.position - before; displacement.y = 0f;
            Speed = displacement.magnitude / dt;
            if (transform.position.y < settings.recoveryHeight) Recover();
        }
        private void RotateToward(Vector3 direction, float dt, float multiplier = 1f)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction, Vector3.up), settings.turnSpeed * multiplier * dt);
        }
        private bool ProbeGround()
        {
            float radius = controller.radius * 0.85f;
            Vector3 feet = transform.position + controller.center - Vector3.up * (controller.height * 0.5f);
            Vector3 origin = feet + Vector3.up * (radius + 0.1f);
            float distance = 0.1f + settings.groundReach;
            int count = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, supportHits, distance,
                settings.groundMask, QueryTriggerInteraction.Ignore);
            // Crowded query buffers must not silently drop the floor.
            var hits = count == supportHits.Length
                ? Physics.SphereCastAll(origin, radius, Vector3.down, distance, settings.groundMask, QueryTriggerInteraction.Ignore)
                : supportHits;
            if (hits != supportHits) count = hits.Length;
            float minNormal = Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad);
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform)) continue;
                if (IsWalkable(hit.normal, minNormal) && hit.point.y <= feet.y + settings.groundReach) return true;
            }
            return false;
        }
        public static bool IsWalkable(Vector3 normal, float minimumUpDot) => Vector3.Dot(normal, Vector3.up) >= minimumUpDot;
        public void ResetMotion()
        {
            horizontal = Vector3.zero; vertical = 0f; Speed = TurnRate = 0f;
            coyote = bufferedJump = airborneTime = landingTime = 0f; Grounded = false; jumpConsumed = true;
            input?.ResetMobile();
        }
        public void NotifyTeleported() => Recovered?.Invoke();
        public void Recover()
        {
            controller.enabled = false; transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            controller.enabled = true; ResetMotion(); Recovered?.Invoke();
        }
        private void OnDisable() => ResetMotion();
    }
}
