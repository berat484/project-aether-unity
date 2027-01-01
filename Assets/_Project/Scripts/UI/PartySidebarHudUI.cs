using ProjectAether.Character;
using ProjectAether.Elements;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAether.UI
{
    /// <summary>
    /// Right-center 4-slot Genshin-style party sidebar HUD.
    /// Displays portraits, names, active slot highlight, live HP bars, Burst energy bars
    /// (with pulsing gold tint when ready), and Skill cooldown labels with minimal GC pressure.
    /// </summary>
    public class PartySidebarHudUI : MonoBehaviour
    {
        private const int SlotCount = 4;
        private const string ReadyLabel = "E";
        private const float BurstPulseSpeed = 5.5f;

        private static readonly Color ActiveFrameGold = new(1.0f, 0.84f, 0.30f, 1.0f);
        private static readonly Color AlivePortraitTint = Color.white;
        private static readonly Color DefeatedPortraitTint = new(0.45f, 0.45f, 0.48f, 0.65f);

        private static readonly Color HpHealthyColor = new(0.28f, 0.88f, 0.42f, 1.0f);
        private static readonly Color HpMidColor = new(0.98f, 0.78f, 0.24f, 1.0f);
        private static readonly Color HpLowColor = new(0.95f, 0.30f, 0.26f, 1.0f);

        private static readonly Color DefaultBurstColor = new(0.28f, 0.78f, 1.0f, 1.0f);
        private static readonly Color BurstReadyColorLow = new(0.95f, 0.72f, 0.14f, 1.0f);
        private static readonly Color BurstReadyColorHigh = new(1.0f, 0.94f, 0.50f, 1.0f);

        private static readonly Color ReadyCooldownTextColor = new(1.0f, 0.94f, 0.68f, 1.0f);
        private static readonly Color ActiveCooldownTextColor = new(0.84f, 0.88f, 0.94f, 1.0f);

        private static readonly string[] CooldownLabelCache = BuildCooldownLabelCache();

        [SerializeField] private PartyManager _party;
        [SerializeField] private Image[] _slotPortraits = new Image[SlotCount];
        [SerializeField] private Image[] _slotHpFills = new Image[SlotCount];
        [SerializeField] private Image[] _slotBurstFills = new Image[SlotCount];
        [SerializeField] private Image[] _slotActiveFrames = new Image[SlotCount];
        [SerializeField] private Text[] _slotLabels = new Text[SlotCount];
        [SerializeField] private Text[] _slotCooldownTexts = new Text[SlotCount];

        // Cached per-slot UI state to eliminate unnecessary Text allocations and canvas dirties.
        private readonly int[] _lastCooldownTenths = { -2, -2, -2, -2 };
        private readonly int[] _lastAliveStates = { -1, -1, -1, -1 };
        private int _lastActiveIndex = -2;

        private void OnEnable()
        {
            if (_party != null)
            {
                _party.OnActiveMemberChanged += HandleActiveMemberChanged;
                _party.OnPartyCompositionChanged += HandlePartyCompositionChanged;
            }

            RefreshAll();
        }

        private void Start()
        {
            RefreshAll();
        }

        private void OnDisable()
        {
            if (_party != null)
            {
                _party.OnActiveMemberChanged -= HandleActiveMemberChanged;
                _party.OnPartyCompositionChanged -= HandlePartyCompositionChanged;
            }
        }

        private void Update()
        {
            if (_party == null) return;

            PartyMemberState[] members = _party.Members;
            if (members == null) return;

            int activeIndex = _party.ActiveIndex;
            if (activeIndex != _lastActiveIndex)
            {
                RefreshAll();
                return;
            }

            UpdateLiveBars(members);
        }

        public void OnSlotClicked(int index) => _party?.TrySwapToSlot(index);

        private void HandleActiveMemberChanged(int slotIndex, PartyMemberState member)
        {
            RefreshAll();
        }

        private void HandlePartyCompositionChanged()
        {
            RefreshAll();
        }

        private void RefreshAll()
        {
            PartyMemberState[] members = _party != null ? _party.Members : null;
            int activeIndex = _party != null ? _party.ActiveIndex : -1;
            _lastActiveIndex = activeIndex;

            for (int i = 0; i < SlotCount; i++)
            {
                PartyMemberState member = (members != null && i < members.Length) ? members[i] : null;
                _lastCooldownTenths[i] = -2;
                _lastAliveStates[i] = -1;
                RefreshSlotStatic(i, member, i == activeIndex);
            }

            if (members != null)
            {
                UpdateLiveBars(members);
            }
        }

        private void RefreshSlotStatic(int slotIndex, PartyMemberState member, bool isActive)
        {
            bool hasData = member != null && member.Data != null;

            Image portrait = GetElement(_slotPortraits, slotIndex);
            if (portrait != null)
            {
                Sprite sprite = hasData ? member.Data.PortraitIcon : null;
                portrait.sprite = sprite;
                portrait.enabled = sprite != null;
                if (hasData)
                {
                    portrait.color = member.IsAlive ? AlivePortraitTint : DefeatedPortraitTint;
                    _lastAliveStates[slotIndex] = member.IsAlive ? 1 : 0;
                }
            }

            Text label = GetElement(_slotLabels, slotIndex);
            if (label != null)
            {
                if (hasData)
                {
                    string displayName = string.IsNullOrEmpty(member.Data.DisplayName)
                        ? member.Data.CharacterId
                        : member.Data.DisplayName;
                    label.text = $"[{slotIndex + 1}] {displayName}";
                }
                else
                {
                    label.text = string.Empty;
                }
            }

            Image activeFrame = GetElement(_slotActiveFrames, slotIndex);
            if (activeFrame != null)
            {
                bool showFrame = hasData && isActive;
                activeFrame.enabled = showFrame;
                if (showFrame)
                {
                    activeFrame.color = Color.Lerp(ActiveFrameGold, GetElementColor(member.Data.Element), 0.25f);
                }
            }

            if (!hasData)
            {
                Image hpFill = GetElement(_slotHpFills, slotIndex);
                if (hpFill != null) hpFill.fillAmount = 0f;

                Image burstFill = GetElement(_slotBurstFills, slotIndex);
                if (burstFill != null)
                {
                    burstFill.fillAmount = 0f;
                    burstFill.color = DefaultBurstColor;
                }

                Text cdText = GetElement(_slotCooldownTexts, slotIndex);
                if (cdText != null)
                {
                    cdText.text = string.Empty;
                    _lastCooldownTenths[slotIndex] = -1;
                }
            }
        }

        private void UpdateLiveBars(PartyMemberState[] members)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * BurstPulseSpeed);

            for (int i = 0; i < SlotCount; i++)
            {
                PartyMemberState member = i < members.Length ? members[i] : null;
                if (member == null || member.Data == null) continue;

                int aliveState = member.IsAlive ? 1 : 0;
                if (aliveState != _lastAliveStates[i])
                {
                    _lastAliveStates[i] = aliveState;
                    Image portrait = GetElement(_slotPortraits, i);
                    if (portrait != null)
                    {
                        portrait.color = member.IsAlive ? AlivePortraitTint : DefeatedPortraitTint;
                    }
                }

                Image hpFill = GetElement(_slotHpFills, i);
                if (hpFill != null)
                {
                    float maxHp = member.Data.MaxHealth;
                    float hpRatio = maxHp > 0f ? Mathf.Clamp01(member.CurrentHp / maxHp) : 0f;
                    if (!Mathf.Approximately(hpFill.fillAmount, hpRatio))
                    {
                        hpFill.fillAmount = hpRatio;
                    }

                    Color hpColor = hpRatio > 0.55f ? HpHealthyColor : (hpRatio > 0.30f ? HpMidColor : HpLowColor);
                    if (hpFill.color != hpColor)
                    {
                        hpFill.color = hpColor;
                    }
                }

                Image burstFill = GetElement(_slotBurstFills, i);
                if (burstFill != null)
                {
                    float burstCost = member.Data.BurstEnergyCost;
                    float burstRatio = burstCost > 0f ? Mathf.Clamp01(member.CurrentEnergy / burstCost) : 0f;
                    if (!Mathf.Approximately(burstFill.fillAmount, burstRatio))
                    {
                        burstFill.fillAmount = burstRatio;
                    }

                    bool burstReady = member.IsAlive && burstCost > 0f && member.CurrentEnergy >= burstCost - 0.001f;
                    Color burstColor = burstReady
                        ? Color.Lerp(BurstReadyColorLow, BurstReadyColorHigh, pulse)
                        : GetElementColor(member.Data.Element);
                    if (burstFill.color != burstColor)
                    {
                        burstFill.color = burstColor;
                    }
                }

                Text cdText = GetElement(_slotCooldownTexts, i);
                if (cdText != null)
                {
                    float cd = member.SkillCooldownRemaining;
                    int tenths = cd > 0f ? Mathf.Max(1, Mathf.RoundToInt(cd * 10f)) : 0;
                    if (tenths != _lastCooldownTenths[i])
                    {
                        _lastCooldownTenths[i] = tenths;
                        if (tenths == 0)
                        {
                            cdText.text = ReadyLabel;
                            cdText.color = ReadyCooldownTextColor;
                        }
                        else
                        {
                            cdText.text = tenths < CooldownLabelCache.Length
                                ? CooldownLabelCache[tenths]
                                : $"{cd:F1}s";
                            cdText.color = ActiveCooldownTextColor;
                        }
                    }
                }
            }
        }

        private static T GetElement<T>(T[] array, int index) where T : class
        {
            return (array != null && index >= 0 && index < array.Length) ? array[index] : null;
        }

        private static Color GetElementColor(ElementType element) => element switch
        {
            ElementType.Pyro => new Color(1.0f, 0.40f, 0.20f, 1.0f),
            ElementType.Hydro => new Color(0.22f, 0.68f, 1.0f, 1.0f),
            ElementType.Electro => new Color(0.75f, 0.40f, 1.0f, 1.0f),
            ElementType.Anemo => new Color(0.30f, 0.92f, 0.75f, 1.0f),
            _ => DefaultBurstColor
        };

        private static string[] BuildCooldownLabelCache()
        {
            // Index 0 maps to "E"; indices 1..300 map to "0.1s".."30.0s" to avoid GC allocations in Update().
            var cache = new string[301];
            cache[0] = ReadyLabel;
            for (int i = 1; i < cache.Length; i++)
            {
                cache[i] = $"{i * 0.1f:F1}s";
            }
            return cache;
        }
    }
}
