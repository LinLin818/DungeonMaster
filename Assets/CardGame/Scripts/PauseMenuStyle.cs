using TMPro;
using UnityEngine;

namespace CardGame
{
    /// <summary>
    /// The look of the pause menu: its font and the pill button sprites.
    /// The asset lives in a Resources folder (Resources/PauseMenuStyle) so the menu can find it in every scene.
    /// </summary>
    [CreateAssetMenu(menuName = "Card Game/Pause Menu Style", fileName = "PauseMenuStyle")]
    public class PauseMenuStyle : ScriptableObject
    {
        public const string ResourcePath = "PauseMenuStyle";

        public TMP_FontAsset font;
        public Sprite buttonNormal;
        public Sprite buttonHover;
        public Sprite buttonPressed;
        public Sprite buttonDisabled;
    }
}
