using ProjectAether.Core.Events;
using UnityEngine;

namespace ProjectAether.Character
{
    /// <summary>
    /// Manages shared party stamina for sprinting, climbing, and gliding.
    /// Publishes value updates through a FloatVariable ScriptableObject so HUD
    /// elements stay completely decoupled from movement code.
    /// </summary>
    public class StaminaController : MonoBehaviour
    {
        [SerializeField] private FloatVariable _staminaVariable;

        [Header("Rates [PLACEHOLDER]")]
        [SerializeField] private float _regenPerSecond = 25f;
        [SerializeField] private float _regenDelaySeconds = 1.2f;
        [SerializeField] private float _exhaustedRecoveryThreshold = 20f;

        private float _lastConsumeTime = -10f;
        private bool _isExhausted;

        public bool IsExhausted => _isExhausted;
        public float CurrentStamina => _staminaVariable != null ? _staminaVariable.Value : 0f;

        private void Awake()
        {
            if (_staminaVariable != null)
                _staminaVariable.ResetToInitial();
        }

        private void Update()
        {
            if (_staminaVariable == null) return;
            if (Time.time - _lastConsumeTime < _regenDelaySeconds) return;

            if (_staminaVariable.Value < _staminaVariable.MaxValue)
            {
                _staminaVariable.Value += _regenPerSecond * Time.deltaTime;
                if (_isExhausted && _staminaVariable.Value >= _exhaustedRecoveryThreshold)
                {
                    _isExhausted = false;
                }
            }
        }

        public bool TryConsume(float amount)
        {
            if (_staminaVariable == null || _isExhausted || amount <= 0f) return false;
            if (_staminaVariable.Value < amount)
            {
                _staminaVariable.Value = 0f;
                _isExhausted = true;
                _lastConsumeTime = Time.time;
                return false;
            }

            _staminaVariable.Value -= amount;
            _lastConsumeTime = Time.time;
            if (_staminaVariable.Value <= 0.01f)
            {
                _isExhausted = true;
            }
            return true;
        }

        public bool CanStartAction(float minimumRequired = 5f)
        {
            return _staminaVariable != null && !_isExhausted && _staminaVariable.Value >= minimumRequired;
        }

        public void RefillFull()
        {
            if (_staminaVariable == null) return;
            _staminaVariable.Value = _staminaVariable.MaxValue;
            _isExhausted = false;
        }
    }
}
