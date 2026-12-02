using System;
using System.Collections.Generic;
using CardGame;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PrologueStoryController : MonoBehaviour
{
    public enum Chapter
    {
        Home,
        BurgerShop,
        Guild,
        Dungeon,
        CardShop
    }

    struct DialogueLine
    {
        public readonly string Speaker;
        public readonly string Text;

        public DialogueLine(string speaker, string text)
        {
            Speaker = speaker;
            Text = text;
        }
    }

    [Header("Chapter")]
    [SerializeField] Chapter chapter;
    [SerializeField] string nextSceneName;

    [Header("Scene References")]
    [SerializeField] SideScrollerPlayerController player;
    [SerializeField] SceneFadeTransition fadeTransition;
    [SerializeField] GameObject dialoguePanel;
    [SerializeField] TMP_Text speakerText;
    [SerializeField] TMP_Text bodyText;
    [SerializeField] TMP_Text objectiveText;
    [SerializeField] Transform merchant;
    [SerializeField] CardListing[] cardStock;

    [Serializable]
    struct CardListing
    {
        public CardData card;
        [Min(1)] public int price;
    }

    readonly List<DialogueLine> activeLines = new();
    int lineIndex;
    bool dialogueOpen;
    bool chapterComplete;
    bool conversationPlayed;
    bool completeAfterDialogue;
    bool loadAfterDialogue;
    Button continueButton;
    PrologueShopMenu shopMenu;
    TMP_Text merchantSign;
    Camera sceneCamera;

    ProloguePurse Purse => ProloguePurse.Current;
    bool ShopOpen => shopMenu != null && shopMenu.IsOpen;
    bool NearMerchant => merchant != null &&
        Mathf.Abs(player.transform.position.x - merchant.position.x) <= 2f;

    void Start()
    {
        continueButton = dialoguePanel.GetComponentInChildren<Button>(true);
        SetDialogueContentsVisible(false);

        switch (chapter)
        {
            case Chapter.Home:
                ProloguePurse.NewRun();
                objectiveText.text = "GOAL: FIND SOMETHING TO EAT";
                completeAfterDialogue = true;
                BeginDialogue(new[]
                {
                    new DialogueLine("YOU", "I should get some food I'm so hungry."),
                    new DialogueLine("YOU", "The shop is to the right. Press A and D to move. W to jump.")
                });
                break;
            case Chapter.BurgerShop:
                objectiveText.text = "GOAL: ASK THE WORKER FOR A BURGER";
                CreateShop("BURGER SHOP", new PrologueShopMenu.Offer[]
                {
                    new("Bread Roll", "Fresh from the oven", 2),
                    new("Fries", "Crispy and salted", 3),
                    new("Burger", "The house special", 5)
                });
                break;
            case Chapter.Guild:
                objectiveText.text = "GOAL: APPLY FOR WORK AT THE GUILD";
                break;
            case Chapter.CardShop:
                chapterComplete = true;
                objectiveText.text = "GOAL: HEAD EAST TO THE TOWER";
                var offers = new List<PrologueShopMenu.Offer>();
                var catalog = new List<CardData>();
                foreach (CardListing listing in cardStock)
                {
                    CardData card = listing.card;
                    if (card != null)
                    {
                        offers.Add(new(card.cardName, $"{card.element} {card.type}  /  {card.cost} mana", listing.price, card));
                        catalog.Add(card);
                    }
                }
                Purse.SetShopCatalog(catalog);
                CreateShop("TOWER CARD SHOP", offers);
                CreateMerchantSign();
                break;
            case Chapter.Dungeon:
                objectiveText.text = "GOAL: ENTER YOUR FIRST DUNGEON";
                break;
        }
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (dialogueOpen)
        {
            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
            {
                UIClickSound.Play();
                AdvanceDialogue();
            }
            return;
        }

        if (shopMenu == null || loadAfterDialogue)
            return;

        if (ShopOpen)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
                CloseShop();
        }
        else if (keyboard.eKey.wasPressedThisFrame && NearMerchant)
        {
            OpenShop();
        }
    }

    public bool BeginChapterConversation()
    {
        if (conversationPlayed || dialogueOpen || ShopOpen)
            return false;

        conversationPlayed = true;
        switch (chapter)
        {
            case Chapter.BurgerShop:
                OpenShop();
                return true;
            case Chapter.Guild:
                completeAfterDialogue = true;
                BeginDialogue(new[]
                {
                    new DialogueLine("GUILD CLERK", "Looking for work?"),
                    new DialogueLine("YOU", "I need a job. Any job."),
                    new DialogueLine("GUILD CLERK", "Register as a Dungeon Master. Clear a floor and you'll be paid."),
                    new DialogueLine("YOU", "Sign me up!"),
                    new DialogueLine("GUILD CLERK", "Welcome to the guild. The dungeon is to the right."),
                });
                return true;
            case Chapter.Dungeon:
                loadAfterDialogue = true;
                BeginDialogue(new[]
                {
                    new DialogueLine("YOU", "Time to make something of myself. "),
                    new DialogueLine("YOU", "And get a burger.")
                });
                return true;
            default:
                return false;
        }
    }

    public void TryLeaveChapter()
    {
        if (dialogueOpen || ShopOpen)
            return;

        if (chapterComplete)
        {
            fadeTransition.LoadScene(nextSceneName);
            return;
        }

        string reminder = chapter == Chapter.BurgerShop
            ? "I should ask the worker about that burger first."
            : "I should talk to the guild clerk first.";
        BeginDialogue(new[] { new DialogueLine("YOU", reminder) });
    }

    public void AdvanceDialogue()
    {
        if (!dialogueOpen)
            return;

        lineIndex++;
        if (lineIndex < activeLines.Count)
        {
            ShowCurrentLine();
            return;
        }

        dialogueOpen = false;
        speakerText.text = string.Empty;
        bodyText.text = string.Empty;
        SetDialogueContentsVisible(false);
        player.SetMovementEnabled(true);

        if (completeAfterDialogue)
        {
            completeAfterDialogue = false;
            CompleteChapter();
        }

        if (loadAfterDialogue)
        {
            player.SetMovementEnabled(false);
            Purse.PrepareBattle();
            fadeTransition.LoadScene(nextSceneName);
        }
    }

    void CreateShop(string title, IReadOnlyList<PrologueShopMenu.Offer> offers)
    {
        shopMenu = new PrologueShopMenu(dialoguePanel, speakerText, bodyText, continueButton, title, offers,
            chapter == Chapter.CardShop, CloseShop, BuyOffer);
    }

    void CreateMerchantSign()
    {
        sceneCamera = Camera.main;
        if (merchant == null || sceneCamera == null)
            return;

        Canvas canvas = dialoguePanel.GetComponentInParent<Canvas>();
        var sign = new GameObject("Card Shop Sign", typeof(RectTransform));
        sign.transform.SetParent(canvas.transform, false);
        var rect = (RectTransform)sign.transform;
        rect.sizeDelta = new Vector2(145f, 27f);
        merchantSign = sign.AddComponent<TextMeshProUGUI>();
        merchantSign.font = speakerText.font;
        merchantSign.fontSize = 16f;
        merchantSign.color = speakerText.color;
        merchantSign.alignment = TextAlignmentOptions.Center;
        merchantSign.raycastTarget = false;
    }

    void LateUpdate()
    {
        if (merchantSign == null)
            return;

        RectTransform rect = merchantSign.rectTransform;
        rect.gameObject.SetActive(!ShopOpen);
        var parent = (RectTransform)rect.parent;
        Vector3 screen = sceneCamera.WorldToScreenPoint(merchant.position + Vector3.up * 2.6f);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out Vector2 position);
        rect.anchoredPosition = position;
        string label = NearMerchant ? "[E] CARD SHOP" : "CARD SHOP";
        if (merchantSign.text != label)
            merchantSign.text = label;
    }

    void OpenShop()
    {
        string message = chapter == Chapter.BurgerShop
            ? "See what the worker has on the menu."
            : "Buy cards to unlock them for their element deck. Your purchase equips that deck.";
        shopMenu.Refresh(Purse, message);
        shopMenu.SetOpen(true);
        player.SetMovementEnabled(false);
    }

    void CloseShop()
    {
        shopMenu.SetOpen(false);
        player.SetMovementEnabled(true);

        if (chapter == Chapter.BurgerShop && !chapterComplete)
        {
            completeAfterDialogue = true;
            BeginDialogue(new[]
            {
                new DialogueLine("YOU", "Can I have a burger please. "),
                new DialogueLine("BURGER WORKER", "Five gold."),
                new DialogueLine("YOU", "FIVE? I only have 2 copper, could you spot me?"),
                new DialogueLine("BURGER WORKER", "No."),
                new DialogueLine("YOU", "How could I let it get to this. I need to find a job. ")
            });
        }
    }

    void BuyOffer(PrologueShopMenu.Offer offer)
    {
        CardData card = offer.Card;
        string message;
        if (card != null && Purse.Owns(card))
        {
            Purse.SelectDeck(card);
            message = $"{Purse.DeckElement} deck equipped.";
        }
        else if (card != null && Purse.TryBuyCard(card, offer.Price))
        {
            message = $"{offer.Name} added to your {Purse.DeckElement} deck.";
        }
        else if (card == null && Purse.TrySpend(offer.Price))
        {
            CompleteChapter();
            message = $"You bought {offer.Name}. Head east to the guild when you're ready.";
        }
        else
        {
            message = $"You need {offer.Price - Purse.Gold} more gold for {offer.Name}.";
        }

        shopMenu.Refresh(Purse, message);
    }

    void CompleteChapter()
    {
        chapterComplete = true;
        objectiveText.text = chapter switch
        {
            Chapter.Home => "GOAL: GO EAST TO THE BURGER SHOP",
            Chapter.BurgerShop => "GOAL: GO EAST TO THE GUILD",
            Chapter.Guild => "GOAL: GO EAST TO THE DUNGEON",
            _ => objectiveText.text
        };
    }

    void BeginDialogue(IEnumerable<DialogueLine> lines)
    {
        activeLines.Clear();
        activeLines.AddRange(lines);
        lineIndex = 0;
        dialogueOpen = activeLines.Count > 0;
        SetDialogueContentsVisible(dialogueOpen);
        player.SetMovementEnabled(!dialogueOpen);
        if (dialogueOpen)
            ShowCurrentLine();
    }

    void SetDialogueContentsVisible(bool visible)
    {
        dialoguePanel.SetActive(true);
        speakerText.gameObject.SetActive(visible);
        bodyText.gameObject.SetActive(visible);
        if (continueButton != null)
            continueButton.gameObject.SetActive(visible);
    }

    void ShowCurrentLine()
    {
        DialogueLine line = activeLines[lineIndex];
        speakerText.text = line.Speaker;
        bodyText.text = line.Text;
    }
}