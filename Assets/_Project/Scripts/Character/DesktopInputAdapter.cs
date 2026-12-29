using UnityEngine;

namespace ProjectAether.Character
{
    /// <summary>
    /// Simple Windows/Desktop input adapter feeding into CrossPlatformInputReader.
    /// Replace with Unity InputSystem PlayerInput callbacks once Input Actions asset is generated.
    /// </summary>
    public class DesktopInputAdapter : MonoBehaviour
    {
        [SerializeField] private CrossPlatformInputReader _input;

        private void Update()
        {
            if (_input == null) return;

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
    }
}
