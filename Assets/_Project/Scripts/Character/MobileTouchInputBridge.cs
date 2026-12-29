using UnityEngine;

namespace ProjectAether.Character
{
    /// <summary>
    /// Mobile HUD bridge: wire UI Button OnClick() and Virtual Joystick events
    /// directly to these methods in the Inspector.
    /// </summary>
    public class MobileTouchInputBridge : MonoBehaviour
    {
        [SerializeField] private CrossPlatformInputReader _input;

        public void OnJoystickMoved(Vector2 axis) => _input?.SetMoveInput(axis);
        public void OnTouchLookDelta(Vector2 delta) => _input?.SetLookInput(delta);
        public void OnSprintButtonDown() => _input?.SetSprintHeld(true);
        public void OnSprintButtonUp() => _input?.SetSprintHeld(false);

        public void OnJumpOrGlideClicked() => _input?.TriggerJump();
        public void OnAttackClicked() => _input?.TriggerAttack();
        public void OnSkillClicked() => _input?.TriggerSkill();
        public void OnBurstClicked() => _input?.TriggerBurst();
        public void OnPartySlotClicked(int slotIndex) => _input?.TriggerPartySlot(slotIndex);
    }
}
