using ProjectAether.Character;
using UnityEngine;

namespace ProjectAether.Progression
{
    public enum WeaponSubStatType
    {
        AttackPercent,
        ElementalMastery,
        CritRatePercent,
        EnergyRechargePercent
    }

    /// <summary>
    /// Data-driven weapon catalog entry (3-5 stars).
    /// </summary>
    [CreateAssetMenu(menuName = "Project Aether/Progression/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        [Header("Identity")]
        public string WeaponId = "wpn_iron_3";
        public string DisplayName = "Iron Blade";
        public WeaponClass Class = WeaponClass.Sword;
        [Range(3, 5)] public int RarityStars = 3;

        [Header("Scaling [PLACEHOLDER]")]
        public float BaseAttack = 38f;
        public float AttackPerLevel = 4.2f;
        public WeaponSubStatType SubStatType = WeaponSubStatType.AttackPercent;
        public float BaseSubStatValue = 6f;
        public float SubStatPerLevel = 0.45f;

        [Header("Presentation")]
        public Sprite Icon;
        public GameObject WeaponModelPrefab;
    }
}
