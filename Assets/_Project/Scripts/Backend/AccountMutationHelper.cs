using System;
using ProjectAether.Economy;
using ProjectAether.Progression;

namespace ProjectAether.Backend
{
    /// <summary>
    /// Pure C# economy & inventory mutation rules shared between offline testing and server code.
    /// Keeps currency spending, pity lookup, duplicate constellation grants, and upgrades consistent.
    /// </summary>
    public static class AccountMutationHelper
    {
        public static PlayerAccountSaveData CreateStarterAccount()
        {
            var data = new PlayerAccountSaveData
            {
                Gold = 30000,
                AetherShards = 1600,
                Vitality = 160,
                LastVitalityUtcSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };

            data.Characters.Add(new OwnedCharacterRecord { CharacterId = "char_pyro_blade", Level = 1 });
            data.Characters.Add(new OwnedCharacterRecord { CharacterId = "char_hydro_mage", Level = 1 });
            data.Characters.Add(new OwnedCharacterRecord { CharacterId = "char_electro_bow", Level = 1 });
            data.Characters.Add(new OwnedCharacterRecord { CharacterId = "char_anemo_wind", Level = 1 });
            data.Weapons.Add(new OwnedWeaponRecord { Uid = Guid.NewGuid().ToString("N"), WeaponId = "wpn_iron_3", Level = 1 });
            data.Materials.Add(new ItemStackRecord { ItemId = CharacterProgressionCalculator.XP_BOOK_MATERIAL_ID, Quantity = 30 });
            data.Materials.Add(new ItemStackRecord { ItemId = CharacterProgressionCalculator.WEAPON_ORE_MATERIAL_ID, Quantity = 30 });
            return data;
        }

        public static void GrantGachaItem(PlayerAccountSaveData account, string itemId)
        {
            if (itemId.StartsWith("char_", StringComparison.OrdinalIgnoreCase))
            {
                var owned = account.Characters.Find(c => c.CharacterId == itemId);
                if (owned != null) owned.DuplicateRank = Math.Min(6, owned.DuplicateRank + 1);
                else account.Characters.Add(new OwnedCharacterRecord { CharacterId = itemId, Level = 1 });
                return;
            }

            account.Weapons.Add(new OwnedWeaponRecord
            {
                Uid = Guid.NewGuid().ToString("N"),
                WeaponId = itemId,
                Level = 1
            });
        }

        public static bool TryConsumeMaterial(PlayerAccountSaveData account, string itemId, int amount)
        {
            if (amount <= 0) return true;
            var stack = account.Materials.Find(m => m.ItemId == itemId);
            if (stack == null || stack.Quantity < amount) return false;
            stack.Quantity -= amount;
            return true;
        }

        public static bool TryUpgradeCharacter(PlayerAccountSaveData account, string characterId, out string error)
        {
            error = null;
            var c = account.Characters.Find(x => x.CharacterId == characterId);
            if (c == null) { error = "Character not owned."; return false; }
            if (c.Level >= CharacterProgressionCalculator.MAX_CHARACTER_LEVEL) { error = "Max level reached."; return false; }

            var cost = CharacterProgressionCalculator.GetCharacterLevelUpCost(c.Level, c.AscensionRank);
            if (account.Gold < cost.GoldRequired) { error = "Insufficient Gold."; return false; }
            if (!TryConsumeMaterial(account, CharacterProgressionCalculator.XP_BOOK_MATERIAL_ID, cost.XpBooksRequired))
            {
                error = "Insufficient XP Books.";
                return false;
            }

            account.Gold -= cost.GoldRequired;
            if (cost.RequiresAscension) c.AscensionRank++;
            else c.Level++;
            return true;
        }

        public static bool TryUpgradeWeapon(PlayerAccountSaveData account, string weaponUid, out string error)
        {
            error = null;
            var w = account.Weapons.Find(x => x.Uid == weaponUid);
            if (w == null) { error = "Weapon not found."; return false; }
            if (w.Level >= CharacterProgressionCalculator.MAX_WEAPON_LEVEL) { error = "Weapon max level reached."; return false; }

            var cost = CharacterProgressionCalculator.GetWeaponLevelUpCost(w.Level);
            if (account.Gold < cost.GoldRequired) { error = "Insufficient Gold."; return false; }
            if (!TryConsumeMaterial(account, CharacterProgressionCalculator.WEAPON_ORE_MATERIAL_ID, cost.XpBooksRequired))
            {
                error = "Insufficient Enhancement Ore.";
                return false;
            }

            account.Gold -= cost.GoldRequired;
            w.Level++;
            return true;
        }

        public static BannerPityRecord GetOrCreateBannerPity(PlayerAccountSaveData account, string bannerId)
        {
            var record = account.BannerPities.Find(b => b.BannerId == bannerId);
            if (record != null) return record;
            record = new BannerPityRecord { BannerId = bannerId, State = default };
            account.BannerPities.Add(record);
            return record;
        }
    }
}
