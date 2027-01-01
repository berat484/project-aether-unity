using ProjectAether.Character;
using UnityEngine;

namespace ProjectAether.CameraSystem
{
    /// <summary>
    /// Cross-platform third-person orbit camera driven by CrossPlatformInputReader.LookInput.
    /// Supports both Windows mouse look and Mobile touch drag, with SphereCast wall avoidance.
    /// </summary>
    public class ThirdPersonOrbitCamera : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private CrossPlatformInputReader _input;
        [SerializeField] private Transform _target;

        [Header("Orbit Settings [PLACEHOLDER]")]
        [SerializeField] private Vector3 _pivotOffset = new(0f, 1.5f, 0f);
        [SerializeField] private float _distance = 5.2f;
        [SerializeField] private float _minPitch = -30f;
        [SerializeField] private float _maxPitch = 68f;
        [SerializeField] private float _sensitivity = 180f;
        [SerializeField] private float _followSmoothTime = 0.06f;

        [Header("Collision")]
        [SerializeField] private LayerMask _obstacleLayers = ~0;
        [SerializeField] private float _collisionRadius = 0.25f;
        [SerializeField] private float _minDistance = 1.1f;

        private static ThirdPersonOrbitCamera _activeInstance;

        private float _yaw;
        private float _pitch = 15f;
        private Vector3 _smoothedPivot;
        private Vector3 _pivotVelocity;
        private float _shakeIntensity;
        private float _shakeTimeRemaining;

        public static void TriggerShake(float intensity, float duration)
        {
            if (_activeInstance != null) _activeInstance.AddShake(intensity, duration);
        }

        public void AddShake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimeRemaining = Mathf.Max(_shakeTimeRemaining, duration);
        }

        private void OnEnable() => _activeInstance = this;

        private void OnDisable()
        {
            if (_activeInstance == this) _activeInstance = null;
        }

        private void Start()
        {
            if (_target != null)
            {
                _yaw = _target.eulerAngles.y;
                _smoothedPivot = _target.position + _pivotOffset;
            }
        }

        private void LateUpdate()
        {
            if (_target == null) return;

            if (_input != null)
            {
                Vector2 look = _input.LookInput;
                _yaw += look.x * _sensitivity * Time.deltaTime;
                _pitch = Mathf.Clamp(_pitch - look.y * _sensitivity * Time.deltaTime, _minPitch, _maxPitch);
            }

            Vector3 desiredPivot = _target.position + _pivotOffset;
            _smoothedPivot = Vector3.SmoothDamp(_smoothedPivot, desiredPivot, ref _pivotVelocity, _followSmoothTime);

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 desiredDir = rotation * Vector3.back;
            float resolvedDistance = ResolveWallDistance(_smoothedPivot, desiredDir);

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeTimeRemaining > 0f)
            {
                _shakeTimeRemaining = Mathf.Max(0f, _shakeTimeRemaining - Time.unscaledDeltaTime);
                shakeOffset = Random.insideUnitSphere * _shakeIntensity;
                if (_shakeTimeRemaining <= 0f) _shakeIntensity = 0f;
            }

            transform.SetPositionAndRotation(_smoothedPivot + desiredDir * resolvedDistance + shakeOffset, rotation);
        }

        private float ResolveWallDistance(Vector3 pivot, Vector3 direction)
        {
            if (Physics.SphereCast(pivot, _collisionRadius, direction, out RaycastHit hit, _distance, _obstacleLayers))
            {
                return Mathf.Clamp(hit.distance - 0.15f, _minDistance, _distance);
            }
            return _distance;
        }
    }
}
