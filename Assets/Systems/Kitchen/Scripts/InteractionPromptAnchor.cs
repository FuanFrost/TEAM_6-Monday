using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Stores prompt settings on a box or world-item prefab.
    /// The presenter draws the prompt on a screen-space canvas; this component does not enable interaction.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InteractionPromptAnchor : MonoBehaviour
    {
        [Tooltip("Prompt artwork used for this target. Assign Interact Prompt.prefab. A different prefab changes this target's prompt appearance; leave empty to use the player's presenter default.")]
        public InteractPrompt promptPrefab;
        [Tooltip("Prompt offset from the interaction point, in world units. Positive X moves it right; positive Y moves it up. Larger Y separates it from the item label. This does not change interaction distance.")]
        public Vector2 worldOffset = new Vector2(0f, 1.1f);
    }
}
