using ProjectAether.Elements;
using ProjectAether.Progression;
using UnityEngine;

namespace ProjectAether.Combat
{
    /// <summary>
    /// Mechanical Boss with an Elemental Shield (absorbs 80% raw damage until broken
    /// by counter-element hits/reactions), telegraphed AoE slam, and vulnerable stagger phase.
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    [RequireComponent(typeof(ElementalAuraComponent))]
    public class ElementalShieldBossAI : MonoBehaviour, IDamageable
    {
        public static event System.Action OnBossDefeated;

        private enum BossState { Idle, Approach, TelegraphSlam, Cooldown, Staggered, Defeated }

        [Header("Dependencies")]
        [SerializeField] private PlayerInventoryManager _inventory;
        [SerializeField] private LayerMask _playerLayerMask;

        [Header("Boss Shield & Combat [PLACEHOLDER]")]
        [SerializeField] private ElementType _shieldElement = ElementType.Pyro;
        [SerializeField] private ElementType _counterElement = ElementType.Hydro;
        [SerializeField] private float _maxShield = 400f;
        [SerializeField] private float _aggroRadius = 18f;
        [SerializeField] private float _slamRadius = 5.0f;
        [SerializeField] private float _telegraphSeconds = 1.15f;
        [SerializeField] private float _staggerSeconds = 6.0f;
        [SerializeField] private float _slamDamage = 180f;

        private HealthComponent _health;
        private ElementalAuraComponent _aura;
        private Transform _target;
        private BossState _state = BossState.Idle;
        private float _shield;
        private float _timer;
        private Vector3 _baseScale;
        private GameObject _telegraphRing;
        private readonly Collider[] _buf = new Collider[8];

        public bool IsAlive => _health != null && _health.IsAlive;
        public float ShieldRatio => _maxShield > 0f ? _shield / _maxShield : 0f;
        private bool IsPhaseTwo => _health != null && _health.CurrentHealth <= _health.MaxHealth * 0.5f;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _aura = GetComponent<ElementalAuraComponent>();
            _baseScale = transform.localScale;
            _shield = _maxShield;
            _health.ResetHealth(3200f);
            BuildTelegraphRing();
        }

        private void BuildTelegraphRing()
        {
            _telegraphRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _telegraphRing.name = "Boss_AoE_TelegraphRing";
            _telegraphRing.transform.SetParent(transform, false);
            _telegraphRing.transform.localPosition = new Vector3(0f, -0.85f, 0f);
            _telegraphRing.transform.localScale = new Vector3(1f, 0.03f, 1f);
            Destroy(_telegraphRing.GetComponent<Collider>());
            var r = _telegraphRing.GetComponent<Renderer>();
            if (r != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                if (sh != null)
                {
                    var mat = new Material(sh);
                    mat.color = new Color(1f, 0.16f, 0.16f, 0.55f);
                    r.sharedMaterial = mat;
                }
            }
            _telegraphRing.SetActive(false);
        }

        private void Start() => _aura.ApplyAura(_shieldElement, 4f);

        private void Update()
        {
            if (!IsAlive || _state == BossState.Defeated) return;
            _timer -= Time.deltaTime;

            switch (_state)
            {
                case BossState.Idle:
                    if (Physics.OverlapSphereNonAlloc(transform.position, _aggroRadius, _buf, _playerLayerMask) > 0)
                    {
                        _target = _buf[0].transform;
                        _state = BossState.Approach;
                    }
                    break;
                case BossState.Approach:
                    TickApproach();
                    break;
                case BossState.TelegraphSlam:
                    float pulse = 1f + Mathf.Sin(Time.time * 18f) * 0.08f;
                    transform.localScale = _baseScale * pulse;
                    UpdateTelegraphRingVisual();
                    if (_timer <= 0f) ExecuteAoESlam();
                    break;
                case BossState.Cooldown:
                    if (_timer <= 0f) _state = BossState.Approach;
                    break;
                case BossState.Staggered:
                    if (_telegraphRing != null && _telegraphRing.activeSelf) _telegraphRing.SetActive(false);
                    if (_timer <= 0f)
                    {
                        _shield = _maxShield * 0.6f;
                        _aura.ApplyAura(_shieldElement, 3f);
                        _state = BossState.Approach;
                    }
                    break;
            }
        }

        private void UpdateTelegraphRingVisual()
        {
            if (_telegraphRing == null) return;
            if (!_telegraphRing.activeSelf) _telegraphRing.SetActive(true);
            float effectiveRadius = IsPhaseTwo ? _slamRadius * 1.3f : _slamRadius;
            float progress = 1f - Mathf.Clamp01(_timer / Mathf.Max(0.05f, _telegraphSeconds));
            float diameter = (effectiveRadius * 2f / Mathf.Max(0.1f, _baseScale.x)) * Mathf.Lerp(0.35f, 1.0f, progress);
            _telegraphRing.transform.localScale = new Vector3(diameter, 0.03f, diameter);
        }

        public void ApplyDamage(float amount, Vector3 hitSourcePosition)
        {
            if (!IsAlive || amount <= 0f) return;

            if (_shield > 0f)
            {
                bool reacted = _aura.ActiveAura != _shieldElement;
                float shieldBreak = reacted ? amount * 1.4f : amount * 0.35f;
                _shield = Mathf.Max(0f, _shield - shieldBreak);
                _health.ApplyDamage(amount * 0.2f, hitSourcePosition);

                if (_shield <= 0.01f)
                {
                    _state = BossState.Staggered;
                    _timer = _staggerSeconds;
                    transform.localScale = _baseScale;
                    if (_telegraphRing != null) _telegraphRing.SetActive(false);
                    Debug.Log("[Boss] Elemental Shield BROKEN! Vulnerable for 6s!");
                }
            }
            else
            {
                float mult = _state == BossState.Staggered ? 1.75f : 1.0f;
                _health.ApplyDamage(amount * mult, hitSourcePosition);
            }

            if (!_health.IsAlive) HandleDefeated();
        }

        private void TickApproach()
        {
            if (_target == null) { _state = BossState.Idle; return; }
            Vector3 to = _target.position - transform.position;
            to.y = 0f;
            float effectiveRadius = IsPhaseTwo ? _slamRadius * 1.3f : _slamRadius;
            if (to.sqrMagnitude <= (effectiveRadius * 0.8f) * (effectiveRadius * 0.8f))
            {
                _state = BossState.TelegraphSlam;
                _timer = IsPhaseTwo ? _telegraphSeconds * 0.8f : _telegraphSeconds;
                return;
            }
            float speed = IsPhaseTwo ? 3.2f : 2.4f;
            transform.position += to.normalized * (speed * Time.deltaTime);
        }

        private void ExecuteAoESlam()
        {
            transform.localScale = _baseScale;
            if (_telegraphRing != null) _telegraphRing.SetActive(false);
            float effectiveRadius = IsPhaseTwo ? _slamRadius * 1.3f : _slamRadius;
            float dmg = IsPhaseTwo ? _slamDamage * 1.25f : _slamDamage;
            int hits = Physics.OverlapSphereNonAlloc(transform.position, effectiveRadius, _buf, _playerLayerMask);
            for (int i = 0; i < hits; i++)
            {
                if (_buf[i].TryGetComponent(out IDamageable d)) d.ApplyDamage(dmg, transform.position);
            }
            ProjectAether.CameraSystem.ThirdPersonOrbitCamera.TriggerShake(0.32f, 0.25f);
            _state = BossState.Cooldown;
            _timer = IsPhaseTwo ? 1.7f : 2.4f;
        }

        private async void HandleDefeated()
        {
            _state = BossState.Defeated;
            if (_telegraphRing != null) _telegraphRing.SetActive(false);
            gameObject.SetActive(false);
            EnemyArchetypeAI.NotifyEnemyDefeated();
            OnBossDefeated?.Invoke();
            Debug.Log($"[Boss] Guardian Defeated! Reward: +320 Aether Shards, +15,000 Gold (Weakness: {_counterElement}).");
            if (_inventory != null)
                await _inventory.GrantExplorationRewardAsync(gold: 15000, aetherShards: 320, xpBooks: 10);
        }
    }
}
