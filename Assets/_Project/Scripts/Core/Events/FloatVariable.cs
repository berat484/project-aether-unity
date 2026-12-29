using System;
using UnityEngine;

namespace ProjectAether.Core.Events
{
    /// <summary>
    /// Reactive ScriptableObject float variable for decoupled state sharing
    /// (e.g., player stamina, active character HP) without singletons.
    /// </summary>
    [CreateAssetMenu(menuName = "Project Aether/Variables/Float Variable")]
    public class FloatVariable : ScriptableObject
    {
        [SerializeField] private float _initialValue = 100f;
        [SerializeField] private float _maxValue = 100f;

        [NonSerialized] private float _runtimeValue;
        [NonSerialized] private bool _initialized;

        public event Action<float, float> OnValueChanged;

        public float MaxValue => _maxValue;

        public float Value
        {
            get
            {
                EnsureInitialized();
                return _runtimeValue;
            }
            set
            {
                EnsureInitialized();
                float clamped = Mathf.Clamp(value, 0f, _maxValue);
                if (Mathf.Approximately(_runtimeValue, clamped)) return;
                _runtimeValue = clamped;
                OnValueChanged?.Invoke(_runtimeValue, _maxValue);
            }
        }

        public float Normalized => _maxValue > 0f ? Value / _maxValue : 0f;

        public void ResetToInitial()
        {
            _initialized = true;
            _runtimeValue = Mathf.Clamp(_initialValue, 0f, _maxValue);
            OnValueChanged?.Invoke(_runtimeValue, _maxValue);
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            _runtimeValue = Mathf.Clamp(_initialValue, 0f, _maxValue);
        }
    }
}
