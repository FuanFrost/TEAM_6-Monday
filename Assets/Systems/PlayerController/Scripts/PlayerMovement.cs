/*
 * Derivative work based on Mix and Jam's Recreating Celeste's Movement https://www.youtube.com/watch?v=STyY26a_dPY
 * and Tarodev's Platformer Character Controller https://youtu.be/3sWTzMsmdx8
 * 
 * Features added:
 * Customizable parameters through a ScriptableObject (PlayerData)
 * 
 * Variable jump height based on button hold time
 * Coyote time for more forgiving jumps
 * Jump apex float for more responsive air control
 * Jump cut for variable jump height
 * Jump input buffering
 *
 * Wall jumping, sticking and sliding
 * 
 * Dash ability with multiple charges
 * Gravity scale manipulation for different states (jumping, falling, sliding)
 * Momentum conservation in air
 * Maximum fall speed capping
 */

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Platformer
{
	/// <summary>
	/// Controls running, jumping, wall sliding and dashing using the assigned PlayerData.
	/// Update reads input and selects states; FixedUpdate applies continuous movement forces.
	/// Item collection and camera zoom are separate components.
	/// </summary>
	// Reads input and selects movement states in Update; applies running and sliding forces in FixedUpdate.
	// Requires a Rigidbody2D, PlayerAnimator, and a PlayerData asset on the configured player prefab.
	public class PlayerMovement : MonoBehaviour
	{
		/// <summary>Committed movement actions; observers may provide audio, VFX or telemetry.</summary>
		public enum MovementAction { Jump, WallJump, Dash, Land }
		public event System.Action<MovementAction> MovementOccurred;
		// The asset is shared: editing it changes every player that references it.
		[Tooltip("Movement preset used by this player. Assign a PlayerData asset. Replacing it changes running, jumping, wall sliding, and dashing together; editing the asset affects all players using it.")]
		public PlayerData Data;

		#region COMPONENTS
		public Rigidbody2D RB { get; private set; }

		// Movement reports jump and landing events to this component. Removing it requires updating those calls.
		public PlayerAnimator AnimHandler { get; private set; }

		#endregion

		#region STATE PARAMETERS

		// Other scripts can read these movement states, but only this controller changes them.
		// They describe runtime behavior; they are not Inspector tuning values.
		[Header("Public ReadOnly Parameters")]
		public bool IsFacingRight { get; private set; }
		public bool IsJumping { get; private set; }
		public bool IsWallJumping { get; private set; }
		public bool IsDashing { get; private set; }
		public bool IsSliding { get; private set; }

		// Remaining contact-validity time in seconds. Positive values allow a recently lost contact to count.
		// Input timers below also count down: a positive value means a recent press is still waiting to be used.
		public float LastOnGroundTime { get; private set; }
		public float LastOnWallTime { get; private set; }
		public float LastOnWallRightTime { get; private set; }
		public float LastOnWallLeftTime { get; private set; }
		
		//==================================================================================
		
		[Header("Private State Parameters")]
		//Jump
		private bool _isJumpCut;
		private bool _isJumpFalling;

		//Wall Jump
		private float _wallJumpStartTime;
		private int _lastWallJumpDir;

		//Dash
		private int _dashesAmount;
		private bool _dashBeingRefilled;
		private Vector2 _lastDashDirection;
		private bool _isDashAttacking;

		//==================================================================================

		[Header("Input Parameters")]
		private Vector2 _moveInput;
		private Collider2D _playerCollider;
		private readonly List<Collider2D> _groundCheckResults = new List<Collider2D>();
		private readonly List<Collider2D> _dropThroughPlatforms = new List<Collider2D>();
		private float _dropThroughUntil;
		public float LastPressedJumpTime { get; private set; }
		public float LastPressedDashTime { get; private set; }
		
		#endregion
		//==================================================================================

		#region CHECK PARAMETERS

		// The selected player's green and blue outlines show these world-space contact checks.
		[Tooltip("Center of the ground-detection box. Position it near the feet. Moving it lower detects ground sooner; placing it inside the player can cause incorrect contact results.")]
		[Header("Checks")] [SerializeField] private Transform _groundCheckPoint;

		[Tooltip("Full width and height of the ground check, in world units. Larger values detect ground farther away; overly large checks may allow jumping before landing. This does not resize the player collider.")]
		[SerializeField] private Vector2 _groundCheckSize = new Vector2(0.49f, 0.03f);
		[Tooltip("Center of the wall check on the player's facing side. Move it outward to detect walls farther away. It changes sides when the player turns.")]
		[Space(5)] [SerializeField] private Transform _frontWallCheckPoint;
		[Tooltip("Center of the wall check opposite the facing side. Move it outward to detect walls farther away. It changes sides when the player turns.")]
		[SerializeField] private Transform _backWallCheckPoint;
		[Tooltip("Full width and height of both wall checks, in world units. Larger values detect walls farther away or over more height; overly large checks may allow wall jumps without close contact.")]
		[SerializeField] private Vector2 _wallCheckSize = new Vector2(0.5f, 1f);

		#endregion

		//==================================================================================

		#region LAYERS & TAGS

		[Tooltip("Layers counted as ground and walls. Add a layer to allow jumping or sliding against its colliders. Exclude the player, camera bounds, and non-solid trigger regions to avoid false contacts.")]
		[Header("Layers & Tags")] [SerializeField]
		private LayerMask _groundLayer;

		#endregion
		
		//==================================================================================

		#region INPUT CALLBACKS

		private bool _enabledMove, _enabledJump, _enabledDash;
		private InputAction _move;
		private InputAction _jump;
		private InputAction _dash;
		private bool _waitForBindingRelease;
		private InputActionAsset _actionsOverride;
		private float _pushedUntil;
		public bool IsRecoveringFromPush => Time.time < _pushedUntil;

		/// <summary>Temporarily yields movement to a shove without dropping held items or changing controls.</summary>
		public void ReceivePush(Vector2 velocity, float stunSeconds)
		{
			if (RB == null || IsDashing || CookingGame.GameplayPause.IsFrozen) return;
			_pushedUntil = Time.time + Mathf.Max(0f, stunSeconds);
			LastPressedJumpTime = LastPressedDashTime = 0f;
			SetGravityScale(Data.gravityScale);
			RB.linearVelocity = velocity;
			AnimHandler?.PlayPushPose(Mathf.Sign(velocity.x), true, Mathf.Max(0.25f, stunSeconds));
		}

		/// <summary>Reads a private copy of the controls (the second player's keys). Call before this component wakes up.</summary>
		public void UseActions(InputActionAsset actions) { _actionsOverride = actions; }

		//==================================================================================
		void OnMove(InputAction.CallbackContext context)
		{
			_moveInput = _waitForBindingRelease ? Vector2.zero : context.ReadValue<Vector2>();
		}

		void OnJump(InputAction.CallbackContext context)
		{
			if (_waitForBindingRelease) return;
			if (context.performed) OnJumpInput();
			if (context.canceled) OnJumpUpInput();
		}

		void OnDash(InputAction.CallbackContext context)
		{
			if (!_waitForBindingRelease) OnDashInput();
		}

		// When the game unfreezes (pause closed), drop buffered jump/dash presses so they do not fire on resume.
		private void OnPauseChanged()
		{
			if (!CookingGame.GameplayPause.IsFrozen) OnBindingsChanged();
		}

		private void OnBindingsChanged()
		{
			_moveInput = Vector2.zero;
			LastPressedJumpTime = LastPressedDashTime = 0;
			_waitForBindingRelease = true;
		}
		#endregion
		//==================================================================================
		//Subscribing to the input system events so you don't have to use the playerInput component.

		private void Awake()
		{
			RB = GetComponent<Rigidbody2D>();
			_playerCollider = GetComponent<Collider2D>();
			AnimHandler = GetComponent<PlayerAnimator>();
			// Gameplay and binding-display prefabs must read the same asset for overrides to take effect.
			var actions = _actionsOverride != null ? _actionsOverride : CookingGame.Input.GameInput.Actions;
			_move = actions.FindAction("Player/Move", true);
			_jump = actions.FindAction("Player/Jump", true);
			_dash = actions.FindAction("Player/Dash", true);
		}

		void OnEnable()
		{
			CookingGame.Input.GameInput.BindingStateChanged += OnBindingsChanged;
			CookingGame.GameplayPause.Changed += OnPauseChanged;
			_enabledMove = !_move.enabled;
			_enabledJump = !_jump.enabled;
			_enabledDash = !_dash.enabled;
			if (_enabledMove) _move.Enable();
			if (_enabledJump) _jump.Enable();
			if (_enabledDash) _dash.Enable();

			_move.performed += OnMove;
			_move.canceled += OnMove;
			// Current behavior only subscribes to performed. OnJump's canceled branch will not run
			// unless a future change also connects _jump.canceled; jump-release shortening depends on that branch.
			_jump.performed += OnJump;
			_dash.performed += OnDash;
		}

		void OnDisable()
		{
			RestorePlatformCollisions();
			CookingGame.Input.GameInput.BindingStateChanged -= OnBindingsChanged;
			CookingGame.GameplayPause.Changed -= OnPauseChanged;
			if (_enabledMove) _move.Disable();
			if (_enabledJump) _jump.Disable();
			if (_enabledDash) _dash.Disable();

			_move.performed -= OnMove;
			_move.canceled -= OnMove;
			_jump.performed -= OnJump;
			_dash.performed -= OnDash;
		}

		private Collider2D FindGround(Vector2 position, Vector2 size)
		{
			Physics2D.OverlapBox(position, size, 0, new ContactFilter2D
			{
				useLayerMask = true,
				layerMask = _groundLayer,
				useTriggers = false
			}, _groundCheckResults);
			foreach (var ground in _groundCheckResults)
			{
				if (!_dropThroughPlatforms.Contains(ground))
					return ground;
			}
			return null;
		}

		private bool TryDropThrough(Collider2D ground)
		{
			var effector = ground.GetComponent<PlatformEffector2D>();
			if (!ground.usedByEffector || effector == null || !effector.isActiveAndEnabled || !effector.useOneWay)
				return false;

			Physics2D.IgnoreCollision(_playerCollider, ground, true);
			_dropThroughPlatforms.Add(ground);
			_dropThroughUntil = Time.time + 0.2f;
			RB.linearVelocity = new Vector2(RB.linearVelocity.x, Mathf.Min(RB.linearVelocity.y, -1f));
			return true;
		}

		private void RestorePlatformCollisions(bool force = true)
		{
			for (int i = _dropThroughPlatforms.Count - 1; i >= 0; i--)
			{
				var platform = _dropThroughPlatforms[i];
				// Wait for separation, so a thick platform cannot catch the player mid-drop.
				if (!force && platform != null &&
				    (Time.time < _dropThroughUntil || _playerCollider.Distance(platform).isOverlapped))
					continue;
				if (platform != null)
					Physics2D.IgnoreCollision(_playerCollider, platform, false);
				_dropThroughPlatforms.RemoveAt(i);
			}
		}

		private void Start()
		{
			SetGravityScale(Data.gravityScale);
			IsFacingRight = true;
		}
		
		//==================================================================================

		private void Update()
		{
			RestorePlatformCollisions(false);
			if (Time.time < _pushedUntil) return;
			if (_waitForBindingRelease && !_move.IsPressed() && !_jump.IsPressed() && !_dash.IsPressed())
				_waitForBindingRelease = false;
			//==================================================================================
			#region TIMERS

			LastOnGroundTime -= Time.deltaTime;
			LastOnWallTime -= Time.deltaTime;
			LastOnWallRightTime -= Time.deltaTime;
			LastOnWallLeftTime -= Time.deltaTime;

			LastPressedJumpTime -= Time.deltaTime;
			LastPressedDashTime -= Time.deltaTime;

			#endregion
			//==================================================================================

			#region INPUT HANDLER

			if (_moveInput.x != 0)
				CheckDirectionToFace(_moveInput.x > 0);

			#endregion
			//==================================================================================

			#region COLLISION CHECKS

			if (!IsDashing && !IsJumping)
			{
				//Ground Check
				var ground = FindGround(_groundCheckPoint.position, _groundCheckSize);
				if (ground != null)
				{
					if (_moveInput.y < -0.5f && TryDropThrough(ground))
					{
						LastOnGroundTime = LastOnWallTime = LastOnWallRightTime = LastOnWallLeftTime = 0;
						LastPressedJumpTime = 0;
					}
					else
					{
						if (LastOnGroundTime < -0.1f)
						{
							AnimHandler.justLanded = true;
							MovementOccurred?.Invoke(MovementAction.Land);
						}
						LastOnGroundTime = Data.coyoteTime;
					}
				}
				//Right Wall Check
				if (((FindGround(_frontWallCheckPoint.position, _wallCheckSize) &&
				      IsFacingRight)
				     || (FindGround(_backWallCheckPoint.position, _wallCheckSize) &&
				         !IsFacingRight)) && !IsWallJumping)
					LastOnWallRightTime = Data.coyoteTime;

				// Left wall check: turning swaps which child check point is on this world-space side.
				if (((FindGround(_frontWallCheckPoint.position, _wallCheckSize) &&
				      !IsFacingRight)
				     || (FindGround(_backWallCheckPoint.position, _wallCheckSize) &&
				         IsFacingRight)) && !IsWallJumping)
					LastOnWallLeftTime = Data.coyoteTime;

				// Retain whichever wall contact was detected most recently. Positive time allows a wall jump.
				LastOnWallTime = Mathf.Max(LastOnWallLeftTime, LastOnWallRightTime);
			}

			#endregion
			//==================================================================================

			#region JUMP CHECKS

			// A low ceiling can cancel the jump before the feet leave the platform.
			if (IsJumping && RB.linearVelocity.y <= 0)
			{
				IsJumping = false;

				_isJumpFalling = true;
			}

			if (IsWallJumping && Time.time - _wallJumpStartTime > Data.wallJumpTime)
			{
				IsWallJumping = false;
			}

			if (LastOnGroundTime > 0 && !IsJumping && !IsWallJumping)
			{
				_isJumpCut = false;

				_isJumpFalling = false;
			}

			if (!IsDashing)
			{
				if (CanJump() && LastPressedJumpTime > 0)
				{
					IsJumping = true;
					IsWallJumping = false;
					_isJumpCut = false;
					_isJumpFalling = false;
					Jump();

					AnimHandler.startedJumping = true;
				}
				
				else if (CanWallJump() && LastPressedJumpTime > 0)
				{
					IsWallJumping = true;
					IsJumping = false;
					_isJumpCut = false;
					_isJumpFalling = false;

					_wallJumpStartTime = Time.time;
					_lastWallJumpDir = (LastOnWallRightTime > 0) ? -1 : 1;

					WallJump(_lastWallJumpDir);
				}
			}

			#endregion
			//==================================================================================

			#region DASH CHECKS

			if (CanDash() && LastPressedDashTime > 0)
			{
				// Briefly pause scaled game time before the dash. This also pauses other scaled-time systems.
				Sleep(Data.dashSleepTime);

				//If no direction pressed has been input, dash forward
				if (_moveInput != Vector2.zero)
					_lastDashDirection = _moveInput;
				else
					_lastDashDirection = IsFacingRight ? Vector2.right : Vector2.left;



				IsDashing = true;
				IsJumping = false;
				IsWallJumping = false;
				_isJumpCut = false;

				StartCoroutine(nameof(StartDash), _lastDashDirection);
			}

			#endregion
			//==================================================================================

			#region SLIDE CHECKS

			if (CanSlide() && ((LastOnWallLeftTime > 0 && _moveInput.x < 0) ||
			                   (LastOnWallRightTime > 0 && _moveInput.x > 0)))
				IsSliding = true;
			else
				IsSliding = false;

			#endregion
			//==================================================================================

			#region GRAVITY

			if (!_isDashAttacking)
			{
				//================================================ Higher gravity if player has released the jump input or is falling
				if (IsSliding)
				{
					SetGravityScale(0);
				}
				else if (RB.linearVelocity.y < 0 && _moveInput.y < 0)
				{
					//Much higher gravity if holding down
					SetGravityScale(Data.gravityScale * Data.fastFallGravityMult);
					//Caps maximum fall speed, so when falling over large distances to give player more control.
					RB.linearVelocity = new Vector2(RB.linearVelocity.x,
						Mathf.Max(RB.linearVelocity.y, -Data.maxFastFallSpeed));
				}
				else if (_isJumpCut)
				{
					//================================================ Higher gravity if jump button released
					SetGravityScale(Data.gravityScale * Data.jumpCutGravityMult);
					RB.linearVelocity = new Vector2(RB.linearVelocity.x,
						Mathf.Max(RB.linearVelocity.y, -Data.maxFallSpeed));
				}
				else if ((IsJumping || IsWallJumping || _isJumpFalling) &&
				         Mathf.Abs(RB.linearVelocity.y) < Data.jumpHangTimeThreshold)
				{
					SetGravityScale(Data.gravityScale * Data.jumpHangGravityMult);
				}
				else if (RB.linearVelocity.y < 0)
				{
					//================================================ Higher gravity if falling
					SetGravityScale(Data.gravityScale * Data.fallGravityMult);
					//Caps maximum fall speed again
					RB.linearVelocity = new Vector2(RB.linearVelocity.x,
						Mathf.Max(RB.linearVelocity.y, -Data.maxFallSpeed));
				}
				else
				{
					//Default gravity if standing on a platform or moving upwards
					SetGravityScale(Data.gravityScale);
				}
			}
			else
			{
				//No gravity when dashing
				SetGravityScale(0);
			}

			#endregion
			//==================================================================================
		}

		// Apply continuous forces at the physics update rate rather than once per rendered frame.
		// Jump impulses and the dash coroutine also change velocity; review both paths when tuning movement.
		private void FixedUpdate()
		{
			if (Time.time < _pushedUntil) return;
			if (!IsDashing)
			{
				if (IsWallJumping)
					Run(Data.wallJumpRunLerp);
				else
					Run(1);
			}
			else if (_isDashAttacking)
			{
				Run(Data.dashEndRunLerp);
			}
			
			if (IsSliding)
				Slide();
		}
		//==================================================================================

		#region INPUT CALLBACKS

		//Methods which handle input detected in Update()
		private void OnJumpInput()
		{
			LastPressedJumpTime = Data.jumpInputBufferTime;
		}

		private void OnJumpUpInput()
		{
			if (CanJumpCut() || CanWallJumpCut())
				_isJumpCut = true;
		}

		private void OnDashInput()
		{
			LastPressedDashTime = Data.dashInputBufferTime;
		}

		#endregion
		//==================================================================================

		#region GENERAL METHODS

		/// <summary>Sets the Rigidbody2D gravity multiplier. Movement states may replace it next frame.</summary>
		public void SetGravityScale(float scale)
		{
			RB.gravityScale = scale;
		}
		

		private void Sleep(float duration)
		{
			//Method used to remove the need to call StartCoroutine everywhere.
			//nameof() notation means there is no need to input a string directly.
			//Removes chance of spelling mistakes and will improve error messages if any
			StartCoroutine(nameof(PerformSleep), duration);
		}
		// This pauses all systems using scaled time, including other players.
		// Realtime waiting still advances during the pause. The existing behavior resumes at 1, not the previous time scale.
		// The pause menu and the results screen also stop time (see GameplayPause), so a dash hit-stop
		// must never start while they are active and must not restart time when it ends.
		private IEnumerator PerformSleep(float duration)
		{
			if (CookingGame.GameplayPause.IsFrozen) yield break;
			Time.timeScale = 0;
			yield return new WaitForSecondsRealtime(duration); //Must be Realtime since timeScale with be 0 
			Time.timeScale = CookingGame.GameplayPause.IsFrozen ? 0 : 1;
		}

		#endregion
		//==================================================================================
		//MOVEMENT METHODS

		#region RUN METHODS

		private void Run(float lerpAmount)
		{
			//Calculate the direction player is trying to move in and the desired velocity
			float targetSpeed = _moveInput.x * Data.runMaxSpeed;
			// Blend from current horizontal speed to the requested speed; smaller lerpAmount reduces control.
			targetSpeed = Mathf.Lerp(RB.linearVelocity.x, targetSpeed, lerpAmount);

			#region Calculate AccelRate

			float accelRate;

			// Use acceleration when movement is requested and deceleration when stopping.
			// Airborne movement uses the separate multipliers from PlayerData.
			if (LastOnGroundTime > 0)
				accelRate = (Mathf.Abs(targetSpeed) > 0.01f) ? Data.runAccelAmount : Data.runDecelAmount;
			else
				accelRate = (Mathf.Abs(targetSpeed) > 0.01f)
					? Data.runAccelAmount * Data.accelInAir
					: Data.runDecelAmount * Data.decelInAir;

			#endregion

			#region Add Bonus Jump Apex Acceleration

			// Apply separate horizontal acceleration and target-speed multipliers near the highest point of a jump.
			if ((IsJumping || IsWallJumping || _isJumpFalling) &&
			    Mathf.Abs(RB.linearVelocity.y) < Data.jumpHangTimeThreshold)
			{
				accelRate *= Data.jumpHangAccelerationMult;
				targetSpeed *= Data.jumpHangMaxSpeedMult;
			}

			#endregion

			#region Conserve Momentum

			// Preserve extra horizontal speed only while airborne and requesting movement in the same direction.
			if (Data.doConserveMomentum && Mathf.Abs(RB.linearVelocity.x) > Mathf.Abs(targetSpeed) &&
			    Mathf.Sign(RB.linearVelocity.x) == Mathf.Sign(targetSpeed) && Mathf.Abs(targetSpeed) > 0.01f &&
			    LastOnGroundTime < 0)
			{
				// Apply no horizontal acceleration here; gravity and collision still affect movement.
				accelRate = 0;
			}

			#endregion

			//Calculate difference between current velocity and desired velocity.
			float speedDif = targetSpeed - RB.linearVelocity.x;
			// Convert the difference in horizontal speed into a force. Rigidbody mass affects the resulting acceleration.

			float movement = speedDif * accelRate;

			//Convert this to a vector and apply to rigidbody.
			RB.AddForce(movement * Vector2.right, ForceMode2D.Force);

			/*
			 * For those curious here is what AddForce() will do
			 * RB.velocity = new Vector2(RB.velocity.x + (Time.fixedDeltaTime  * speedDif * accelRate) / RB.mass, RB.velocity.y);
			 * Time.fixedDeltaTime is by default in Unity 0.02 seconds equal to 50 FixedUpdate() calls per second
			*/
		}

		private void Turn()
		{
			// Flip the player root horizontally. Child wall-check points and visual children change sides with it.
			Vector3 scale = transform.localScale;
			scale.x *= -1;
			transform.localScale = scale;

			IsFacingRight = !IsFacingRight;
		}

		#endregion
		//==================================================================================

		#region JUMP METHODS

		private void Jump()
		{
			//Ensures Jump can't be called multiple times from one press
			LastPressedJumpTime = 0;
			LastOnGroundTime = 0;

			#region Perform Jump

			//Increase the force applied when falling
			float force = Data.jumpForce;
			if (RB.linearVelocity.y < 0)
				force -= RB.linearVelocity.y;

			RB.AddForce(Vector2.up * force, ForceMode2D.Impulse);
			MovementOccurred?.Invoke(MovementAction.Jump);

			#endregion
		}

		private void WallJump(int dir)
		{
			//Ensures Jump can't be called multiple times from one press
			LastPressedJumpTime = 0;
			LastOnGroundTime = 0;
			LastOnWallRightTime = 0;
			LastOnWallLeftTime = 0;

			#region Perform Wall Jump

			Vector2 force = new Vector2(Data.wallJumpForce.x, Data.wallJumpForce.y);
			force.x *= dir; //Apply force in opposite direction of wall's normal

			if (Mathf.Sign(RB.linearVelocity.x) != Mathf.Sign(force.x))
				force.x -= RB.linearVelocity.x;

			if (RB.linearVelocity.y <
			    0) //Checks whether player is falling, if so then subtract the velocity.y (counteracting force of gravity). This ensures the player always reaches our desired jump force or greater
				force.y -= RB.linearVelocity.y;

			// An impulse changes velocity immediately. Rigidbody2D mass still affects the size of that change.
			RB.AddForce(force, ForceMode2D.Impulse);
			MovementOccurred?.Invoke(MovementAction.WallJump);

			#endregion
		}

		#endregion
		//==================================================================================

		#region DASH METHODS
		
		// Phase 1 assigns Dash Speed each frame with gravity off.
		// Phase 2 assigns Dash End Speed once, restores gravity, and waits before clearing the dash state.
		private IEnumerator StartDash(Vector2 dir)
		{
			LastOnGroundTime = 0;
			LastPressedDashTime = 0;

			float startTime = Time.time;

			_dashesAmount--;
			_isDashAttacking = true;
			MovementOccurred?.Invoke(MovementAction.Dash);

			SetGravityScale(0);

			//Keep the player's velocity at the dash speed during the "attack" phase 
			while (Time.time - startTime <= Data.dashAttackTime)
			{
				RB.linearVelocity = dir.normalized * Data.dashSpeed;
				// Resume on the next rendered frame so the dash maintains its configured speed each frame.
				yield return null;
			}

			startTime = Time.time;

			_isDashAttacking = false;

			//Begins the last phase of the dash where some control is returned to the player. Still limit run acceleration (see Update() and Run())
			SetGravityScale(Data.gravityScale);
			RB.linearVelocity = Data.dashEndSpeed * dir.normalized;

			while (Time.time - startTime <= Data.dashEndTime)
			{
				yield return null;
			}
			IsDashing = false;
		}

		// Restore one charge after the configured delay, up to Dash Amount.
		// The existing amount argument is not used: every call restores exactly one charge.
		private IEnumerator RefillDash(int amount)
		{
			
			_dashBeingRefilled = true;
			yield return new WaitForSeconds(Data.dashRefillTime);
			_dashBeingRefilled = false;
			_dashesAmount = Mathf.Min(Data.dashAmount, _dashesAmount + 1);
		}
		
		/// <summary>Starts a delayed refill of one dash charge. Does not restore all charges immediately.</summary>
		public void PublicDashRefill() => StartCoroutine(RefillDash(1));

		#endregion
		//==================================================================================

		#region OTHER MOVEMENT METHODS

		private void Slide()
		{
			//Remove the remaining upwards Impulse to prevent upwards sliding
			if (RB.linearVelocity.y > 0)
			{
				RB.AddForce(-RB.linearVelocity.y * Vector2.up, ForceMode2D.Impulse);
			}

			
			float speedDif = Data.slideSpeed - RB.linearVelocity.y;
			float movement = speedDif * Data.slideAccel;
			
			//Limit the force applied so it can't be greater than the negative speedDifference relative to FixedUpdate() calls. 
			movement = Mathf.Clamp(movement, -Mathf.Abs(speedDif) * (1 / Time.fixedDeltaTime),
				Mathf.Abs(speedDif) * (1 / Time.fixedDeltaTime));

			RB.AddForce(movement * Vector2.up);
		}

		#endregion
		//==================================================================================


		#region CHECK METHODS

		/// <summary>Turns the player only when the requested horizontal direction changes.</summary>
		public void CheckDirectionToFace(bool isMovingRight)
		{
			if (isMovingRight != IsFacingRight)
				Turn();
		}

		private bool CanJump()
		{
			return LastOnGroundTime > 0 && !IsJumping;
		}

		private bool CanWallJump()
		{
			return LastPressedJumpTime > 0 && LastOnWallTime > 0 && LastOnGroundTime <= 0 && (!IsWallJumping ||
				(LastOnWallRightTime > 0 && _lastWallJumpDir == 1) ||
				(LastOnWallLeftTime > 0 && _lastWallJumpDir == -1));
		}

		private bool CanJumpCut()
		{
			return IsJumping && RB.linearVelocity.y > 0;
		}

		private bool CanWallJumpCut()
		{
			return IsWallJumping && RB.linearVelocity.y > 0;
		}

		private bool CanDash()
		{
			if (!IsDashing && _dashesAmount < Data.dashAmount && LastOnGroundTime > 0 && !_dashBeingRefilled)
			{
				StartCoroutine(nameof(RefillDash), 1);
			}

			return _dashesAmount > 0;
		}

		/// <summary>Checks movement eligibility for sliding. Update separately checks input toward the wall.</summary>
		public bool CanSlide()
		{
			if (LastOnWallTime > 0 && !IsJumping && !IsWallJumping && !IsDashing && LastOnGroundTime <= 0)
				return true;
			else
				return false;
		}

		#endregion
		//==================================================================================


		#region EDITOR METHODS

		private void OnDrawGizmosSelected()
		{
			Gizmos.color = Color.green;
			Gizmos.DrawWireCube(_groundCheckPoint.position, _groundCheckSize);
			Gizmos.color = Color.blue;
			Gizmos.DrawWireCube(_frontWallCheckPoint.position, _wallCheckSize);
			Gizmos.DrawWireCube(_backWallCheckPoint.position, _wallCheckSize);
		}

		#endregion
		//==================================================================================
	}

}
