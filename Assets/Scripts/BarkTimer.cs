using UnityEngine;
using System.Collections;

/// <summary>
/// Fuse and explosion of a Bark: blinks faster and faster, then wakes up nearby blocks, pushes
/// them with the PointEffector2D, plays the explosion sound and raises <see cref="Detonated"/>.
/// Why: the Bark ability needs a readable fuse before the blast.
/// Where to edit: fuse time, force and blink look in the Inspector of the Bark prefab.
/// </summary>
public class BarkTimer : MonoBehaviour
{
    /// <summary>
    /// Raised at detonation with the blast position and radius (world units, the same radius used
    /// to wake up blocks). Other systems (enemies, bells, effects) can react to it.
    /// </summary>
    public static event System.Action<Vector2, float> Detonated;

    [Tooltip("Effector that pushes things away from the bark when the force is applied.")]
    [SerializeField] private PointEffector2D pointEffector;
    [Tooltip("Force of the explosion pulse (PointEffector2D force magnitude).")]
    [SerializeField] private float explosionMagnitude;
    [Tooltip("Fallback blast radius in world units, used if there is no effector collider.")]
    [SerializeField] private float explosionRadius = 5f; // Fallback if no CircleCollider2D is found
    [Tooltip("Circle collider of the effector. Its radius (times the scale) is the blast radius.")]
    [SerializeField] private CircleCollider2D effectorCollider;

    [Header("Timing")]
    [Tooltip("Seconds between spawning and the explosion.")]
    [SerializeField] private float fuseTime = 1f;
    [Tooltip("How long the explosion force lasts. 0.5 threw blocks at about 95 m/s, so it is shorter now.")]
    [SerializeField] private float pulseDuration = 0.15f;
    [Tooltip("Seconds the bark stays after the pulse before it is destroyed.")]
    [SerializeField] private float cleanupDelay = 1f;

    [Header("Fuse telegraph")]
    [Tooltip("Optional. Found automatically on this object or its children.")]
    [SerializeField] private SpriteRenderer fuseRenderer;
    [Tooltip("Color the sprite blinks towards while the fuse burns.")]
    [SerializeField] private Color fuseFlashColor = new Color(1f, 0.35f, 0.2f);
    [Tooltip("Blinks per second at the start of the fuse.")]
    [SerializeField] private float blinkStartHz = 3f;
    [Tooltip("Blinks per second right before the explosion.")]
    [SerializeField] private float blinkEndHz = 12f;
    [Tooltip("How much the bark grows at each blink (0.1 = 10 percent).")]
    [SerializeField, Range(0f, 0.3f)] private float pulseScale = 0.1f;

    IEnumerator Start()
    {
        if (fuseRenderer == null) fuseRenderer = GetComponentInChildren<SpriteRenderer>();
        Color baseColor = fuseRenderer != null ? fuseRenderer.color : Color.white;
        Vector3 baseScale = transform.localScale;

        // Blink faster and faster until the bark goes off
        float elapsed = 0f;
        float phase = 0f;
        while (elapsed < fuseTime)
        {
            float t = fuseTime > 0f ? elapsed / fuseTime : 1f;
            phase += Mathf.Lerp(blinkStartHz, blinkEndHz, t) * Time.deltaTime * Mathf.PI * 2f;
            float wave = (Mathf.Sin(phase) + 1f) * 0.5f;
            if (fuseRenderer != null) fuseRenderer.color = Color.Lerp(baseColor, fuseFlashColor, wave);
            transform.localScale = baseScale * (1f + pulseScale * wave);
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (fuseRenderer != null) fuseRenderer.color = baseColor;
        transform.localScale = baseScale;

        // Wake up nearby blocks right before the force triggers, not when the bark spawns
        float blastRadius = GetBlastRadius();
        ActivateNearbyBlocks(blastRadius);
        Sfx.Play(Sound.BarkExplode, null);
        Detonated?.Invoke(pointEffector.transform.position, blastRadius);

        // Apply the explosion force
        pointEffector.forceMagnitude = explosionMagnitude;
        yield return new WaitForSeconds(pulseDuration);

        // Set the effector's magnitude to 0
        pointEffector.forceMagnitude = 0f;

        yield return new WaitForSeconds(cleanupDelay);
        Destroy(gameObject);
    }

    /// <summary>Blast radius in world units: matches the effector's CircleCollider2D, or the fallback.</summary>
    private float GetBlastRadius()
    {
        return effectorCollider != null ? effectorCollider.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y) : explosionRadius;
    }

    /// <summary>Turns the "Block" bodies inside the blast radius dynamic so the force can move them.</summary>
    private void ActivateNearbyBlocks(float radius)
    {

        // Find all 2D colliders inside the radius
        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(pointEffector.transform.position, radius);

        foreach (Collider2D hit in hitColliders)
        {
            if (hit.CompareTag("Block"))
            {
                Rigidbody2D rb = hit.attachedRigidbody;
                if (rb != null)
                {
                    rb.bodyType = RigidbodyType2D.Dynamic;
                    // Fast blocks should not tunnel through the ground
                    rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                }
            }
        }
    }

    // Optional: Draws the radius in the Scene view for easier debugging
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 center = pointEffector != null ? pointEffector.transform.position : transform.position;
        Gizmos.DrawWireSphere(center, explosionRadius);
    }
}
