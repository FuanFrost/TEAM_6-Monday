using System;
using System.Collections.Generic;
using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Draws the one held item using the player's recent positions.
    /// This visual has no collider and never determines whether an item is held.
    /// </summary>
    public sealed class FollowerPresentation : MonoBehaviour
    {
        [Tooltip("Distance behind the player along their recent path, in world units. Larger values increase the gap while moving; 0 follows the current position. This is not a delay in seconds.")]
        [Min(0f)] public float trailingDistance = 0.9f;
        [Tooltip("Offset added to the follow position, in world units. Positive X moves it right; positive Y moves it up. This stays aligned to the world when the player turns.")]
        public Vector2 restingOffset = new Vector2(0f, 0.7f);
        [Tooltip("How quickly the visual approaches its target position. Higher values respond faster; lower values produce slower movement. Does not affect item ownership or player speed.")]
        [Min(0.1f)] public float smoothing = 12f;
        private readonly List<Vector2> history = new List<Vector2>();
        private SpriteRenderer visual;
        private string presentedItemId;
        private float stationaryTime;

        /// <summary>Forgets previous positions after a new session, item change or teleport.</summary>
        public void ResetHistory(Vector2 playerPosition)
        {
            stationaryTime = 0f;
            history.Clear();
            history.Add(playerPosition);
            transform.position = playerPosition + restingOffset;
        }

        /// <summary>Draws current held state. A zero time step freezes movement but still updates artwork.</summary>
        public void Present(IItem item, Action<SpriteRenderer> configureVisual, Vector2 playerPosition, float deltaTime)
        {
            if (visual == null)
            {
                visual = GetComponent<SpriteRenderer>();
                if (visual == null)
                    visual = gameObject.AddComponent<SpriteRenderer>();
                visual.sortingOrder = 20;
            }
            // Reset instead of moving the visual across an old path after an item change or a large teleport.
            bool changed = presentedItemId != item?.InstanceId;
            if (history.Count == 0 || Vector2.Distance(history[history.Count - 1], playerPosition) > 8f || changed)
                ResetHistory(playerPosition);
            presentedItemId = item?.InstanceId;

            if (item == null || configureVisual == null)
            {
                visual.enabled = false;
                return;
            }

            configureVisual(visual);
            visual.enabled = visual.sprite != null;
            if (!visual.enabled)
                return;

            // After configureVisual runs, plate contents child transforms may have been added.
            // Ensure the base plate sprite is behind them.
            visual.sortingOrder = 20;

            if (deltaTime <= 0f)
                return;

            // Ignore position changes below 0.03 world units so tiny movements do not fill the history.
            if (Vector2.Distance(history[history.Count - 1], playerPosition) > 0.03f)
            {
                history.Add(playerPosition);
                stationaryTime = 0f;
            }
            else
                stationaryTime += deltaTime;
            // Bound history even after very long sessions.
            if (history.Count > 256)
                history.RemoveAt(0);
            Vector2 target = playerPosition;
            float remaining = trailingDistance;
            // Walk backward through the path until the requested trailing distance is reached.
            for (int i = history.Count - 1; i > 0; i--)
            {
                float length = Vector2.Distance(history[i], history[i - 1]);
                if (length >= remaining)
                {
                    target = Vector2.Lerp(history[i], history[i - 1], remaining / length);
                    if (i > 1)
                        history.RemoveRange(0, i - 1);
                    break;
                }
                remaining -= length;
                target = history[i - 1];
            }
            // Once stationary, settle beside the player rather than remaining far behind.
            target = Vector2.Lerp(target, playerPosition, Mathf.Clamp01((stationaryTime - 0.2f) * 2f));
            target += restingOffset;
            transform.position = Vector2.Lerp(transform.position, target, 1f - Mathf.Exp(-smoothing * deltaTime));
        }
    }
}
