using UnityEngine;

namespace CookingGame
{
    /// <summary>Breathing scale (and optional colour blend) while active, e.g. the timer when time is low.</summary>
    [DisallowMultipleComponent]
    public sealed class UIPulse : MonoBehaviour
    {
        public UIMotionSettings settings;
        [Tooltip("Optional graphic tinted toward pulseColor while pulsing.")]
        public UnityEngine.UI.Graphic tintTarget;
        public Color pulseColor = new Color(1f, 0.3f, 0.3f);

        private bool active;
        private Vector3 baseScale = Vector3.one;
        private Color baseColor = Color.white;

        private void Awake() => baseScale = transform.localScale;

        public void SetActive(bool value)
        {
            if (active == value) return;
            active = value;
            if (value && tintTarget != null) baseColor = tintTarget.color;
            if (!value) Restore();
        }

        private void OnDisable() { active = false; Restore(); }

        private void Restore()
        {
            transform.localScale = baseScale;
            if (tintTarget != null && baseColor.a > 0f) tintTarget.color = baseColor;
        }

        private void Update()
        {
            if (!active || settings == null) return;
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * settings.pulseFrequency * Mathf.PI * 2f);
            transform.localScale = baseScale * Mathf.Lerp(1f, settings.pulseScale, wave);
        }
    }
}
