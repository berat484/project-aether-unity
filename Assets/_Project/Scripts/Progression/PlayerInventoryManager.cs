using System;
using System.Threading.Tasks;
using ProjectAether.Backend;
using ProjectAether.Economy;
using UnityEngine;

namespace ProjectAether.Progression
{
    /// <summary>
    /// Client-side inventory, currency, weapon equip, and upgrade coordinator.
    /// Delegates authoritative mutations (gacha pulls, upgrades, saves) to IAccountBackendService.
    /// </summary>
    public class PlayerInventoryManager : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour _backendServiceComponent;

        private IAccountBackendService _backend;
        public PlayerAccountSaveData Account { get; private set; }

        public event Action<PlayerAccountSaveData> OnAccountUpdated;
        public event Action<GachaPullResult[]> OnGachaPulled;

        private void Awake()
        {
            _backend = _backendServiceComponent as IAccountBackendService;
            if (_backend == null)
                Debug.LogError("[PlayerInventoryManager] Assigned backend does not implement IAccountBackendService.");
        }

        private async void Start()
        {
            if (_backend == null) return;
            Account = await _backend.LoadAccountAsync();
            OnAccountUpdated?.Invoke(Account);
        }

        public async Task<GachaPullResult[]> RequestGachaPullAsync(GachaBannerData banner, int pullCount)
        {
            if (_backend == null || banner == null) return Array.Empty<GachaPullResult>();
            var response = await _backend.ExecuteGachaPullAsync(banner.BannerId, pullCount);
            if (!response.Success)
            {
                Debug.LogWarning($"[Gacha] Pull rejected: {response.ErrorMessage}");
                return Array.Empty<GachaPullResult>();
            }

            Account = response.UpdatedAccount;
            OnAccountUpdated?.Invoke(Account);
            OnGachaPulled?.Invoke(response.Results);
            return response.Results;
        }

        public async Task<bool> RequestCharacterLevelUpAsync(string characterId)
        {
            if (_backend == null) return false;
            var response = await _backend.UpgradeCharacterLevelAsync(characterId);
            if (!response.Success)
            {
                Debug.LogWarning($"[Progression] Upgrade rejected: {response.ErrorMessage}");
                return false;
            }

            Account = response.UpdatedAccount;
            OnAccountUpdated?.Invoke(Account);
            return true;
        }

        public async Task<bool> RequestWeaponLevelUpAsync(string weaponUid)
        {
            if (_backend == null) return false;
            var response = await _backend.UpgradeWeaponLevelAsync(weaponUid);
            if (!response.Success)
            {
                Debug.LogWarning($"[Progression] Weapon upgrade rejected: {response.ErrorMessage}");
                return false;
            }

            Account = response.UpdatedAccount;
            OnAccountUpdated?.Invoke(Account);
            return true;
        }

        public async Task<bool> EquipWeaponAsync(string characterId, string weaponUid)
        {
            if (_backend == null || Account == null) return false;
            var character = Account.Characters.Find(c => c.CharacterId == characterId);
            var weapon = Account.Weapons.Find(w => w.Uid == weaponUid);
            if (character == null || weapon == null) return false;

            // Unequip from any previous holder
            foreach (var c in Account.Characters)
            {
                if (c.EquippedWeaponUid == weaponUid) c.EquippedWeaponUid = string.Empty;
            }

            character.EquippedWeaponUid = weaponUid;
            await _backend.SaveAccountAsync(Account);
            OnAccountUpdated?.Invoke(Account);
            return true;
        }

        public async Task GrantExplorationRewardAsync(int gold, int aetherShards, int xpBooks = 0)
        {
            if (_backend == null || Account == null) return;
            Account.Gold += gold;
            Account.AetherShards += aetherShards;
            if (xpBooks > 0)
            {
                var stack = Account.Materials.Find(m => m.ItemId == CharacterProgressionCalculator.XP_BOOK_MATERIAL_ID);
                if (stack != null) stack.Quantity += xpBooks;
                else Account.Materials.Add(new ItemStackRecord { ItemId = CharacterProgressionCalculator.XP_BOOK_MATERIAL_ID, Quantity = xpBooks });
            }

            await _backend.SaveAccountAsync(Account);
            OnAccountUpdated?.Invoke(Account);
        }

        public async Task<bool> PurchaseCosmeticAsync(string cosmeticId, long goldCost)
        {
            if (_backend == null || Account == null || string.IsNullOrEmpty(cosmeticId) || goldCost < 0)
                return false;

            Account.UnlockedCosmeticIds ??= new System.Collections.Generic.List<string>();
            if (Account.UnlockedCosmeticIds.Contains(cosmeticId))
                return true;

            if (Account.Gold < goldCost)
                return false;

            Account.Gold -= goldCost;
            Account.UnlockedCosmeticIds.Add(cosmeticId);
            await _backend.SaveAccountAsync(Account);
            OnAccountUpdated?.Invoke(Account);
            return true;
        }
    }
}
