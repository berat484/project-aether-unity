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
        [SerializeField] private ElementalCombatResolver _combatResolver;
        [SerializeField] private float _lifetimeSeconds = 0.95f;
        [SerializeField] private float _riseSpeed = 1.8f;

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

        public void SpawnNumber(Vector3 worldPos, string text, Color color, bool isLarge = false)
        {
            var go = new GameObject("FloatingDmg");
            Vector3 jitter = new(Random.Range(-0.45f, 0.45f), 2.1f, Random.Range(-0.45f, 0.45f));
            go.transform.position = worldPos + jitter;
            go.AddComponent<BillboardToCamera>();

            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.color = color;
            tm.fontSize = isLarge ? 42 : 30;
            tm.characterSize = isLarge ? 0.14f : 0.10f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = isLarge ? FontStyle.Bold : FontStyle.Normal;

            var runner = go.AddComponent<FloatingTextMotion>();
            runner.Init(_lifetimeSeconds, _riseSpeed, tm);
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

        public void Init(float lifetime, float riseSpeed, TextMesh mesh)
        {
            _lifetime = lifetime;
            _riseSpeed = riseSpeed;
            _mesh = mesh;
            _startColor = mesh.color;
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

            if (_elapsed >= _lifetime) Destroy(gameObject);
        }
    }
}
