using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using CupOHappiness.DeviceKeybindDisplay.Runtime;

namespace CookingGame
{
    /// <summary>
    /// Displays only the current interaction binding, such as [E], on a black background.
    /// The nearest target has brighter text. This UI never collects items itself.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class InteractPrompt : MonoBehaviour
    {
        [Tooltip("UI Image behind the label. Reassigning it changes which image receives focus colors. Leave empty for text-only prompts.")]
        public Image background;
        [Tooltip("UI Text displaying only the interaction binding in square brackets. Reassigning it changes which text object is updated. Keep Raycast Target off so the prompt does not intercept pointer input.")]
        public Text label;
        [Tooltip("Existing device icon settings. Missing glyphs keep the keycap and binding text.")]
        public DeviceDisplayConfigurator bindingIcons;
        [Tooltip("Background color for the nearest eligible target. Use a distinct color so players can see which target Interact will use. Alpha controls transparency; it does not affect eligibility.")]
        public Color focusedBackground = Color.black;
        [Tooltip("Background color for other eligible targets in range. Lower alpha makes them less visible. These prompts do not become selected until their target is nearest.")]
        public Color nearbyBackground = Color.black;
        [Tooltip("Text color for the selected target. Choose sufficient contrast against Focused Background. Does not change key bindings.")]
        public Color focusedText = Color.white;
        [Tooltip("Text color for other nearby targets. Choose sufficient contrast against Nearby Background. Lower alpha makes the text more transparent.")]
        public Color nearbyText = new Color(1f, 1f, 1f, 0.6f);

        [Tooltip("Wrap the key name in square brackets, e.g. [E]. Turn off when the background is a keycap sprite.")]
        public bool showBrackets = true;
        [Tooltip("Gentle up-and-down float of the prompt, in canvas pixels. 0 disables it. Uses real time so it also moves while paused.")]
        [Min(0f)] public float bobAmplitude = 0f;
        [Tooltip("Bob speed in radians per second.")]
        [Min(0f)] public float bobSpeed = 4f;

        private Sprite keycap;
        private Image.Type keycapType;
        private bool keycapPreserveAspect;

        private void Awake()
        {
            if (background == null) return;
            keycap = background.sprite;
            keycapType = background.type;
            keycapPreserveAspect = background.preserveAspect;
        }

        /// <summary>Updates text, focus colors and position inside the overlay canvas.</summary>
        public void Present(string binding, bool focused, Vector2 canvasPosition, InputControl control = null)
        {
            Sprite icon = null;
            if (bindingIcons != null && control != null)
                icon = bindingIcons.GetDeviceBindingIcon(control.device,
                    control.path.Substring(control.device.path.Length).TrimStart('/'));
            bool showIcon = icon != null && background != null;
            float bob = bobAmplitude > 0f ? Mathf.Sin(Time.unscaledTime * bobSpeed) * bobAmplitude : 0f;
            ((RectTransform)transform).anchoredPosition = canvasPosition + new Vector2(0f, bob);
            string text = showBrackets ? "[" + binding + "]" : binding;
            if (label != null)
            {
                label.enabled = !showIcon;
                if (label.text != text) label.text = text;
                label.color = focused ? focusedText : nearbyText;
                // Keep short bindings compact and allow longer rebound key names to fit.
                ((RectTransform)transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                    showIcon ? 56f : Mathf.Max(56f, label.preferredWidth + 20f));
            }
            if (background != null)
            {
                background.sprite = showIcon ? icon : keycap;
                background.type = showIcon ? Image.Type.Simple : keycapType;
                background.preserveAspect = showIcon || keycapPreserveAspect;
                background.color = focused ? focusedBackground : nearbyBackground;
            }
        }
    }
}
