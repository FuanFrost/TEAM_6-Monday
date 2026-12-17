using UnityEngine;

namespace Platformer
{

	/// <summary>
	/// Shared movement settings edited in the Inspector. Tooltips describe the effect of each value.
	/// Fields marked calculated are recomputed in the editor; tune their source settings instead.
	/// </summary>
	[CreateAssetMenu(menuName = "2D Platformer/Player Data")] 
	// Create an asset with Create > 2D Platformer > Player Data, then assign it to PlayerMovement.Data.
	// Every player using the same asset shares these settings. Duplicate the asset for a separate preset.
	// Distances use world units, speeds use world units per second, and durations use seconds.
	public class PlayerData : ScriptableObject
	{
		[Header("Gravity")] 
		
		[Tooltip("Calculated downward acceleration from Jump Height and Jump Time To Apex. Change those settings instead of this value.")]
		[HideInInspector] 
		public float gravityStrength; 

		
		[Tooltip("Calculated Rigidbody2D gravity multiplier, relative to project Physics 2D gravity. Do not tune this value directly.")]
		[HideInInspector] 
		public float gravityScale;
		//Also the value the player's rigidbody2D.gravityScale is set to.
		
		[Tooltip("Multiplies normal gravity while falling. Higher values accelerate the fall more strongly after the top of a jump.")]
		public float fallGravityMult = 1.5f;
		
		
		
		[Tooltip("Maximum downward speed in a normal fall, in world units per second. Higher values allow faster falls.")]
		public float maxFallSpeed = 25f;
		[Space(5)] 
		[Tooltip("Multiplies normal gravity while falling with down input held. Higher values increase downward acceleration.")]
		public float fastFallGravityMult = 2f;
		
		[Tooltip("Maximum downward speed with down input held, in world units per second. Higher values allow faster downward movement.")]
		public float maxFastFallSpeed = 30f;

		[Space(20)] [Header("Run")] 
		
		[Tooltip("Target horizontal running speed, in world units per second. Higher values make the player run faster.")]
		public float runMaxSpeed = 11f;
		
		[Tooltip("How quickly running approaches the target speed. Higher values reach it sooner; lower values build speed more gradually.")]
		public float runAcceleration = 2.5f; // OnValidate limits this to 0.01 through Run Max Speed. 
		
		[Tooltip("Calculated running-force multiplier. Change Run Acceleration instead of editing this value.")]
		[HideInInspector]public float runAccelAmount = 11.36f;
		
		[Tooltip("How quickly horizontal movement stops after input is released. Higher values stop sooner; lower values allow more continued movement.")] // OnValidate limits this to 0.01 through Run Max Speed.
		public float runDeceleration = 1f;

		[HideInInspector][Tooltip("Calculated stopping-force multiplier. Change Run Deceleration instead of editing this value.")]
		public float runDecelAmount = 4.5f;

		[Space(5)] 
		
		[Tooltip("Horizontal acceleration multiplier in the air. 1 keeps ground-level control; 0 prevents input from adding horizontal acceleration.")]
		[Range(0f, 1)] 
		public float accelInAir = 0.65f;
		
		[Tooltip("Horizontal stopping-force multiplier in the air. 1 stops as strongly as on the ground; 0 keeps horizontal speed after input is released.")]
		[Range(0f, 1)] 
		public float decelInAir = 0f;

		[Space(5)] 
		
		[Tooltip("When enabled, air movement does not slow the player if they already exceed the target speed in the same direction. Gravity and collisions still apply.")]
		public bool doConserveMomentum = true;

		[Space(20)] [Header("Jump")] 
		
		[Tooltip("Target jump height in world units. Higher values increase jump height and recalculate gravity and jump impulse. Input, gravity multipliers, and Rigidbody2D mass also affect the actual height.")]		
		public float jumpHeight = 4.5f;

		[Tooltip("Target seconds from jump start to its highest point. Higher values make the rise take longer; lower values make it quicker. Also recalculates gravity and jump impulse.")]
		public float jumpTimeToApex = 0.3f;//These values also control the gravity and jump force.

		[Tooltip("Calculated upward jump impulse. Change Jump Height or Jump Time To Apex instead. Rigidbody2D mass affects the resulting speed.")]
		[HideInInspector] public float jumpForce = 30f;

		[Space(5)][Header("Both Jumps")]
		
		[Tooltip("Gravity multiplier after the jump-release handler runs while rising. Higher values shorten the jump more strongly. Requires the release callback to be connected.")]
		public float jumpCutGravityMult = 2f;

		[Tooltip("Gravity multiplier near the highest point of a jump. Lower values keep the player near that height longer; 1 uses normal gravity. This is not a duration.")]
		[Range(0f, 1f)]
		public float jumpHangGravityMult = 0.5f;

		[Tooltip("Vertical speed range around zero where near-top jump settings apply, in world units per second. Higher values apply those settings during more of the jump.")]
		public float jumpHangTimeThreshold = 1f; // Near-top settings apply while absolute vertical speed is below this value.

		[Space(0.5f)]
		
		[Tooltip("Horizontal acceleration multiplier near the top of a jump. Above 1 strengthens air control; below 1 weakens it.")]
		public float jumpHangAccelerationMult = 1.1f;
		
		[Tooltip("Target horizontal speed multiplier near the top of a jump. Above 1 allows faster movement; below 1 lowers the target speed.")]
		public float jumpHangMaxSpeedMult = 1.3f;

		[Header("Wall Jump")]
		
		[Tooltip("Wall-jump impulse: X pushes away from the wall; Y pushes upward. Larger positive values increase the push on that axis. Rigidbody2D mass affects the resulting speed.")]
		public Vector2 wallJumpForce = new Vector2(14f, 25f);

		[Space(5)] 
		
		[Tooltip("Horizontal input influence during a wall jump. 0 ignores steering; 1 uses full steering. Lower values preserve the initial push away from the wall longer.")]
		[Range(0f, 1f)]
		public float wallJumpRunLerp = 0.875f;

		[Tooltip("Seconds to apply wall-jump movement rules. Higher values keep reduced steering active longer. Wall Jump Run Lerp controls how much steering remains.")]
		[Range(0f, 1.5f)] 
		public float wallJumpTime = 0.2f;

		[Space(20)] [Header("Slide")] 
		
		[Tooltip("Target wall-slide speed in world units per second. Use a negative value for downward movement; more negative values slide faster.")]
		public float slideSpeed = -1f;
		
		[Tooltip("How strongly wall sliding approaches Slide Speed. Higher values reach the target speed sooner.")]
		public float slideAccel = 3f;

		[Header("Assists")] 
		
		[Tooltip("Seconds after losing ground or wall contact during which that contact still counts for a jump. Higher values allow a later jump after leaving an edge or wall.")]
		[Range(0.01f, 0.5f)]
		public float coyoteTime = 0.1f;

		[Tooltip("Seconds to remember a jump press while jumping is not yet allowed. Higher values accept earlier presses before landing or reaching a wall.")]
		[Range(0.01f, 0.5f)]
		public float jumpInputBufferTime = 0.2f; //The requirements like being grounded.

		[Space(20)] [Header("Dash")] 
		
		[Tooltip("Maximum stored dash charges. Higher values allow more dashes before refilling. Use a whole number of at least 1 to allow dashing.")]
		public int dashAmount = 2;
		[Tooltip("Speed during the fast dash phase, in world units per second. Higher values move farther during the same Dash Attack Time.")]
		public float dashSpeed = 30f;
		
		[Tooltip("Real-time seconds to pause all scaled game time at dash start. Higher values lengthen the pause. The current code resumes at time scale 1.")]
		public float dashSleepTime; // PerformSleep changes global Time.timeScale, not just this player.

		[Space(5)] 
		
		[Tooltip("Seconds to maintain Dash Speed with gravity disabled. Higher values extend the fast dash phase. Speed is applied immediately, not gradually.")]
		public float dashAttackTime = 0.15f;

		[Space(5)]
		
		[Tooltip("Seconds to remain in the dash state after the fast phase. Gravity resumes and Dash End Speed is assigned at the start of this phase. This is not a gradual stop time.")]
		public float dashEndTime = 0.15f; // Duration of the second dash phase; speed is not interpolated during this phase.
		
		[Tooltip("Speed assigned when the fast dash ends, for X and Y separately, multiplied by dash direction. Higher values retain more speed on that axis.")]
		public Vector2 dashEndSpeed = new Vector2(15f, 15f);
		
		[Tooltip("Horizontal steering influence used during the fast dash phase in the current code. 0 ignores steering; 1 allows full steering. Despite its name, this currently applies during the fast phase.")]
		[Range(0f, 1f)] 
		public float dashEndRunLerp = 0.5f;
		
		[Space(5)]
		
		[Tooltip("Seconds before one dash charge is restored. Higher values make refilling slower. Ground contact starts automatic refills; external refill calls use the same delay.")]
		public float dashRefillTime = 0.1f;
		
		[Space(5)]
		
		[Tooltip("Seconds to remember a dash press while no dash is available. Higher values accept earlier presses before a charge becomes available.")]
		[Range(0.01f, 0.5f)] 
		public float dashInputBufferTime = 0.1f;


		// Jump Height and Jump Time To Apex describe the rise to the highest point of a jump.
		// Recompute gravity and jump force together so those two settings remain consistent.
		// Unity calls this when the asset changes in the Editor, not when values change during play.
		// Keep Jump Time To Apex and Run Max Speed above zero, and project gravity below zero.
		// These calculations divide by those values; invalid inputs can produce invalid movement settings.
		private void OnValidate()
		{
			//Calculate gravity strength using the formula (gravity = 2 * jumpHeight / timeToJumpApex^2) 
			gravityStrength = -(2 * jumpHeight) / (jumpTimeToApex * jumpTimeToApex);

			//Calculate the rigidbody2D's gravity scale (ie: gravity strength relative to unity's gravity value, see project settings/Physics2D)
			gravityScale = gravityStrength / Physics2D.gravity.y;

			// The factor 50 was tuned for a 0.02-second physics step (50 updates per second).
			// If the physics timestep changes, retest movement; this calculation does not read that setting.
			runAccelAmount = (50 * runAcceleration) / runMaxSpeed;
			runDecelAmount = (50 * runDeceleration) / runMaxSpeed;

			//Calculate jumpForce using the formula (initialJumpVelocity = gravity * timeToJumpApex)
			jumpForce = Mathf.Abs(gravityStrength) * jumpTimeToApex;

			#region Variable Ranges

			runAcceleration = Mathf.Clamp(runAcceleration, 0.01f, runMaxSpeed);
			runDeceleration = Mathf.Clamp(runDeceleration, 0.01f, runMaxSpeed);

			#endregion
		}
	}
}