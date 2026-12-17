using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// Slowly scrolls the credits list from top to bottom while the panel is open, waits at the end, then starts over.
    /// The mouse wheel still works and pauses the scrolling for a moment. Speed and waits come from <see cref="CreditsData"/>.
    /// If the whole list fits in the panel it does nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CreditsAutoScroll : MonoBehaviour
    {
        public ScrollRect scroll;
        [Tooltip("Speed, waits and the rest of the credits look.")]
        public CreditsData data;

        private float waitUntil;

        private void OnEnable()
        {
            waitUntil = Time.unscaledTime + (data != null ? data.scrollStartWait : 2f);
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
        }

        private void Update()
        {
            if (scroll == null || scroll.content == null || scroll.viewport == null) return;
            var mouse = Mouse.current;
            if (mouse != null && mouse.scroll.ReadValue().y != 0f)
                waitUntil = Time.unscaledTime + (data != null ? data.scrollUserWait : 3f);
            if (Time.unscaledTime < waitUntil) return;

            float hidden = scroll.content.rect.height - scroll.viewport.rect.height;
            if (hidden <= 1f) return;
            float speed = data != null ? data.scrollSpeed : 40f;
            float next = scroll.verticalNormalizedPosition - speed * Time.unscaledDeltaTime / hidden;
            if (next <= 0f)
            {
                scroll.verticalNormalizedPosition = 0f;
                waitUntil = Time.unscaledTime + (data != null ? data.scrollEndWait : 3f);
                // Next wait ends, jump back to the top and wait again before scrolling.
                Invoke(nameof(BackToTop), data != null ? data.scrollEndWait : 3f);
                enabled = false;
                return;
            }
            scroll.verticalNormalizedPosition = next;
        }

        private void BackToTop()
        {
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            waitUntil = Time.unscaledTime + (data != null ? data.scrollStartWait : 2f);
            enabled = true;
        }
    }
}
