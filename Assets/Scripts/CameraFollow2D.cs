using UnityEngine;

/// <summary>
/// Put this on the camera. It follows the target (the player) with a small, smooth delay.
/// </summary>
public class CameraFollow2D : MonoBehaviour
{
    [Tooltip("Object to follow, usually the Player.")]
    [SerializeField] private Transform target;

    [Tooltip("Camera position relative to the target. Z must stay negative so the camera sees the level.")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 2f, -10f);

    [Tooltip("Seconds the camera takes to catch up. 0 = no delay.")]
    [SerializeField] private float smoothTime = 0.15f;

    // SmoothDamp needs to remember the camera's speed between frames.
    private Vector3 velocity;

    // LateUpdate runs after everything has moved, which avoids camera jitter.
    private void LateUpdate()
    {
        if (target != null)
            transform.position = Vector3.SmoothDamp(transform.position, target.position + offset, ref velocity, smoothTime);
    }
}
