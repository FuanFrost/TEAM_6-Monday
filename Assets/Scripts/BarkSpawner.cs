using UnityEngine;

public class Barkpawner : MonoBehaviour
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

        // Casts a ray forward from the spawnPoint for 'checkDistance' units
        bool isBlocked = Physics.Raycast(spawnPoint.position, spawnPoint.forward, checkDistance, obstacleLayers);

        if (isBlocked)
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
        Gizmos.DrawRay(spawnPoint.position, spawnPoint.forward * checkDistance);
    }
}
