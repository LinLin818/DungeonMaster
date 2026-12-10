using System;
using System.Collections.Generic;
using System.Linq;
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
    /// Deck editor for the overworld (scenes whose name starts with "Prologue") once you own a starter deck.
    /// Open it with Tab or the DECK button under the gold counter; close it with Tab, Esc or DONE.
    ///
    /// Shows every card you own. For each one, - takes a copy out of your battle deck (you keep it) and
    /// + puts an owned copy back in. The deck can't go below ProloguePurse.MinDeckSize cards.
    /// Hover a card to see it large on the left.
    ///
    /// It creates itself when the game starts and stays across scenes, so no scene setup is needed.
    /// Font and button sprites come from Resources/PauseMenuStyle; stat numbers from Resources/CardStatNumbers.
    /// </summary>
    public class DeckEditor : MonoBehaviour
    {
        const string SceneMustStartWith = "Prologue";
        const float TileScale = 2f, PreviewScale = 4f;
        static readonly Vector2 CardArtSize = new Vector2(82f, 120f);

        static readonly Color Shade = new Color(0.06f, 0.04f, 0.09f, 0.9f);
        static readonly Color PanelColor = new Color(0.17f, 0.1f, 0.24f, 0.98f);
        static readonly Color Gold = new Color(0.93f, 0.76f, 0.33f, 1f);
        static readonly Color ButtonText = new Color(1f, 0.8f, 0.38f, 1f);
        static readonly Color Dim = new Color(0.62f, 0.56f, 0.7f, 1f);
        static readonly Color Warn = new Color(1f, 0.5f, 0.45f, 1f);

        static DeckEditor instance;

        public static bool IsOpen { get; private set; }

        PauseMenuStyle style;
        TMP_FontAsset font;
        Canvas canvas;
        GameObject deckButton, root;
        RectTransform grid;
        TextMeshProUGUI summary, message;
        Image preview;
        readonly List<Tile> tiles = new List<Tile>();

        class Tile
        {
            public CardData card;
            public CanvasGroup group;
            public TextMeshProUGUI count;
            public Button minus, plus;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void CreateOnStart()
        {
            IsOpen = false;
            var go = new GameObject("Deck Editor", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(go);
            instance = go.AddComponent<DeckEditor>();
        }

        void Awake()
        {
            canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400; // above the map (50) and gold counter (60), below the pause menu (500)
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            style = Resources.Load<PauseMenuStyle>(PauseMenuStyle.ResourcePath);
            font = style ? style.font : null;
            BuildDeckButton();
            BuildEditor();
            root.SetActive(false);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (instance == this) instance = null;
            IsOpen = false;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Close();
        }

        static bool Available =>
            SceneManager.GetActiveScene().name.StartsWith(SceneMustStartWith) && ProloguePurse.Current.HasStarterDeck;

        void Update()
        {
            bool available = Available;
            if (deckButton.activeSelf != (available && !IsOpen)) deckButton.SetActive(available && !IsOpen);
            if (!available) { if (IsOpen) Close(); return; }

            Keyboard k = Keyboard.current;
            if (k == null || PauseMenu.IsPaused) return;
            if (k.tabKey.wasPressedThisFrame) { if (IsOpen) Close(); else Open(); }
            else if (IsOpen && k.escapeKey.wasPressedThisFrame) Close();
        }

        public void Open()
        {
            if (IsOpen || !Available) return;
            IsOpen = true;
            EnsureEventSystem();
            RebuildTiles();
            message.text = "";
            root.SetActive(true);
            UIClickSound.Play();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            root.SetActive(false);
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem (added by DeckEditor)", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        // ---------------------------------------------------------------- building

        void BuildDeckButton()
        {
            Button b = MakeButton(transform, "DECK [TAB]", new Vector2(220f, 56f), 24f, Open);
            deckButton = b.gameObject;
            var rt = (RectTransform)deckButton.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(30f, -108f); // under the gold counter
            deckButton.SetActive(false);
        }

        void BuildEditor()
        {
            root = MakeImage("Shade", transform, Shade);
            Stretch((RectTransform)root.transform);

            GameObject panelGo = MakeImage("Panel", root.transform, PanelColor);
            var panel = (RectTransform)panelGo.transform;
            panel.sizeDelta = new Vector2(1780f, 980f);
            foreach (Vector2 d in new[] { new Vector2(4f, -4f), new Vector2(-4f, 4f) })
            {
                var o = panelGo.AddComponent<Outline>();
                o.effectColor = Gold;
                o.effectDistance = d;
            }

            MakeText(panel, "EDIT DECK", 64f, Gold, new Vector2(0f, 430f), new Vector2(900f, 80f));
            summary = MakeText(panel, "", 30f, Color.white, new Vector2(0f, 372f), new Vector2(1400f, 44f));

            // Large preview of the hovered card on the left
            GameObject frame = MakeImage("Preview Frame", panel, new Color(0.09f, 0.05f, 0.13f, 1f));
            var frameRt = (RectTransform)frame.transform;
            frameRt.anchoredPosition = new Vector2(-640f, -10f);
            frameRt.sizeDelta = CardArtSize * PreviewScale + new Vector2(24f, 24f);
            frame.AddComponent<Outline>().effectColor = Gold;
            preview = MakeImage("Preview", frame.transform, Color.white).GetComponent<Image>();
            ((RectTransform)preview.transform).sizeDelta = CardArtSize * PreviewScale;
            preview.raycastTarget = false;
            MakeText(panel, "HOVER A CARD TO VIEW IT", 22f, Dim, new Vector2(-640f, -290f), new Vector2(400f, 32f));

            var gridGo = new GameObject("Grid", typeof(RectTransform));
            grid = (RectTransform)gridGo.transform;
            grid.SetParent(panel, false);
            grid.anchoredPosition = new Vector2(190f, 0f);

            message = MakeText(panel, "", 26f, Warn, new Vector2(190f, -362f), new Vector2(1200f, 40f));
            Button done = MakeButton(panel, "DONE", new Vector2(300f, 68f), 30f, Close);
            ((RectTransform)done.transform).anchoredPosition = new Vector2(190f, -425f);
            MakeText(panel, "TAB OR ESC TO CLOSE", 22f, Dim, new Vector2(-640f, -425f), new Vector2(400f, 32f));
        }

        void RebuildTiles()
        {
            foreach (Transform child in grid) Destroy(child.gameObject);
            tiles.Clear();

            ProloguePurse purse = ProloguePurse.Current;
            List<CardData> cards = purse.OwnedCards
                .OrderBy(c => c.type == CardType.Servant ? 0 : c.type == CardType.Spell ? 1 : 2)
                .ThenBy(c => c.cost).ThenBy(c => c.cardName).ToList();

            const int columns = 6;
            const float stepX = 188f, stepY = 330f;
            int rows = Mathf.CeilToInt(cards.Count / (float)columns);
            for (int i = 0; i < cards.Count; i++)
            {
                int col = i % columns, row = i / columns;
                int inRow = Mathf.Min(columns, cards.Count - row * columns);
                float x = (col - (inRow - 1) / 2f) * stepX;
                float y = ((rows - 1) / 2f - row) * stepY + 30f;
                tiles.Add(MakeTile(cards[i], new Vector2(x, y)));
            }
            if (cards.Count > 0) ShowPreview(cards[0]);
            RefreshTiles();
        }

        Tile MakeTile(CardData card, Vector2 pos)
        {
            var t = new Tile { card = card };
            var go = new GameObject(card.cardName, typeof(RectTransform), typeof(CanvasGroup));
            var rt = (RectTransform)go.transform;
            rt.SetParent(grid, false);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(170f, 320f);
            t.group = go.GetComponent<CanvasGroup>();

            Image art = MakeCardImage(rt, card, TileScale);
            ((RectTransform)art.transform).anchoredPosition = new Vector2(0f, 38f);
            art.raycastTarget = true;
            art.gameObject.AddComponent<HoverRelay>().onEnter = () => ShowPreview(card);

            t.count = MakeText(rt, "", 22f, Color.white, new Vector2(0f, -100f), new Vector2(170f, 30f));
            t.minus = MakeButton(rt, "-", new Vector2(64f, 44f), 34f, () => Change(card, -1));
            ((RectTransform)t.minus.transform).anchoredPosition = new Vector2(-42f, -140f);
            t.plus = MakeButton(rt, "+", new Vector2(64f, 44f), 34f, () => Change(card, +1));
            ((RectTransform)t.plus.transform).anchoredPosition = new Vector2(42f, -140f);
            return t;
        }

        void Change(CardData card, int delta)
        {
            ProloguePurse purse = ProloguePurse.Current;
            bool ok = delta < 0 ? purse.RemoveFromDeck(card) : purse.AddToDeck(card);
            if (!ok && delta < 0 && purse.DeckSize <= ProloguePurse.MinDeckSize)
                message.text = $"YOUR DECK NEEDS AT LEAST {ProloguePurse.MinDeckSize} CARDS.";
            else
                message.text = "";
            ShowPreview(card);
            RefreshTiles();
        }

        void RefreshTiles()
        {
            ProloguePurse purse = ProloguePurse.Current;
            summary.text = $"{purse.DeckElement?.ToUpper()} DECK: {purse.DeckSize} CARDS   (AT LEAST {ProloguePurse.MinDeckSize})";
            foreach (Tile t in tiles)
            {
                int inDeck = purse.DeckCopies(t.card), owned = purse.CardCopies(t.card);
                t.count.text = $"IN DECK {inDeck}/{owned}";
                t.count.color = inDeck == 0 ? Dim : Color.white;
                t.group.alpha = inDeck == 0 ? 0.45f : 1f;
                t.minus.interactable = inDeck > 0 && purse.DeckSize > ProloguePurse.MinDeckSize;
                t.plus.interactable = inDeck < owned;
            }
        }

        void ShowPreview(CardData card)
        {
            foreach (Transform child in preview.transform) Destroy(child.gameObject);
            preview.sprite = card.baseSprite ? card.baseSprite : card.artwork;
            preview.preserveAspect = true;
            AddStatDigits(preview.rectTransform, card, PreviewScale);
        }

        // ---------------------------------------------------------------- card art

        Image MakeCardImage(Transform parent, CardData card, float scale)
        {
            Image img = MakeImage("Card", parent, Color.white).GetComponent<Image>();
            img.sprite = card.baseSprite ? card.baseSprite : card.artwork;
            img.preserveAspect = true;
            ((RectTransform)img.transform).sizeDelta = CardArtSize * scale;
            AddStatDigits(img.rectTransform, card, scale);
            return img;
        }

        /// <summary>Cost, ATK and HP numbers drawn in the boxes printed on the *_Base art (as in battle).</summary>
        static void AddStatDigits(RectTransform cardRt, CardData card, float scale) =>
            CardView.AddPrintedStatDigits(cardRt, card, scale);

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

        TextMeshProUGUI MakeText(Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            t.rectTransform.anchoredPosition = pos;
            t.rectTransform.sizeDelta = box;
            return t;
        }

        /// <summary>Purple pill button (sprite-swap), like the pause menu's.</summary>
        Button MakeButton(Transform parent, string label, Vector2 size, float fontSize, Action onClick)
        {
            bool sprites = style != null && style.buttonNormal != null;
            GameObject go = MakeImage(label + " Button", parent, sprites ? Color.white : new Color(0.3f, 0.18f, 0.42f, 1f));
            var img = go.GetComponent<Image>();
            ((RectTransform)go.transform).sizeDelta = size;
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
                    selectedSprite = style.buttonNormal,
                    pressedSprite = style.buttonPressed,
                    disabledSprite = style.buttonDisabled,
                };
            }
            TextMeshProUGUI t = MakeText(go.transform, label, fontSize, ButtonText, new Vector2(0f, 2f), size);
            b.onClick.AddListener(() => onClick());
            UIClickSound.Hook(b);
            return b;
        }

        /// <summary>Calls onEnter when the pointer moves over this UI element.</summary>
        class HoverRelay : MonoBehaviour, IPointerEnterHandler
        {
            public Action onEnter;
            public void OnPointerEnter(PointerEventData e) => onEnter?.Invoke();
        }
    }
}
