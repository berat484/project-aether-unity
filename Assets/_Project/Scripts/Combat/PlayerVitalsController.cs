using ProjectAether.Audio;
using ProjectAether.CameraSystem;
using ProjectAether.Character;
using ProjectAether.UI;
using UnityEngine;

namespace ProjectAether.Combat
{
    /// <summary>
    /// Bridges enemy attacks to active party HP, dodge i-frames, automatic party swap on KO,
    /// and Statue-of-Aether respawn if the entire 4-hero party falls.
    /// </summary>
    public class PlayerVitalsController : MonoBehaviour, IDamageable
    {
        [SerializeField] private PartyManager _party;
        [SerializeField] private ThirdPersonMovementController _movement;
        [SerializeField] private StaminaController _stamina;
        [SerializeField] private FloatingDamageSpawner _floatingText;
        [SerializeField] private Transform _respawnPoint;

        private Vector3 _initialSpawnPosition;
        private CharacterController _cc;

        public bool IsAlive => _party?.ActiveMember != null && _party.ActiveMember.IsAlive;

        private void Awake()
        {
            _initialSpawnPosition = transform.position;
            _cc = GetComponent<CharacterController>();
            if (_party == null) _party = GetComponent<PartyManager>();
            if (_movement == null) _movement = GetComponent<ThirdPersonMovementController>();
            if (_stamina == null) _stamina = GetComponent<StaminaController>();
            if (_floatingText == null) _floatingText = GetComponent<FloatingDamageSpawner>();
        }

        public void ApplyDamage(float amount, Vector3 hitSourcePosition)
        {
            if (amount <= 0f || _party?.ActiveMember == null) return;

            // Dodge i-frames negate incoming enemy hits!
            if (_movement != null && _movement.IsInvulnerable)
            {
                if (_floatingText != null)
                    _floatingText.SpawnNumber(transform.position + Vector3.up * 1.5f, "PERFECT DODGE!", new Color(0.35f, 0.96f, 1f), true);
                return;
            }

            var active = _party.ActiveMember;
            active.CurrentHp = Mathf.Max(0f, active.CurrentHp - amount);
            ProceduralAudioManager.PlayHit(true);
            ThirdPersonOrbitCamera.TriggerShake(0.24f, 0.18f);

            if (_floatingText != null)
                _floatingText.SpawnNumber(transform.position + Vector3.up * 1.4f, $"-{amount:F0}", new Color(1f, 0.28f, 0.28f), false);

            if (active.CurrentHp <= 0.01f)
            {
                HandleActiveHeroDefeated(active);
            }
        }

        private void HandleActiveHeroDefeated(PartyMemberState fallen)
        {
            if (_floatingText != null)
                _floatingText.SpawnNumber(transform.position + Vector3.up * 2.0f, $"{fallen.Data.DisplayName} FELL!", new Color(1f, 0.35f, 0.25f), true);

            // Auto-swap to the first alive party member
            var members = _party.Members;
            if (members != null)
            {
                for (int i = 0; i < members.Length; i++)
                {
                    if (members[i] != null && members[i].IsAlive)
                    {
                        _party.TrySwapToSlot(i);
                        return;
                    }
                }
            }

            // All 4 heroes fell -> respawn at Statue of Aether with full HP
            RespawnParty();
        }

        private void RespawnParty()
        {
            Vector3 targetPos = _respawnPoint != null ? _respawnPoint.position + new Vector3(0f, 1.2f, -4f) : _initialSpawnPosition;
            if (_cc != null) _cc.enabled = false;
            transform.position = targetPos;
            if (_cc != null) _cc.enabled = true;

            _party.HealAllMembers();
            _stamina?.RefillFull();
            _party.TrySwapToSlot(0);

            if (_floatingText != null)
                _floatingText.SpawnNumber(transform.position + Vector3.up * 2.2f, "PARTY REVIVED AT SANCTUARY!", new Color(0.32f, 0.98f, 0.80f), true);
        }
    }
}
