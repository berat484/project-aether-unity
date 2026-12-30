using System.Text;
using ProjectAether.Character;
using ProjectAether.Economy;
using ProjectAether.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAether.UI
{
    /// <summary>
    /// Interactive in-game Wish (Gacha 1x/10x), Character/Weapon Upgrade, and live Party Equip modal.
    /// Toggle with [G] on Windows or the top-right WISH/BAG button on Mobile & Windows.
    /// </summary>
    public class WishAndInventoryModalUI : MonoBehaviour
    {
        [SerializeField] private PlayerInventoryManager _inventory;
        [SerializeField] private PartyManager _party;
        [SerializeField] private CharacterRoster _characterRoster;
        [SerializeField] private GachaBannerData _activeBanner;
        [SerializeField] private GameObject _modalRoot;
        [SerializeField] private Text _currencyHeaderText;
        [SerializeField] private Text _rosterStatusText;
        [SerializeField] private Text _wishLogText;

        private string _selectedCharacterId = "char_pyro_blade";

        private void OnEnable()
        {
            if (_inventory != null)
            {
                _inventory.OnAccountUpdated += RefreshView;
                _inventory.OnGachaPulled += ShowPullResults;
                if (_inventory.Account != null) RefreshView(_inventory.Account);
            }
        }

        private void OnDisable()
        {
            if (_inventory != null)
            {
                _inventory.OnAccountUpdated -= RefreshView;
                _inventory.OnGachaPulled -= ShowPullResults;
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.G)) ToggleModal();
        }

        public void ToggleModal()
        {
            if (_modalRoot == null) return;
            bool next = !_modalRoot.activeSelf;
            _modalRoot.SetActive(next);
            if (next && _inventory?.Account != null) RefreshView(_inventory.Account);
        }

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
            if (_wishLogText != null) _wishLogText.text = "+1600 Aether Shards, +10,000 Gold, +20 XP Books added!";
        }

        public void OnCycleSelectedCharacterClicked()
        {
            var chars = _inventory?.Account?.Characters;
            if (chars == null || chars.Count == 0) return;
            int idx = chars.FindIndex(c => c.CharacterId == _selectedCharacterId);
            _selectedCharacterId = chars[(idx + 1) % chars.Count].CharacterId;
            RefreshView(_inventory.Account);
        }

        public void OnEquipSelectedToActiveSlotClicked()
        {
            if (_party == null || _characterRoster == null) return;
            var data = _characterRoster.FindById(_selectedCharacterId);
            if (data == null)
            {
                if (_wishLogText != null) _wishLogText.text = $"Character asset not found: {_selectedCharacterId}";
                return;
            }
            int slot = Mathf.Max(0, _party.ActiveIndex);
            if (_party.ReplaceSlot(slot, data, switchImmediately: true) && _wishLogText != null)
                _wishLogText.text = $"Equipped {data.DisplayName} into Party Slot P{slot + 1}!";
        }

        public async void OnUpgradeSelectedCharacterClicked()
        {
            if (_inventory?.Account == null || _inventory.Account.Characters.Count == 0) return;
            if (_inventory.Account.Characters.Find(c => c.CharacterId == _selectedCharacterId) == null)
                _selectedCharacterId = _inventory.Account.Characters[0].CharacterId;

            bool ok = await _inventory.RequestCharacterLevelUpAsync(_selectedCharacterId);
            if (_wishLogText != null)
                _wishLogText.text = ok ? $"Upgraded {_selectedCharacterId}!" : "Not enough Gold or XP Books.";
        }

        public async void OnUpgradeFirstWeaponClicked()
        {
            if (_inventory?.Account == null || _inventory.Account.Weapons.Count == 0) return;
            var wpn = _inventory.Account.Weapons[0];
            bool ok = await _inventory.RequestWeaponLevelUpAsync(wpn.Uid);
            if (_wishLogText != null)
                _wishLogText.text = ok ? $"Upgraded weapon {wpn.WeaponId} to Lv.{wpn.Level}!" : "Not enough Gold or Ore.";
        }

        private void RefreshView(PlayerAccountSaveData acc)
        {
            if (acc == null) return;
            var pityRec = _activeBanner != null ? acc.BannerPities.Find(b => b.BannerId == _activeBanner.BannerId) : null;
            int pity5 = pityRec != null ? pityRec.State.PullsSinceLastFiveStar : 0;
            bool guar = pityRec != null && pityRec.State.NextFiveStarGuaranteedFeatured;

            if (_currencyHeaderText != null)
                _currencyHeaderText.text = $"Gold: {acc.Gold:N0}   |   Aether Shards: {acc.AetherShards:N0}   |   5★ Pity: {pity5}/80 ({(guar ? "Guaranteed" : "50/50")})";

            if (_rosterStatusText != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine($"OWNED CHARACTERS ({acc.Characters.Count}):");
                foreach (var c in acc.Characters)
                {
                    var data = _characterRoster != null ? _characterRoster.FindById(c.CharacterId) : null;
                    string label = data != null ? data.DisplayName : c.CharacterId;
                    string marker = c.CharacterId == _selectedCharacterId ? "▶ " : "  • ";
                    var cost = CharacterProgressionCalculator.GetCharacterLevelUpCost(c.Level, c.AscensionRank);
                    string nextAction = cost.RequiresAscension ? $"Asc ({cost.GoldRequired}G)" : $"LvUp ({cost.GoldRequired}G)";
                    sb.AppendLine($"{marker}{label} Lv.{c.Level} C{c.DuplicateRank} | {nextAction}");
                }
                _rosterStatusText.text = sb.ToString();
            }
        }

        private void ShowPullResults(GachaPullResult[] results)
        {
            if (_wishLogText == null || results == null) return;
            var sb = new StringBuilder("WISH RESULTS:\n");
            string bestCharId = null;
            int bestStars = 0;
            foreach (var r in results)
            {
                string stars = r.RarityStars == 5 ? "[5★ GOLD]" : (r.RarityStars == 4 ? "[4★ PURPLE]" : "[3★]");
                var data = _characterRoster != null ? _characterRoster.FindById(r.ItemId) : null;
                string name = data != null ? data.DisplayName : r.ItemId;
                sb.AppendLine($"  {stars} {name}{(r.WasFeatured ? " (FEATURED!)" : "")}");
                if (data != null && r.RarityStars > bestStars) { bestStars = r.RarityStars; bestCharId = r.ItemId; }
            }
            if (bestCharId != null)
            {
                _selectedCharacterId = bestCharId;
                sb.AppendLine("\nClick 'Equip Active' to play your new hero!");
                if (_inventory?.Account != null) RefreshView(_inventory.Account);
            }
            _wishLogText.text = sb.ToString();
        }
    }
}
