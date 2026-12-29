using System;
using UnityEngine;

namespace ProjectAether.Combat
{
    public interface IDamageable
    {
        bool IsAlive { get; }
        void ApplyDamage(float amount, Vector3 hitSourcePosition);
    }

    /// <summary>
    /// Reusable health component for enemies and destructibles.
    /// Emits events so HUD bars and AI react without Update() polling.
    /// </summary>
    public class HealthComponent : MonoBehaviour, IDamageable
    {
        [SerializeField] private float _maxHealth = 1000f;
        [SerializeField] private bool _destroyOnDeath = false;

        public float MaxHealth => _maxHealth;
        public float CurrentHealth { get; private set; }
        public bool IsAlive => CurrentHealth > 0f;

        public event Action<float, float> OnHealthChanged;
        public event Action<float, Vector3> OnDamaged;
        public event Action OnDied;

        private void Awake()
        {
            CurrentHealth = _maxHealth;
        }

        public void ResetHealth(float newMaxHealth = -1f)
        {
            if (newMaxHealth > 0f) _maxHealth = newMaxHealth;
            CurrentHealth = _maxHealth;
            OnHealthChanged?.Invoke(CurrentHealth, _maxHealth);
        }

        public void ApplyDamage(float amount, Vector3 hitSourcePosition)
        {
            if (!IsAlive || amount <= 0f) return;

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            OnDamaged?.Invoke(amount, hitSourcePosition);
            OnHealthChanged?.Invoke(CurrentHealth, _maxHealth);

            if (CurrentHealth <= 0f)
            {
                OnDied?.Invoke();
                if (_destroyOnDeath) Destroy(gameObject);
            }
        }
    }
}
