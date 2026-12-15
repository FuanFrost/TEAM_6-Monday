using UnityEngine;
using System.Collections;

public class BarkTimer : MonoBehaviour
{
    [SerializeField] private PointEffector2D pointEffector;
    [SerializeField] private float explosionMagnitude;
    [SerializeField] private float explosionRadius = 5f; // Fallback if no CircleCollider2D is found
    [SerializeField] private CircleCollider2D effectorCollider;

    IEnumerator Start()
    {
        ActivateNearbyBlocks();
        // 1. Find and wake up nearby blocks right before the force triggers

        // Wait for 1 second
        yield return new WaitForSeconds(1f);

        // 2. Apply the explosion force
        pointEffector.forceMagnitude = explosionMagnitude;

        // Wait for 0.5 seconds
        yield return new WaitForSeconds(0.5f);

        // Set the effector's magnitude to 0
        pointEffector.forceMagnitude = 0f;

        // Wait for 1 second before cleaning up
        yield return new WaitForSeconds(1f);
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
