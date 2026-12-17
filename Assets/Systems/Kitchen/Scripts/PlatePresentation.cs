using System.Collections.Generic;
using UnityEngine;

namespace CookingGame
{
    /// <summary>One composer for placed plates, carried plates and customer recipe previews.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PlatePresentation : MonoBehaviour
    {
        [Tooltip("Authored Contents child. Its vertical layout positions ingredient visuals in deposit order.")]
        public PlateContentLayout contents;
        [Tooltip("Reusable non-colliding ingredient visual, shared by plates and recipe previews.")]
        public SpriteRenderer ingredientPrefab;
        public float spacing = -0.2f;
        public float startOffset = 0.5f;
        [Range(0f, 0.3f)] public float scaleStep = 0.05f;
        [Range(0.1f, 2f)] public float ingredientScale = 1f;
        [Header("Side-by-side layout (order bubbles)")]
        [Tooltip("Show ingredients in one row on the plate instead of a stack.")]
        public bool horizontal;
        public float rowSpacing = 0.6f;
        public float rowMaxWidth = 1.6f;
        public float rowHeight = 0.15f;
        [Min(1)] public int rowColumns = 3;
        public float rowLineHeight = 0.9f;

        public void Refresh(PlateItem plate, KitchenRoundHost host, bool isFollower)
        {
            var ids = new List<string>();
            if (plate.Contents is AssemblyPlateContents assembly)
                foreach (var ingredient in assembly.Ingredients) ids.Add(ingredient.IngredientId);
            PresentContents(ids, host, isFollower ? 20 : 10);
        }

        /// <summary>Displays a recipe without creating an inventory item or an interaction target.</summary>
        public void PresentRecipe(IReadOnlyList<string> ingredientIds, KitchenRoundHost host)
        {
            host.PresentPlate(GetComponent<SpriteRenderer>());
            // Recipe plates sit above the order bubble; world and carried plates stay behind the cooks.
            var group = GetComponent<UnityEngine.Rendering.SortingGroup>();
            if (group != null) group.sortingOrder = 40;
            PresentContents(ingredientIds, host, 40);
        }

        private void PresentContents(IReadOnlyList<string> ingredientIds, KitchenRoundHost host, int baseOrder)
        {
            var renderer = GetComponent<SpriteRenderer>();
            renderer.sortingOrder = baseOrder;
            ClearContents();
            if (contents == null || ingredientPrefab == null) return;
            // The root normalizes the plate sprite; contents retain their authored world-unit size.
            contents.transform.localScale = new Vector3(1f / transform.localScale.x, 1f / transform.localScale.y, 1f);
            contents.spacing = spacing;
            contents.startOffset = startOffset;
            contents.scaleStep = scaleStep;
            contents.ingredientScale = ingredientScale;
            contents.horizontal = horizontal;
            contents.rowSpacing = rowSpacing;
            contents.rowMaxWidth = rowMaxWidth;
            contents.rowHeight = rowHeight;
            contents.rowColumns = rowColumns;
            contents.rowLineHeight = rowLineHeight;
            for (int i = 0; i < ingredientIds.Count; i++)
            {
                var visual = Instantiate(ingredientPrefab, contents.transform);
                visual.name = "Ingredient " + i;
                visual.sortingLayerID = renderer.sortingLayerID;
                visual.sortingOrder = baseOrder + i + 1;
            }
            contents.Refresh();
            for (int i = 0; i < ingredientIds.Count; i++)
            {
                var visual = contents.transform.GetChild(i).GetComponent<SpriteRenderer>();
                Vector3 layoutScale = visual.transform.localScale;
                var definition = host.Definition(ingredientIds[i]);
                if (definition != null) definition.Present(visual, false);
                visual.transform.localScale = Vector3.Scale(visual.transform.localScale, layoutScale);
            }
        }

        public void ClearContents()
        {
            if (contents != null) contents.Clear();
        }
    }
}
