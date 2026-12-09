using UnityEngine;
using UnityEngine.UI;

namespace CardGame
{
    /// <summary>
    /// Lays the hand out like cards held in a hand: spread along a gentle arc, each card tilted
    /// away from the middle. Works like any layout group, so CardView's fly-in lands on the right spot.
    /// </summary>
    [AddComponentMenu("Layout/Hand Fan")]
    public class HandFan : LayoutGroup
    {
        [Tooltip("Size of cards in the hand (1 = the card prefab's own size).")]
        public float cardScale = 1.4f;
        [Tooltip("Distance between card centres when there is room (canvas units). Less than a card's width = cards overlap.")]
        public float cardSpacing = 104f;
        [Tooltip("Tilt between neighbouring cards, in degrees.")]
        public float degreesPerCard = 9f;
        [Tooltip("Moves the whole fan up (+) or down (-) inside the hand area.")]
        public float verticalOffset = -16f;

        public override void CalculateLayoutInputVertical() { }
        public override void SetLayoutHorizontal() => Arrange();
        public override void SetLayoutVertical() => Arrange();

        void Arrange()
        {
            m_Tracker.Clear();
            int n = rectChildren.Count;
            if (n == 0) return;

            float cardWidth = rectChildren[0].rect.width * cardScale;
            float room = rectTransform.rect.width - cardWidth;
            float spacing = n > 1 ? Mathf.Min(cardSpacing, room / (n - 1)) : 0f;
            // Squeezed hands curve less, so the edge cards don't tip over.
            float step = cardSpacing > 0f ? degreesPerCard * spacing / cardSpacing : 0f;
            float radius = step > 0.01f ? spacing / Mathf.Sin(step * Mathf.Deg2Rad) : 0f;

            for (int i = 0; i < n; i++)
            {
                RectTransform child = rectChildren[i];
                m_Tracker.Add(this, child,
                    DrivenTransformProperties.Anchors | DrivenTransformProperties.Pivot |
                    DrivenTransformProperties.AnchoredPosition | DrivenTransformProperties.Rotation |
                    DrivenTransformProperties.Scale);

                float k = i - (n - 1) * 0.5f;          // 0 = middle card
                float angle = k * step;
                Vector2 pos = radius > 0f
                    ? new Vector2(radius * Mathf.Sin(angle * Mathf.Deg2Rad), -radius * (1f - Mathf.Cos(angle * Mathf.Deg2Rad)))
                    : new Vector2(k * spacing, 0f);

                child.anchorMin = child.anchorMax = child.pivot = new Vector2(0.5f, 0.5f);
                child.anchoredPosition = pos + new Vector2(0f, verticalOffset);
                child.localRotation = Quaternion.Euler(0f, 0f, -angle);
                child.localScale = Vector3.one * cardScale;
            }
        }
    }
}
