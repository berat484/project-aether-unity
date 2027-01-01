using System.Collections.Generic;
using System.Text;
using ProjectAether.Audio;
using ProjectAether.Character;
using ProjectAether.Combat;
using ProjectAether.Economy;
using ProjectAether.Elements;
using ProjectAether.Progression;
using ProjectAether.World;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ProjectAether.UI
{
    /// <summary>
    /// In-game Daily Commissions, Direct-Purchase Cosmetic Glider Shop, and FPS/Audio/Quality Settings modal.
    /// Toggle with [Esc] or the top-right DAILY / MENU button.
    /// </summary>
    public class DailyAndSettingsModalUI : MonoBehaviour
    {
        [SerializeField] private PlayerInventoryManager _inventory;
        [SerializeField] private PartyManager _party;
        [SerializeField] private ElementalCombatResolver _combatResolver;
        [SerializeField] private GameObject _modalRoot;
        [SerializeField] private Text _dailyText;
        [SerializeField] private Text _cosmeticAndSettingsText;

        private readonly DailyCommissionSystem _dailies = new();
        private readonly HashSet<string> _unlockedGliders = new();
        private int _selectedGliderIndex;
        private string _equippedGliderId = string.Empty;
        private int _fpsStep = 1; // 0=30, 1=60, 2=120
        private int _volumeStep = 2; // 0=0%, 1=50%, 2=100%

        private void OnEnable()
        {
            EnemyArchetypeAI.OnAnyEnemyDefeated += HandleEnemyDefeated;
            TreasureChestInteractable.OnAnyChestClaimed += HandleChestClaimed;
            if (_combatResolver != null) _combatResolver.OnReactionResolved += HandleReactionResolved;
            HydrateUnlockedGliders();
            RefreshView();
        }

        private void Start()
        {
            HydrateUnlockedGliders();
            RefreshView();
        }

        private void OnDisable()
        {
            EnemyArchetypeAI.OnAnyEnemyDefeated -= HandleEnemyDefeated;
            TreasureChestInteractable.OnAnyChestClaimed -= HandleChestClaimed;
            if (_combatResolver != null) _combatResolver.OnReactionResolved -= HandleReactionResolved;
        }

        private void Update()
        {
            bool togglePressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) togglePressed = true;
#else
            if (Input.GetKeyDown(KeyCode.Escape)) togglePressed = true;
#endif
            if (togglePressed) ToggleModal();
        }

        public void ToggleModal()
        {
            if (_modalRoot == null) return;
            _modalRoot.SetActive(!_modalRoot.activeSelf);
            if (_modalRoot.activeSelf)
            {
                HydrateUnlockedGliders();
                RefreshView();
            }
        }

        public async void OnClaimDailiesClicked()
        {
            if (_dailies.TryClaimAllReady(out int gold, out int shards, out int xp))
            {
                ProceduralAudioManager.PlayChestUnlock();
                if (_inventory != null)
                    await _inventory.GrantExplorationRewardAsync(gold, shards, xp);
            }
            RefreshView();
        }

        public void OnNextGliderClicked()
        {
            _selectedGliderIndex = (_selectedGliderIndex + 1) % CosmeticShopCatalog.Gliders.Length;
            RefreshView();
        }

        public async void OnBuyOrEquipGliderClicked()
        {
            if (_inventory?.Account == null) return;
            HydrateUnlockedGliders();
            var glider = CosmeticShopCatalog.Gliders[_selectedGliderIndex];
            long gold = _inventory.Account.Gold;

            if (CosmeticShopCatalog.TryPurchaseOrEquip(glider.Id, ref gold, _unlockedGliders, out var item, out bool purchased))
            {
                if (purchased)
                {
                    // Revert optimistic local unlock until PurchaseCosmeticAsync succeeds and persists.
                    _unlockedGliders.Remove(item.Id);
                    bool ok = await _inventory.PurchaseCosmeticAsync(item.Id, item.GoldCost);
                    if (this == null) return;
                    if (!ok)
                    {
                        RefreshView();
                        return;
                    }
                    _unlockedGliders.Add(item.Id);
                    ProceduralAudioManager.PlayChestUnlock();
                }
                _equippedGliderId = item.Id;
                ApplyGliderColorToParty(new Color(item.R, item.G, item.B, 1f));
            }
            RefreshView();
        }

        private void HydrateUnlockedGliders()
        {
            var unlocked = _inventory?.Account?.UnlockedCosmeticIds;
            if (unlocked == null) return;
            for (int i = 0; i < unlocked.Count; i++)
            {
                string id = unlocked[i];
                if (!string.IsNullOrEmpty(id))
                    _unlockedGliders.Add(id);
            }
        }

        public void OnCycleFpsClicked()
        {
            _fpsStep = (_fpsStep + 1) % 3;
            Application.targetFrameRate = _fpsStep == 0 ? 30 : (_fpsStep == 1 ? 60 : 120);
            RefreshView();
        }

        public void OnCycleAudioVolumeClicked()
        {
            _volumeStep = (_volumeStep + 1) % 3;
            AudioListener.volume = _volumeStep == 0 ? 0f : (_volumeStep == 1 ? 0.5f : 1f);
            RefreshView();
        }

        public void OnCycleQualityClicked()
        {
            int count = Mathf.Max(1, QualitySettings.names.Length);
            int next = (QualitySettings.GetQualityLevel() + 1) % count;
            QualitySettings.SetQualityLevel(next, true);
            RefreshView();
        }

        private void HandleEnemyDefeated() { _dailies.RecordProgress(CommissionType.DefeatEnemies); RefreshView(); }
        private void HandleChestClaimed() { _dailies.RecordProgress(CommissionType.OpenChests); RefreshView(); }
        private void HandleReactionResolved(Vector3 _, ElementalHitResult res)
        {
            if (res.TriggeredReaction != null) { _dailies.RecordProgress(CommissionType.TriggerReactions); RefreshView(); }
        }

        private void ApplyGliderColorToParty(Color wingColor)
        {
            if (_party?.Members == null) return;
            foreach (var m in _party.Members)
            {
                if (m?.SpawnedModel == null) continue;
                var rig = m.SpawnedModel.GetComponentInChildren<ProceduralCharacterRig>();
                if (rig?.GliderWings == null) continue;
                foreach (var rend in rig.GliderWings.GetComponentsInChildren<Renderer>(true))
                {
                    if (rend != null) rend.material.SetColor("_BaseColor", wingColor);
                }
            }
        }

        private void RefreshView()
        {
            if (_dailyText != null)
            {
                var sb = new StringBuilder("DAILY COMMISSIONS (+60 Shards + Bonus):\n\n");
                foreach (var c in _dailies.Commissions)
                {
                    string status = c.Claimed ? "[CLAIMED]" : (c.IsComplete ? "[READY!]" : $"[{c.CurrentCount}/{c.TargetCount}]");
                    sb.AppendLine($"• {c.Title}  {status}  (+{c.ShardReward} Shards)");
                }
                sb.AppendLine($"\nCompletion Bonus: {(_dailies.BonusClaimed ? "[CLAIMED]" : "Complete all 3 (+60 Shards, +5 XP)")}");
                _dailyText.text = sb.ToString();
            }

            if (_cosmeticAndSettingsText != null)
            {
                var g = CosmeticShopCatalog.Gliders[_selectedGliderIndex];
                bool owned = _unlockedGliders.Contains(g.Id);
                string ownTag = _equippedGliderId == g.Id ? "[EQUIPPED]" : (owned ? "[OWNED]" : $"{g.GoldCost:N0} Gold");
                int fps = _fpsStep == 0 ? 30 : (_fpsStep == 1 ? 60 : 120);
                int vol = _volumeStep == 0 ? 0 : (_volumeStep == 1 ? 50 : 100);
                string qual = QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "Default";

                _cosmeticAndSettingsText.text =
                    $"COSMETIC GLIDER SHOP (Zero-Gacha):\n" +
                    $"▶ {g.DisplayName} — {ownTag}\n\n" +
                    $"SETTINGS:\n" +
                    $"• Target FPS: {fps}\n" +
                    $"• Master Audio: {vol}%\n" +
                    $"• Graphics Quality: {qual}";
            }
        }
    }
}
