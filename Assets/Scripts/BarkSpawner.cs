using UnityEngine;

/// <summary>Spawns the bark ahead of Ted, handles blocked spawn positions and enforces the shared ability cooldown.
/// Edit references on MainGame's Bark button and timing in AbilitySettings.asset.</summary>
public class BarkSpawner : MonoBehaviour
{
    [Header("Spawner Settings")]
    [Tooltip("Bark prefab spawned by the Bark button.")]
    [SerializeField] private GameObject prefabToSpawn;
    [Tooltip("Child transform whose up axis points ahead of Ted.")]
    [SerializeField] private Transform spawnPoint;

    [Header("Collision Check")]
    [Tooltip("Distance checked ahead of the spawn point for blocking geometry.")]
    [SerializeField] private float checkDistance = 2f;
    [Tooltip("Physics layers checked before placing a bark.")]
    [SerializeField] private LayerMask obstacleLayers = ~0; // Checks all layers by default

    [Header("Blocked spawn")]
    [Tooltip("If the ray hits an obstacle, spawn the bark in front of it instead of doing nothing.")]
    [SerializeField] private bool spawnAtObstacleWhenBlocked = true;
    [Tooltip("Distance kept in front of a blocking surface.")]
    [SerializeField] private float blockedSpawnBackoff = 1.2f;

    [Header("Cooldown")]
    [Tooltip("Optional. Supplies barkCooldown. Empty = no cooldown (old behaviour). Asset: Assets/Settings/Gameplay/AbilitySettings.asset")]
    [SerializeField] private AbilitySettings abilities;

    // Time.time when the next bark is allowed
    private float readyTime;

    /// <summary>True when the cooldown has finished and a bark can be spawned. AbilityHud reads it to grey out the button.</summary>
    public bool IsReady => Time.time >= readyTime;

    /// <summary>
    /// Cooldown progress from 0 (just barked) to 1 (ready). Drives the radial fill on the Bark button.
    /// Always 1 when there is no cooldown.
    /// </summary>
    public float CooldownProgress
    {
        get
        {
            float cooldown = abilities != null ? abilities.barkCooldown : 0f;
            if (cooldown <= 0f) return 1f;
            return Mathf.Clamp01(1f - (readyTime - Time.time) / cooldown);
        }
    }

    /// <summary>
    /// Spawns the bark in front of Ted (wired to the Bark button, called by AbilityInput).
    /// Refused with the ActionDenied sound while the cooldown runs. If the ray hits an obstacle the bark
    /// is placed in front of it (see Blocked spawn). Tune the cooldown in AbilitySettings.
    /// </summary>
    public void SpawnObject()
    {
        if (prefabToSpawn == null || spawnPoint == null) return;

        if (!IsReady)
        {
            Sfx.Play(Sound.ActionDenied, null);
            return;
        }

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

        if (abilities != null) readyTime = Time.time + abilities.barkCooldown;
    }

    // Draws the ray in the Scene view so you can visually tune the distance
    private void OnDrawGizmosSelected()
    {
        if (spawnPoint == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawRay(spawnPoint.position, spawnPoint.up * checkDistance);
    }
}
