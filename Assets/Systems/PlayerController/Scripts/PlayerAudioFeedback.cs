using Ami.BroAudio;
using GameAudio;
using UnityEngine;
using CookingGame.Input;

namespace Platformer
{
    /// <summary>Optional movement audio; removing this component does not change movement.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerMovement))]
    public sealed class PlayerAudioFeedback : MonoBehaviour
    {
        public SoundID footsteps, jump, wallJump, dash, land, wallSlide, ScrableInput;
        [Min(0.05f)] public float stepInterval = 0.28f;
        [Min(0.05f)] public float slideInterval = 0.4f;
        [Min(0f)] public float minimumSpeed = 0.5f;
        private PlayerMovement movement;
        private float nextStep, nextSlide;

        private void OnEnable()
        {
            movement = GetComponent<PlayerMovement>();
            movement.MovementOccurred += OnMovement;
            nextStep = nextSlide = Time.time;
            GameInput.PenaltyActivated += OnScrableInput;
        }

        private void OnDisable()
        {
            if (movement != null) movement.MovementOccurred -= OnMovement;
            GameInput.PenaltyActivated -= OnScrableInput;
        }

        private void OnMovement(PlayerMovement.MovementAction action)
        {
            SoundID sound = action switch
            {
                PlayerMovement.MovementAction.Jump => jump,
                PlayerMovement.MovementAction.WallJump => wallJump,
                PlayerMovement.MovementAction.Dash => dash,
                PlayerMovement.MovementAction.Land => land,
                _ => SoundID.Invalid
            };
            FeedbackAudio.Play(sound);
            nextStep = Time.time + stepInterval;
        }

        private void LateUpdate()
        {
            if (Time.timeScale <= 0f || movement == null || !movement.isActiveAndEnabled || movement.RB == null) return;
            if (movement.IsSliding && Mathf.Abs(movement.RB.linearVelocity.y) >= minimumSpeed)
            {
                if (Time.time >= nextSlide)
                {
                    FeedbackAudio.Play(wallSlide);
                    nextSlide = Time.time + slideInterval;
                }
            }
            else nextSlide = Time.time;

            bool walking = movement.LastOnGroundTime > 0f && !movement.IsJumping
                && !movement.IsWallJumping && !movement.IsDashing
                && Mathf.Abs(movement.RB.linearVelocity.y) < 0.2f
                && Mathf.Abs(movement.RB.linearVelocity.x) >= minimumSpeed;
            if (!walking) { nextStep = Time.time; return; }
            if (Time.time >= nextStep)
            {
                FeedbackAudio.Play(footsteps);
                nextStep = Time.time + stepInterval;
            }
        }

        private void OnScrableInput()
        {
            FeedbackAudio.Play(ScrableInput);
        }

    }
}
