using System;
using System.Collections.Generic;
using System.Linq;
using CardGame;
using UnityEngine;

public enum PrologueMeal { None, Burger, Pasta, Steak }

public readonly struct MealBuff
{
    public readonly string Name;
    public readonly int Price;
    public readonly string Description;
    public readonly int MaxHealth;
    public readonly int ExtraManaPerTurn;
    public readonly int HealthRegen;

    MealBuff(string name, int price, string description, int maxHealth = 0,
        int extraManaPerTurn = 0, int healthRegen = 0)
    {
        Name = name;
        Price = price;
        Description = description;
        MaxHealth = maxHealth;
        ExtraManaPerTurn = extraManaPerTurn;
        HealthRegen = healthRegen;
    }

    public static MealBuff For(PrologueMeal meal) => meal switch
    {
        PrologueMeal.Burger => new("Burger", 5, "+2 max HP", maxHealth: 2),
        PrologueMeal.Pasta => new("Pasta", 9, "+1 mana per turn", extraManaPerTurn: 1),
        PrologueMeal.Steak => new("Steak", 15, "+3 max HP, +1 HP per turn", maxHealth: 3, healthRegen: 1),
        _ => default
    };
}

public sealed class ProloguePurse
{
    public const int MaxCardCopies = 2;
    /// <summary>The deck editor won't let the deck drop below this many cards.</summary>
    public const int MinDeckSize = 10;

    public static ProloguePurse Current { get; private set; } = new();
    public int Gold { get; private set; }
    public bool GuildRegistered { get; private set; }
    public bool HomeIntroComplete { get; set; }
    public bool FoodIntroComplete { get; set; }
    public int DeckSize => deckCards.Values.Sum();
    public bool HasStarterDeck => ownedCards.Count > 0;
    public string DeckElement { get; private set; }
    public PrologueMeal QueuedMeal { get; private set; }
    public PrologueMeal NextMealGoal { get; private set; } = PrologueMeal.Burger;

    // Cards you own (starter deck + purchases), and how many of each are in your battle deck (never more than owned).
    readonly Dictionary<CardData, int> ownedCards = new();
    readonly Dictionary<CardData, int> deckCards = new();
    bool enteringBattle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void NewRun() => Current = new ProloguePurse();

    public void RegisterWithGuild() => GuildRegistered = true;

    /// <summary>Gold for beating a dungeon map level: 5 for level 1, +2 for each level after it.</summary>
    public static int LevelReward(int levelIndex) => 5 + 2 * Mathf.Max(0, levelIndex);

    public void EarnGold(int amount)
    {
        if (amount > 0) Gold += amount;
    }

    public string MealRequirement(PrologueMeal meal) => meal switch
    {
        PrologueMeal.Pasta when NextMealGoal == PrologueMeal.Burger => "Try burger first",
        PrologueMeal.Steak when NextMealGoal is PrologueMeal.Burger or PrologueMeal.Pasta => "Try pasta first",
        _ => null
    };

    public bool TryBuyMeal(PrologueMeal meal, out bool completedGoal)
    {
        completedGoal = false;
        if (MealRequirement(meal) != null || !TrySpend(MealBuff.For(meal).Price))
            return false;

        QueuedMeal = meal;
        if (meal == NextMealGoal)
        {
            completedGoal = true;
            NextMealGoal = meal switch
            {
                PrologueMeal.Burger => PrologueMeal.Pasta,
                PrologueMeal.Pasta => PrologueMeal.Steak,
                _ => PrologueMeal.None
            };
        }
        return true;
    }

    public MealBuff TakeMealBuff()
    {
        MealBuff meal = MealBuff.For(QueuedMeal);
        QueuedMeal = PrologueMeal.None;
        return meal;
    }

    public bool GiveStarterDeck(IEnumerable<CardData> cards)
    {
        if (HasStarterDeck)
            return false;

        foreach (CardData card in cards)
        {
            if (card == null || string.IsNullOrEmpty(card.element))
                continue;

            DeckElement ??= card.element;
            if (card.element == DeckElement)
                ownedCards[card] = deckCards[card] = MaxCardCopies;
        }
        return HasStarterDeck;
    }

    /// <summary>Copies you own (in the deck or set aside).</summary>
    public int CardCopies(CardData card) => ownedCards.TryGetValue(card, out int copies) ? copies : 0;

    /// <summary>Copies currently in your battle deck.</summary>
    public int DeckCopies(CardData card) => deckCards.TryGetValue(card, out int copies) ? copies : 0;

    /// <summary>Every card you own, for the deck editor.</summary>
    public IEnumerable<CardData> OwnedCards => ownedCards.Keys;

    /// <summary>Deck editor: put one more owned copy of a card into the deck.</summary>
    public bool AddToDeck(CardData card)
    {
        int inDeck = DeckCopies(card);
        if (card == null || inDeck >= CardCopies(card)) return false;
        deckCards[card] = inDeck + 1;
        return true;
    }

    /// <summary>Deck editor: take one copy of a card out of the deck (you keep it). Refused below MinDeckSize.</summary>
    public bool RemoveFromDeck(CardData card)
    {
        int inDeck = DeckCopies(card);
        if (card == null || inDeck <= 0 || DeckSize <= MinDeckSize) return false;
        deckCards[card] = inDeck - 1;
        return true;
    }

    public bool TryBuyCard(CardData card, int price)
    {
        // Any element can be bought once you have a starter deck (DeckElement stays your starter's element).
        if (!HasStarterDeck || card == null)
            return false;

        int copies = CardCopies(card);
        if (copies >= MaxCardCopies || !TrySpend(price))
            return false;

        ownedCards[card] = copies + 1;
        deckCards[card] = DeckCopies(card) + 1; // a new card goes straight into the deck
        return true;
    }

    public List<CardData> BuildPlayerDeck()
    {
        var deck = new List<CardData>(DeckSize);
        foreach (var (card, copies) in deckCards)
            for (int i = 0; i < copies; i++)
                deck.Add(card);
        return deck;
    }

    public void PrepareBattle() => enteringBattle = true;

    public static ProloguePurse TakeBattlePurse()
    {
        if (!Current.enteringBattle)
            return null;

        Current.enteringBattle = false;
        return Current;
    }

    // ---------------------------------------------------------------- save profiles (see SaveProfiles)

    [Serializable]
    class SaveData
    {
        public int gold;
        public bool guildRegistered, homeIntroComplete, foodIntroComplete;
        public string deckElement;
        public PrologueMeal queuedMeal, nextMealGoal;
        public List<CardCount> owned = new(), deck = new();
    }

    [Serializable]
    class CardCount
    {
        public string card;   // CardData asset name, found again through CardCatalog
        public int copies;
    }

    /// <summary>Everything this run has earned, as JSON for a save profile.</summary>
    public string ToJson()
    {
        var data = new SaveData
        {
            gold = Gold,
            guildRegistered = GuildRegistered,
            homeIntroComplete = HomeIntroComplete,
            foodIntroComplete = FoodIntroComplete,
            deckElement = DeckElement,
            queuedMeal = QueuedMeal,
            nextMealGoal = NextMealGoal,
        };
        foreach (var (card, copies) in ownedCards.OrderBy(p => p.Key.name))
            data.owned.Add(new CardCount { card = card.name, copies = copies });
        foreach (var (card, copies) in deckCards.OrderBy(p => p.Key.name))
            data.deck.Add(new CardCount { card = card.name, copies = copies });
        return JsonUtility.ToJson(data);
    }

    /// <summary>Rebuilds a run from <see cref="ToJson"/>. Cards that no longer exist are skipped.</summary>
    public static ProloguePurse FromJson(string json)
    {
        var purse = new ProloguePurse();
        SaveData data = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<SaveData>(json);
        if (data == null) return purse;

        purse.Gold = Mathf.Max(0, data.gold);
        purse.GuildRegistered = data.guildRegistered;
        purse.HomeIntroComplete = data.homeIntroComplete;
        purse.FoodIntroComplete = data.foodIntroComplete;
        purse.DeckElement = string.IsNullOrEmpty(data.deckElement) ? null : data.deckElement;
        purse.QueuedMeal = data.queuedMeal;
        purse.NextMealGoal = data.nextMealGoal;
        foreach (CardCount c in data.owned)
            if (CardCatalog.Find(c.card) is CardData card && c.copies > 0)
                purse.ownedCards[card] = Mathf.Min(c.copies, MaxCardCopies);
        foreach (CardCount c in data.deck)
            if (CardCatalog.Find(c.card) is CardData card && purse.CardCopies(card) > 0)
                purse.deckCards[card] = Mathf.Clamp(c.copies, 0, purse.CardCopies(card));
        return purse;
    }

    /// <summary>Gold, deck element and deck size from saved JSON, for the profile list (no cards loaded).</summary>
    public static bool TryReadSummary(string json, out int gold, out string deckElement, out int deckSize)
    {
        gold = deckSize = 0;
        deckElement = null;
        SaveData data = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<SaveData>(json);
        if (data == null) return false;
        gold = data.gold;
        deckElement = string.IsNullOrEmpty(data.deckElement) ? null : data.deckElement;
        deckSize = data.deck.Sum(c => c.copies);
        return true;
    }

    /// <summary>Makes a loaded run the current one.</summary>
    public static void Use(ProloguePurse purse) => Current = purse ?? new ProloguePurse();

    bool TrySpend(int price)
    {
        if (price <= 0 || Gold < price)
            return false;

        Gold -= price;
        return true;
    }
}
