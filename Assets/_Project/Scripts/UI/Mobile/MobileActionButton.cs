using ProjectAether.Character;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectAether.UI.Mobile
{
    public enum MobileActionType
    {
        Attack,
        Skill,
        Burst,
        JumpOrGlide,
        SprintHold,
        PartySlot
    }

    /// <summary>
    /// Zero-latency mobile HUD button using IPointerDownHandler instead of Button.onClick
    /// so combat attacks, jumps, glides, and swaps respond on touch-down.
    /// </summary>
    public class MobileActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private CrossPlatformInputReader _input;
        [SerializeField] private MobileActionType _actionType = MobileActionType.Attack;
        [SerializeField] private int _partySlotIndex = 0;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_input == null) return;

            switch (_actionType)
            {
                case MobileActionType.Attack:
                    _input.TriggerAttack();
                    break;
                case MobileActionType.Skill:
                    _input.TriggerSkill();
                    break;
                case MobileActionType.Burst:
                    _input.TriggerBurst();
                    break;
                case MobileActionType.JumpOrGlide:
                    _input.TriggerJump();
                    break;
                case MobileActionType.SprintHold:
                    _input.SetSprintHeld(true);
                    break;
                case MobileActionType.PartySlot:
                    _input.TriggerPartySlot(_partySlotIndex);
                    break;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_input != null && _actionType == MobileActionType.SprintHold)
            {
                _input.SetSprintHeld(false);
            }
        }

        private void OnDisable()
        {
            if (_input != null && _actionType == MobileActionType.SprintHold)
            {
                _input.SetSprintHeld(false);
            }
        }
    }
}
