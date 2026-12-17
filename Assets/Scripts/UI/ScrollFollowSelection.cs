using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// Keeps the selected control visible inside a ScrollRect, so keyboard and gamepad players can reach every row
    /// of a long list (for example the key bindings) without the mouse wheel.
    /// </summary>
    [RequireComponent(typeof(ScrollRect))]
    public sealed class ScrollFollowSelection : MonoBehaviour
    {
        [Tooltip("Extra space kept above and below the selected row, in pixels.")]
        [Min(0f)] public float margin = 12f;

        private ScrollRect scroll;
        private GameObject lastSelected;

        private void Awake() => scroll = GetComponent<ScrollRect>();

        private void LateUpdate()
        {
            var events = EventSystem.current;
            if (events == null || scroll == null || scroll.content == null || scroll.viewport == null) return;
            GameObject selected = events.currentSelectedGameObject;
            if (selected == lastSelected) return;
            lastSelected = selected;
            if (selected == null || !selected.transform.IsChildOf(scroll.content)) return;

            var target = selected.transform as RectTransform;
            if (target == null) return;
            // Find the row that sits directly under the content (a button can be inside a row).
            Transform row = target;
            while (row.parent != null && row.parent != scroll.content) row = row.parent;
            var rowRect = row as RectTransform;
            if (rowRect == null) return;

            Canvas.ForceUpdateCanvases();
            float contentHeight = scroll.content.rect.height;
            float viewHeight = scroll.viewport.rect.height;
            float hidden = contentHeight - viewHeight;
            if (hidden <= 0f) return;

            // Row edges measured from the top of the content.
            float rowTop = -rowRect.anchoredPosition.y - rowRect.rect.height * (1f - rowRect.pivot.y);
            float rowBottom = rowTop + rowRect.rect.height;
            float viewTop = (1f - scroll.verticalNormalizedPosition) * hidden;
            float viewBottom = viewTop + viewHeight;
            if (rowTop - margin < viewTop) viewTop = rowTop - margin;
            else if (rowBottom + margin > viewBottom) viewTop = rowBottom + margin - viewHeight;
            scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(viewTop / hidden);
        }
    }
}
