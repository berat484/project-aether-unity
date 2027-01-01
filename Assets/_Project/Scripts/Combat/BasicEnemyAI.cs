using ProjectAether.Elements;
using UnityEngine;

namespace ProjectAether.Combat
{
    /// <summary>
    /// Grey-box melee enemy AI with clear state transitions:
    /// Idle -> Chase -> Telegraph (fair read time) -> Strike -> Cooldown, plus Stagger on heavy reactions.
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    [RequireComponent(typeof(ElementalAuraComponent))]
    public class BasicEnemyAI : MonoBehaviour
    {
        private enum State { Idle, Chase, Telegraph, Cooldown, Staggered, Dead }

        [Header("Target Detection")]
        [SerializeField] private LayerMask _playerLayerMask;
        [SerializeField] private float _aggroRadius = 12f;
        [SerializeField] private float _attackRange = 2.4f;

        [Header("Combat Tuning [PLACEHOLDER]")]
        [SerializeField] private float _moveSpeed = 3.6f;
        [SerializeField] private float _telegraphDuration = 0.7f;
        [SerializeField] private float _attackCooldown = 1.6f;
        [SerializeField] private float _attackDamage = 85f;
        [SerializeField] private float _staggerDuration = 1.1f;

        private HealthComponent _health;
        private Transform _target;
        private State _state = State.Idle;
        private float _stateTimer;

        private readonly Collider[] _scanBuffer = new Collider[4];

        private void Awake() => _health = GetComponent<HealthComponent>();

        private void OnEnable()
        {
            _health.OnDied += HandleDeath;
        }

        private void OnDisable()
        {
            _health.OnDied -= HandleDeath;
        }

        private void Update()
        {
            if (_state == State.Dead) return;

            _stateTimer -= Time.deltaTime;
            switch (_state)
            {
                case State.Idle:
                    ScanForPlayer();
                    break;
                case State.Chase:
                    TickChase();
                    break;
                case State.Telegraph:
                    if (_stateTimer <= 0f) ExecuteStrike();
                    break;
                case State.Cooldown:
                case State.Staggered:
                    if (_stateTimer <= 0f) _state = _target != null ? State.Chase : State.Idle;
                    break;
            }
        }

        /// <summary>Called by reaction VFX/combat hooks (e.g., Overloaded) to briefly interrupt attacks.</summary>
        public void ApplyStagger(float customDuration = -1f)
        {
            if (_state == State.Dead) return;
            _state = State.Staggered;
            _stateTimer = customDuration > 0f ? customDuration : _staggerDuration;
        }

        public void SetPlayerLayerMask(LayerMask mask) => _playerLayerMask = mask;

        private void ScanForPlayer()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, _aggroRadius, _scanBuffer, _playerLayerMask);
            if (count > 0)
            {
                _target = _scanBuffer[0].transform;
                _state = State.Chase;
            }
        }

        private void TickChase()
        {
            if (_target == null) { _state = State.Idle; return; }

            Vector3 toTarget = _target.position - transform.position;
            toTarget.y = 0f;
            float sqrDist = toTarget.sqrMagnitude;

            if (sqrDist > _aggroRadius * _aggroRadius * 2.25f)
            {
                _target = null;
                _state = State.Idle;
                return;
            }

            if (sqrDist <= _attackRange * _attackRange)
            {
                _state = State.Telegraph;
                _stateTimer = _telegraphDuration;
                return;
            }

            Vector3 dir = toTarget.normalized;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * Time.deltaTime);
            transform.position += dir * (_moveSpeed * Time.deltaTime);
        }

        private void ExecuteStrike()
        {
            if (_target != null && Vector3.Distance(transform.position, _target.position) <= _attackRange + 0.5f)
            {
                if (_target.TryGetComponent(out IDamageable damageable))
                    damageable.ApplyDamage(_attackDamage, transform.position);
            }

            _state = State.Cooldown;
            _stateTimer = _attackCooldown;
        }

        private void HandleDeath()
        {
            _state = State.Dead;
            gameObject.SetActive(false);
            EnemyArchetypeAI.NotifyEnemyDefeated();
        }
    }
}
