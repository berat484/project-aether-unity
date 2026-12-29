using System.Text;
using ProjectAether.Economy;
using ProjectAether.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAether.UI
{
    /// <summary>
    /// Interactive in-game Wish (Gacha 1x/10x) & Character/Weapon Upgrade modal.
    /// Toggle with [G] on Windows or the top-right WISH/BAG button on Mobile & Windows.
    /// </summary>
    public class WishAndInventoryModalUI : MonoBehaviour
    {
        [SerializeField] private PlayerInventoryManager _inventory;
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
            {
                _currencyHeaderText.text =
                    $"Gold: {acc.Gold:N0}   |   Aether Shards: {acc.AetherShards:N0}   |   5* Pity: {pity5}/80 ({(guar ? "Guaranteed" : "50/50")})";
            }

            if (_rosterStatusText != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine($"CHARACTERS ({acc.Characters.Count}):");
                foreach (var c in acc.Characters)
                {
                    var cost = CharacterProgressionCalculator.GetCharacterLevelUpCost(c.Level, c.AscensionRank);
                    string nextAction = cost.RequiresAscension ? $"Ascend ({cost.GoldRequired}G)" : $"LvUp ({cost.GoldRequired}G, {cost.XpBooksRequired} XP)";
                    sb.AppendLine($"  • {c.CharacterId} — Lv.{c.Level} (Asc {c.AscensionRank}, C{c.DuplicateRank}) | Next: {nextAction}");
                }
                sb.AppendLine($"WEAPONS ({acc.Weapons.Count}):");
                int shown = Mathf.Min(3, acc.Weapons.Count);
                for (int i = 0; i < shown; i++)
                    sb.AppendLine($"  • {acc.Weapons[i].WeaponId} — Lv.{acc.Weapons[i].Level}");

                _rosterStatusText.text = sb.ToString();
            }
        }

        private void ShowPullResults(GachaPullResult[] results)
        {
            if (_wishLogText == null || results == null) return;
            var sb = new StringBuilder("WISH RESULTS:\n");
            foreach (var r in results)
            {
                string stars = r.RarityStars == 5 ? "[5★ GOLD]" : (r.RarityStars == 4 ? "[4★ PURPLE]" : "[3★]");
                sb.AppendLine($"  {stars} {r.ItemId}{(r.WasFeatured ? " (FEATURED!)" : "")}");
            }
            _wishLogText.text = sb.ToString();
        }
    }
}
