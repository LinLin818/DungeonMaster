using UnityEngine;

// Put this on an invisible trigger area in your WORLD, e.g. the dungeon entrance.
// When the player walks into it, the map opens.
// Needs a Collider2D (or Collider for 3D) with "Is Trigger" ticked.
public class MapTrigger : MonoBehaviour
{
    [Tooltip("The UI-Map object that has the MapScreen component")]
    public MapScreen mapScreen;

    [Tooltip("Only objects with this tag open the map")]
    public string playerTag = "Player";

    [Tooltip("Open the map only the first time the player walks in (per scene visit)")]
    public bool onlyOnce = true;

    bool used;

    void OnTriggerEnter2D(Collider2D other) => TryOpen(other.gameObject);

    void OnTriggerEnter(Collider other) => TryOpen(other.gameObject);

    void TryOpen(GameObject other)
    {
        if (used && onlyOnce) return;
        if (!other.CompareTag(playerTag)) return;
        if (mapScreen == null)
        {
            Debug.LogWarning("MapTrigger: drag UI-Map into the Map Screen slot.");
            return;
        }
        used = true;
        mapScreen.OpenMap();
    }
}