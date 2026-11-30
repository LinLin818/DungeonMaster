using System.Collections.Generic;
using CardGame;
using UnityEngine;

public sealed class ProloguePurse
{
    public static ProloguePurse Current { get; private set; } = new();
    public int Gold { get; private set; }
    public string DeckElement { get; private set; }

    readonly HashSet<CardData> ownedCards = new();
    readonly HashSet<CardData> shopCards = new();
    bool enteringBattle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void NewRun() => Current = new ProloguePurse();

    public bool Owns(CardData card) => ownedCards.Contains(card);

    public bool TryBuyCard(CardData card, int price)
    {
        if (Owns(card) || !TrySpend(price))
            return false;

        ownedCards.Add(card);
        DeckElement = card.element;
        return true;
    }

    public void SelectDeck(CardData card)
    {
        if (Owns(card))
            DeckElement = card.element;
    }

    public void SetShopCatalog(IEnumerable<CardData> catalog)
    {
        shopCards.Clear();
        foreach (CardData card in catalog)
            if (card != null)
                shopCards.Add(card);
    }

    public void PrepareBattle() => enteringBattle = true;

    public static ProloguePurse TakeBattlePurse()
    {
        if (!Current.enteringBattle)
            return null;

        Current.enteringBattle = false;
        return Current;
    }

    public int PlayerCardCopies(CardData card, int defaultCopies) =>
        shopCards.Contains(card) ? (Owns(card) ? 1 : 0) : defaultCopies;

    public bool TrySpend(int price)
    {
        if (price <= 0 || Gold < price)
            return false;

        Gold -= price;
        return true;
    }
}
