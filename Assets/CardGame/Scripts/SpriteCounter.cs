using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardGame
{
    /// <summary>
    /// Shows a number using pre-drawn sprites (frames[i] = the sprite for i).
    /// With Show(value, max) the colour follows how much is left: frames (white) above Warning At,
    /// warningFrames (yellow) at or below it, dangerFrames (red) at or below Danger At.
    /// Values past the last frame fall back to the text (if set), otherwise show the last frame.
    /// </summary>
    public class SpriteCounter : MonoBehaviour
    {
        public Image image;
        [Tooltip("Normal / healthy colour (white). frames[i] is the sprite for the value i.")]
        public Sprite[] frames;
        [Tooltip("Used at or below Warning At of the max (yellow).")]
        public Sprite[] warningFrames;
        [Tooltip("Used at or below Danger At of the max (red).")]
        public Sprite[] dangerFrames;
        [Range(0f, 1f)] public float warningAt = 0.5f;
        [Range(0f, 1f)] public float dangerAt = 0.25f;
        [Tooltip("Optional. Used for values that have no sprite.")]
        public TMP_Text fallbackText;
        [Tooltip("Compose overflow values from the individual digits in the 28x11 HP tiers sheet.")]
        [SerializeField] bool composeTwoDigitOverflow;

        RawImage tensDigit;
        RawImage onesDigit;

        /// <summary>Shows the value in the normal colour.</summary>
        public void Show(int value) => Show(value, 0);

        /// <summary>Shows the value, coloured by value / max (max 0 = always the normal colour).</summary>
        public void Show(int value, int max)
        {
            if (value < 0) value = 0;
            Sprite[] set = frames;
            if (max > 0)
            {
                float fraction = (float)value / max;
                if (fraction <= dangerAt && HasFrames(dangerFrames)) set = dangerFrames;
                else if (fraction <= warningAt && HasFrames(warningFrames)) set = warningFrames;
            }

            bool hasFrame = set != null && value < set.Length && set[value] != null;
            bool usePixelDigits = !hasFrame && composeTwoDigitOverflow && image &&
                value >= 10 && value < 100 && set != null && set.Length >= 10 &&
                set[0] != null && set[value / 10] != null && set[value % 10] != null;

            if (usePixelDigits)
            {
                if (!tensDigit) tensDigit = CreateDigit(false);
                if (!onesDigit) onesDigit = CreateDigit(true);
                ShowDigit(tensDigit, set[value / 10], 13f, 3f);
                ShowDigit(onesDigit, set[value % 10], 12f, 4f);
            }
            else if (tensDigit)
            {
                tensDigit.gameObject.SetActive(false);
                onesDigit.gameObject.SetActive(false);
            }

            if (fallbackText)
            {
                bool showText = !hasFrame && !usePixelDigits;
                fallbackText.gameObject.SetActive(showText);
                if (showText) fallbackText.text = value.ToString();
            }

            if (!image) return;
            if (hasFrame) image.sprite = set[value];
            else if (usePixelDigits) image.sprite = set[0];
            else if (!fallbackText && HasFrames(set)) image.sprite = set[set.Length - 1];
            image.enabled = hasFrame || usePixelDigits || !fallbackText;
        }

        RawImage CreateDigit(bool right)
        {
            var digit = new GameObject(right ? "HP Ones" : "HP Tens", typeof(RectTransform), typeof(RawImage));
            var graphic = digit.GetComponent<RawImage>();
            RectTransform rect = graphic.rectTransform;
            rect.SetParent(image.rectTransform, false);
            rect.anchorMin = new Vector2((right ? 14f : 11f) / 28f, 0f);
            rect.anchorMax = new Vector2((right ? 18f : 14f) / 28f, 1f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            graphic.raycastTarget = false;
            return graphic;
        }

        static void ShowDigit(RawImage digit, Sprite sprite, float cropOffset, float width)
        {
            // Replace the middle of the zero frame with the new digits while leaving the frame's border intact.
            Rect source = sprite.rect;
            Texture2D texture = sprite.texture;
            digit.texture = texture;
            digit.uvRect = new Rect((source.x + cropOffset) / texture.width, source.y / texture.height,
                width / texture.width, source.height / texture.height);
            digit.gameObject.SetActive(true);
        }

        static bool HasFrames(Sprite[] s) => s != null && s.Length > 0;
    }
}
