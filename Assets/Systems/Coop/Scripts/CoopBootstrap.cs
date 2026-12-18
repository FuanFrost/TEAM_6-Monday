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

        private readonly List<InputActionAsset> privateCopies = new List<InputActionAsset>();
        // The private copy of each player's actions (null for the player on the shared asset). Used to re-point a gamepad copy at a re-plugged pad.
        private readonly InputActionAsset[] slotCopies = new InputActionAsset[2];

        private static readonly string[] ActionNames = { "Player/Move", "Player/Jump", "Player/Dash", "Player/Interact", "Player/DropItem" };

        private void Awake()
        {
            IsCoop = (CoopSession.TwoPlayers || startInCoop) && playerTwo != null && settings != null;
            CoopSession.Active = IsCoop;
            if (!IsCoop)
            {
                if (playerTwo != null) playerTwo.SetActive(false);
                if (PlayerJoin.IsFilled(0))
                {
                    var soloActions = Input.GameInput.Actions;
                    var soloPad = PlayerJoin.GamepadOf(0);
                    if (soloPad == null)
                        ApplyScheme(soloActions, PlayerJoin.SchemeOf(0), false, true);
                    else if (playerOne != null)
                    {
                        soloActions = InputActionAsset.FromJson(soloActions.ToJson());
                        privateCopies.Add(soloActions);
                        slotCopies[0] = soloActions;
                        soloActions.devices = new InputDevice[] { soloPad };
                        ApplyScheme(soloActions, ControlScheme.Gamepad, true, false);
                        var movement = playerOne.GetComponent<PlayerMovement>();
                        if (movement != null) movement.UseActions(soloActions);
                        var interaction = playerOne.GetComponent<KitchenInteraction>();
                        if (interaction != null)
                            interaction.UseActions(soloActions.FindAction("Player/Interact"), soloActions.FindAction("Player/DropItem"));
                    }
                }
                return;
            }

            // Who plays with what. Without a finished join screen (the startInCoop test flag) the old setup stays:
            // P1 on WASD, P2 on the arrows plus every gamepad.
            bool joined = PlayerJoin.Ready;
            var schemes = new ControlScheme[2];
            var pads = new Gamepad[2];
            for (int slot = 0; slot < 2; slot++)
            {
                schemes[slot] = joined ? PlayerJoin.SchemeOf(slot) : (slot == 0 ? ControlScheme.KeyboardWasd : ControlScheme.KeyboardArrows);
                pads[slot] = joined ? PlayerJoin.GamepadOf(slot) : null;
            }

            // The first keyboard player stays on the shared asset, so the key-scramble penalty still reaches them.
            // Everybody else gets a private copy (a gamepad copy is tied to its own pad).
            int sharedPlayer = -1;
            for (int slot = 0; slot < 2 && sharedPlayer < 0; slot++)
                if (schemes[slot] != ControlScheme.Gamepad) sharedPlayer = slot;

            var shared = Input.GameInput.Actions;
            for (int slot = 0; slot < 2; slot++)
            {
                bool useShared = slot == sharedPlayer;
                InputActionAsset asset = shared;
                if (!useShared)
                {
                    asset = InputActionAsset.FromJson(shared.ToJson());
                    privateCopies.Add(asset);
                    slotCopies[slot] = asset;
                    if (pads[slot] != null) asset.devices = new InputDevice[] { pads[slot] };
                }

                // In the old setup P2 also owns every gamepad (unless the setting says otherwise); once players have joined,
                // gamepads belong only to the player whose slot is a Gamepad.
                bool keepGamepads = joined ? schemes[slot] == ControlScheme.Gamepad
                    : (slot == 1 || !settings.player2OwnsGamepad);
                ApplyScheme(asset, schemes[slot], keepGamepads, useShared);

                var player = slot == 0 ? playerOne : playerTwo;
                if (player == null || useShared) continue;
                var movement = player.GetComponent<PlayerMovement>();
                if (movement != null) movement.UseActions(asset);
                var interaction = player.GetComponent<KitchenInteraction>();
                if (interaction != null)
                {
                    interaction.playerIndex = slot;
                    interaction.UseActions(asset.FindAction("Player/Interact"), asset.FindAction("Player/DropItem"));
                }
            }
            var interactionTwo = playerTwo.GetComponent<KitchenInteraction>();
            if (interactionTwo != null) interactionTwo.playerIndex = 1;
            TintCook(playerOne, settings.player1Tint);
            TintCook(playerTwo, settings.player2Tint);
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

        private static void TintCook(GameObject cook, Color tint)
        {
            if (cook == null) return;
            foreach (var renderer in cook.GetComponentsInChildren<SpriteRenderer>(true))
                if (renderer.GetComponent<Animator>() != null) renderer.color = tint;
        }

        /// <summary>
        /// Turns an action asset into one player's controls. KeyboardWasd drops the arrow keys, KeyboardArrows drops the
        /// letters and uses the keys from <see cref="CoopSettings"/>, KeyboardAll keeps the whole keyboard, and Gamepad drops
        /// every keyboard key. Gamepad bindings are dropped unless <paramref name="keepGamepads"/> (or the scheme is Gamepad).
        /// Only changes on the shared asset are recorded, so <see cref="OnDestroy"/> can give them back.
        /// </summary>
        private void ApplyScheme(InputActionAsset asset, ControlScheme scheme, bool keepGamepads, bool isShared)
        {
            foreach (string name in ActionNames)
            {
                var action = asset.FindAction(name);
                if (action == null) continue;
                string replacement = scheme == ControlScheme.KeyboardArrows ? name switch
                {
                    "Player/Jump" => settings.jumpPath,
                    "Player/Dash" => settings.dashPath,
                    "Player/Interact" => settings.interactPath,
                    "Player/DropItem" => settings.dropPath,
                    _ => null
                } : null;

                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    string path = binding.path ?? "";
                    bool keyboard = path.StartsWith("<Keyboard>/");
                    bool arrow = keyboard && path.EndsWith("Arrow");
                    bool pad = path.StartsWith("<Gamepad>");

                    string newPath = null; // null means leave the binding alone
                    switch (scheme)
                    {
                        case ControlScheme.KeyboardWasd:
                            if (arrow) newPath = "";
                            break;
                        case ControlScheme.KeyboardArrows:
                            if (name == "Player/Move") { if (keyboard && !arrow) newPath = ""; }
                            else if (replacement != null && keyboard && !binding.isComposite) newPath = replacement;
                            break;
                        case ControlScheme.Gamepad:
                            if (keyboard) newPath = "";
                            break;
                    }
                    if (pad && !keepGamepads && scheme != ControlScheme.Gamepad) newPath = "";
                    if (newPath == null) continue;

                    if (isShared) savedOverrides.Add((action, i, binding.overridePath));
                    action.ApplyBindingOverride(i, newPath);
                }
            }
        }

        private void OnEnable() => PlayerJoin.DeviceRestored += OnPadRestored;

        private void OnDisable() => PlayerJoin.DeviceRestored -= OnPadRestored;

        // The pad of a joined player came back (possibly as a new device): point that player's actions at it again.
        private void OnPadRestored(int slot)
        {
            if (slot < 0 || slot > 1 || slotCopies[slot] == null) return;
            Gamepad pad = PlayerJoin.GamepadOf(slot);
            if (pad != null) slotCopies[slot].devices = new InputDevice[] { pad };
        }

        private void OnDestroy()
        {
            // Give the shared asset its keys and gamepad back.
            foreach (var saved in savedOverrides)
            {
                if (saved.action == null) continue;
                if (saved.previous == null) saved.action.RemoveBindingOverride(saved.index);
                else saved.action.ApplyBindingOverride(saved.index, saved.previous);
            }
            savedOverrides.Clear();

            // Private copies belong to this scene: destroy them so no stale, device-bound actions leak into the next one.
            foreach (var copy in privateCopies)
                if (copy != null) Destroy(copy);
            privateCopies.Clear();
        }
    }
}
