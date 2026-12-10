using System.Collections.Generic;
using UnityEngine;

namespace CardGame
{
    /// <summary>
    /// Every card in the game, so a save file can find its cards again by asset name.
    /// Lives at Resources/CardCatalog. The editor refills it automatically whenever a card asset
    /// is added, renamed or deleted (CardCatalogUpdater), or via Tools > Card Game > Rebuild Card Catalog.
    /// </summary>
    [CreateAssetMenu(menuName = "Card Game/Card Catalog", fileName = "CardCatalog")]
    public class CardCatalog : ScriptableObject
    {
        public const string ResourcePath = "CardCatalog";

        public List<CardData> cards = new List<CardData>();

        static CardCatalog cached;
        Dictionary<string, CardData> byName;

        public static CardCatalog Default => cached ? cached : cached = Resources.Load<CardCatalog>(ResourcePath);

        /// <summary>The card whose asset is called <paramref name="assetName"/>, or null.</summary>
        public static CardData Find(string assetName)
        {
            CardCatalog c = Default;
            if (c == null || string.IsNullOrEmpty(assetName)) return null;
            if (c.byName == null)
            {
                c.byName = new Dictionary<string, CardData>();
                foreach (CardData card in c.cards)
                    if (card != null) c.byName[card.name] = card;
            }
            return c.byName.TryGetValue(assetName, out CardData found) ? found : null;
        }

        void OnValidate() => byName = null;
    }
}
