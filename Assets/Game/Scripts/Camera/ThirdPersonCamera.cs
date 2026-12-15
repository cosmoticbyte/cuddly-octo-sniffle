using System;
using SheruBhai.Core;
using SheruBhai.Player;
using UnityEngine;

namespace SheruBhai.CameraSystem
{
    [RequireComponent(typeof(UnityEngine.Camera))]
    [DefaultExecutionOrder(200)]
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        private Transform target, vehicleTarget;
        private Func<float> vehicleSpeedProvider;
        private PlayerControllerSettings settings;
        private InputManager input;
        private PlayerMotor motor;
        private ProceduralCharacter visual;
        private readonly Collider[] overlaps = new Collider[16];
        private Vector3 pivot, followVelocity;
        private float yaw, pitch = 15f, distance, manualLookCooldown, zoomOffset;
        private readonly RaycastHit[] hits = new RaycastHit[32];

        public float CurrentDistance => distance;
        // Collision-independent distance the user asked for (settings + zoom offset, clamped to the allowed range).
        public float RequestedDistance => DesiredDistance();
        public float ZoomOffset => zoomOffset;
        public bool IsVehicleMode => vehicleTarget != null;
        public float Sensitivity
        {
            get => input != null ? input.LookSensitivity : 1f;
            set { if (input != null) input.LookSensitivity = Mathf.Clamp(value, 0.3f, 3f); }
        }
        public void Bind(PlayerMotor actor, InputManager source)
        {
            if (motor != null) motor.Recovered -= Snap;
            motor = actor; visual = actor.GetComponentInChildren<ProceduralCharacter>(); target = actor.transform; settings = actor.Settings; input = source;
            zoomOffset = 0f;
            motor.Recovered += Snap;
            GetComponent<UnityEngine.Camera>().nearClipPlane = 0.08f;
            Snap();
        }
        public void EnterVehicle(Transform vehicle, Func<float> speedProvider)
        {
            vehicleTarget = vehicle;
            vehicleSpeedProvider = speedProvider;
            manualLookCooldown = 0f;
            if (vehicle != null)
            {
                pitch = Mathf.Clamp(pitch, 8f, 28f);
                yaw = vehicle.eulerAngles.y;
            }
        }
        public void ExitVehicle()
        {
            vehicleTarget = null;
            vehicleSpeedProvider = null;
            manualLookCooldown = 0f;
        }
        public void Snap()
        {
            Transform active = ActiveTarget();
            if (active == null || settings == null) return;
            pivot = DesiredPivot(active);
            followVelocity = Vector3.zero; yaw = active.eulerAngles.y;
            ResolvePosition(1f, true);
        }
        private void LateUpdate() => Tick(Time.deltaTime);
        public void Tick(float deltaTime)
        {
            Transform active = ActiveTarget();
            if (active == null || input == null || !input.GameplayEnabled || deltaTime <= 0f) return;
            Vector2 look = input.Look * Mathf.Clamp(input.LookSensitivity, 0.3f, 3f);
            if (look.sqrMagnitude > 0.0001f) manualLookCooldown = 1.8f;
            else manualLookCooldown = Mathf.Max(0f, manualLookCooldown - deltaTime);

            yaw = Mathf.Repeat(yaw + look.x, 360f);
            pitch = Mathf.Clamp(pitch - look.y, settings.pitchLimits.x, settings.pitchLimits.y);

            // User distance adjustment (mouse wheel / two-finger pinch). Positive zoom moves the camera closer;
            // the stored offset survives frames without input and is clamped to the settings range.
            float zoom = input.Zoom;
            if (Mathf.Abs(zoom) > 0.0001f)
            {
                float baseDistance = settings.cameraDistance;
                float adjusted = settings.ClampCameraDistance(baseDistance + zoomOffset - zoom * settings.zoomStep);
                zoomOffset = adjusted - baseDistance;
            }

            if (vehicleTarget != null && manualLookCooldown <= 0f)
            {
                float speed = vehicleSpeedProvider != null ? Mathf.Abs(vehicleSpeedProvider()) : 0f;
                float alignRate = Mathf.Lerp(2.2f, 6.2f, Mathf.Clamp01(speed / 12f));
                yaw = Mathf.LerpAngle(yaw, vehicleTarget.eulerAngles.y, 1f - Mathf.Exp(-alignRate * deltaTime));
                pitch = Mathf.Lerp(pitch, 15f, 1f - Mathf.Exp(-3f * deltaTime));
            }

            Vector3 desiredPivot = DesiredPivot(active);
            float smooth = vehicleTarget != null ? 0.08f : settings.cameraSmoothTime;
            pivot = Vector3.SmoothDamp(pivot, desiredPivot, ref followVelocity, smooth, Mathf.Infinity, deltaTime);
            // Smooth follow must not drag the cast origin through a corner or door frame.
            int overlapCount = Physics.OverlapSphereNonAlloc(pivot, settings.cameraRadius, overlaps,
                settings.cameraMask, QueryTriggerInteraction.Ignore);
            bool blocked = overlapCount == overlaps.Length;
            for (int i = 0; i < overlapCount; i++)
                if (!IsIgnoredTransform(overlaps[i].transform)) blocked = true;
            Vector3 separation = pivot - desiredPivot;
            if (separation.sqrMagnitude > 0.0001f && AllowedDistance(desiredPivot, separation.normalized, separation.magnitude) < separation.magnitude)
                blocked = true;
            if (blocked) { pivot = desiredPivot; followVelocity = Vector3.zero; }
            ResolvePosition(deltaTime, false);
        }
        private Transform ActiveTarget() => vehicleTarget != null ? vehicleTarget : target;
        private Vector3 DesiredPivot(Transform active) => vehicleTarget != null
            ? vehicleTarget.position + Vector3.up * 1.45f
            : active.position + settings.cameraPivot;
        private float DesiredDistance()
        {
            if (vehicleTarget != null)
            {
                float speed = vehicleSpeedProvider != null ? Mathf.Abs(vehicleSpeedProvider()) : 0f;
                return Mathf.Lerp(4.5f, 5.6f, Mathf.Clamp01(speed / 18f));
            }
            return settings.ClampCameraDistance(settings.cameraDistance + zoomOffset);
        }
        private bool IsIgnoredTransform(Transform candidate)
        {
            if (candidate == null) return true;
            if (target != null && candidate.IsChildOf(target)) return true;
            if (vehicleTarget != null && candidate.IsChildOf(vehicleTarget)) return true;
            return false;
        }
        private void ResolvePosition(float dt, bool snap)
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 back = rotation * Vector3.back;
            float allowed = AllowedDistance(pivot, back, DesiredDistance());
            // Retract immediately. Only restoration is smoothed; no minimum that pushes through a wall.
            distance = snap || allowed < distance ? allowed : Mathf.Lerp(distance, allowed, 1f - Mathf.Exp(-9f * dt));
            transform.SetPositionAndRotation(pivot + back * distance, rotation);
            if (visual != null) visual.SetVisible(distance > 0.55f);
        }
        private float AllowedDistance(Vector3 origin, Vector3 direction, float maximum)
        {
            float allowed = maximum;
            int count = Physics.SphereCastNonAlloc(origin, settings.cameraRadius, direction, hits,
                allowed, settings.cameraMask, QueryTriggerInteraction.Ignore);
            var results = count == hits.Length
                ? Physics.SphereCastAll(origin, settings.cameraRadius, direction, allowed, settings.cameraMask, QueryTriggerInteraction.Ignore)
                : hits;
            if (results != hits) count = results.Length;
            for (int i = 0; i < count; i++)
                if (results[i].collider != null && !IsIgnoredTransform(results[i].collider.transform))
                    allowed = Mathf.Min(allowed, Mathf.Max(0f, results[i].distance - 0.04f));
            return allowed;
        }
        private void OnDestroy() { if (motor != null) motor.Recovered -= Snap; }
    }
}
