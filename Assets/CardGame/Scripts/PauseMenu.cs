using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CardGame
{
    /// <summary>
    /// Pause menu for the whole game (overworld, shops, dungeon and battles; not the title screen).
    /// Press P to open it, P / Esc / RESUME to close it. While open the game is greyed out and
    /// frozen (Time.timeScale = 0), and other scripts can check PauseMenu.IsPaused to ignore input.
    /// Options: Resume, Restart (battles only), Volume, Music, Main Menu, Quit Game.
    ///
    /// It creates itself when the game starts and stays across scenes, so no scene setup is needed.
    /// Its font and button sprites come from Resources/PauseMenuStyle. A battle registers its restart
    /// action with SetRestart; leaving the scene clears it.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        const string MenuScene = "Menu";
        /// <summary>Scenes where P does nothing (the title screen has its own menu).</summary>
        static readonly HashSet<string> NoPauseScenes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { MenuScene };

        const float ButtonStep = 84f, GroupGap = 12f;

        static PauseMenu instance;

        GameObject root;
        RectTransform panel;
        TextMeshProUGUI title, hint;
        Button resumeButton, restartButton, mainMenuButton, quitButton;
        Slider masterSlider, musicSlider;
        TextMeshProUGUI masterLabel, musicLabel;
        Action restart;
        float timeScaleBefore = 1f;

        public static bool IsPaused { get; private set; }

        // Colours from the overworld theme: purple stone, gold trim.
        static readonly Color Shade = new Color(0.12f, 0.12f, 0.14f, 0.86f);
        static readonly Color PanelColor = new Color(0.17f, 0.1f, 0.24f, 0.97f);
        static readonly Color Gold = new Color(0.93f, 0.76f, 0.33f, 1f);
        static readonly Color ButtonText = new Color(1f, 0.8f, 0.38f, 1f);
        static readonly Color TrackColor = new Color(0.09f, 0.05f, 0.13f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void CreateOnStart()
        {
            IsPaused = false;
            var go = new GameObject("Pause Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            instance = go.AddComponent<PauseMenu>();
            instance.Build(Resources.Load<PauseMenuStyle>(PauseMenuStyle.ResourcePath));
            instance.root.SetActive(false);
        }

        /// <summary>A battle calls this so the menu shows RESTART and knows how to restart it.</summary>
        public static void SetRestart(Action restartAction)
        {
            if (instance == null) return;
            instance.restart = restartAction;
            instance.Layout();
        }

        void Awake() => SceneManager.sceneLoaded += OnSceneLoaded;

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (instance == this) instance = null;
            if (IsPaused)
            {
                IsPaused = false;
                Time.timeScale = timeScaleBefore;
            }
        }

        // A new scene: never start it paused, and forget the last battle's restart action.
        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (IsPaused) Resume();
            restart = null;
            Layout();
        }

        void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.pKey.wasPressedThisFrame)
            {
                if (IsPaused) Resume();
                else if (!NoPauseScenes.Contains(SceneManager.GetActiveScene().name)) Pause();
            }
            else if (IsPaused && k.escapeKey.wasPressedThisFrame) Resume();
        }

        public void Pause()
        {
            if (IsPaused) return;
            IsPaused = true;
            timeScaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            EnsureEventSystem();
            masterSlider.SetValueWithoutNotify(GameAudioSettings.Master);
            musicSlider.SetValueWithoutNotify(GameAudioSettings.Music);
            Layout();
            root.SetActive(true);
        }

        public void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            Time.timeScale = timeScaleBefore;
            root.SetActive(false);
        }

        void OnRestart()
        {
            Action a = restart;
            Resume();
            a?.Invoke();
        }

        void OnMainMenu()
        {
            Resume();
            SceneFadeTransition fade = FindAnyObjectByType<SceneFadeTransition>();
            if (fade != null) fade.LoadScene(MenuScene);
            else SceneManager.LoadScene(MenuScene);
        }

        void OnQuit()
        {
            Resume();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Buttons need an EventSystem; add one if this scene has none.</summary>
        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem (added by PauseMenu)", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        // ---------------------------------------------------------------- layout

        void Build(PauseMenuStyle style)
        {
            TMP_FontAsset font = style ? style.font : null;

            // Grey-out layer over the whole game. It also eats clicks so the game can't be used while paused.
            root = MakeImage("Shade", transform, Shade);
            Stretch(root.GetComponent<RectTransform>());

            GameObject panelGo = MakeImage("Panel", root.transform, PanelColor);
            panel = panelGo.GetComponent<RectTransform>();
            foreach (Vector2 d in new[] { new Vector2(4f, -4f), new Vector2(-4f, 4f) })
            {
                var o = panelGo.AddComponent<Outline>();
                o.effectColor = Gold;
                o.effectDistance = d;
            }

            title = MakeText("Title", panel, font, "PAUSED", 64f, Gold, Vector2.zero, new Vector2(460f, 80f));
            resumeButton = MakeButton(style, panel, font, "RESUME", Resume);
            restartButton = MakeButton(style, panel, font, "RESTART", OnRestart);
            masterSlider = MakeSlider(panel, font, "VOLUME", GameAudioSettings.Master, v => GameAudioSettings.Master = v, out masterLabel);
            musicSlider = MakeSlider(panel, font, "MUSIC", GameAudioSettings.Music, v => GameAudioSettings.Music = v, out musicLabel);
            mainMenuButton = MakeButton(style, panel, font, "MAIN MENU", OnMainMenu);
            quitButton = MakeButton(style, panel, font, "QUIT GAME", OnQuit);
            hint = MakeText("Hint", panel, font, "PRESS P TO RESUME", 22f, new Color(1f, 1f, 1f, 0.55f), Vector2.zero, new Vector2(460f, 32f));
            Layout();
        }

        /// <summary>Stacks the rows top to bottom (RESTART only in battles) and sizes the panel to fit.</summary>
        void Layout()
        {
            if (panel == null) return;
            bool canRestart = restart != null;
            restartButton.gameObject.SetActive(canRestart);

            // Row centres measured down from the panel's top edge.
            float y = 70f;
            float titleY = y; y += 95f;
            float resumeY = y; y += ButtonStep;
            float restartY = y; if (canRestart) y += ButtonStep;
            y += GroupGap;
            float masterY = y; y += 74f;
            float musicY = y; y += 84f + GroupGap;
            float mainMenuY = y; y += ButtonStep;
            float quitY = y; y += 64f;
            float hintY = y; y += 40f;

            float height = y;
            panel.sizeDelta = new Vector2(540f, height);
            float top = height / 2f;
            Place(title.rectTransform, top - titleY);
            Place((RectTransform)resumeButton.transform, top - resumeY);
            Place((RectTransform)restartButton.transform, top - restartY);
            Place(masterLabel.rectTransform, top - masterY, -150f);
            Place((RectTransform)masterSlider.transform, top - masterY, 70f);
            Place(musicLabel.rectTransform, top - musicY, -150f);
            Place((RectTransform)musicSlider.transform, top - musicY, 70f);
            Place((RectTransform)mainMenuButton.transform, top - mainMenuY);
            Place((RectTransform)quitButton.transform, top - quitY);
            Place(hint.rectTransform, top - hintY);
        }

        static void Place(RectTransform rt, float y, float x = 0f) => rt.anchoredPosition = new Vector2(x, y);

        // ---------------------------------------------------------------- building blocks

        static GameObject MakeImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static TextMeshProUGUI MakeText(string name, Transform parent, TMP_FontAsset font, string text, float size,
            Color color, Vector2 pos, Vector2 box, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            var rt = t.rectTransform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            return t;
        }

        /// <summary>A purple pill button (sprite-swap on hover/press), like the battle's Return to Guild button.</summary>
        static Button MakeButton(PauseMenuStyle style, Transform parent, TMP_FontAsset font, string label, Action onClick)
        {
            bool sprites = style != null && style.buttonNormal != null;
            GameObject go = MakeImage(label + " Button", parent, sprites ? Color.white : new Color(0.3f, 0.18f, 0.42f, 1f));
            var img = go.GetComponent<Image>();
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(320f, 68f);

            var b = go.AddComponent<Button>();
            b.targetGraphic = img;
            if (sprites)
            {
                img.sprite = style.buttonNormal;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 0.5f;
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState
                {
                    highlightedSprite = style.buttonHover,
                    selectedSprite = style.buttonHover,
                    pressedSprite = style.buttonPressed,
                    disabledSprite = style.buttonDisabled,
                };
            }
            else go.AddComponent<Outline>().effectColor = Gold;

            MakeText("Label", go.transform, font, label, 30f, ButtonText, new Vector2(0f, 2f), rt.sizeDelta);
            b.onClick.AddListener(() => onClick());
            UIClickSound.Hook(b);
            return b;
        }

        static Slider MakeSlider(Transform parent, TMP_FontAsset font, string label, float value, Action<float> onChange,
            out TextMeshProUGUI labelText)
        {
            labelText = MakeText(label + " Label", parent, font, label, 28f, Color.white, Vector2.zero, new Vector2(140f, 44f),
                TextAlignmentOptions.MidlineLeft);

            var go = new GameObject(label + " Slider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(280f, 24f);

            GameObject track = MakeImage("Track", go.transform, TrackColor);
            Stretch(track.GetComponent<RectTransform>());
            track.AddComponent<Outline>().effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.6f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            Stretch((RectTransform)fillArea.transform);
            GameObject fill = MakeImage("Fill", fillArea.transform, Gold);
            var fillRt = fill.GetComponent<RectTransform>();
            Stretch(fillRt);

            var handleArea = new GameObject("Handle Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            var handleAreaRt = (RectTransform)handleArea.transform;
            Stretch(handleAreaRt);
            handleAreaRt.offsetMin = new Vector2(10f, 0f);
            handleAreaRt.offsetMax = new Vector2(-10f, 0f);
            GameObject handle = MakeImage("Handle", handleArea.transform, new Color(1f, 0.92f, 0.7f, 1f));
            var handleRt = handle.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(20f, 38f);
            handle.AddComponent<Outline>().effectColor = TrackColor;

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v => onChange(v));
            return slider;
        }
    }

    /// <summary>
    /// Saved volume settings (PlayerPrefs), applied as soon as the game starts.
    /// Master scales every sound (AudioListener.volume); Music sets the background music player.
    /// </summary>
    public static class GameAudioSettings
    {
        const string MasterKey = "volume.master", MusicKey = "volume.music";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Apply()
        {
            AudioListener.volume = Master;
            if (PlayerPrefs.HasKey(MusicKey)) MusicPlayer.Volume = Music;
        }

        public static float Master
        {
            get => PlayerPrefs.GetFloat(MasterKey, 1f);
            set
            {
                value = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MasterKey, value);
                AudioListener.volume = value;
            }
        }

        public static float Music
        {
            get => PlayerPrefs.GetFloat(MusicKey, MusicPlayer.Volume);
            set
            {
                value = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicKey, value);
                MusicPlayer.Volume = value;
            }
        }
    }
}
