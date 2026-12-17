using CupOHappiness.DeviceKeybindDisplay.Integrations.InputSystem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CookingGame.Input
{
    /// <summary>A reusable prefab row. Binding IDs survive reordering the input asset.</summary>
    public sealed class KeybindBindingRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text actionNameText;
        [SerializeField] private InputBindingDisplay bindingDisplay;
        [SerializeField] private Button rebindButton;
        [SerializeField] private Button resetButton;
        private RebindSettings owner;
        private InputAction action;
        private string bindingId;

        public void Configure(RebindSettings settings, InputAction target, int index, string label)
        {
            owner = settings;
            action = target;
            bindingId = action.bindings[index].id.ToString();
            actionNameText.text = label;
            bindingDisplay.SetBindingTarget(action, index);
            rebindButton.onClick.RemoveAllListeners();
            rebindButton.onClick.AddListener(StartRebind);
            resetButton.onClick.RemoveAllListeners();
            resetButton.onClick.AddListener(ResetBinding);
        }

        private int BindingIndex
        {
            get
            {
                if (action != null)
                    for (int i = 0; i < action.bindings.Count; i++)
                        if (action.bindings[i].id.ToString() == bindingId) return i;
                return -1;
            }
        }

        public void StartRebind()
        {
            int index = BindingIndex;
            if (index >= 0) owner.StartRebind(action, index, this);
        }

        public void ResetBinding()
        {
            int index = BindingIndex;
            if (GameInput.IsRebinding || GameInput.IsPenaltyActive || index < 0) return;
            action.RemoveBindingOverride(index);
            GameInput.SaveOverrides();
            RefreshBindingDisplay();
        }

        public void SetListening(bool listening)
        {
            rebindButton.interactable = !listening;
            resetButton.interactable = !listening;
        }

        public void RefreshBindingDisplay() => bindingDisplay.RefreshGraphic();
    }
}
