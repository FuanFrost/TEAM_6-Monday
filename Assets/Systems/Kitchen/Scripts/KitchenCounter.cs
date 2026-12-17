using UnityEngine;

namespace CookingGame
{
    /// <summary>A surface where a plate rests. The kitchen never leaves plates on the floor when counters exist.</summary>
    [DisallowMultipleComponent]
    public sealed class KitchenCounter : MonoBehaviour
    {
        [Tooltip("Where the plate sits. Leave empty to use this object's position.")]
        public Transform snapPoint;

        public Vector2 Position => snapPoint != null ? (Vector2)snapPoint.position : (Vector2)transform.position;
    }
}
