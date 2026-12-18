using Platformer;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CookingGame
{
    /// <summary>A short shove that knocks the other cook's held item loose.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement), typeof(KitchenInteraction))]
    public sealed class CoopPush : MonoBehaviour
    {
        public CoopSettings settings;
        public PlayerMovement opponent;
        private PlayerMovement movement;
        private KitchenInteraction interaction;
        private KitchenInteraction opponentInteraction;
        private float readyAt;

        /// <summary>Human-readable shove binding for the control assigned to this cook.</summary>
        public string BindingDisplay
        {
            get
            {
                if (settings == null || interaction == null) return string.Empty;
                int slot = interaction.playerIndex;
                var scheme = PlayerJoin.IsFilled(slot) ? PlayerJoin.SchemeOf(slot)
                    : slot == 0 ? ControlScheme.KeyboardWasd : ControlScheme.KeyboardArrows;
                if (scheme == ControlScheme.Gamepad)
                {
                    var pad = PlayerJoin.GamepadOf(slot);
                    if (pad == null || !pad.added) return "Disconnected";
                    var button = pad[settings.pushGamepadButton];
                    if (!string.IsNullOrEmpty(button.shortDisplayName)) return button.shortDisplayName;
                    return settings.pushGamepadButton == GamepadButton.RightShoulder ? "RB / R1" : button.displayName;
                }
                var key = scheme == ControlScheme.KeyboardArrows ? settings.pushArrowsKey : settings.pushWasdKey;
                return Keyboard.current != null ? Keyboard.current[key].displayName : key.ToString();
            }
        }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            interaction = GetComponent<KitchenInteraction>();
            if (opponent != null) opponentInteraction = opponent.GetComponent<KitchenInteraction>();
        }

        private void Update()
        {
            if (!CoopSession.Active || settings == null || !Application.isFocused || Input.GameInput.IsRebinding) return;
            int slot = interaction.playerIndex;
            var scheme = PlayerJoin.IsFilled(slot) ? PlayerJoin.SchemeOf(slot)
                : slot == 0 ? ControlScheme.KeyboardWasd : ControlScheme.KeyboardArrows;
            bool pressed;
            if (scheme == ControlScheme.Gamepad)
            {
                var pad = PlayerJoin.GamepadOf(slot);
                pressed = pad != null && pad.added && pad[settings.pushGamepadButton].wasPressedThisFrame;
            }
            else
            {
                var key = scheme == ControlScheme.KeyboardArrows ? settings.pushArrowsKey : settings.pushWasdKey;
                var keyboard = PlayerJoin.DeviceOf(slot) as Keyboard ?? Keyboard.current;
                pressed = keyboard != null && keyboard.added && keyboard[key].wasPressedThisFrame;
                // The startInCoop testing fallback retains the original second-player gamepad support.
                if (!PlayerJoin.AnyJoined && slot == 1)
                    foreach (var pad in Gamepad.all) pressed |= pad[settings.pushGamepadButton].wasPressedThisFrame;
            }
            if (pressed) TryPush();
        }

        /// <summary>Returns false during pauses, cooldowns, dashes, outside reach, or through a solid wall.</summary>
        public bool TryPush()
        {
            if (!CoopSession.Active || settings == null || opponent == null || !opponent.isActiveAndEnabled
                || interaction.host == null || interaction.host.Round == null || !interaction.host.Round.IsPlaying
                || GameplayPause.IsFrozen || Time.timeScale <= 0f || Time.time < readyAt
                || movement.IsDashing || opponent.IsDashing || movement.IsRecoveringFromPush || opponent.IsRecoveringFromPush) return false;
            Vector2 delta = opponent.transform.position - transform.position;
            float facing = movement.IsFacingRight ? 1f : -1f;
            movement.AnimHandler?.PlayPushPose(facing, false, 0.25f);
            readyAt = Time.time + 0.25f;
            if (delta.sqrMagnitude > settings.pushReach * settings.pushReach) return false;
            foreach (var hit in Physics2D.LinecastAll(transform.position, opponent.transform.position, interaction.dropObstacles))
                if (!hit.collider.isTrigger && !hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(opponent.transform)) return false;
            readyAt = Time.time + settings.pushCooldownSeconds;
            float direction = Mathf.Abs(delta.x) > 0.05f ? Mathf.Sign(delta.x) : facing;
            movement.CheckDirectionToFace(direction > 0f);
            movement.AnimHandler?.PlayPushPose(direction, false, 0.25f);
            opponentInteraction?.DropFromPush(direction);
            opponent.ReceivePush(new Vector2(direction * settings.pushSpeed, settings.pushLift), settings.pushStunSeconds);
            return true;
        }
    }
}
