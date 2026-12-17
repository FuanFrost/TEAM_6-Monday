using Platformer;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CookingGame
{
    /// <summary>A short, recoverable shove between nearby cooks; it never changes inventory ownership.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement), typeof(KitchenInteraction))]
    public sealed class CoopPush : MonoBehaviour
    {
        public CoopSettings settings;
        public PlayerMovement opponent;
        private PlayerMovement movement;
        private KitchenInteraction interaction;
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
                    return pad != null ? pad[settings.pushGamepadButton].displayName : "Disconnected";
                }
                var key = scheme == ControlScheme.KeyboardArrows ? settings.pushArrowsKey : settings.pushWasdKey;
                return Keyboard.current != null ? Keyboard.current[key].displayName : key.ToString();
            }
        }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            interaction = GetComponent<KitchenInteraction>();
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
                pressed = Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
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
                || movement.IsDashing || opponent.IsDashing) return false;
            Vector2 delta = opponent.transform.position - transform.position;
            float facing = movement.IsFacingRight ? 1f : -1f;
            if (delta.sqrMagnitude > settings.pushReach * settings.pushReach || delta.x * facing < -0.05f) return false;
            foreach (var hit in Physics2D.LinecastAll(transform.position, opponent.transform.position, interaction.dropObstacles))
                if (!hit.collider.isTrigger && !hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(opponent.transform)) return false;
            readyAt = Time.time + settings.pushCooldownSeconds;
            float direction = Mathf.Abs(delta.x) > 0.05f ? Mathf.Sign(delta.x) : facing;
            opponent.ReceivePush(new Vector2(direction * settings.pushSpeed, settings.pushLift), settings.pushStunSeconds);
            return true;
        }
    }
}
