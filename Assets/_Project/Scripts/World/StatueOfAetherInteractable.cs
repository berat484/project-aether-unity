using ProjectAether.Character;
using ProjectAether.UI;
using ProjectAether.VFX;
using UnityEngine;

namespace ProjectAether.World
{
    /// <summary>
    /// Central Sanctuary Statue of Aether: automatically heals all party members to 100% HP,
    /// restores stamina, and serves as the island's Fast-Travel anchor point.
    /// </summary>
    public class StatueOfAetherInteractable : MonoBehaviour
    {
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private PartyManager _party;
        [SerializeField] private StaminaController _stamina;
        [SerializeField] private ElementalVfxSpawner _vfxSpawner;
        [SerializeField] private FloatingDamageSpawner _floatingText;
        [SerializeField] private float _healRadius = 6.5f;
        [SerializeField] private float _healCooldown = 5f;

        private float _lastHealTime = -10f;

        private void Update()
        {
            if (_playerTransform == null || _party == null) return;
            if (Time.time - _lastHealTime < _healCooldown) return;

            if (Vector3.Distance(transform.position, _playerTransform.position) <= _healRadius)
            {
                if (_party.NeedsHealing())
                {
                    BlessPlayer();
                }
            }
        }

        public void BlessPlayer()
        {
            _lastHealTime = Time.time;
            _party?.HealAllMembers();
            _stamina?.RefillFull();

            if (_vfxSpawner != null)
                _vfxSpawner.SpawnBurst(transform.position + Vector3.up * 2f, new Color(0.32f, 0.96f, 0.80f), 2.2f);
            if (_floatingText != null && _playerTransform != null)
                _floatingText.SpawnNumber(_playerTransform.position + Vector3.up, "STATUE BLESSING: FULL HP & STAMINA", new Color(0.32f, 0.98f, 0.80f), true);
        }
    }
}
