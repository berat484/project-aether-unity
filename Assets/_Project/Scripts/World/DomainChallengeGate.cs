using System.Collections.Generic;
using ProjectAether.Combat;
using ProjectAether.Elements;
using ProjectAether.Progression;
using ProjectAether.UI;
using ProjectAether.VFX;
using UnityEngine;

namespace ProjectAether.World
{
    /// <summary>
    /// Repeatable Domain challenge gate (e.g., Sunken Temple Domain).
    /// Approaching and pressing [F] (or entering the trigger ring) spawns a timed 2-wave
    /// elemental combat trial that awards Gold, Aether Shards, and XP Books on clear.
    /// </summary>
    public class DomainChallengeGate : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private PlayerInventoryManager _inventory;
        [SerializeField] private ElementalVfxSpawner _vfxSpawner;
        [SerializeField] private FloatingDamageSpawner _floatingText;
        [SerializeField] private Material _enemyMaterial;
        [SerializeField] private GameObject _enemyVisualPrefab;

        [Header("Challenge Config [PLACEHOLDER]")]
        [SerializeField] private float _triggerRadius = 4.5f;
        [SerializeField] private float _spawnRingRadius = 7.5f;
        [SerializeField] private float _cooldownSeconds = 20f;
        [SerializeField] private int _rewardGold = 8000;
        [SerializeField] private int _rewardShards = 120;
        [SerializeField] private int _rewardXpBooks = 8;

        public static event System.Action OnAnyDomainCleared;

        private readonly List<HealthComponent> _activeEnemies = new();
        private bool _challengeRunning;
        private int _currentWave;
        private float _nextAvailableTime;

        private void Update()
        {
            if (_playerTransform == null) return;

            if (_challengeRunning)
            {
                CheckWaveProgress();
                return;
            }

            if (Time.time < _nextAvailableTime) return;

            float dist = Vector3.Distance(transform.position, _playerTransform.position);
            bool interactPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.fKey.wasPressedThisFrame) interactPressed = true;
            if (UnityEngine.InputSystem.Gamepad.current != null && UnityEngine.InputSystem.Gamepad.current.buttonNorth.wasPressedThisFrame) interactPressed = true;
#else
            if (Input.GetKeyDown(KeyCode.F)) interactPressed = true;
#endif
            if (dist <= _triggerRadius && (interactPressed || dist <= 2.2f))
            {
                StartChallenge();
            }
        }

        public void StartChallenge()
        {
            if (_challengeRunning) return;
            _challengeRunning = true;
            _currentWave = 1;
            SpawnWave(enemyCount: 3, hpPerEnemy: 650f, ElementType.Hydro);
            Announce("DOMAIN TRIAL: WAVE 1/2!", new Color(0.45f, 0.85f, 1f));
        }

        private void CheckWaveProgress()
        {
            for (int i = _activeEnemies.Count - 1; i >= 0; i--)
            {
                if (_activeEnemies[i] == null || !_activeEnemies[i].IsAlive)
                    _activeEnemies.RemoveAt(i);
            }

            if (_activeEnemies.Count > 0) return;

            if (_currentWave == 1)
            {
                _currentWave = 2;
                SpawnWave(enemyCount: 4, hpPerEnemy: 850f, ElementType.Electro);
                Announce("DOMAIN TRIAL: FINAL WAVE 2/2!", new Color(0.82f, 0.45f, 1f));
            }
            else
            {
                CompleteChallenge();
            }
        }

        private void SpawnWave(int enemyCount, float hpPerEnemy, ElementType startingAura)
        {
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int playerLayer = LayerMask.NameToLayer("Player");

            for (int i = 0; i < enemyCount; i++)
            {
                float angle = (i / (float)enemyCount) * Mathf.PI * 2f;
                Vector3 pos = transform.position + new Vector3(Mathf.Cos(angle) * _spawnRingRadius, 0f, Mathf.Sin(angle) * _spawnRingRadius);

                GameObject go;
                if (_enemyVisualPrefab != null)
                {
                    go = new GameObject($"DomainEnemy_W{_currentWave}_{i + 1}");
                    go.transform.position = pos;
                    var col = go.AddComponent<CapsuleCollider>();
                    col.center = new Vector3(0f, 1.0f, 0f);
                    col.height = 2.0f;
                    col.radius = 0.55f;
                    var vis = Instantiate(_enemyVisualPrefab, go.transform);
                    vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    go.name = $"DomainEnemy_W{_currentWave}_{i + 1}";
                    go.transform.position = pos + Vector3.up;
                    if (_enemyMaterial != null) go.GetComponent<Renderer>().sharedMaterial = _enemyMaterial;
                }

                if (enemyLayer >= 0) go.layer = enemyLayer;

                var hp = go.AddComponent<HealthComponent>();
                hp.ResetHealth(hpPerEnemy);
                var aura = go.AddComponent<ElementalAuraComponent>();
                aura.ApplyAura(startingAura, 1.5f);

                var ai = go.AddComponent<BasicEnemyAI>();
                if (playerLayer >= 0) ai.SetPlayerLayerMask(1 << playerLayer);
                _activeEnemies.Add(hp);

                if (_vfxSpawner != null)
                    _vfxSpawner.SpawnBurst(pos + Vector3.up, ElementalVfxSpawner.GetElementColor(startingAura), 1.3f);
            }
        }

        private async void CompleteChallenge()
        {
            _challengeRunning = false;
            _nextAvailableTime = Time.time + _cooldownSeconds;
            Announce($"DOMAIN CLEARED! +{_rewardShards} SHARDS +{_rewardGold}G", new Color(1f, 0.88f, 0.28f));

            if (_vfxSpawner != null)
                _vfxSpawner.SpawnBurst(transform.position + Vector3.up * 2f, new Color(1f, 0.88f, 0.28f), 2.5f);

            OnAnyDomainCleared?.Invoke();

            if (_inventory != null)
                await _inventory.GrantExplorationRewardAsync(_rewardGold, _rewardShards, _rewardXpBooks);
        }

        private void Announce(string message, Color color)
        {
            if (_floatingText != null)
                _floatingText.SpawnNumber(transform.position + Vector3.up * 2.5f, message, color, true);
            Debug.Log($"[Domain] {message}");
        }
    }
}
