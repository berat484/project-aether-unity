using ProjectAether.Quests;
using ProjectAether.World;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAether.UI
{
    /// <summary>
    /// Controls the persistent quest tracker card and the bottom dialogue panel with two player choices.
    /// Subscribes to <see cref="QuestManager.OnQuestStateChanged"/> to keep objective progress live.
    /// </summary>
    public class DialogueAndQuestHudUI : MonoBehaviour
    {
        [Header("Quest Tracker")]
        [SerializeField] private QuestManager _questManager;
        [SerializeField] private Text _questTrackerText;

        [Header("Dialogue Panel")]
        [SerializeField] private GameObject _dialoguePanel;
        [SerializeField] private Text _speakerNameText;
        [SerializeField] private Text _dialogueBodyText;
        [SerializeField] private Button _choiceAButton;
        [SerializeField] private Text _choiceAText;
        [SerializeField] private Button _choiceBButton;
        [SerializeField] private Text _choiceBText;
        [SerializeField] private Button _closeButton;

        private NpcDialogueInteractable _activeNpc;

        private void OnEnable()
        {
            if (_questManager != null)
            {
                _questManager.OnQuestStateChanged += RefreshQuestTracker;
            }

            RefreshQuestTracker();
        }

        private void OnDisable()
        {
            if (_questManager != null)
            {
                _questManager.OnQuestStateChanged -= RefreshQuestTracker;
            }
        }

        private void Start()
        {
            RefreshQuestTracker();
        }

        /// <summary>
        /// Opens the dialogue panel for <paramref name="npc"/>, configures choice buttons,
        /// and notifies <see cref="QuestManager"/> so matching TalkToNpc steps progress and auto-claim.
        /// </summary>
        public void OpenDialogue(NpcDialogueInteractable npc)
        {
            if (npc == null) return;

            _activeNpc = npc;

            if (_speakerNameText != null)
            {
                _speakerNameText.text = string.IsNullOrEmpty(npc.DisplayName) ? "Traveler" : npc.DisplayName;
            }

            if (_dialogueBodyText != null)
            {
                _dialogueBodyText.text = FormatDialogueLines(npc.DialogueLines);
            }

            ConfigureChoice(_choiceAButton, _choiceAText, npc.ChoiceALabel);
            ConfigureChoice(_choiceBButton, _choiceBText, npc.ChoiceBLabel);

            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(true);
            }

            if (_questManager != null)
            {
                _questManager.NotifyNpcTalked(npc.NpcId);
            }
        }

        public void OnChoiceAClicked()
        {
            if (_activeNpc == null) return;
            ShowReply(_activeNpc.ChoiceAReply);
        }

        public void OnChoiceBClicked()
        {
            if (_activeNpc == null) return;
            ShowReply(_activeNpc.ChoiceBReply);
        }

        public void OnCloseDialogueClicked()
        {
            _activeNpc = null;
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(false);
            }
        }

        private void RefreshQuestTracker()
        {
            if (_questTrackerText == null) return;
            if (_questManager == null || _questManager.Journal == null) return;

            _questTrackerText.text = _questManager.Journal.BuildTrackerSummary();
        }

        private void ShowReply(string reply)
        {
            if (_dialogueBodyText != null)
            {
                _dialogueBodyText.text = reply ?? string.Empty;
            }

            if (_choiceAButton != null) _choiceAButton.gameObject.SetActive(false);
            if (_choiceBButton != null) _choiceBButton.gameObject.SetActive(false);
        }

        private static void ConfigureChoice(Button button, Text labelText, string label)
        {
            bool visible = !string.IsNullOrWhiteSpace(label);
            if (labelText != null)
            {
                labelText.text = visible ? label : string.Empty;
            }

            if (button != null)
            {
                button.gameObject.SetActive(visible);
            }
        }

        private static string FormatDialogueLines(string[] lines)
        {
            if (lines == null || lines.Length == 0) return string.Empty;
            if (lines.Length == 1) return lines[0] ?? string.Empty;

            var nonEmpty = new System.Collections.Generic.List<string>(lines.Length);
            for (int i = 0; i < lines.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(lines[i]))
                {
                    nonEmpty.Add(lines[i]);
                }
            }

            return nonEmpty.Count > 0 ? string.Join("\n\n", nonEmpty) : string.Empty;
        }
    }
}
