using System.Collections.Generic;
using UnityEngine.UI;
using CupOHappiness.DeviceKeybindDisplay.Integrations.InputSystem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CookingGame.Input
{
    /// <summary>A label and one exact binding, including an individual composite part.</summary>
    [DisallowMultipleComponent]
    public sealed class LabeledBindingDisplay : MonoBehaviour
    {
        [SerializeField] private string bindingLabel = "Interact";
        [SerializeField] private InputActionReference actionReference;
        [SerializeField, HideInInspector] private string bindingId;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private InputBindingDisplay bindingDisplay;

        public string Label => bindingLabel;
        public string BindingId => bindingId;
        public InputAction Action => actionReference != null ? actionReference.action : null;

        private readonly Dictionary<Graphic, Color> normalColors = new();

        private void OnEnable()
        {
            GameInput.BindingStateChanged += OnBindingStateChanged;
            RefreshBinding();
        }

        private void OnDisable()
        {
            GameInput.BindingStateChanged -= OnBindingStateChanged;
            normalColors.Clear();
        }

        private void OnBindingStateChanged() => RefreshBinding();

        public void Configure(InputActionReference reference, string targetBindingId, string label)
        {
            actionReference = reference;
            bindingId = targetBindingId;
            bindingLabel = label;
            RefreshBinding();
        }

        /// <summary>Resolves by GUID, not original key or mutable index. Optional asset supports isolated previews/tests.</summary>
        public void RefreshBinding(InputActionAsset source = null, InputBindingPenalty penalty = null)
        {
            if (labelText != null) labelText.text = bindingLabel;
            if (bindingDisplay == null) return;
            var action = Action;
            if (source != null && action != null) action = source.FindAction(action.id.ToString());
            int index = -1;
            if (action != null)
                for (int i = 0; i < action.bindings.Count; i++)
                    if (!action.bindings[i].isComposite && action.bindings[i].id.ToString() == bindingId)
                    {
                        index = i;
                        break;
                    }
            // A removed binding must not silently show the whole WASD composite or another key.
            bindingDisplay.SetBindingTarget(index >= 0 ? action : null, index);
            bool swapped = penalty != null ? penalty.IsSwapped(bindingId) : source == null && GameInput.IsBindingSwapped(bindingId);
            foreach (var graphic in bindingDisplay.GetComponentsInChildren<Graphic>(true))
            {
                if (!normalColors.ContainsKey(graphic)) normalColors.Add(graphic, graphic.color);
                graphic.color = swapped ? Color.red : normalColors[graphic];
            }
        }
    }
}
