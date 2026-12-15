using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Astra.Dialogue
{
    /// <summary>
    /// Simple proximity-based NPC interaction component for Luminara Village.
    /// Shows a talk prompt and mobile Talk button when the player is nearby,
    /// and starts the assigned <see cref="DialogueData"/> on [E] or button tap.
    /// </summary>
    public sealed class NpcInteractable : MonoBehaviour
    {
        [Header("Dialogue")]
        [SerializeField] private DialogueManager dialogueManager;
        [SerializeField] private DialogueData dialogueData;

        [Header("Interaction")]
        [SerializeField] private Transform playerTransform;
        [SerializeField, Min(0.5f)] private float interactRadius = 2.2f;

        [Header("UI Prompts")]
        [Tooltip("Optional world-space marker above the NPC head shown when player is in range.")]
        [SerializeField] private GameObject worldPromptMarker;

        [Tooltip("Optional mobile HUD Talk button shown when player is in range.")]
        [SerializeField] private Button mobileInteractButton;

        private bool isPlayerInRange;

        private void Start()
        {
            if (mobileInteractButton != null)
            {
                mobileInteractButton.onClick.AddListener(TriggerInteract);
                mobileInteractButton.gameObject.SetActive(false);
            }

            if (worldPromptMarker != null)
            {
                worldPromptMarker.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (mobileInteractButton != null)
            {
                mobileInteractButton.onClick.RemoveListener(TriggerInteract);
            }
        }

        private void Update()
        {
            if (playerTransform == null || dialogueManager == null)
            {
                return;
            }

            bool dialogueOpen = dialogueManager.IsDialogueOpen;
            float sqrDist = ((Vector2)playerTransform.position - (Vector2)transform.position).sqrMagnitude;
            bool inRange = !dialogueOpen && sqrDist <= interactRadius * interactRadius;

            if (inRange != isPlayerInRange)
            {
                isPlayerInRange = inRange;
                if (worldPromptMarker != null)
                {
                    worldPromptMarker.SetActive(isPlayerInRange);
                }

                if (mobileInteractButton != null)
                {
                    mobileInteractButton.gameObject.SetActive(isPlayerInRange);
                }
            }

            if (isPlayerInRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                TriggerInteract();
            }
        }

        public void TriggerInteract()
        {
            if (dialogueManager == null || dialogueManager.IsDialogueOpen || dialogueData == null)
            {
                return;
            }

            dialogueManager.StartDialogue(dialogueData);
        }
    }
}
