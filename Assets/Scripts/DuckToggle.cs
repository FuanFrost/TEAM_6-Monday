using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
public class DuckToggle : MonoBehaviour
{
    [Header("Scale Settings")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float normalYScale = 4f;
    [SerializeField] private float toggledYScale = 2f;
    [SerializeField] private Button batButton;
    [SerializeField] private Button barkButton;

    [Header("Ceiling check")]
    [Tooltip("Layers that block the player from standing up (Ground + Physics Objects by default).")]
    [SerializeField] private LayerMask ceilingLayers = 136;

    private bool isToggled = false;
    private Rigidbody2D playerBody;
    private CapsuleCollider2D playerCapsule;

    private void Awake()
    {
        if (playerTransform == null) return;
        playerBody = playerTransform.GetComponent<Rigidbody2D>();
        playerCapsule = playerTransform.GetComponent<CapsuleCollider2D>();

        if (!Mathf.Approximately(playerTransform.localScale.y, normalYScale))
        {
            Debug.LogWarning("DuckToggle: the player scale Y is not Normal Y Scale, the duck will snap to the set values.", this);
        }
    }

    public void ToggleSize()
    {
        if (playerTransform == null) return;

        bool willDuck = !isToggled;
        float newScaleY = willDuck ? toggledYScale : normalYScale;
        float oldScaleY = playerTransform.localScale.y;

        // Height of the collider in world units before and after the change
        float colliderHeight = playerCapsule != null ? playerCapsule.size.y : 1f;
        float oldHeight = colliderHeight * oldScaleY;
        float newHeight = colliderHeight * newScaleY;

        // Standing up needs free space above, otherwise stay ducked
        if (!willDuck && playerCapsule != null && playerBody != null)
        {
            Vector2 standingSize = new Vector2(playerCapsule.size.x * playerTransform.localScale.x, newHeight) * 0.95f;
            Vector2 standingCenter = new Vector2(playerCapsule.bounds.center.x, playerCapsule.bounds.min.y + newHeight * 0.5f);
            if (Physics2D.OverlapBox(standingCenter, standingSize, 0f, ceilingLayers) != null)
            {
                return;
            }
        }

        isToggled = willDuck;

        Vector3 currentScale = playerTransform.localScale;
        currentScale.y = newScaleY;
        playerTransform.localScale = currentScale;

        // The scale changes around the center, so move the body to keep the feet planted
        if (playerBody != null)
        {
            playerBody.position += Vector2.up * ((newHeight - oldHeight) * 0.5f);
        }

        batButton.interactable = !isToggled;
        barkButton.interactable = !isToggled;
    }
}
