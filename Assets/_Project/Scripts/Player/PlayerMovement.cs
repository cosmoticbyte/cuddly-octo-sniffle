using UnityEngine;

namespace ApnaShehar.Player
{
    /// <summary>
    /// Third-person locomotion built on CharacterController.
    /// Camera-relative movement, walk/run, jump, gravity and optional Animator hooks.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputHandler))]
    public class PlayerMovement : MonoBehaviour
    {
        private const string SpeedParam = "Speed";
        private const string GroundedParam = "Grounded";
        private const string JumpParam = "Jump";

        [Header("Locomotion")]
        [SerializeField] private float _walkSpeed = 2.6f;
        [SerializeField] private float _runSpeed = 5.4f;
        [SerializeField] private float _rotationSmoothTime = 0.1f;

        [Header("Jump & gravity")]
        [SerializeField] private float _jumpHeight = 1.1f;
        [SerializeField] private float _gravity = -18f;
        [SerializeField] private float _groundedStickForce = -2f;

        [Header("Ground check")]
        [Tooltip("Optional. When empty the check point is derived from the CharacterController.")]
        [SerializeField] private Transform _groundCheckOverride;
        [SerializeField] private float _groundCheckRadius = 0.2f;
        [SerializeField] private LayerMask _groundMask = ~0;

        [Header("Animation (optional)")]
        [Tooltip("Animator with Speed (float), Grounded (bool) and Jump (trigger) parameters. " +
                 "Skipped automatically when no Animator or parameters are present.")]
        [SerializeField] private Animator _animator;

        private const int GroundOverlapBufferSize = 8;

        private CharacterController _controller;
        private PlayerInputHandler _input;
        private Transform _cameraTransform;
        private readonly Collider[] _groundOverlapBuffer = new Collider[GroundOverlapBufferSize];

        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _turnVelocity;

        private bool _hasSpeedParam;
        private bool _hasGroundedParam;
        private bool _hasJumpParam;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<PlayerInputHandler>();

            if (_animator == null)
                _animator = GetComponentInChildren<Animator>();
        }

        private void Start()
        {
            if (_animator != null)
            {
                _hasSpeedParam = HasParameter(SpeedParam, AnimatorControllerParameterType.Float);
                _hasGroundedParam = HasParameter(GroundedParam, AnimatorControllerParameterType.Bool);
                _hasJumpParam = HasParameter(JumpParam, AnimatorControllerParameterType.Trigger);
            }

            var cam = Camera.main;
            if (cam != null)
                _cameraTransform = cam.transform;
        }

        private void Update()
        {
            if (_cameraTransform == null)
            {
                var cam = Camera.main;
                if (cam != null)
                    _cameraTransform = cam.transform;
            }

            bool grounded = CheckGrounded();

            HandleLocomotion();
            HandleJump(grounded);
            ApplyMotion(grounded);
            UpdateAnimator(grounded);
        }

        private void HandleLocomotion()
        {
            Vector2 move = _input.Move;
            Vector3 direction = Vector3.zero;

            if (move.sqrMagnitude > 0.001f)
            {
                Vector3 forward = _cameraTransform != null ? _cameraTransform.forward : transform.forward;
                Vector3 right = _cameraTransform != null ? _cameraTransform.right : transform.right;
                forward.y = 0f;
                right.y = 0f;
                forward.Normalize();
                right.Normalize();

                direction = Vector3.ClampMagnitude(forward * move.y + right * move.x, 1f);
            }

            float speed = _input.RunHeld ? _runSpeed : _walkSpeed;
            _horizontalVelocity = direction * speed;

            if (direction.sqrMagnitude > 0.001f)
            {
                float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                float smoothAngle = Mathf.SmoothDampAngle(
                    transform.eulerAngles.y, targetAngle, ref _turnVelocity, _rotationSmoothTime);
                transform.rotation = Quaternion.Euler(0f, smoothAngle, 0f);
            }
        }

        private void HandleJump(bool grounded)
        {
            bool jumpRequested = _input.JumpPressed;
            if (grounded && jumpRequested)
            {
                _verticalVelocity = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
                if (_hasJumpParam)
                    _animator.SetTrigger(JumpParam);
            }
        }

        private void ApplyMotion(bool grounded)
        {
            if (grounded && _verticalVelocity < 0f)
                _verticalVelocity = _groundedStickForce;

            _verticalVelocity += _gravity * Time.deltaTime;

            Vector3 motion = _horizontalVelocity + Vector3.up * _verticalVelocity;
            _controller.Move(motion * Time.deltaTime);
        }

        private bool CheckGrounded()
        {
            Vector3 point;
            if (_groundCheckOverride != null)
            {
                point = _groundCheckOverride.position;
            }
            else
            {
                // Centre of the capsule's bottom, lifted by half the check radius so
                // the sphere straddles the surface the player is standing on.
                point = transform.position + _controller.center
                        - Vector3.up * (_controller.height * 0.5f)
                        + Vector3.up * (_groundCheckRadius * 0.5f);
            }

            int hits = Physics.OverlapSphereNonAlloc(
                point, _groundCheckRadius, _groundOverlapBuffer,
                _groundMask, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits; i++)
            {
                var hit = _groundOverlapBuffer[i];
                if (hit == null) continue;

                // The check sphere sits inside the player's own capsule, so the
                // player must never count as ground (otherwise grounded is always
                // true → infinite mid-air jumps).
                if (hit.transform.IsChildOf(transform)) continue;

                return true;
            }

            return false;
        }

        private void UpdateAnimator(bool grounded)
        {
            if (_animator == null) return;

            if (_hasSpeedParam)
            {
                float speed = new Vector2(_horizontalVelocity.x, _horizontalVelocity.z).magnitude;
                _animator.SetFloat(SpeedParam, speed);
            }

            if (_hasGroundedParam)
                _animator.SetBool(GroundedParam, grounded);
        }

        private bool HasParameter(string parameterName, AnimatorControllerParameterType type)
        {
            foreach (var parameter in _animator.parameters)
            {
                if (parameter.name == parameterName && parameter.type == type)
                    return true;
            }

            Debug.LogWarning(
                $"[PlayerMovement] Animator is missing the expected '{parameterName}' ({type}) " +
                "parameter. Animation driving for it is disabled.", _animator);
            return false;
        }
    }
}
