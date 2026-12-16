using UnityEngine;

/// <summary>
/// A thrown handcuff or witch hex: flies in a straight line, hurts Ted on contact and breaks on
/// the ground, on blocks or after its lifetime runs out.
///
/// Why: enemy attacks must be readable and dodgeable. A straight, constant-speed shot at a known
/// height is what lets the player learn "duck under the cuffs" or "keep moving past the hex".
/// Where to edit: Assets/Prefabs/Enemies (Cuffs and Hex prefabs: trigger Collider2D + kinematic
/// Rigidbody2D + this script). Speed, lifetime and height come from the EnemySettings asset.
/// Spawned by <see cref="Enemy"/>.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class EnemyProjectile : MonoBehaviour
{
    [Tooltip("Layers that stop the projectile. Empty (Nothing) = the Ground and Block layers are used.")]
    [SerializeField] private LayerMask breakOn;

    [Tooltip("ON: the projectile rotates to face its flight direction (cuffs). OFF: it keeps its rotation (round hexes).")]
    [SerializeField] private bool rotateToDirection = false;

    private Vector2 direction = Vector2.right;
    private float speed;
    private float dieAt;

    private void Awake()
    {
        // Fallback so a freshly dropped prefab still collides with the right things.
        if (breakOn.value == 0) breakOn = LayerMask.GetMask("Ground", "Block");

        // The collider must be a trigger and the body kinematic: the projectile moves itself.
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    /// <summary>
    /// Starts the flight. Called by <see cref="Enemy"/> right after it spawns the projectile.
    /// </summary>
    /// <param name="flyDirection">Direction of travel (will be normalized).</param>
    /// <param name="flySpeed">Units per second.</param>
    /// <param name="lifetime">Seconds before the projectile disappears.</param>
    public void Launch(Vector2 flyDirection, float flySpeed, float lifetime)
    {
        direction = flyDirection.sqrMagnitude > 0.0001f ? flyDirection.normalized : Vector2.right;
        speed = flySpeed;
        dieAt = Time.time + lifetime;
        if (rotateToDirection)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void Update()
    {
        transform.position += (Vector3)(direction * (speed * Time.deltaTime));
        if (Time.time >= dieAt) Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerRespawn player = other.GetComponentInParent<PlayerRespawn>();
        if (player != null)
        {
            player.Hit();
            Destroy(gameObject);
            return;
        }

        if ((breakOn.value & (1 << other.gameObject.layer)) != 0) Destroy(gameObject);
    }
}
