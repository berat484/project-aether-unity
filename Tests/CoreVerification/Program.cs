using System;
using ProjectAether.Backend;
using ProjectAether.Combat;
using ProjectAether.Economy;
using ProjectAether.Elements;
using ProjectAether.Progression;

internal static class Program
{
    private static int Main()
    {
        VerifyGachaPityAndGuarantee();
        VerifyProgressionAndMutations();
        VerifyCharacterSkillKits();
        VerifyDailyCommissionsAndCosmeticShop();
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
            standardFiveStarIds: new[] { "char_pyro_5", "char_hydro_5", "char_electro_5" },
            fourStarIds: new[] { "char_electro_bow", "char_anemo_wind" },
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
        if (acc.Characters.Count < 2) throw new Exception("Expected at least 2 starter characters.");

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

        // Weapon grant & upgrade
        AccountMutationHelper.GrantGachaItem(acc, "wpn_ignia_sword_5");
        var sigWpn = acc.Weapons.Find(w => w.WeaponId == "wpn_ignia_sword_5");
        if (sigWpn == null) throw new Exception("Expected signature weapon to be granted.");
        if (!AccountMutationHelper.TryUpgradeWeapon(acc, sigWpn.Uid, out string wErr))
            throw new Exception($"Weapon upgrade failed: {wErr}");
        if (sigWpn.Level != 2) throw new Exception("Expected weapon Lv.2 after upgrade.");

        Console.WriteLine($"[PASS] Progression & Mutations: Kael Lv={kael.Level}, Asc={kael.AscensionRank}, Dup={kael.DuplicateRank}, Weapon={sigWpn.WeaponId} Lv={sigWpn.Level}");
    }

    private static void VerifyCharacterSkillKits()
    {
        (string id, ElementType elem)[] heroes =
        {
            ("char_pyro_blade", ElementType.Pyro),
            ("char_hydro_mage", ElementType.Hydro),
            ("char_electro_bow", ElementType.Electro),
            ("char_anemo_wind", ElementType.Anemo),
            ("char_aether_5", ElementType.Anemo),
            ("char_pyro_5", ElementType.Pyro),
            ("char_hydro_5", ElementType.Hydro),
            ("char_electro_5", ElementType.Electro)
        };

        foreach (var (id, elem) in heroes)
        {
            var kit = CharacterSkillKitCatalog.GetKit(id, elem);
            if (string.IsNullOrWhiteSpace(kit.SkillName) || string.IsNullOrWhiteSpace(kit.BurstName))
                throw new Exception($"Missing skill/burst names for {id}");
            if (!(kit.GetComboMultiplier(0) < kit.GetComboMultiplier(1) && kit.GetComboMultiplier(1) < kit.GetComboMultiplier(2)))
                throw new Exception($"Expected ascending 3-hit combo multipliers for {id}");
            if (kit.BurstMultiplier <= kit.SkillMultiplier)
                throw new Exception($"Expected BurstMultiplier > SkillMultiplier for {id}");
            if (elem == ElementType.Anemo && kit.PullStrength <= 0f)
                throw new Exception($"Expected Anemo PullStrength > 0 for {id}");
            if (elem == ElementType.Hydro && kit.PartyHealRatio <= 0f)
                throw new Exception($"Expected Hydro PartyHealRatio > 0 for {id}");
            if (elem == ElementType.Electro && kit.ChainLightningTargets <= 0)
                throw new Exception($"Expected Electro ChainLightningTargets > 0 for {id}");
        }

        Console.WriteLine($"[PASS] CharacterSkillKitCatalog: Verified all {heroes.Length} unique 4★ & 5★ hero kits.");
    }

    private static void VerifyDailyCommissionsAndCosmeticShop()
    {
        var dailies = new DailyCommissionSystem();
        dailies.RecordProgress(CommissionType.DefeatEnemies, 5);
        dailies.RecordProgress(CommissionType.TriggerReactions, 3);
        dailies.RecordProgress(CommissionType.OpenChests, 1);

        if (!dailies.TryClaimAllReady(out int gold, out int shards, out int xp))
            throw new Exception("Expected all 3 dailies + completion bonus to be claimable.");
        if (shards != 120 || gold != 12500 || xp != 5)
            throw new Exception($"Unexpected daily rewards: Gold={gold}, Shards={shards}, XP={xp}");

        // Second claim should return false (no double-claim exploit)
        if (dailies.TryClaimAllReady(out _, out _, out _))
            throw new Exception("Double-claim exploit detected in DailyCommissionSystem!");

        // Cosmetic Shop purchase & free re-equip
        var unlocked = new System.Collections.Generic.HashSet<string>();
        int wallet = 10000;
        if (!CosmeticShopCatalog.TryPurchaseOrEquip("glider_crimson_phoenix", ref wallet, unlocked, out var item, out bool purchased) || !purchased)
            throw new Exception("Expected cosmetic glider purchase to succeed.");
        if (wallet != 4000) throw new Exception($"Expected 4000 Gold remaining, got {wallet}");

        // Re-equipping owned cosmetic must cost 0 Gold
        if (!CosmeticShopCatalog.TryPurchaseOrEquip(item.Id, ref wallet, unlocked, out _, out bool purchasedAgain) || purchasedAgain || wallet != 4000)
            throw new Exception("Expected owned cosmetic equip to be free.");

        Console.WriteLine($"[PASS] Daily Commissions & Cosmetic Shop: Claimed +{shards} Shards, Bought '{item.DisplayName}', RemainingGold={wallet}");
    }
}
