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

        private static readonly Dictionary<string, long> CosmeticGoldPrices = new(StringComparer.Ordinal)
        {
            ["glider_azure_celestial"] = 4000,
            ["glider_crimson_phoenix"] = 6000,
            ["glider_golden_sovereign"] = 8000,
            ["glider_electro_storm"] = 6000
        };

        private static readonly HashSet<string> ValidBannerIds = new(StringComparer.Ordinal)
        {
            "banner_winds_of_aether",
            "banner_standard"
        };

        private static readonly Dictionary<string, int> GemProductAmounts = new(StringComparer.Ordinal)
        {
            ["gems_60"] = 60,
            ["gems_300"] = 300,
            ["gems_980"] = 980,
            ["gems_1980"] = 1980,
            ["pass_monthly_blessing"] = 300
        };

        private const int MAX_CONVERSION_BATCH = 16000;
        private const int DAILY_COMMISSION_SHARDS = 120;
        private const int MONTHLY_BLESSING_DAILY_SHARDS = 90;

        [CloudCodeFunction("ExecuteGachaPull")]
        public async Task<string> ExecuteGachaPull(
            IExecutionContext ctx,
            IGameApiClient apiClient,
            string bannerId,
            int pullCount)
        {
            if (string.IsNullOrWhiteSpace(bannerId))
                return SerializeError("Banner ID is required.");
            if (!ValidBannerIds.Contains(bannerId))
                return SerializeError("Unknown or inactive banner ID.");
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

            account.LastActionUtc = DateTime.UtcNow.ToString("O");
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

            account.LastActionUtc = DateTime.UtcNow.ToString("O");
            await SaveProtectedAccountAsync(ctx, apiClient, account);
            return JsonSerializer.Serialize(new { Success = true, UpdatedAccount = account });
        }

        [CloudCodeFunction("ConvertGemsToShards")]
        public async Task<string> ConvertGemsToShards(
            IExecutionContext ctx,
            IGameApiClient apiClient,
            int amount)
        {
            if (amount <= 0 || amount > MAX_CONVERSION_BATCH)
                return SerializeError($"Amount must be between 1 and {MAX_CONVERSION_BATCH}.");
            var account = await LoadProtectedAccountAsync(ctx, apiClient);
            if (account.AstralGems < amount) return SerializeError("Insufficient Astral Gems.");

            account.AstralGems -= amount;
            account.AetherShards += amount;
            account.LastActionUtc = DateTime.UtcNow.ToString("O");
            await SaveProtectedAccountAsync(ctx, apiClient, account);
            return JsonSerializer.Serialize(new { Success = true, UpdatedAccount = account });
        }

        [CloudCodeFunction("UpgradeWeaponLevel")]
        public async Task<string> UpgradeWeaponLevel(
            IExecutionContext ctx,
            IGameApiClient apiClient,
            string weaponUid)
        {
            if (string.IsNullOrWhiteSpace(weaponUid))
                return SerializeError("Weapon UID is required.");

            var account = await LoadProtectedAccountAsync(ctx, apiClient);
            var weapon = account.Weapons.Find(w => w.Uid == weaponUid);
            if (weapon == null) return SerializeError("Weapon not found.");
            if (weapon.Level >= 80) return SerializeError("Weapon max level reached.");

            int ores = Math.Max(1, (int)Math.Ceiling(Math.Pow(weapon.Level, 1.2) * 0.3));
            int goldCost = ores * 300;

            if (account.Gold < goldCost) return SerializeError("Insufficient Gold.");
            if (!account.TryConsumeMaterial("mat_enhance_ore", ores)) return SerializeError("Insufficient Enhancement Ore.");

            account.Gold -= goldCost;
            weapon.Level++;

            account.LastActionUtc = DateTime.UtcNow.ToString("O");
            await SaveProtectedAccountAsync(ctx, apiClient, account);
            return JsonSerializer.Serialize(new { Success = true, UpdatedAccount = account });
        }

        [CloudCodeFunction("PurchaseCosmetic")]
        public async Task<string> PurchaseCosmetic(
            IExecutionContext ctx,
            IGameApiClient apiClient,
            string cosmeticId)
        {
            if (string.IsNullOrWhiteSpace(cosmeticId) || !CosmeticGoldPrices.TryGetValue(cosmeticId, out long goldCost))
                return SerializeError("Unknown cosmetic ID.");

            var account = await LoadProtectedAccountAsync(ctx, apiClient);
            account.UnlockedCosmeticIds ??= new List<string>();
            if (account.UnlockedCosmeticIds.Contains(cosmeticId))
                return JsonSerializer.Serialize(new { Success = true, AlreadyOwned = true, UpdatedAccount = account });

            if (account.Gold < goldCost)
                return SerializeError("Insufficient Gold.");

            account.Gold -= goldCost;
            account.UnlockedCosmeticIds.Add(cosmeticId);
            account.LastActionUtc = DateTime.UtcNow.ToString("O");

            await SaveProtectedAccountAsync(ctx, apiClient, account);
            return JsonSerializer.Serialize(new { Success = true, AlreadyOwned = false, UpdatedAccount = account });
        }

        [CloudCodeFunction("ClaimDailyCommission")]
        public async Task<string> ClaimDailyCommission(
            IExecutionContext ctx,
            IGameApiClient apiClient)
        {
            string todayKey = DateTime.UtcNow.ToString("yyyy-MM-dd");
            var account = await LoadProtectedAccountAsync(ctx, apiClient);
            if (account.DailyClaimDateKey == todayKey)
                return SerializeError("Daily commissions already claimed for today (UTC).");

            int shardBonus = DAILY_COMMISSION_SHARDS;
            if (account.MonthlyBlessingDaysLeft > 0)
            {
                account.MonthlyBlessingDaysLeft--;
                shardBonus += MONTHLY_BLESSING_DAILY_SHARDS;
            }

            account.DailyClaimDateKey = todayKey;
            account.AetherShards += shardBonus;
            account.Gold += 5000;
            account.LastActionUtc = DateTime.UtcNow.ToString("O");

            await SaveProtectedAccountAsync(ctx, apiClient, account);
            return JsonSerializer.Serialize(new { Success = true, ShardsGranted = shardBonus, UpdatedAccount = account });
        }

        [CloudCodeFunction("GrantReceiptValidatedGems")]
        public async Task<string> GrantReceiptValidatedGems(
            IExecutionContext ctx,
            IGameApiClient apiClient,
            string receiptId,
            string productId,
            bool serverVerified)
        {
            if (!serverVerified)
                return SerializeError("IAP receipt must be verified with Google Play / App Store API before granting.");
            if (string.IsNullOrWhiteSpace(receiptId) || receiptId.Length > 128)
                return SerializeError("Invalid receipt ID.");
            if (string.IsNullOrWhiteSpace(productId) || !GemProductAmounts.TryGetValue(productId, out int gems))
                return SerializeError("Unknown IAP product ID.");

            var account = await LoadProtectedAccountAsync(ctx, apiClient);
            account.ProcessedReceiptIds ??= new List<string>();
            if (account.ProcessedReceiptIds.Contains(receiptId))
                return SerializeError("Receipt already processed (replay rejected).");

            account.ProcessedReceiptIds.Add(receiptId);
            account.AstralGems += gems;
            if (productId == "pass_monthly_blessing")
                account.MonthlyBlessingDaysLeft = Math.Min(180, account.MonthlyBlessingDaysLeft + 30);

            account.LastActionUtc = DateTime.UtcNow.ToString("O");
            await SaveProtectedAccountAsync(ctx, apiClient, account);
            return JsonSerializer.Serialize(new { Success = true, GemsGranted = gems, UpdatedAccount = account });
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
                string itemId = NextCryptoDouble() < 0.5 ? "char_electro_bow" : "char_anemo_wind";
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
