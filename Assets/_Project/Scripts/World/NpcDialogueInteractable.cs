using ProjectAether.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ProjectAether.World
{
    /// <summary>
    /// World-space interactable NPC dialogue trigger.
    /// When the player stands within <see cref="_interactRadius"/> and presses [F]
    /// (or Gamepad North / Y / Triangle), opens the shared <see cref="DialogueAndQuestHudUI"/>.
    /// </summary>
    public class NpcDialogueInteractable : MonoBehaviour
    {
        [Header("NPC Identity")]
        [SerializeField] private string _npcId;
        [SerializeField] private string _displayName;

        [Header("Dialogue Content")]
        [SerializeField] private string[] _dialogueLines;
        [SerializeField] private string _choiceALabel;
        [SerializeField] private string _choiceAReply;
        [SerializeField] private string _choiceBLabel;
        [SerializeField] private string _choiceBReply;

        [Header("Interaction")]
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private DialogueAndQuestHudUI _dialogueHud;
        [SerializeField] private float _interactRadius = 4.2f;

        public string NpcId => _npcId;
        public string DisplayName => _displayName;
        public string[] DialogueLines => _dialogueLines;
        public string ChoiceALabel => _choiceALabel;
        public string ChoiceAReply => _choiceAReply;
        public string ChoiceBLabel => _choiceBLabel;
        public string ChoiceBReply => _choiceBReply;

        private void Update()
        {
            if (_playerTransform == null || _dialogueHud == null) return;
            if (Vector3.Distance(transform.position, _playerTransform.position) > _interactRadius) return;

            bool interactPressed = false;
#if ENABLE_INPUT_SYSTEM
            if ((Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame))
            {
                interactPressed = true;
            }
#else
            if (Input.GetKeyDown(KeyCode.F))
            {
                interactPressed = true;
            }
#endif
            if (interactPressed)
            {
                _dialogueHud.OpenDialogue(this);
            }
        }
    }
}
