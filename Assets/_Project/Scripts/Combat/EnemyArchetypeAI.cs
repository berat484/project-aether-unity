using System;
using ProjectAether.Elements;
using ProjectAether.VFX;
using UnityEngine;

namespace ProjectAether.Combat
{
    public enum EnemyArchetype
    {
        MeleeSlime,
        ElementalMage,
        ShieldBruiser
    }

    /// <summary>
    /// Versatile enemy AI supporting 3 distinct combat archetypes:
    /// - MeleeSlime: agile hopping melee attacker
    /// - ElementalMage: ranged caster firing elemental projectiles
    /// - ShieldBruiser: armored vanguard with frontal elemental shield broken by reactions
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    [RequireComponent(typeof(ElementalAuraComponent))]
    public class EnemyArchetypeAI : MonoBehaviour, IDamageable
    {
        public static event Action OnAnyEnemyDefeated;

        private enum State { Idle, Engage, Telegraph, Cooldown, Staggered, Dead }

        [Header("Archetype")]
        [SerializeField] private EnemyArchetype _archetype = EnemyArchetype.MeleeSlime;
        [SerializeField] private ElementType _affinity = ElementType.Pyro;
        [SerializeField] private LayerMask _playerLayerMask;

        [Header("Tuning [PLACEHOLDER]")]
        [SerializeField] private float _aggroRadius = 15f;
        [SerializeField] private float _moveSpeed = 3.8f;
        [SerializeField] private float _attackRange = 2.6f;
        [SerializeField] private float _attackDamage = 85f;
        [SerializeField] private float _telegraphSeconds = 0.75f;
        [SerializeField] private float _cooldownSeconds = 1.8f;

        private HealthComponent _health;
        private ElementalAuraComponent _aura;
        private Transform _target;
        private State _state = State.Idle;
        private float _timer;
        private float _shieldHp;
        private Vector3 _baseScale;
        private readonly Collider[] _scanBuffer = new Collider[4];

        public bool IsAlive => _health != null && _health.IsAlive;

        public static void NotifyEnemyDefeated() => OnAnyEnemyDefeated?.Invoke();

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _aura = GetComponent<ElementalAuraComponent>();
            _baseScale = transform.localScale;
            ConfigureByArchetype();
        }

        private void ConfigureByArchetype()
        {
            switch (_archetype)
            {
                case EnemyArchetype.MeleeSlime:
                    _moveSpeed = 4.4f;
                    _attackRange = 2.4f;
                    _attackDamage = 75f;
                    _telegraphSeconds = 0.55f;
                    _cooldownSeconds = 1.4f;
                    break;
                case EnemyArchetype.ElementalMage:
                    _moveSpeed = 2.9f;
                    _attackRange = 11.5f;
                    _attackDamage = 95f;
                    _telegraphSeconds = 0.9f;
                    _cooldownSeconds = 2.4f;
                    break;
                case EnemyArchetype.ShieldBruiser:
                    _moveSpeed = 2.6f;
                    _attackRange = 3.1f;
                    _attackDamage = 135f;
                    _telegraphSeconds = 0.95f;
                    _cooldownSeconds = 2.2f;
                    _shieldHp = 260f;
                    break;
            }
        }

        private void Start()
        {
            if (_archetype == EnemyArchetype.ShieldBruiser && _aura != null)
                _aura.ApplyAura(_affinity, 3f);
        }

        private void Update()
        {
            if (_state == State.Dead || !IsAlive) return;
            _timer -= Time.deltaTime;

            switch (_state)
            {
                case State.Idle:
                    if (Physics.OverlapSphereNonAlloc(transform.position, _aggroRadius, _scanBuffer, _playerLayerMask) > 0)
                    {
                        _target = _scanBuffer[0].transform;
                        _state = State.Engage;
                    }
                    break;
                case State.Engage:
                    TickEngage();
                    break;
                case State.Telegraph:
                    float pulse = 1f + Mathf.Sin(Time.time * 20f) * 0.09f;
                    transform.localScale = _baseScale * pulse;
                    if (_timer <= 0f) ExecuteAttack();
                    break;
                case State.Cooldown:
                case State.Staggered:
                    transform.localScale = _baseScale;
                    if (_timer <= 0f) _state = _target != null ? State.Engage : State.Idle;
                    break;
            }
        }

        public void ApplyDamage(float amount, Vector3 hitSourcePosition)
        {
            if (!IsAlive || amount <= 0f) return;

            if (_archetype == EnemyArchetype.ShieldBruiser && _shieldHp > 0f)
            {
                bool reacted = _aura != null && _aura.ActiveAura != _affinity;
                float shieldDmg = reacted ? amount * 1.6f : amount * 0.35f;
                _shieldHp = Mathf.Max(0f, _shieldHp - shieldDmg);
                _health.ApplyDamage(amount * 0.35f, hitSourcePosition);
                if (_shieldHp <= 0.01f)
                {
                    _state = State.Staggered;
                    _timer = 2.5f;
                }
            }
            else
            {
                _health.ApplyDamage(amount, hitSourcePosition);
            }

            if (!_health.IsAlive)
            {
                _state = State.Dead;
                gameObject.SetActive(false);
                OnAnyEnemyDefeated?.Invoke();
            }
        }

        private void TickEngage()
        {
            if (_target == null) { _state = State.Idle; return; }
            Vector3 to = _target.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;

            if (dist > _aggroRadius * 2.2f)
            {
                _target = null;
                _state = State.Idle;
                return;
            }

            if (dist > 0.05f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized), 8f * Time.deltaTime);

            if (dist <= _attackRange)
            {
                _state = State.Telegraph;
                _timer = _telegraphSeconds;
                return;
            }

            transform.position += to.normalized * (_moveSpeed * Time.deltaTime);
        }

        private void ExecuteAttack()
        {
            transform.localScale = _baseScale;
            if (_target != null)
            {
                if (_archetype == EnemyArchetype.ElementalMage)
                {
                    FireElementalOrb();
                }
                else if (Vector3.Distance(transform.position, _target.position) <= _attackRange + 0.7f)
                {
                    if (_target.TryGetComponent(out IDamageable dmg))
                        dmg.ApplyDamage(_attackDamage, transform.position);
                }
            }
            _state = State.Cooldown;
            _timer = _cooldownSeconds;
        }

        private void FireElementalOrb()
        {
            Vector3 spawnPos = transform.position + Vector3.up * 1.1f + transform.forward * 0.8f;
            Vector3 dir = (_target.position + Vector3.up * 1.0f - spawnPos).normalized;

            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "MageOrb";
            orb.transform.position = spawnPos;
            orb.transform.localScale = Vector3.one * 0.42f;
            Destroy(orb.GetComponent<Collider>());

            var r = orb.GetComponent<Renderer>();
            if (r != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                if (sh != null)
                {
                    var mat = new Material(sh);
                    mat.color = ElementalVfxSpawner.GetElementColor(_affinity);
                    r.sharedMaterial = mat;
                }
            }

            var proj = orb.AddComponent<ElementalProjectile>();
            proj.Initialize(dir, 14f, _attackDamage, ElementalVfxSpawner.GetElementColor(_affinity), _playerLayerMask);
        }
    }
}
