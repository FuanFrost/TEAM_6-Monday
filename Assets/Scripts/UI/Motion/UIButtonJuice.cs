using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>Scales a button's visual child on hover, selection and press. Unscaled time, so it works in pause menus.</summary>
    [RequireComponent(typeof(Selectable))]
    [DisallowMultipleComponent]
    public sealed class UIButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        public UIMotionSettings settings;
        [Tooltip("Child that gets scaled. Defaults to this object; use an inner child when a layout group drives this one.")]
        public RectTransform target;

        private bool hover, selected, pressed;
        private Vector3 baseScale = Vector3.one;

        private void Awake()
        {
            if (target == null) target = transform as RectTransform;
            baseScale = target.localScale;
        }

        private void OnDisable()
        {
            hover = selected = pressed = false;
            if (target != null) target.localScale = baseScale;
        }

        private void Update()
        {
            if (settings == null || target == null) return;
            float goal = pressed ? settings.buttonPressScale : (hover || selected ? settings.buttonHoverScale : 1f);
            target.localScale = Vector3.Lerp(target.localScale, baseScale * goal, 1f - Mathf.Exp(-settings.buttonTweenSpeed * Time.unscaledDeltaTime));
        }

        public void OnPointerEnter(PointerEventData e) => hover = true;
        public void OnPointerExit(PointerEventData e) { hover = false; pressed = false; }
        public void OnPointerDown(PointerEventData e) => pressed = true;
        public void OnPointerUp(PointerEventData e) => pressed = false;
        public void OnSelect(BaseEventData e) => selected = true;
        public void OnDeselect(BaseEventData e) => selected = false;
    }
}
