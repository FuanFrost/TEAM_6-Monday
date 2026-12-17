using UnityEngine;

namespace CookingGame
{
    /// <summary>Reusable scene target; delivery rules and consumption belong to KitchenRound.</summary>
    [DisallowMultipleComponent]
    public sealed class SubmissionStation : MonoBehaviour
    {
        public string targetId = "submission";
        public Transform visualAnchor;
        public Vector2 Position => visualAnchor != null ? (Vector2)visualAnchor.position : (Vector2)transform.position;
    }
}
