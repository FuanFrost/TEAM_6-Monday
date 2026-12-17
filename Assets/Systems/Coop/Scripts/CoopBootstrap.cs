using System.Collections.Generic;
using Platformer;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CookingGame
{
    /// <summary>
    /// Switches the scene between one and two players before anything else wakes up. In two-player mode it
    /// gives each cook their own keys, turns on Player 2, hands the camera to the split-screen camera and
    /// lets the cooks pass through each other.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    public sealed class CoopBootstrap : MonoBehaviour
    {
        public CoopSettings settings;
        [Tooltip("Testing only: start in two-player mode without going through the menu.")]
        public bool startInCoop;
        public GameObject playerOne;
        public GameObject playerTwo;
        public CoopSplitCamera splitCamera;
        [Tooltip("Components that normally drive the camera (Cinemachine brain, zoom) and must stop in two-player mode.")]
        public Behaviour[] disableInCoop = new Behaviour[0];

        public bool IsCoop { get; private set; }

        private readonly List<(InputAction action, int index, string previous)> savedOverrides = new List<(InputAction, int, string)>();

        private static readonly string[] ActionNames = { "Player/Move", "Player/Jump", "Player/Dash", "Player/Interact", "Player/DropItem" };

        private void Awake()
        {
            IsCoop = (CoopSession.TwoPlayers || startInCoop) && playerTwo != null && settings != null;
            CoopSession.Active = IsCoop;
            if (!IsCoop)
            {
                if (playerTwo != null) playerTwo.SetActive(false);
                return;
            }

            // Player 1 keeps the shared asset (and its key-scramble penalty) but loses the arrows and the gamepad.
            var shared = Input.GameInput.Actions;
            foreach (string name in ActionNames)
            {
                var action = shared.FindAction(name);
                if (action == null) continue;
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    string path = action.bindings[i].path ?? "";
                    bool arrow = path.StartsWith("<Keyboard>/") && path.EndsWith("Arrow");
                    bool pad = settings.player2OwnsGamepad && path.StartsWith("<Gamepad>");
                    if (!arrow && !pad) continue;
                    savedOverrides.Add((action, i, action.bindings[i].overridePath));
                    action.ApplyBindingOverride(i, "");
                }
            }

            // Player 2 gets a private copy of the controls: arrows to move, and the keys from the settings.
            var copy = InputActionAsset.FromJson(shared.ToJson());
            foreach (string name in ActionNames)
            {
                var action = copy.FindAction(name);
                if (action == null) continue;
                string replacement = name switch
                {
                    "Player/Jump" => settings.jumpPath,
                    "Player/Dash" => settings.dashPath,
                    "Player/Interact" => settings.interactPath,
                    "Player/DropItem" => settings.dropPath,
                    _ => null
                };
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    string path = action.bindings[i].path ?? "";
                    if (name == "Player/Move")
                    {
                        // Keep the arrows and the gamepad; drop the letters.
                        if (path.StartsWith("<Keyboard>/") && !path.EndsWith("Arrow")) action.ApplyBindingOverride(i, "");
                    }
                    else if (replacement != null && path.StartsWith("<Keyboard>/") && !action.bindings[i].isComposite)
                        action.ApplyBindingOverride(i, replacement);
                }
            }

            var movement = playerTwo.GetComponent<PlayerMovement>();
            if (movement != null) movement.UseActions(copy);
            var interaction = playerTwo.GetComponent<KitchenInteraction>();
            if (interaction != null)
            {
                interaction.playerIndex = 1;
                interaction.UseActions(copy.FindAction("Player/Interact"), copy.FindAction("Player/DropItem"));
            }
            foreach (var renderer in playerTwo.GetComponentsInChildren<SpriteRenderer>(true))
                renderer.color *= settings.player2Tint;
            playerTwo.SetActive(true);

            if (settings.playersPassThrough && playerOne != null)
                foreach (var a in playerOne.GetComponentsInChildren<Collider2D>(true))
                    foreach (var b in playerTwo.GetComponentsInChildren<Collider2D>(true))
                        Physics2D.IgnoreCollision(a, b, true);

            foreach (var behaviour in disableInCoop)
                if (behaviour != null) behaviour.enabled = false;
            if (splitCamera != null && playerOne != null)
            {
                splitCamera.settings = settings;
                splitCamera.Activate(playerOne.transform, playerTwo.transform);
            }
        }

        private void OnDestroy()
        {
            // Give Player 1's arrows and gamepad back to the shared asset.
            foreach (var saved in savedOverrides)
            {
                if (saved.action == null) continue;
                if (saved.previous == null) saved.action.RemoveBindingOverride(saved.index);
                else saved.action.ApplyBindingOverride(saved.index, saved.previous);
            }
            savedOverrides.Clear();
        }
    }
}
