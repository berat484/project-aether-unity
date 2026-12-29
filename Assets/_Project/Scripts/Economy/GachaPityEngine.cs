using System;

namespace ProjectAether.Economy
{
    [Serializable]
    public struct PityState
    {
        public int PullsSinceLastFiveStar;
        public int PullsSinceLastFourStar;
        public bool NextFiveStarGuaranteedFeatured;
    }

    public readonly struct GachaPullResult
    {
        public readonly int RarityStars;
        public readonly string ItemId;
        public readonly bool WasFeatured;
        public readonly int PityCountUsed;

        public GachaPullResult(int rarityStars, string itemId, bool wasFeatured, int pityCountUsed)
        {
            RarityStars = rarityStars;
            ItemId = itemId;
            WasFeatured = wasFeatured;
            PityCountUsed = pityCountUsed;
        }
    }

    public readonly struct GachaRulesConfig
    {
        public readonly double BaseFiveStarRate;
        public readonly double BaseFourStarRate;
        public readonly int SoftPityStart;
        public readonly double SoftPityStepIncrease;
        public readonly int HardPityFiveStar;
        public readonly int HardPityFourStar;
        public readonly string FeaturedFiveStarId;
        public readonly string[] StandardFiveStarIds;
        public readonly string[] FourStarIds;
        public readonly string[] ThreeStarIds;

        public GachaRulesConfig(
            double baseFiveStarRate,
            double baseFourStarRate,
            int softPityStart,
            double softPityStepIncrease,
            int hardPityFiveStar,
            int hardPityFourStar,
            string featuredFiveStarId,
            string[] standardFiveStarIds,
            string[] fourStarIds,
            string[] threeStarIds)
        {
            BaseFiveStarRate = baseFiveStarRate;
            BaseFourStarRate = baseFourStarRate;
            SoftPityStart = softPityStart;
            SoftPityStepIncrease = softPityStepIncrease;
            HardPityFiveStar = hardPityFiveStar;
            HardPityFourStar = hardPityFourStar;
            FeaturedFiveStarId = featuredFiveStarId;
            StandardFiveStarIds = standardFiveStarIds;
            FourStarIds = fourStarIds;
            ThreeStarIds = threeStarIds;
        }
    }

    /// <summary>
    /// Pure C# (no UnityEngine dependency) gacha pity resolver.
    /// Use locally for Monte Carlo balance simulations and port identically to
    /// server-authoritative UGS Cloud Code for live anti-cheat enforcement.
    /// </summary>
    public static class GachaPityEngine
    {
        public static double GetEffectiveFiveStarRate(in GachaRulesConfig cfg, int currentPullNumber)
        {
            if (currentPullNumber >= cfg.HardPityFiveStar) return 1.0;
            if (currentPullNumber < cfg.SoftPityStart) return cfg.BaseFiveStarRate;

            int stepsIntoSoftPity = currentPullNumber - cfg.SoftPityStart + 1;
            return Math.Min(1.0, cfg.BaseFiveStarRate + stepsIntoSoftPity * cfg.SoftPityStepIncrease);
        }

        public static GachaPullResult RollOnce(in GachaRulesConfig cfg, ref PityState state, Random rng)
        {
            state.PullsSinceLastFiveStar++;
            state.PullsSinceLastFourStar++;

            double fiveStarRate = GetEffectiveFiveStarRate(cfg, state.PullsSinceLastFiveStar);
            double roll = rng.NextDouble();

            if (roll < fiveStarRate)
            {
                int usedPity = state.PullsSinceLastFiveStar;
                state.PullsSinceLastFiveStar = 0;
                state.PullsSinceLastFourStar = 0;

                bool winFeatured = state.NextFiveStarGuaranteedFeatured || rng.NextDouble() < 0.5;
                state.NextFiveStarGuaranteedFeatured = !winFeatured;

                string itemId = winFeatured
                    ? cfg.FeaturedFiveStarId
                    : PickRandom(cfg.StandardFiveStarIds, rng);

                return new GachaPullResult(5, itemId, winFeatured, usedPity);
            }

            bool hitFourStar = state.PullsSinceLastFourStar >= cfg.HardPityFourStar
                               || roll < (fiveStarRate + cfg.BaseFourStarRate);

            if (hitFourStar)
            {
                int usedPity = state.PullsSinceLastFourStar;
                state.PullsSinceLastFourStar = 0;
                return new GachaPullResult(4, PickRandom(cfg.FourStarIds, rng), false, usedPity);
            }

            return new GachaPullResult(3, PickRandom(cfg.ThreeStarIds, rng), false, 0);
        }

        private static string PickRandom(string[] pool, Random rng)
        {
            if (pool == null || pool.Length == 0) return "item_fallback";
            return pool[rng.Next(pool.Length)];
        }
    }
}
