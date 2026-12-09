using System;
using TMPro;
using UnityEngine;

namespace CardGame
{
    /// <summary>
    /// A big, read-only copy of a card (left side of the board) so its name and text are easy to read.
    /// Each frame it asks 'source' which card to show (null = hide) and keeps the copy up to date.
    /// </summary>
    public class CardPreview : MonoBehaviour
    {
        [Tooltip("Height of the card art on screen, in canvas units. 480 = 4x the 120 px card art (crisp pixels).")]
        public float artHeight = 480f;

        /// <summary>Which card to show right now (null hides the preview).</summary>
        public Func<CardInstance> source;
        /// <summary>Optional status line under the card (e.g. "BLAZE · Shielded").</summary>
        public Func<CardInstance, string> describe;

        CardView view;
        TMP_Text info;
        CardInstance current;

        /// <summary>
        /// Builds a preview under 'parent', with the card centred on 'position' (anchored to the parent's centre)
        /// and a one-line status under it. Use a whole multiple of 120 for artHeight to keep the pixels crisp.
        /// </summary>
        public static CardPreview Create(Transform parent, CardView cardPrefab, Vector2 position, float artHeight = 480f, TMP_FontAsset font = null)
        {
            var go = new GameObject("CardPreview", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(400f, artHeight + 60f);

            var preview = go.AddComponent<CardPreview>();
            preview.artHeight = artHeight;
            preview.view = Instantiate(cardPrefab, rt);
            preview.view.name = "PreviewCard";
            if (preview.view.canvasGroup) preview.view.canvasGroup.blocksRaycasts = false; // never steals clicks or hover
            var vrt = (RectTransform)preview.view.transform;
            vrt.anchorMin = vrt.anchorMax = vrt.pivot = new Vector2(0.5f, 0.5f);
            vrt.anchoredPosition = Vector2.zero;

            var infoGo = new GameObject("Status", typeof(RectTransform));
            var irt = (RectTransform)infoGo.transform;
            irt.SetParent(rt, false);
            irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
            irt.anchoredPosition = new Vector2(0f, -artHeight * 0.5f - 16f);
            irt.sizeDelta = new Vector2(400f, 34f);
            var text = infoGo.AddComponent<TextMeshProUGUI>();
            if (font) text.font = font;
            text.fontSize = 22f;
            text.enableAutoSizing = true;
            text.fontSizeMin = 14f;
            text.fontSizeMax = 22f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.95f, 0.94f, 0.91f);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            preview.info = text;

            preview.view.gameObject.SetActive(false);
            infoGo.SetActive(false);
            return preview;
        }

        void LateUpdate()
        {
            CardInstance card = source?.Invoke();
            bool on = card != null && view != null;

            if (on && card != current)
            {
                view.Setup(card, true, null, bindToCard: false);
                FitToArtHeight();
            }
            current = on ? card : null;

            if (view) view.gameObject.SetActive(on);
            if (info) info.gameObject.SetActive(on);
            if (!on) return;

            view.Refresh(); // stats can change while it's shown
            if (info) info.text = describe?.Invoke(card) ?? "";
        }

        /// <summary>Scales the copy so the card art is exactly artHeight tall.</summary>
        void FitToArtHeight()
        {
            float drawnHeight = ((RectTransform)view.transform).rect.height;
            if (view.frameImage && view.frameImage.sprite && view.frameImage.preserveAspect)
            {
                Rect r = view.frameImage.rectTransform.rect;
                Vector2 s = view.frameImage.sprite.rect.size;
                drawnHeight = s.y * Mathf.Min(r.width / s.x, r.height / s.y);
            }
            if (drawnHeight > 0f) view.transform.localScale = Vector3.one * (artHeight / drawnHeight);
        }
    }
}
