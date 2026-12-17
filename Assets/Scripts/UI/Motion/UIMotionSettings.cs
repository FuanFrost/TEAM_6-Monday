using UnityEngine;

namespace CookingGame
{
    /// <summary>Shared tuning for the small UI animations (pop-in, button tween, pulse, punch).</summary>
    [CreateAssetMenu(menuName = "Cookery/UI Motion Settings", fileName = "UIMotion")]
    public sealed class UIMotionSettings : ScriptableObject
    {
        [Header("Pop-in")]
        [Min(0.01f)] public float popInDuration = 0.16f;
        [Range(0f, 1f)] public float popInFromScale = 0.94f;
        public AnimationCurve popInCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 3f), new Keyframe(0.7f, 1.08f), new Keyframe(1f, 1f, 0f, 0f));
        public Vector2 slideInOffset = new Vector2(0f, 60f);
        [Min(0.01f)] public float slideInDuration = 0.25f;

        [Header("Buttons")]
        [Min(0.5f)] public float buttonHoverScale = 1.04f;
        [Min(0.5f)] public float buttonPressScale = 0.96f;
        [Min(1f)] public float buttonTweenSpeed = 18f;

        [Header("Pulse and punch")]
        [Min(1f)] public float pulseScale = 1.08f;
        [Min(0.1f)] public float pulseFrequency = 2f;
        [Min(1f)] public float punchScale = 1.25f;
        [Min(0.01f)] public float punchDuration = 0.2f;
    }
}
