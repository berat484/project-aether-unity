using ProjectAether.Elements;
using UnityEngine;

namespace ProjectAether.UI
{
    /// <summary>
    /// Spawns lightweight world-space floating damage numbers and elemental reaction callouts
    /// without requiring external font/TMP packages.
    /// </summary>
    public class FloatingDamageSpawner : MonoBehaviour
    {
        private const int POOL_SIZE = 24;

        [SerializeField] private ElementalCombatResolver _combatResolver;
        [SerializeField] private float _lifetimeSeconds = 0.95f;
        [SerializeField] private float _riseSpeed = 1.8f;

        private readonly FloatingTextMotion[] _pool = new FloatingTextMotion[POOL_SIZE];
        private int _nextPoolIndex;

        private void OnEnable()
        {
            if (_combatResolver != null)
                _combatResolver.OnReactionResolved += HandleReaction;
        }

        private void OnDisable()
        {
            if (_combatResolver != null)
                _combatResolver.OnReactionResolved -= HandleReaction;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                if (_pool[i] != null)
                {
                    Destroy(_pool[i].gameObject);
                    _pool[i] = null;
                }
            }
        }

        public void SpawnNumber(Vector3 worldPos, string text, Color color, bool isLarge = false)
        {
            FloatingTextMotion runner = GetOrCreatePooledLabel();
            Vector3 jitter = new(Random.Range(-0.45f, 0.45f), 2.1f, Random.Range(-0.45f, 0.45f));
            runner.ResetAndShow(worldPos + jitter, text, color, isLarge, _lifetimeSeconds, _riseSpeed);
        }

        private FloatingTextMotion GetOrCreatePooledLabel()
        {
            int index = _nextPoolIndex;
            _nextPoolIndex = (_nextPoolIndex + 1) % POOL_SIZE;

            FloatingTextMotion runner = _pool[index];
            if (runner == null)
            {
                var go = new GameObject($"FloatingDmg_{index}");
                go.AddComponent<BillboardToCamera>();

                var tm = go.AddComponent<TextMesh>();
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;

                runner = go.AddComponent<FloatingTextMotion>();
                runner.BindMesh(tm);
                _pool[index] = runner;
            }

            return runner;
        }

        private void HandleReaction(Vector3 worldPos, ElementalHitResult result)
        {
            if (result.TriggeredReaction == null) return;
            float total = result.FinalHitDamage + result.BonusReactionDamage;
            string label = $"{result.TriggeredReaction.ReactionName.ToUpper()} {total:F0}!";
            SpawnNumber(worldPos + Vector3.up * 0.4f, label, result.TriggeredReaction.FloatingTextColor, isLarge: true);
        }
    }

    internal class FloatingTextMotion : MonoBehaviour
    {
        private float _lifetime;
        private float _elapsed;
        private float _riseSpeed;
        private TextMesh _mesh;
        private Color _startColor;

        public void BindMesh(TextMesh mesh)
        {
            _mesh = mesh;
        }

        public void ResetAndShow(Vector3 position, string text, Color color, bool isLarge, float lifetime, float riseSpeed)
        {
            transform.position = position;
            _lifetime = Mathf.Max(0.01f, lifetime);
            _elapsed = 0f;
            _riseSpeed = riseSpeed;
            _startColor = color;

            if (_mesh == null) _mesh = GetComponent<TextMesh>();
            if (_mesh != null)
            {
                _mesh.text = text;
                _mesh.color = color;
                _mesh.fontSize = isLarge ? 42 : 30;
                _mesh.characterSize = isLarge ? 0.14f : 0.10f;
                _mesh.anchor = TextAnchor.MiddleCenter;
                _mesh.alignment = TextAlignment.Center;
                _mesh.fontStyle = isLarge ? FontStyle.Bold : FontStyle.Normal;
            }

            gameObject.SetActive(true);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _lifetime);
            transform.position += Vector3.up * (_riseSpeed * (1f - t * 0.5f) * Time.deltaTime);

            if (_mesh != null)
            {
                Color c = _startColor;
                c.a = 1f - t;
                _mesh.color = c;
            }

            if (_elapsed >= _lifetime) gameObject.SetActive(false);
        }
    }
}
