using System;
using System.Collections.Generic;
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

        public Offer(string name, string details, int price, CardData card = null)
        {
            Name = name;
            Details = details;
            Price = price;
            Card = card;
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

        const int columns = 3;
        int rows = Mathf.Max(1, Mathf.CeilToInt(offers.Count / (float)columns));
        float rowHeight = .66f / rows;
        for (int i = 0; i < offers.Count; i++)
        {
            Offer offer = offers[i];
            float x = .04f + (i % columns) * (.935f / columns);
            float top = .83f - (i / columns) * rowHeight;
            RectTransform tile = Box(panel, offer.Name,
                new Vector2(x, top - rowHeight + .02f), new Vector2(x + .875f / columns, top));
            Fill(tile, tileColor);

            if (cardShop)
            {
                CardData card = offer.Card;
                Sprite cardFace = card.baseSprite != null ? card.baseSprite : card.artwork;
                RectTransform picture = Box(tile, "Card Preview", new Vector2(.02f, .04f), new Vector2(.30f, .96f));
                Image image = Fill(picture, cardFace != null ? Color.white : card.artColor);
                image.sprite = cardFace;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            float textLeft = cardShop ? .32f : .07f;
            Label(tile, offer.Name, 19, speakerStyle, TextAlignmentOptions.Left, textLeft, .62f, .97f, .96f);
            Label(tile, offer.Details, 14, dialogueStyle, TextAlignmentOptions.Left, textLeft, .39f, .97f, .61f);
            buttons[i] = MakeButton(tile, "", textLeft, .07f, .95f, .34f, 15, () => onBuy(offer));
            prices[i] = buttons[i].GetComponentInChildren<TMP_Text>();
        }

        SetOpen(false);
    }

    public void SetOpen(bool open) => root.gameObject.SetActive(open);

    public void Refresh(ProloguePurse purse, string message)
    {
        wallet.text = $"{purse.Gold} gold";
        status.text = message;
        for (int i = 0; i < offers.Count; i++)
        {
            Offer offer = offers[i];
            bool owned = offer.Card != null && purse.Owns(offer.Card);
            bool selected = owned && string.Equals(purse.DeckElement, offer.Card.element, StringComparison.OrdinalIgnoreCase);
            prices[i].text = owned ? (selected ? "Equipped" : "Use deck") : $"Buy - {offer.Price} gold";
            buttons[i].interactable = !selected;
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