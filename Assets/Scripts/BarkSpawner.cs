using UnityEngine;

public class BarkSpawner : MonoBehaviour
{
    [Header("Spawner Settings")]
    [SerializeField] private GameObject prefabToSpawn;
    [SerializeField] private Transform spawnPoint;

    [Header("Collision Check")]
    [SerializeField] private float checkDistance = 2f;
    [SerializeField] private LayerMask obstacleLayers = ~0; // Checks all layers by default

    [Header("Blocked spawn")]
    [Tooltip("If the ray hits an obstacle, spawn the bark in front of it instead of doing nothing.")]
    [SerializeField] private bool spawnAtObstacleWhenBlocked = true;
    [SerializeField] private float blockedSpawnBackoff = 1.2f;

    public void SpawnObject()
    {
        if (prefabToSpawn == null || spawnPoint == null) return;

        // The game is 2D, so the check must use Physics2D. The spawn point is rotated so its
        // local up axis points in front of the player.
        Vector2 direction = spawnPoint.up;
        RaycastHit2D hit = Physics2D.Raycast(spawnPoint.position, direction, checkDistance, obstacleLayers);

        Vector3 position = spawnPoint.position;
        if (hit.collider != null)
        {
            if (!spawnAtObstacleWhenBlocked) return;
            // Place it just in front of the obstacle, never behind the spawn point
            float distance = Mathf.Max(0f, hit.distance - blockedSpawnBackoff);
            position = spawnPoint.position + (Vector3)(direction * distance);
        }

        Instantiate(prefabToSpawn, position, spawnPoint.rotation);
    }

    // Draws the ray in the Scene view so you can visually tune the distance
    private void OnDrawGizmosSelected()
    {
        if (spawnPoint == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawRay(spawnPoint.position, spawnPoint.up * checkDistance);
    }
}
