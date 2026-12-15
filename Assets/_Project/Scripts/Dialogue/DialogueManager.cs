using System.Collections;
using Astra.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Astra.Dialogue
{
    /// <summary>
    /// Displays anime JRPG dialogue boxes with portrait, speaker badge, and typewriter text.
    /// Locks player movement while open and supports both touch/click and keyboard (Space/Enter/E).
    /// </summary>
    public sealed class DialogueManager : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private PlayerMovement2D playerMovement;
        [SerializeField] private ProtagonistPresenter protagonistPresenter;
        [SerializeField] private GameObject mobileControlsRoot;

        [Header("Dialogue UI")]
        [SerializeField] private GameObject dialoguePanel;
        [SerializeField] private Image portraitImage;
        [SerializeField] private Text speakerNameText;
        [SerializeField] private Text bodyText;
        [SerializeField] private GameObject continueIndicator;

        [Header("Opening Story")]
        [Tooltip("Optional dialogue that automatically plays when entering the scene.")]
        [SerializeField] private DialogueData openingDialogue;

        [Header("Typewriter")]
        [SerializeField, Min(1f)] private float charactersPerSecond = 45f;

        private DialogueData currentDialogue;
        private int currentLineIndex;
        private string currentFullText;
        private bool isTyping;
        private Coroutine typingRoutine;

        public bool IsDialogueOpen { get; private set; }

        private void Start()
        {
            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(false);
            }

            if (openingDialogue != null && openingDialogue.Lines.Count > 0)
            {
                StartDialogue(openingDialogue);
            }
        }

        private void Update()
        {
            if (!IsDialogueOpen)
            {
                return;
            }

            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
            {
                AdvanceDialogue();
            }
        }

        public void StartDialogue(DialogueData dialogue)
        {
            if (dialogue == null || dialogue.Lines == null || dialogue.Lines.Count == 0)
            {
                return;
            }

            currentDialogue = dialogue;
            currentLineIndex = 0;
            IsDialogueOpen = true;

            if (playerMovement != null)
            {
                playerMovement.SetMovementLocked(true);
            }

            if (mobileControlsRoot != null)
            {
                mobileControlsRoot.SetActive(false);
            }

            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(true);
            }

            ShowCurrentLine();
        }

        /// <summary>
        /// Called by UI tap/click button or keyboard confirm key.
        /// Completes typewriter first if still typing, otherwise advances to the next line.
        /// </summary>
        public void AdvanceDialogue()
        {
            if (!IsDialogueOpen)
            {
                return;
            }

            if (isTyping)
            {
                if (typingRoutine != null)
                {
                    StopCoroutine(typingRoutine);
                }

                isTyping = false;
                if (bodyText != null)
                {
                    bodyText.text = currentFullText;
                }

                if (continueIndicator != null)
                {
                    continueIndicator.SetActive(true);
                }

                return;
            }

            currentLineIndex++;
            if (currentDialogue != null && currentLineIndex < currentDialogue.Lines.Count)
            {
                ShowCurrentLine();
            }
            else
            {
                CloseDialogue();
            }
        }

        private void ShowCurrentLine()
        {
            DialogueLine line = currentDialogue.Lines[currentLineIndex];
            string mcName = (protagonistPresenter != null && protagonistPresenter.ActiveData != null)
                ? protagonistPresenter.ActiveData.DisplayName
                : "Astra";

            if (speakerNameText != null)
            {
                speakerNameText.text = ResolveTokens(line.speakerName, mcName);
            }

            Sprite portrait = line.useProtagonistPortrait
                ? (protagonistPresenter != null && protagonistPresenter.ActiveData != null
                    ? protagonistPresenter.ActiveData.PortraitSprite
                    : null)
                : line.customPortrait;

            if (portraitImage != null)
            {
                portraitImage.sprite = portrait;
                portraitImage.enabled = portrait != null;
            }

            currentFullText = ResolveTokens(line.text, mcName);

            if (typingRoutine != null)
            {
                StopCoroutine(typingRoutine);
            }

            typingRoutine = StartCoroutine(TypeTextRoutine(currentFullText));
        }

        private IEnumerator TypeTextRoutine(string fullText)
        {
            isTyping = true;
            if (continueIndicator != null)
            {
                continueIndicator.SetActive(false);
            }

            if (bodyText != null)
            {
                bodyText.text = string.Empty;
            }

            float delay = 1f / Mathf.Max(1f, charactersPerSecond);
            for (int i = 0; i < fullText.Length; i++)
            {
                if (bodyText != null)
                {
                    bodyText.text = fullText.Substring(0, i + 1);
                }

                yield return new WaitForSeconds(delay);
            }

            isTyping = false;
            if (continueIndicator != null)
            {
                continueIndicator.SetActive(true);
            }
        }

        private void CloseDialogue()
        {
            if (typingRoutine != null)
            {
                StopCoroutine(typingRoutine);
                typingRoutine = null;
            }

            isTyping = false;
            IsDialogueOpen = false;
            currentDialogue = null;

            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(false);
            }

            if (mobileControlsRoot != null)
            {
                mobileControlsRoot.SetActive(true);
            }

            if (playerMovement != null)
            {
                playerMovement.SetMovementLocked(false);
            }
        }

        private static string ResolveTokens(string input, string mcName)
        {
            if (string.IsNullOrEmpty(input))
            {
                return string.Empty;
            }

            return input.Replace("{MC}", mcName);
        }
    }
}
