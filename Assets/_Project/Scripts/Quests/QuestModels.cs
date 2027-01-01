using System;
using System.Collections.Generic;
using System.Text;

namespace ProjectAether.Quests
{
    public enum QuestObjectiveType
    {
        TalkToNpc,
        DefeatEnemies,
        TriggerReactions,
        OpenChests,
        ClearDomain,
        DefeatBoss
    }

    [Serializable]
    public class QuestStepState
    {
        public string Description;
        public QuestObjectiveType Type;
        public string TargetNpcId;
        public int CurrentCount;
        public int TargetCount;

        public bool IsComplete => CurrentCount >= TargetCount;
    }

    [Serializable]
    public class QuestRecord
    {
        public string QuestId;
        public string Title;
        public bool IsMainQuest;
        public List<QuestStepState> Steps = new();
        public int CurrentStepIndex;
        public int GoldReward;
        public int ShardReward;
        public int XpBookReward;
        public bool RewardClaimed;

        public bool IsComplete => Steps != null && CurrentStepIndex >= Steps.Count;
    }

    /// <summary>
    /// Pure C# quest journal state machine with zero engine dependencies
    /// so it compiles and can be verified directly via dotnet.
    /// </summary>
    public class QuestJournalEngine
    {
        public readonly List<QuestRecord> Quests = new();

        public QuestJournalEngine()
        {
            Quests.Add(new QuestRecord
            {
                QuestId = "mq_echoes_of_windhaven",
                Title = "Echoes of Windhaven",
                IsMainQuest = true,
                GoldReward = 15000,
                ShardReward = 320,
                XpBookReward = 10,
                Steps = new List<QuestStepState>
                {
                    new QuestStepState
                    {
                        Description = "Speak with Elder Lyris at the Pier",
                        Type = QuestObjectiveType.TalkToNpc,
                        TargetNpcId = "npc_elder_lyris",
                        TargetCount = 1
                    },
                    new QuestStepState
                    {
                        Description = "Trigger 2 Elemental Reactions",
                        Type = QuestObjectiveType.TriggerReactions,
                        TargetCount = 2
                    },
                    new QuestStepState
                    {
                        Description = "Report to Archivist Orin at the Statue",
                        Type = QuestObjectiveType.TalkToNpc,
                        TargetNpcId = "npc_archivist_orin",
                        TargetCount = 1
                    },
                    new QuestStepState
                    {
                        Description = "Defeat the Pyro Guardian at North Watchtower",
                        Type = QuestObjectiveType.DefeatBoss,
                        TargetCount = 1
                    }
                }
            });

            Quests.Add(new QuestRecord
            {
                QuestId = "sq_temple_trial",
                Title = "Trial of the Sunken Temple",
                IsMainQuest = false,
                GoldReward = 8000,
                ShardReward = 160,
                XpBookReward = 6,
                Steps = new List<QuestStepState>
                {
                    new QuestStepState
                    {
                        Description = "Speak with Scholar Mira at the Temple",
                        Type = QuestObjectiveType.TalkToNpc,
                        TargetNpcId = "npc_scholar_mira",
                        TargetCount = 1
                    },
                    new QuestStepState
                    {
                        Description = "Clear the Sunken Temple Domain",
                        Type = QuestObjectiveType.ClearDomain,
                        TargetCount = 1
                    }
                }
            });

            Quests.Add(new QuestRecord
            {
                QuestId = "sq_waterfall_chests",
                Title = "Treasures of Windhaven",
                IsMainQuest = false,
                GoldReward = 6000,
                ShardReward = 120,
                XpBookReward = 4,
                Steps = new List<QuestStepState>
                {
                    new QuestStepState
                    {
                        Description = "Speak with Captain Vael on the North Road",
                        Type = QuestObjectiveType.TalkToNpc,
                        TargetNpcId = "npc_captain_vael",
                        TargetCount = 1
                    },
                    new QuestStepState
                    {
                        Description = "Open 2 Treasure Chests",
                        Type = QuestObjectiveType.OpenChests,
                        TargetCount = 2
                    }
                }
            });

            Quests.Add(new QuestRecord
            {
                QuestId = "sq_waterfall_resonance",
                Title = "Crystal Waterfall Resonance",
                IsMainQuest = false,
                GoldReward = 7000,
                ShardReward = 140,
                XpBookReward = 5,
                Steps = new List<QuestStepState>
                {
                    new QuestStepState
                    {
                        Description = "Speak with Scholar Mira at the Temple",
                        Type = QuestObjectiveType.TalkToNpc,
                        TargetNpcId = "npc_scholar_mira",
                        TargetCount = 1
                    },
                    new QuestStepState
                    {
                        Description = "Trigger 3 Elemental Reactions near the waterfall",
                        Type = QuestObjectiveType.TriggerReactions,
                        TargetCount = 3
                    }
                }
            });

            Quests.Add(new QuestRecord
            {
                QuestId = "sq_watchtower_guardian",
                Title = "Guardian of the Watchtower",
                IsMainQuest = false,
                GoldReward = 10000,
                ShardReward = 200,
                XpBookReward = 8,
                Steps = new List<QuestStepState>
                {
                    new QuestStepState
                    {
                        Description = "Report to Captain Vael on the North Road",
                        Type = QuestObjectiveType.TalkToNpc,
                        TargetNpcId = "npc_captain_vael",
                        TargetCount = 1
                    },
                    new QuestStepState
                    {
                        Description = "Defeat the Pyro Guardian at North Watchtower",
                        Type = QuestObjectiveType.DefeatBoss,
                        TargetCount = 1
                    }
                }
            });
        }

        public bool RecordNpcTalk(string npcId)
        {
            if (string.IsNullOrEmpty(npcId)) return false;

            bool progressed = false;
            for (int i = 0; i < Quests.Count; i++)
            {
                QuestRecord quest = Quests[i];
                if (quest == null || quest.IsComplete || quest.Steps == null) continue;

                QuestStepState step = quest.Steps[quest.CurrentStepIndex];
                if (step == null || step.Type != QuestObjectiveType.TalkToNpc) continue;
                if (!string.Equals(step.TargetNpcId, npcId, StringComparison.Ordinal)) continue;

                step.CurrentCount = Math.Min(step.TargetCount, step.CurrentCount + 1);
                if (step.IsComplete)
                {
                    quest.CurrentStepIndex++;
                }

                progressed = true;
            }

            return progressed;
        }

        public bool RecordObjective(QuestObjectiveType type, int amount = 1)
        {
            if (type == QuestObjectiveType.TalkToNpc || amount <= 0) return false;

            bool progressed = false;
            for (int i = 0; i < Quests.Count; i++)
            {
                QuestRecord quest = Quests[i];
                if (quest == null || quest.IsComplete || quest.Steps == null) continue;

                QuestStepState step = quest.Steps[quest.CurrentStepIndex];
                if (step == null || step.Type != type) continue;

                step.CurrentCount = Math.Min(step.TargetCount, step.CurrentCount + amount);
                if (step.IsComplete)
                {
                    quest.CurrentStepIndex++;
                }

                progressed = true;
            }

            return progressed;
        }

        public bool TryClaimCompletedRewards(out int gold, out int shards, out int xpBooks)
        {
            gold = 0;
            shards = 0;
            xpBooks = 0;
            bool claimedAny = false;

            for (int i = 0; i < Quests.Count; i++)
            {
                QuestRecord quest = Quests[i];
                if (quest == null || !quest.IsComplete || quest.RewardClaimed) continue;

                quest.RewardClaimed = true;
                gold += quest.GoldReward;
                shards += quest.ShardReward;
                xpBooks += quest.XpBookReward;
                claimedAny = true;
            }

            return claimedAny;
        }

        public QuestRecord GetTrackedQuest()
        {
            for (int i = 0; i < Quests.Count; i++)
            {
                QuestRecord quest = Quests[i];
                if (quest != null && quest.IsMainQuest && !quest.IsComplete)
                    return quest;
            }

            for (int i = 0; i < Quests.Count; i++)
            {
                QuestRecord quest = Quests[i];
                if (quest != null && !quest.IsMainQuest && !quest.IsComplete)
                    return quest;
            }

            return null;
        }

        public string BuildTrackerSummary()
        {
            var sb = new StringBuilder();

            for (int pass = 0; pass < 2; pass++)
            {
                bool wantMain = pass == 0;
                for (int i = 0; i < Quests.Count; i++)
                {
                    QuestRecord quest = Quests[i];
                    if (quest == null || quest.IsComplete || quest.IsMainQuest != wantMain) continue;

                    QuestStepState step = quest.Steps[quest.CurrentStepIndex];
                    if (sb.Length > 0) sb.Append('\n');
                    string tag = quest.IsMainQuest ? "[MAIN]" : "[SIDE]";
                    sb.Append(tag).Append(' ').Append(quest.Title).Append('\n');
                    sb.Append("  - ").Append(step.Description);
                    sb.Append(" (").Append(step.CurrentCount).Append('/').Append(step.TargetCount).Append(')');
                }
            }

            return sb.Length > 0 ? sb.ToString() : "All Windhaven Quests Completed!";
        }
    }
}
