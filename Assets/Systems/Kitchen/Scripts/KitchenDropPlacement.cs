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

        private static bool IsObstacle(Collider2D collider, Transform player)
        {
            return collider != null && !collider.isTrigger && !collider.transform.IsChildOf(player);
        }
    }
}
