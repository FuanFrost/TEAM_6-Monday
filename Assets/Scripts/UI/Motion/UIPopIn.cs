using UnityEngine;

namespace CookingGame
{
    /// <summary>Fades and scales a panel in whenever it is enabled. Uses unscaled time so it also plays while paused.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    [DisallowMultipleComponent]
    public sealed class UIPopIn : MonoBehaviour
    {
        public UIMotionSettings settings;
        [Tooltip("Seconds to wait before the animation starts (used to stagger rows).")]
        [Min(0f)] public float startDelay;
        [Tooltip("Also slide in from the settings' slide offset.")]
        public bool slide;

        private CanvasGroup group;
        private RectTransform rect;
        private Vector3 baseScale;
        private Vector2 basePosition;
        private float startTime;
        private bool playing;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            rect = transform as RectTransform;
            baseScale = transform.localScale;
            if (rect != null) basePosition = rect.anchoredPosition;
        }

        private void OnEnable()
        {
            if (settings == null) return;
            startTime = Time.unscaledTime + startDelay;
            playing = true;
            Apply(0f);
        }

        private void OnDisable()
        {
            playing = false;
            if (group != null) group.alpha = 1f;
            transform.localScale = baseScale;
            if (rect != null) rect.anchoredPosition = basePosition;
        }

        private void Update()
        {
            if (!playing) return;
            float duration = slide ? Mathf.Max(settings.popInDuration, settings.slideInDuration) : settings.popInDuration;
            float t = Mathf.Clamp01((Time.unscaledTime - startTime) / duration);
            Apply(t);
            if (t >= 1f) playing = false;
        }

        private void Apply(float t)
        {
            float eased = settings.popInCurve.Evaluate(t);
            group.alpha = Mathf.Clamp01(t * 3f);
            transform.localScale = baseScale * Mathf.LerpUnclamped(settings.popInFromScale, 1f, eased);
            if (slide && rect != null) rect.anchoredPosition = basePosition + settings.slideInOffset * (1f - Mathf.Clamp01(t));
        }
    }
}
