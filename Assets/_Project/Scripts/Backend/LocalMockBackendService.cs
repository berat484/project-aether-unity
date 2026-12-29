using System;
using System.IO;
using System.Threading.Tasks;
using ProjectAether.Economy;
using ProjectAether.Progression;
using UnityEngine;

namespace ProjectAether.Backend
{
    /// <summary>
    /// Offline development backend persisting account JSON to Application.persistentDataPath.
    /// Swap this component for UgsCloudBackendService before shipping live F2P builds.
    /// </summary>
    public class LocalMockBackendService : MonoBehaviour, IAccountBackendService
    {
        [SerializeField] private GachaBannerData[] _banners;
        [SerializeField] private string _saveFileName = "aether_local_account.json";

        private PlayerAccountSaveData _cachedAccount;
        private readonly System.Random _rng = new();

        private string SavePath => Path.Combine(Application.persistentDataPath, _saveFileName);

        public Task<PlayerAccountSaveData> LoadAccountAsync()
        {
            if (File.Exists(SavePath))
            {
                string json = File.ReadAllText(SavePath);
                _cachedAccount = JsonUtility.FromJson<PlayerAccountSaveData>(json);
            }

            _cachedAccount ??= AccountMutationHelper.CreateStarterAccount();
            PersistLocal();
            return Task.FromResult(_cachedAccount);
        }

        public Task SaveAccountAsync(PlayerAccountSaveData data)
        {
            _cachedAccount = data;
            PersistLocal();
            return Task.CompletedTask;
        }

        public Task<GachaPullResponse> ExecuteGachaPullAsync(string bannerId, int pullCount)
        {
            if (_cachedAccount == null) _cachedAccount = AccountMutationHelper.CreateStarterAccount();
            if (pullCount != 1 && pullCount != 10)
                return Task.FromResult(new GachaPullResponse(false, Array.Empty<GachaPullResult>(), _cachedAccount, "Pull count must be 1 or 10."));

            GachaBannerData banner = FindBanner(bannerId);
            if (banner == null)
                return Task.FromResult(new GachaPullResponse(false, Array.Empty<GachaPullResult>(), _cachedAccount, "Banner not found."));

            int totalCost = banner.PullCostInShards * pullCount;
            if (_cachedAccount.AetherShards < totalCost)
                return Task.FromResult(new GachaPullResponse(false, Array.Empty<GachaPullResult>(), _cachedAccount, "Insufficient Aether Shards."));

            _cachedAccount.AetherShards -= totalCost;
            var pityRecord = AccountMutationHelper.GetOrCreateBannerPity(_cachedAccount, banner.BannerId);
            var pityState = pityRecord.State;

            var cfg = new GachaRulesConfig(
                banner.BaseFiveStarRate, banner.BaseFourStarRate,
                banner.SoftPityStart, banner.SoftPityStepIncrease,
                banner.HardPityFiveStar, banner.HardPityFourStar,
                banner.FeaturedFiveStarId, banner.StandardFiveStarIds,
                banner.FeaturedFourStarIds, banner.ThreeStarIds);

            var results = new GachaPullResult[pullCount];
            for (int i = 0; i < pullCount; i++)
            {
                results[i] = GachaPityEngine.RollOnce(cfg, ref pityState, _rng);
                AccountMutationHelper.GrantGachaItem(_cachedAccount, results[i].ItemId);
            }

            pityRecord.State = pityState;
            PersistLocal();
            return Task.FromResult(new GachaPullResponse(true, results, _cachedAccount));
        }

        public Task<AccountMutationResponse> UpgradeCharacterLevelAsync(string characterId)
        {
            if (_cachedAccount == null) _cachedAccount = AccountMutationHelper.CreateStarterAccount();
            bool ok = AccountMutationHelper.TryUpgradeCharacter(_cachedAccount, characterId, out string err);
            if (ok) PersistLocal();
            return Task.FromResult(new AccountMutationResponse(ok, _cachedAccount, err));
        }

        public Task<AccountMutationResponse> UpgradeWeaponLevelAsync(string weaponUid)
        {
            if (_cachedAccount == null) _cachedAccount = AccountMutationHelper.CreateStarterAccount();
            bool ok = AccountMutationHelper.TryUpgradeWeapon(_cachedAccount, weaponUid, out string err);
            if (ok) PersistLocal();
            return Task.FromResult(new AccountMutationResponse(ok, _cachedAccount, err));
        }

        private GachaBannerData FindBanner(string bannerId)
        {
            if (_banners == null) return null;
            for (int i = 0; i < _banners.Length; i++)
                if (_banners[i] != null && _banners[i].BannerId == bannerId) return _banners[i];
            return null;
        }

        private void PersistLocal()
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(_cachedAccount, true));
        }
    }
}
