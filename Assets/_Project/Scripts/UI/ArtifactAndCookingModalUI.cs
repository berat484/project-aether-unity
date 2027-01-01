using System;
using System.Collections.Generic;
using System.Text;
using ProjectAether.Audio;
using ProjectAether.Character;
using ProjectAether.Progression;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ProjectAether.UI
{
    /// <summary>
    /// Combined Character Artifacts &amp; Campfire Cooking modal UI.
    /// Manages starter artifact equip/upgrade, pantry cooking/consumption, live food buff countdowns,
    /// and exposes final computed character stats via <see cref="GetActiveCharacterStats"/>.
    /// Toggle with [B], the top-right STATS / COOK button, or by interacting with a campfire.
    /// </summary>
    public class ArtifactAndCookingModalUI : MonoBehaviour
    {
        private const float DEFAULT_WEAPON_BASE_ATK = 48f;

        [SerializeField] private PlayerInventoryManager _inventory;
        [SerializeField] private PartyManager _party;
        [SerializeField] private GameObject _modalRoot;
        [SerializeField] private Text _statsHeaderText;
        [SerializeField] private Text _listBodyText;
        [SerializeField] private Text _buffStatusText;

        private readonly List<ArtifactRecord> _artifacts = ArtifactStatCalculator.CreateStarterArtifacts();
        private readonly Dictionary<string, int> _pantry = new();
        private readonly List<ArtifactRecord> _equippedBuffer = new(4);
        private ActiveFoodBuff _activeBuff;
        private int _activeTab; // 0 = Artifacts, 1 = Cooking
        private int _selectedIndex;
        private string _statusMessage = string.Empty;
        private bool _lastBuffActive;
        private int _lastDisplayedBuffSeconds = -1;

        private void OnEnable()
        {
            if (_inventory != null) _inventory.OnAccountUpdated += HandleAccountUpdated;
            if (_party != null) _party.OnActiveMemberChanged += HandleActiveMemberChanged;
            UpdateBuffStatusText(force: true);
            RefreshView();
        }

        private void OnDisable()
        {
            if (_inventory != null) _inventory.OnAccountUpdated -= HandleAccountUpdated;
            if (_party != null) _party.OnActiveMemberChanged -= HandleActiveMemberChanged;
        }

        private void Start()
        {
            UpdateBuffStatusText(force: true);
            RefreshView();
        }

        private void Update()
        {
            if (_activeBuff.IsActive)
            {
                _activeBuff.RemainingSeconds = Mathf.Max(0f, _activeBuff.RemainingSeconds - Time.deltaTime);
                if (_activeBuff.RemainingSeconds <= 0f)
                {
                    string expiredName = _activeBuff.FoodName;
                    _activeBuff = default;
                    _statusMessage = string.IsNullOrEmpty(expiredName)
                        ? "Food buff expired."
                        : $"{expiredName} buff expired.";
                    UpdateBuffStatusText(force: true);
                    if (_modalRoot != null && _modalRoot.activeSelf) RefreshView();
                }
                else
                {
                    UpdateBuffStatusText(force: false);
                }
            }
            else if (_lastBuffActive)
            {
                UpdateBuffStatusText(force: true);
            }

            bool togglePressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
            {
                togglePressed = true;
            }
#else
            if (Input.GetKeyDown(KeyCode.B))
            {
                togglePressed = true;
            }
#endif
            if (togglePressed)
            {
                ToggleModal();
            }
        }

        public CharacterFinalStats GetActiveCharacterStats(CharacterData data)
        {
            if (data == null) return default;

            _equippedBuffer.Clear();
            for (int i = 0; i < _artifacts.Count; i++)
            {
                var art = _artifacts[i];
                if (art != null && art.EquippedCharacterId == data.CharacterId)
                {
                    _equippedBuffer.Add(art);
                }
            }

            int charLevel = 1;
            int charAscension = 0;
            float weaponBaseAtk = DEFAULT_WEAPON_BASE_ATK;
            int weaponLevel = 1;

            var acc = _inventory != null ? _inventory.Account : null;
            if (acc != null && acc.Characters != null)
            {
                OwnedCharacterRecord charRec = acc.Characters.Find(c => c != null && c.CharacterId == data.CharacterId);
                if (charRec != null)
                {
                    charLevel = Mathf.Max(1, charRec.Level);
                    charAscension = Mathf.Max(0, charRec.AscensionRank);

                    if (!string.IsNullOrEmpty(charRec.EquippedWeaponUid) && acc.Weapons != null)
                    {
                        OwnedWeaponRecord wpnRec = acc.Weapons.Find(w => w != null && w.Uid == charRec.EquippedWeaponUid);
                        if (wpnRec != null)
                        {
                            weaponLevel = Mathf.Max(1, wpnRec.Level);
                        }
                    }
                }
            }

            float foodAtkBuff = _activeBuff.IsActive ? _activeBuff.AtkBuffPercent : 0f;
            float foodCritBuff = _activeBuff.IsActive ? _activeBuff.CritRateBuff : 0f;

            return ArtifactStatCalculator.ComputeFinalStats(
                data.MaxHealth,
                data.BaseAttack,
                data.ElementalMastery,
                charLevel,
                charAscension,
                weaponBaseAtk,
                weaponLevel,
                _equippedBuffer,
                foodAtkBuff,
                foodCritBuff);
        }

        public void ToggleModal()
        {
            if (_modalRoot == null) return;
            bool next = !_modalRoot.activeSelf;
            _modalRoot.SetActive(next);
            if (next) RefreshView();
        }

        public void OpenCookingTab()
        {
            _activeTab = 1;
            ClampSelectedIndex();
            if (_modalRoot != null) _modalRoot.SetActive(true);
            RefreshView();
        }

        public void OnSelectTabArtifacts()
        {
            _activeTab = 0;
            ClampSelectedIndex();
            RefreshView();
        }

        public void OnSelectTabCooking()
        {
            _activeTab = 1;
            ClampSelectedIndex();
            RefreshView();
        }

        public void OnNextItemClicked()
        {
            int count = GetCurrentTabItemCount();
            if (count > 0)
            {
                _selectedIndex = (_selectedIndex + 1) % count;
            }
            RefreshView();
        }

        public async void OnEquipOrCookClicked()
        {
            if (_activeTab == 0)
            {
                ToggleEquipSelectedArtifact();
                return;
            }

            var recipes = CookingCatalog.Recipes;
            if (recipes == null || recipes.Length == 0) return;
            ClampSelectedIndex();

            if (_inventory == null || _inventory.Account == null)
            {
                _statusMessage = "Account data is still loading.";
                RefreshView();
                return;
            }

            var recipe = recipes[_selectedIndex];
            long startingGold = _inventory.Account.Gold;
            long workingGold = startingGold;

            if (CookingCatalog.TryCookRecipe(recipe.Id, ref workingGold, _pantry, out var cooked))
            {
                long spent = startingGold - workingGold;
                ProceduralAudioManager.PlayChestUnlock();
                _statusMessage = $"Cooked {cooked.DisplayName}! (Owned: x{GetPantryCount(cooked.Id)})";

                if (spent > 0)
                {
                    int delta = spent > int.MaxValue ? int.MinValue : checked((int)-spent);
                    try
                    {
                        await _inventory.GrantExplorationRewardAsync(delta, 0, 0);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[Cooking] Failed to persist gold deduction: {ex.Message}");
                    }
                    if (this == null) return;
                }
            }
            else
            {
                _statusMessage = $"Need {recipe.GoldCost:N0} Gold to cook {recipe.DisplayName}.";
            }

            RefreshView();
        }

        public async void OnUpgradeOrEatClicked()
        {
            if (_activeTab == 0)
            {
                await UpgradeSelectedArtifactAsync();
                return;
            }

            var recipes = CookingCatalog.Recipes;
            if (recipes == null || recipes.Length == 0) return;
            ClampSelectedIndex();

            var recipe = recipes[_selectedIndex];
            if (CookingCatalog.TryConsumeFood(recipe.Id, _pantry, out var eaten))
            {
                ProceduralAudioManager.PlayChestUnlock();
                if (eaten.HealPercent > 0f)
                {
                    _party?.HealPartyPercent(eaten.HealPercent);
                }

                if (eaten.BuffDurationSeconds > 0f)
                {
                    _activeBuff = new ActiveFoodBuff
                    {
                        FoodName = eaten.DisplayName,
                        AtkBuffPercent = eaten.AtkBuffPercent,
                        CritRateBuff = eaten.CritRateBuff,
                        RemainingSeconds = eaten.BuffDurationSeconds
                    };
                    UpdateBuffStatusText(force: true);
                }

                _statusMessage = BuildEatMessage(eaten);
            }
            else
            {
                _statusMessage = $"No {recipe.DisplayName} in pantry — cook one first!";
            }

            RefreshView();
        }

        private void ToggleEquipSelectedArtifact()
        {
            if (_artifacts.Count == 0) return;
            ClampSelectedIndex();

            var activeData = _party != null && _party.ActiveMember != null ? _party.ActiveMember.Data : null;
            if (activeData == null)
            {
                _statusMessage = "No active party member available.";
                RefreshView();
                return;
            }

            var selected = _artifacts[_selectedIndex];
            if (selected == null) return;

            if (selected.EquippedCharacterId == activeData.CharacterId)
            {
                selected.EquippedCharacterId = string.Empty;
                _statusMessage = $"Unequipped {selected.SetId} {selected.Slot} from {activeData.DisplayName}.";
            }
            else
            {
                // Keep at most one artifact per slot on the active character.
                for (int i = 0; i < _artifacts.Count; i++)
                {
                    var other = _artifacts[i];
                    if (other != null && other != selected &&
                        other.EquippedCharacterId == activeData.CharacterId &&
                        other.Slot == selected.Slot)
                    {
                        other.EquippedCharacterId = string.Empty;
                    }
                }

                selected.EquippedCharacterId = activeData.CharacterId;
                _statusMessage = $"Equipped {selected.SetId} {selected.Slot} on {activeData.DisplayName}.";
            }

            RefreshView();
        }

        private async System.Threading.Tasks.Task UpgradeSelectedArtifactAsync()
        {
            if (_artifacts.Count == 0) return;
            ClampSelectedIndex();

            if (_inventory == null || _inventory.Account == null)
            {
                _statusMessage = "Account data is still loading.";
                RefreshView();
                return;
            }

            var selected = _artifacts[_selectedIndex];
            long startingGold = _inventory.Account.Gold;
            long workingGold = startingGold;

            if (ArtifactStatCalculator.TryUpgradeArtifact(selected, ref workingGold, out string error))
            {
                long spent = startingGold - workingGold;
                ProceduralAudioManager.PlayChestUnlock();
                _statusMessage = $"Upgraded {selected.SetId} {selected.Slot} to Lv.{selected.Level} (-{spent:N0}G)!";

                if (spent > 0)
                {
                    int delta = spent > int.MaxValue ? int.MinValue : checked((int)-spent);
                    try
                    {
                        await _inventory.GrantExplorationRewardAsync(delta, 0, 0);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[Artifacts] Failed to persist gold deduction: {ex.Message}");
                    }
                    if (this == null) return;
                }
            }
            else
            {
                _statusMessage = string.IsNullOrEmpty(error) ? "Unable to upgrade artifact." : error;
            }

            RefreshView();
        }

        private void HandleAccountUpdated(PlayerAccountSaveData _) => RefreshView();
        private void HandleActiveMemberChanged(int _, PartyMemberState __) => RefreshView();

        private void UpdateBuffStatusText(bool force)
        {
            if (_buffStatusText == null) return;

            bool isActive = _activeBuff.IsActive;
            int seconds = isActive ? Mathf.CeilToInt(_activeBuff.RemainingSeconds) : -1;

            if (!force && isActive == _lastBuffActive && seconds == _lastDisplayedBuffSeconds) return;

            _lastBuffActive = isActive;
            _lastDisplayedBuffSeconds = seconds;

            if (isActive)
            {
                var sb = new StringBuilder();
                sb.Append("BUFF: ").Append(_activeBuff.FoodName);
                if (_activeBuff.AtkBuffPercent > 0f)
                    sb.Append($" +{Mathf.RoundToInt(_activeBuff.AtkBuffPercent * 100f)}% ATK");
                if (_activeBuff.CritRateBuff > 0f)
                    sb.Append($" +{Mathf.RoundToInt(_activeBuff.CritRateBuff * 100f)}% CRIT");
                sb.Append($" ({seconds}s)");
                _buffStatusText.text = sb.ToString();
            }
            else
            {
                _buffStatusText.text = "Food Buff: None";
            }
        }

        private void RefreshView()
        {
            ClampSelectedIndex();
            var activeData = _party != null && _party.ActiveMember != null ? _party.ActiveMember.Data : null;
            long gold = _inventory != null && _inventory.Account != null ? _inventory.Account.Gold : 0L;

            if (_statsHeaderText != null)
            {
                if (activeData != null)
                {
                    var stats = GetActiveCharacterStats(activeData);
                    string tabLabel = _activeTab == 0 ? "ARTIFACTS" : "CAMPFIRE COOKING";
                    string setSummary = string.IsNullOrEmpty(stats.ActiveSetBonusesSummary) ? "None" : stats.ActiveSetBonusesSummary;
                    _statsHeaderText.text =
                        $"[{tabLabel}]  {activeData.DisplayName}  |  Gold: {gold:N0}\n" +
                        $"HP {Mathf.RoundToInt(stats.MaxHp):N0}  |  ATK {Mathf.RoundToInt(stats.TotalAttack):N0}  |  " +
                        $"CRIT {stats.CritRate * 100f:F1}% / {stats.CritDamage * 100f:F0}%  |  EM {stats.ElementalMastery:F0}  |  " +
                        $"Sets: {setSummary}";
                }
                else
                {
                    string tabLabel = _activeTab == 0 ? "ARTIFACTS" : "CAMPFIRE COOKING";
                    _statsHeaderText.text = $"[{tabLabel}]  Gold: {gold:N0}";
                }
            }

            if (_listBodyText != null)
            {
                _listBodyText.text = _activeTab == 0 ? BuildArtifactsBody(activeData) : BuildCookingBody();
            }
        }

        private string BuildArtifactsBody(CharacterData activeData)
        {
            var sb = new StringBuilder();
            sb.AppendLine("STARTER ARTIFACTS  (Equip/Unequip toggles active hero, Upgrade raises Lv):");
            sb.AppendLine();

            for (int i = 0; i < _artifacts.Count; i++)
            {
                var a = _artifacts[i];
                if (a == null) continue;
                string cursor = i == _selectedIndex ? "▶ " : "  • ";
                string equipTag = string.IsNullOrEmpty(a.EquippedCharacterId)
                    ? string.Empty
                    : (activeData != null && a.EquippedCharacterId == activeData.CharacterId
                        ? " [EQUIPPED]"
                        : $" [On {a.EquippedCharacterId}]");
                string costTag = a.Level >= ArtifactStatCalculator.MAX_ARTIFACT_LEVEL
                    ? "MAX"
                    : $"{ArtifactStatCalculator.GetUpgradeGoldCost(a.Level):N0}G";

                sb.Append($"{cursor}{a.SetId} {a.Slot} ({a.RarityStars}★) Lv.{a.Level}/{ArtifactStatCalculator.MAX_ARTIFACT_LEVEL}{equipTag}  [{costTag}] — ");
                AppendArtifactStats(sb, a);
                sb.AppendLine();
            }

            if (!string.IsNullOrEmpty(_statusMessage))
            {
                sb.AppendLine();
                sb.Append("Status: ").Append(_statusMessage);
            }
            return sb.ToString();
        }

        private static void AppendArtifactStats(StringBuilder sb, ArtifactRecord a)
        {
            bool wrote = false;
            if (a.FlatHp > 0f) { sb.Append($"+{a.FlatHp:F0} HP"); wrote = true; }
            if (a.FlatAtk > 0f) { if (wrote) sb.Append(", "); sb.Append($"+{a.FlatAtk:F0} ATK"); wrote = true; }
            if (a.AtkPercent > 0f) { if (wrote) sb.Append(", "); sb.Append($"+{a.AtkPercent * 100f:F1}% ATK"); wrote = true; }
            if (a.CritRate > 0f) { if (wrote) sb.Append(", "); sb.Append($"+{a.CritRate * 100f:F1}% CR"); wrote = true; }
            if (a.CritDamage > 0f) { if (wrote) sb.Append(", "); sb.Append($"+{a.CritDamage * 100f:F1}% CD"); wrote = true; }
            if (a.ElementalMastery > 0f) { if (wrote) sb.Append(", "); sb.Append($"+{a.ElementalMastery:F0} EM"); }
        }

        private string BuildCookingBody()
        {
            var sb = new StringBuilder();
            sb.AppendLine("CAMPFIRE RECIPES  (Cook adds to pantry; Eat heals party & activates buff):");
            sb.AppendLine();

            var recipes = CookingCatalog.Recipes;
            if (recipes != null)
            {
                for (int i = 0; i < recipes.Length; i++)
                {
                    var r = recipes[i];
                    string cursor = i == _selectedIndex ? "▶ " : "  • ";
                    int owned = GetPantryCount(r.Id);
                    sb.AppendLine($"{cursor}{r.DisplayName}  [x{owned}]  ({r.GoldCost:N0}G) — {r.Description}");
                }
            }

            if (!string.IsNullOrEmpty(_statusMessage))
            {
                sb.AppendLine();
                sb.Append("Status: ").Append(_statusMessage);
            }
            return sb.ToString();
        }

        private static string BuildEatMessage(FoodRecipe recipe)
        {
            var sb = new StringBuilder();
            sb.Append($"Used {recipe.DisplayName}:");
            if (recipe.HealPercent > 0f) sb.Append($" healed party {Mathf.RoundToInt(recipe.HealPercent * 100f)}%");
            if (recipe.AtkBuffPercent > 0f) sb.Append($" +{Mathf.RoundToInt(recipe.AtkBuffPercent * 100f)}% ATK");
            if (recipe.CritRateBuff > 0f) sb.Append($" +{Mathf.RoundToInt(recipe.CritRateBuff * 100f)}% CRIT");
            if (recipe.BuffDurationSeconds > 0f) sb.Append($" ({Mathf.RoundToInt(recipe.BuffDurationSeconds)}s)");
            return sb.ToString();
        }

        private int GetPantryCount(string recipeId)
        {
            return !string.IsNullOrEmpty(recipeId) && _pantry.TryGetValue(recipeId, out int count) ? count : 0;
        }

        private int GetCurrentTabItemCount()
        {
            if (_activeTab == 0) return _artifacts.Count;
            return CookingCatalog.Recipes != null ? CookingCatalog.Recipes.Length : 0;
        }

        private void ClampSelectedIndex()
        {
            int count = GetCurrentTabItemCount();
            _selectedIndex = count > 0 ? Mathf.Clamp(_selectedIndex, 0, count - 1) : 0;
        }
    }
}
