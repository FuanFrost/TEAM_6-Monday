using UnityEngine;

namespace CookingGame
{
    /// <summary>Tuning for two-player mode: second player's keys, look, and the shared/split camera.</summary>
    [CreateAssetMenu(menuName = "Cooking Game/Coop Settings", fileName = "CoopSettings")]
    public sealed class CoopSettings : ScriptableObject
    {
        [Header("Player 2 controls (Input System paths)")]
        [Tooltip("Keyboard control for jump. Player 1 keeps Space.")]
        public string jumpPath = "<Keyboard>/rightShift";
        [Tooltip("Keyboard control for dash. Player 1 keeps Left Shift.")]
        public string dashPath = "<Keyboard>/rightCtrl";
        [Tooltip("Keyboard control for pick up and use. Player 1 keeps E.")]
        public string interactPath = "<Keyboard>/slash";
        [Tooltip("Keyboard control for dropping the held item. Player 1 keeps Q.")]
        public string dropPath = "<Keyboard>/period";
        [Tooltip("Player 2 uses the arrow keys and any gamepad; Player 1 uses WASD only.")]
        public bool player2OwnsGamepad = true;

        [Header("Look")]
        [Tooltip("Colour multiplied onto Player 2's sprites so the two cooks are easy to tell apart.")]
        public Color player2Tint = new Color(0.62f, 0.85f, 1f, 1f);
        [Tooltip("Players walk through each other instead of blocking one another.")]
        public bool playersPassThrough = true;

        [Header("Camera zoom before splitting")]
        [Min(1f)] public float maxZoomOut = 1.7f;
        [Range(0.3f, 0.95f)] public float maxScreenFraction = 0.8f;
        [Min(0.01f)] public float zoomOutSmoothTime = 0.25f;
        [Min(0.01f)] public float zoomInSmoothTime = 0.9f;
        [Min(0f)] public float mergeHysteresis = 1.5f;

        [Header("Camera follow")]
        [Min(0f)] public float followSmoothTime = 0.15f;
        public float verticalOffset = 0.5f;

        [Header("Divider")]
        [Min(0f)] public float blendDuration = 0.25f;
        [Min(0f)] public float dividerWidthPixels = 6f;
        public Color dividerColor = new Color(1f, 0.93f, 0.78f, 1f);

        [Header("Quality")]
        [Range(0.5f, 1f)] public float renderTextureScale = 1f;
    }
}
