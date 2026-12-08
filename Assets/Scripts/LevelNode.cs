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

    void Awake()
    {
        button = GetComponent<Button>();
        image = GetComponent<Image>();
        if (image != null) normalTint = image.color;
        button.onClick.AddListener(OnClicked);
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
