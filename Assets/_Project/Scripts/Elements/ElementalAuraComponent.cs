using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectAether.Elements
{
    /// <summary>
    /// Tracks the active elemental aura on a combat target and enforces Internal Cooldown (ICD)
    /// per attacker source so fast normal attacks cannot infinitely proc reactions.
    /// </summary>
    public class ElementalAuraComponent : MonoBehaviour
    {
        [Header("Aura Decay [PLACEHOLDER]")]
        [SerializeField] private float _decayRatePerSecond = 0.12f;

        [Header("Standard ICD Rules [PLACEHOLDER]")]
        [SerializeField] private float _icdDurationSeconds = 2.5f;
        [SerializeField] private int _icdHitInterval = 3;

        public ElementType ActiveAura { get; private set; } = ElementType.None;
        public float AuraGauge { get; private set; }

        public event Action<ElementType, float> OnAuraChanged;

        private readonly Dictionary<int, IcdState> _icdBySourceId = new();

        private struct IcdState
        {
            public float LastAppliedTime;
            public int HitCounter;
        }

        private void Update()
        {
            if (ActiveAura == ElementType.None) return;

            AuraGauge -= _decayRatePerSecond * Time.deltaTime;
            if (AuraGauge <= 0f)
            {
                ClearAura();
            }
        }

        /// <summary>
        /// Checks whether an attack from <paramref name="sourceId"/> is allowed to apply an element.
        /// Elemental Skills and Bursts pass <paramref name="bypassIcd"/> = true.
        /// </summary>
        public bool CanApplyElement(int sourceId, bool bypassIcd)
        {
            if (bypassIcd) return true;

            float now = Time.time;
            if (!_icdBySourceId.TryGetValue(sourceId, out var state))
            {
                _icdBySourceId[sourceId] = new IcdState { LastAppliedTime = now, HitCounter = 1 };
                return true;
            }

            bool timeElapsed = (now - state.LastAppliedTime) >= _icdDurationSeconds;
            state.HitCounter++;
            bool hitThresholdReached = state.HitCounter >= _icdHitInterval;

            if (timeElapsed || hitThresholdReached)
            {
                state.LastAppliedTime = now;
                state.HitCounter = 0;
                _icdBySourceId[sourceId] = state;
                return true;
            }

            _icdBySourceId[sourceId] = state;
            return false;
        }

        public void ApplyAura(ElementType element, float gaugeStrength = 1.0f)
        {
            if (element == ElementType.None || element == ElementType.Anemo) return;

            ActiveAura = element;
            AuraGauge = Mathf.Max(AuraGauge, gaugeStrength);
            OnAuraChanged?.Invoke(ActiveAura, AuraGauge);
        }

        public void ConsumeGauge(float amount)
        {
            AuraGauge -= amount;
            if (AuraGauge <= 0.01f)
            {
                ClearAura();
            }
            else
            {
                OnAuraChanged?.Invoke(ActiveAura, AuraGauge);
            }
        }

        public void ClearAura()
        {
            ActiveAura = ElementType.None;
            AuraGauge = 0f;
            OnAuraChanged?.Invoke(ActiveAura, 0f);
        }
    }
}
