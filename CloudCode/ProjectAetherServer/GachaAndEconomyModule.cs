using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudSave.Model;

namespace ProjectAetherServer
{
    /// <summary>
    /// Server-authoritative Unity Gaming Services (UGS) Cloud Code C# Module.
    /// Executes gacha pulls with cryptographic RNG, enforces pity & 50/50 guarantees,
    /// validates Gold/XP material sinks, and persists protected account data in Cloud Save.
    /// </summary>
    public class GachaAndEconomyModule
    {
        private const string ACCOUNT_KEY = "account_snapshot_v1";
        private const int PULL_COST_SHARDS = 160;
        private const double BASE_FIVE_STAR_RATE = 0.008;
        private const double BASE_FOUR_STAR_RATE = 0.055;
        private const int SOFT_PITY_START = 65;
        private const double SOFT_PITY_STEP = 0.06;
        private const int HARD_PITY_FIVE = 80;
        private const int HARD_PITY_FOUR = 10;

        [CloudCodeFunction("ExecuteGachaPull")]
        public async Task<string> ExecuteGachaPull(
            IExecutionContext ctx,
            IGameApiClient apiClient,
            string bannerId,
            int pullCount)
        {
            if (pullCount != 1 && pullCount != 10)
                return SerializeError("Pull count must be 1 or 10.");

            var account = await LoadProtectedAccountAsync(ctx, apiClient);
            int totalCost = PULL_COST_SHARDS * pullCount;
            if (account.AetherShards < totalCost)
                return SerializeError("Insufficient Aether Shards.");

            account.AetherShards -= totalCost;
            var pity = account.GetOrCreatePity(bannerId);
            var results = new List<ServerPullResult>(pullCount);

            for (int i = 0; i < pullCount; i++)
            {
                var pull = RollCryptographic(pity);
                account.GrantItem(pull.ItemId);
                results.Add(pull);
            }

            await SaveProtectedAccountAsync(ctx, apiClient, account);
            return JsonSerializer.Serialize(new { Success = true, Results = results, UpdatedAccount = account });
        }

        [CloudCodeFunction("UpgradeCharacterLevel")]
        public async Task<string> UpgradeCharacterLevel(
            IExecutionContext ctx,
            IGameApiClient apiClient,
            string characterId)
        {
            var account = await LoadProtectedAccountAsync(ctx, apiClient);
            var character = account.Characters.Find(c => c.CharacterId == characterId);
            if (character == null) return SerializeError("Character not owned.");
            if (character.Level >= 80) return SerializeError("Max level reached.");

            int cap = (character.AscensionRank + 1) * 20;
            bool requiresAscension = character.Level >= cap;
            int xpBooks = requiresAscension ? 0 : Math.Max(1, (int)Math.Ceiling(Math.Pow(character.Level, 1.25) * 0.25));
            int goldCost = requiresAscension ? cap * 150 : xpBooks * 400;

            if (account.Gold < goldCost) return SerializeError("Insufficient Gold.");
            if (!account.TryConsumeMaterial("mat_xp_tome", xpBooks)) return SerializeError("Insufficient XP Books.");

            account.Gold -= goldCost;
            if (requiresAscension) character.AscensionRank++;
            else character.Level++;

            await SaveProtectedAccountAsync(ctx, apiClient, account);
            return JsonSerializer.Serialize(new { Success = true, UpdatedAccount = account });
        }

        [CloudCodeFunction("ConvertGemsToShards")]
        public async Task<string> ConvertGemsToShards(
            IExecutionContext ctx,
            IGameApiClient apiClient,
            int amount)
        {
            if (amount <= 0) return SerializeError("Amount must be positive.");
            var account = await LoadProtectedAccountAsync(ctx, apiClient);
            if (account.AstralGems < amount) return SerializeError("Insufficient Astral Gems.");

            account.AstralGems -= amount;
            account.AetherShards += amount;
            await SaveProtectedAccountAsync(ctx, apiClient, account);
            return JsonSerializer.Serialize(new { Success = true, UpdatedAccount = account });
        }

        private static ServerPullResult RollCryptographic(ServerPityState pity)
        {
            pity.PullsSinceFive++;
            pity.PullsSinceFour++;

            double fiveRate = pity.PullsSinceFive >= HARD_PITY_FIVE
                ? 1.0
                : (pity.PullsSinceFive < SOFT_PITY_START
                    ? BASE_FIVE_STAR_RATE
                    : Math.Min(1.0, BASE_FIVE_STAR_RATE + (pity.PullsSinceFive - SOFT_PITY_START + 1) * SOFT_PITY_STEP));

            double roll = NextCryptoDouble();
            if (roll < fiveRate)
            {
                int used = pity.PullsSinceFive;
                pity.PullsSinceFive = 0;
                pity.PullsSinceFour = 0;
                bool winFeatured = pity.NextFiveGuaranteed || NextCryptoDouble() < 0.5;
                pity.NextFiveGuaranteed = !winFeatured;
                string[] stdFive = { "char_pyro_5", "char_hydro_5", "char_electro_5" };
                string itemId = winFeatured ? "char_aether_5" : stdFive[(int)(NextCryptoDouble() * stdFive.Length) % stdFive.Length];
                return new ServerPullResult(5, itemId, winFeatured, used);
            }

            if (pity.PullsSinceFour >= HARD_PITY_FOUR || roll < fiveRate + BASE_FOUR_STAR_RATE)
            {
                int used = pity.PullsSinceFour;
                pity.PullsSinceFour = 0;
                string itemId = NextCryptoDouble() < 0.5 ? "char_electro_4" : "char_anemo_4";
                return new ServerPullResult(4, itemId, false, used);
            }

            return new ServerPullResult(3, "wpn_iron_3", false, 0);
        }

        private static double NextCryptoDouble()
        {
            Span<byte> bytes = stackalloc byte[8];
            RandomNumberGenerator.Fill(bytes);
            ulong value = BitConverter.ToUInt64(bytes) >> 11;
            return value / (double)(1UL << 53);
        }

        private static async Task<ServerAccount> LoadProtectedAccountAsync(IExecutionContext ctx, IGameApiClient api)
        {
            var res = await api.CloudSaveData.GetProtectedItemsAsync(ctx, ctx.AccessToken, ctx.ProjectId, ctx.PlayerId, new List<string> { ACCOUNT_KEY });
            if (res.Data.Results.Count > 0 && res.Data.Results[0].Value != null)
                return JsonSerializer.Deserialize<ServerAccount>(res.Data.Results[0].Value.ToString()!) ?? ServerAccount.CreateStarter();
            return ServerAccount.CreateStarter();
        }

        private static async Task SaveProtectedAccountAsync(IExecutionContext ctx, IGameApiClient api, ServerAccount account)
        {
            var body = new SetItemBody(ACCOUNT_KEY, JsonSerializer.Serialize(account));
            await api.CloudSaveData.SetProtectedItemAsync(ctx, ctx.AccessToken, ctx.ProjectId, ctx.PlayerId, body);
        }

        private static string SerializeError(string message) =>
            JsonSerializer.Serialize(new { Success = false, ErrorMessage = message });
    }
}
