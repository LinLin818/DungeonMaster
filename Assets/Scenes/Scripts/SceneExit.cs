using UnityEngine;
using UnityEngine.SceneManagement;

// An exit at the edge of a scene. When the player walks into it, the screen fades
// and the target scene loads. The player then appears at the SpawnPoint in that
// scene whose Spawn Id matches this exit's Spawn Id.
//
// Setup: an empty object with a Box Collider 2D (Is Trigger ticked) + this script.
public class SceneExit : MonoBehaviour
{
    [Tooltip("Scene to load, exactly as in the Scene List (e.g. PrologueCardShop)")]
    public string targetScene = "PrologueCardShop";

    [Tooltip("Which SpawnPoint in the target scene to appear at (e.g. FromDungeon). Empty = the scene's normal start")]
    public string spawnId = "FromDungeon";

    // Read by SpawnPoint in the next scene
    public static string PendingSpawnId;

    bool used;

    // Let the arrival fade and spawn placement finish before accepting travel.
    const float ArrivalGrace = 0.75f;
    float readyTime;

    void Start() => readyTime = Time.time + ArrivalGrace;

    void OnTriggerStay2D(Collider2D other)
    {
        if (used || Time.time < readyTime || !other.TryGetComponent(out SideScrollerPlayerController player))
            return;

        used = true;
        player.SetMovementEnabled(false);
        PendingSpawnId = spawnId;

        SceneFadeTransition fade = FindFirstObjectByType<SceneFadeTransition>();
        if (fade != null) fade.LoadScene(targetScene);
        else SceneManager.LoadScene(targetScene);
    }
}
