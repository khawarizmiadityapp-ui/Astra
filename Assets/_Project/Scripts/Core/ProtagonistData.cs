using UnityEngine;

namespace Astra.Core
{
    /// <summary>
    /// ScriptableObject data model for a selectable protagonist.
    /// Create one asset for the Female protagonist and one for the Male protagonist
    /// under Assets/_Project/Data/Characters/.
    /// </summary>
    [CreateAssetMenu(fileName = "ProtagonistData", menuName = "Astra/Characters/Protagonist Data")]
    public sealed class ProtagonistData : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Which selectable protagonist this asset represents.")]
        [SerializeField] private PlayerCharacter characterType = PlayerCharacter.Female;

        [Tooltip("Stable internal identifier used by save data and dialogue tables.")]
        [SerializeField] private string characterId = "protagonist_female";

        [Tooltip("Default display name shown in UI and dialogue.")]
        [SerializeField] private string displayName = "Astra (Female)";

        [Header("Visuals & Animation")]
        [Tooltip("Default or placeholder world sprite shown when no Animator override is active.")]
        [SerializeField] private Sprite defaultSprite;

        [Tooltip("UI/Dialogue portrait sprite (assigned when final artwork is ready).")]
        [SerializeField] private Sprite portraitSprite;

        [Tooltip("Animator Controller implementing the 8-state Idle/Walk Blend Trees for this protagonist.")]
        [SerializeField] private RuntimeAnimatorController animatorController;

        [Header("Dialogue & Narrative")]
        [Tooltip("Optional variant key used by future dialogue systems (e.g., 'female' or 'male').")]
        [SerializeField] private string dialogueVariantKey = "female";

        public PlayerCharacter CharacterType => characterType;
        public string CharacterId => characterId;
        public string DisplayName => displayName;
        public Sprite DefaultSprite => defaultSprite;
        public Sprite PortraitSprite => portraitSprite;
        public RuntimeAnimatorController AnimatorController => animatorController;
        public string DialogueVariantKey => dialogueVariantKey;
    }
}
