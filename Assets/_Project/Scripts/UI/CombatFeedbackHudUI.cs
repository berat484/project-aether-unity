using ProjectAether.Character;
using ProjectAether.Elements;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAether.UI
{
    /// <summary>
    /// Lightweight grey-box combat feedback HUD showing active party member and
    /// latest triggered elemental reaction (uses built-in UI.Text for zero extra package deps).
    /// </summary>
    public class CombatFeedbackHudUI : MonoBehaviour
    {
        [SerializeField] private PartyManager _party;
        [SerializeField] private ElementalCombatResolver _combatResolver;
        [SerializeField] private Image _activePortraitImage;
        [SerializeField] private Text _activeCharacterLabel;
        [SerializeField] private Text _reactionBannerLabel;
        [SerializeField] private float _bannerDisplaySeconds = 2.0f;

        private float _bannerHideTime;

        private void OnEnable()
        {
            if (_party != null)
            {
                _party.OnActiveMemberChanged += HandleActiveMemberChanged;
                if (_party.ActiveMember != null)
                    HandleActiveMemberChanged(Mathf.Max(0, _party.ActiveIndex), _party.ActiveMember);
            }

            if (_combatResolver != null)
                _combatResolver.OnReactionResolved += HandleReactionResolved;
        }

        private void Start()
        {
            if (_party != null && _party.ActiveMember != null)
                HandleActiveMemberChanged(Mathf.Max(0, _party.ActiveIndex), _party.ActiveMember);
        }

        private void OnDisable()
        {
            if (_party != null) _party.OnActiveMemberChanged -= HandleActiveMemberChanged;
            if (_combatResolver != null) _combatResolver.OnReactionResolved -= HandleReactionResolved;
        }

        private void Update()
        {
            if (_reactionBannerLabel != null && _reactionBannerLabel.enabled && Time.time >= _bannerHideTime)
                _reactionBannerLabel.enabled = false;
        }

        private void HandleActiveMemberChanged(int slot, PartyMemberState member)
        {
            if (member?.Data == null) return;
            if (_activeCharacterLabel != null)
                _activeCharacterLabel.text = $"[{slot + 1}] {member.Data.DisplayName} ({member.Data.Element})";
            if (_activePortraitImage != null)
            {
                _activePortraitImage.sprite = member.Data.PortraitIcon;
                _activePortraitImage.enabled = member.Data.PortraitIcon != null;
            }
        }

        private void HandleReactionResolved(Vector3 worldPos, ElementalHitResult result)
        {
            if (_reactionBannerLabel == null || result.TriggeredReaction == null) return;
            float total = result.FinalHitDamage + result.BonusReactionDamage;
            _reactionBannerLabel.text = $"{result.TriggeredReaction.ReactionName.ToUpper()}!  {total:F0}";
            _reactionBannerLabel.color = result.TriggeredReaction.FloatingTextColor;
            _reactionBannerLabel.enabled = true;
            _bannerHideTime = Time.time + _bannerDisplaySeconds;
        }
    }
}
