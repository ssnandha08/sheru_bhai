namespace Sheru.Core
{
    /// <summary>Top-level game state (GameManager is the single owner of transitions).</summary>
    public enum GameState
    {
        Boot,        // services constructing
        MainMenu,    // splash → main menu
        Loading,     // streaming chunks / loading a save
        Playing,     // free roam or mission gameplay
        Paused,      // pause menu open (timeScale = 0)
        Cutscene     // Timeline cutscene, input locked
    }
}
