using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace CookingGame.Input
{
    /// <summary>One temporary, non-identity transposition across the eight primary keyboard slots.
    /// Saved preferences are captured separately and never overwritten by the penalty.</summary>
    public sealed class InputBindingPenalty : IDisposable
    {
        private readonly InputActionAsset actions;
        private readonly Random random;
        private string savedOverrides;
        public bool IsActive { get; private set; }
        public string FirstBindingId { get; private set; }
        public string SecondBindingId { get; private set; }
        public event Action Changed;

        private readonly struct Slot
        {
            public readonly InputAction Action;
            public readonly int Index;
            public InputBinding Binding => Action.bindings[Index];
            public Slot(InputAction action, int index) { Action = action; Index = index; }
        }

        public InputBindingPenalty(InputActionAsset actions, Random random = null)
        {
            this.actions = actions ?? throw new ArgumentNullException(nameof(actions));
            this.random = random ?? new Random();
        }

        public bool IsSwapped(string bindingId) => IsActive &&
            (bindingId == FirstBindingId || bindingId == SecondBindingId);

        public bool Activate()
        {
            if (IsActive) return false;
            var slots = new List<Slot>();
            var map = actions.FindActionMap("Player");
            if (map == null) return false;
            foreach (var action in map.actions)
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    if (!binding.isComposite && RebindSettings.IsPrimaryPlayerBinding(action, binding)
                        && (binding.path ?? "").StartsWith("<Keyboard>") && IsButtonPath(binding.effectivePath))
                        slots.Add(new Slot(action, i));
                }
            var pairs = new List<(Slot first, Slot second)>();
            for (int i = 0; i < slots.Count; i++)
                for (int j = i + 1; j < slots.Count; j++)
                    if (!string.Equals(slots[i].Binding.effectivePath, slots[j].Binding.effectivePath, StringComparison.OrdinalIgnoreCase))
                        pairs.Add((slots[i], slots[j]));
            if (pairs.Count == 0) return false; // Disabled/incompatible controls must never break gameplay.
            var pair = pairs[random.Next(pairs.Count)];
            string firstPath = pair.first.Binding.effectivePath;
            string secondPath = pair.second.Binding.effectivePath;
            savedOverrides = actions.SaveBindingOverridesAsJson();
            FirstBindingId = pair.first.Binding.id.ToString();
            SecondBindingId = pair.second.Binding.id.ToString();
            Mutate(() =>
            {
                pair.first.Action.ApplyBindingOverride(pair.first.Index, secondPath);
                pair.second.Action.ApplyBindingOverride(pair.second.Index, firstPath);
                IsActive = true;
            });
            Changed?.Invoke();
            return true;
        }

        public void Restore()
        {
            if (!IsActive) return;
            Mutate(() => actions.LoadBindingOverridesFromJson(savedOverrides));
            IsActive = false;
            FirstBindingId = SecondBindingId = null;
            savedOverrides = null;
            Changed?.Invoke();
        }

        // Disable/restore exactly the previously enabled Player actions. This clears held-action
        // state and makes the two-path update atomic to input processing, without touching UI.
        private void Mutate(Action mutation)
        {
            var enabled = new List<InputAction>();
            foreach (var action in actions.FindActionMap("Player").actions)
                if (action.enabled) enabled.Add(action);
            foreach (var action in enabled) action.Disable();
            try { mutation(); }
            finally { foreach (var action in enabled) action.Enable(); }
        }

        private static bool IsButtonPath(string path)
        {
            // Original slots are keyboard buttons; custom keyboard/mouse button preferences also work.
            if (string.IsNullOrEmpty(path)) return false;
            if (path.StartsWith("<Keyboard>")) return true;
            return path.StartsWith("<Mouse>/") && path.EndsWith("Button", StringComparison.OrdinalIgnoreCase);
        }

        public void Dispose() => Restore();
    }
}
