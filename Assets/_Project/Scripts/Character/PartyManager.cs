using System;
using UnityEngine;

namespace ProjectAether.Character
{
    [Serializable]
    public class PartyMemberState
    {
        public CharacterData Data;
        public float CurrentHp;
        public float CurrentEnergy;
        public float SkillCooldownRemaining;
        public float BurstCooldownRemaining;
        public GameObject SpawnedModel;

        public bool IsAlive => CurrentHp > 0f;
    }

    /// <summary>
    /// Manages a 4-character Genshin-style quick-swap party.
    /// Shares energy across active and off-field members and enforces swap cooldown.
    /// </summary>
    public class PartyManager : MonoBehaviour
    {
        [SerializeField] private CharacterData[] _startingRoster = new CharacterData[4];
        [SerializeField] private Transform _modelAnchor;
        [SerializeField] private float _swapCooldownSeconds = 1.0f;
        [SerializeField] private float _offFieldEnergyShareRatio = 0.6f;

        private PartyMemberState[] _members;
        private int _activeIndex = -1;
        private float _lastSwapTime = -10f;

        public int ActiveIndex => _activeIndex;
        public PartyMemberState[] Members => _members;

        public PartyMemberState ActiveMember =>
            (_members != null && _activeIndex >= 0 && _activeIndex < _members.Length)
                ? _members[_activeIndex]
                : null;

        public event Action<int, PartyMemberState> OnActiveMemberChanged;
        public event Action OnPartyCompositionChanged;

        public bool NeedsHealing()
        {
            if (_members == null) return false;
            for (int i = 0; i < _members.Length; i++)
            {
                if (_members[i]?.Data != null && _members[i].CurrentHp < _members[i].Data.MaxHealth - 0.5f)
                    return true;
            }
            return false;
        }

        public void HealAllMembers() => HealPartyPercent(1f);

        public void HealPartyPercent(float ratio)
        {
            if (_members == null || ratio <= 0f) return;
            for (int i = 0; i < _members.Length; i++)
            {
                var m = _members[i];
                if (m?.Data == null) continue;
                m.CurrentHp = Mathf.Min(m.Data.MaxHealth, m.CurrentHp + m.Data.MaxHealth * ratio);
            }
        }

        public bool SwapSlots(int slotA, int slotB)
        {
            if (_members == null || slotA < 0 || slotB < 0 || slotA >= _members.Length || slotB >= _members.Length || slotA == slotB)
                return false;

            var tmp = _members[slotA];
            _members[slotA] = _members[slotB];
            _members[slotB] = tmp;

            if (_activeIndex == slotA) _activeIndex = slotB;
            else if (_activeIndex == slotB) _activeIndex = slotA;

            OnPartyCompositionChanged?.Invoke();
            if (ActiveMember != null) OnActiveMemberChanged?.Invoke(_activeIndex, ActiveMember);
            return true;
        }

        private void Awake() => InitializeParty();

        private void Update()
        {
            if (_members == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < _members.Length; i++)
            {
                if (_members[i] == null) continue;
                _members[i].SkillCooldownRemaining = Mathf.Max(0f, _members[i].SkillCooldownRemaining - dt);
                _members[i].BurstCooldownRemaining = Mathf.Max(0f, _members[i].BurstCooldownRemaining - dt);
            }
        }

        public bool TrySwapToSlot(int slotIndex)
        {
            if (_members == null || slotIndex < 0 || slotIndex >= _members.Length) return false;
            if (slotIndex == _activeIndex) return false;
            if (Time.time - _lastSwapTime < _swapCooldownSeconds) return false;

            var target = _members[slotIndex];
            if (target == null || !target.IsAlive) return false;

            if (ActiveMember?.SpawnedModel != null)
                ActiveMember.SpawnedModel.SetActive(false);

            _activeIndex = slotIndex;
            _lastSwapTime = Time.time;

            if (target.SpawnedModel != null)
                target.SpawnedModel.SetActive(true);

            OnActiveMemberChanged?.Invoke(_activeIndex, target);
            return true;
        }

        /// <summary>
        /// Replaces a party slot at runtime (e.g., equipping a newly pulled 5★ character from Wish/Bag).
        /// </summary>
        public bool ReplaceSlot(int slotIndex, CharacterData newData, bool switchImmediately = true)
        {
            if (_members == null || newData == null || slotIndex < 0 || slotIndex >= _members.Length) return false;

            if (_members[slotIndex]?.SpawnedModel != null)
                Destroy(_members[slotIndex].SpawnedModel);

            Transform parent = _modelAnchor != null ? _modelAnchor : transform;
            GameObject model = newData.CharacterPrefab != null ? Instantiate(newData.CharacterPrefab, parent) : null;
            if (model != null) model.SetActive(false);

            var state = new PartyMemberState { Data = newData, CurrentHp = newData.MaxHealth, CurrentEnergy = 0f, SpawnedModel = model };
            _members[slotIndex] = state;
            OnPartyCompositionChanged?.Invoke();

            if (switchImmediately || slotIndex == _activeIndex)
            {
                if (ActiveMember != null && ActiveMember != state && ActiveMember.SpawnedModel != null)
                    ActiveMember.SpawnedModel.SetActive(false);
                _activeIndex = slotIndex;
                _lastSwapTime = Time.time;
                if (state.SpawnedModel != null) state.SpawnedModel.SetActive(true);
                OnActiveMemberChanged?.Invoke(_activeIndex, state);
            }
            return true;
        }

        /// <summary>
        /// Distributes elemental energy particles: active character gets 100%,
        /// off-field members receive _offFieldEnergyShareRatio.
        /// </summary>
        public void DistributeEnergy(float baseEnergy)
        {
            if (_members == null || baseEnergy <= 0f) return;
            for (int i = 0; i < _members.Length; i++)
            {
                var m = _members[i];
                if (m == null || !m.IsAlive) continue;
                float mult = (i == _activeIndex) ? 1f : _offFieldEnergyShareRatio;
                m.CurrentEnergy = Mathf.Min(m.Data.BurstEnergyCost, m.CurrentEnergy + baseEnergy * mult);
            }
        }

        private void InitializeParty()
        {
            int count = Mathf.Min(4, _startingRoster.Length);
            _members = new PartyMemberState[count];
            Transform parent = _modelAnchor != null ? _modelAnchor : transform;

            for (int i = 0; i < count; i++)
            {
                var data = _startingRoster[i];
                if (data == null) continue;

                GameObject model = data.CharacterPrefab != null
                    ? Instantiate(data.CharacterPrefab, parent)
                    : null;
                if (model != null) model.SetActive(false);

                _members[i] = new PartyMemberState
                {
                    Data = data,
                    CurrentHp = data.MaxHealth,
                    CurrentEnergy = 0f,
                    SpawnedModel = model
                };
            }

            TrySwapToSlot(0);
        }
    }
}
