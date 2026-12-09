namespace Rowbanic.Core
{
    /// <summary>
    /// High-level runtime states for Rowbanic: Story Mode.
    /// </summary>
    public enum GameState
    {
        Boot = 0,
        MainMenu = 1,
        Playing = 2,
        Dialogue = 3,
        Paused = 4,
        Cutscene = 5,
        ChapterComplete = 6
    }
}
