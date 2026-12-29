using UnityEngine;

namespace ProjectAether.Character
{
    /// <summary>
    /// Genshin-style free-surface climbing with stamina drain, upward climb-leap,
    /// wall release, and automatic ledge-cresting at the top of surfaces.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class WallClimbingController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private CrossPlatformInputReader _input;
        [SerializeField] private StaminaController _stamina;

        [Header("Surface Detection [PLACEHOLDER]")]
        [SerializeField] private LayerMask _climbableLayers = ~0;
        [SerializeField] private float _chestRayHeight = 1.0f;
        [SerializeField] private float _headRayHeight = 1.65f;
        [SerializeField] private float _wallCheckDistance = 0.72f;
        [SerializeField] private float _minWallSlopeAngle = 60f;
        [SerializeField] private float _wallStandOff = 0.42f;

        [Header("Climbing Feel & Stamina [PLACEHOLDER]")]
        [SerializeField] private float _climbSpeed = 2.6f;
        [SerializeField] private float _climbMoveStaminaPerSec = 10f;
        [SerializeField] private float _climbLeapHeight = 1.4f;
        [SerializeField] private float _climbLeapStaminaCost = 18f;
        [SerializeField] private float _regrabCooldownSeconds = 0.35f;

        private CharacterController _controller;
        private Vector3 _wallNormal;
        private float _regrabBlockedUntil;

        public bool IsClimbing { get; private set; }

        private void Awake() => _controller = GetComponent<CharacterController>();
        private void OnEnable() { if (_input != null) _input.OnJumpPressed += HandleJumpWhileClimbing; }
        private void OnDisable() { if (_input != null) _input.OnJumpPressed -= HandleJumpWhileClimbing; }

        private void Update()
        {
            if (_input == null) return;
            if (!IsClimbing) TryAttachToWall();
            else TickClimbing();
        }

        private void TryAttachToWall()
        {
            if (Time.time < _regrabBlockedUntil || _input.MoveInput.y <= 0.25f) return;
            if (_stamina != null && !_stamina.CanStartAction(8f)) return;

            Vector3 origin = transform.position + Vector3.up * _chestRayHeight;
            if (!Physics.Raycast(origin, transform.forward, out RaycastHit hit, _wallCheckDistance, _climbableLayers))
                return;
            if (Vector3.Angle(Vector3.up, hit.normal) < _minWallSlopeAngle) return;

            IsClimbing = true;
            _wallNormal = hit.normal;
            Vector3 targetPos = hit.point + hit.normal * _wallStandOff;
            _controller.Move(new Vector3(targetPos.x - transform.position.x, 0f, targetPos.z - transform.position.z));
            AlignToWallNormal();
        }

        private void TickClimbing()
        {
            Vector3 chestOrigin = transform.position + Vector3.up * _chestRayHeight;
            if (!Physics.Raycast(chestOrigin, -_wallNormal, out RaycastHit wallHit, _wallCheckDistance + 0.35f, _climbableLayers))
            {
                Detach();
                return;
            }

            _wallNormal = wallHit.normal;
            Vector2 move = _input.MoveInput;

            // Ledge cresting: chest hits wall, head ray sees open air, player pushes up
            Vector3 headOrigin = transform.position + Vector3.up * _headRayHeight;
            if (move.y > 0.2f && !Physics.Raycast(headOrigin, -_wallNormal, _wallCheckDistance + 0.3f, _climbableLayers))
            {
                _controller.Move(Vector3.up * (_headRayHeight * 0.65f) - _wallNormal * 0.65f);
                Detach();
                return;
            }

            if (move.sqrMagnitude > 0.01f)
            {
                if (_stamina != null && !_stamina.TryConsume(_climbMoveStaminaPerSec * Time.deltaTime))
                {
                    Detach();
                    return;
                }

                Vector3 wallRight = Vector3.Cross(Vector3.up, _wallNormal).normalized;
                Vector3 wallUp = Vector3.Cross(_wallNormal, wallRight).normalized;
                _controller.Move((wallRight * move.x + wallUp * move.y).normalized * (_climbSpeed * Time.deltaTime));
            }

            AlignToWallNormal();
            if (_controller.isGrounded && move.y < -0.2f) Detach();
        }

        private void HandleJumpWhileClimbing()
        {
            if (!IsClimbing) return;
            if (_input.MoveInput.y < -0.3f) { Detach(); return; }

            if (_stamina != null && !_stamina.TryConsume(_climbLeapStaminaCost))
            {
                Detach();
                return;
            }

            _controller.Move(Vector3.up * _climbLeapHeight);
        }

        private void AlignToWallNormal()
        {
            Vector3 facing = Vector3.ProjectOnPlane(-_wallNormal, Vector3.up);
            if (facing.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), 14f * Time.deltaTime);
        }

        public void Detach()
        {
            IsClimbing = false;
            _regrabBlockedUntil = Time.time + _regrabCooldownSeconds;
        }
    }
}
