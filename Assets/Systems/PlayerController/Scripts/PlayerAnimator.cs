/*
 * Updates the child sprite rotation, animation parameters, and jump/landing effects.
 * PlayerMovement sets startedJumping and justLanded; this script clears each flag after using it.
 * Requires PlayerMovement on this object and an Animator on the child SpriteRenderer.
 */

using System;
using UnityEngine;

namespace Platformer
{
    /// <summary>
    /// Updates animation, sprite tilt and short-lived jump/landing effects.
    /// All changes are visual; this component does not move the player or its collider.
    /// </summary>
    public class PlayerAnimator : MonoBehaviour
    {
        
        //==================================================================================
        #region PUBLIC REFERENCES
        // One-time notifications from PlayerMovement. Each flag is cleared after its animation/effect is shown.
        // These properties are set by scripts, not edited in the Inspector.
        public bool startedJumping { private get; set; }
        public bool justLanded { private get; set; }

        [Tooltip("Legacy saved value. Changing it has no effect; animation reads vertical speed directly from PlayerMovement.RB.")]
        public float currentVelY; // Kept to preserve existing serialized prefab data.
        
        #endregion
        //==================================================================================

        #region PIVATE REFERENCES
        
        private PlayerMovement mov;
        private Animator anim;
        private SpriteRenderer spriteRend;
        private float pushPoseStart, pushPoseDuration, pushPoseDirection;
        private bool fallingPose;

        /// <summary>Animate a shove or a stagger on the render child without rotating the collider.</summary>
        public void PlayPushPose(float direction, bool fall, float duration)
        {
            pushPoseStart = Time.time;
            pushPoseDuration = duration;
            pushPoseDirection = direction;
            fallingPose = fall;
        }
        
        [Header("Particle FX")]
        [Tooltip("Effect prefab created when a jump starts. Replacing it changes the jump effect, not movement. Assign a valid prefab; created effects are removed after one second.")]
        [SerializeField]private GameObject jumpFX;
        [Tooltip("Effect prefab created when landing is reported. Replacing it changes the landing effect, not movement. Assign a valid prefab; created effects are removed after one second.")]
        [SerializeField] private GameObject landFX;

        #endregion
        //==================================================================================

        #region VARIABLES

        [Tooltip("Largest sideways rotation of the sprite, in degrees. Higher values make the visual tilt stronger; 0 removes tilt. The player collider is not rotated.")]
        [Header("Movement Tilt")] [SerializeField]
        private float maxTilt;

        [Tooltip("Fraction of the remaining rotation applied each frame. 0 holds the current tilt; 1 changes it immediately. Higher values respond faster. This is frame-based, so frame rate affects the transition.")]
        [SerializeField] [Range(0, 1)] private float tiltSpeed;

        #endregion
        //==================================================================================

        

        
        //==================================================================================
        private void Start()
        {
            mov = GetComponent<PlayerMovement>();
            spriteRend = GetComponentInChildren<SpriteRenderer>();
            anim = spriteRend.GetComponent<Animator>();
        }
        
        //==================================================================================
        // Run after movement updates so the sprite uses the latest movement state.
        // Only the visual child rotates; physics and camera tracking still use the player root.
        private void LateUpdate()
        {
            float elapsed = Time.time - pushPoseStart;
            if (elapsed < pushPoseDuration)
            {
                float progress = elapsed / pushPoseDuration;
                float weight = fallingPose
                    ? Mathf.Clamp01(Mathf.Min(progress * 7f, (1f - progress) * 2.5f))
                    : Mathf.Sin(progress * Mathf.PI);
                float angle = fallingPose ? 82f : 27f;
                spriteRend.transform.localRotation = Quaternion.Euler(0f, 0f, -pushPoseDirection * angle * weight);
                CheckAnimationState();
                return;
            }
            #region Tilt

            // Convert horizontal movement into a visual tilt. Facing left reverses only the visual calculation.
            float tiltProgress;

            int mult = -1;

            if (mov.IsSliding)
            {
                tiltProgress = 0.25f;
            }
            else
            {
                tiltProgress = Mathf.InverseLerp(-mov.Data.runMaxSpeed, mov.Data.runMaxSpeed, mov.RB.linearVelocity.x);
                mult = (mov.IsFacingRight) ? 1 : -1;
            }

            float newRot = ((tiltProgress * maxTilt * 2) - maxTilt);
            float rot = Mathf.LerpAngle(spriteRend.transform.localRotation.eulerAngles.z * mult, newRot, tiltSpeed);
            spriteRend.transform.localRotation = Quaternion.Euler(0, 0, rot * mult);

            #endregion

            CheckAnimationState();

            
        }
        
        //==================================================================================
        // The Animator controller must define Jump and Land triggers and Vel X / Vel Y float parameters.
        // Jump is checked before landing. A handled event skips speed updates until the next frame.
        private void CheckAnimationState()
        {
            if (startedJumping)
            {
                anim.SetTrigger("Jump");
                GameObject obj = Instantiate(jumpFX, transform.position - (Vector3.up * transform.localScale.y / 2),
                    Quaternion.Euler(-90, 0, 0));
                Destroy(obj, 1);
                startedJumping = false;
                return;
            }

            if (justLanded)
            {
                anim.SetTrigger("Land");
                GameObject obj = Instantiate(landFX, transform.position - (Vector3.up * transform.localScale.y / 1.5f),
                    Quaternion.Euler(-90, 0, 0));
                Destroy(obj, 1);
                justLanded = false;
                return;
            }

            anim.SetFloat("Vel Y", mov.RB.linearVelocity.y);
            anim.SetFloat("Vel X", MathF.Abs(mov.RB.linearVelocity.x));
        }
        
        //==================================================================================
        
    }
}
