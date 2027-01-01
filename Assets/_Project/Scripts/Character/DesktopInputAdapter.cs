using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ProjectAether.Character
{
    /// <summary>
    /// Cross-platform Windows/Desktop + Gamepad (Xbox/DualSense) input adapter feeding into CrossPlatformInputReader.
    /// Uses Unity 6 New Input System (com.unity.inputsystem) when enabled, with automatic legacy fallback.
    /// </summary>
    public class DesktopInputAdapter : MonoBehaviour
    {
        [SerializeField] private CrossPlatformInputReader _input;
        [SerializeField] private float _mouseLookScale = 0.08f;
        [SerializeField] private float _gamepadLookScale = 1.6f;

        private void Update()
        {
            if (_input == null) return;

#if ENABLE_INPUT_SYSTEM
            ReadNewInputSystem();
#else
            ReadLegacyInput();
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private void ReadNewInputSystem()
        {
            Vector2 move = Vector2.zero;
            Vector2 look = Vector2.zero;
            bool sprintHeld = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                sprintHeld |= kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

                if (kb.spaceKey.wasPressedThisFrame) _input.TriggerJump();
                if (kb.eKey.wasPressedThisFrame) _input.TriggerSkill();
                if (kb.qKey.wasPressedThisFrame) _input.TriggerBurst();

                if (kb.digit1Key.wasPressedThisFrame) _input.TriggerPartySlot(0);
                if (kb.digit2Key.wasPressedThisFrame) _input.TriggerPartySlot(1);
                if (kb.digit3Key.wasPressedThisFrame) _input.TriggerPartySlot(2);
                if (kb.digit4Key.wasPressedThisFrame) _input.TriggerPartySlot(3);
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                look += mouse.delta.ReadValue() * _mouseLookScale;
                if (mouse.leftButton.wasPressedThisFrame) _input.TriggerAttack();
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 ls = pad.leftStick.ReadValue();
                if (ls.sqrMagnitude > 0.04f) move = ls;
                Vector2 rs = pad.rightStick.ReadValue();
                if (rs.sqrMagnitude > 0.04f) look += rs * _gamepadLookScale;
                sprintHeld |= pad.buttonEast.isPressed || pad.rightTrigger.ReadValue() > 0.5f;

                if (pad.buttonSouth.wasPressedThisFrame) _input.TriggerJump();
                if (pad.buttonWest.wasPressedThisFrame) _input.TriggerAttack();
                if (pad.rightShoulder.wasPressedThisFrame) _input.TriggerSkill();
                if (pad.leftShoulder.wasPressedThisFrame) _input.TriggerBurst();

                if (pad.dpad.up.wasPressedThisFrame) _input.TriggerPartySlot(0);
                if (pad.dpad.right.wasPressedThisFrame) _input.TriggerPartySlot(1);
                if (pad.dpad.down.wasPressedThisFrame) _input.TriggerPartySlot(2);
                if (pad.dpad.left.wasPressedThisFrame) _input.TriggerPartySlot(3);
            }

            _input.SetMoveInput(Vector2.ClampMagnitude(move, 1f));
            _input.SetLookInput(look);
            _input.SetSprintHeld(sprintHeld);
        }
#else
        private void ReadLegacyInput()
        {
            var move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            _input.SetMoveInput(move);
            _input.SetLookInput(new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")));
            _input.SetSprintHeld(Input.GetKey(KeyCode.LeftShift));

            if (Input.GetKeyDown(KeyCode.Space)) _input.TriggerJump();
            if (Input.GetMouseButtonDown(0)) _input.TriggerAttack();
            if (Input.GetKeyDown(KeyCode.E)) _input.TriggerSkill();
            if (Input.GetKeyDown(KeyCode.Q)) _input.TriggerBurst();

            if (Input.GetKeyDown(KeyCode.Alpha1)) _input.TriggerPartySlot(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) _input.TriggerPartySlot(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) _input.TriggerPartySlot(2);
            if (Input.GetKeyDown(KeyCode.Alpha4)) _input.TriggerPartySlot(3);
        }
#endif
    }
}
