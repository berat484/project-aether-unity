using System.Collections.Generic;

namespace ProjectAether.Economy
{
    public readonly struct GliderCosmeticItem
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly int GoldCost;
        public readonly float R;
        public readonly float G;
        public readonly float B;

        public GliderCosmeticItem(string id, string displayName, int goldCost, float r, float g, float b)
        {
            Id = id;
            DisplayName = displayName;
            GoldCost = goldCost;
            R = r;
            G = g;
            B = b;
        }
    }

    /// <summary>
    /// Pure C# direct-purchase Cosmetic Glider Shop (zero-gacha store from docs/GDD.md §5).
    /// </summary>
    public static class CosmeticShopCatalog
    {
        public static readonly GliderCosmeticItem[] Gliders =
        {
            new("glider_azure_celestial", "Azure Celestial Wings", 4000, 0.24f, 0.78f, 1.0f),
            new("glider_crimson_phoenix", "Crimson Phoenix Wings", 6000, 1.0f, 0.30f, 0.16f),
            new("glider_golden_sovereign", "Golden Sovereign Wings", 8000, 0.98f, 0.80f, 0.24f),
            new("glider_electro_storm", "Electro Storm Wings", 6000, 0.72f, 0.34f, 1.0f)
        };

        public static bool TryPurchaseOrEquip(
            string cosmeticId,
            ref long playerGold,
            HashSet<string> unlockedCosmetics,
            out GliderCosmeticItem item,
            out bool wasPurchased)
        {
            wasPurchased = false;
            for (int i = 0; i < Gliders.Length; i++)
            {
                if (Gliders[i].Id != cosmeticId) continue;
                item = Gliders[i];
                if (unlockedCosmetics.Contains(cosmeticId))
                    return true;

                if (playerGold < item.GoldCost)
                    return false;

                playerGold -= item.GoldCost;
                unlockedCosmetics.Add(cosmeticId);
                wasPurchased = true;
                return true;
            }

            item = default;
            return false;
        }
    }
}
