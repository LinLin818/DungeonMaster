using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Gold counter (coin icon + number) in the top-left corner of every Prologue scene.
// It creates itself when the game starts and stays across scene loads: no scene setup needed.
// Setup: put coin-icon.png (Texture Type: Sprite) inside any folder named Resources.
public sealed class GoldHUD : MonoBehaviour
{
    const string CoinSpritePath = "coin-icon";   // file name inside a Resources folder, no extension
    const string ShowInScenesStartingWith = "Prologue";
    const int SortOrder = 60;                    // above the map (50), below the black fade (100)

    static GoldHUD instance;

    Canvas canvas;
    TMP_Text label;
    int shown = int.MinValue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        var go = new GameObject("Gold HUD");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GoldHUD>();
    }

    void Awake()
    {
        Build();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Needed when "Enter Play Mode Options" skips the domain reload.
    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    void Start() => OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (this == null) return;
        canvas.enabled = scene.name.StartsWith(ShowInScenesStartingWith);
    }

    void Update()
    {
        int gold = ProloguePurse.Current.Gold;
        if (gold == shown) return;
        shown = gold;
        label.text = gold.ToString();
    }

    void Build()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortOrder;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Coin icon, top-left corner
        var iconGo = new GameObject("Coin", typeof(RectTransform), typeof(Image));
        var icon = (RectTransform)iconGo.transform;
        icon.SetParent(transform, false);
        icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0f, 1f);
        icon.anchoredPosition = new Vector2(30f, -24f);
        icon.sizeDelta = new Vector2(72f, 72f);
        var img = iconGo.GetComponent<Image>();
        img.sprite = Resources.Load<Sprite>(CoinSpritePath);
        img.preserveAspect = true;
        img.raycastTarget = false;
        if (img.sprite == null)
        {
            img.color = new Color(0.95f, 0.76f, 0.2f); // plain gold square until the sprite is found
            Debug.LogWarning($"GoldHUD: no sprite at Resources/{CoinSpritePath}. Put coin-icon.png in a Resources folder.");
        }

        // Gold number, right of the coin
        var textGo = new GameObject("Gold", typeof(RectTransform));
        var text = (RectTransform)textGo.transform;
        text.SetParent(transform, false);
        text.anchorMin = text.anchorMax = text.pivot = new Vector2(0f, 1f);
        text.anchoredPosition = new Vector2(114f, -24f);
        text.sizeDelta = new Vector2(240f, 72f);
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        var style = Resources.Load<CardGame.PauseMenuStyle>(CardGame.PauseMenuStyle.ResourcePath);
        if (style != null && style.font != null) tmp.font = style.font; // overworld pixel font
        tmp.fontSize = 48f;
        tmp.color = new Color(1f, 0.89f, 0.54f);
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.outlineWidth = 0.2f;
        tmp.outlineColor = new Color32(26, 13, 6, 255);
        tmp.raycastTarget = false;
        label = tmp;
    }
}