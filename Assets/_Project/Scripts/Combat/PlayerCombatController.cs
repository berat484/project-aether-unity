using System.Collections;
using ProjectAether.Audio;
using ProjectAether.CameraSystem;
using ProjectAether.Character;
using ProjectAether.Elements;
using ProjectAether.Progression;
using ProjectAether.UI;
using ProjectAether.VFX;
using UnityEngine;

namespace ProjectAether.Combat
{
    /// <summary>
    /// Connects CrossPlatformInputReader combat triggers (Normal 3-hit Combo, unique Character Skill,
    /// multi-pulse Elemental Burst, Party Swap) to PartyManager, CharacterSkillKitCatalog,
    /// ElementalCombatResolver, camera shake, hitstop, and procedural SFX.
    /// </summary>
    public class PlayerCombatController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private CrossPlatformInputReader _input;
        [SerializeField] private PartyManager _party;
        [SerializeField] private ElementalCombatResolver _combatResolver;
        [SerializeField] private FloatingDamageSpawner _damageSpawner;
        [SerializeField] private ElementalVfxSpawner _vfxSpawner;
        [SerializeField] private ArtifactAndCookingModalUI _statsProvider;
        [SerializeField] private LayerMask _enemyLayerMask;

        [Header("Attack Shapes & Multipliers [PLACEHOLDER]")]
        [SerializeField] private float _normalAttackRange = 2.8f;
        [SerializeField] private float _normalAttackInterval = 0.32f;
        [SerializeField] private float _comboResetWindow = 1.25f;
        [SerializeField] private float _skillEnergyGenerated = 22f;

        private readonly Collider[] _hitBuffer = new Collider[24];
        private readonly System.Random _critRng = new();
        private ThirdPersonMovementController _movement;
        private float _lastNormalAttackTime = -10f;
        private int _comboStep;
        private Coroutine _hitstopRoutine;

        private void Awake()
        {
            _movement = GetComponent<ThirdPersonMovementController>();
        }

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
            Time.timeScale = 1f;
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

            if (Time.time - _lastNormalAttackTime > _comboResetWindow)
                _comboStep = 0;

            int currentStep = _comboStep;
            _comboStep = (_comboStep + 1) % 3;
            _lastNormalAttackTime = Time.time;

            var kit = CharacterSkillKitCatalog.GetKit(member.Data.CharacterId, member.Data.Element);
            float ratio = kit.GetComboMultiplier(currentStep);
            bool isFinisher = currentStep == 2;

            ProceduralAudioManager.PlaySwing(currentStep);

            Vector3 hitCenter = transform.position + transform.forward * (_normalAttackRange * 0.6f);
            ElementType hitElement = (member.Data.Weapon == WeaponClass.Catalyst || isFinisher)
                ? member.Data.Element
                : ElementType.None;

            int hits = ExecuteHitSphere(hitCenter, _normalAttackRange * (isFinisher ? 0.78f : 0.62f), member, ratio, hitElement, bypassIcd: false);
            if (hits > 0)
            {
                ProceduralAudioManager.PlayHit(isFinisher);
                if (isFinisher) ThirdPersonOrbitCamera.TriggerShake(0.14f, 0.12f);
            }
        }

        private void HandleElementalSkill()
        {
            var member = _party?.ActiveMember;
            if (member == null || !member.IsAlive || member.SkillCooldownRemaining > 0f) return;

            var kit = CharacterSkillKitCatalog.GetKit(member.Data.CharacterId, member.Data.Element);
            member.SkillCooldownRemaining = member.Data.SkillCooldownSeconds;

            // Character-specific dash / blink movement
            if (kit.SkillDashDistance > 0.1f && _movement != null)
            {
                _movement.ApplyBlinkMove(transform.forward * kit.SkillDashDistance, 0.28f);
            }

            Vector3 center = transform.position + transform.forward * 1.6f;
            ProceduralAudioManager.PlaySkill(member.Data.Element);
            ThirdPersonOrbitCamera.TriggerShake(0.20f, 0.16f);

            if (_vfxSpawner != null)
                _vfxSpawner.SpawnBurst(center, ElementalVfxSpawner.GetElementColor(member.Data.Element), kit.SkillRadius * 0.35f);
            if (_damageSpawner != null)
                _damageSpawner.SpawnNumber(transform.position + Vector3.up * 1.6f, kit.SkillName.ToUpperInvariant(), ElementalVfxSpawner.GetElementColor(member.Data.Element), false);

            // Anemo Vortex Pull
            if (kit.PullStrength > 0f)
                ApplyVortexPull(center, kit.SkillRadius * 1.25f, kit.PullStrength);

            // Hydro Party Heal
            if (kit.PartyHealRatio > 0f)
            {
                bool hasStats = TryGetLiveStats(member, out CharacterFinalStats stats);
                float healRatio = hasStats ? kit.PartyHealRatio * (1f + stats.HealBonusPercent) : kit.PartyHealRatio;
                _party.HealPartyPercent(healRatio);
                if (_damageSpawner != null)
                    _damageSpawner.SpawnNumber(transform.position + Vector3.up * 2.1f, $"+{(int)(healRatio * 100f)}% PARTY HEAL", new Color(0.32f, 1f, 0.56f), true);
            }

            int hits = ExecuteHitSphere(center, kit.SkillRadius, member, kit.SkillMultiplier, member.Data.Element, bypassIcd: true);

            // Electro Chain Lightning bonus arcs
            if (hits > 0 && kit.ChainLightningTargets > 0)
                ExecuteChainLightning(center, kit.SkillRadius * 1.6f, member, kit.SkillMultiplier * 0.45f, kit.ChainLightningTargets);

            if (hits > 0)
            {
                ProceduralAudioManager.PlayHit(true);
                _party.DistributeEnergy(_skillEnergyGenerated);
            }
        }

        private void HandleElementalBurst()
        {
            var member = _party?.ActiveMember;
            if (member == null || !member.IsAlive) return;
            if (member.BurstCooldownRemaining > 0f || member.CurrentEnergy < member.Data.BurstEnergyCost) return;

            var kit = CharacterSkillKitCatalog.GetKit(member.Data.CharacterId, member.Data.Element);
            member.CurrentEnergy = 0f;
            member.BurstCooldownRemaining = member.Data.BurstCooldownSeconds;

            ProceduralAudioManager.PlayBurst(member.Data.Element);
            ThirdPersonOrbitCamera.TriggerShake(0.38f, 0.30f);
            TriggerHitstop(0.045f);

            if (_damageSpawner != null)
                _damageSpawner.SpawnNumber(transform.position + Vector3.up * 2.2f, $"{kit.BurstName.ToUpperInvariant()}!", ElementalVfxSpawner.GetElementColor(member.Data.Element), true);

            if (kit.PartyHealRatio > 0f)
            {
                bool hasStats = TryGetLiveStats(member, out CharacterFinalStats stats);
                float healRatio = kit.PartyHealRatio * 1.4f * (hasStats ? (1f + stats.HealBonusPercent) : 1f);
                _party.HealPartyPercent(healRatio);
            }

            StartCoroutine(ExecuteBurstPulsesRoutine(member, kit));
        }

        private IEnumerator ExecuteBurstPulsesRoutine(PartyMemberState member, CharacterSkillKit kit)
        {
            int pulses = kit.BurstPulseCount;
            float perPulseRatio = kit.BurstMultiplier / pulses;
            Color elemColor = ElementalVfxSpawner.GetElementColor(member.Data.Element);

            for (int p = 0; p < pulses; p++)
            {
                Vector3 center = transform.position;
                if (kit.PullStrength > 0f)
                    ApplyVortexPull(center, kit.BurstRadius, kit.PullStrength * 1.3f);

                if (_vfxSpawner != null)
                    _vfxSpawner.SpawnBurst(center, elemColor, kit.BurstRadius * 0.32f);

                int hits = ExecuteHitSphere(center, kit.BurstRadius, member, perPulseRatio, member.Data.Element, bypassIcd: true);
                if (hits > 0)
                {
                    ProceduralAudioManager.PlayHit(true);
                    if (kit.ChainLightningTargets > 0)
                        ExecuteChainLightning(center, kit.BurstRadius * 1.3f, member, perPulseRatio * 0.4f, kit.ChainLightningTargets);
                }

                if (p < pulses - 1)
                    yield return new WaitForSeconds(0.22f);
            }
        }

        private void ApplyVortexPull(Vector3 center, float radius, float pullStrength)
        {
            int count = Physics.OverlapSphereNonAlloc(center, radius, _hitBuffer, _enemyLayerMask);
            for (int i = 0; i < count; i++)
            {
                Transform t = _hitBuffer[i].transform;
                Vector3 toCenter = center - t.position;
                toCenter.y = 0f;
                float dist = toCenter.magnitude;
                if (dist > 1.2f)
                {
                    t.position += toCenter.normalized * Mathf.Min(dist - 1.0f, pullStrength * 0.45f);
                }
            }
        }

        private void ExecuteChainLightning(Vector3 origin, float radius, PartyMemberState attacker, float damageRatio, int maxTargets)
        {
            int count = Physics.OverlapSphereNonAlloc(origin, radius, _hitBuffer, _enemyLayerMask);
            int chained = 0;
            for (int i = 0; i < count && chained < maxTargets; i++)
            {
                if (!_hitBuffer[i].TryGetComponent(out IDamageable dmg) || !dmg.IsAlive) continue;
                float arcDmg = attacker.Data.BaseAttack * damageRatio;
                dmg.ApplyDamage(arcDmg, origin);
                if (_damageSpawner != null)
                    _damageSpawner.SpawnNumber(_hitBuffer[i].transform.position + Vector3.up * 0.5f, $"{arcDmg:F0} ZAP", ElementalVfxSpawner.GetElementColor(ElementType.Electro), false);
                if (_vfxSpawner != null)
                    _vfxSpawner.SpawnBurst(_hitBuffer[i].transform.position, ElementalVfxSpawner.GetElementColor(ElementType.Electro), 0.75f);
                chained++;
            }
        }

        private void TriggerHitstop(float seconds)
        {
            if (_hitstopRoutine != null) StopCoroutine(_hitstopRoutine);
            _hitstopRoutine = StartCoroutine(HitstopCoroutine(seconds));
        }

        private IEnumerator HitstopCoroutine(float seconds)
        {
            Time.timeScale = 0.18f;
            yield return new WaitForSecondsRealtime(seconds);
            Time.timeScale = 1f;
            _hitstopRoutine = null;
        }

        private bool TryGetLiveStats(PartyMemberState member, out CharacterFinalStats stats)
        {
            if (_statsProvider != null && member != null && member.Data != null)
            {
                stats = _statsProvider.GetActiveCharacterStats(member.Data);
                return true;
            }

            stats = default;
            return false;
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

            bool hasStats = TryGetLiveStats(attacker, out CharacterFinalStats stats);
            float baseAttack = hasStats ? stats.TotalAttack : attacker.Data.BaseAttack;
            float elementalMastery = hasStats ? stats.ElementalMastery : attacker.Data.ElementalMastery;

            for (int i = 0; i < count; i++)
            {
                if (!_hitBuffer[i].TryGetComponent(out IDamageable damageable) || !damageable.IsAlive)
                    continue;

                float rawDamage = baseAttack * damageRatio;
                if (hasStats && element != ElementType.None)
                {
                    rawDamage *= 1f + stats.ElementalDamageBonus;
                }
                float totalDamage = rawDamage;

                if (_combatResolver != null && _hitBuffer[i].TryGetComponent(out ElementalAuraComponent aura))
                {
                    int sourceId = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(attacker.Data);
                    var req = new ElementalHitRequest(
                        sourceId,
                        element,
                        rawDamage,
                        elementalMastery,
                        gaugeStrength: bypassIcd ? 1.5f : 1.0f,
                        bypassIcd: bypassIcd);

                    var result = _combatResolver.ResolveHit(aura, req);
                    totalDamage = result.FinalHitDamage + result.BonusReactionDamage;
                }

                bool isCrit = false;
                if (hasStats)
                {
                    totalDamage = ArtifactStatCalculator.RollDamageWithCrit(
                        totalDamage,
                        stats.CritRate,
                        stats.CritDamage,
                        _critRng,
                        out isCrit);
                }

                damageable.ApplyDamage(totalDamage, transform.position);
                if (_damageSpawner != null)
                {
                    Color c = isCrit
                        ? new Color(1f, 0.85f, 0.22f, 1f)
                        : ElementalVfxSpawner.GetElementColor(element);
                    string label = isCrit ? $"{totalDamage:F0}!" : $"{totalDamage:F0}";
                    _damageSpawner.SpawnNumber(_hitBuffer[i].transform.position, label, c, isLarge: isCrit || bypassIcd);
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
