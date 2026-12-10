using System;
using CardGame;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// "Choose a profile" panel opened by the main menu's START button (MainMenuController).
/// One row per save slot: CONTINUE (or NEW GAME for an empty slot) and DELETE (click twice to confirm).
/// Built in code with the pause menu's font and buttons (Resources/PauseMenuStyle). Esc or BACK closes it.
/// </summary>
public class ProfileMenu : MonoBehaviour
{
    static readonly Color Shade = new Color(0.06f, 0.04f, 0.09f, 0.88f);
    static readonly Color PanelColor = new Color(0.17f, 0.1f, 0.24f, 0.98f);
    static readonly Color RowColor = new Color(0.1f, 0.06f, 0.15f, 1f);
    static readonly Color Gold = new Color(0.93f, 0.76f, 0.33f, 1f);
    static readonly Color ButtonText = new Color(1f, 0.8f, 0.38f, 1f);
    static readonly Color Dim = new Color(0.62f, 0.56f, 0.7f, 1f);
    static readonly Color Warn = new Color(1f, 0.5f, 0.45f, 1f);

    static ProfileMenu open;

    string firstScene;
    PauseMenuStyle style;
    Row[] rows;
    int confirmDelete = -1;

    class Row
    {
        public TextMeshProUGUI title, details, last;
        public TextMeshProUGUI playLabel, deleteLabel;
        public GameObject deleteButton;
    }

    /// <summary>Shows the profile list. <paramref name="newGameScene"/> is where a new game starts.</summary>
    public static void Open(string newGameScene)
    {
        if (open != null) return;
        var go = new GameObject("Profile Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        open = go.AddComponent<ProfileMenu>();
        open.firstScene = newGameScene;
        open.Build();
        open.RefreshRows();
    }

    void OnDestroy()
    {
        if (open == this) open = null;
    }

    void Update()
    {
        Keyboard k = Keyboard.current;
        if (k != null && k.escapeKey.wasPressedThisFrame) Close();
    }

    void Close()
    {
        UIClickSound.Play();
        Destroy(gameObject);
    }

    void Play(int slot)
    {
        if (SaveProfiles.Exists(slot)) SaveProfiles.Continue(slot, firstScene);
        else SaveProfiles.StartNew(slot, firstScene);
    }

    void DeleteClicked(int slot)
    {
        if (confirmDelete != slot)
        {
            confirmDelete = slot; // first click: ask
        }
        else
        {
            SaveProfiles.Delete(slot);
            confirmDelete = -1;
        }
        RefreshRows();
    }

    void RefreshRows()
    {
        for (int i = 0; i < rows.Length; i++)
        {
            Row r = rows[i];
            SaveProfiles.Summary s = SaveProfiles.Read(i);
            r.title.text = $"PROFILE {i + 1}";
            if (s.exists)
            {
                string deck = s.deckElement != null ? $"{s.deckElement.ToUpper()} DECK, {s.deckSize} CARDS" : "NO DECK YET";
                r.details.text = $"{deck}   ·   {s.gold} GOLD   ·   LEVELS {s.levelsBeaten}/{LevelProgress.LevelCount}";
                r.details.color = Color.white;
                r.last.text = $"LAST: {PlaceName(s.scene)}   ·   {s.savedAt.ToUpper()}";
                r.playLabel.text = "CONTINUE";
            }
            else
            {
                r.details.text = "EMPTY";
                r.details.color = Dim;
                r.last.text = "";
                r.playLabel.text = "NEW GAME";
            }
            r.deleteButton.SetActive(s.exists);
            bool asking = confirmDelete == i;
            r.deleteLabel.text = asking ? "SURE?" : "DELETE";
            r.deleteLabel.color = asking ? Warn : ButtonText;
        }
    }

    static string PlaceName(string scene) => scene switch
    {
        "PrologueHome" => "HOME",
        "PrologueBurgerShop" => "BURGER SHOP",
        "PrologueGuild" => "GUILD",
        "PrologueCardShop" => "CARD SHOP",
        "PrologueDungeon" => "DUNGEON",
        _ => scene.Replace("Prologue", "").ToUpper(),
    };

    // ---------------------------------------------------------------- building

    void Build()
    {
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        style = Resources.Load<PauseMenuStyle>(PauseMenuStyle.ResourcePath);

        GameObject shade = MakeImage("Shade", transform, Shade);
        var shadeRt = (RectTransform)shade.transform;
        shadeRt.anchorMin = Vector2.zero;
        shadeRt.anchorMax = Vector2.one;
        shadeRt.offsetMin = shadeRt.offsetMax = Vector2.zero;

        GameObject panelGo = MakeImage("Panel", shade.transform, PanelColor);
        var panel = (RectTransform)panelGo.transform;
        panel.sizeDelta = new Vector2(1200f, 820f);
        AddGoldOutline(panelGo, 4f);

        MakeText(panel, "CHOOSE A PROFILE", 60f, Gold, TextAlignmentOptions.Center, new Vector2(0f, 340f), new Vector2(1000f, 80f));

        rows = new Row[SaveProfiles.SlotCount];
        for (int i = 0; i < rows.Length; i++)
            rows[i] = MakeRow(panel, i, new Vector2(0f, 175f - i * 185f));

        Button back = MakeButton(panel, "BACK", new Vector2(240f, 64f), 30f, Close, out _);
        ((RectTransform)back.transform).anchoredPosition = new Vector2(0f, -345f);
    }

    Row MakeRow(Transform parent, int slot, Vector2 pos)
    {
        var r = new Row();
        GameObject rowGo = MakeImage($"Profile {slot + 1}", parent, RowColor);
        var rt = (RectTransform)rowGo.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(1080f, 160f);
        AddGoldOutline(rowGo, 2f);

        r.title = MakeText(rt, "", 40f, Gold, TextAlignmentOptions.Left, new Vector2(-235f, 42f), new Vector2(560f, 50f));
        r.details = MakeText(rt, "", 26f, Color.white, TextAlignmentOptions.Left, new Vector2(-235f, -6f), new Vector2(560f, 40f));
        r.last = MakeText(rt, "", 22f, Dim, TextAlignmentOptions.Left, new Vector2(-235f, -46f), new Vector2(560f, 34f));

        Button play = MakeButton(rt, "CONTINUE", new Vector2(240f, 64f), 28f, () => Play(slot), out r.playLabel);
        ((RectTransform)play.transform).anchoredPosition = new Vector2(205f, 0f);
        Button delete = MakeButton(rt, "DELETE", new Vector2(170f, 64f), 26f, () => DeleteClicked(slot), out r.deleteLabel);
        ((RectTransform)delete.transform).anchoredPosition = new Vector2(430f, 0f);
        r.deleteButton = delete.gameObject;
        return r;
    }

    static void AddGoldOutline(GameObject go, float width)
    {
        foreach (Vector2 d in new[] { new Vector2(width, -width), new Vector2(-width, width) })
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = Gold;
            o.effectDistance = d;
        }
    }

    static GameObject MakeImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        return go;
    }

    TextMeshProUGUI MakeText(Transform parent, string text, float size, Color color, TextAlignmentOptions align, Vector2 pos, Vector2 box)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (style != null && style.font != null) t.font = style.font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.rectTransform.anchoredPosition = pos;
        t.rectTransform.sizeDelta = box;
        return t;
    }

    Button MakeButton(Transform parent, string label, Vector2 size, float fontSize, Action onClick, out TextMeshProUGUI text)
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
        text = MakeText(go.transform, label, fontSize, ButtonText, TextAlignmentOptions.Center, new Vector2(0f, 2f), size);
        b.onClick.AddListener(() => onClick());
        UIClickSound.Hook(b);
        return b;
    }
}
