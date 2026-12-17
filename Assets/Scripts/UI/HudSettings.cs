using UnityEngine;

namespace CookingGame
{
    /// <summary>Tuning for the in-game HUD: how long the controls legend stays visible and how the countdown numbers pop.</summary>
    [CreateAssetMenu(menuName = "CookingGame/HUD Settings", fileName = "HudSettings")]
    public sealed class HudSettings : ScriptableObject
    {
        [Header("Controls legend")]
        [Tooltip("Seconds the controls legend stays visible after the scene starts (the countdown always shows it).")]
        [Min(0f)] public float legendSeconds = 10f;
        [Tooltip("Seconds the legend takes to fade in or out.")]
        [Min(0.01f)] public float legendFadeSeconds = 0.4f;

        [Header("Countdown")]
        [Tooltip("Text shown when the countdown ends and the round starts.")]
        public string goText = "COOK!";
        [Tooltip("Seconds the GO text stays on screen.")]
        [Min(0.1f)] public float goSeconds = 0.8f;
        [Tooltip("Scale a number starts at before shrinking to normal size.")]
        [Min(1f)] public float punchScale = 1.8f;
        [Tooltip("Seconds a number takes to settle to its normal size.")]
        [Min(0.05f)] public float punchSeconds = 0.35f;
    }
}
