using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Look of the keyboard/gamepad selection frame (the corner brackets drawn around the selected button).
    /// Values come from the Wednesday UIStarter kit and were tuned there by eye.
    /// </summary>
    [CreateAssetMenu(menuName = "CookingGame/UI Selection Frame Settings", fileName = "UISelectionFrameSettings")]
    public sealed class UISelectionFrameSettings : ScriptableObject
    {
        [Tooltip("How far the frame sits outside the selected element on each side, in canvas units. Positive = outside.")]
        public Vector2 padding = new Vector2(10f, 10f);
        [Min(1f)] public float cornerLength = 26f;
        [Min(1f)] public float thickness = 5f;
        public Color color = new Color(1f, 0.55f, 0.1f, 1f);
    }
}
