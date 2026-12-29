using System.Threading.Tasks;
using ProjectAether.Economy;
using ProjectAether.Progression;

namespace ProjectAether.Backend
{
    public readonly struct AccountMutationResponse
    {
        public readonly bool Success;
        public readonly string ErrorMessage;
        public readonly PlayerAccountSaveData UpdatedAccount;

        public AccountMutationResponse(bool success, PlayerAccountSaveData updatedAccount, string errorMessage = null)
        {
            Success = success;
            UpdatedAccount = updatedAccount;
            ErrorMessage = errorMessage;
        }
    }

    public readonly struct GachaPullResponse
    {
        public readonly bool Success;
        public readonly string ErrorMessage;
        public readonly GachaPullResult[] Results;
        public readonly PlayerAccountSaveData UpdatedAccount;

        public GachaPullResponse(bool success, GachaPullResult[] results, PlayerAccountSaveData updatedAccount, string errorMessage = null)
        {
            Success = success;
            Results = results;
            UpdatedAccount = updatedAccount;
            ErrorMessage = errorMessage;
        }
    }

    /// <summary>
    /// Abstraction separating Unity gameplay/UI from where account mutations run:
    /// LocalMockBackendService during solo offline prototyping, UgsCloudBackendService in production.
    /// </summary>
    public interface IAccountBackendService
    {
        Task<PlayerAccountSaveData> LoadAccountAsync();
        Task SaveAccountAsync(PlayerAccountSaveData data);
        Task<GachaPullResponse> ExecuteGachaPullAsync(string bannerId, int pullCount);
        Task<AccountMutationResponse> UpgradeCharacterLevelAsync(string characterId);
        Task<AccountMutationResponse> UpgradeWeaponLevelAsync(string weaponUid);
    }
}
