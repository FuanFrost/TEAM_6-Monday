using TMPro;
using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Fills the end-of-round panel when the round finishes: title, score, orders served and failed,
    /// best streak, and the best score ever (kept in PlayerPrefs, with a "new best" badge).
    ///
    /// The round owns the numbers; this class only reads the final <see cref="KitchenSnapshot"/> that
    /// <see cref="KitchenRoundHost.RoundEnded"/> delivers. Pattern borrowed from the Tuesday project's WinStats.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EndScreenPresenter : MonoBehaviour
    {
        [Tooltip("Round that raises RoundEnded.")]
        public KitchenRoundHost host;
        [Tooltip("Titles and the best-score key.")]
        public EndScreenSettings settings;
        public TMP_Text titleText;
        [Tooltip("Small line between the title and the score: a random winning line from the settings.")]
        public TMP_Text winningLineText;
        public TMP_Text scoreText;
        public TMP_Text servedText;
        public TMP_Text failedText;
        public TMP_Text streakText;
        public TMP_Text bestScoreText;
        [Tooltip("Shown only when this round beat the saved best score.")]
        public GameObject newBestBadge;

        private void OnEnable()
        {
            if (host != null) host.RoundEnded += Present;
        }

        private void OnDisable()
        {
            if (host != null) host.RoundEnded -= Present;
        }

        /// <summary>Shows the results of a finished round.</summary>
        public void Present(KitchenSnapshot snapshot)
        {
            if (CoopSession.Active)
            {
                PresentVersus(snapshot);
                return;
            }
            string key = settings != null ? settings.bestScoreKey : "HeartyHarvey.BestScore";
            int previousBest = PlayerPrefs.GetInt(key, 0);
            bool isNewBest = snapshot.Score > previousBest;
            if (isNewBest)
            {
                PlayerPrefs.SetInt(key, (int)snapshot.Score);
                PlayerPrefs.Save();
            }
            int best = isNewBest ? (int)snapshot.Score : previousBest;

            string timeUp = settings != null ? settings.timeUpTitle : "TIME'S UP!";
            if (titleText != null) titleText.text = timeUp;
            ShowWinningLine(snapshot.Score > 0);
            if (scoreText != null) scoreText.text = snapshot.Score.ToString();
            if (servedText != null) servedText.text = "Orders served: " + snapshot.CompletedOrders;
            if (failedText != null) failedText.text = "Orders failed: " + snapshot.FailedOrders;
            if (streakText != null) streakText.text = "Best streak: " + snapshot.BestStreak;
            if (bestScoreText != null) bestScoreText.text = "Best score: " + best;
            if (newBestBadge != null) newBestBadge.SetActive(isNewBest && snapshot.Score > 0);
        }

        /// <summary>Shows a random winning line under the title, or hides the label when there is nothing to celebrate.</summary>
        private void ShowWinningLine(bool show)
        {
            if (winningLineText == null) return;
            var lines = settings != null ? settings.winningLines : null;
            string line = show && lines != null && lines.Length > 0 ? lines[Random.Range(0, lines.Length)] : null;
            bool has = !string.IsNullOrWhiteSpace(line);
            winningLineText.gameObject.SetActive(has);
            if (has) winningLineText.text = line;
        }

        /// <summary>Two players: both scores side by side and the winner as the title. The saved best score only counts in one-player rounds.</summary>
        private void PresentVersus(KitchenSnapshot snapshot)
        {
            var p1 = snapshot.ScoreFor(0);
            var p2 = snapshot.ScoreFor(1);
            string title = p1.Score > p2.Score ? (settings != null ? settings.player1WinsTitle : "PLAYER 1 WINS!")
                : p2.Score > p1.Score ? (settings != null ? settings.player2WinsTitle : "PLAYER 2 WINS!")
                : (settings != null ? settings.drawTitle : "DRAW!");
            if (snapshot.TeamFailed) title = settings != null ? settings.failTitle : "BOTH COOKS LOSE!";

            if (titleText != null) titleText.text = title;
            ShowWinningLine(!snapshot.TeamFailed && p1.Score != p2.Score);
            if (snapshot.TeamFailed && winningLineText != null)
            {
                winningLineText.text = p1.Score == p2.Score
                    ? settings?.sharedDefeatTie ?? "You tied. The toaster gets Employee of the Month."
                    : string.Format(settings?.sharedDefeatLead ?? "Chef {0} scored more. Congratulations, you're both fired.",
                        p1.Score > p2.Score ? 1 : 2);
                winningLineText.gameObject.SetActive(true);
            }
            if (scoreText != null) scoreText.text = $"P1  {p1.Score}   -   P2  {p2.Score}";
            if (servedText != null) servedText.text = $"Orders served: {p1.CompletedOrders} - {p2.CompletedOrders}";
            if (failedText != null) failedText.text = $"Orders failed: {p1.FailedOrders} - {p2.FailedOrders}";
            if (streakText != null) streakText.text = $"Best streak: {p1.BestStreak} - {p2.BestStreak}";
            if (bestScoreText != null) bestScoreText.text = snapshot.LostCustomerLimit > 0
                ? $"Customers lost: {snapshot.LostCustomers}/{snapshot.LostCustomerLimit}" : string.Empty;
            if (newBestBadge != null) newBestBadge.SetActive(false);
        }
    }
}
