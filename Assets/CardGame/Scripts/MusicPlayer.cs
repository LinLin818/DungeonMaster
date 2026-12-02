using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Background music that keeps playing across scene loads and crossfades
// when the track changes. It creates itself — no scene setup needed.
//
// Which track plays in which scene is set in SceneTracks below.
// The music files go in  Assets/Resources/Music/
public sealed class MusicPlayer : MonoBehaviour
{
    const float DefaultVolume = 0.5f;

    // Scene name  ->  music file name (inside Resources/Music, no extension)
    static readonly Dictionary<string, string> SceneTracks = new(System.StringComparer.OrdinalIgnoreCase)
    {
        { "Menu",               "music_title" },
        { "PrologueHome",       "music_town" },
        { "PrologueBurgerShop", "music_shop" },
        { "PrologueGuild",      "music_town" },
        { "PrologueDungeon",    "music_menu" },   // mysterious build-up before the fight
        { "PrologueCardShop",   "music_shop" },
        { "Main",               "music_battle" },
        { "CardGame",           "music_battle" },
    };

    static MusicPlayer instance;

    AudioSource current, next, jingle;
    Coroutine fading;
    float volume = DefaultVolume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        var go = new GameObject("Music Player");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MusicPlayer>();
    }

    void Awake()
    {
        current = MakeSource();
        next = MakeSource();
        jingle = MakeSource();
        jingle.loop = false;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Needed when "Enter Play Mode Options" skips the domain reload:
    // otherwise the old, destroyed player from the last Play session stays subscribed.
    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    // Safety net for the very first scene (e.g. pressing Play on the Menu scene):
    // start its music right away if nothing is playing yet.
    void Start()
    {
        if (!current.isPlaying)
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (this == null || mode != LoadSceneMode.Single) return;
        EnsureListener(scene);

        if (!SceneTracks.TryGetValue(scene.name, out string track))
        {
            Debug.Log($"MusicPlayer: scene '{scene.name}' isn't in the SceneTracks list, keeping current music.");
            return;
        }

        AudioClip clip = Resources.Load<AudioClip>("Music/" + track);
        if (clip == null)
        {
            Debug.LogWarning($"MusicPlayer: no music at Resources/Music/{track}. " +
                             "Put the .ogg in a folder named Music inside a Resources folder.");
            return;
        }
        Debug.Log($"MusicPlayer: scene '{scene.name}' -> playing {track}");
        // the first scene fades in quicker so the menu isn't silent for long
        Play(clip, current.clip == null ? 0.5f : 1f);
    }

    // Without an Audio Listener nothing can be heard (common on UI-only scenes like a start screen).
    // Adds one that belongs to this scene, so it goes away when the scene changes.
    static void EnsureListener(Scene scene)
    {
        if (FindAnyObjectByType<AudioListener>() != null) return;

        var go = new GameObject("Audio Listener (added by MusicPlayer)", typeof(AudioListener));
        SceneManager.MoveGameObjectToScene(go, scene);
        Debug.Log($"MusicPlayer: scene '{scene.name}' had no Audio Listener, added one.");
    }

    AudioSource MakeSource()
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.loop = true;
        s.playOnAwake = false;
        s.volume = 0f;
        return s;
    }

    /// <summary>Crossfade to a track. Does nothing if that track is already playing,
    /// so scenes that share a track (e.g. the town) don't restart it.</summary>
    public static void Play(AudioClip clip, float fadeSeconds = 1f)
    {
        if (instance == null || clip == null) return;
        instance.jingle.Stop(); // e.g. pressing Retry while the defeat tune is still playing
        if (instance.current.clip == clip && instance.current.isPlaying) return;
        instance.StartFade(clip, fadeSeconds);
    }

    /// <summary>Play the current scene's normal track again (e.g. after Restart in the same scene).</summary>
    public static void PlaySceneMusic()
    {
        if (instance != null)
            instance.OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    /// <summary>Call when the player loses: the music fades out and the defeat tune plays once.
    /// The next scene that loads starts its own music again.</summary>
    public static void PlayDefeat() => PlayJingle("music_defeat");

    /// <summary>Fade out the music and play a one-time tune from Resources/Music.</summary>
    public static void PlayJingle(string trackName)
    {
        if (instance == null) return;
        AudioClip clip = Resources.Load<AudioClip>("Music/" + trackName);
        if (clip == null)
        {
            Debug.LogWarning($"MusicPlayer: no music at Resources/Music/{trackName}");
            return;
        }
        instance.StartFade(null, 0.4f);
        instance.jingle.clip = clip;
        instance.jingle.volume = instance.volume * 1.2f;
        instance.jingle.PlayDelayed(0.3f);
    }

    /// <summary>Fade the music out completely.</summary>
    public static void Stop(float fadeSeconds = 1f)
    {
        if (instance != null) instance.StartFade(null, fadeSeconds);
    }

    /// <summary>0 to 1. Hook this up to a settings slider if you add one.</summary>
    public static float Volume
    {
        get => instance != null ? instance.volume : DefaultVolume;
        set
        {
            if (instance == null) return;
            instance.volume = Mathf.Clamp01(value);
            if (instance.fading == null) instance.current.volume = instance.volume;
        }
    }

    void StartFade(AudioClip clip, float seconds)
    {
        if (fading != null) StopCoroutine(fading);
        fading = StartCoroutine(Crossfade(clip, seconds));
    }

    IEnumerator Crossfade(AudioClip clip, float seconds)
    {
        // the old track becomes "next" (fading out), the new one becomes "current"
        (current, next) = (next, current);
        current.clip = clip;
        current.volume = 0f;
        if (clip != null) current.Play();

        float startOld = next.volume;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(seconds, 0.01f))
        {
            current.volume = clip != null ? volume * t : 0f;
            next.volume = startOld * (1f - t);
            yield return null;
        }

        current.volume = clip != null ? volume : 0f;
        next.Stop();
        next.volume = 0f;
        next.clip = null;
        fading = null;
    }
}