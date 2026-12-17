using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// Draws four corner brackets around whatever UI element is currently selected, so keyboard and
    /// gamepad players can see where they are in a menu.
    ///
    /// Adapted from the Wednesday project's <c>UICanvasSelectionFrame</c>. Two differences on purpose:
    /// nothing is created at runtime (the eight line Images are authored in the prefab) and it does not
    /// depend on a controller-mode tracker: the frame simply follows the EventSystem selection.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UISelectionFrame : MonoBehaviour
    {
        [Tooltip("Look of the frame (padding, bracket size, colour).")]
        public UISelectionFrameSettings settings;
        [Tooltip("Root of the frame. It is moved and resized over the selected element.")]
        public RectTransform frame;
        [Tooltip("Eight line images in this order: top-left horizontal, top-left vertical, top-right h, top-right v, bottom-left h, bottom-left v, bottom-right h, bottom-right v.")]
        public Image[] lines = new Image[8];

        private readonly Vector3[] corners = new Vector3[4];
        private Canvas canvas;

        private void Awake()
        {
            canvas = GetComponentInParent<Canvas>();
            ApplyLook();
            Hide();
        }

        private void OnEnable() => Hide();

        private void LateUpdate()
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == null || !selected.activeInHierarchy || !(selected.transform is RectTransform target)
                || canvas == null || selected.GetComponentInParent<Canvas>()?.rootCanvas != canvas.rootCanvas)
            {
                Hide();
                return;
            }

            target.GetWorldCorners(corners);
            Vector3 worldMin = corners[0], worldMax = corners[2];
            Vector3 scale = frame.parent.lossyScale;
            Vector2 padMin = settings != null ? settings.paddingMin : Vector2.zero;
            Vector2 padMax = settings != null ? settings.paddingMax : Vector2.zero;

            frame.gameObject.SetActive(true);
            frame.position = (worldMin + worldMax) * 0.5f;
            frame.sizeDelta = new Vector2(
                (worldMax.x - worldMin.x) / scale.x - padMin.x + padMax.x,
                (worldMax.y - worldMin.y) / scale.y - padMin.y + padMax.y);
        }

        private void Hide()
        {
            if (frame != null) frame.gameObject.SetActive(false);
        }

        /// <summary>Applies the settings to the authored line images (colour, length, thickness, anchors).</summary>
        private void ApplyLook()
        {
            if (settings == null || lines == null || lines.Length < 8) return;
            // For each corner: anchor point and the sign that points the lines inwards.
            Vector2[] anchor = { new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(1, 0) };
            for (int corner = 0; corner < 4; corner++)
            {
                for (int axis = 0; axis < 2; axis++)
                {
                    Image line = lines[corner * 2 + axis];
                    if (line == null) continue;
                    RectTransform rt = line.rectTransform;
                    rt.anchorMin = rt.anchorMax = anchor[corner];
                    rt.pivot = anchor[corner];
                    rt.anchoredPosition = Vector2.zero;
                    rt.sizeDelta = axis == 0
                        ? new Vector2(settings.cornerLength, settings.thickness)
                        : new Vector2(settings.thickness, settings.cornerLength);
                    line.color = settings.color;
                    line.raycastTarget = false;
                }
            }
        }
    }
}
