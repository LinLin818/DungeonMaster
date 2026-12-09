using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Plays a click sound for UI buttons in every scene. No scene setup needed.
// Setup: put the click sound at  Assets/Resources/ui_click.wav
// It creates itself when the game starts and stays alive across scene loads.
public sealed class UIClickSound : MonoBehaviour
{
    const string ClipPath = "ui_click"; // file name inside a Resources folder, no extension
    const float Volume = 0.8f;
    const float PitchVariation = 0.05f;

    static UIClickSound instance;

    readonly HashSet<Button> hooked = new();
    AudioSource source;
    AudioClip clip;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        var go = new GameObject("UI Click Sound");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<UIClickSound>();
    }

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        clip = Resources.Load<AudioClip>(ClipPath);
        if (clip == null)
            Debug.LogWarning($"UIClickSound: no clip found at Resources/{ClipPath}");

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Needed when "Enter Play Mode Options" skips the domain reload.
    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (this != null) HookSceneButtons();
    }

    // Buttons already in the scene file (main menu, dialogue Continue button, etc.)
    void HookSceneButtons()
    {
        hooked.Clear();
        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Hook(b);
    }

    // Call this for buttons created from code.
    public static void Hook(Button button)
    {
        if (instance == null || button == null || !instance.hooked.Add(button))
            return;
        button.onClick.AddListener(Play);
    }

    // Call this to play the click without a button (e.g. keyboard shortcuts).
    public static void Play()
    {
        if (instance != null)
            PlayClip(instance.clip, Volume);
    }

    // Play any short sound effect (used by CardSound).
    public static void PlayClip(AudioClip sound, float volume = 1f)
    {
        if (instance == null || sound == null)
            return;
        instance.source.pitch = 1f + Random.Range(-PitchVariation, PitchVariation);
        instance.source.PlayOneShot(sound, volume);
    }
}