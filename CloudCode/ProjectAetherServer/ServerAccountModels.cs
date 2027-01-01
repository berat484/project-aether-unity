using System;
using System.Collections.Generic;

namespace ProjectAetherServer
{
    public sealed class ServerAccount
    {
        public long Gold { get; set; } = 30000;
        public int AetherShards { get; set; } = 1600;
        public int AstralGems { get; set; } = 0;
        public List<ServerCharacter> Characters { get; set; } = new();
        public List<ServerWeapon> Weapons { get; set; } = new();
        public List<ServerMaterial> Materials { get; set; } = new();
        public Dictionary<string, ServerPityState> BannerPities { get; set; } = new();
        public List<string> UnlockedCosmeticIds { get; set; } = new();
        public List<string> ProcessedReceiptIds { get; set; } = new();
        public string DailyClaimDateKey { get; set; } = string.Empty;
        public string LastActionUtc { get; set; } = string.Empty;
        public int MonthlyBlessingDaysLeft { get; set; } = 0;

        public static ServerAccount CreateStarter() => new()
        {
            Characters =
            {
                new ServerCharacter { CharacterId = "char_pyro_blade" },
                new ServerCharacter { CharacterId = "char_hydro_mage" },
                new ServerCharacter { CharacterId = "char_electro_bow" },
                new ServerCharacter { CharacterId = "char_anemo_wind" }
            },
            Weapons = { new ServerWeapon { Uid = Guid.NewGuid().ToString("N"), WeaponId = "wpn_iron_3" } },
            Materials = { new ServerMaterial { ItemId = "mat_xp_tome", Quantity = 30 }, new ServerMaterial { ItemId = "mat_enhance_ore", Quantity = 30 } }
        };

        public ServerPityState GetOrCreatePity(string bannerId)
        {
            if (!BannerPities.TryGetValue(bannerId, out var state))
            {
                state = new ServerPityState();
                BannerPities[bannerId] = state;
            }
            return state;
        }

        public void GrantItem(string itemId)
        {
            if (itemId.StartsWith("char_", StringComparison.OrdinalIgnoreCase))
            {
                var owned = Characters.Find(c => c.CharacterId == itemId);
                if (owned != null) owned.DuplicateRank = Math.Min(6, owned.DuplicateRank + 1);
                else Characters.Add(new ServerCharacter { CharacterId = itemId });
                return;
            }

            Weapons.Add(new ServerWeapon { Uid = Guid.NewGuid().ToString("N"), WeaponId = itemId });
        }

        public bool TryConsumeMaterial(string itemId, int amount)
        {
            if (amount <= 0) return true;
            var stack = Materials.Find(m => m.ItemId == itemId);
            if (stack == null || stack.Quantity < amount) return false;
            stack.Quantity -= amount;
            return true;
        }
    }

    public sealed class ServerCharacter
    {
        public string CharacterId { get; set; } = string.Empty;
        public int Level { get; set; } = 1;
        public int AscensionRank { get; set; } = 0;
        public int DuplicateRank { get; set; } = 0;
    }

    public sealed class ServerWeapon
    {
        public string Uid { get; set; } = string.Empty;
        public string WeaponId { get; set; } = string.Empty;
        public int Level { get; set; } = 1;
    }

    public sealed class ServerMaterial
    {
        public string ItemId { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }

    public sealed class ServerPityState
    {
        public int PullsSinceFive { get; set; }
        public int PullsSinceFour { get; set; }
        public bool NextFiveGuaranteed { get; set; }
    }

    public sealed record ServerPullResult(int RarityStars, string ItemId, bool WasFeatured, int PityCountUsed);
}
