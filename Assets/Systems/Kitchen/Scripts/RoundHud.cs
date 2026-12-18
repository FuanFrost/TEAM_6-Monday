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
        [Tooltip("One player: the score. Two players: player 1's score (or both, when Score Text P2 is empty).")]
        public TMP_Text scoreText;
        [Tooltip("Optional: player 2's score label. Only shown in two-player rounds.")]
        public TMP_Text scoreTextP2;
        public TMP_Text statusText;
        [Tooltip("Optional authored row showing each cook's push binding in two-player rounds.")]
        public TMP_Text pushHintText;
        [Tooltip("Obsolete: EndScreenPresenter now owns the end panel texts. Kept so existing scenes keep their reference.")]
        public TMP_Text endScoreText;
        [Tooltip("Optional: the HUD background. It grows by Two Player Extra Height while two people play, to fit the second score.")]
        public RectTransform panel;
        [Min(0)] public float twoPlayerExtraHeight = 40f;
        [Min(0)] public float warningSeconds = 15f;
        public Color normalTimerColor = Color.white;
        public Color warningTimerColor = new Color(1f, 0.3f, 0.3f);
        [Tooltip("Optional: breathes while the time is low.")]
        public UIPulse timerPulse;
        [Tooltip("Optional: punches when the score changes.")]
        public UIPunch scorePunch;

        private long lastScore = long.MinValue;
        private long lastScoreP2 = long.MinValue;
        private float baseHeight = -1f;
        private CoopPush pushOne, pushTwo;

        private void LateUpdate()
        {
            if (host != null && host.Round != null) Present(host.Round.Snapshot);
        }

        public void Present(KitchenSnapshot snapshot)
        {
            if (timerText != null)
            {
                timerText.text = "Time " + FormatTime(snapshot.RemainingSeconds);
                bool low = snapshot.RemainingSeconds <= warningSeconds && snapshot.Phase == RoundPhase.Playing;
                timerText.color = snapshot.RemainingSeconds <= warningSeconds ? warningTimerColor : normalTimerColor;
                if (timerPulse != null) timerPulse.SetActive(low);
            }
            bool twoPlayers = CoopSession.Active;
            if (pushHintText != null)
            {
                pushHintText.gameObject.SetActive(twoPlayers);
                if (twoPlayers && host != null)
                {
                    if (pushOne == null && host.player != null) pushOne = host.player.GetComponent<CoopPush>();
                    if (pushTwo == null && host.player2 != null) pushTwo = host.player2.GetComponent<CoopPush>();
                    pushHintText.text = $"Shove   RED [{pushOne?.BindingDisplay}]   BLUE [{pushTwo?.BindingDisplay}]";
                }
            }
            if (scoreTextP2 != null) scoreTextP2.gameObject.SetActive(twoPlayers);
            if (panel != null)
            {
                if (baseHeight < 0f) baseHeight = panel.sizeDelta.y;
                float height = baseHeight + (twoPlayers && scoreTextP2 != null ? twoPlayerExtraHeight : 0f);
                if (!Mathf.Approximately(panel.sizeDelta.y, height)) panel.sizeDelta = new Vector2(panel.sizeDelta.x, height);
            }
            if (scoreText != null)
            {
                var p1 = snapshot.ScoreFor(0);
                var p2 = snapshot.ScoreFor(1);
                if (!twoPlayers)
                    scoreText.text = $"Score {snapshot.Score}   x{snapshot.Multiplier}";
                else if (scoreTextP2 != null)
                {
                    scoreText.text = $"P1  {p1.Score}   x{p1.Multiplier}";
                    scoreTextP2.text = $"P2  {p2.Score}   x{p2.Multiplier}";
                }
                else
                    scoreText.text = $"P1  {p1.Score} x{p1.Multiplier}    P2  {p2.Score} x{p2.Multiplier}";
                bool changed = (lastScore != long.MinValue && p1.Score != lastScore)
                    || (twoPlayers && lastScoreP2 != long.MinValue && p2.Score != lastScoreP2);
                if (scorePunch != null && changed) scorePunch.Play();
                lastScore = p1.Score;
                lastScoreP2 = p2.Score;
            }
            if (statusText != null)
            {
                statusText.text = snapshot.Phase switch
                {
                    // The big 3-2-1 in CountdownPresenter replaces the "Get ready" text.
                    RoundPhase.Paused => "Paused",
                    RoundPhase.Results => snapshot.TeamFailed ? "BOTH COOKS LOSE" : "Round complete",
                    _ => snapshot.LostCustomerLimit > 0
                        ? $"Lost customers {snapshot.LostCustomers}/{snapshot.LostCustomerLimit}" : string.Empty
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
