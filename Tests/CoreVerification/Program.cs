using System;
using System.Collections.Generic;
using ProjectAether.Backend;
using ProjectAether.Combat;
using ProjectAether.Core;
using ProjectAether.Economy;
using ProjectAether.Elements;
using ProjectAether.Progression;
using ProjectAether.Quests;

internal static class Program
{
    private static int Main()
    {
        VerifyGachaPityAndGuarantee();
        VerifyProgressionAndMutations();
        VerifyCharacterSkillKits();
        VerifyDailyCommissionsAndCosmeticShop();
        VerifyQuestJournalEngine();
        VerifyArtifactSetsAndCritMath();
        VerifyCookingSystem();
        VerifyMonetizationAndAntiReplay();
        VerifyLocalizationTable();
        VerifyEconomyBalanceSimulation();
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
        if (acc.Characters.Count != 4) throw new Exception($"Expected 4 starter characters, got {acc.Characters.Count}.");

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
        long wallet = 10000L;
        if (!CosmeticShopCatalog.TryPurchaseOrEquip("glider_crimson_phoenix", ref wallet, unlocked, out var item, out bool purchased) || !purchased)
            throw new Exception("Expected cosmetic glider purchase to succeed.");
        if (wallet != 4000L) throw new Exception($"Expected 4000 Gold remaining, got {wallet}");

        // Re-equipping owned cosmetic must cost 0 Gold
        if (!CosmeticShopCatalog.TryPurchaseOrEquip(item.Id, ref wallet, unlocked, out _, out bool purchasedAgain) || purchasedAgain || wallet != 4000L)
            throw new Exception("Expected owned cosmetic equip to be free.");

        Console.WriteLine($"[PASS] Daily Commissions & Cosmetic Shop: Claimed +{shards} Shards, Bought '{item.DisplayName}', RemainingGold={wallet}");
    }

    private static void VerifyQuestJournalEngine()
    {
        var journal = new QuestJournalEngine();
        if (journal.Quests.Count != 5)
            throw new Exception($"Expected 5 quests (1 main + 4 side), got {journal.Quests.Count}.");

        var main = journal.Quests[0];
        var sideTemple = journal.Quests[1];
        var sideChests = journal.Quests[2];
        var sideWaterfall = journal.Quests[3];
        var sideWatchtower = journal.Quests[4];
        if (!main.IsMainQuest || main.Steps.Count != 4)
            throw new Exception("Expected 4-step Main Quest.");
        if (sideTemple.IsMainQuest || sideChests.IsMainQuest || sideWaterfall.IsMainQuest || sideWatchtower.IsMainQuest)
            throw new Exception("Expected 4 Side Quests after Main Quest.");

        // Step gating: later objectives must not advance before their NPC intro step completes.
        if (journal.RecordObjective(QuestObjectiveType.TriggerReactions, 2))
            throw new Exception("Step gating violated: TriggerReactions progressed before Elder Lyris talk.");
        if (journal.RecordObjective(QuestObjectiveType.ClearDomain, 1))
            throw new Exception("Step gating violated: ClearDomain progressed before Scholar Mira talk.");
        if (journal.RecordObjective(QuestObjectiveType.OpenChests, 2))
            throw new Exception("Step gating violated: OpenChests progressed before Captain Vael talk.");
        if (main.CurrentStepIndex != 0)
            throw new Exception("Expected Main Quest to stay on step 0.");

        // Complete Main Quest in order (4 steps).
        if (!journal.RecordNpcTalk("npc_elder_lyris") || main.CurrentStepIndex != 1)
            throw new Exception("Expected Elder Lyris talk to advance Main Quest to step 1.");
        if (!journal.RecordObjective(QuestObjectiveType.TriggerReactions, 1) || main.CurrentStepIndex != 1)
            throw new Exception("Expected 1/2 Elemental Reactions to remain on step 1.");
        if (!journal.RecordObjective(QuestObjectiveType.TriggerReactions, 1) || main.CurrentStepIndex != 2)
            throw new Exception("Expected 2/2 Elemental Reactions to advance Main Quest to step 2.");
        if (!journal.RecordNpcTalk("npc_archivist_orin") || main.CurrentStepIndex != 3)
            throw new Exception("Expected Archivist Orin talk to advance Main Quest to step 3.");
        if (!journal.RecordObjective(QuestObjectiveType.DefeatBoss, 1) || !main.IsComplete)
            throw new Exception("Expected defeating the boss to complete Main Quest.");

        // Complete all 4 Side Quests (note Mira & Vael talks also unlock the 2 new side quests!).
        if (!journal.RecordNpcTalk("npc_scholar_mira") || !journal.RecordObjective(QuestObjectiveType.ClearDomain, 1) || !sideTemple.IsComplete)
            throw new Exception("Failed to complete Sunken Temple side quest.");
        if (!journal.RecordNpcTalk("npc_captain_vael") || !journal.RecordObjective(QuestObjectiveType.OpenChests, 2) || !sideChests.IsComplete)
            throw new Exception("Failed to complete Treasures of Windhaven side quest.");
        if (!journal.RecordObjective(QuestObjectiveType.TriggerReactions, 3) || !sideWaterfall.IsComplete)
            throw new Exception("Failed to complete Crystal Waterfall Resonance side quest.");
        if (!journal.RecordObjective(QuestObjectiveType.DefeatBoss, 1) || !sideWatchtower.IsComplete)
            throw new Exception("Failed to complete Guardian of the Watchtower side quest.");

        // Verify combined reward totals across all 5 quests.
        if (!journal.TryClaimCompletedRewards(out int gold, out int shards, out int xp))
            throw new Exception("Expected completed quest rewards to be claimable.");
        if (gold != 46000 || shards != 940 || xp != 33)
            throw new Exception($"Unexpected quest reward totals: Gold={gold}, Shards={shards}, XP={xp}");

        // Double-claim guard must reject a second claim.
        if (journal.TryClaimCompletedRewards(out int gold2, out int shards2, out int xp2) || gold2 != 0 || shards2 != 0 || xp2 != 0)
            throw new Exception("Double-claim exploit detected in QuestJournalEngine!");

        if (journal.GetTrackedQuest() != null)
            throw new Exception("Expected no tracked quest once all quests complete.");

        Console.WriteLine($"[PASS] QuestJournalEngine: Completed 4-step Main + 4 Side Quests, Claimed Gold={gold}, Shards={shards}, XP={xp}");
    }

    private static void VerifyArtifactSetsAndCritMath()
    {
        var starters = ArtifactStatCalculator.CreateStarterArtifacts();
        if (starters.Count != 4)
            throw new Exception($"Expected 4 starter artifacts, got {starters.Count}.");

        // 2pc CrimsonEmber (+15% ATK) + 2pc StormCaller (+12% Crit Rate).
        var stats2pc = ArtifactStatCalculator.ComputeFinalStats(
            baseHp: 1000f,
            baseAtk: 100f,
            baseEm: 20f,
            charLevel: 1,
            charAscension: 0,
            weaponBaseAtk: 48f,
            weaponLevel: 1,
            equippedArtifacts: starters);

        if (!stats2pc.ActiveSetBonusesSummary.Contains("CrimsonEmber (2pc)") ||
            !stats2pc.ActiveSetBonusesSummary.Contains("StormCaller (2pc)"))
            throw new Exception($"Expected 2pc CrimsonEmber + 2pc StormCaller bonuses, got '{stats2pc.ActiveSetBonusesSummary}'.");

        AssertNear(stats2pc.MaxHp, 1957f, 0.01f, "2pc MaxHp");
        AssertNear(stats2pc.TotalAttack, 260.06f, 0.02f, "2pc TotalAttack");
        AssertNear(stats2pc.CritRate, 0.275f, 0.001f, "2pc CritRate");
        AssertNear(stats2pc.CritDamage, 0.65f, 0.001f, "2pc CritDamage");
        AssertNear(stats2pc.ElementalMastery, 60f, 0.01f, "2pc ElementalMastery");

        // 4pc CrimsonEmber bonus (+25% Elemental Damage Bonus).
        var crimson4 = new List<ArtifactRecord>
        {
            new ArtifactRecord { Uid = "c1", SetId = ArtifactSetId.CrimsonEmber, Slot = ArtifactSlot.Flower },
            new ArtifactRecord { Uid = "c2", SetId = ArtifactSetId.CrimsonEmber, Slot = ArtifactSlot.Feather },
            new ArtifactRecord { Uid = "c3", SetId = ArtifactSetId.CrimsonEmber, Slot = ArtifactSlot.Sands },
            new ArtifactRecord { Uid = "c4", SetId = ArtifactSetId.CrimsonEmber, Slot = ArtifactSlot.Goblet }
        };
        var stats4pc = ArtifactStatCalculator.ComputeFinalStats(1000f, 100f, 0f, 1, 0, 0f, 1, crimson4);
        if (!stats4pc.ActiveSetBonusesSummary.Contains("CrimsonEmber (4pc)"))
            throw new Exception($"Expected CrimsonEmber (4pc), got '{stats4pc.ActiveSetBonusesSummary}'.");
        AssertNear(stats4pc.ElementalDamageBonus, 0.25f, 0.001f, "4pc CrimsonEmber ElemDmgBonus");
        AssertNear(stats4pc.TotalAttack, 115f, 0.01f, "4pc CrimsonEmber TotalAttack");

        // Artifact level-up cost & stat scaling.
        long gold = 10000L;
        int expectedCost = ArtifactStatCalculator.GetUpgradeGoldCost(1);
        if (expectedCost != 750)
            throw new Exception($"Expected Lv1->Lv2 artifact cost 750, got {expectedCost}.");
        var flower = starters[0];
        float prevHp = flower.FlatHp, prevAtk = flower.FlatAtk, prevCr = flower.CritRate, prevEm = flower.ElementalMastery;
        if (!ArtifactStatCalculator.TryUpgradeArtifact(flower, ref gold, out string err))
            throw new Exception($"Artifact upgrade failed: {err}");
        if (gold != 9250L || flower.Level != 2)
            throw new Exception($"Expected gold=9250 and Level=2, got gold={gold}, Level={flower.Level}.");
        AssertNear(flower.FlatHp, prevHp + 45f, 0.001f, "Upgraded FlatHp");
        AssertNear(flower.FlatAtk, prevAtk + 6f, 0.001f, "Upgraded FlatAtk");
        AssertNear(flower.CritRate, prevCr + 0.008f, 0.0001f, "Upgraded CritRate");
        AssertNear(flower.ElementalMastery, prevEm + 5f, 0.001f, "Upgraded EM");

        // Insufficient gold rejection must leave artifact unchanged.
        long brokeGold = 100L;
        if (ArtifactStatCalculator.TryUpgradeArtifact(flower, ref brokeGold, out _) || flower.Level != 2 || brokeGold != 100L)
            throw new Exception("Expected artifact upgrade to fail cleanly on insufficient gold.");

        // Deterministic crit roll verification.
        float guaranteedCrit = ArtifactStatCalculator.RollDamageWithCrit(100f, 1.0f, 0.75f, new Random(42), out bool hitCrit);
        if (!hitCrit) throw new Exception("Expected 100% crit rate to always crit.");
        AssertNear(guaranteedCrit, 175f, 0.01f, "Guaranteed crit damage");

        float noCrit = ArtifactStatCalculator.RollDamageWithCrit(100f, 0.0f, 0.75f, new Random(42), out bool missedCrit);
        if (missedCrit) throw new Exception("Expected 0% crit rate to never crit.");
        AssertNear(noCrit, 100f, 0.01f, "Non-crit damage");

        var rngA = new Random(2027);
        var rngB = new Random(2027);
        int crits = 0;
        for (int i = 0; i < 1000; i++)
        {
            float dmgA = ArtifactStatCalculator.RollDamageWithCrit(100f, 0.25f, 1.0f, rngA, out bool critA);
            float dmgB = ArtifactStatCalculator.RollDamageWithCrit(100f, 0.25f, 1.0f, rngB, out bool critB);
            if (critA != critB || Math.Abs(dmgA - dmgB) > 0.001f)
                throw new Exception("Crit roll is not deterministic for identical RNG seed!");
            if (critA)
            {
                AssertNear(dmgA, 200f, 0.001f, "Seeded crit hit");
                crits++;
            }
            else
            {
                AssertNear(dmgA, 100f, 0.001f, "Seeded non-crit hit");
            }
        }
        if (crits < 180 || crits > 320)
            throw new Exception($"Unexpected crit count out of 1000 at 25%: {crits}");

        Console.WriteLine($"[PASS] ArtifactSetsAndCritMath: 2pc ATK={stats2pc.TotalAttack:F2}, CR={stats2pc.CritRate * 100f:F1}%, 4pc ElemBonus=+{stats4pc.ElementalDamageBonus * 100f:F0}%, LvUpCost={expectedCost}, SeededCrits={crits}/1000");
    }

    private static void VerifyCookingSystem()
    {
        if (CookingCatalog.Recipes.Length != 4)
            throw new Exception($"Expected 4 recipes, got {CookingCatalog.Recipes.Length}.");

        long gold = 1500L;
        var pantry = new Dictionary<string, int>();

        // Cook Windhaven Roast twice (750 Gold each).
        if (!CookingCatalog.TryCookRecipe("food_windhaven_roast", ref gold, pantry, out var cooked) || gold != 750L || pantry["food_windhaven_roast"] != 1)
            throw new Exception("First Windhaven Roast cook failed or wrong gold/pantry state.");
        if (!CookingCatalog.TryCookRecipe("food_windhaven_roast", ref gold, pantry, out _) || gold != 0L || pantry["food_windhaven_roast"] != 2)
            throw new Exception("Second Windhaven Roast cook failed or wrong gold/pantry state.");

        // Insufficient gold rejection.
        if (CookingCatalog.TryCookRecipe("food_windhaven_roast", ref gold, pantry, out _) || gold != 0L || pantry["food_windhaven_roast"] != 2)
            throw new Exception("Expected cooking with 0 Gold to fail without mutating pantry.");
        long partialGold = 500L;
        if (CookingCatalog.TryCookRecipe("food_sanctuary_elixir", ref partialGold, pantry, out _) || partialGold != 500L || pantry.ContainsKey("food_sanctuary_elixir"))
            throw new Exception("Expected cooking Sanctuary Elixir with 500 Gold to fail.");

        // Consume pantry items down to 0, then verify empty consumption fails.
        if (!CookingCatalog.TryConsumeFood("food_windhaven_roast", pantry, out var eaten) || pantry["food_windhaven_roast"] != 1)
            throw new Exception("First consume failed or pantry did not decrement to 1.");
        AssertNear(eaten.AtkBuffPercent, 0.20f, 0.001f, "Roast AtkBuffPercent");
        AssertNear(eaten.BuffDurationSeconds, 180f, 0.001f, "Roast BuffDurationSeconds");

        if (!CookingCatalog.TryConsumeFood("food_windhaven_roast", pantry, out _) || pantry["food_windhaven_roast"] != 0)
            throw new Exception("Second consume failed or pantry did not decrement to 0.");
        if (CookingCatalog.TryConsumeFood("food_windhaven_roast", pantry, out _) || pantry["food_windhaven_roast"] != 0)
            throw new Exception("Expected consuming empty pantry entry to fail.");

        Console.WriteLine($"[PASS] CookingSystem: Cooked '{cooked.DisplayName}' x2, Rejected insufficient Gold, Consumed down to 0.");
    }

    private static void VerifyMonetizationAndAntiReplay()
    {
        var receipts = new HashSet<string>(StringComparer.Ordinal);
        var firstTime = new HashSet<string>(StringComparer.Ordinal);
        int gems = 0;
        int monthlyDays = 0;

        // First gem pack purchase includes first-time bonus (300 + 300 = 600).
        if (!MonetizationCatalog.TryApplyVerifiedReceipt("rcpt_001", "gems_300", receipts, firstTime, ref gems, ref monthlyDays, out int granted1) || granted1 != 600 || gems != 600)
            throw new Exception("First-time gems_300 bonus failed.");

        // Replay of the exact same receiptId MUST be rejected.
        if (MonetizationCatalog.TryApplyVerifiedReceipt("rcpt_001", "gems_300", receipts, firstTime, ref gems, ref monthlyDays, out _) || gems != 600)
            throw new Exception("Receipt replay exploit detected!");

        // Second unique receipt of gems_300 grants base only (300).
        if (!MonetizationCatalog.TryApplyVerifiedReceipt("rcpt_002", "gems_300", receipts, firstTime, ref gems, ref monthlyDays, out int granted2) || granted2 != 300 || gems != 900)
            throw new Exception("Second gems_300 purchase should grant base only.");

        // Monthly blessing adds +300 gems and +30 days.
        if (!MonetizationCatalog.TryApplyVerifiedReceipt("rcpt_003", "pass_monthly_blessing", receipts, firstTime, ref gems, ref monthlyDays, out int granted3) || granted3 != 300 || monthlyDays != 30 || gems != 1200)
            throw new Exception("Monthly blessing application failed.");

        Console.WriteLine($"[PASS] MonetizationCatalog: Gems={gems}, MonthlyDays={monthlyDays}, ReplayGuard=OK");
    }

    private static void VerifyLocalizationTable()
    {
        if (LocalizationTable.EntryCount < 25)
            throw new Exception($"Expected >=25 localization keys, got {LocalizationTable.EntryCount}.");

        LocalizationTable.CurrentLanguage = GameLanguage.TR;
        if (LocalizationTable.Get("ui.wish") != "Dilek")
            throw new Exception("Turkish localization mismatch for ui.wish.");

        LocalizationTable.CurrentLanguage = GameLanguage.EN;
        if (LocalizationTable.Get("ui.wish") != "Wish")
            throw new Exception("English localization mismatch for ui.wish.");

        // Fallback returns key cleanly for unknown keys.
        if (LocalizationTable.Get("missing.key") != "missing.key")
            throw new Exception("Missing key fallback failed.");

        Console.WriteLine($"[PASS] LocalizationTable: Verified {LocalizationTable.EntryCount} TR/EN entries & fallback.");
    }

    private static void VerifyEconomyBalanceSimulation()
    {
        var casual = EconomyBalanceSimulator.Simulate(PlayerArchetype.CasualF2P);
        var regular = EconomyBalanceSimulator.Simulate(PlayerArchetype.RegularF2P);
        var spender = EconomyBalanceSimulator.Simulate(PlayerArchetype.LightSpender);

        if (casual.PullsPer30Days < 30 || casual.PullsPer30Days > 42)
            throw new Exception($"Casual F2P pulls/30d out of GDD band: {casual.PullsPer30Days}");
        if (regular.PullsPer30Days < 48 || regular.PullsPer30Days > 65)
            throw new Exception($"Regular F2P pulls/30d out of GDD band: {regular.PullsPer30Days}");
        if (spender.PullsPer30Days < 75 || spender.PullsPer30Days > 95)
            throw new Exception($"Light Spender pulls/30d out of GDD band: {spender.PullsPer30Days}");
        if (casual.MaxObservedPity > 80 || regular.MaxObservedPity > 80 || spender.MaxObservedPity > 80)
            throw new Exception("Hard pity 80 exceeded in 90-day simulation!");

        Console.WriteLine(
            $"[PASS] EconomyBalanceSimulator (90d): " +
            $"Casual={casual.PullsPer30Days} pulls/30d ({casual.FiveStarsObtained}x5★), " +
            $"Regular={regular.PullsPer30Days} pulls/30d ({regular.FiveStarsObtained}x5★), " +
            $"Spender={spender.PullsPer30Days} pulls/30d ({spender.FiveStarsObtained}x5★)");
    }

    private static void AssertNear(float actual, float expected, float tolerance, string label)
    {
        if (Math.Abs(actual - expected) > tolerance)
            throw new Exception($"{label}: expected {expected}, got {actual} (tol {tolerance}).");
    }
}
