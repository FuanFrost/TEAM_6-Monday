using UnityEngine;

namespace Platformer
{
    /// <summary>
    /// Defines a rectangular region that must contain the whole camera view, not just its center.
    /// Move this object to move the region. Change BoxCollider2D Size or Offset to resize or reposition it.
    /// Larger bounds allow more camera travel and zoom-out. Keep the rectangle in the XY plane.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CameraBounds : MonoBehaviour
    {
        /// <summary>The rectangle read by Cinemachine Confiner 2D. It is not a gameplay wall or floor.</summary>
        public BoxCollider2D Shape => GetComponent<BoxCollider2D>();

        /// <summary>Returns the largest orthographic half-height that fits inside this rectangle.</summary>
        /// <param name="aspect">Output camera width divided by height. Wider views usually need a smaller zoom-out limit.</param>
        // Convert a view with half-height 1 into the rectangle's local coordinates.
        // This accounts for the bounds object's scale and rotation around Z.
        public float GetMaximumOrthographicSize(float aspect)
        {
            var shape = Shape;
            var inverse = shape.transform.worldToLocalMatrix;
            var horizontal = inverse.MultiplyVector(new Vector3(Mathf.Max(0.01f, aspect), 0f, 0f));
            var vertical = inverse.MultiplyVector(Vector3.up);
            // Add both projected axis lengths: the full view must fit on both local rectangle axes.
            float x = Mathf.Abs(horizontal.x) + Mathf.Abs(vertical.x);
            float y = Mathf.Abs(horizontal.y) + Mathf.Abs(vertical.y);
            // Reserve 0.1% space to avoid exposing an edge because of rounding. Small lower limits avoid division by zero.
            return Mathf.Max(0.001f, Mathf.Min(
                shape.size.x * 0.5f / Mathf.Max(0.0001f, x),
                shape.size.y * 0.5f / Mathf.Max(0.0001f, y)) * 0.999f);
        }

        // Apply the same non-solid setup when the component is added, reset, or edited in the Inspector.
        // Excluded contact layers do not stop Cinemachine from reading the rectangle.
        private void Reset() => ConfigureShape();
        private void OnValidate() => ConfigureShape();

        private void ConfigureShape()
        {
            var shape = Shape;
            // Resizing this collider changes camera limits, not the level's physical walls.
            shape.isTrigger = true;
            // Bounds are camera metadata, not gameplay collision or ground-check geometry.
            shape.excludeLayers = ~0;
            gameObject.layer = Physics2D.IgnoreRaycastLayer;
        }
    }
}
