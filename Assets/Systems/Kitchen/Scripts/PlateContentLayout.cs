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

        [Header("Side-by-side layout (order bubbles)")]
        [Tooltip("Lay ingredients out in one row instead of a stack, so none hides another.")]
        public bool horizontal;
        [Tooltip("Preferred distance between neighbouring ingredients in the row.")]
        public float rowSpacing = 0.6f;
        [Tooltip("The row is squeezed to fit this total width when there are many ingredients.")]
        public float rowMaxWidth = 1.6f;
        [Tooltip("Height of the bottom row above the parent center.")]
        public float rowHeight = 0.15f;
        [Tooltip("Ingredients per row before a new row starts below the previous one (reads left to right, then top to bottom).")]
        [Min(1)] public int rowColumns = 3;
        [Tooltip("Vertical distance between rows.")]
        public float rowLineHeight = 0.9f;

        /// <summary>Repositions all current children vertically, or in a row when Horizontal is on.</summary>
        public void Refresh()
        {
            int count = transform.childCount;
            if (horizontal)
            {
                int columns = Mathf.Max(1, rowColumns);
                int rowCount = Mathf.CeilToInt(count / (float)columns);
                for (int i = 0; i < count; i++)
                {
                    int row = i / columns, column = i % columns;
                    int inRow = Mathf.Min(columns, count - row * columns);
                    float step = inRow > 1 ? Mathf.Min(rowSpacing, rowMaxWidth / (inRow - 1)) : 0f;
                    var child = transform.GetChild(i);
                    // The first row is the TOP one, so the order reads left to right, then top to bottom. The last row
                    // keeps the base height, so the bubble still grows upwards as before.
                    float y = rowHeight + (rowCount - 1 - row) * rowLineHeight;
                    child.localPosition = new Vector3((column - (inRow - 1) * 0.5f) * step, y, 0f);
                    child.localScale = Vector3.one * ingredientScale;
                }
                return;
            }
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
