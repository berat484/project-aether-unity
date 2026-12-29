using System;

namespace ProjectAether.Progression
{
    public readonly struct UpgradeCost
    {
        public readonly int GoldRequired;
        public readonly int XpBooksRequired;
        public readonly bool RequiresAscension;

        public UpgradeCost(int goldRequired, int xpBooksRequired, bool requiresAscension)
        {
            GoldRequired = goldRequired;
            XpBooksRequired = xpBooksRequired;
            RequiresAscension = requiresAscension;
        }
    }

    /// <summary>
    /// Shared pure-C# progression math used by both client UI previews and server validation.
    /// Every constant is derived from target milestone pacing [PLACEHOLDER].
    /// </summary>
    public static class CharacterProgressionCalculator
    {
        public const int MAX_CHARACTER_LEVEL = 80;
        public const int MAX_WEAPON_LEVEL = 80;
        public const string XP_BOOK_MATERIAL_ID = "mat_xp_tome";
        public const string WEAPON_ORE_MATERIAL_ID = "mat_enhance_ore";

        private static readonly int[] AscensionLevelCaps = { 20, 40, 60, 80 };

        public static int GetLevelCapForAscension(int ascensionRank)
        {
            int idx = Math.Clamp(ascensionRank, 0, AscensionLevelCaps.Length - 1);
            return AscensionLevelCaps[idx];
        }

        public static UpgradeCost GetCharacterLevelUpCost(int currentLevel, int ascensionRank)
        {
            int cap = GetLevelCapForAscension(ascensionRank);
            if (currentLevel >= MAX_CHARACTER_LEVEL) return new UpgradeCost(0, 0, false);
            if (currentLevel >= cap) return new UpgradeCost(cap * 150, 0, true);

            // Smooth polynomial curve so early levels feel brisk and Lv60-80 forms a real gold sink
            int xpBooks = Math.Max(1, (int)Math.Ceiling(Math.Pow(currentLevel, 1.25) * 0.25));
            int gold = xpBooks * 400;
            return new UpgradeCost(gold, xpBooks, false);
        }

        public static UpgradeCost GetWeaponLevelUpCost(int currentLevel)
        {
            if (currentLevel >= MAX_WEAPON_LEVEL) return new UpgradeCost(0, 0, false);
            int ores = Math.Max(1, (int)Math.Ceiling(Math.Pow(currentLevel, 1.2) * 0.3));
            int gold = ores * 300;
            return new UpgradeCost(gold, ores, false);
        }

        public static float ComputeScaledStat(float baseValue, int level, int ascensionRank, float perLevelFactor = 0.045f)
        {
            int clampedLevel = Math.Clamp(level, 1, MAX_CHARACTER_LEVEL);
            float levelMult = 1f + (clampedLevel - 1) * perLevelFactor;
            float ascensionMult = 1f + Math.Max(0, ascensionRank) * 0.12f;
            return baseValue * levelMult * ascensionMult;
        }

        public static float ComputeWeaponAttack(float baseAttack, float attackPerLevel, int level)
        {
            int clampedLevel = Math.Clamp(level, 1, MAX_WEAPON_LEVEL);
            return baseAttack + (clampedLevel - 1) * attackPerLevel;
        }
    }
}
