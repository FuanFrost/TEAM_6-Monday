using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

namespace CookingGame
{
    /// <summary>
    /// Fades the controls legend in when it is useful and out when it only covers the kitchen.
    /// Visible during the countdown, for the first few seconds of the scene, while paused, and while a
    /// failed order has scrambled the keys (so players can read which keys swapped).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class LegendVisibility : MonoBehaviour
    {
        public KitchenRoundHost host;
        public HudSettings settings;
        public TMP_Text controllerHints;
        public GameObject[] keyboardRows;

        private CanvasGroup group;
        private float shownSince;

        private void Awake() => group = GetComponent<CanvasGroup>();

        private void OnEnable() => shownSince = Time.unscaledTime;

        private void Update()
        {
            if (settings == null) return;
            PresentDeviceHints();
            bool show = Time.unscaledTime - shownSince < settings.legendSeconds || Input.GameInput.IsPenaltyActive;
            if (host != null && host.Round != null)
            {
                RoundPhase phase = host.Round.Snapshot.Phase;
                show |= phase == RoundPhase.Countdown || phase == RoundPhase.Paused;
            }
            float target = show ? 1f : 0f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime / settings.legendFadeSeconds);
        }

        private void PresentDeviceHints()
        {
            if (controllerHints == null || host == null) return;
            var pad1 = CoopSession.Active ? PlayerJoin.GamepadOf(0) : Gamepad.current;
            var pad2 = CoopSession.Active ? PlayerJoin.GamepadOf(1) : null;
            bool showControllers = pad1 != null || pad2 != null;
            controllerHints.gameObject.SetActive(showControllers);
            if (keyboardRows != null)
                foreach (var row in keyboardRows)
                    if (row != null) row.SetActive(!showControllers);
            if (!showControllers) return;

            string first = DeviceHint(host.player, pad1, CoopSession.Active ? "RED" : "PAD", 0);
            string second = CoopSession.Active ? DeviceHint(host.player2, pad2, "BLUE", 1) : string.Empty;
            string text = string.IsNullOrEmpty(second) ? first : first + "\n" + second;
            if (controllerHints.text != text) controllerHints.text = text;
        }

        private static string DeviceHint(Transform player, Gamepad pad, string label, int slot)
        {
            if (player == null) return string.Empty;
            if (pad == null) return PlayerJoin.SchemeOf(slot) == ControlScheme.KeyboardArrows
                ? label + "  Arrows Move   Right Shift Jump   / Use"
                : label + "  WASD Move   Space Jump   E Use";
            if (!pad.added) return label + "  Controller disconnected";
            var input = player.GetComponent<KitchenInteraction>();
            if (input == null) return label;
            var text = new System.Text.StringBuilder(label);
            AddControl(text, input.ControllerBinding("Move", pad), "Move");
            AddControl(text, input.ControllerBinding("Jump", pad), "Jump");
            AddControl(text, input.ControllerBinding("Dash", pad), "Dash");
            AddControl(text, input.ControllerBinding("Interact", pad), "Use");
            AddControl(text, input.ControllerBinding("DropItem", pad), "Drop");
            return text.ToString();
        }

        private static void AddControl(System.Text.StringBuilder text, string control, string label)
        {
            if (!string.IsNullOrEmpty(control)) text.Append("   ").Append(control).Append(' ').Append(label);
        }
    }
}
