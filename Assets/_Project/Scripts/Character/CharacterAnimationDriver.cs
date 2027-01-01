using UnityEngine;

namespace ProjectAether.Character
{
    /// <summary>
    /// Bridges movement, gliding, climbing, and 3-hit combat combos to the active party member's
    /// Unity Humanoid Animator using cached parameter hashes (zero per-frame GC allocations).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class CharacterAnimationDriver : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private CrossPlatformInputReader _input;
        [SerializeField] private PartyManager _party;
        [SerializeField] private ThirdPersonMovementController _movement;
        [SerializeField] private WallClimbingController _climbing;

        [Header("Tuning [PLACEHOLDER]")]
        [SerializeField] private float _maxRunSpeed = 8.8f;
        [SerializeField] private float _speedDampTime = 0.08f;
        [SerializeField] private float _comboResetSeconds = 1.25f;

        private static readonly int HashSpeed = Animator.StringToHash("Speed");
        private static readonly int HashGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int HashGliding = Animator.StringToHash("IsGliding");
        private static readonly int HashClimbing = Animator.StringToHash("IsClimbing");
        private static readonly int HashSprinting = Animator.StringToHash("IsSprinting");
        private static readonly int HashComboStep = Animator.StringToHash("ComboStep");
        private static readonly int HashAttack = Animator.StringToHash("TriggerAttack");
        private static readonly int HashSkill = Animator.StringToHash("TriggerSkill");
        private static readonly int HashBurst = Animator.StringToHash("TriggerBurst");
        private static readonly int HashJump = Animator.StringToHash("TriggerJump");
        private static readonly int HashDash = Animator.StringToHash("TriggerDash");
        private static readonly int HashHit = Animator.StringToHash("TriggerHit");
        private static readonly int HashDeath = Animator.StringToHash("TriggerDeath");

        public event System.Action OnAnimationHitWindow;
        public event System.Action OnAnimationFootstep;
        public event System.Action OnAnimationVfxCue;

        private CharacterController _controller;
        private Animator _activeAnimator;
        private ProceduralCharacterRig _activeProceduralRig;
        private int _comboStep;
        private float _comboResetAt;
        private float _footstepTimer;

        public int CurrentComboStep => _comboStep;

        private void Awake() => _controller = GetComponent<CharacterController>();

        private void OnEnable()
        {
            if (_party != null)
            {
                _party.OnActiveMemberChanged += HandleActiveMemberChanged;
                if (_party.ActiveMember != null) HandleActiveMemberChanged(0, _party.ActiveMember);
            }

            if (_input != null)
            {
                _input.OnAttackPressed += HandleAttack;
                _input.OnSkillPressed += HandleSkill;
                _input.OnBurstPressed += HandleBurst;
                _input.OnJumpPressed += HandleJump;
                _input.OnDashPressed += HandleDash;
            }
        }

        private void OnDisable()
        {
            if (_party != null) _party.OnActiveMemberChanged -= HandleActiveMemberChanged;
            if (_input != null)
            {
                _input.OnAttackPressed -= HandleAttack;
                _input.OnSkillPressed -= HandleSkill;
                _input.OnBurstPressed -= HandleBurst;
                _input.OnJumpPressed -= HandleJump;
                _input.OnDashPressed -= HandleDash;
            }
        }

        private void Update()
        {
            if (_comboStep > 0 && Time.time >= _comboResetAt)
            {
                _comboStep = 0;
                if (_activeAnimator != null) _activeAnimator.SetInteger(HashComboStep, 0);
            }

            if (_activeAnimator == null && _activeProceduralRig == null) return;

            Vector3 horizVel = _controller.velocity;
            horizVel.y = 0f;
            float speedMag = horizVel.magnitude;
            float normalizedSpeed = _maxRunSpeed > 0f ? Mathf.Clamp01(speedMag / _maxRunSpeed) : 0f;
            bool grounded = _controller.isGrounded;
            bool gliding = _movement != null && _movement.IsGliding;
            bool climbing = _climbing != null && _climbing.IsClimbing;
            bool sprinting = normalizedSpeed > 0.72f && grounded && !climbing;

            if (_activeAnimator != null)
            {
                _activeAnimator.SetFloat(HashSpeed, normalizedSpeed, _speedDampTime, Time.deltaTime);
                _activeAnimator.SetBool(HashGrounded, grounded);
                _activeAnimator.SetBool(HashGliding, gliding);
                _activeAnimator.SetBool(HashClimbing, climbing);
                _activeAnimator.SetBool(HashSprinting, sprinting);
            }

            if (_activeProceduralRig != null)
            {
                _activeProceduralRig.TickPose(normalizedSpeed, grounded, gliding, climbing, Time.deltaTime);
                // Procedural fallback footsteps while real AnimationEvent clips are not yet bound.
                if (grounded && !climbing && speedMag > 1.2f)
                {
                    _footstepTimer -= Time.deltaTime;
                    if (_footstepTimer <= 0f)
                    {
                        _footstepTimer = sprinting ? 0.28f : 0.42f;
                        OnAnimFootstep();
                    }
                }
                else
                {
                    _footstepTimer = 0.08f;
                }
            }
        }

        public void TriggerHitReaction() => _activeAnimator?.SetTrigger(HashHit);
        public void TriggerDeathAnimation() => _activeAnimator?.SetTrigger(HashDeath);

        // AnimationEvent callbacks invoked by Mixamo / VRoid / custom FBX clips.
        public void OnAnimFootstep()
        {
            Audio.ProceduralAudioManager.PlayFootstep();
            OnAnimationFootstep?.Invoke();
        }

        public void OnAnimHitWindowOpen() => OnAnimationHitWindow?.Invoke();
        public void OnAnimVfxTrigger() => OnAnimationVfxCue?.Invoke();

        private void HandleActiveMemberChanged(int _, PartyMemberState member)
        {
            _comboStep = 0;
            _activeAnimator = member?.SpawnedModel != null
                ? member.SpawnedModel.GetComponentInChildren<Animator>()
                : null;
            _activeProceduralRig = member?.SpawnedModel != null
                ? member.SpawnedModel.GetComponentInChildren<ProceduralCharacterRig>()
                : null;
        }

        private void HandleAttack()
        {
            _comboStep = (_comboStep % 3) + 1;
            _comboResetAt = Time.time + _comboResetSeconds;

            if (_activeAnimator != null)
            {
                _activeAnimator.SetInteger(HashComboStep, _comboStep);
                _activeAnimator.SetTrigger(HashAttack);
            }
            _activeProceduralRig?.TriggerAttack(_comboStep);
        }

        private void HandleSkill()
        {
            _activeAnimator?.SetTrigger(HashSkill);
            _activeProceduralRig?.TriggerSkillOrBurst(false);
        }

        private void HandleBurst()
        {
            _activeAnimator?.SetTrigger(HashBurst);
            _activeProceduralRig?.TriggerSkillOrBurst(true);
        }

        private void HandleJump()
        {
            _activeAnimator?.SetTrigger(HashJump);
            Audio.ProceduralAudioManager.PlayJump();
        }

        private void HandleDash()
        {
            _activeAnimator?.SetTrigger(HashDash);
            Audio.ProceduralAudioManager.PlayDash();
        }
    }
}
