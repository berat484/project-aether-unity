using System.Collections;
using System.Collections.Generic;
using System.Text;
using ProjectAether.Audio;
using ProjectAether.Character;
using ProjectAether.Combat;
using ProjectAether.Economy;
using ProjectAether.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAether.UI
{
    /// <summary>
    /// Full-featured in-game Wish (with animated 5★/4★/3★ meteor reveal & history),
    /// 4-Slot Party Setup, Character Level-Up, and Weapon Equip/Upgrade modal.
    /// Toggle with [G] on Windows or the top-right WISH/PARTY button on Mobile & Windows.
    /// </summary>
    public class WishAndInventoryModalUI : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] private PlayerInventoryManager _inventory;
        [SerializeField] private PartyManager _party;
        [SerializeField] private WeaponSocketBinder _weaponBinder;
        [SerializeField] private CharacterRoster _characterRoster;
        [SerializeField] private WeaponData[] _weaponCatalog;
        [SerializeField] private GachaBannerData _activeBanner;

        [Header("UI References")]
        [SerializeField] private GameObject _modalRoot;
        [SerializeField] private Text _currencyHeaderText;
        [SerializeField] private Text _rosterStatusText;
        [SerializeField] private Text _wishLogText;
        [SerializeField] private Text _partySlotsText;
        [SerializeField] private Image _wishRevealOverlay;
        [SerializeField] private Text _wishRevealBannerText;

        private readonly List<string> _wishHistory = new();
        private string _selectedCharacterId = "char_pyro_blade";
        private string _selectedWeaponUid = string.Empty;
        private int _selectedPartySlot;
        private int _activeTab; // 0 = Wish/Heroes, 1 = Party Setup, 2 = Weapons
        private Coroutine _wishRevealRoutine;

        private void OnEnable()
        {
            if (_inventory != null)
            {
                _inventory.OnAccountUpdated += RefreshView;
                _inventory.OnGachaPulled += ShowPullResults;
                if (_inventory.Account != null) RefreshView(_inventory.Account);
            }
            if (_party != null)
                _party.OnPartyCompositionChanged += HandlePartyChanged;
        }

        private void OnDisable()
        {
            if (_inventory != null)
            {
                _inventory.OnAccountUpdated -= RefreshView;
                _inventory.OnGachaPulled -= ShowPullResults;
            }
            if (_party != null)
                _party.OnPartyCompositionChanged -= HandlePartyChanged;
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            bool pressed = (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.gKey.wasPressedThisFrame)
                || (UnityEngine.InputSystem.Gamepad.current != null && UnityEngine.InputSystem.Gamepad.current.selectButton.wasPressedThisFrame);
            if (pressed) ToggleModal();
#else
            if (Input.GetKeyDown(KeyCode.G)) ToggleModal();
#endif
        }

        public void ToggleModal()
        {
            if (_modalRoot == null) return;
            bool next = !_modalRoot.activeSelf;
            _modalRoot.SetActive(next);
            if (next && _inventory?.Account != null) RefreshView(_inventory.Account);
        }

        public void OnSelectTabWish() { _activeTab = 0; RefreshCurrent(); }
        public void OnSelectTabParty() { _activeTab = 1; RefreshCurrent(); }
        public void OnSelectTabWeapons() { _activeTab = 2; RefreshCurrent(); }

        public async void OnWishOnceClicked()
        {
            if (_inventory == null || _activeBanner == null) return;
            await _inventory.RequestGachaPullAsync(_activeBanner, 1);
        }

        public async void OnWishTenClicked()
        {
            if (_inventory == null || _activeBanner == null) return;
            await _inventory.RequestGachaPullAsync(_activeBanner, 10);
        }

        public async void OnGrantTestShardsClicked()
        {
            if (_inventory == null) return;
            await _inventory.GrantExplorationRewardAsync(gold: 10000, aetherShards: 1600, xpBooks: 20);
            SetLog("+1600 Aether Shards, +10,000 Gold, +20 XP Books added!");
        }

        public void OnCycleSelectedCharacterClicked()
        {
            var chars = _inventory?.Account?.Characters;
            if (chars == null || chars.Count == 0) return;
            int idx = chars.FindIndex(c => c.CharacterId == _selectedCharacterId);
            _selectedCharacterId = chars[(idx + 1) % chars.Count].CharacterId;
            RefreshCurrent();
        }

        public void OnCyclePartySlotClicked()
        {
            _selectedPartySlot = (_selectedPartySlot + 1) % 4;
            RefreshCurrent();
        }

        public void OnEquipSelectedToActiveSlotClicked()
        {
            if (_party == null || _characterRoster == null) return;
            var data = _characterRoster.FindById(_selectedCharacterId);
            if (data == null)
            {
                SetLog($"Character asset not found: {_selectedCharacterId}");
                return;
            }
            int slot = _activeTab == 1 ? _selectedPartySlot : Mathf.Max(0, _party.ActiveIndex);
            if (_party.ReplaceSlot(slot, data, switchImmediately: true))
            {
                SetLog($"Assigned {data.DisplayName} into Party Slot P{slot + 1}!");
                RefreshCurrent();
            }
        }

        public void OnSwapSelectedSlotNextClicked()
        {
            if (_party == null) return;
            int nextSlot = (_selectedPartySlot + 1) % 4;
            if (_party.SwapSlots(_selectedPartySlot, nextSlot))
            {
                SetLog($"Swapped Party Slot P{_selectedPartySlot + 1} <-> P{nextSlot + 1}!");
                _selectedPartySlot = nextSlot;
                RefreshCurrent();
            }
        }

        public async void OnUpgradeSelectedCharacterClicked()
        {
            if (_inventory?.Account == null || _inventory.Account.Characters.Count == 0) return;
            if (_inventory.Account.Characters.Find(c => c.CharacterId == _selectedCharacterId) == null)
                _selectedCharacterId = _inventory.Account.Characters[0].CharacterId;

            bool ok = await _inventory.RequestCharacterLevelUpAsync(_selectedCharacterId);
            SetLog(ok ? $"Upgraded {_selectedCharacterId}!" : "Not enough Gold or XP Books.");
        }

        public void OnCycleSelectedWeaponClicked()
        {
            var weapons = _inventory?.Account?.Weapons;
            if (weapons == null || weapons.Count == 0) return;
            int idx = weapons.FindIndex(w => w.Uid == _selectedWeaponUid);
            _selectedWeaponUid = weapons[(idx + 1) % weapons.Count].Uid;
            RefreshCurrent();
        }

        public async void OnEquipSelectedWeaponClicked()
        {
            var acc = _inventory?.Account;
            if (acc == null || acc.Weapons.Count == 0) return;
            var wpn = EnsureSelectedWeapon(acc);
            if (wpn == null) return;

            bool ok = await _inventory.EquipWeaponAsync(_selectedCharacterId, wpn.Uid);
            if (ok)
            {
                var wpnAsset = FindWeaponAsset(wpn.WeaponId);
                if (wpnAsset != null && _weaponBinder != null && _party?.ActiveMember?.Data?.CharacterId == _selectedCharacterId)
                {
                    _weaponBinder.EquipWeaponOnActiveCharacter(wpnAsset);
                }
                SetLog($"Equipped {wpn.WeaponId} (Lv.{wpn.Level}) on {_selectedCharacterId}!");
            }
            else
            {
                SetLog("Could not equip weapon.");
            }
        }

        public async void OnUpgradeFirstWeaponClicked()
        {
            var acc = _inventory?.Account;
            if (acc == null || acc.Weapons.Count == 0) return;
            var wpn = EnsureSelectedWeapon(acc);
            if (wpn == null) return;

            bool ok = await _inventory.RequestWeaponLevelUpAsync(wpn.Uid);
            SetLog(ok ? $"Upgraded weapon {wpn.WeaponId} to Lv.{wpn.Level}!" : "Not enough Gold or Enhancement Ore.");
        }

        private void HandlePartyChanged() => RefreshCurrent();

        private void RefreshCurrent()
        {
            if (_inventory?.Account != null) RefreshView(_inventory.Account);
        }

        private void RefreshView(PlayerAccountSaveData acc)
        {
            if (acc == null) return;
            var pityRec = _activeBanner != null ? acc.BannerPities.Find(b => b.BannerId == _activeBanner.BannerId) : null;
            int pity5 = pityRec != null ? pityRec.State.PullsSinceLastFiveStar : 0;
            bool guar = pityRec != null && pityRec.State.NextFiveStarGuaranteedFeatured;

            string tabName = _activeTab == 0 ? "WISH & HEROES" : (_activeTab == 1 ? "PARTY SETUP" : "WEAPONS");
            if (_currencyHeaderText != null)
                _currencyHeaderText.text = $"[{tabName}]   Gold: {acc.Gold:N0}  |  Shards: {acc.AetherShards:N0}  |  5★ Pity: {pity5}/80 ({(guar ? "Guaranteed" : "50/50")})";

            UpdatePartySlotsSummary();

            if (_rosterStatusText != null)
            {
                if (_activeTab == 2)
                    _rosterStatusText.text = BuildWeaponsListText(acc);
                else
                    _rosterStatusText.text = BuildHeroesListText(acc);
            }
        }

        private void UpdatePartySlotsSummary()
        {
            if (_partySlotsText == null || _party?.Members == null) return;
            var sb = new StringBuilder("ACTIVE PARTY:  ");
            for (int i = 0; i < _party.Members.Length; i++)
            {
                var m = _party.Members[i];
                string marker = i == _selectedPartySlot ? "*" : "";
                string name = m?.Data != null ? m.Data.DisplayName : "Empty";
                sb.Append($"[{marker}P{i + 1}: {name}]  ");
            }
            _partySlotsText.text = sb.ToString();
        }

        private string BuildHeroesListText(PlayerAccountSaveData acc)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"OWNED HEROES ({acc.Characters.Count}) — Target Slot: P{_selectedPartySlot + 1}");
            foreach (var c in acc.Characters)
            {
                var data = _characterRoster != null ? _characterRoster.FindById(c.CharacterId) : null;
                string label = data != null ? data.DisplayName : c.CharacterId;
                string marker = c.CharacterId == _selectedCharacterId ? "▶ " : "  • ";
                var cost = CharacterProgressionCalculator.GetCharacterLevelUpCost(c.Level, c.AscensionRank);
                string nextAction = cost.RequiresAscension ? $"Asc ({cost.GoldRequired}G)" : $"LvUp ({cost.GoldRequired}G)";
                var kit = CharacterSkillKitCatalog.GetKit(c.CharacterId, data != null ? data.Element : Elements.ElementType.Pyro);
                sb.AppendLine($"{marker}{label} Lv.{c.Level} C{c.DuplicateRank} | {kit.SkillName} | {nextAction}");
            }
            return sb.ToString();
        }

        private string BuildWeaponsListText(PlayerAccountSaveData acc)
        {
            var selected = EnsureSelectedWeapon(acc);
            var sb = new StringBuilder();
            sb.AppendLine($"OWNED WEAPONS ({acc.Weapons.Count}) — Equip to: {_selectedCharacterId}");
            foreach (var w in acc.Weapons)
            {
                var asset = FindWeaponAsset(w.WeaponId);
                string title = asset != null ? asset.DisplayName : w.WeaponId;
                string marker = selected != null && w.Uid == selected.Uid ? "▶ " : "  • ";
                var holder = acc.Characters.Find(c => c.EquippedWeaponUid == w.Uid);
                string equippedTag = holder != null ? $" [On {holder.CharacterId}]" : "";
                sb.AppendLine($"{marker}{title} Lv.{w.Level} R{w.RefinementRank}{equippedTag}");
            }
            return sb.ToString();
        }

        private void ShowPullResults(GachaPullResult[] results)
        {
            if (results == null || results.Length == 0) return;
            var sb = new StringBuilder("WISH RESULTS:\n");
            string bestCharId = null;
            string bestItemName = string.Empty;
            int bestStars = 0;

            foreach (var r in results)
            {
                string stars = r.RarityStars == 5 ? "[5★ GOLD]" : (r.RarityStars == 4 ? "[4★ PURPLE]" : "[3★]");
                var data = _characterRoster != null ? _characterRoster.FindById(r.ItemId) : null;
                var wpn = FindWeaponAsset(r.ItemId);
                string name = data != null ? data.DisplayName : (wpn != null ? wpn.DisplayName : r.ItemId);
                string entry = $"{stars} {name}{(r.WasFeatured ? " (FEATURED!)" : "")}";
                sb.AppendLine("  " + entry);
                _wishHistory.Insert(0, entry);
                if (_wishHistory.Count > 25) _wishHistory.RemoveAt(_wishHistory.Count - 1);

                if (r.RarityStars > bestStars)
                {
                    bestStars = r.RarityStars;
                    bestItemName = name;
                    if (data != null) bestCharId = r.ItemId;
                }
            }

            if (bestCharId != null)
            {
                _selectedCharacterId = bestCharId;
                sb.AppendLine("\nClick 'Assign Slot' to play your new hero!");
            }

            if (_wishHistory.Count > 0)
            {
                sb.AppendLine($"\nRECENT HISTORY ({_wishHistory.Count}):");
                int showCount = Mathf.Min(4, _wishHistory.Count);
                for (int i = 0; i < showCount; i++) sb.AppendLine("  • " + _wishHistory[i]);
            }

            SetLog(sb.ToString());
            ProceduralAudioManager.PlayWish(bestStars);
            PlayWishMeteorReveal(bestStars, bestItemName);
            RefreshCurrent();
        }

        private void PlayWishMeteorReveal(int bestStars, string bestItemName)
        {
            if (_wishRevealOverlay == null) return;
            if (_wishRevealRoutine != null) StopCoroutine(_wishRevealRoutine);
            _wishRevealRoutine = StartCoroutine(WishMeteorCoroutine(bestStars, bestItemName));
        }

        private IEnumerator WishMeteorCoroutine(int stars, string itemName)
        {
            Color flashColor = stars >= 5
                ? new Color(1.0f, 0.82f, 0.20f, 0.92f)
                : (stars == 4 ? new Color(0.72f, 0.36f, 0.98f, 0.88f) : new Color(0.32f, 0.68f, 1.0f, 0.80f));

            _wishRevealOverlay.gameObject.SetActive(true);
            _wishRevealOverlay.color = flashColor;
            if (_wishRevealBannerText != null)
            {
                string starLine = stars >= 5 ? "★★★★★  LEGENDARY METEOR  ★★★★★" : (stars == 4 ? "★★★★  ELITE WISH  ★★★★" : "★★★  WISH OBTAINED  ★★★");
                _wishRevealBannerText.text = $"{starLine}\n{itemName}";
            }

            float elapsed = 0f;
            float duration = stars >= 5 ? 1.5f : 0.95f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                Color c = flashColor;
                c.a = Mathf.Lerp(flashColor.a, 0f, t * t);
                _wishRevealOverlay.color = c;
                yield return null;
            }

            _wishRevealOverlay.gameObject.SetActive(false);
            _wishRevealRoutine = null;
        }

        private WeaponInstanceRecord EnsureSelectedWeapon(PlayerAccountSaveData acc)
        {
            if (acc.Weapons == null || acc.Weapons.Count == 0) return null;
            var found = acc.Weapons.Find(w => w.Uid == _selectedWeaponUid);
            if (found != null) return found;
            _selectedWeaponUid = acc.Weapons[0].Uid;
            return acc.Weapons[0];
        }

        private WeaponData FindWeaponAsset(string weaponId)
        {
            if (_weaponCatalog == null || string.IsNullOrEmpty(weaponId)) return null;
            for (int i = 0; i < _weaponCatalog.Length; i++)
            {
                if (_weaponCatalog[i] != null && _weaponCatalog[i].WeaponId == weaponId)
                    return _weaponCatalog[i];
            }
            return null;
        }

        private void SetLog(string text)
        {
            if (_wishLogText != null) _wishLogText.text = text;
        }
    }
}
