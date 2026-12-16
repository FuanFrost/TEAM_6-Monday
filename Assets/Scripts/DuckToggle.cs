using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Toggles the player between standing and ducked by changing the scale Y of the player
/// transform (the Duck / Crouch button calls <see cref="ToggleSize"/>). Ducking disables the Bat
/// and Bark buttons; standing up is refused when something blocks the space above the head.
/// Why: it is the "Duck" ability, one of the three abilities of the game.
/// Where to edit: scales and ceiling layers in the Inspector of the object that holds this script.
/// </summary>
public class DuckToggle : MonoBehaviour
{
    [Header("Scale Settings")]
    [Tooltip("Transform that is scaled when ducking (the Player root).")]
    [SerializeField] private Transform playerTransform;
    [Tooltip("Scale Y while standing. Must match the scale Y of the player in the scene.")]
    [SerializeField] private float normalYScale = 4f;
    [Tooltip("Scale Y while ducked.")]
    [SerializeField] private float toggledYScale = 2f;
    [Tooltip("Bat button, disabled while ducked.")]
    [SerializeField] private Button batButton;
    [Tooltip("Bark button, disabled while ducked.")]
    [SerializeField] private Button barkButton;

    [Header("Ceiling check")]
    [Tooltip("Layers that block the player from standing up (Ground + Physics Objects by default).")]
    [SerializeField] private LayerMask ceilingLayers = 136;

    private bool isToggled = false;
    private Rigidbody2D playerBody;
    private CapsuleCollider2D playerCapsule;

    /// <summary>True while the player is ducked. Read by the ability input and HUD.</summary>
    public bool IsDucked => isToggled;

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

    /// <summary>
    /// Switches between ducked and standing. Standing up is refused (with the denied sound)
    /// when a Ground / Physics Objects collider is above the head.
    /// </summary>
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
                Sfx.Play(Sound.ActionDenied, null);
                return;
            }
        }

        isToggled = willDuck;
        Sfx.Play(isToggled ? Sound.DuckDown : Sound.DuckUp, null);

        ApplyScale(newScaleY, oldHeight, newHeight);

        if (batButton != null) batButton.interactable = !isToggled;
        if (barkButton != null) barkButton.interactable = !isToggled;
    }

    /// <summary>
    /// Stands the player up immediately. Used on respawn only: it skips the ceiling check,
    /// restores the standing scale with the feet planted and re-enables the Bat and Bark buttons.
    /// Does nothing (and plays no sound) when the player is already standing.
    /// </summary>
    public void ForceStand()
    {
        if (playerTransform == null || !isToggled) return;

        float colliderHeight = playerCapsule != null ? playerCapsule.size.y : 1f;
        float oldHeight = colliderHeight * playerTransform.localScale.y;
        float newHeight = colliderHeight * normalYScale;

        isToggled = false;
        ApplyScale(normalYScale, oldHeight, newHeight);

        if (batButton != null) batButton.interactable = true;
        if (barkButton != null) barkButton.interactable = true;
    }

    /// <summary>Applies the new scale Y and moves the body so the feet stay planted.</summary>
    private void ApplyScale(float newScaleY, float oldHeight, float newHeight)
    {
        Vector3 currentScale = playerTransform.localScale;
        currentScale.y = newScaleY;
        playerTransform.localScale = currentScale;

        // The scale changes around the center, so move the body to keep the feet planted
        if (playerBody != null)
        {
            playerBody.position += Vector2.up * ((newHeight - oldHeight) * 0.5f);
        }
    }
}
