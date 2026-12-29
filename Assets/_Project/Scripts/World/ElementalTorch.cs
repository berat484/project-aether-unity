using System;
using ProjectAether.Combat;
using ProjectAether.Elements;
using UnityEngine;

namespace ProjectAether.World
{
    /// <summary>
    /// Exploration puzzle brazier: ignites when struck by its matching element (e.g. Pyro Skill).
    /// </summary>
    [RequireComponent(typeof(ElementalAuraComponent))]
    public class ElementalTorch : MonoBehaviour, IDamageable
    {
        [SerializeField] private ElementType _requiredElement = ElementType.Pyro;
        [SerializeField] private Renderer _flameRenderer;
        [SerializeField] private Color _litColor = new(1f, 0.55f, 0.12f, 1f);

        private ElementalAuraComponent _aura;
        public bool IsLit { get; private set; }
        public bool IsAlive => !IsLit;

        public event Action<ElementalTorch> OnIgnited;

        private void Awake() => _aura = GetComponent<ElementalAuraComponent>();

        private void OnEnable()
        {
            if (_aura != null) _aura.OnAuraChanged += HandleAuraChanged;
        }

        private void OnDisable()
        {
            if (_aura != null) _aura.OnAuraChanged -= HandleAuraChanged;
        }

        public void ApplyDamage(float amount, Vector3 hitSourcePosition)
        {
            // Element check is handled via ElementalAuraComponent so physical hits cannot ignite it.
        }

        private void HandleAuraChanged(ElementType element, float gauge)
        {
            if (IsLit || element != _requiredElement) return;
            IsLit = true;
            if (_flameRenderer != null) _flameRenderer.material.SetColor("_BaseColor", _litColor);
            Debug.Log($"[Puzzle] Torch '{name}' ignited with {_requiredElement}!");
            OnIgnited?.Invoke(this);
        }
    }
}
