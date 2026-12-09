using UnityEngine;

// Where the player appears when arriving through a SceneExit with the same Spawn Id.
// Put an empty object at the spot (e.g. just inside the right edge) and add this script.
public class SpawnPoint : MonoBehaviour
{
    [Tooltip("Must match the Spawn Id on the SceneExit that leads here (e.g. FromDungeon)")]
    public string spawnId = "FromDungeon";

    [Tooltip("Tick if the player should face left when arriving")]
    public bool faceLeft = true;

    void Start()
    {
        if (string.IsNullOrEmpty(spawnId) || SceneExit.PendingSpawnId != spawnId)
            return;

        SceneExit.PendingSpawnId = null;
        SideScrollerPlayerController player = FindFirstObjectByType<SideScrollerPlayerController>();
        if (player == null) return;

        Vector3 pos = transform.position;
        pos.z = player.transform.position.z;
        player.transform.position = pos;
        if (player.TryGetComponent(out Rigidbody2D body))
        {
            body.position = pos;
            body.linearVelocity = Vector2.zero;
        }
        if (player.TryGetComponent(out SpriteRenderer sprite))
            sprite.flipX = faceLeft;
    }
}