using UnityEngine;

namespace CookingGame
{
    /// <summary>Interaction target that destroys the held ingredient or empties the held plate.</summary>
    [DisallowMultipleComponent]
    public sealed class TrashBin : MonoBehaviour
    {
        [Tooltip("Stable target ID. Must not start with item- or plate- and must differ from crate and window IDs.")]
        public string targetId = "trash";

        public Vector2 Position => transform.position;
    }
}
