using UnityEngine;

namespace CookingGame
{
    /// <summary>One-shot scale punch for score, streak and coin feedback. Call <see cref="Play"/>.</summary>
    [DisallowMultipleComponent]
    public sealed class UIPunch : MonoBehaviour
    {
        public UIMotionSettings settings;

        private Vector3 baseScale = Vector3.one;
        private float startTime = -10f;

        private void Awake() => baseScale = transform.localScale;
        private void OnDisable() => transform.localScale = baseScale;

        public void Play() => startTime = Time.unscaledTime;

        private void Update()
        {
            if (settings == null) return;
            float t = (Time.unscaledTime - startTime) / settings.punchDuration;
            if (t > 1f) { if (transform.localScale != baseScale) transform.localScale = baseScale; return; }
            float k = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            transform.localScale = baseScale * Mathf.Lerp(1f, settings.punchScale, k);
        }
    }
}
