using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// A small badge for the pause menu that appears while a joined gamepad is unplugged: a gamepad icon and
    /// "P1 / P2 controller lost". It follows <see cref="PlayerJoin"/> and hides itself when the pad comes back.
    /// Put this component on an always-active holder; <see cref="content"/> is the part that is shown and hidden.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DeviceLostBadge : MonoBehaviour
    {
        [Tooltip("The visible badge. Shown only while a joined gamepad is missing.")]
        public GameObject content;
        public Image icon;
        public TMP_Text label;
        [Tooltip("Gamepad icon. Optional: when empty the icon stays hidden and the text is shown.")]
        public JoinSettings joinSettings;
        [Tooltip("Text when only player 1 lost the controller.")]
        public string player1Text = "P1 CONTROLLER LOST";
        [Tooltip("Text when only player 2 lost the controller.")]
        public string player2Text = "P2 CONTROLLER LOST";
        [Tooltip("Text when both controllers are lost.")]
        public string bothText = "CONTROLLERS LOST";

        private void OnEnable()
        {
            PlayerJoin.DeviceLost += OnChanged;
            PlayerJoin.DeviceRestored += OnChanged;
            PlayerJoin.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            PlayerJoin.DeviceLost -= OnChanged;
            PlayerJoin.DeviceRestored -= OnChanged;
            PlayerJoin.Changed -= Refresh;
        }

        private void OnChanged(int slot) => Refresh();

        private void Refresh()
        {
            bool lost1 = PlayerJoin.IsDeviceLost(0);
            bool lost2 = PlayerJoin.IsDeviceLost(1);
            bool any = lost1 || lost2;
            if (content != null) content.SetActive(any);
            if (!any) return;
            if (label != null) label.text = lost1 && lost2 ? bothText : (lost1 ? player1Text : player2Text);
            if (icon != null)
            {
                Sprite sprite = joinSettings != null ? joinSettings.gamepadIcon : null;
                icon.sprite = sprite;
                icon.enabled = sprite != null;
            }
        }
    }
}
