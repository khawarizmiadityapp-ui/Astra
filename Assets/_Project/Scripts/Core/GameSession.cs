namespace Astra.Core
{
    /// <summary>
    /// Lightweight runtime session state that carries the player's chosen protagonist
    /// across scene transitions (MainMenu -> Luminara Village).
    /// </summary>
    public static class GameSession
    {
        public static bool HasSelectedProtagonist { get; private set; }
        public static PlayerCharacter SelectedProtagonist { get; private set; } = PlayerCharacter.Female;

        public static void SelectProtagonist(PlayerCharacter character)
        {
            SelectedProtagonist = character;
            HasSelectedProtagonist = true;
        }
    }
}
