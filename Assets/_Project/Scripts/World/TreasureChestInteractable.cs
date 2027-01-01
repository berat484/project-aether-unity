using ProjectAether.Progression;
using ProjectAether.UI;
using ProjectAether.VFX;
using UnityEngine;

namespace ProjectAether.World
{
    /// <summary>
    /// Exploration Treasure Chest: optionally locked until all linked ElementalTorches are lit.
    /// Grants real Aether Shards, Gold, and XP Books into PlayerInventoryManager when approached.
    /// </summary>
    public class TreasureChestInteractable : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private PlayerInventoryManager _inventory;
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private ElementalTorch[] _requiredTorches;
        [SerializeField] private Renderer _chestRenderer;
        [SerializeField] private ElementalVfxSpawner _vfxSpawner;
        [SerializeField] private FloatingDamageSpawner _floatingText;

        [Header("Reward [PLACEHOLDER]")]
        [SerializeField] private int _goldReward = 5000;
        [SerializeField] private int _shardReward = 160;
        [SerializeField] private int _xpBookReward = 5;
        [SerializeField] private float _interactDistance = 2.6f;

        public static event System.Action OnAnyChestClaimed;

        private bool _isUnlocked;
        private bool _isClaimed;

        private void OnEnable()
        {
            if (_requiredTorches == null || _requiredTorches.Length == 0)
            {
                SetUnlocked(true);
                return;
            }

            foreach (var t in _requiredTorches)
                if (t != null) t.OnIgnited += HandleTorchIgnited;

            SetUnlocked(false);
        }

        private void OnDisable()
        {
            if (_requiredTorches == null) return;
            foreach (var t in _requiredTorches)
                if (t != null) t.OnIgnited -= HandleTorchIgnited;
        }

        private void Update()
        {
            if (!_isUnlocked || _isClaimed || _playerTransform == null) return;
            if (Vector3.Distance(transform.position, _playerTransform.position) <= _interactDistance)
            {
                ClaimChest();
            }
        }

        private void HandleTorchIgnited(ElementalTorch _)
        {
            foreach (var t in _requiredTorches)
                if (t != null && !t.IsLit) return;

            SetUnlocked(true);
            ProjectAether.Audio.ProceduralAudioManager.PlayChestUnlock();
            if (_floatingText != null)
                _floatingText.SpawnNumber(transform.position, "CHEST UNLOCKED!", new Color(1f, 0.88f, 0.25f), true);
        }

        private void SetUnlocked(bool unlocked)
        {
            _isUnlocked = unlocked;
            if (_chestRenderer != null)
            {
                Color c = unlocked ? new Color(0.96f, 0.78f, 0.22f) : new Color(0.35f, 0.28f, 0.42f);
                _chestRenderer.material.SetColor("_BaseColor", c);
            }
        }

        private async void ClaimChest()
        {
            _isClaimed = true;
            ProjectAether.Audio.ProceduralAudioManager.PlayChestUnlock();
            if (_vfxSpawner != null) _vfxSpawner.SpawnBurst(transform.position, new Color(1f, 0.85f, 0.25f), 1.6f);
            if (_floatingText != null)
                _floatingText.SpawnNumber(transform.position, $"+{_shardReward} SHARDS  +{_goldReward}G", new Color(1f, 0.90f, 0.30f), true);

            if (_inventory != null)
                await _inventory.GrantExplorationRewardAsync(_goldReward, _shardReward, _xpBookReward);

            OnAnyChestClaimed?.Invoke();
            gameObject.SetActive(false);
        }
    }
}
