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

            if (fallbackText)
            {
                fallbackText.gameObject.SetActive(!hasFrame);
                if (!hasFrame) fallbackText.text = value.ToString();
            }

            if (!image) return;
            if (hasFrame) image.sprite = set[value];
            else if (!fallbackText && HasFrames(set)) image.sprite = set[set.Length - 1];
            image.enabled = hasFrame || !fallbackText;
        }

        static bool HasFrames(Sprite[] s) => s != null && s.Length > 0;
    }
}
