using System;

namespace ProjectAether.Economy
{
    public enum PlayerArchetype
    {
        CasualF2P = 0,
        RegularF2P = 1,
        LightSpender = 2
    }

    public readonly struct EconomySimulationReport
    {
        public readonly PlayerArchetype Archetype;
        public readonly int DaysSimulated;
        public readonly int TotalShardsEarned;
        public readonly int PullsPer30Days;
        public readonly int TotalPulls;
        public readonly int FiveStarsObtained;
        public readonly int MaxObservedPity;
        public readonly double GoldFaucetDrainRatio;

        public EconomySimulationReport(
            PlayerArchetype archetype,
            int daysSimulated,
            int totalShardsEarned,
            int pullsPer30Days,
            int totalPulls,
            int fiveStarsObtained,
            int maxObservedPity,
            double goldFaucetDrainRatio)
        {
            Archetype = archetype;
            DaysSimulated = daysSimulated;
            TotalShardsEarned = totalShardsEarned;
            PullsPer30Days = pullsPer30Days;
            TotalPulls = totalPulls;
            FiveStarsObtained = fiveStarsObtained;
            MaxObservedPity = maxObservedPity;
            GoldFaucetDrainRatio = goldFaucetDrainRatio;
        }
    }

    /// <summary>
    /// Deterministic 90-day economy simulator validating the F2P / Light-Spender targets
    /// defined in docs/GDD.md §5 (pulls/30d, expected 5★ pulls, pity bounds, Gold faucet/drain).
    /// </summary>
    public static class EconomyBalanceSimulator
    {
        private const int SHARDS_PER_PULL = 160;

        public static EconomySimulationReport Simulate(PlayerArchetype archetype, int days = 90, int seed = 2027)
        {
            var (dailyShards, monthlyBonusShards, dailyGoldFaucet, dailyGoldDrain) = archetype switch
            {
                PlayerArchetype.CasualF2P => (120, 1920, 18000L, 17000L),      // ~34-36 pulls/30d
                PlayerArchetype.RegularF2P => (180, 3400, 32000L, 30500L),     // ~55 pulls/30d
                PlayerArchetype.LightSpender => (270, 5600, 40000L, 39000L),   // ~85 pulls/30d (Monthly + BP)
                _ => throw new ArgumentOutOfRangeException(nameof(archetype))
            };

            int totalShards = 0;
            long totalGoldIn = 0;
            long totalGoldOut = 0;

            for (int d = 1; d <= days; d++)
            {
                totalShards += dailyShards;
                if (d % 30 == 0) totalShards += monthlyBonusShards;
                totalGoldIn += dailyGoldFaucet;
                totalGoldOut += dailyGoldDrain;
            }

            int totalPulls = totalShards / SHARDS_PER_PULL;
            int pullsPer30 = days > 0 ? (int)Math.Round(totalPulls * (30.0 / days)) : 0;

            var cfg = new GachaRulesConfig(
                baseFiveStarRate: 0.008,
                baseFourStarRate: 0.055,
                softPityStart: 65,
                softPityStepIncrease: 0.06,
                hardPityFiveStar: 80,
                hardPityFourStar: 10,
                featuredFiveStarId: "char_aether_5",
                standardFiveStarIds: new[] { "char_pyro_5", "char_hydro_5", "char_electro_5" },
                fourStarIds: new[] { "char_electro_bow", "char_anemo_wind" },
                threeStarIds: new[] { "wpn_iron_3" });

            var pity = default(PityState);
            var rng = new Random(seed + (int)archetype * 97);
            int fiveStars = 0;
            int maxPity = 0;

            for (int i = 0; i < totalPulls; i++)
            {
                var res = GachaPityEngine.RollOnce(cfg, ref pity, rng);
                if (res.RarityStars == 5)
                {
                    fiveStars++;
                    if (res.PityCountUsed > maxPity) maxPity = res.PityCountUsed;
                }
            }

            double ratio = totalGoldOut > 0 ? totalGoldIn / (double)totalGoldOut : 1.0;
            return new EconomySimulationReport(archetype, days, totalShards, pullsPer30, totalPulls, fiveStars, maxPity, ratio);
        }
    }
}
