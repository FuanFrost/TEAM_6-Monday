using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// Puts keyboard/gamepad focus on a chosen button whenever its panel opens, and gives focus back if a
    /// mouse click on empty space clears it. Without this a menu opens with nothing selected and arrow
    /// keys or the d-pad do nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SelectOnEnable : MonoBehaviour
    {
        [Tooltip("Element that gets the focus when this object becomes active.")]
        public Selectable target;

        private void OnEnable() => Select();

        private void Update()
        {
            // A click on empty space clears the selection; take it back so navigation keeps working.
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null) Select();
        }

        private void Select()
        {
            if (target == null || EventSystem.current == null || !target.gameObject.activeInHierarchy) return;
            EventSystem.current.SetSelectedGameObject(target.gameObject);
        }
    }
}
