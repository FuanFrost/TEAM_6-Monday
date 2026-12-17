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
            string key = settings != null ? settings.bestScoreKey : "HeartyHarvey.BestScore";
            int previousBest = PlayerPrefs.GetInt(key, 0);
            bool isNewBest = snapshot.Score > previousBest;
            if (isNewBest)
            {
                PlayerPrefs.SetInt(key, (int)snapshot.Score);
                PlayerPrefs.Save();
            }
            int best = isNewBest ? (int)snapshot.Score : previousBest;

            if (titleText != null) titleText.text = settings != null ? settings.timeUpTitle : "TIME'S UP!";
            if (scoreText != null) scoreText.text = snapshot.Score.ToString();
            if (servedText != null) servedText.text = "Orders served: " + snapshot.CompletedOrders;
            if (failedText != null) failedText.text = "Orders failed: " + snapshot.FailedOrders;
            if (streakText != null) streakText.text = "Best streak: " + snapshot.BestStreak;
            if (bestScoreText != null) bestScoreText.text = "Best score: " + best;
            if (newBestBadge != null) newBestBadge.SetActive(isNewBest && snapshot.Score > 0);
        }
    }
}
