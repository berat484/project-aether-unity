using System;
using System.Collections.Generic;

namespace ProjectAether.Progression
{
    public enum ArtifactSlot
    {
        Flower,
        Feather,
        Sands,
        Goblet
    }

    public enum ArtifactSetId
    {
        CrimsonEmber,
        TidalGrace,
        StormCaller,
        ZephyrSovereign
    }

    [Serializable]
    public class ArtifactRecord
    {
        public string Uid;
        public ArtifactSetId SetId;
        public ArtifactSlot Slot;
        public int RarityStars = 4;
        public int Level = 1;
        public float FlatHp;
        public float FlatAtk;
        public float AtkPercent;
        public float CritRate;
        public float CritDamage;
        public float ElementalMastery;
        public string EquippedCharacterId = string.Empty;
    }

    public readonly struct CharacterFinalStats
    {
        public readonly float MaxHp;
        public readonly float TotalAttack;
        public readonly float CritRate;
        public readonly float CritDamage;
        public readonly float ElementalMastery;
        public readonly float ElementalDamageBonus;
        public readonly float HealBonusPercent;
        public readonly string ActiveSetBonusesSummary;

        public CharacterFinalStats(
            float maxHp,
            float totalAttack,
            float critRate,
            float critDamage,
            float elementalMastery,
            float elementalDamageBonus,
            float healBonusPercent,
            string activeSetBonusesSummary)
        {
            MaxHp = maxHp;
            TotalAttack = totalAttack;
            CritRate = critRate;
            CritDamage = critDamage;
            ElementalMastery = elementalMastery;
            ElementalDamageBonus = elementalDamageBonus;
            HealBonusPercent = healBonusPercent;
            ActiveSetBonusesSummary = activeSetBonusesSummary;
        }
    }

    /// <summary>
    /// Pure C# artifact upgrade, set-bonus, and final combat stat calculations.
    /// </summary>
    public static class ArtifactStatCalculator
    {
        public const int MAX_ARTIFACT_LEVEL = 20;

        private const float BASE_CRIT_RATE = 0.05f;
        private const float BASE_CRIT_DAMAGE = 0.50f;
        private const float DEFAULT_WEAPON_ATK_PER_LEVEL = 4.2f;

        public static List<ArtifactRecord> CreateStarterArtifacts()
        {
            return new List<ArtifactRecord>
            {
                new ArtifactRecord
                {
                    Uid = "art_starter_crimson_flower",
                    SetId = ArtifactSetId.CrimsonEmber,
                    Slot = ArtifactSlot.Flower,
                    RarityStars = 4,
                    Level = 1,
                    FlatHp = 717f,
                    FlatAtk = 14f,
                    CritRate = 0.03f,
                    ElementalMastery = 16f,
                    EquippedCharacterId = string.Empty
                },
                new ArtifactRecord
                {
                    Uid = "art_starter_crimson_feather",
                    SetId = ArtifactSetId.CrimsonEmber,
                    Slot = ArtifactSlot.Feather,
                    RarityStars = 4,
                    Level = 1,
                    FlatAtk = 47f,
                    AtkPercent = 0.045f,
                    CritDamage = 0.07f,
                    EquippedCharacterId = string.Empty
                },
                new ArtifactRecord
                {
                    Uid = "art_starter_storm_sands",
                    SetId = ArtifactSetId.StormCaller,
                    Slot = ArtifactSlot.Sands,
                    RarityStars = 4,
                    Level = 1,
                    AtkPercent = 0.09f,
                    CritRate = 0.04f,
                    CritDamage = 0.08f,
                    EquippedCharacterId = string.Empty
                },
                new ArtifactRecord
                {
                    Uid = "art_starter_storm_goblet",
                    SetId = ArtifactSetId.StormCaller,
                    Slot = ArtifactSlot.Goblet,
                    RarityStars = 4,
                    Level = 1,
                    FlatHp = 240f,
                    AtkPercent = 0.06f,
                    CritRate = 0.035f,
                    ElementalMastery = 24f,
                    EquippedCharacterId = string.Empty
                }
            };
        }

        public static int GetUpgradeGoldCost(int currentLevel) => 500 + currentLevel * 250;

        public static bool TryUpgradeArtifact(ArtifactRecord artifact, ref long playerGold, out string error)
        {
            if (artifact == null)
            {
                error = "Artifact is null.";
                return false;
            }

            if (artifact.Level >= MAX_ARTIFACT_LEVEL)
            {
                error = $"Artifact is already at max level (Lv {MAX_ARTIFACT_LEVEL}).";
                return false;
            }

            int cost = GetUpgradeGoldCost(artifact.Level);
            if (playerGold < cost)
            {
                error = $"Not enough Gold ({cost} required).";
                return false;
            }

            playerGold -= cost;
            artifact.Level++;

            if (artifact.FlatHp > 0f) artifact.FlatHp += 45f;
            if (artifact.FlatAtk > 0f) artifact.FlatAtk += 6f;
            if (artifact.AtkPercent > 0f) artifact.AtkPercent += 0.015f;
            if (artifact.CritRate > 0f) artifact.CritRate += 0.008f;
            if (artifact.CritDamage > 0f) artifact.CritDamage += 0.02f;
            if (artifact.ElementalMastery > 0f) artifact.ElementalMastery += 5f;

            error = string.Empty;
            return true;
        }

        public static CharacterFinalStats ComputeFinalStats(
            float baseHp,
            float baseAtk,
            float baseEm,
            int charLevel,
            int charAscension,
            float weaponBaseAtk,
            int weaponLevel,
            IReadOnlyList<ArtifactRecord> equippedArtifacts,
            float foodAtkBuffPercent = 0f,
            float foodCritRateBuff = 0f)
        {
            float scaledHp = CharacterProgressionCalculator.ComputeScaledStat(baseHp, charLevel, charAscension);
            float scaledAtk = CharacterProgressionCalculator.ComputeScaledStat(baseAtk, charLevel, charAscension);
            float scaledEm = CharacterProgressionCalculator.ComputeScaledStat(baseEm, charLevel, charAscension);
            float weaponAtk = weaponBaseAtk > 0f
                ? CharacterProgressionCalculator.ComputeWeaponAttack(weaponBaseAtk, DEFAULT_WEAPON_ATK_PER_LEVEL, weaponLevel)
                : 0f;

            float flatHp = 0f;
            float hpPct = 0f;
            float flatAtk = 0f;
            float atkPct = foodAtkBuffPercent;
            float critRate = BASE_CRIT_RATE + foodCritRateBuff;
            float critDamage = BASE_CRIT_DAMAGE;
            float em = scaledEm;
            float elemDmgBonus = 0f;
            float healBonus = 0f;

            int crimsonCount = 0;
            int tidalCount = 0;
            int stormCount = 0;
            int zephyrCount = 0;

            if (equippedArtifacts != null)
            {
                for (int i = 0; i < equippedArtifacts.Count; i++)
                {
                    ArtifactRecord artifact = equippedArtifacts[i];
                    if (artifact == null) continue;

                    flatHp += artifact.FlatHp;
                    flatAtk += artifact.FlatAtk;
                    atkPct += artifact.AtkPercent;
                    critRate += artifact.CritRate;
                    critDamage += artifact.CritDamage;
                    em += artifact.ElementalMastery;

                    switch (artifact.SetId)
                    {
                        case ArtifactSetId.CrimsonEmber:
                            crimsonCount++;
                            break;
                        case ArtifactSetId.TidalGrace:
                            tidalCount++;
                            break;
                        case ArtifactSetId.StormCaller:
                            stormCount++;
                            break;
                        case ArtifactSetId.ZephyrSovereign:
                            zephyrCount++;
                            break;
                    }
                }
            }

            List<string> activeBonuses = new List<string>(4);

            if (crimsonCount >= 2) atkPct += 0.15f;
            if (crimsonCount >= 4)
            {
                elemDmgBonus += 0.25f;
                activeBonuses.Add("CrimsonEmber (4pc)");
            }
            else if (crimsonCount >= 2)
            {
                activeBonuses.Add("CrimsonEmber (2pc)");
            }

            if (tidalCount >= 2) hpPct += 0.20f;
            if (tidalCount >= 4)
            {
                healBonus += 0.20f;
                activeBonuses.Add("TidalGrace (4pc)");
            }
            else if (tidalCount >= 2)
            {
                activeBonuses.Add("TidalGrace (2pc)");
            }

            if (stormCount >= 2) critRate += 0.12f;
            if (stormCount >= 4)
            {
                critDamage += 0.30f;
                activeBonuses.Add("StormCaller (4pc)");
            }
            else if (stormCount >= 2)
            {
                activeBonuses.Add("StormCaller (2pc)");
            }

            if (zephyrCount >= 2) em += 80f;
            if (zephyrCount >= 4)
            {
                elemDmgBonus += 0.20f;
                activeBonuses.Add("ZephyrSovereign (4pc)");
            }
            else if (zephyrCount >= 2)
            {
                activeBonuses.Add("ZephyrSovereign (2pc)");
            }

            float maxHp = Math.Max(0f, scaledHp * (1f + hpPct) + flatHp);
            float totalAtk = Math.Max(0f, (scaledAtk + weaponAtk) * (1f + atkPct) + flatAtk);
            float finalCritRate = Math.Clamp(critRate, 0f, 1f);
            float finalCritDamage = Math.Max(0f, critDamage);
            float finalEm = Math.Max(0f, em);
            string summary = activeBonuses.Count > 0 ? string.Join(", ", activeBonuses) : "None";

            return new CharacterFinalStats(
                maxHp,
                totalAtk,
                finalCritRate,
                finalCritDamage,
                finalEm,
                elemDmgBonus,
                healBonus,
                summary);
        }

        public static float RollDamageWithCrit(float baseDamage, float critRate, float critDamage, Random rng, out bool isCrit)
        {
            float clampedCritRate = Math.Clamp(critRate, 0f, 1f);
            double roll = rng != null ? rng.NextDouble() : 1.0;
            isCrit = roll < clampedCritRate;
            return isCrit ? baseDamage * (1f + Math.Max(0f, critDamage)) : baseDamage;
        }
    }
}
