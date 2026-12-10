using System.Collections;
using UnityEngine;

// Put this on a UI Image (the "you are here" marker) on the same Canvas as your level buttons.
// It sits above the next level to play. When you come back from a won battle,
// it slides from the beaten level to the newly unlocked one.
public class MapPlayerMarker : MonoBehaviour
{
    [Tooltip("Your level buttons in order: level 0 first, boss last")]
    public LevelNode[] levels;

    [Tooltip("How far above the level button the marker floats")]
    public float heightAbove = 110f;

    [Tooltip("Seconds to travel between two levels")]
    public float moveTime = 0.8f;

    [Tooltip("Up-and-down bobbing distance")]
    public float bobAmount = 10f;

    public const string LastShownKey = "MapMarkerLastLevel"; // per save profile (SaveProfiles.Key)

    RectTransform rect;
    Vector2 basePos;
    bool moving;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
    }

    // Runs every time the map panel is opened
    void OnEnable()
    {
        moving = false;
        if (levels == null || levels.Length == 0) return;

        int target = Mathf.Clamp(LevelProgress.HighestUnlocked, 0, levels.Length - 1);
        int from = Mathf.Clamp(PlayerPrefs.GetInt(SaveProfiles.Key(LastShownKey), target), 0, levels.Length - 1);

        basePos = PosAbove(from);
        rect.anchoredPosition = basePos;

        if (from != target) StartCoroutine(MoveTo(target));
        else Remember(target);
    }

    void Update()
    {
        if (moving) return;
        float bob = Mathf.Sin(Time.time * 3f) * bobAmount;
        rect.anchoredPosition = basePos + new Vector2(0f, bob);
    }

    Vector2 PosAbove(int i)
    {
        var node = (RectTransform)levels[i].transform;
        return node.anchoredPosition + new Vector2(0f, heightAbove);
    }

    IEnumerator MoveTo(int target)
    {
        moving = true;
        yield return new WaitForSeconds(0.3f); // short pause so the player sees it start
        Vector2 start = rect.anchoredPosition;
        Vector2 end = PosAbove(target);
        for (float t = 0f; t < 1f; t += Time.deltaTime / moveTime)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            float hop = Mathf.Sin(e * Mathf.PI) * 60f; // little arc
            rect.anchoredPosition = Vector2.Lerp(start, end, e) + new Vector2(0f, hop);
            yield return null;
        }
        basePos = end;
        moving = false;
        Remember(target);
    }

    void Remember(int i)
    {
        PlayerPrefs.SetInt(SaveProfiles.Key(LastShownKey), i);
        PlayerPrefs.Save();
    }
}
