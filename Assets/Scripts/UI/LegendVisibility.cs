using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Fades the controls legend in when it is useful and out when it only covers the kitchen.
    /// Visible during the countdown, for the first few seconds of the scene, while paused, and while a
    /// failed order has scrambled the keys (so players can read which keys swapped).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class LegendVisibility : MonoBehaviour
    {
        public KitchenRoundHost host;
        public HudSettings settings;

        private CanvasGroup group;
        private float shownSince;

        private void Awake() => group = GetComponent<CanvasGroup>();

        private void OnEnable() => shownSince = Time.unscaledTime;

        private void Update()
        {
            if (settings == null) return;
            bool show = Time.unscaledTime - shownSince < settings.legendSeconds || Input.GameInput.IsPenaltyActive;
            if (host != null && host.Round != null)
            {
                RoundPhase phase = host.Round.Snapshot.Phase;
                show |= phase == RoundPhase.Countdown || phase == RoundPhase.Paused;
            }
            float target = show ? 1f : 0f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime / settings.legendFadeSeconds);
        }
    }
}
