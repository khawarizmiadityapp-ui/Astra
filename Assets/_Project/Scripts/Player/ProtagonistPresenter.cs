using Astra.Core;
using UnityEngine;

namespace Astra.Player
{
    /// <summary>
    /// Applies a <see cref="ProtagonistData"/> asset to the shared Player prefab's
    /// visual and animation components so Male and Female protagonists reuse
    /// the exact same movement and gameplay architecture.
    /// </summary>
    public sealed class ProtagonistPresenter : MonoBehaviour
    {
        [Header("Selection (Prototype)")]
        [Tooltip("Active protagonist to apply on Awake. Replace with save/session selection later.")]
        [SerializeField] private PlayerCharacter selectedCharacter = PlayerCharacter.Female;

        [Header("Protagonist Data Assets")]
        [SerializeField] private ProtagonistData femaleProtagonistData;
        [SerializeField] private ProtagonistData maleProtagonistData;

        [Header("Target Components")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;

        public ProtagonistData ActiveData { get; private set; }
        public PlayerCharacter SelectedCharacter => selectedCharacter;

        private void Awake()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (GameSession.HasSelectedProtagonist)
            {
                selectedCharacter = GameSession.SelectedProtagonist;
            }

            ApplyCharacter(selectedCharacter);
        }

        /// <summary>
        /// Switches the active protagonist visuals and animator controller by enum.
        /// </summary>
        public void ApplyCharacter(PlayerCharacter character)
        {
            selectedCharacter = character;
            ProtagonistData data = character == PlayerCharacter.Female
                ? femaleProtagonistData
                : maleProtagonistData;

            ApplyData(data);
        }

        /// <summary>
        /// Applies the provided <see cref="ProtagonistData"/> directly.
        /// </summary>
        public void ApplyData(ProtagonistData data)
        {
            ActiveData = data;
            if (data == null)
            {
                return;
            }

            if (spriteRenderer != null && data.DefaultSprite != null)
            {
                spriteRenderer.sprite = data.DefaultSprite;
            }

            if (animator != null && data.AnimatorController != null)
            {
                animator.runtimeAnimatorController = data.AnimatorController;
            }
        }
    }
}
