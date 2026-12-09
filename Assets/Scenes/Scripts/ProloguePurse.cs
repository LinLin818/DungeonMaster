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
    public const int GoldPerDrop = 3;
    public const int MaxCardCopies = 2;

    public static ProloguePurse Current { get; private set; } = new();
    public int Gold { get; private set; }
    public int MobDrops { get; private set; }
    public bool GuildRegistered { get; private set; }
    public int DeckSize => deckCards.Values.Sum();
    public bool HasStarterDeck => deckCards.Count > 0;
    public string DeckElement { get; private set; }
    public PrologueMeal QueuedMeal { get; private set; }
    public PrologueMeal NextMealGoal { get; private set; } = PrologueMeal.Burger;

    readonly Dictionary<CardData, int> deckCards = new();
    bool enteringBattle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void NewRun() => Current = new ProloguePurse();

    public void RegisterWithGuild() => GuildRegistered = true;

    public void CollectMobDrop() => MobDrops++;

    /// <summary>Gold for beating a dungeon map level: 5 for level 1, +2 for each level after it.</summary>
    public static int LevelReward(int levelIndex) => 5 + 2 * Mathf.Max(0, levelIndex);

    public void EarnGold(int amount)
    {
        if (amount > 0) Gold += amount;
    }

    public int RedeemMobDrops()
    {
        int payout = MobDrops * GoldPerDrop;
        Gold += payout;
        MobDrops = 0;
        return payout;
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
                deckCards[card] = MaxCardCopies;
        }
        return HasStarterDeck;
    }

    public int CardCopies(CardData card) => deckCards.TryGetValue(card, out int copies) ? copies : 0;

    public bool TryBuyCard(CardData card, int price)
    {
        if (!HasStarterDeck || card == null || card.element != DeckElement)
            return false;

        int copies = CardCopies(card);
        if (copies >= MaxCardCopies || !TrySpend(price))
            return false;

        deckCards[card] = copies + 1;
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

    bool TrySpend(int price)
    {
        if (price <= 0 || Gold < price)
            return false;

        Gold -= price;
        return true;
    }
}