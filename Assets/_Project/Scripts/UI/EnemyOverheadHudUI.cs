using ProjectAether.Combat;
using ProjectAether.Elements;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAether.UI
{
    /// <summary>
    /// Displays an enemy's health bar and currently applied elemental aura badge.
    /// </summary>
    public class EnemyOverheadHudUI : MonoBehaviour
    {
        [SerializeField] private HealthComponent _health;
        [SerializeField] private ElementalAuraComponent _aura;
        [SerializeField] private Image _healthFill;
        [SerializeField] private Image _auraBadge;

        private void OnEnable()
        {
            if (_health != null)
            {
                _health.OnHealthChanged += HandleHealthChanged;
                HandleHealthChanged(_health.CurrentHealth, _health.MaxHealth);
            }

            if (_aura != null)
            {
                _aura.OnAuraChanged += HandleAuraChanged;
                HandleAuraChanged(_aura.ActiveAura, _aura.AuraGauge);
            }
        }

        private void OnDisable()
        {
            if (_health != null) _health.OnHealthChanged -= HandleHealthChanged;
            if (_aura != null) _aura.OnAuraChanged -= HandleAuraChanged;
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (_healthFill != null && max > 0f)
                _healthFill.fillAmount = Mathf.Clamp01(current / max);
        }

        private void HandleAuraChanged(ElementType element, float gauge)
        {
            if (_auraBadge == null) return;
            _auraBadge.enabled = element != ElementType.None;
            _auraBadge.color = GetElementColor(element);
        }

        private static Color GetElementColor(ElementType element) => element switch
        {
            ElementType.Pyro => new Color(0.95f, 0.35f, 0.22f, 1f),
            ElementType.Hydro => new Color(0.20f, 0.65f, 0.98f, 1f),
            ElementType.Electro => new Color(0.72f, 0.42f, 0.98f, 1f),
            ElementType.Anemo => new Color(0.32f, 0.88f, 0.72f, 1f),
            _ => Color.clear
        };
    }
}
