using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardGame
{
    /// <summary>
    /// A running "what just happened" list. Newest entry at the bottom; older entries fade and
    /// drop off the top once the box is full.
    /// </summary>
    public class GameLog : MonoBehaviour
    {
        public enum Kind { Normal, Enemy, Turn }

        public TMP_Text text;
        public Color normalColor = new Color(0.95f, 0.94f, 0.91f);
        public Color enemyColor = new Color(1f, 0.62f, 0.55f);
        public Color turnColor = new Color(0.94f, 0.75f, 0.35f);
        [Tooltip("Upper limit on remembered entries (the box also drops old ones when it runs out of room).")]
        public int maxEntries = 40;

        readonly List<(string message, Kind kind)> entries = new List<(string, Kind)>();

        /// <summary>Builds a log panel under 'parent' (anchored to its centre).</summary>
        public static GameLog Create(Transform parent, Vector2 position, Vector2 size, TMP_FontAsset font = null)
        {
            var go = new GameObject("GameLog", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var bg = go.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.04f, 0.12f, 0.7f); // dark castle purple, readable over the brick wall
            bg.raycastTarget = false;

            var title = MakeText("Title", rt, new Vector2(0f, 1f), new Vector2(12f, -6f), new Vector2(size.x - 24f, 30f), 24f, font);
            title.text = "BATTLE LOG";
            title.color = new Color(0.94f, 0.75f, 0.35f);
            title.alignment = TextAlignmentOptions.TopLeft;

            var log = go.AddComponent<GameLog>();
            log.text = MakeText("Entries", rt, new Vector2(0f, 1f), new Vector2(12f, -38f), new Vector2(size.x - 24f, size.y - 46f), 21f, font);
            log.text.alignment = TextAlignmentOptions.BottomLeft;
            log.text.richText = true;
            log.text.lineSpacing = -14f;   // the pixel font has a tall line height
            log.text.paragraphSpacing = 6f;
            return log;
        }

        static TextMeshProUGUI MakeText(string name, RectTransform parent, Vector2 anchor, Vector2 topLeft, Vector2 size, float fontSize, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeft;
            rt.sizeDelta = size;
            var t = go.AddComponent<TextMeshProUGUI>();
            if (font) t.font = font;
            t.fontSize = fontSize;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        public void Add(string message, Kind kind = Kind.Normal)
        {
            if (string.IsNullOrEmpty(message)) return;
            entries.Add((message, kind));
            if (entries.Count > maxEntries) entries.RemoveAt(0);
            Rebuild();
        }

        public void Clear()
        {
            entries.Clear();
            Rebuild();
        }

        void Rebuild()
        {
            if (!text) return;
            RectTransform box = text.rectTransform;
            // Drop the oldest entries until everything fits in the box.
            int first = 0;
            string built = Build(first);
            while (first < entries.Count - 1 && text.GetPreferredValues(built, box.rect.width, 0f).y > box.rect.height)
                built = Build(++first);
            text.text = built;
        }

        string Build(int first)
        {
            var sb = new StringBuilder();
            int count = entries.Count - first;
            for (int i = first; i < entries.Count; i++)
            {
                (string message, Kind kind) = entries[i];
                int age = entries.Count - 1 - i;                       // 0 = newest
                float alpha = age == 0 ? 1f : Mathf.Lerp(0.85f, 0.4f, count <= 1 ? 0f : (float)age / (count - 1));
                Color c = kind == Kind.Enemy ? enemyColor : kind == Kind.Turn ? turnColor : normalColor;
                c.a = alpha;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(c)).Append('>');
                if (kind == Kind.Turn) sb.Append("<b>").Append(message).Append("</b>");
                else sb.Append("• ").Append(message);
                sb.Append("</color>");
            }
            return sb.ToString();
        }
    }
}
