using System;
using System.Collections.Generic;
using System.Linq;
using CookingGame.Input;
using CupOHappiness.DeviceKeybindDisplay.Integrations.InputSystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CookingGame.Editor
{
    public static class InputPenaltyValidation
    {
        private sealed class PairRandom : System.Random
        {
            private readonly int choice;
            public PairRandom(int choice) => this.choice = choice;
            public override int Next(int maxValue) => choice % maxValue;
        }

        [MenuItem("Tools/Input/Validate Control Penalty")]
        public static void Validate()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run outside Play mode.");
            var asset = UnityEngine.Object.Instantiate(InputSystem.actions);
            asset.Disable();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Systems/Input/Prefabs/PlayerKeybindingsDisplay.prefab");
            var display = UnityEngine.Object.Instantiate(prefab);
            string preferences = PlayerPrefs.GetString(GameInput.OverridesKey, "");
            try
            {
                // Ensure restoration means the player's saved preferences, not blindly erasing overrides.
                var jump = asset.FindAction("Player/Jump", true);
                jump.ApplyBindingOverride(Find(jump, "<Keyboard>/space"), "<Keyboard>/z");
                string baseline = asset.SaveBindingOverridesAsJson();
                var move = asset.FindAction("Player/Move", true);
                move.Enable();
                var dash = asset.FindAction("Player/Dash", true);
                dash.Enable();
                var entries = display.GetComponentsInChildren<LabeledBindingDisplay>();
                var pairs = new HashSet<string>();
                bool shiftAndD = false;
                for (int choice = 0; choice < 28; choice++)
                {
                    using (var penalty = new InputBindingPenalty(asset, new PairRandom(choice)))
                    {
                        var before = Paths(asset);
                        Check(penalty.Activate(), "Swap activates");
                        var after = Paths(asset);
                        var changed = before.Keys.Where(id => before[id] != after[id]).ToArray();
                        Check(changed.Length == 2, "Exactly two bindings change");
                        Check(after[changed[0]] == before[changed[1]] && after[changed[1]] == before[changed[0]], "Paths are a true two-way swap");
                        pairs.Add(string.Join("|", changed.OrderBy(id => id)));
                        shiftAndD |= changed.Any(id => before[id] == "<Keyboard>/leftShift") && changed.Any(id => before[id] == "<Keyboard>/d");
                        Check(move.enabled && dash.enabled && !jump.enabled, "Action enable states preserved");
                        string mapping = asset.SaveBindingOverridesAsJson();
                        Check(!penalty.Activate() && asset.SaveBindingOverridesAsJson() == mapping, "Further failure cannot reshuffle");
                        foreach (var entry in entries) entry.RefreshBinding(asset, penalty);
                        Check(entries.Count(IsRed) == 2, "Exactly two swapped key displays are red");
                        Check(entries.Where(e => penalty.IsSwapped(e.BindingId)).All(IsRed), "Red displays identify swapped slots");
                        penalty.Restore();
                        Check(asset.SaveBindingOverridesAsJson() == baseline, "Exact saved custom bindings restored");
                        foreach (var entry in entries) entry.RefreshBinding(asset, penalty);
                        Check(entries.All(entry => !IsRed(entry)), "Restoration clears all red highlights");
                        Check(penalty.Activate(), "Success makes a future swap eligible");
                    }
                    Check(asset.SaveBindingOverridesAsJson() == baseline, "Teardown restores normal mapping");
                }
                Check(pairs.Count == 28 && shiftAndD, "All pairs eligible, including Shift and D");
                ValidateRound(asset);
                Check(PlayerPrefs.GetString(GameInput.OverridesKey, "") == preferences, "Temporary overrides never persist");
                Debug.Log("Control penalty validation passed: all 28 pairs, Shift/D, custom-binding restoration, red keycaps, repeated failure, success eligibility, teardown and round outcome integration.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(display);
                asset.Disable();
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        private static void ValidateRound(InputActionAsset asset)
        {
            var assignments = new Dictionary<string, string> { { "apple", "apple" }, { "carrot", "carrot" } };
            var round = new KitchenRound(assignments, sandwich: new SandwichRecipeConfig(assignments.Values),
                service: new CustomerServiceConfig(patience: 5, advanceDelay: 0, initialArrivalInterval: 0.1f));
            var outcomes = new List<KitchenOutcomeKind>();
            using (var penalty = new InputBindingPenalty(asset, new PairRandom(0)))
            {
                round.SnapshotChanged += snapshot =>
                {
                    outcomes.AddRange(snapshot.Outcomes.Select(o => o.Kind));
                    if (snapshot.PenaltyActive) penalty.Activate(); else penalty.Restore();
                };
                round.Tick(5.01f);
                Check(round.Snapshot.PenaltyActive && penalty.IsActive, "Expiration activates penalty");
                string mapping = asset.SaveBindingOverridesAsJson();
                ActivateNext(round);
                string plate = round.Snapshot.WorldItems.Single(w => w.Item is PlateItem).Item.InstanceId;
                round.Interact(plate);
                round.Interact("submission"); // Empty plate deliberately fails.
                Check(round.Snapshot.PenaltyActive && asset.SaveBindingOverridesAsJson() == mapping, "Incorrect delivery preserves existing swap");
                Check(outcomes.Count(o => o == KitchenOutcomeKind.PenaltyActivated) == 1, "Activation published only on first failure");
                ActivateNext(round);
                var recipe = round.Snapshot.ActiveOrder.Recipe;
                plate = round.Snapshot.WorldItems.Single(w => w.Item is PlateItem).Item.InstanceId;
                foreach (string ingredient in recipe)
                {
                    Check(round.Interact(ingredient) && round.Interact(plate), "Assemble successful recipe");
                }
                Check(round.Interact(plate) && round.Interact("submission"), "Serve correct plate");
                Check(!round.Snapshot.PenaltyActive && !penalty.IsActive, "Successful order restores controls");
                Check(outcomes.Count(o => o == KitchenOutcomeKind.PenaltyRestored) == 1, "Restoration published once");
                ActivateNext(round);
                plate = round.Snapshot.WorldItems.Single(w => w.Item is PlateItem).Item.InstanceId;
                round.Interact(plate);
                round.Interact("submission");
                Check(round.Snapshot.PenaltyActive && penalty.IsActive, "Failure after success can swap again");
                Check(outcomes.Count(o => o == KitchenOutcomeKind.PenaltyActivated) == 2, "Second eligibility emits a new activation");
            }
        }

        private static void ActivateNext(KitchenRound round)
        {
            round.Tick(0.01f);
            var front = round.Snapshot.Customers.Single(c => c.QueuePosition == 0);
            round.CustomerArrived(front.CustomerId);
            Check(round.Snapshot.ActiveOrder != null, "Next customer has an order");
        }

        private static Dictionary<string, string> Paths(InputActionAsset asset) => asset
            .SelectMany(action => action.bindings).ToDictionary(binding => binding.id.ToString(), binding => binding.effectivePath);

        private static bool IsRed(LabeledBindingDisplay entry) => entry.GetComponentInChildren<InputBindingDisplay>()
            .GetComponentsInChildren<Graphic>(true).Any(graphic => graphic.color == Color.red);

        private static int Find(InputAction action, string path)
        {
            for (int i = 0; i < action.bindings.Count; i++) if (action.bindings[i].path == path) return i;
            throw new InvalidOperationException("Missing binding " + path);
        }

        private static void Check(bool valid, string message)
        {
            if (!valid) throw new InvalidOperationException("Penalty validation failed: " + message);
        }
    }
}
