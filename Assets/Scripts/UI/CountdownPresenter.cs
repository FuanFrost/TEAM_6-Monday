using TMPro;
using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Shows a big 3-2-1 before the round and a short "COOK!" when it starts. Each number pops in large and
    /// settles to normal size. Uses unscaled time so it still animates if time is frozen by a pause.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CountdownPresenter : MonoBehaviour
    {
        public KitchenRoundHost host;
        public HudSettings settings;
        public TMP_Text label;

        private int lastNumber = -1;
        private float punchStart = -10f;
        private float goUntil;
        private bool wasCountdown;

        private void Awake()
        {
            if (label != null) label.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (host == null || host.Round == null || label == null || settings == null) return;
            KitchenSnapshot snapshot = host.Round.Snapshot;

            if (snapshot.Phase == RoundPhase.Countdown)
            {
                wasCountdown = true;
                int number = Mathf.Max(1, Mathf.CeilToInt(snapshot.CountdownSeconds));
                if (number != lastNumber) Show(number.ToString());
                lastNumber = number;
            }
            else if (wasCountdown && snapshot.Phase == RoundPhase.Playing)
            {
                wasCountdown = false;
                lastNumber = -1;
                goUntil = Time.unscaledTime + settings.goSeconds;
                Show(settings.goText);
            }
            else if (snapshot.Phase == RoundPhase.Results)
            {
                label.gameObject.SetActive(false);
                return;
            }

            if (!label.gameObject.activeSelf) return;
            float t = Mathf.Clamp01((Time.unscaledTime - punchStart) / settings.punchSeconds);
            float scale = Mathf.Lerp(settings.punchScale, 1f, 1f - (1f - t) * (1f - t));
            label.rectTransform.localScale = new Vector3(scale, scale, 1f);
            if (!wasCountdown && Time.unscaledTime > goUntil) label.gameObject.SetActive(false);
        }

        private void Show(string text)
        {
            label.text = text;
            label.gameObject.SetActive(true);
            punchStart = Time.unscaledTime;
        }
    }
}
