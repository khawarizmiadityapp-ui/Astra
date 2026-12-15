using Astra.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Astra.UI
{
    /// <summary>
    /// Controls the Project ASTRA Title Screen and Protagonist Selection flow
    /// (MainMenu -> Select Auren [Female] or Mika [Male] -> Load Luminara Village).
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject characterSelectPanel;

        [Header("Character Cards")]
        [SerializeField] private Image femaleCardBorder;
        [SerializeField] private Image maleCardBorder;
        [SerializeField] private Text selectedDescriptionText;

        [Header("Scene Transition")]
        [SerializeField] private string worldSceneName = "PrototypeWorld";

        [Header("Card Highlight Colors")]
        [SerializeField] private Color selectedBorderColor = new Color(0.95f, 0.8f, 0.3f, 1f);
        [SerializeField] private Color unselectedBorderColor = new Color(0.35f, 0.4f, 0.55f, 0.85f);

        private PlayerCharacter currentSelection = PlayerCharacter.Female;

        private void Start()
        {
            ShowTitle();
            SelectFemale();
        }

        public void ShowTitle()
        {
            if (titlePanel != null) titlePanel.SetActive(true);
            if (characterSelectPanel != null) characterSelectPanel.SetActive(false);
        }

        public void ShowCharacterSelect()
        {
            if (titlePanel != null) titlePanel.SetActive(false);
            if (characterSelectPanel != null) characterSelectPanel.SetActive(true);
            RefreshSelectionVisuals();
        }

        public void SelectFemale()
        {
            currentSelection = PlayerCharacter.Female;
            RefreshSelectionVisuals();
        }

        public void SelectMale()
        {
            currentSelection = PlayerCharacter.Male;
            RefreshSelectionVisuals();
        }

        public void StartAdventure()
        {
            GameSession.SelectProtagonist(currentSelection);
            SceneManager.LoadScene(worldSceneName);
        }

        private void RefreshSelectionVisuals()
        {
            bool isFemale = currentSelection == PlayerCharacter.Female;

            if (femaleCardBorder != null)
            {
                femaleCardBorder.color = isFemale ? selectedBorderColor : unselectedBorderColor;
            }

            if (maleCardBorder != null)
            {
                maleCardBorder.color = !isFemale ? selectedBorderColor : unselectedBorderColor;
            }

            if (selectedDescriptionText != null)
            {
                selectedDescriptionText.text = isFemale
                    ? "AUREN (Female MC) — Pengelana muda yang hangat dan penuh rasa ingin tahu, baru tiba di Luminara Village."
                    : "MIKA (Male MC) — Pendekar tenang berbalut mantel hitam yang datang ke Luminara Village mencari jejak masa lalu.";
            }
        }
    }
}
