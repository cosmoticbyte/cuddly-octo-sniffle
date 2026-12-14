using SheruBhai.Core;
using SheruBhai.Player;
using UnityEngine;

namespace SheruBhai.CameraSystem
{
    [RequireComponent(typeof(UnityEngine.Camera))]
    [DefaultExecutionOrder(200)]
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        private Transform target;
        private PlayerControllerSettings settings;
        private InputManager input;
        private PlayerMotor motor;
        private ProceduralCharacter visual;
        private readonly Collider[] overlaps = new Collider[16];
        private Vector3 pivot, followVelocity;
        private float yaw, pitch = 15f, distance;
        private readonly RaycastHit[] hits = new RaycastHit[32];
        public float CurrentDistance => distance;
        public float Sensitivity
        {
            get => input != null ? input.LookSensitivity : 1f;
            set { if (input != null) input.LookSensitivity = Mathf.Clamp(value, 0.3f, 3f); }
        }
        public void Bind(PlayerMotor actor, InputManager source)
        {
            if (motor != null) motor.Recovered -= Snap;
            motor = actor; visual = actor.GetComponentInChildren<ProceduralCharacter>(); target = actor.transform; settings = actor.Settings; input = source;
            motor.Recovered += Snap;
            GetComponent<UnityEngine.Camera>().nearClipPlane = 0.08f;
            Snap();
        }
        public void Snap()
        {
            if (target == null) return;
            pivot = target.position + settings.cameraPivot;
            followVelocity = Vector3.zero; yaw = target.eulerAngles.y;
            ResolvePosition(1f, true);
        }
        private void LateUpdate() => Tick(Time.deltaTime);
        public void Tick(float deltaTime)
        {
            if (target == null || input == null || !input.GameplayEnabled || deltaTime <= 0f) return;
            Vector2 look = input.Look * Mathf.Clamp(input.LookSensitivity, 0.3f, 3f);
            yaw = Mathf.Repeat(yaw + look.x, 360f);
            pitch = Mathf.Clamp(pitch - look.y, settings.pitchLimits.x, settings.pitchLimits.y);
            Vector3 desiredPivot = target.position + settings.cameraPivot;
            pivot = Vector3.SmoothDamp(pivot, desiredPivot,
                ref followVelocity, settings.cameraSmoothTime, Mathf.Infinity, deltaTime);
            // Smooth follow must not drag the cast origin through a corner or door frame.
            int overlapCount = Physics.OverlapSphereNonAlloc(pivot, settings.cameraRadius, overlaps,
                settings.cameraMask, QueryTriggerInteraction.Ignore);
            bool blocked = overlapCount == overlaps.Length;
            for (int i = 0; i < overlapCount; i++)
                if (!overlaps[i].transform.IsChildOf(target)) blocked = true;
            Vector3 separation = pivot - desiredPivot;
            if (separation.sqrMagnitude > 0.0001f && AllowedDistance(desiredPivot, separation.normalized, separation.magnitude) < separation.magnitude)
                blocked = true;
            if (blocked) { pivot = desiredPivot; followVelocity = Vector3.zero; }
            ResolvePosition(deltaTime, false);
        }
        private void ResolvePosition(float dt, bool snap)
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 back = rotation * Vector3.back;
            float allowed = AllowedDistance(pivot, back, settings.cameraDistance);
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
                if (results[i].collider != null && !results[i].collider.transform.IsChildOf(target))
                    allowed = Mathf.Min(allowed, Mathf.Max(0f, results[i].distance - 0.04f));
            return allowed;
        }
        private void OnDestroy() { if (motor != null) motor.Recovered -= Snap; }
    }
}
