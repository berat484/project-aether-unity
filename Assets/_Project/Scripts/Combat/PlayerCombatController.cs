using ProjectAether.Character;
using ProjectAether.Elements;
using ProjectAether.UI;
using ProjectAether.VFX;
using UnityEngine;

namespace ProjectAether.Combat
{
    /// <summary>
    /// Connects CrossPlatformInputReader combat triggers (Normal, Skill, Burst, Party Swap)
    /// to PartyManager and ElementalCombatResolver for the core Genshin-style combat loop.
    /// </summary>
    public class PlayerCombatController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private CrossPlatformInputReader _input;
        [SerializeField] private PartyManager _party;
        [SerializeField] private ElementalCombatResolver _combatResolver;
        [SerializeField] private FloatingDamageSpawner _damageSpawner;
        [SerializeField] private ElementalVfxSpawner _vfxSpawner;
        [SerializeField] private LayerMask _enemyLayerMask;

        [Header("Attack Shapes & Multipliers [PLACEHOLDER]")]
        [SerializeField] private float _normalAttackRange = 2.8f;
        [SerializeField] private float _skillRadius = 4.2f;
        [SerializeField] private float _burstRadius = 6.5f;
        [SerializeField] private float _normalDamageRatio = 1.0f;
        [SerializeField] private float _skillDamageRatio = 2.2f;
        [SerializeField] private float _burstDamageRatio = 4.0f;
        [SerializeField] private float _normalAttackInterval = 0.35f;
        [SerializeField] private float _skillEnergyGenerated = 20f;

        private readonly Collider[] _hitBuffer = new Collider[16];
        private float _lastNormalAttackTime = -10f;

        private void OnEnable()
        {
            if (_input == null) return;
            _input.OnAttackPressed += HandleNormalAttack;
            _input.OnSkillPressed += HandleElementalSkill;
            _input.OnBurstPressed += HandleElementalBurst;
            _input.OnPartySlotPressed += HandlePartySwap;
        }

        private void OnDisable()
        {
            if (_input == null) return;
            _input.OnAttackPressed -= HandleNormalAttack;
            _input.OnSkillPressed -= HandleElementalSkill;
            _input.OnBurstPressed -= HandleElementalBurst;
            _input.OnPartySlotPressed -= HandlePartySwap;
        }

        private void HandlePartySwap(int slotIndex) => _party?.TrySwapToSlot(slotIndex);

        private void HandleNormalAttack()
        {
            if (Time.time - _lastNormalAttackTime < _normalAttackInterval) return;
            var member = _party?.ActiveMember;
            if (member == null || !member.IsAlive) return;

            _lastNormalAttackTime = Time.time;
            Vector3 hitCenter = transform.position + transform.forward * (_normalAttackRange * 0.6f);
            ElementType hitElement = member.Data.Weapon == WeaponClass.Catalyst
                ? member.Data.Element
                : ElementType.None;

            ExecuteHitSphere(hitCenter, _normalAttackRange * 0.6f, member, _normalDamageRatio, hitElement, bypassIcd: false);
        }

        private void HandleElementalSkill()
        {
            var member = _party?.ActiveMember;
            if (member == null || !member.IsAlive || member.SkillCooldownRemaining > 0f) return;

            member.SkillCooldownRemaining = member.Data.SkillCooldownSeconds;
            Vector3 center = transform.position + transform.forward * 1.5f;
            int hits = ExecuteHitSphere(center, _skillRadius, member, _skillDamageRatio, member.Data.Element, bypassIcd: true);

            if (hits > 0) _party.DistributeEnergy(_skillEnergyGenerated);
        }

        private void HandleElementalBurst()
        {
            var member = _party?.ActiveMember;
            if (member == null || !member.IsAlive) return;
            if (member.BurstCooldownRemaining > 0f || member.CurrentEnergy < member.Data.BurstEnergyCost) return;

            member.CurrentEnergy = 0f;
            member.BurstCooldownRemaining = member.Data.BurstCooldownSeconds;
            ExecuteHitSphere(transform.position, _burstRadius, member, _burstDamageRatio, member.Data.Element, bypassIcd: true);
        }

        private int ExecuteHitSphere(
            Vector3 center,
            float radius,
            PartyMemberState attacker,
            float damageRatio,
            ElementType element,
            bool bypassIcd)
        {
            int count = Physics.OverlapSphereNonAlloc(center, radius, _hitBuffer, _enemyLayerMask);
            int damagedCount = 0;

            for (int i = 0; i < count; i++)
            {
                if (!_hitBuffer[i].TryGetComponent(out IDamageable damageable) || !damageable.IsAlive)
                    continue;

                float rawDamage = attacker.Data.BaseAttack * damageRatio;
                float totalDamage = rawDamage;

                if (_combatResolver != null && _hitBuffer[i].TryGetComponent(out ElementalAuraComponent aura))
                {
                    int sourceId = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(attacker.Data);
                    var req = new ElementalHitRequest(
                        sourceId,
                        element,
                        rawDamage,
                        attacker.Data.ElementalMastery,
                        gaugeStrength: bypassIcd ? 1.5f : 1.0f,
                        bypassIcd: bypassIcd);

                    var result = _combatResolver.ResolveHit(aura, req);
                    totalDamage = result.FinalHitDamage + result.BonusReactionDamage;
                }

                damageable.ApplyDamage(totalDamage, transform.position);
                if (_damageSpawner != null)
                {
                    Color c = ElementalVfxSpawner.GetElementColor(element);
                    _damageSpawner.SpawnNumber(_hitBuffer[i].transform.position, $"{totalDamage:F0}", c, isLarge: bypassIcd);
                }
                if (_vfxSpawner != null && element != ElementType.None)
                {
                    _vfxSpawner.SpawnBurst(_hitBuffer[i].transform.position, ElementalVfxSpawner.GetElementColor(element), bypassIcd ? 1.15f : 0.7f);
                }
                damagedCount++;
            }

            return damagedCount;
        }
    }
}
