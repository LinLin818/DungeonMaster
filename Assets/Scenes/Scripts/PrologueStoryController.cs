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
    [SerializeField] StarterDeckOption[] starterDecks;
    [SerializeField] Sprite burgerSprite;
    [SerializeField] Sprite pastaSprite;
    [SerializeField] Sprite steakSprite;

    [Serializable]
    struct CardListing
    {
        public CardData card;
        [Min(1)] public int price;
    }

    [Serializable]
    struct StarterDeckOption
    {
        public CardData[] cards;
        public string description;
        public CardData Preview => cards is { Length: > 0 } ? cards[0] : null;
    }

    readonly List<DialogueLine> activeLines = new();
    int lineIndex;
    bool dialogueOpen;
    bool chapterComplete;
    bool conversationPlayed;
    bool completeAfterDialogue;
    bool loadAfterDialogue;
    bool starterIntroPlayed;
    Action dialogueFinished;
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
                chapterComplete = Purse.GuildRegistered;
                UpdateMealObjective();
                CreateShop("BURGER SHOP", new PrologueShopMenu.Offer[]
                {
                    new(PrologueMeal.Burger, burgerSprite),
                    new(PrologueMeal.Pasta, pastaSprite),
                    new(PrologueMeal.Steak, steakSprite)
                });
                break;
            case Chapter.Guild:
                chapterComplete = Purse.GuildRegistered;
                objectiveText.text = chapterComplete
                    ? "GUILD CLERK [E]  |  FOOD SHOP WEST"
                    : "GOAL: APPLY FOR WORK AT THE GUILD";
                break;
            case Chapter.CardShop:
                chapterComplete = Purse.HasStarterDeck;
                objectiveText.text = chapterComplete
                    ? "GOAL: HEAD EAST TO THE TOWER"
                    : "GOAL: GET A STARTER DECK FROM THE CARD MERCHANT [E]";
                CreateCardShop();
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

        if (chapter == Chapter.Guild && chapterComplete && NearMerchant && keyboard.eKey.wasPressedThisFrame)
        {
            RedeemMobDrops();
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
                if (chapterComplete)
                    return false;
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

        string reminder = chapter switch
        {
            Chapter.BurgerShop => "I should ask the worker about that burger first.",
            Chapter.CardShop => "I need to talk to the card merchant and get a deck before entering the tower.",
            _ => "I should talk to the guild clerk first."
        };
        BeginDialogue(new[] { new DialogueLine("YOU", reminder) });
    }

    public void TryReturnToFoodShop()
    {
        if (chapter == Chapter.Guild && chapterComplete && !dialogueOpen)
            fadeTransition.LoadScene("PrologueBurgerShop");
    }

    void RedeemMobDrops()
    {
        int drops = Purse.MobDrops;
        int gold = Purse.RedeemMobDrops();
        string message = drops == 0
            ? $"Bring me mob drops from the tower. I'll pay {ProloguePurse.GoldPerDrop} gold each."
            : $"I counted {drops} {(drops == 1 ? "drop" : "drops")}. Here's {gold} gold. You have {Purse.Gold} gold now.";
        BeginDialogue(new[] { new DialogueLine("GUILD CLERK", message) });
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
            // Open the level map instead of going straight to the battle
            MapScreen map = FindFirstObjectByType<MapScreen>();
            if (map != null)
            {
                loadAfterDialogue = false;
                map.OpenMap();
            }
            else
            {
                // No map in this scene: old behaviour, straight to the battle
                player.SetMovementEnabled(false);
                Purse.PrepareBattle();
                fadeTransition.LoadScene(nextSceneName);
            }
        }
        Action finished = dialogueFinished;
        dialogueFinished = null;
        finished?.Invoke();
    }

    void CreateShop(string title, IReadOnlyList<PrologueShopMenu.Offer> offers,
        Action<PrologueShopMenu.Offer> onSelect = null)
    {
        shopMenu = new PrologueShopMenu(dialoguePanel, speakerText, bodyText, continueButton, title, offers,
            chapter == Chapter.CardShop, CloseShop, onSelect ?? BuyOffer);
    }

    void CreateCardShop()
    {
        var offers = new List<PrologueShopMenu.Offer>();
        if (!Purse.HasStarterDeck)
        {
            foreach (StarterDeckOption deck in starterDecks)
            {
                CardData preview = deck.Preview;
                if (preview == null)
                    continue;
                offers.Add(new($"{preview.element} Deck", deck.description, 0, preview));
            }
            CreateShop("CHOOSE A STARTER DECK", offers, ChooseStarterDeck);
            return;
        }

        foreach (CardListing listing in cardStock)
        {
            CardData card = listing.card;
            if (card != null && card.element == Purse.DeckElement)
                offers.Add(new(card.cardName, $"{card.type}  /  {card.cost} mana", listing.price, card));
        }
        CreateShop("TOWER CARD SHOP", offers);
    }

    void ChooseStarterDeck(PrologueShopMenu.Offer offer)
    {
        StarterDeckOption choice = Array.Find(starterDecks, deck => deck.Preview == offer.Card);
        if (choice.cards == null || !Purse.GiveStarterDeck(choice.cards))
            return;

        chapterComplete = true;
        objectiveText.text = "GOAL: HEAD EAST TO THE TOWER";
        shopMenu.Remove();
        CreateCardShop();
        OpenShop();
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
        rect.gameObject.SetActive(!ShopOpen && !dialogueOpen);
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
        if (chapter == Chapter.CardShop && !Purse.HasStarterDeck && !starterIntroPlayed)
        {
            starterIntroPlayed = true;
            BeginDialogue(new[]
            {
                new DialogueLine("CARD MERCHANT", "Are you entering the dungeon?"),
                new DialogueLine("YOU", "Yup."),
                new DialogueLine("CARD MERCHANT", "Then you have a deck, right?"),
                new DialogueLine("YOU", "Nope."),
                new DialogueLine("CARD MERCHANT", "Have a free starter deck. You'll die if you go in empty-handed.")
            }, OpenShop);
            return;
        }

        string message = chapter == Chapter.BurgerShop
            ? Purse.QueuedMeal == PrologueMeal.None
                ? "One meal buff for your next battle. A new meal replaces it."
                : $"{MealBuff.For(Purse.QueuedMeal).Name} ready for your next battle. Buying another meal replaces it."
            : Purse.HasStarterDeck
                ? $"Your {Purse.DeckElement} deck has {Purse.DeckSize} cards. Purchases go straight into your deck."
                : "Pick one free 12-card deck. You'll use it for the rest of this run.";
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
        if (card != null && Purse.TryBuyCard(card, offer.Price))
        {
            message = $"{offer.Name} added to your {Purse.DeckElement} deck ({Purse.DeckSize} cards).";
        }
        else if (card == null && Purse.TryBuyMeal(offer.Food, out bool completedGoal))
        {
            CompleteChapter();
            if (completedGoal)
            {
                ShowMealMilestone(offer);
                return;
            }
            message = $"{offer.Name} ready for your next battle. {offer.Details}.";
        }
        else
        {
            message = Purse.MealRequirement(offer.Food) ??
                $"You need {offer.Price - Purse.Gold} more gold for {offer.Name}.";
        }

        shopMenu.Refresh(Purse, message);
    }

    void ShowMealMilestone(PrologueShopMenu.Offer offer)
    {
        shopMenu.SetOpen(false);
        var lines = new List<DialogueLine>
        {
            new("BURGER WORKER", $"Here's your {offer.Name.ToLowerInvariant()}!"),
            new("YOU", $"{offer.Details} for my next battle.")
        };
        if (Purse.NextMealGoal != PrologueMeal.None)
        {
            MealBuff next = MealBuff.For(Purse.NextMealGoal);
            lines.Add(new("BURGER WORKER", $"Would you like to try our {next.Name.ToLowerInvariant()}? It's {next.Price} gold."));
            if (Purse.Gold < next.Price)
                lines.Add(new("YOU", "That's too expensive for me right now. I'll come back after another trip to the tower."));
        }
        BeginDialogue(lines);
    }

    void UpdateMealObjective()
    {
        objectiveText.text = Purse.NextMealGoal switch
        {
            PrologueMeal.None => "GOAL COMPLETE: TRY EVERY SPECIAL",
            PrologueMeal.Burger when !Purse.GuildRegistered => chapterComplete
                ? "GOAL: GO EAST TO THE GUILD"
                : "GOAL: ASK THE WORKER FOR A BURGER",
            _ => $"GOAL: TRY THE {MealBuff.For(Purse.NextMealGoal).Name.ToUpperInvariant()}"
        };
    }

    void CompleteChapter()
    {
        chapterComplete = true;
        if (chapter == Chapter.Guild)
            Purse.RegisterWithGuild();
        if (chapter == Chapter.BurgerShop)
        {
            UpdateMealObjective();
            return;
        }
        objectiveText.text = chapter switch
        {
            Chapter.Home => "GOAL: GO EAST TO THE BURGER SHOP",
            Chapter.Guild => "GOAL: GO EAST TO THE DUNGEON",
            _ => objectiveText.text
        };
    }

    void BeginDialogue(IEnumerable<DialogueLine> lines, Action onFinished = null)
    {
        dialogueFinished = onFinished;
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
