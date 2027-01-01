using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProjectAether.Economy;
using ProjectAether.Progression;
using UnityEngine;
#if UGS_ENABLED
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.CloudSave;
using Unity.Services.Core;
#endif

namespace ProjectAether.Backend
{
    /// <summary>
    /// Production server-authoritative backend using Unity Gaming Services
    /// (Authentication + Cloud Save for Cross-Save + Cloud Code C# Module for Gacha & Upgrades).
    /// Install UGS packages and add 'UGS_ENABLED' to Scripting Define Symbols to activate.
    /// </summary>
    public class UgsCloudBackendService : MonoBehaviour, IAccountBackendService
    {
        private const string ACCOUNT_SAVE_KEY = "account_snapshot_v1";
        private const string MODULE_NAME = "ProjectAetherServer";

        private bool _initialized;

        private async Task EnsureSignedInAsync()
        {
            if (_initialized) return;
#if UGS_ENABLED
            await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            _initialized = true;
#else
            await Task.CompletedTask;
            throw new InvalidOperationException(
                "UGS packages are not enabled. Install com.unity.services.authentication, cloudsave, cloudcode and define UGS_ENABLED.");
#endif
        }

        public async Task<PlayerAccountSaveData> LoadAccountAsync()
        {
            await EnsureSignedInAsync();
#if UGS_ENABLED
            var saved = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { ACCOUNT_SAVE_KEY });
            if (saved.TryGetValue(ACCOUNT_SAVE_KEY, out var item))
                return JsonUtility.FromJson<PlayerAccountSaveData>(item.Value.GetAsString());

            var starter = AccountMutationHelper.CreateStarterAccount();
            await SaveAccountAsync(starter);
            return starter;
#else
            return AccountMutationHelper.CreateStarterAccount();
#endif
        }

        public async Task SaveAccountAsync(PlayerAccountSaveData data)
        {
            await EnsureSignedInAsync();
#if UGS_ENABLED
            // Note: Only non-authoritative preferences/loadouts should be saved directly from client.
            // Currencies, pity, and owned roster are mutated exclusively inside Cloud Code functions.
            var payload = new Dictionary<string, object> { { ACCOUNT_SAVE_KEY, JsonUtility.ToJson(data) } };
            await CloudSaveService.Instance.Data.Player.SaveAsync(payload);
#endif
        }

        public async Task<GachaPullResponse> ExecuteGachaPullAsync(string bannerId, int pullCount)
        {
            await EnsureSignedInAsync();
#if UGS_ENABLED
            var args = new Dictionary<string, object> { { "bannerId", bannerId }, { "pullCount", pullCount } };
            var json = await CloudCodeService.Instance.CallModuleEndpointAsync<string>(MODULE_NAME, "ExecuteGachaPull", args);
            return JsonUtility.FromJson<GachaPullResponse>(json);
#else
            return new GachaPullResponse(false, Array.Empty<GachaPullResult>(), null, "UGS_ENABLED not defined.");
#endif
        }

        public async Task<AccountMutationResponse> UpgradeCharacterLevelAsync(string characterId)
        {
            await EnsureSignedInAsync();
#if UGS_ENABLED
            var args = new Dictionary<string, object> { { "characterId", characterId } };
            var json = await CloudCodeService.Instance.CallModuleEndpointAsync<string>(MODULE_NAME, "UpgradeCharacterLevel", args);
            return JsonUtility.FromJson<AccountMutationResponse>(json);
#else
            return new AccountMutationResponse(false, null, "UGS_ENABLED not defined.");
#endif
        }

        public async Task<AccountMutationResponse> UpgradeWeaponLevelAsync(string weaponUid)
        {
            await EnsureSignedInAsync();
#if UGS_ENABLED
            var args = new Dictionary<string, object> { { "weaponUid", weaponUid } };
            var json = await CloudCodeService.Instance.CallModuleEndpointAsync<string>(MODULE_NAME, "UpgradeWeaponLevel", args);
            return JsonUtility.FromJson<AccountMutationResponse>(json);
#else
            return new AccountMutationResponse(false, null, "UGS_ENABLED not defined.");
#endif
        }

        public async Task<AccountMutationResponse> PurchaseCosmeticAsync(string cosmeticId)
        {
            await EnsureSignedInAsync();
#if UGS_ENABLED
            var args = new Dictionary<string, object> { { "cosmeticId", cosmeticId } };
            var json = await CloudCodeService.Instance.CallModuleEndpointAsync<string>(MODULE_NAME, "PurchaseCosmetic", args);
            return JsonUtility.FromJson<AccountMutationResponse>(json);
#else
            return new AccountMutationResponse(false, null, "UGS_ENABLED not defined.");
#endif
        }

        public async Task<AccountMutationResponse> ConvertGemsToShardsAsync(int amount)
        {
            await EnsureSignedInAsync();
#if UGS_ENABLED
            var args = new Dictionary<string, object> { { "amount", amount } };
            var json = await CloudCodeService.Instance.CallModuleEndpointAsync<string>(MODULE_NAME, "ConvertGemsToShards", args);
            return JsonUtility.FromJson<AccountMutationResponse>(json);
#else
            return new AccountMutationResponse(false, null, "UGS_ENABLED not defined.");
#endif
        }

        public async Task<AccountMutationResponse> ClaimDailyCommissionAsync()
        {
            await EnsureSignedInAsync();
#if UGS_ENABLED
            var json = await CloudCodeService.Instance.CallModuleEndpointAsync<string>(MODULE_NAME, "ClaimDailyCommission", new Dictionary<string, object>());
            return JsonUtility.FromJson<AccountMutationResponse>(json);
#else
            return new AccountMutationResponse(false, null, "UGS_ENABLED not defined.");
#endif
        }

        public void SignOut()
        {
#if UGS_ENABLED
            if (AuthenticationService.Instance.IsSignedIn)
                AuthenticationService.Instance.SignOut();
#endif
            _initialized = false;
        }
    }
}
