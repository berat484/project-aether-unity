using System;
using ProjectAether.Audio;
using ProjectAether.Combat;
using ProjectAether.Elements;
using ProjectAether.Progression;
using ProjectAether.UI;
using ProjectAether.World;
using UnityEngine;

namespace ProjectAether.Quests
{
    /// <summary>
    /// Unity MonoBehaviour bridge around <see cref="QuestJournalEngine"/>.
    /// Subscribes to combat, chest, reaction, domain, and boss events and auto-claims completed quest rewards.
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private PlayerInventoryManager _inventory;
        [SerializeField] private ElementalCombatResolver _combatResolver;
        [SerializeField] private FloatingDamageSpawner _floatingText;

        private readonly QuestJournalEngine _journal = new();

        public event Action OnQuestStateChanged;

        public QuestJournalEngine Journal => _journal;

        private void OnEnable()
        {
            EnemyArchetypeAI.OnAnyEnemyDefeated += HandleEnemyDefeated;
            TreasureChestInteractable.OnAnyChestClaimed += HandleChestClaimed;
            DomainChallengeGate.OnAnyDomainCleared += HandleDomainCleared;
            ElementalShieldBossAI.OnBossDefeated += HandleBossDefeated;
            if (_combatResolver != null)
                _combatResolver.OnReactionResolved += HandleReactionResolved;
        }

        private void OnDisable()
        {
            EnemyArchetypeAI.OnAnyEnemyDefeated -= HandleEnemyDefeated;
            TreasureChestInteractable.OnAnyChestClaimed -= HandleChestClaimed;
            DomainChallengeGate.OnAnyDomainCleared -= HandleDomainCleared;
            ElementalShieldBossAI.OnBossDefeated -= HandleBossDefeated;
            if (_combatResolver != null)
                _combatResolver.OnReactionResolved -= HandleReactionResolved;
        }

        public void NotifyNpcTalked(string npcId)
        {
            _journal.RecordNpcTalk(npcId);
            OnQuestStateChanged?.Invoke();
            ClaimReadyRewardsAsync();
        }

        public async void ClaimReadyRewardsAsync()
        {
            if (!_journal.TryClaimCompletedRewards(out int gold, out int shards, out int xpBooks))
                return;

            try
            {
                ProceduralAudioManager.PlayChestUnlock();

                if (_floatingText != null)
                {
                    _floatingText.SpawnNumber(
                        transform.position + Vector3.up * 0.5f,
                        $"QUEST COMPLETE! +{shards} SHARDS +{gold}G",
                        new Color(1f, 0.88f, 0.25f),
                        isLarge: true);
                }

                if (_inventory != null)
                {
                    await _inventory.GrantExplorationRewardAsync(gold, shards, xpBooks);
                }

                if (this == null) return;
                OnQuestStateChanged?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex, this);
            }
        }

        private void AdvanceObjective(QuestObjectiveType type, int amount = 1)
        {
            if (!_journal.RecordObjective(type, amount)) return;
            OnQuestStateChanged?.Invoke();
            ClaimReadyRewardsAsync();
        }

        private void HandleEnemyDefeated() => AdvanceObjective(QuestObjectiveType.DefeatEnemies, 1);

        private void HandleChestClaimed() => AdvanceObjective(QuestObjectiveType.OpenChests, 1);

        private void HandleReactionResolved(Vector3 _, ElementalHitResult result)
        {
            if (result.TriggeredReaction == null) return;
            AdvanceObjective(QuestObjectiveType.TriggerReactions, 1);
        }

        private void HandleDomainCleared() => AdvanceObjective(QuestObjectiveType.ClearDomain, 1);

        private void HandleBossDefeated() => AdvanceObjective(QuestObjectiveType.DefeatBoss, 1);
    }
}
