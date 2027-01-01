using ProjectAether.Elements;

namespace ProjectAether.Combat
{
    /// <summary>
    /// Pure C# definition of a character's unique Normal Combo, Elemental Skill, and Elemental Burst kit.
    /// Shared by Unity runtime combat and Tests/CoreVerification.
    /// </summary>
    public readonly struct CharacterSkillKit
    {
        public readonly string SkillName;
        public readonly string BurstName;
        public readonly float NormalHit1Mult;
        public readonly float NormalHit2Mult;
        public readonly float NormalHit3Mult;
        public readonly float SkillMultiplier;
        public readonly float SkillRadius;
        public readonly float SkillDashDistance;
        public readonly float BurstMultiplier;
        public readonly float BurstRadius;
        public readonly float PullStrength;
        public readonly float PartyHealRatio;
        public readonly int ChainLightningTargets;
        public readonly int BurstPulseCount;

        public CharacterSkillKit(
            string skillName,
            string burstName,
            float normalHit1Mult,
            float normalHit2Mult,
            float normalHit3Mult,
            float skillMultiplier,
            float skillRadius,
            float skillDashDistance,
            float burstMultiplier,
            float burstRadius,
            float pullStrength = 0f,
            float partyHealRatio = 0f,
            int chainLightningTargets = 0,
            int burstPulseCount = 1)
        {
            SkillName = skillName;
            BurstName = burstName;
            NormalHit1Mult = normalHit1Mult;
            NormalHit2Mult = normalHit2Mult;
            NormalHit3Mult = normalHit3Mult;
            SkillMultiplier = skillMultiplier;
            SkillRadius = skillRadius;
            SkillDashDistance = skillDashDistance;
            BurstMultiplier = burstMultiplier;
            BurstRadius = burstRadius;
            PullStrength = pullStrength;
            PartyHealRatio = partyHealRatio;
            ChainLightningTargets = chainLightningTargets;
            BurstPulseCount = burstPulseCount < 1 ? 1 : burstPulseCount;
        }

        public float GetComboMultiplier(int comboIndex) => comboIndex switch
        {
            0 => NormalHit1Mult,
            1 => NormalHit2Mult,
            _ => NormalHit3Mult
        };
    }

    /// <summary>
    /// Lookup catalog giving all 8 playable characters distinct combat identities.
    /// </summary>
    public static class CharacterSkillKitCatalog
    {
        public static CharacterSkillKit GetKit(string characterId, ElementType fallbackElement)
        {
            return characterId switch
            {
                // 4★ Starters
                "char_pyro_blade" => new CharacterSkillKit(
                    "Blazing Lunge", "Inferno Cleave",
                    0.95f, 1.10f, 1.45f,
                    skillMultiplier: 2.35f, skillRadius: 4.2f, skillDashDistance: 3.2f,
                    burstMultiplier: 4.20f, burstRadius: 6.5f, burstPulseCount: 2),

                "char_hydro_mage" => new CharacterSkillKit(
                    "Tidal Blessing", "Oceanic Monsoon",
                    0.85f, 1.00f, 1.30f,
                    skillMultiplier: 1.95f, skillRadius: 4.8f, skillDashDistance: 0f,
                    burstMultiplier: 3.60f, burstRadius: 7.2f, partyHealRatio: 0.25f, burstPulseCount: 2),

                "char_electro_bow" => new CharacterSkillKit(
                    "Volt Blink", "Thunderstorm Barrage",
                    0.90f, 1.05f, 1.38f,
                    skillMultiplier: 2.15f, skillRadius: 5.0f, skillDashDistance: 4.0f,
                    burstMultiplier: 3.90f, burstRadius: 7.0f, chainLightningTargets: 3, burstPulseCount: 2),

                "char_anemo_wind" => new CharacterSkillKit(
                    "Gale Vortex", "Tempest Eye",
                    0.90f, 1.05f, 1.35f,
                    skillMultiplier: 2.00f, skillRadius: 5.8f, skillDashDistance: 1.5f,
                    burstMultiplier: 3.70f, burstRadius: 8.0f, pullStrength: 6.0f, burstPulseCount: 3),

                // 5★ Launch Banner Heroes
                "char_aether_5" => new CharacterSkillKit(
                    "Celestial Cyclone", "Sovereign Skyfall",
                    1.05f, 1.22f, 1.65f,
                    skillMultiplier: 2.65f, skillRadius: 6.5f, skillDashDistance: 2.5f,
                    burstMultiplier: 4.80f, burstRadius: 9.0f, pullStrength: 8.5f, burstPulseCount: 3),

                "char_pyro_5" => new CharacterSkillKit(
                    "Phoenix Fang", "Solar Cataclysm",
                    1.10f, 1.28f, 1.75f,
                    skillMultiplier: 2.85f, skillRadius: 5.0f, skillDashDistance: 4.2f,
                    burstMultiplier: 5.20f, burstRadius: 8.0f, burstPulseCount: 3),

                "char_hydro_5" => new CharacterSkillKit(
                    "Abyssal Surge", "Maelstrom Sovereign",
                    1.02f, 1.18f, 1.55f,
                    skillMultiplier: 2.50f, skillRadius: 5.5f, skillDashDistance: 3.4f,
                    burstMultiplier: 4.60f, burstRadius: 8.2f, partyHealRatio: 0.35f, burstPulseCount: 3),

                "char_electro_5" => new CharacterSkillKit(
                    "Flash Judgement", "Shogunate Thunderclap",
                    1.08f, 1.25f, 1.68f,
                    skillMultiplier: 2.75f, skillRadius: 5.6f, skillDashDistance: 5.0f,
                    burstMultiplier: 5.00f, burstRadius: 8.5f, chainLightningTargets: 5, burstPulseCount: 3),

                _ => GetFallbackKit(fallbackElement)
            };
        }

        private static CharacterSkillKit GetFallbackKit(ElementType element) => element switch
        {
            ElementType.Hydro => new CharacterSkillKit("Hydro Wave", "Tidal Burst", 0.9f, 1.05f, 1.35f, 2.0f, 4.5f, 0f, 3.8f, 6.5f, partyHealRatio: 0.2f),
            ElementType.Electro => new CharacterSkillKit("Electro Arc", "Storm Burst", 0.9f, 1.05f, 1.35f, 2.1f, 4.8f, 3.0f, 4.0f, 6.8f, chainLightningTargets: 3),
            ElementType.Anemo => new CharacterSkillKit("Wind Pull", "Gale Burst", 0.9f, 1.05f, 1.35f, 2.0f, 5.5f, 1.0f, 3.8f, 7.5f, pullStrength: 5.5f),
            _ => new CharacterSkillKit("Flame Slash", "Pyro Burst", 0.95f, 1.1f, 1.4f, 2.2f, 4.2f, 2.5f, 4.0f, 6.5f)
        };
    }
}
