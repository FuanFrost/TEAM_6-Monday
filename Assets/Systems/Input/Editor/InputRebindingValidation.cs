using System;
using System.Linq;
using CookingGame.Input;
using CupOHappiness.DeviceKeybindDisplay.Integrations.InputSystem;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CookingGame.Editor
{
    public static class InputRebindingValidation
    {
        [MenuItem("Tools/Input/Validate Rebinding")]
        public static void Validate()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run validation outside Play mode.");
            var asset = UnityEngine.Object.Instantiate(InputSystem.actions);
            asset.Disable();
            Keyboard keyboard = null;
            GameObject displayObject = null;
            GameObject playerDisplayObject = null;
            try
            {
                var jump = asset.FindAction("Player/Jump", true);
                int index = FindPath(jump, "<Keyboard>/space");
                Check(RebindSettings.MatchesGroup(jump.bindings[index], "Keyboard&Mouse"), "Ungrouped keyboard bindings included");
                keyboard = InputSystem.AddDevice<Keyboard>();
                bool completed = false;
                using (var operation = RebindSettings.CreateRebindOperation(jump, index))
                {
                    operation.OnComplete(_ => completed = true).Start();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                    InputSystem.Update();
                    Check(operation.selectedControl == keyboard.fKey, "Interactive capture selected F");
                    operation.Complete();
                }
                Check(completed && jump.bindings[index].effectivePath == "<Keyboard>/f", "Interactive override applied");
                string json = asset.SaveBindingOverridesAsJson();
                asset.RemoveAllBindingOverrides();
                Check(jump.bindings[index].effectivePath == "<Keyboard>/space", "Reset returns default path");
                asset.LoadBindingOverridesFromJson(json);
                Check(jump.bindings[index].effectivePath == "<Keyboard>/f", "JSON persistence round trip");

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Systems/Input/Prefabs/BindingDisplay.prefab");
                displayObject = UnityEngine.Object.Instantiate(prefab);
                var display = displayObject.GetComponent<InputBindingDisplay>();
                display.SetBindingTarget(jump, index);
                display.RefreshGraphic();
                Check(displayObject.GetComponentsInChildren<TMP_Text>().Any(text => text.text == "F"), "Prefab renders rebound key");
                jump.ApplyBindingOverride(index, "<Keyboard>/g");
                // Edit-mode MonoBehaviours do not subscribe through OnEnable. Exercise rendering
                // explicitly here; automatic change notifications are a Play-mode check.
                display.RefreshGraphic();
                Check(displayObject.GetComponentsInChildren<TMP_Text>().Any(text => text.text == "G"), "Prefab refreshes override");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                bool cancelled = false;
                using (var operation = RebindSettings.CreateRebindOperation(jump, index))
                {
                    operation.OnCancel(_ => cancelled = true).Start();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                    InputSystem.Update();
                }
                Check(cancelled && jump.bindings[index].effectivePath == "<Keyboard>/g", "Escape cancels without replacing binding");
                var move = asset.FindAction("Player/Move", true);
                int up = FindPath(move, "<Keyboard>/w");
                move.ApplyBindingOverride(up, "<Keyboard>/i");
                Check(move.bindings[up].isPartOfComposite && move.bindings[up].effectivePath == "<Keyboard>/i", "Composite parts can be overridden");
                move.RemoveBindingOverride(up);
                Check(move.bindings[up].effectivePath == "<Keyboard>/w", "Composite part resets independently");
                var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Systems/Input/Prefabs/PlayerKeybindingsDisplay.prefab");
                playerDisplayObject = UnityEngine.Object.Instantiate(playerPrefab);
                var entries = playerDisplayObject.GetComponentsInChildren<LabeledBindingDisplay>();
                Check(entries.Select(entry => entry.Label).SequenceEqual(new[] { "Up", "Left", "Down", "Right", "Jump", "Dash", "Interact", "Drop" }), "Eight separately labeled player bindings");
                Check(entries.Select(entry => entry.BindingId).Distinct().Count() == 8, "Every label targets a distinct binding GUID");
                var playerMap = asset.FindActionMap("Player", true);
                int coreCount = playerMap.actions.Sum(action => action.bindings.Count(binding =>
                    !binding.isComposite && RebindSettings.MatchesGroup(binding, "Keyboard&Mouse")
                    && RebindSettings.IsPrimaryPlayerBinding(action, binding)));
                Check(coreCount == 8, "Rebind panel exposes exactly the eight primary keyboard bindings");
                var keys = new[] { "i", "k", "j", "l", "v", "b", "f", "g" };
                for (int i = 0; i < entries.Length; i++)
                {
                    var entry = entries[i];
                    var action = asset.FindAction(entry.Action.id.ToString(), true);
                    int target = -1;
                    for (int b = 0; b < action.bindings.Count; b++)
                        if (action.bindings[b].id.ToString() == entry.BindingId) target = b;
                    Check(target >= 0, "Labeled binding GUID resolves");
                    action.ApplyBindingOverride(target, "<Keyboard>/" + keys[i]);
                    entry.RefreshBinding(asset);
                    var texts = entry.GetComponentInChildren<InputBindingDisplay>().GetComponentsInChildren<TMP_Text>();
                    Check(texts.Length == 1 && texts[0].text == keys[i].ToUpperInvariant(), "Individual rebound key renders for " + entry.Label);
                }
                foreach (var entry in entries)
                {
                    entry.RefreshBinding(asset);
                    var target = entry.GetComponentInChildren<InputBindingDisplay>().GetBindingTarget();
                    Check(target.BindingIndex >= 0, "Individual display never falls back to whole composite");
                }
                Debug.Log("Input validation passed, including eight labeled player bindings and independent rebound key rendering. Project bindings/preferences unchanged.");
            }
            finally
            {
                if (playerDisplayObject != null) UnityEngine.Object.DestroyImmediate(playerDisplayObject);
                if (displayObject != null) UnityEngine.Object.DestroyImmediate(displayObject);
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        private static int FindPath(InputAction action, string path)
        {
            for (int i = 0; i < action.bindings.Count; i++)
                if (action.bindings[i].path == path) return i;
            throw new InvalidOperationException("Missing test binding: " + path);
        }

        private static void Check(bool result, string message)
        {
            if (!result) throw new InvalidOperationException("Input validation failed: " + message);
        }
    }
}
