using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// A station that cooks one ingredient into another (e.g. the oven turns bread into toast).
    /// KitchenRound owns the timer; this component only registers the recipe and draws progress.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CookingStation : MonoBehaviour
    {
        [Tooltip("Stable target ID, unique among crates, counters and the serving window.")]
        public string targetId = "oven";
        [Tooltip("Raw ingredient the station accepts.")]
        public IngredientDefinition input;
        [Tooltip("Cooked ingredient it produces.")]
        public IngredientDefinition output;
        [Tooltip("Seconds needed to cook.")]
        [Min(0.5f)] public float cookSeconds = 4f;
        [Tooltip("Where the interaction prompt hovers, in world units from this object.")]
        public Transform promptPoint;
        [Header("Feedback (authored in the scene)")]
        public SpriteRenderer icon;
        public SpriteRenderer barBackground;
        public SpriteRenderer barFill;
        [Tooltip("Bar fill width in world units when full.")]
        [Min(0.1f)] public float barWidth = 1.4f;
        [Tooltip("Scale pulse of the icon when the food is ready.")]
        [Min(0f)] public float readyPulse = 0.12f;
        [Tooltip("Pulse speed in cycles per second.")]
        [Min(0.1f)] public float readyPulseSpeed = 3f;

        public Vector2 Position => promptPoint != null ? (Vector2)promptPoint.position : (Vector2)transform.position;
        public KitchenRoundHost Host { get; set; }

        private Vector3 iconBaseScale = Vector3.one;
        private bool scaleCaptured;

        private void Update()
        {
            if (Host == null || Host.Round == null) return;
            StationInfo info = null;
            foreach (var candidate in Host.Round.Snapshot.Stations)
                if (candidate.TargetId == targetId) { info = candidate; break; }
            if (info == null) return;

            var shown = info.Empty ? null : (info.Done ? output : input);
            if (icon != null)
            {
                icon.enabled = shown != null;
                if (shown != null)
                {
                    shown.Present(icon, false);
                    if (!scaleCaptured) { iconBaseScale = icon.transform.localScale; scaleCaptured = true; }
                    float pulse = info.Done ? 1f + Mathf.Sin(Time.time * readyPulseSpeed * Mathf.PI * 2f) * readyPulse : 1f;
                    icon.transform.localScale = iconBaseScale * pulse;
                }
                else scaleCaptured = false;
            }
            bool cooking = !info.Empty && !info.Done;
            if (barBackground != null) barBackground.enabled = cooking;
            if (barFill != null)
            {
                barFill.enabled = cooking;
                var scale = barFill.transform.localScale;
                scale.x = Mathf.Max(0.001f, barWidth * info.Progress);
                barFill.transform.localScale = scale;
                var pos = barFill.transform.localPosition;
                pos.x = -barWidth * 0.5f + scale.x * 0.5f;
                barFill.transform.localPosition = pos;
            }
        }
    }
}
