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
        [Tooltip("Extra space added at the bottom-left of the selected element, in canvas units.")]
        public Vector2 paddingMin = new Vector2(6f, 5f);
        [Tooltip("Extra space added at the top-right of the selected element, in canvas units (negative grows it).")]
        public Vector2 paddingMax = new Vector2(-12f, -15f);
        [Min(1f)] public float cornerLength = 16f;
        [Min(1f)] public float thickness = 6f;
        public Color color = new Color(1f, 0.55f, 0.1f, 1f);
    }
}
