using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CookingGame
{
    /// <summary>Tuning for two-player mode: second player's keys, look, and the shared/split camera.</summary>
    [CreateAssetMenu(menuName = "Cooking Game/Coop Settings", fileName = "CoopSettings")]
    public sealed class CoopSettings : ScriptableObject
    {
        [Header("Player 2 controls (Input System paths)")]
        [Tooltip("Keyboard control for jump on the arrows side of the keyboard. The WASD side keeps Space.")]
        public string jumpPath = "<Keyboard>/rightShift";
        [Tooltip("Keyboard control for dash. Player 1 keeps Left Shift.")]
        public string dashPath = "<Keyboard>/rightCtrl";
        [Tooltip("Keyboard control for pick up and use. Player 1 keeps E.")]
        public string interactPath = "<Keyboard>/slash";
        [Tooltip("Keyboard control for dropping the held item. Player 1 keeps Q.")]
        public string dropPath = "<Keyboard>/period";
        [Tooltip("Legacy: only used when the join screen was skipped (the startInCoop test flag). Then Player 2 uses the arrow keys and any gamepad, and Player 1 uses WASD only. After the join screen, each player's control comes from PlayerJoin. Kept so scene references keep working.")]
        public bool player2OwnsGamepad = true;

        [Header("Look")]
        public Color player1Tint = Color.white;
        [Tooltip("Colour applied to Player 2's animated body.")]
        public Color player2Tint = new Color(0.26f, 0.26f, 0.29f, 1f);
        [Tooltip("Players walk through each other instead of blocking one another.")]
        public bool playersPassThrough = true;

        [Header("Competitive service and shared risk")]
        [Tooltip("Unhappy departures across BOTH windows that end the round for both cooks.")]
        [Min(1)] public int lostCustomerLimit = 5;
        [Range(0.1f, 2f)] public float twoWindowPatienceMultiplier = 0.65f;
        [Tooltip("Push key for the WASD cook (also used by a whole-keyboard player).")]
        public Key pushWasdKey = Key.F;
        public Key pushArrowsKey = Key.RightAlt;
        public GamepadButton pushGamepadButton = GamepadButton.RightShoulder;
        [Min(0.1f)] public float pushReach = 1.6f;
        [Min(0.1f)] public float pushCooldownSeconds = 1.25f;
        [Min(0.1f)] public float pushSpeed = 7f;
        [Min(0f)] public float pushLift = 2f;
        [Min(0f)] public float pushStunSeconds = 0.25f;

        [Header("Camera zoom before splitting")]
        [Tooltip("How far the shared camera can pull back (1 = normal). The screen splits once this is not enough; lower splits sooner.")]
        [Min(1f)] public float maxZoomOut = 1.25f;
        [Tooltip("Orthographic scale of each camera while the views are split.")]
        [Min(1f)] public float splitZoomOut = 1f;
        [Tooltip("Side to side: never let a cook get further than this fraction of the half screen.")]
        [Range(0.3f, 0.95f)] public float maxScreenFraction = 0.8f;
        [Tooltip("Up and down: the same limit, smaller because the orders and score cover the top and bottom of the screen. " +
                 "When one cook is above the other the screen splits before the HUD can hide one.")]
        [Range(0.2f, 0.95f)] public float maxScreenFractionVertical = 0.5f;
        [Tooltip("Safe fraction of each split half reserved for the cook; smaller leaves room for nearby order bubbles.")]
        [Range(0.3f, 1f)] public float splitViewSafety = 1f;
        [Min(0.01f)] public float zoomOutSmoothTime = 0.25f;
        [Min(0.01f)] public float zoomInSmoothTime = 0.9f;
        [Min(0f)] public float mergeHysteresis = 1.5f;

        [Header("Camera follow")]
        [Tooltip("Extra camera reach beyond the original left bound for the opposite serving window. Two-player camera only.")]
        [Min(0f)] public float leftCameraMargin;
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
