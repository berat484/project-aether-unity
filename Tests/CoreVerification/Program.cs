using System;
using ProjectAether.Backend;
using ProjectAether.Economy;
using ProjectAether.Progression;

internal static class Program
{
    private static int Main()
    {
        VerifyGachaPityAndGuarantee();
        VerifyProgressionAndMutations();
        Console.WriteLine("ALL PURE C# CORE VERIFICATION TESTS PASSED.");
        return 0;
    }

    private static void VerifyGachaPityAndGuarantee()
    {
        var cfg = new GachaRulesConfig(
            baseFiveStarRate: 0.008,
            baseFourStarRate: 0.055,
            softPityStart: 65,
            softPityStepIncrease: 0.06,
            hardPityFiveStar: 80,
            hardPityFourStar: 10,
            featuredFiveStarId: "char_aether_5",
            standardFiveStarIds: new[] { "char_pyro_5", "char_hydro_5" },
            fourStarIds: new[] { "char_electro_4", "char_anemo_4" },
            threeStarIds: new[] { "wpn_iron_3" });

        var rng = new Random(1337);
        var state = default(PityState);
        int fiveStars = 0, featuredFiveStars = 0, fourStars = 0, maxPity = 0;
        bool lastLost5050 = false;

        for (int i = 0; i < 50000; i++)
        {
            var res = GachaPityEngine.RollOnce(cfg, ref state, rng);
            if (res.RarityStars == 5)
            {
                if (res.PityCountUsed > 80) throw new Exception("Hard pity 80 exceeded!");
                if (lastLost5050 && !res.WasFeatured) throw new Exception("50/50 guarantee violated!");
                lastLost5050 = !res.WasFeatured;
                if (res.PityCountUsed > maxPity) maxPity = res.PityCountUsed;
                fiveStars++;
                if (res.WasFeatured) featuredFiveStars++;
            }
            else if (res.RarityStars == 4)
            {
                if (res.PityCountUsed > 10) throw new Exception("4-star hard pity 10 exceeded!");
                fourStars++;
            }
        }

        Console.WriteLine($"[PASS] Gacha 50k pulls: 5*={fiveStars} ({fiveStars / 500.0:F2}%), Featured={featuredFiveStars * 100.0 / fiveStars:F1}%, 4*={fourStars} ({fourStars / 500.0:F2}%), MaxPity={maxPity}");
    }

    private static void VerifyProgressionAndMutations()
    {
        var acc = AccountMutationHelper.CreateStarterAccount();
        if (acc.Characters.Count != 2) throw new Exception("Expected 2 starter characters.");

        // Upgrade starter character from Lv 1 -> Lv 20, then trigger Ascension at Lv 20
        acc.Gold = 100000;
        acc.Materials[0].Quantity = 200;
        for (int step = 0; step < 19; step++)
        {
            if (!AccountMutationHelper.TryUpgradeCharacter(acc, "char_pyro_blade", out string err))
                throw new Exception($"Lv upgrade failed at step {step}: {err}");
        }

        var kael = acc.Characters.Find(c => c.CharacterId == "char_pyro_blade");
        if (kael.Level != 20 || kael.AscensionRank != 0) throw new Exception("Expected Lv 20 Asc 0.");

        if (!AccountMutationHelper.TryUpgradeCharacter(acc, "char_pyro_blade", out string ascErr))
            throw new Exception($"Ascension failed: {ascErr}");
        if (kael.AscensionRank != 1) throw new Exception("Expected AscensionRank 1 after cap upgrade.");

        // Duplicate grant increments DuplicateRank
        AccountMutationHelper.GrantGachaItem(acc, "char_pyro_blade");
        if (kael.DuplicateRank != 1) throw new Exception("Expected DuplicateRank 1.");

        Console.WriteLine($"[PASS] Progression & Mutations: Kael Lv={kael.Level}, Asc={kael.AscensionRank}, Dup={kael.DuplicateRank}, RemainingGold={acc.Gold}");
    }
}
