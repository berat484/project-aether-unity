using UnityEngine;

namespace ProjectAether.Character
{
    /// <summary>
    /// Camera-relative third-person movement with Sprint, Jump, and Genshin-style Gliding.
    /// Reads exclusively from CrossPlatformInputReader (works identically on Mobile & Windows).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ThirdPersonMovementController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private CrossPlatformInputReader _input;
        [SerializeField] private StaminaController _stamina;
        [SerializeField] private WallClimbingController _climbing;
        [SerializeField] private Transform _cameraTransform;

        [Header("Movement [PLACEHOLDER]")]
        [SerializeField] private float _walkSpeed = 5.5f;
        [SerializeField] private float _sprintSpeed = 8.8f;
        [SerializeField] private float _glideSpeed = 6.5f;
        [SerializeField] private float _rotationSmoothSpeed = 12f;

        [Header("Vertical & Glide [PLACEHOLDER]")]
        [SerializeField] private float _jumpHeight = 1.6f;
        [SerializeField] private float _gravity = -22f;
        [SerializeField] private float _glideFallSpeed = -2.4f;
        [SerializeField] private float _sprintStaminaPerSec = 18f;
        [SerializeField] private float _glideStaminaPerSec = 8f;

        private CharacterController _controller;
        private float _verticalVelocity;
        private bool _isGliding;

        public bool IsGliding => _isGliding;
        public bool IsInvulnerable => Time.time < _invulnerableUntil;

        private float _invulnerableUntil = -1f;
        private float _lastDodgeTime = -10f;
        private bool _wasSprintHeld;

        public void ApplyUpdraftLift(float liftSpeed)
        {
            _isGliding = true;
            _verticalVelocity = Mathf.Max(_verticalVelocity, liftSpeed);
        }

        public void ApplyBlinkMove(Vector3 worldOffset, float invulnerabilitySeconds = 0.25f)
        {
            if (_controller == null) return;
            _controller.Move(worldOffset);
            _invulnerableUntil = Mathf.Max(_invulnerableUntil, Time.time + invulnerabilitySeconds);
        }

        private void Awake() => _controller = GetComponent<CharacterController>();

        private void OnEnable()
        {
            if (_input != null) _input.OnJumpPressed += HandleJumpOrGlide;
        }

        private void OnDisable()
        {
            if (_input != null) _input.OnJumpPressed -= HandleJumpOrGlide;
        }

        private void Update()
        {
            if (_input == null) return;
            if (_climbing != null && _climbing.IsClimbing)
            {
                _isGliding = false;
                _verticalVelocity = 0f;
                return;
            }

            bool grounded = _controller.isGrounded;
            if (grounded)
            {
                _isGliding = false;
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;
            }

            Vector3 moveDir = ComputeCameraRelativeDirection(_input.MoveInput);
            bool sprintPressedThisFrame = _input.IsSprintHeld && !_wasSprintHeld;
            _wasSprintHeld = _input.IsSprintHeld;

            if (grounded && sprintPressedThisFrame && Time.time - _lastDodgeTime >= 0.85f && (_stamina == null || _stamina.TryConsume(14f)))
            {
                _lastDodgeTime = Time.time;
                Vector3 dodgeDir = moveDir.sqrMagnitude > 0.01f ? moveDir : transform.forward;
                ApplyBlinkMove(dodgeDir * 2.4f, 0.28f);
            }

            float speed = ResolveHorizontalSpeed(grounded, moveDir.sqrMagnitude > 0.01f);

            if (moveDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, _rotationSmoothSpeed * Time.deltaTime);
            }

            UpdateVerticalVelocity();
            Vector3 velocity = moveDir * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);
        }

        private void HandleJumpOrGlide()
        {
            if (_climbing != null && _climbing.IsClimbing) return;

            if (_controller.isGrounded)
            {
                _verticalVelocity = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
                return;
            }

            if (_isGliding)
            {
                _isGliding = false;
            }
            else if (_stamina == null || _stamina.CanStartAction(5f))
            {
                _isGliding = true;
            }
        }

        private float ResolveHorizontalSpeed(bool grounded, bool isMoving)
        {
            if (_isGliding)
            {
                if (_stamina != null && !_stamina.TryConsume(_glideStaminaPerSec * Time.deltaTime))
                    _isGliding = false;
                return _glideSpeed;
            }

            if (grounded && isMoving && _input.IsSprintHeld)
            {
                if (_stamina == null || _stamina.TryConsume(_sprintStaminaPerSec * Time.deltaTime))
                    return _sprintSpeed;
            }

            return _walkSpeed;
        }

        private void UpdateVerticalVelocity()
        {
            if (_isGliding)
            {
                _verticalVelocity = Mathf.Max(_verticalVelocity + _gravity * 0.25f * Time.deltaTime, _glideFallSpeed);
            }
            else
            {
                _verticalVelocity += _gravity * Time.deltaTime;
            }
        }

        private Vector3 ComputeCameraRelativeDirection(Vector2 rawInput)
        {
            if (rawInput.sqrMagnitude < 0.001f) return Vector3.zero;
            Transform cam = _cameraTransform != null ? _cameraTransform : transform;
            Vector3 forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
            return (forward * rawInput.y + right * rawInput.x).normalized;
        }
    }
}
