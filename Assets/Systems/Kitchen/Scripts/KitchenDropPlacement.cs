using UnityEngine;

namespace CookingGame
{
    /// <summary>Physics-only drop clearance, independent of keyboard focus and item ownership.</summary>
    public static class KitchenDropPlacement
    {
        public static bool TryFind(Transform player, float radius, Vector2 direction, float distance,
            LayerMask obstacles, out Vector2 placement)
        {
            Vector2 origin = player.position;
            // A plate can be taller than the player's collider. Starting its clearance circle
            // at the player's pivot puts it inside the supporting floor on every grounded drop.
            // Raise large items enough to keep their bottom above the player's feet, while
            // leaving smaller ingredient drops at their existing height.
            float feet = float.PositiveInfinity;
            foreach (var collider in player.GetComponentsInChildren<Collider2D>())
                if (collider.enabled && !collider.isTrigger)
                    feet = Mathf.Min(feet, collider.bounds.min.y);
            if (!float.IsPositiveInfinity(feet))
                origin.y = Mathf.Max(origin.y, feet + radius + 0.02f);
            placement = origin + direction * distance;
            foreach (var hit in Physics2D.CircleCastAll(origin, radius, direction, distance, obstacles))
                if (IsObstacle(hit.collider, player)) return false;
            foreach (var collider in Physics2D.OverlapCircleAll(placement, radius, obstacles))
                if (IsObstacle(collider, player)) return false;
            return true;
        }

        /// <summary>
        /// Lowers a drop so the item's visible bottom rests on the floor below it. The item size used for
        /// clearance is larger than the drawn artwork (sprites have transparent padding), which left
        /// dropped items hovering. Returns the corrected centre height, or the original one when nothing is below.
        /// </summary>
        public static float SnapToGround(Transform player, Vector2 placement, float visibleHalfHeight,
            LayerMask obstacles, float maxDrop = 3f)
        {
            Vector2 start = placement + Vector2.up * 0.3f;
            foreach (var hit in Physics2D.RaycastAll(start, Vector2.down, maxDrop + 0.3f, obstacles))
            {
                if (!IsObstacle(hit.collider, player)) continue;
                return hit.point.y + visibleHalfHeight + 0.01f;
            }
            return placement.y;
        }

        private static bool IsObstacle(Collider2D collider, Transform player)
        {
            return collider != null && !collider.isTrigger && !collider.transform.IsChildOf(player);
        }
    }
}
