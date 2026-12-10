using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Put this on each level button on your map.
// Level 0 is the first level, 1 the second, and so on.
[RequireComponent(typeof(Button))]
public class LevelNode : MonoBehaviour
{
    [Header("Level")]
    [Tooltip("0 = first level, 1 = second level, ...")]
    public int levelIndex = 0;

    [Tooltip("Scene to load for this level's battle (must be in the Scene List)")]
    public string battleSceneName = "CardGame";

    [Header("Visuals (optional)")]
    [Tooltip("Shown while the level is locked, e.g. a lock icon child object")]
    public GameObject lockedOverlay;

    [Tooltip("Shown once the level is beaten, e.g. a check mark or star")]
    public GameObject completedMark;

    [Tooltip("Tint for the button image while locked")]
    public Color lockedTint = new Color(0.35f, 0.35f, 0.35f, 1f);

    Button button;
    Image image;
    Color normalTint;
    TextMeshProUGUI label;

    static readonly Color LabelOpen = new Color(1f, 0.8f, 0.38f, 1f);      // gold
    static readonly Color LabelLocked = new Color(0.55f, 0.5f, 0.62f, 1f); // dim purple-grey
    static readonly Color LabelDone = new Color(0.62f, 0.9f, 0.55f, 1f);   // green

    void Awake()
    {
        button = GetComponent<Button>();
        image = GetComponent<Image>();
        if (image != null) normalTint = image.color;
        button.onClick.AddListener(OnClicked);
        CreateLabel();
    }

    // "1. SPRITES" under the node, in the overworld font (taken from Resources/PauseMenuStyle)
    void CreateLabel()
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(transform, false);
        label = go.GetComponent<TextMeshProUGUI>();
        var style = Resources.Load<CardGame.PauseMenuStyle>(CardGame.PauseMenuStyle.ResourcePath);
        if (style != null && style.font != null) label.font = style.font;
        label.text = $"{levelIndex + 1}. {LevelProgress.LevelName(levelIndex)}";
        label.fontSize = 30f;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.outlineWidth = 0.25f;
        label.outlineColor = new Color32(17, 9, 25, 255);
        var rt = label.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -14f);
        rt.sizeDelta = new Vector2(300f, 40f);
    }

    void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (button == null) return;

        bool unlocked = LevelProgress.IsUnlocked(levelIndex);
        bool completed = LevelProgress.IsCompleted(levelIndex);

        button.interactable = unlocked;
        if (image != null) image.color = unlocked ? normalTint : lockedTint;
        if (lockedOverlay != null) lockedOverlay.SetActive(!unlocked);
        if (completedMark != null) completedMark.SetActive(completed);
        if (label != null) label.color = completed ? LabelDone : unlocked ? LabelOpen : LabelLocked;
    }

    void OnClicked()
    {
        LevelProgress.StartLevel(levelIndex, battleSceneName);
    }

    // Right-click the component header in the Inspector to use these while testing
    [ContextMenu("Reset All Level Progress")]
    void ResetProgressFromMenu()
    {
        LevelProgress.ResetProgress();
        foreach (var node in FindObjectsByType<LevelNode>(FindObjectsSortMode.None))
            node.Refresh();
        Debug.Log("Level progress reset: only level 0 is unlocked.");
    }
}
