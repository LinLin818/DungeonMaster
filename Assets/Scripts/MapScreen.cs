using UnityEngine;

// Put this on an always-active object in PrologueDungeon (e.g. the Canvas).
// It shows/hides the map panel. Hook your battle icon's OnClick to OpenMap()
// and the map's close (X) button to CloseMap().
public class MapScreen : MonoBehaviour
{
    [Tooltip("The panel holding the map background, level buttons and player marker")]
    public GameObject mapPanel;

    [Tooltip("Optional: things to hide while the map is open, e.g. the battle icon")]
    public GameObject[] hideWhileOpen;

    [Tooltip("Open the map as soon as this scene loads")]
    public bool openOnSceneStart = false;

    void Start()
    {
        // Coming back from a battle: open the map so the player sees the marker move
        bool open = LevelProgress.ReturningFromBattle || openOnSceneStart;
        LevelProgress.ReturningFromBattle = false;
        SetOpen(open);
    }

    public void OpenMap() => SetOpen(true);

    public void CloseMap() => SetOpen(false);

    void SetOpen(bool open)
    {
        if (mapPanel != null) mapPanel.SetActive(open);
        foreach (var go in hideWhileOpen)
            if (go != null) go.SetActive(!open);
    }
}