using UnityEngine;

namespace ApnaShehar.Player
{
    /// <summary>
    /// Smooth third-person orbit camera with wall-clipping avoidance.
    ///
    /// Hand-rolled instead of Cinemachine to keep the prototype zero-setup
    /// (no virtual camera / Brain wiring). Can be swapped for a Cinemachine
    /// follow camera later without touching the rest of the game.
    /// </summary>
    public class PlayerCameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _targetOffset = new Vector3(0f, 1.6f, 0f);

        [Header("Distance")]
        [SerializeField] private float _distance = 5f;
        [SerializeField] private float _minDistance = 1.2f;
        [SerializeField] private float _maxDistance = 9f;

        [Header("Look")]
        [SerializeField] private float _xSensitivity = 1f;
        [SerializeField] private float _ySensitivity = 1f;
        [SerializeField] private float _minPitch = -30f;
        [SerializeField] private float _maxPitch = 70f;

        [Header("Smoothing")]
        [SerializeField] private float _followSmoothTime = 0.08f;
        [SerializeField] private float _rotationLerpSpeed = 14f;

        [Header("Collision")]
        [SerializeField] private float _collisionRadius = 0.25f;
        [SerializeField] private LayerMask _collisionMask = ~0;

        /// <summary>Multiplies both axes; settings menu hook.</summary>
        public float Sensitivity
        {
            get => _sensitivity;
            set => _sensitivity = Mathf.Max(0f, value);
        }

        /// <summary>Desired orbit distance; settings menu hook.</summary>
        public float Distance
        {
            get => _distance;
            set => _distance = Mathf.Clamp(value, _minDistance, _maxDistance);
        }

        public Transform Target
        {
            get => _target;
            set => _target = value;
        }

        private float _sensitivity = 1f;
        private float _yaw;
        private float _pitch = 15f;
        private Vector3 _smoothedPivot;
        private Vector3 _followVelocity;
        private PlayerInputHandler _input;
        private readonly RaycastHit[] _castBuffer = new RaycastHit[8];

        private void Start()
        {
            if (_target == null)
            {
                var movement = FindFirstObjectByType<PlayerMovement>();
                if (movement != null)
                    _target = movement.transform;
            }

            _input = FindFirstObjectByType<PlayerInputHandler>();

            if (_target != null)
            {
                _smoothedPivot = _target.position + _targetOffset;
                _yaw = _target.eulerAngles.y;
                SnapToOrbit();
            }
        }

        private void LateUpdate()
        {
            if (_target == null) return;

            Vector2 look = _input != null ? _input.LookDelta : Vector2.zero;
            _yaw += look.x * _xSensitivity * _sensitivity;
            _pitch = Mathf.Clamp(
                _pitch - look.y * _ySensitivity * _sensitivity, _minPitch, _maxPitch);

            Vector3 desiredPivot = _target.position + _targetOffset;
            _smoothedPivot = Vector3.SmoothDamp(
                _smoothedPivot, desiredPivot, ref _followVelocity, _followSmoothTime);

            Quaternion orbit = Quaternion.Euler(_pitch, _yaw, 0f);

            // Pull the camera in when a wall would clip through it. The cast starts
            // inside the player's own capsule, so player hits are filtered out —
            // otherwise an initial-overlap hit would pin the camera at min distance.
            float distance = _distance;
            Vector3 back = orbit * Vector3.back;
            int hitCount = Physics.SphereCastNonAlloc(
                _smoothedPivot, _collisionRadius, back, _castBuffer,
                _distance, _collisionMask, QueryTriggerInteraction.Ignore);

            float closest = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                var hitCollider = _castBuffer[i].collider;
                if (hitCollider == null) continue;
                if (hitCollider.transform.IsChildOf(_target)) continue; // player body

                if (_castBuffer[i].distance < closest)
                    closest = _castBuffer[i].distance;
            }

            if (closest < float.MaxValue)
                distance = Mathf.Max(_minDistance * 0.4f, closest - 0.05f);

            transform.position = _smoothedPivot + back * distance;

            Quaternion lookRotation = Quaternion.LookRotation(
                _smoothedPivot - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, lookRotation,
                1f - Mathf.Exp(-_rotationLerpSpeed * Time.deltaTime));
        }

        private void SnapToOrbit()
        {
            Quaternion orbit = Quaternion.Euler(_pitch, _yaw, 0f);
            transform.position = _smoothedPivot + (orbit * Vector3.back) * _distance;
            transform.rotation = Quaternion.LookRotation(
                _smoothedPivot - transform.position, Vector3.up);
        }
    }
}
