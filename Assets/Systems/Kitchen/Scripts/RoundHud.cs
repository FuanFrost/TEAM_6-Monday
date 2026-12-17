using System;
using TMPro;
using UnityEngine;

namespace CookingGame
{
    /// <summary>Read-only Canvas view. The round, not the UI, owns time and scoring.</summary>
    [DisallowMultipleComponent]
    public sealed class RoundHud : MonoBehaviour
    {
        [Tooltip("Round that supplies the timer, score, multiplier and phase.")]
        public KitchenRoundHost host;
        public TMP_Text timerText;
        public TMP_Text scoreText;
        public TMP_Text statusText;
        [Tooltip("Obsolete: EndScreenPresenter now owns the end panel texts. Kept so existing scenes keep their reference.")]
        public TMP_Text endScoreText;
        [Min(0)] public float warningSeconds = 15f;
        public Color normalTimerColor = Color.white;
        public Color warningTimerColor = new Color(1f, 0.3f, 0.3f);

        private void LateUpdate()
        {
            if (host != null && host.Round != null) Present(host.Round.Snapshot);
        }

        public void Present(KitchenSnapshot snapshot)
        {
            if (timerText != null)
            {
                timerText.text = "Time " + FormatTime(snapshot.RemainingSeconds);
                timerText.color = snapshot.RemainingSeconds <= warningSeconds ? warningTimerColor : normalTimerColor;
            }
            if (scoreText != null)
            {
                scoreText.text = $"Score {snapshot.Score}   x{snapshot.Multiplier}";
            }
            if (statusText != null)
            {
                statusText.text = snapshot.Phase switch
                {
                    RoundPhase.Countdown => $"Get ready: {Math.Ceiling(snapshot.CountdownSeconds)}",
                    RoundPhase.Paused => "Paused",
                    RoundPhase.Results => "Round complete",
                    _ => string.Empty
                };
            }
        }

        public static string FormatTime(float remainingSeconds)
        {
            int total = (int)Math.Ceiling(Math.Max(0, remainingSeconds));
            return $"{total / 60:00}:{total % 60:00}";
        }
    }
}
