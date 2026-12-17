using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Upright recipe preview built from the same Plate prefab as the real plate. When a speech bubble is
    /// authored, the bubble grows with the number of ingredients (more columns wide, extra rows tall).
    /// </summary>
    public sealed class OrderCardPresentation : MonoBehaviour
    {
        [Tooltip("Nested Plate prefab used only as a visual recipe preview. Its layout and ingredient artwork match world plates.")]
        public PlatePresentation plateView;
        [Tooltip("Optional speech-bubble root. It is shown only while the customer has an order.")]
        public GameObject backdrop;
        [Tooltip("Sliced bubble body that is resized to wrap the ingredients. Needs Draw Mode: Sliced.")]
        public SpriteRenderer bubbleBody;
        [Tooltip("Small tail under the bubble, kept centred beneath it.")]
        public Transform bubbleTail;
        [Tooltip("Extra space around the ingredients (x = left and right, y = top and bottom).")]
        public Vector2 bubblePadding = new Vector2(0.45f, 0.3f);
        [Tooltip("Smallest bubble size so one or two ingredients do not look cramped.")]
        public Vector2 bubbleMinSize = new Vector2(1.4f, 1.1f);
        [Tooltip("Height of the bubble's bottom edge above the card origin.")]
        public float bubbleBottom = -0.3f;
        private string orderId;

        public void Present(KitchenOrder order, KitchenRoundHost host)
        {
            if (orderId == order?.OrderId) return;
            orderId = order?.OrderId;
            plateView.gameObject.SetActive(order != null);
            if (backdrop != null) backdrop.SetActive(order != null);
            if (order == null)
            {
                plateView.ClearContents();
                return;
            }
            // The first row must be set before the ingredients are laid out; the bubble is sized afterwards.
            if (bubbleBody != null && plateView.horizontal)
                plateView.rowHeight = bubbleBottom + bubblePadding.y + plateView.ingredientScale * 0.5f;
            plateView.PresentRecipe(order.Recipe, host);
            FitBubble(order.Recipe.Count);
        }

        private void FitBubble(int ingredientCount)
        {
            if (bubbleBody == null || !plateView.horizontal) return;
            int columns = Mathf.Max(1, plateView.rowColumns);
            int rows = Mathf.Max(1, Mathf.CeilToInt(ingredientCount / (float)columns));
            int widest = Mathf.Min(columns, Mathf.Max(1, ingredientCount));
            float itemSize = plateView.ingredientScale;
            float width = Mathf.Max(bubbleMinSize.x, (widest - 1) * plateView.rowSpacing + itemSize + bubblePadding.x * 2f);
            float height = Mathf.Max(bubbleMinSize.y, (rows - 1) * plateView.rowLineHeight + itemSize + bubblePadding.y * 2f);
            bubbleBody.size = new Vector2(width, height);
            bubbleBody.transform.localPosition = new Vector3(0f, bubbleBottom, 0f);
            if (bubbleTail != null) bubbleTail.localPosition = new Vector3(0f, bubbleBottom + 0.08f, 0f);
        }
    }
}
