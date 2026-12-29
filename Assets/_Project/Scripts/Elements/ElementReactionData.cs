using UnityEngine;

namespace ProjectAether.Elements
{
    /// <summary>
    /// Data-driven definition of a single elemental reaction (e.g., Hydro + Pyro = Vaporize).
    /// Designers can tune multipliers, AoE, and VFX in the Inspector without code edits.
    /// </summary>
    [CreateAssetMenu(menuName = "Project Aether/Elements/Reaction Data")]
    public class ElementReactionData : ScriptableObject
    {
        [Header("Trigger Pair")]
        [Tooltip("Element already present as an aura on the target.")]
        public ElementType ExistingAura;

        [Tooltip("Incoming element that triggers the reaction.")]
        public ElementType TriggerElement;

        [Header("Identity")]
        public string ReactionName = "Vaporize";
        public ReactionCategory Category = ReactionCategory.Amplifying;

        [Header("Tuning Values [PLACEHOLDER - Playtest Required]")]
        [Tooltip("Amplifying multiplier (e.g., 1.5 for Pyro-on-Hydro, 2.0 for Hydro-on-Pyro).")]
        public float DamageMultiplier = 1.5f;

        [Tooltip("Base flat damage for Transformative reactions (scaled by Elemental Mastery).")]
        public float BaseTransformativeDamage = 120f;

        [Tooltip("AoE radius in meters (0 = single target).")]
        public float AreaOfEffectRadius = 0f;

        [Tooltip("Amount of existing aura gauge consumed (1.0 = full standard aura).")]
        public float AuraGaugeConsumed = 1.0f;

        [Tooltip("True if Anemo Swirl should spread ExistingAura to nearby targets.")]
        public bool SpreadsExistingAura = false;

        [Header("Feedback")]
        public Color FloatingTextColor = Color.white;
        public GameObject ReactionVfxPrefab;
    }
}
