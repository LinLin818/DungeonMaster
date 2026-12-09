using TMPro;
using UnityEngine;

// Shows the player's gold, e.g. "12". Put it on a TextMeshPro - Text (UI) object.
// Updates when level rewards or purchases change the balance.
[RequireComponent(typeof(TMP_Text))]
public class GoldDisplay : MonoBehaviour
{
    [Tooltip("Text before the number, e.g. \"GOLD \" (leave empty when you use a coin icon)")]
    public string prefix = "";

    TMP_Text label;
    int shown = int.MinValue;

    void Awake() => label = GetComponent<TMP_Text>();

    void Update()
    {
        int gold = ProloguePurse.Current.Gold;
        if (gold == shown) return;
        shown = gold;
        label.text = prefix + gold;
    }
}
