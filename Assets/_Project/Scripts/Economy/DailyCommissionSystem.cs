using System;
using System.Collections.Generic;

namespace ProjectAether.Economy
{
    public enum CommissionType
    {
        DefeatEnemies,
        TriggerReactions,
        OpenChests
    }

    [Serializable]
    public class DailyCommissionState
    {
        public string Id;
        public string Title;
        public CommissionType Type;
        public int CurrentCount;
        public int TargetCount;
        public int ShardReward;
        public int GoldReward;
        public bool Claimed;

        public bool IsComplete => CurrentCount >= TargetCount;
        public bool CanClaim => IsComplete && !Claimed;
    }

    /// <summary>
    /// Pure C# Daily Commission tracker matching docs/GDD.md F2P Faucet (60 Shards/day + completion bonus).
    /// </summary>
    public class DailyCommissionSystem
    {
        public readonly List<DailyCommissionState> Commissions = new();
        public bool BonusClaimed { get; private set; }

        public DailyCommissionSystem()
        {
            Commissions.Add(new DailyCommissionState
            {
                Id = "daily_defeat_enemies",
                Title = "Defeat 5 Enemies",
                Type = CommissionType.DefeatEnemies,
                TargetCount = 5,
                ShardReward = 20,
                GoldReward = 2500
            });
            Commissions.Add(new DailyCommissionState
            {
                Id = "daily_trigger_reactions",
                Title = "Trigger 3 Elemental Reactions",
                Type = CommissionType.TriggerReactions,
                TargetCount = 3,
                ShardReward = 20,
                GoldReward = 2500
            });
            Commissions.Add(new DailyCommissionState
            {
                Id = "daily_open_chest",
                Title = "Open 1 Treasure Chest",
                Type = CommissionType.OpenChests,
                TargetCount = 1,
                ShardReward = 20,
                GoldReward = 2500
            });
        }

        public void RecordProgress(CommissionType type, int amount = 1)
        {
            if (amount <= 0) return;
            for (int i = 0; i < Commissions.Count; i++)
            {
                var c = Commissions[i];
                if (c.Type == type && !c.IsComplete)
                {
                    c.CurrentCount = Math.Min(c.TargetCount, c.CurrentCount + amount);
                }
            }
        }

        public bool TryClaimAllReady(out int totalGold, out int totalShards, out int totalXpBooks)
        {
            totalGold = 0;
            totalShards = 0;
            totalXpBooks = 0;
            bool claimedAny = false;

            for (int i = 0; i < Commissions.Count; i++)
            {
                var c = Commissions[i];
                if (c.CanClaim)
                {
                    c.Claimed = true;
                    totalGold += c.GoldReward;
                    totalShards += c.ShardReward;
                    claimedAny = true;
                }
            }

            if (!BonusClaimed && AllCommissionsClaimed())
            {
                BonusClaimed = true;
                totalGold += 5000;
                totalShards += 60;
                totalXpBooks += 5;
                claimedAny = true;
            }

            return claimedAny;
        }

        public bool AllCommissionsClaimed()
        {
            for (int i = 0; i < Commissions.Count; i++)
                if (!Commissions[i].Claimed) return false;
            return true;
        }
    }
}
