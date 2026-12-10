using System;
using System.Collections.Generic;
using System.Linq;
using CardGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Both merchants use the existing prologue Canvas and EventSystem.
public sealed class PrologueShopMenu
{
    public sealed class Offer
    {
        public readonly string Name;
        public readonly string Details;
        public readonly int Price;
        public readonly CardData Card;
        public readonly Sprite FoodSprite;
        public readonly PrologueMeal Food;

        public Offer(string name, string details, int price, CardData card = null, Sprite foodSprite = null)
        {
            Name = name;
            Details = details;
            Price = price;
            Card = card;
            FoodSprite = foodSprite;
        }

        public Offer(PrologueMeal food, Sprite sprite)
            : this(MealBuff.For(food).Name, MealBuff.For(food).Description, MealBuff.For(food).Price, foodSprite: sprite)
        {
            Food = food;
        }
    }

    readonly RectTransform root;
    readonly TMP_Text wallet;
    readonly TMP_Text status;
    readonly TMP_Text[] prices;
    readonly Button[] buttons;
    readonly IReadOnlyList<Offer> offers;
    readonly TMP_Text buttonLabelStyle;
    readonly Button buttonStyle;

    // Card shop with cards of several elements: one tab per element (FIRE / WATER / GRASS).
    readonly RectTransform[] tiles;
    readonly string[] tileTab;                       // element tab of each tile (null = always shown)
    readonly List<(string element, TMP_Text label)> tabs = new();

    public bool IsOpen => root.gameObject.activeSelf;

    public PrologueShopMenu(GameObject dialoguePanel, TMP_Text speakerStyle, TMP_Text dialogueStyle,
        Button buttonStyle, string title,
        IReadOnlyList<Offer> offers, bool cardShop, Action onClose, Action<Offer> onBuy)
    {
        this.offers = offers;
        this.buttonStyle = buttonStyle;
        buttonLabelStyle = buttonStyle.GetComponentInChildren<TMP_Text>(true);
        prices = new TMP_Text[offers.Count];
        buttons = new Button[offers.Count];
        tiles = new RectTransform[offers.Count];
        tileTab = new string[offers.Count];

        Canvas canvas = dialoguePanel.GetComponentInParent<Canvas>();
        Image dialogueBackground = dialoguePanel.GetComponent<Image>();
        Outline dialogueOutline = dialoguePanel.GetComponent<Outline>();
        root = Box(canvas.transform, title, Vector2.zero, Vector2.one);
        Fill(root, new Color32(12, 8, 15, 155));
        float marginY = cardShop ? .10f : .25f;
        RectTransform panel = Box(root, "Shop Panel",
            new Vector2(.1f, marginY), new Vector2(.9f, 1f - marginY));
        Fill(panel, dialogueBackground.color);
        MatchOutline(panel, dialogueOutline);
        Color tileColor = Color.Lerp(dialogueBackground.color, speakerStyle.color, .10f);
        tileColor.a = 1f;

        Label(panel, title, 29, speakerStyle, TextAlignmentOptions.Left, .04f, .85f, .58f, .97f);
        wallet = Label(panel, "", 21, speakerStyle, TextAlignmentOptions.Right, .59f, .86f, .80f, .96f);
        MakeButton(panel, "Close", .83f, .87f, .96f, .95f, 16, onClose);
        status = Label(panel, "", 17, dialogueStyle, TextAlignmentOptions.Left, .04f, .025f, .96f, .14f);
        status.textWrappingMode = TextWrappingModes.Normal;

        // Bought cards of more than one element -> element tabs, each laid out as its own page.
        var slotInPage = new int[offers.Count];
        var pageSize = new Dictionary<string, int>();
        for (int i = 0; i < offers.Count; i++)
        {
            CardData c = offers[i].Card;
            tileTab[i] = cardShop && c != null && offers[i].Price > 0 && !string.IsNullOrEmpty(c.element) ? c.element : null;
            string key = tileTab[i] ?? "";
            pageSize.TryGetValue(key, out int n);
            slotInPage[i] = n;
            pageSize[key] = n + 1;
        }
        bool useTabs = pageSize.Keys.Count(k => k != "") > 1;
        if (!useTabs)
            for (int i = 0; i < offers.Count; i++) { tileTab[i] = null; slotInPage[i] = i; }
        else
        {
            int t = 0;
            foreach (string element in pageSize.Keys.Where(k => k != ""))
            {
                string e = element;
                float left = .04f + t++ * .15f;
                Button tab = MakeButton(panel, e.ToUpper(), left, .765f, left + .14f, .835f, 16, () => ShowTab(e));
                tabs.Add((e, tab.GetComponentInChildren<TMP_Text>()));
            }
        }

        const int columns = 3;
        int perPage = useTabs ? pageSize.Where(p => p.Key != "").Max(p => p.Value) : offers.Count;
        int rows = Mathf.Max(1, Mathf.CeilToInt(perPage / (float)columns));
        float gridTop = useTabs ? .74f : .83f;
        float rowHeight = (useTabs ? .57f : .66f) / rows;
        for (int i = 0; i < offers.Count; i++)
        {
            Offer offer = offers[i];
            int slot = slotInPage[i];
            float x = .04f + (slot % columns) * (.935f / columns);
            float top = gridTop - (slot / columns) * rowHeight;
            RectTransform tile = Box(panel, offer.Name,
                new Vector2(x, top - rowHeight + .02f), new Vector2(x + .875f / columns, top));
            Fill(tile, tileColor);
            tiles[i] = tile;

            bool starterChoice = offer.Card != null && offer.Price == 0;
            if (cardShop)
            {
                CardData card = offer.Card;
                Sprite cardFace = card.baseSprite != null ? card.baseSprite : card.artwork;
                RectTransform picture = starterChoice
                    ? Box(tile, "Card Preview", new Vector2(.17f, .35f), new Vector2(.83f, .81f))
                    : Box(tile, "Card Preview", new Vector2(.02f, .04f), new Vector2(.30f, .96f));
                Image image = Fill(picture, cardFace != null ? Color.white : card.artColor);
                image.sprite = cardFace;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            else if (offer.FoodSprite != null)
            {
                RectTransform picture = Box(tile, "Food Preview", new Vector2(.03f, .39f), new Vector2(.32f, .95f));
                Image image = Fill(picture, Color.white);
                image.sprite = offer.FoodSprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            if (starterChoice)
            {
                Label(tile, offer.Name, 22, speakerStyle, TextAlignmentOptions.Center, .05f, .82f, .95f, .97f);
                Label(tile, offer.Details, 16, dialogueStyle, TextAlignmentOptions.Center, .05f, .19f, .95f, .34f);
                buttons[i] = MakeButton(tile, "", .10f, .045f, .90f, .17f, 17, () => onBuy(offer));
            }
            else
            {
                float textLeft = cardShop ? .32f : offer.FoodSprite != null ? .35f : .07f;
                Label(tile, offer.Name, 19, speakerStyle, TextAlignmentOptions.Left, textLeft, .62f, .97f, .96f);
                TMP_Text detail = Label(tile, offer.Details, 14, dialogueStyle, TextAlignmentOptions.Left, textLeft, .38f, .97f, .62f);
                if (!cardShop) detail.textWrappingMode = TextWrappingModes.Normal;
                buttons[i] = MakeButton(tile, "", cardShop ? textLeft : .07f, .07f, .95f, .34f, 15, () => onBuy(offer));
            }
            prices[i] = buttons[i].GetComponentInChildren<TMP_Text>();
        }

        if (useTabs) ShowTab(tabs[0].element);
        SetOpen(false);
    }

    public void SetOpen(bool open) => root.gameObject.SetActive(open);

    /// <summary>Card shop: shows only the cards of <paramref name="element"/> (falls back to the first tab).</summary>
    public void ShowTab(string element)
    {
        if (tabs.Count == 0) return;
        if (element == null || !tabs.Exists(t => t.element == element)) element = tabs[0].element;
        for (int i = 0; i < tiles.Length; i++)
            tiles[i].gameObject.SetActive(tileTab[i] == null || tileTab[i] == element);
        foreach (var (e, label) in tabs)
            label.text = e == element ? $"> {e.ToUpper()} <" : e.ToUpper();
    }

    public void Remove()
    {
        SetOpen(false);
        UnityEngine.Object.Destroy(root.gameObject);
    }

    public void Refresh(ProloguePurse purse, string message)
    {
        wallet.text = $"{purse.Gold} gold";
        status.text = message;
        for (int i = 0; i < offers.Count; i++)
        {
            Offer offer = offers[i];
            if (offer.Card != null && offer.Price == 0)
            {
                prices[i].text = "Choose - Free";
                continue;
            }
            int owned = offer.Card != null ? purse.CardCopies(offer.Card) : 0;
            bool full = owned >= ProloguePurse.MaxCardCopies;
            string requirement = purse.MealRequirement(offer.Food);
            string buy = owned == 1 ? "Buy 2nd copy" : "Buy";
            prices[i].text = requirement ?? (full ? "Owned 2/2" : $"{buy} - {offer.Price} gold");
            buttons[i].interactable = !full && requirement == null;
        }
    }

    Button MakeButton(Transform parent, string text, float left, float bottom, float right, float top,
        float fontSize, Action onClick)
    {
        RectTransform rect = Box(parent, "Button", new Vector2(left, bottom), new Vector2(right, top));
        Image image = Fill(rect, buttonStyle.image.color);
        MatchOutline(rect, buttonStyle.GetComponent<Outline>());
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = buttonStyle.transition;
        button.colors = buttonStyle.colors;
        button.onClick.AddListener(() => onClick());
        UIClickSound.Hook(button);
        Label(rect, text, fontSize, buttonLabelStyle, TextAlignmentOptions.Center, .035f, 0, .965f, 1);
        return button;
    }

    static TMP_Text Label(Transform parent, string text, float size, TMP_Text style, TextAlignmentOptions alignment,
        float left, float bottom, float right, float top)
    {
        RectTransform rect = Box(parent, "Label", new Vector2(left, bottom), new Vector2(right, top));
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = style.font;
        label.fontSharedMaterial = style.fontSharedMaterial;
        label.fontStyle = style.fontStyle;
        label.text = text;
        label.color = style.color;
        label.alignment = alignment;
        label.enableAutoSizing = true;
        label.fontSizeMin = 9;
        label.fontSizeMax = size;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.raycastTarget = false;
        return label;
    }

    static RectTransform Box(Transform parent, string name, Vector2 min, Vector2 max)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    static Image Fill(RectTransform rect, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    static void MatchOutline(RectTransform rect, Outline style)
    {
        if (style == null)
            return;

        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = style.effectColor;
        outline.effectDistance = style.effectDistance;
        outline.useGraphicAlpha = style.useGraphicAlpha;
    }
}
