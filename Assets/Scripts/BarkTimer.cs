using UnityEngine;
using System.Collections;

public class BarkTimer : MonoBehaviour
{
    [SerializeField] private PointEffector2D pointEffector;
    [SerializeField] private float explosionMagnitude;
    [SerializeField] private float explosionRadius = 5f; // Fallback if no CircleCollider2D is found
    [SerializeField] private CircleCollider2D effectorCollider;

    [Header("Timing")]
    [SerializeField] private float fuseTime = 1f;
    [Tooltip("How long the explosion force lasts. 0.5 threw blocks at about 95 m/s, so it is shorter now.")]
    [SerializeField] private float pulseDuration = 0.15f;
    [SerializeField] private float cleanupDelay = 1f;

    [Header("Fuse telegraph")]
    [Tooltip("Optional. Found automatically on this object or its children.")]
    [SerializeField] private SpriteRenderer fuseRenderer;
    [SerializeField] private Color fuseFlashColor = new Color(1f, 0.35f, 0.2f);
    [SerializeField] private float blinkStartHz = 3f;
    [SerializeField] private float blinkEndHz = 12f;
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
        ActivateNearbyBlocks();

        // Apply the explosion force
        pointEffector.forceMagnitude = explosionMagnitude;
        yield return new WaitForSeconds(pulseDuration);

        // Set the effector's magnitude to 0
        pointEffector.forceMagnitude = 0f;

        yield return new WaitForSeconds(cleanupDelay);
        Destroy(gameObject);
    }

    private void ActivateNearbyBlocks()
    {
        // Match the radius to the PointEffector's CircleCollider2D
        float radius = effectorCollider != null ? effectorCollider.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y) : explosionRadius;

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
