using UnityEngine;
using UnityEngine.SceneManagement;

// Remembers which levels are unlocked and which level is being played.
// Saved with PlayerPrefs, so progress survives closing the game. Each save profile has its own (SaveProfiles.Key).
// No need to attach this to anything: other scripts call it directly.
public static class LevelProgress
{
    public const string HighestUnlockedKey = "HighestUnlockedLevel";

    // The level the player is currently fighting (set when a map node is clicked)
    public static int CurrentLevel { get; private set; } = -1;

    // Set when leaving a battle, so the map scene opens the map automatically
    public static bool ReturningFromBattle { get; set; }

    // Highest level index the player may play. Level 0 is always unlocked.
    public static int HighestUnlocked
    {
        get => PlayerPrefs.GetInt(SaveProfiles.Key(HighestUnlockedKey), 0);
        private set
        {
            PlayerPrefs.SetInt(SaveProfiles.Key(HighestUnlockedKey), value);
            PlayerPrefs.Save();
        }
    }

    // Enemy deck of each map level, shown under its node (GameManager.BuildLevelDeck builds the decks)
    static readonly string[] LevelNames = { "SPRITES", "WATER", "FIRE", "GRASS", "BOSS" };

    public static int LevelCount => LevelNames.Length;

    public static string LevelName(int levelIndex) =>
        levelIndex >= 0 && levelIndex < LevelNames.Length ? LevelNames[levelIndex] : "LEVEL";

    public static bool IsUnlocked(int levelIndex) => levelIndex <= HighestUnlocked;

    public static bool IsCompleted(int levelIndex) => levelIndex < HighestUnlocked;

    // Called by a map node: remember the level, then open the battle scene
    public static void StartLevel(int levelIndex, string battleSceneName)
    {
        if (!IsUnlocked(levelIndex))
        {
            Debug.LogWarning($"Level {levelIndex} is still locked.");
            return;
        }
        CurrentLevel = levelIndex;

        // Hand the player's deck and meal buff to the battle (same as the old dungeon door did)
        ProloguePurse.Current.PrepareBattle();

        // Use the black-screen fade if the scene has one
        SceneFadeTransition fade = Object.FindFirstObjectByType<SceneFadeTransition>();
        if (fade != null)
            fade.LoadScene(battleSceneName);
        else
            SceneManager.LoadScene(battleSceneName);
    }

    // Called when the battle is won: unlocks the next level
    public static void CompleteCurrentLevel()
    {
        if (CurrentLevel < 0) return; // battle was opened directly, not from the map
        if (CurrentLevel + 1 > HighestUnlocked)
            HighestUnlocked = CurrentLevel + 1;
    }

    // Wipes progress back to only level 0 unlocked
    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey(SaveProfiles.Key(HighestUnlockedKey));
        PlayerPrefs.DeleteKey(SaveProfiles.Key(MapPlayerMarker.LastShownKey));
        PlayerPrefs.Save();
    }
}