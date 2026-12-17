using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Arranges child transforms vertically with configurable spacing.
    /// Negative spacing creates overlap so ingredients stack tightly on a plate.
    /// </summary>
    public sealed class PlateContentLayout : MonoBehaviour
    {
        [Tooltip("Vertical spacing between ingredient sprites in world units. Negative values create overlap.")]
        public float spacing = -0.15f;
        [Tooltip("Y offset from the parent center where the first ingredient starts. Positive moves up.")]
        public float startOffset = 0.7f;
        [Tooltip("How much each successive ingredient is scaled down to create a tapered stack effect. 0 = no scaling.")]
        [Range(0f, 0.3f)] public float scaleStep = 0.05f;
        [Tooltip("Base scale multiplier for all ingredient sprites on this plate.")]
        [Range(0.1f, 2f)] public float ingredientScale = 1.2f;

        /// <summary>Repositions all current children vertically.</summary>
        public void Refresh()
        {
            int count = transform.childCount;
            for (int i = 0; i < count; i++)
            {
                // Reverse child access: last ingredient added sits at the visual top of the stack.
                var child = transform.GetChild(count - 1 - i);
                float y = startOffset + i * spacing;
                child.localPosition = new Vector3(0f, y, 0f);
                float s = ingredientScale * (1f - i * scaleStep);
                child.localScale = Vector3.one * Mathf.Max(0.2f, s);
            }
        }

        /// <summary>Destroys all current ingredient visuals.</summary>
        public void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                // Detach immediately: Destroy is deferred until frame end in Play Mode.
                child.gameObject.SetActive(false);
                child.SetParent(null);
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }
        }
    }
}
