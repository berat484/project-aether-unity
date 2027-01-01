using System;
using UnityEngine;

namespace ProjectAether.Elements
{
    public readonly struct ElementalHitRequest
    {
        public readonly int AttackerSourceId;
        public readonly ElementType Element;
        public readonly float RawDamage;
        public readonly float ElementalMastery;
        public readonly float GaugeStrength;
        public readonly bool BypassIcd;

        public ElementalHitRequest(
            int attackerSourceId,
            ElementType element,
            float rawDamage,
            float elementalMastery,
            float gaugeStrength = 1f,
            bool bypassIcd = false)
        {
            AttackerSourceId = attackerSourceId;
            Element = element;
            RawDamage = rawDamage;
            ElementalMastery = elementalMastery;
            GaugeStrength = gaugeStrength;
            BypassIcd = bypassIcd;
        }
    }

    public readonly struct ElementalHitResult
    {
        public readonly float FinalHitDamage;
        public readonly float BonusReactionDamage;
        public readonly ElementReactionData TriggeredReaction;
        public readonly ElementType SwirledElement;

        public ElementalHitResult(
            float finalHitDamage,
            float bonusReactionDamage,
            ElementReactionData triggeredReaction,
            ElementType swirledElement = ElementType.None)
        {
            FinalHitDamage = finalHitDamage;
            BonusReactionDamage = bonusReactionDamage;
            TriggeredReaction = triggeredReaction;
            SwirledElement = swirledElement;
        }
    }

    /// <summary>
    /// Stateless combat resolver: combines an incoming ElementalHitRequest with a target's
    /// ElementalAuraComponent using the ScriptableObject ElementReactionDatabase.
    /// </summary>
    public class ElementalCombatResolver : MonoBehaviour
    {
        [SerializeField] private ElementReactionDatabase _reactionDatabase;
        [SerializeField] private LayerMask _enemyLayerMask;

        private readonly Collider[] _spreadBuffer = new Collider[16];

        public event Action<Vector3, ElementalHitResult> OnReactionResolved;

        public ElementalHitResult ResolveHit(ElementalAuraComponent targetAura, in ElementalHitRequest hit)
        {
            if (targetAura == null || hit.Element == ElementType.None)
                return new ElementalHitResult(hit.RawDamage, 0f, null);

            if (!targetAura.CanApplyElement(hit.AttackerSourceId, hit.BypassIcd))
                return new ElementalHitResult(hit.RawDamage, 0f, null);

            ElementType existing = targetAura.ActiveAura;
            if (existing == ElementType.None || existing == hit.Element)
            {
                targetAura.ApplyAura(hit.Element, hit.GaugeStrength);
                return new ElementalHitResult(hit.RawDamage, 0f, null);
            }

            if (_reactionDatabase == null ||
                !_reactionDatabase.TryGetReaction(existing, hit.Element, out var reaction))
            {
                return new ElementalHitResult(hit.RawDamage, 0f, null);
            }

            float emBonus = ComputeMasteryBonus(hit.ElementalMastery, reaction.Category);
            float finalHitDamage = hit.RawDamage;
            float bonusReactionDamage = 0f;

            if (reaction.Category == ReactionCategory.Amplifying)
            {
                finalHitDamage = hit.RawDamage * reaction.DamageMultiplier * (1f + emBonus);
            }
            else
            {
                bonusReactionDamage = reaction.BaseTransformativeDamage * (1f + emBonus);
            }

            targetAura.ConsumeGauge(reaction.AuraGaugeConsumed);

            if (reaction.SpreadsExistingAura && reaction.AreaOfEffectRadius > 0f)
            {
                SpreadAura(targetAura.transform.position, reaction.AreaOfEffectRadius, existing, targetAura);
            }

            var result = new ElementalHitResult(finalHitDamage, bonusReactionDamage, reaction, existing);
            OnReactionResolved?.Invoke(targetAura.transform.position, result);
            return result;
        }

        private static float ComputeMasteryBonus(float em, ReactionCategory category)
        {
            if (em <= 0f) return 0f;
            // Diminishing returns curve inspired by Genshin's EM formula [PLACEHOLDER]
            return category == ReactionCategory.Amplifying
                ? (2.78f * em) / (em + 1400f)
                : (16.0f * em) / (em + 2000f);
        }

        private void SpreadAura(Vector3 center, float radius, ElementType elementToSpread, ElementalAuraComponent origin)
        {
            int count = Physics.OverlapSphereNonAlloc(center, radius, _spreadBuffer, _enemyLayerMask);
            for (int i = 0; i < count; i++)
            {
                if (!_spreadBuffer[i].TryGetComponent(out ElementalAuraComponent nearby)) continue;
                if (nearby == origin) continue;
                nearby.ApplyAura(elementToSpread, 0.8f);
            }
        }
    }
}
