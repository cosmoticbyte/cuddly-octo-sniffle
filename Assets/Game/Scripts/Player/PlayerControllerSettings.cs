using UnityEngine;

namespace SheruBhai.Player
{
    [CreateAssetMenu(menuName = "Sheru Bhai/Player Controller Settings")]
    public sealed class PlayerControllerSettings : ScriptableObject
    {
        [Header("Locomotion (metres/second)")]
        [Min(0.1f)] public float walkSpeed = 2f;
        [Min(0.1f)] public float runSpeed = 4f;
        [Min(0.1f)] public float sprintSpeed = 6.3f;
        [Min(1f)] public float acceleration = 16f;
        [Min(1f)] public float deceleration = 22f;
        [Min(30f)] public float turnSpeed = 540f;
        [Range(0f, 1f)] public float airControl = 0.35f;
        [Header("Jump and support")]
        [Min(0.1f)] public float jumpHeight = 1.1f;
        public float gravity = -24f;
        [Min(1f)] public float terminalSpeed = 42f;
        [Range(0f, 0.2f)] public float coyoteTime = 0.09f;
        [Range(0f, 0.2f)] public float jumpBuffer = 0.12f;
        [Range(0.02f, 0.15f)] public float groundReach = 0.07f;
        public LayerMask groundMask = ~0;
        [Header("Camera")]
        public Vector3 cameraPivot = new Vector3(0f, 1.45f, 0f);
        [Range(2f, 7f)] public float cameraDistance = 4.2f;
        [Range(1f, 5f)] public float minCameraDistance = 2.4f;
        [Range(4f, 9f)] public float maxCameraDistance = 6.2f;
        [Tooltip("Metres of orbit distance per unit of zoom input (one mouse-wheel notch or ~10% of screen height on touch).")]
        [Range(0.2f, 4f)] public float zoomStep = 1.2f;
        [Range(0.05f, 0.3f)] public float cameraRadius = 0.2f;
        [Range(0.01f, 0.3f)] public float cameraSmoothTime = 0.07f;
        public Vector2 pitchLimits = new Vector2(-25f, 65f);
        public LayerMask cameraMask = ~0;
        // User-facing distance range. The configured cameraDistance is always inside it.
        public float ClampCameraDistance(float distance)
            => Mathf.Clamp(distance, Mathf.Min(minCameraDistance, cameraDistance), Mathf.Max(maxCameraDistance, cameraDistance));
        [Header("Safety")]
        public float recoveryHeight = -15f;
    }
}
