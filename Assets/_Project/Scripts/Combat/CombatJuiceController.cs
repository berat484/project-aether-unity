using System.Collections;
using UnityEngine;

namespace ProjectAether.Combat
{
    /// <summary>
    /// Mobile-friendly combat game-feel (Juice) controller:
    /// - Micro hit-stop (unscaled time freeze)
    /// - Damped camera trauma shake (respects user toggle)
    /// - Zero-GC MaterialPropertyBlock hit-flash on target renderers
    /// </summary>
    public class CombatJuiceController : MonoBehaviour
    {
        public static CombatJuiceController Instance { get; private set; }

        [Header("Tuning [PLACEHOLDER]")]
        [SerializeField] private bool _enableHitStop = true;
        [SerializeField] private bool _enableCameraShake = true;
        [SerializeField] private float _maxShakeOffset = 0.22f;
        [SerializeField] private float _traumaDecay = 2.6f;

        private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProp = Shader.PropertyToID("_Color");

        private Transform _cameraTransform;
        private float _trauma;
        private float _hitStopRemaining;
        private bool _isHitStopped;
        private Vector3 _lastShakeOffset;
        private MaterialPropertyBlock _flashBlock;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _flashBlock = new MaterialPropertyBlock();
            if (Camera.main != null) _cameraTransform = Camera.main.transform;
        }

        private void OnDestroy()
        {
            if (_isHitStopped) Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            if (_hitStopRemaining > 0f)
            {
                _hitStopRemaining -= Time.unscaledDeltaTime;
                if (_hitStopRemaining <= 0f && _isHitStopped)
                {
                    Time.timeScale = 1f;
                    _isHitStopped = false;
                }
            }

            if (_cameraTransform == null)
            {
                if (Camera.main != null) _cameraTransform = Camera.main.transform;
                else return;
            }

            // Remove previous frame's additive offset so ThirdPersonOrbitCamera stays drift-free.
            if (_lastShakeOffset != Vector3.zero)
            {
                _cameraTransform.localPosition -= _lastShakeOffset;
                _lastShakeOffset = Vector3.zero;
            }

            if (!_enableCameraShake || _trauma <= 0.001f) return;

            float shake = _trauma * _trauma * _maxShakeOffset;
            _lastShakeOffset = new Vector3(
                (Random.value * 2f - 1f) * shake,
                (Random.value * 2f - 1f) * shake,
                0f);
            _cameraTransform.localPosition += _lastShakeOffset;
            _trauma = Mathf.Max(0f, _trauma - Time.unscaledDeltaTime * _traumaDecay);
        }

        public static void SetPreferences(bool hitStop, bool cameraShake)
        {
            if (Instance == null) return;
            Instance._enableHitStop = hitStop;
            Instance._enableCameraShake = cameraShake;
        }

        public static void TriggerHitImpact(bool isHeavy, bool isCrit, bool isReaction = false)
        {
            if (Instance == null) return;
            float traumaGain = isReaction ? 0.58f : (isCrit ? 0.45f : (isHeavy ? 0.34f : 0.16f));
            Instance._trauma = Mathf.Clamp01(Instance._trauma + traumaGain);

            if (Instance._enableHitStop && (isHeavy || isCrit || isReaction))
            {
                float freeze = isReaction ? 0.055f : (isCrit ? 0.045f : 0.032f);
                Instance.RequestHitStop(freeze);
            }
        }

        public static void TriggerBurstImpact()
        {
            if (Instance == null) return;
            Instance._trauma = Mathf.Clamp01(Instance._trauma + 0.72f);
            if (Instance._enableHitStop) Instance.RequestHitStop(0.06f);
        }

        public static void FlashTarget(GameObject target, float duration = 0.09f)
        {
            if (Instance == null || target == null) return;
            Instance.StartCoroutine(Instance.FlashRoutine(target, duration));
        }

        private void RequestHitStop(float seconds)
        {
            _hitStopRemaining = Mathf.Max(_hitStopRemaining, seconds);
            if (!_isHitStopped)
            {
                _isHitStopped = true;
                Time.timeScale = 0.08f;
            }
        }

        private IEnumerator FlashRoutine(GameObject target, float duration)
        {
            var renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) yield break;

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].GetPropertyBlock(_flashBlock);
                _flashBlock.SetColor(BaseColorProp, Color.white);
                _flashBlock.SetColor(ColorProp, Color.white);
                renderers[i].SetPropertyBlock(_flashBlock);
            }

            yield return new WaitForSecondsRealtime(duration);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].SetPropertyBlock(null);
            }
        }
    }
}
