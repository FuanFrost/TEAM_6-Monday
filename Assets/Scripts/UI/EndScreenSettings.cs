using UnityEngine;

namespace CookingGame
{
    /// <summary>Texts and storage key used by the end-of-round screen.</summary>
    [CreateAssetMenu(menuName = "CookingGame/End Screen Settings", fileName = "EndScreenSettings")]
    public sealed class EndScreenSettings : ScriptableObject
    {
        [Tooltip("Title when the timer simply runs out (the normal end of a round).")]
        public string timeUpTitle = "TIME'S UP!";
        [Tooltip("Title reserved for a future fail state.")]
        public string failTitle = "GAME OVER";
        [Tooltip("Label shown on the best-score badge when a new record is set.")]
        public string newBestLabel = "NEW BEST!";
        [Tooltip("PlayerPrefs key that stores the best score on this machine.")]
        public string bestScoreKey = "HeartyHarvey.BestScore";
    }
}
