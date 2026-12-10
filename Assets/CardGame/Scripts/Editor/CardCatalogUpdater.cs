using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CardGame.EditorTools
{
    /// <summary>
    /// Keeps Resources/CardCatalog listing every CardData asset in the project,
    /// so save profiles can find cards by name. Runs automatically when assets change.
    /// </summary>
    class CardCatalogUpdater : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool cardsChanged = imported.Concat(deleted).Concat(moved).Concat(movedFrom)
                .Any(p => p.EndsWith(".asset") && !p.EndsWith(CardCatalog.ResourcePath + ".asset"));
            if (cardsChanged) Rebuild(false);
        }

        [MenuItem("Tools/Card Game/Rebuild Card Catalog")]
        static void RebuildFromMenu() => Rebuild(true);

        static void Rebuild(bool log)
        {
            CardCatalog catalog = Resources.Load<CardCatalog>(CardCatalog.ResourcePath);
            if (catalog == null) return;

            var cards = AssetDatabase.FindAssets("t:CardData")
                .Select(g => AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(c => c != null)
                .OrderBy(c => c.name)
                .ToList();

            if (!catalog.cards.SequenceEqual(cards))
            {
                catalog.cards = cards;
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
            }
            if (log) Debug.Log($"Card Catalog: {cards.Count} cards.");
        }
    }
}
