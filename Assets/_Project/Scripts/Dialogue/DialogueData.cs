using System;
using System.Collections.Generic;
using UnityEngine;

namespace Astra.Dialogue
{
    [Serializable]
    public struct DialogueLine
    {
        [Tooltip("Speaker name shown in the badge. Use {MC} to insert the active protagonist's name.")]
        public string speakerName;

        [Tooltip("When enabled, automatically displays the active protagonist's portrait sprite.")]
        public bool useProtagonistPortrait;

        [Tooltip("Optional custom portrait sprite (used for NPCs when useProtagonistPortrait is false).")]
        public Sprite customPortrait;

        [TextArea(2, 4)]
        [Tooltip("Dialogue body text. Use {MC} to insert the active protagonist's name.")]
        public string text;
    }

    /// <summary>
    /// ScriptableObject asset holding a sequence of anime JRPG dialogue lines.
    /// </summary>
    [CreateAssetMenu(fileName = "NewDialogue", menuName = "Astra/Dialogue/Dialogue Data")]
    public sealed class DialogueData : ScriptableObject
    {
        [SerializeField] private List<DialogueLine> lines = new List<DialogueLine>();

        public IReadOnlyList<DialogueLine> Lines => lines;
    }
}
