using UnityEngine;

namespace CookingGame
{
    public sealed class ScorePresentation : MonoBehaviour
    {
        public TextMesh label;

        public void Present(KitchenSnapshot snapshot)
        {
            if (label == null) return;
            label.text = "Score " + snapshot.Score + "    Streak " + snapshot.Streak + "    x" + snapshot.Multiplier
                + "\nServed " + snapshot.CompletedOrders + "    Failed " + snapshot.FailedOrders;
        }
    }
}
