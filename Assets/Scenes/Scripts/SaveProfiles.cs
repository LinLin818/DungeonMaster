using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Save profiles (slots). Each profile keeps its own run: gold, owned cards and deck, story flags,
/// meals (ProloguePurse), unlocked map levels (LevelProgress), and the last overworld scene.
/// Stored in PlayerPrefs under "profile1.", "profile2.", ... keys.
///
/// The main menu picks a profile (ProfileMenu). While one is active the game autosaves: when an
/// overworld ("Prologue...") scene loads or unloads, whenever the purse changes, and on quit.
/// With no profile active (e.g. pressing Play straight from a scene in the editor) nothing is saved,
/// so testing never overwrites a real save.
/// </summary>
public static class SaveProfiles
{
    public const int SlotCount = 3;
    const string OverworldPrefix = "Prologue";

    /// <summary>The profile being played (0-based), or -1 when none is chosen.</summary>
    public static int ActiveSlot { get; private set; } = -1;

    static string lastSavedPurse;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        ActiveSlot = -1;
        lastSavedPurse = null;
    }

    /// <summary>PlayerPrefs key for the active profile (unchanged when no profile is active).</summary>
    public static string Key(string name) => ActiveSlot >= 0 ? SlotKey(ActiveSlot, name) : name;

    static string SlotKey(int slot, string name) => $"profile{slot + 1}.{name}";

    // ---------------------------------------------------------------- reading slots (profile menu)

    public static bool Exists(int slot) => PlayerPrefs.HasKey(SlotKey(slot, "scene"));

    public struct Summary
    {
        public bool exists;
        public int gold, deckSize, levelsBeaten;
        public string deckElement, scene, savedAt;
    }

    public static Summary Read(int slot)
    {
        var s = new Summary { exists = Exists(slot) };
        if (!s.exists) return s;
        ProloguePurse.TryReadSummary(PlayerPrefs.GetString(SlotKey(slot, "purse"), ""),
            out s.gold, out s.deckElement, out s.deckSize);
        s.levelsBeaten = PlayerPrefs.GetInt(SlotKey(slot, LevelProgress.HighestUnlockedKey), 0);
        s.scene = PlayerPrefs.GetString(SlotKey(slot, "scene"), "");
        s.savedAt = PlayerPrefs.GetString(SlotKey(slot, "savedAt"), "");
        return s;
    }

    // ---------------------------------------------------------------- playing

    /// <summary>Starts a brand-new run in <paramref name="slot"/> (wiping what was there). Returns the first scene.</summary>
    public static void StartNew(int slot, string firstScene)
    {
        Delete(slot);
        ActiveSlot = slot;
        ProloguePurse.NewRun();
        lastSavedPurse = null;
        SceneManager.LoadScene(firstScene);
    }

    /// <summary>Loads the run saved in <paramref name="slot"/> and goes to where it was left.</summary>
    public static void Continue(int slot, string fallbackScene)
    {
        ActiveSlot = slot;
        string json = PlayerPrefs.GetString(SlotKey(slot, "purse"), "");
        ProloguePurse.Use(ProloguePurse.FromJson(json));
        lastSavedPurse = json;
        string scene = PlayerPrefs.GetString(SlotKey(slot, "scene"), fallbackScene);
        if (!Application.CanStreamedLevelBeLoaded(scene)) scene = fallbackScene;
        SceneManager.LoadScene(scene);
    }

    public static void Delete(int slot)
    {
        foreach (string name in new[] { "purse", "scene", "savedAt", LevelProgress.HighestUnlockedKey, MapPlayerMarker.LastShownKey })
            PlayerPrefs.DeleteKey(SlotKey(slot, name));
        PlayerPrefs.Save();
    }

    /// <summary>Saves the active profile now (no-op without one).</summary>
    public static void Save(string sceneName = null)
    {
        if (ActiveSlot < 0) return;
        string json = ProloguePurse.Current.ToJson();
        PlayerPrefs.SetString(Key("purse"), json);
        if (!string.IsNullOrEmpty(sceneName)) PlayerPrefs.SetString(Key("scene"), sceneName);
        else if (!PlayerPrefs.HasKey(Key("scene"))) PlayerPrefs.SetString(Key("scene"), SceneManager.GetActiveScene().name);
        PlayerPrefs.SetString(Key("savedAt"), DateTime.Now.ToString("MMM d, h:mm tt"));
        PlayerPrefs.Save();
        lastSavedPurse = json;
    }

    static bool IsOverworld(Scene scene) => scene.name.StartsWith(OverworldPrefix);

    // ---------------------------------------------------------------- autosave

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void CreateAutosaver()
    {
        var go = new GameObject("Save Profiles (autosave)");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<Autosaver>();
    }

    sealed class Autosaver : MonoBehaviour
    {
        float nextCheck;

        void Awake()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (IsOverworld(scene)) Save(scene.name); // remember where to continue from
        }

        void OnSceneUnloaded(Scene scene)
        {
            if (IsOverworld(scene)) Save();
        }

        // Saves within a second of any change to gold, cards, meals or story flags.
        void Update()
        {
            if (ActiveSlot < 0 || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 1f;
            if (!IsOverworld(SceneManager.GetActiveScene())) return;
            if (ProloguePurse.Current.ToJson() != lastSavedPurse) Save();
        }

        void OnApplicationQuit()
        {
            if (IsOverworld(SceneManager.GetActiveScene())) Save();
        }
    }
}
