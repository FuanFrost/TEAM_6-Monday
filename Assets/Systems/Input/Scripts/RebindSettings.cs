using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CookingGame.Input
{
    /// <summary>Warriors-style interactive rebinding, using MonHunVroom's prefab binding renderer.</summary>
    public sealed class RebindSettings : MonoBehaviour
    {
        [SerializeField] private KeybindBindingRow bindingRowPrefab;
        [SerializeField] private Transform rowsParent;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string bindingGroup = "Keyboard&Mouse";
        [SerializeField, Tooltip("Limit Player rows to individual WASD keys, Jump, Dash, Interact and Drop. Other maps are unaffected.")]
        private bool primaryPlayerBindingsOnly = true;
        [SerializeField] private TMP_Text statusText;
        [SerializeField, Min(1f)] private float timeoutSeconds = 10f;

        private readonly List<KeybindBindingRow> rows = new();
        private readonly List<InputAction> suspendedActions = new();
        private InputActionRebindingExtensions.RebindingOperation operation;
        private KeybindBindingRow listeningRow;
        private Coroutine pendingStart;
        private bool ownsRebind;

        private void OnEnable()
        {
            GameInput.CancelRebindRequested += CancelRebind;
            Rebuild();
        }
        private void OnDisable()
        {
            GameInput.CancelRebindRequested -= CancelRebind;
            CancelRebind();
        }
        private void OnApplicationFocus(bool focused) { if (!focused) CancelRebind(); }

        public void Rebuild()
        {
            CancelRebind();
            foreach (var row in rows)
                if (row != null) { row.gameObject.SetActive(false); Destroy(row.gameObject); }
            rows.Clear();
            var map = GameInput.Actions?.FindActionMap(actionMapName);
            if (map == null || bindingRowPrefab == null) return;
            foreach (var action in map.actions)
            {
                for (int index = 0; index < action.bindings.Count; index++)
                {
                    var binding = action.bindings[index];
                    // Composite roots are not controls; expose every required part and alternative.
                    if (binding.isComposite || !MatchesGroup(binding, bindingGroup)) continue;
                    if (primaryPlayerBindingsOnly && actionMapName == "Player" && !IsPrimaryPlayerBinding(action, binding)) continue;
                    string label = action.name == "DropItem" ? "Drop" : action.name;
                    if (action.name == "Move" && binding.isPartOfComposite && !string.IsNullOrEmpty(binding.name))
                        label = char.ToUpperInvariant(binding.name[0]) + binding.name.Substring(1);
                    else if (!string.IsNullOrEmpty(binding.name)) label += " / " + binding.name;
                    var row = Instantiate(bindingRowPrefab, rowsParent != null ? rowsParent : transform, false);
                    row.name = $"Binding_{action.name}_{index}";
                    row.Configure(this, action, index, label);
                    rows.Add(row);
                }
            }
            SetStatus("Select a binding to change it. Escape cancels while listening.");
        }

        public void ShowKeyboardBindings() { bindingGroup = "Keyboard&Mouse"; Rebuild(); }
        public void ShowGamepadBindings() { bindingGroup = "Gamepad"; Rebuild(); }
        public void ResetAllBindings() { if (!GameInput.IsRebinding) GameInput.ResetAllBindings(); }

        public void StartRebind(InputAction action, int index, KeybindBindingRow row)
        {
            if (GameInput.IsPenaltyActive)
            {
                SetStatus("Complete an order to restore controls before rebinding.");
                return;
            }
            if (!isActiveAndEnabled || GameInput.IsRebinding || action == null ||
                index < 0 || index >= action.bindings.Count || action.bindings[index].isComposite) return;
            GameInput.IsRebinding = ownsRebind = true;
            listeningRow = row;
            foreach (var item in rows) item.SetListening(true);
            // Do not let the newly pressed binding also trigger gameplay. Keep UI navigation alive.
            foreach (var candidate in GameInput.Actions)
                if (candidate.enabled && (candidate.actionMap.name != "UI" || candidate == action))
                    suspendedActions.Add(candidate);
            foreach (var candidate in suspendedActions) candidate.Disable();
            SetStatus($"Press a control for {action.name}. Escape cancels.");
            pendingStart = StartCoroutine(BeginNextFrame(action, index));
        }

        private IEnumerator BeginNextFrame(InputAction action, int index)
        {
            // Ignore the click/submit that opened the listening state.
            yield return null;
            pendingStart = null;
            try
            {
                operation = CreateRebindOperation(action, index, timeoutSeconds)
                    .OnComplete(_ => Finish(false))
                    .OnCancel(_ => Finish(true));
                operation.Start();
            }
            catch (Exception exception)
            {
                Finish(true);
                Debug.LogException(exception, this);
            }
        }

        public void CancelRebind()
        {
            if (!ownsRebind) return;
            if (pendingStart != null) { StopCoroutine(pendingStart); pendingStart = null; }
            if (operation != null) operation.Cancel();
            else Finish(true);
        }

        private void Finish(bool cancelled)
        {
            var completed = operation;
            operation = null;
            completed?.Dispose();
            foreach (var action in suspendedActions) action.Enable();
            suspendedActions.Clear();
            GameInput.IsRebinding = ownsRebind = false;
            foreach (var row in rows) if (row != null) row.SetListening(false);
            if (!cancelled) GameInput.SaveOverrides();
            if (listeningRow != null) listeningRow.RefreshBindingDisplay();
            listeningRow = null;
            SetStatus(cancelled ? "Rebind cancelled." : "Binding saved.");
        }

        private void SetStatus(string message) { if (statusText != null) statusText.text = message; }

        public static bool IsPrimaryPlayerBinding(InputAction action, InputBinding binding)
        {
            if (action.name == "Move")
            {
                if (!(binding.path ?? "").StartsWith("<Keyboard>")) return true;
                return binding.path == "<Keyboard>/w" || binding.path == "<Keyboard>/s"
                    || binding.path == "<Keyboard>/a" || binding.path == "<Keyboard>/d";
            }
            return action.name == "Jump" || action.name == "Dash" || action.name == "Interact" || action.name == "DropItem";
        }

        public static bool MatchesGroup(InputBinding binding, string group)
        {
            if (string.IsNullOrEmpty(group)) return true;
            foreach (string value in (binding.groups ?? "").Split(';'))
                if (value.Trim() == group) return true;
            // Several existing bindings (e.g. Jump) intentionally have no scheme group.
            if (!string.IsNullOrEmpty(binding.groups?.Trim(';'))) return false;
            string path = binding.path ?? "";
            return group == "Keyboard&Mouse"
                ? path.StartsWith("<Keyboard>") || path.StartsWith("<Mouse>") || path.StartsWith("<Pointer>")
                : group == "Gamepad" && path.StartsWith("<Gamepad>");
        }

        /// <summary>Creates a disabled-action operation; the caller owns callbacks, start and disposal.</summary>
        public static InputActionRebindingExtensions.RebindingOperation CreateRebindOperation(
            InputAction action, int index, float timeout = 10f)
        {
            var rebind = action.PerformInteractiveRebinding(index)
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithControlsExcluding("<Keyboard>/escape")
                .WithCancelingThrough("<Keyboard>/escape")
                .WithTimeout(timeout)
                .OnMatchWaitForAnother(0.1f);
            foreach (string path in AllowedDevices(action.bindings[index]))
                rebind.WithControlsHavingToMatchPath(path);
            return rebind;
        }

        private static IEnumerable<string> AllowedDevices(InputBinding binding)
        {
            // Restrict by the original layout, never by the overridden path. Keyboard/mouse share a scheme.
            string path = binding.path ?? "";
            if (path.StartsWith("<Keyboard>") || path.StartsWith("<Mouse>") || path.StartsWith("<Pointer>"))
            {
                yield return "<Keyboard>";
                yield return "<Mouse>";
            }
            else if (path.StartsWith("<"))
            {
                int end = path.IndexOf('>');
                if (end > 0) yield return path.Substring(0, end + 1);
            }
        }
    }
}
