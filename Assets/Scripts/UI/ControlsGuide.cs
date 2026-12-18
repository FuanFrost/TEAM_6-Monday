using TMPro;
using UnityEngine;

namespace CookingGame
{
    /// <summary>Renders the current controls for the cooks in the paused match.</summary>
    public sealed class ControlsGuide : MonoBehaviour
    {
        public KitchenRoundHost host;
        public TMP_Text redBindings;
        public TMP_Text blueBindings;
        public TMP_Text footer;
        private KitchenInteraction red;
        private KitchenInteraction blue;
        private CoopPush redPush;
        private CoopPush bluePush;
        private Vector2 redColumn;

        private void Awake()
        {
            if (redBindings != null) redColumn = redBindings.rectTransform.anchoredPosition;
        }

        private void OnEnable()
        {
            if (host != null)
            {
                red = host.player != null ? host.player.GetComponent<KitchenInteraction>() : null;
                blue = host.player2 != null ? host.player2.GetComponent<KitchenInteraction>() : null;
                redPush = red != null ? red.GetComponent<CoopPush>() : null;
                bluePush = blue != null ? blue.GetComponent<CoopPush>() : null;
            }
            Refresh();
        }

        private void Update() => Refresh();

        private void Refresh()
        {
            bool versus = host != null && host.CoopActive;
            if (redBindings != null)
            {
                redBindings.rectTransform.anchoredPosition = versus ? redColumn : new Vector2(0, redColumn.y);
                SetText(redBindings, Describe(red, versus ? redPush : null, versus ? "P1 / RED" : "SOLO"));
            }
            if (blueBindings != null)
            {
                blueBindings.gameObject.SetActive(versus);
                if (versus) SetText(blueBindings, Describe(blue, bluePush, "P2 / BLUE"));
            }
            if (footer != null) SetText(footer, versus
                ? "Get close and press SHOVE to knock the other cook's item loose."
                : "SHOVE is available in 2 Players.");
        }

        private static string Describe(KitchenInteraction input, CoopPush push, string player)
        {
            if (input == null) return player;
            var device = input.ControlsGuideDevice;
            string text = $"<b>{player}</b>\n<size=76%>{device?.displayName ?? "Keyboard"}</size>";
            if (device != null && !device.added) return text + "\nController disconnected";
            text += Line("Move", input.GuideBinding("Move"));
            text += Line("Jump", input.GuideBinding("Jump"));
            text += Line("Dash", input.GuideBinding("Dash"));
            text += Line("Use / Serve", input.GuideBinding("Interact"));
            text += Line("Drop", input.GuideBinding("DropItem"));
            if (push != null) text += "\n<color=#FFD184><b>SHOVE   " + push.BindingDisplay + "</b></color>";
            return text;
        }

        private static string Line(string action, string binding) => $"\n{action}   <b>{(string.IsNullOrEmpty(binding) ? "Unbound" : binding)}</b>";

        private static void SetText(TMP_Text label, string value)
        {
            if (label.text != value) label.text = value;
        }
    }
}
