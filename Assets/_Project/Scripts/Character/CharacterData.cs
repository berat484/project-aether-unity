using ProjectAether.Elements;
using UnityEngine;

namespace ProjectAether.Character
{
    public enum WeaponClass
    {
        Sword,
        Bow,
        Catalyst,
        Polearm
    }

    /// <summary>
    /// Data-driven character definition. Adding a new playable character requires
    /// creating a CharacterData asset rather than modifying party or combat code.
    /// </summary>
    [CreateAssetMenu(menuName = "Project Aether/Characters/Character Data")]
    public class CharacterData : ScriptableObject
    {
        [Header("Identity")]
        public string CharacterId;
        public string DisplayName;
        public ElementType Element = ElementType.Pyro;
        public WeaponClass Weapon = WeaponClass.Sword;
        public int RarityStars = 4;

        [Header("Base Stats [PLACEHOLDER]")]
        public float MaxHealth = 1000f;
        public float BaseAttack = 120f;
        public float ElementalMastery = 40f;

        [Header("Abilities [PLACEHOLDER]")]
        public float SkillCooldownSeconds = 6f;
        public float BurstCooldownSeconds = 15f;
        public float BurstEnergyCost = 60f;

        [Header("Presentation")]
        public GameObject CharacterPrefab;
        public Sprite PortraitIcon;
    }
}
