using System;
using System.Collections.Generic;

namespace ProjectAether.Economy
{
    public enum StoreProductKind
    {
        GemPack = 0,
        MonthlyBlessing = 1,
        BattlePass = 2
    }

    public readonly struct StoreProduct
    {
        public readonly string ProductId;
        public readonly string DisplayName;
        public readonly StoreProductKind Kind;
        public readonly int InstantGems;
        public readonly int BonusFirstTimeGems;
        public readonly int DailyShards;
        public readonly int DurationDays;
        public readonly decimal ReferencePriceUsd;

        public StoreProduct(
            string productId,
            string displayName,
            StoreProductKind kind,
            int instantGems,
            int bonusFirstTimeGems,
            int dailyShards,
            int durationDays,
            decimal referencePriceUsd)
        {
            ProductId = productId;
            DisplayName = displayName;
            Kind = kind;
            InstantGems = instantGems;
            BonusFirstTimeGems = bonusFirstTimeGems;
            DailyShards = dailyShards;
            DurationDays = durationDays;
            ReferencePriceUsd = referencePriceUsd;
        }
    }

    public readonly struct BattlePassTier
    {
        public readonly int Level;
        public readonly int FreeGold;
        public readonly int FreeShards;
        public readonly int PaidShards;
        public readonly int PaidXpBooks;

        public BattlePassTier(int level, int freeGold, int freeShards, int paidShards, int paidXpBooks)
        {
            Level = level;
            FreeGold = freeGold;
            FreeShards = freeShards;
            PaidShards = paidShards;
            PaidXpBooks = paidXpBooks;
        }
    }

    /// <summary>
    /// Pure C# F2P monetization catalog matching docs/GDD.md §5:
    /// Astral Gem packs, Monthly Blessing Card, Battle Pass tiers, and idempotent receipt application.
    /// Production receipts MUST be verified server-side in UGS Cloud Code before granting.
    /// </summary>
    public static class MonetizationCatalog
    {
        public static readonly StoreProduct[] Products =
        {
            new("gems_60", "Handful of Astral Gems", StoreProductKind.GemPack, 60, 60, 0, 0, 0.99m),
            new("gems_300", "Pouch of Astral Gems", StoreProductKind.GemPack, 300, 300, 0, 0, 4.99m),
            new("gems_980", "Coffer of Astral Gems", StoreProductKind.GemPack, 980, 980, 0, 0, 14.99m),
            new("gems_1980", "Chest of Astral Gems", StoreProductKind.GemPack, 1980, 1980, 0, 0, 29.99m),
            new("pass_monthly_blessing", "Aether Monthly Blessing", StoreProductKind.MonthlyBlessing, 300, 0, 90, 30, 4.99m),
            new("pass_battle_premium", "Windhaven Chronicle Pass", StoreProductKind.BattlePass, 0, 0, 0, 42, 9.99m)
        };

        public static readonly BattlePassTier[] BattlePassTiers =
        {
            new(1, 5000, 0, 160, 5),
            new(5, 8000, 80, 160, 8),
            new(10, 12000, 160, 320, 10),
            new(20, 20000, 160, 480, 15),
            new(30, 30000, 320, 640, 20)
        };

        public static bool TryFindProduct(string productId, out StoreProduct product)
        {
            for (int i = 0; i < Products.Length; i++)
            {
                if (Products[i].ProductId == productId)
                {
                    product = Products[i];
                    return true;
                }
            }
            product = default;
            return false;
        }

        /// <summary>
        /// Applies a verified receipt idempotently (prevents double-grant / replay exploits).
        /// </summary>
        public static bool TryApplyVerifiedReceipt(
            string receiptId,
            string productId,
            HashSet<string> processedReceipts,
            HashSet<string> firstTimePurchasedProducts,
            ref int astralGems,
            ref int monthlyDaysLeft,
            out int grantedGems)
        {
            grantedGems = 0;
            if (string.IsNullOrWhiteSpace(receiptId) || processedReceipts == null) return false;
            if (processedReceipts.Contains(receiptId)) return false;
            if (!TryFindProduct(productId, out var product)) return false;

            int gems = product.InstantGems;
            if (product.Kind == StoreProductKind.GemPack && firstTimePurchasedProducts != null && !firstTimePurchasedProducts.Contains(productId))
            {
                gems += product.BonusFirstTimeGems;
                firstTimePurchasedProducts.Add(productId);
            }

            if (product.Kind == StoreProductKind.MonthlyBlessing)
                monthlyDaysLeft = Math.Min(180, monthlyDaysLeft + product.DurationDays);

            astralGems += gems;
            grantedGems = gems;
            processedReceipts.Add(receiptId);
            return true;
        }
    }
}
