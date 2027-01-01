using System;
using UnityEngine;

namespace ProjectAether.Character
{
    /// <summary>
    /// Platform-agnostic input hub (ScriptableObject).
    /// Windows Keyboard/Mouse/Gamepad adapters AND Mobile Virtual Joystick/Touch UI
    /// push into this single asset so gameplay controllers remain 100% platform-agnostic.
    /// </summary>
    [CreateAssetMenu(menuName = "Project Aether/Input/Cross-Platform Input Reader")]
    public class CrossPlatformInputReader : ScriptableObject
    {
        public Vector2 MoveInput { get; private set; }
        public Vector2 LookInput { get; private set; }
        public bool IsSprintHeld { get; private set; }

        public event Action OnJumpPressed;
        public event Action OnAttackPressed;
        public event Action OnSkillPressed;
        public event Action OnBurstPressed;
        public event Action OnDashPressed;
        public event Action<int> OnPartySlotPressed;

        // Called by Unity New Input System callbacks OR Mobile Virtual Joystick UI
        public void SetMoveInput(Vector2 move) => MoveInput = Vector2.ClampMagnitude(move, 1f);
        public void SetLookInput(Vector2 look) => LookInput = look;
        public void SetSprintHeld(bool held) => IsSprintHeld = held;

        public void TriggerJump() => OnJumpPressed?.Invoke();
        public void TriggerAttack() => OnAttackPressed?.Invoke();
        public void TriggerSkill() => OnSkillPressed?.Invoke();
        public void TriggerBurst() => OnBurstPressed?.Invoke();
        public void TriggerDash() => OnDashPressed?.Invoke();
        public void TriggerPartySlot(int slotIndex) => OnPartySlotPressed?.Invoke(slotIndex);

        public void ResetAll()
        {
            MoveInput = Vector2.zero;
            LookInput = Vector2.zero;
            IsSprintHeld = false;
        }
    }
}
