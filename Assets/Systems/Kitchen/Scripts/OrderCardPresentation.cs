using UnityEngine;

namespace CookingGame
{
    /// <summary>Upright recipe preview built from the same Plate prefab and vertical stack as the real plate.</summary>
    public sealed class OrderCardPresentation : MonoBehaviour
    {
        [Tooltip("Nested Plate prefab used only as a visual recipe preview. Its layout and ingredient artwork match world plates.")]
        public PlatePresentation plateView;
        [Tooltip("Optional speech-bubble backdrop. It is shown only while the customer has an order.")]
        public GameObject backdrop;
        private string orderId;

        public void Present(KitchenOrder order, KitchenRoundHost host)
        {
            if (orderId == order?.OrderId) return;
            orderId = order?.OrderId;
            plateView.gameObject.SetActive(order != null);
            if (backdrop != null) backdrop.SetActive(order != null);
            if (order == null)
                plateView.ClearContents();
            else
                plateView.PresentRecipe(order.Recipe, host);
        }
    }
}
