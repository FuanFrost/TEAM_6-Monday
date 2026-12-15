using UnityEngine;

public class BarkSpawner : MonoBehaviour
{
    [Header("Spawner Settings")]
    [SerializeField] private GameObject prefabToSpawn;
    [SerializeField] private Transform spawnPoint;

    [Header("Collision Check")]
    [SerializeField] private float checkDistance = 2f;
    [SerializeField] private LayerMask obstacleLayers = ~0; // Checks all layers by default

    public void SpawnObject()
    {
        if (prefabToSpawn == null || spawnPoint == null) return;

        // The game is 2D, so the check must use Physics2D. The spawn point is rotated so its
        // local up axis points in front of the player.
        RaycastHit2D hit = Physics2D.Raycast(spawnPoint.position, spawnPoint.up, checkDistance, obstacleLayers);

        if (hit.collider != null)
        {
            Debug.Log("Spawn blocked by an obstacle!");
            return;
        }

        Instantiate(prefabToSpawn, spawnPoint.position, spawnPoint.rotation);
    }

    // Draws the ray in the Scene view so you can visually tune the distance
    private void OnDrawGizmosSelected()
    {
        if (spawnPoint == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawRay(spawnPoint.position, spawnPoint.up * checkDistance);
    }
}
