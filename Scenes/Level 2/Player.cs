using Godot;
using System;

public partial class Player : CharacterBody2D
{
	[ExportGroup("Movement Settings")]
	[Export] public float Speed { get; set; } = 300.0f;
	[Export] public float JumpVelocity { get; set; } = -420.0f;
	[Export] public float JumpSpeedHorizontal { get; set; } = 300.0f;

	// Celeste Acceleration/Friction
	[Export] public float Acceleration { get; set; } = 1500.0f;
	[Export] public float Friction { get; set; } = 1500.0f;

	// Celeste Jump Tuning (Peak Float, Falling Gravity)
	[Export] public float GravityUp { get; set; } = 980.0f;
	[Export] public float GravityDown { get; set; } = 1600.0f;
	[Export] public float JumpApexThreshold { get; set; } = 40.0f;
	[Export] public float JumpApexGravityMult { get; set; } = 0.5f;

	// Fall Death, Position Clamping & Dynamic Respawn
	[ExportGroup("Level Boundaries & Death")]
	[Export] public float FallDeathY { get; set; } = 1000.0f;
	[Export] public bool LockToBoundaries { get; set; } = true;
	[Export] public float MinX { get; set; } = 0f;
	[Export] public float MaxX { get; set; } = 8500f;

	// Camera limits (editable per level in the Inspector)
	[ExportGroup("Camera Limits")]
	[Export] public int CamLeft { get; set; } = 0;
	[Export] public int CamRight { get; set; } = 8500;
	[Export] public int CamTop { get; set; } = 0;
	[Export] public int CamBottom { get; set; } = 540;

	// Stores the active checkpoint location (defaults to starting position)
	public Vector2 RespawnPosition { get; set; }

	// ---------------- HEALTH SYSTEM ----------------
	[Signal] public delegate void HealthChangedEventHandler(int current, int max);

	[ExportGroup("Health")]
	[Export] public int MaxHealth { get; set; } = 5;
	[Export] public float InvincibleTime { get; set; } = 1.0f;
	public int Health { get; private set; } = 5;
	private bool _isDead = false;
	private float _invincibleTimer = 0.0f;
	private CanvasItem _sprite;
	// -----------------------------------------------

	// ---------------- SOUND EFFECTS ----------------
	[ExportGroup("Sound Effects")]
	[Export] public NodePath JumpSfxPath { get; set; } = "JumpSfx";
	[Export] public NodePath DashSfxPath { get; set; } = "DashSfx";
	[Export] public NodePath HitSfxPath { get; set; } = "HitSfx";
	private Node _jumpSfx;
	private Node _dashSfx;
	private Node _hitSfx;
	// -----------------------------------------------

	// Helper Timers for Game-Feel (Coyote & Buffering)
	[ExportGroup("Timers & Feels")]
	[Export] public float CoyoteTime { get; set; } = 0.1f;
	[Export] public float JumpBufferTime { get; set; } = 0.1f;

	private float _coyoteTimer = 0.0f;
	private float _jumpBufferTimer = 0.0f;

	// Jump & Dash configuration
	[ExportGroup("Dash Settings")]
	[Export] public int MaxJumps { get; set; } = 2;
	private int _jumpsRemaining;

	[Export] public float DashSpeed { get; set; } = 520.0f;
	[Export] public float DashDuration { get; set; } = 0.15f;
	[Export] public float DashEndSpeed { get; set; } = 350.0f;
	[Export] public float DashEndUpMultiplier { get; set; } = 0.75f;
	[Export] public float DashFreezeTime { get; set; } = 0.05f;
	[Export] public float DashCooldown { get; set; } = 0.2f;
	[Export] public float DashRefillDelay { get; set; } = 0.1f;

	private bool _canDash = true;
	private bool _isDashing = false;
	private float _dashTimer = 0.0f;
	private float _freezeTimer = 0.0f;
	private float _dashCooldownTimer = 0.0f;
	private float _dashRefillTimer = 0.0f;
	private Vector2 _dashDirection = Vector2.Zero;
	private float _lastFacingDirection = 1.0f;
	private Vector2 _preDashVelocity = Vector2.Zero;

	public bool IsDashing => _isDashing || _freezeTimer > 0;

	public override void _Ready()
	{
		// Set initial respawn point to wherever the player is placed in the scene
		RespawnPosition = GlobalPosition;

		// Start with full health and full jumps
		Health = MaxHealth;
		_jumpsRemaining = MaxJumps;

		// Sprite used for the blink effect
		_sprite = GetNodeOrNull<CanvasItem>("PlayerAnimation");

		// Sound effect players (works with both AudioStreamPlayer and AudioStreamPlayer2D)
		_jumpSfx = GetNodeOrNull(JumpSfxPath);
		_dashSfx = GetNodeOrNull(DashSfxPath);
		_hitSfx = GetNodeOrNull(HitSfxPath);

		// Runs after every node is ready, so nothing can overwrite it
		CallDeferred(nameof(SetupCamera));
		CallDeferred(nameof(RestoreSavedStateIfReturning));
	}

	private void RestoreSavedStateIfReturning()
	{
		bool hasSavedPos = NavigationContext.SavedPlayerPosition.HasValue;
		bool hasSavedHearts = NavigationContext.SavedHearts.HasValue;

		GD.Print($"[RESTORE CHECK] hasPos={hasSavedPos}, pos={NavigationContext.SavedPlayerPosition}, hasHearts={hasSavedHearts}, hearts={NavigationContext.SavedHearts}");

		if (!hasSavedPos && !hasSavedHearts)
			return;

		if (hasSavedPos)
		{
			Vector2 savedPos = NavigationContext.SavedPlayerPosition.Value;
			GlobalPosition = savedPos;
			RespawnPosition = savedPos;
			Velocity = Vector2.Zero;

			Camera2D cam = FindChild("Camera2D", true, false) as Camera2D ?? GetViewport().GetCamera2D();
			if (cam != null)
			{
				cam.GlobalPosition = savedPos;
				cam.ResetSmoothing();
			}
		}

		if (hasSavedHearts)
		{
			Health = Mathf.Clamp(NavigationContext.SavedHearts.Value, 1, MaxHealth);
			EmitSignal(SignalName.HealthChanged, Health, MaxHealth);
		}

		NavigationContext.ClearSavedState();
		GD.Print($"[RESTORED] GlobalPosition={GlobalPosition}, Health={Health}");
	}

	private void SetupCamera()
	{
		Camera2D cam = FindChild("Camera2D", true, false) as Camera2D ?? GetViewport().GetCamera2D();
		if (cam == null)
		{
			GD.Print("CAMERA NOT FOUND");
			return;
		}

		cam.LimitLeft = CamLeft;
		cam.LimitRight = CamRight;
		cam.LimitTop = CamTop;
		cam.LimitBottom = CamBottom;

		GD.Print("CAMERA LIMIT SET -> Right = ", cam.LimitRight);
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
		Vector2 velocity = Velocity;

		// Invincibility countdown + blink
		if (_invincibleTimer > 0)
		{
			_invincibleTimer -= dt;

			if (_sprite != null)
			{
				bool faded = ((int)(_invincibleTimer * 15)) % 2 == 0;
				_sprite.Modulate = new Color(1, 1, 1, faded ? 0.4f : 1.0f);

				if (_invincibleTimer <= 0) _sprite.Modulate = Colors.White;
			}
		}

		// FALL DEATH CHECK
		if (GlobalPosition.Y > FallDeathY)
		{
			Die();
			return;
		}

		// Tick timers
		if (_dashCooldownTimer > 0) _dashCooldownTimer -= dt;
		if (_dashRefillTimer > 0) _dashRefillTimer -= dt;
		if (_coyoteTimer > 0) _coyoteTimer -= dt;
		if (_jumpBufferTimer > 0) _jumpBufferTimer -= dt;

		// Freeze frames: player is paused, then dash starts
		if (_freezeTimer > 0)
		{
			_freezeTimer -= dt;
			if (_freezeTimer <= 0)
			{
				BeginDash();
				MoveAndSlide();
				ClampHorizontalPosition();
			}
			return;
		}

		// Input direction
		float direction = Input.GetAxis("left", "right");
		if (direction != 0)
		{
			_lastFacingDirection = Mathf.Sign(direction);
		}

		// Update Jump Buffer
		if (Input.IsActionJustPressed("jump"))
		{
			_jumpBufferTimer = JumpBufferTime;
		}

		// Ground Check & Coyote Time Refills
		if (IsOnFloor() && !_isDashing)
		{
			_jumpsRemaining = MaxJumps;
			_coyoteTimer = CoyoteTime;

			if (_dashRefillTimer <= 0)
			{
				_canDash = true;
			}
		}

		// Active Dash
		if (_isDashing)
		{
			_dashTimer -= dt;

			if (_dashTimer > 0)
			{
				MoveAndSlide();
				ClampHorizontalPosition();
				return;
			}

			_isDashing = false;
			velocity = _dashDirection * DashEndSpeed;

			if (velocity.Y < 0)
			{
				velocity.Y *= DashEndUpMultiplier;
			}
		}

		// Trigger Dash (sound plays immediately on button press)
		if (Input.IsActionJustPressed("dash") && _canDash && _dashCooldownTimer <= 0)
		{
			_canDash = false;
			_freezeTimer = DashFreezeTime;
			_dashCooldownTimer = DashCooldown;
			_dashRefillTimer = DashRefillDelay;
			_preDashVelocity = velocity;
			_dashSfx?.Call("play");
			return;
		}

		// Jump System
		bool isJumpingThisFrame = false;

		if (_jumpBufferTimer > 0)
		{
			bool usedCoyote = !IsOnFloor() && _coyoteTimer > 0;

			if (usedCoyote || _jumpsRemaining > 0)
			{
				velocity = new Vector2(direction * JumpSpeedHorizontal, JumpVelocity);

				if (IsOnFloor())
				{
					_jumpsRemaining = Math.Max(0, MaxJumps - 1);
				}
				else
				{
					_jumpsRemaining = Math.Max(0, _jumpsRemaining - 1);
				}

				_jumpBufferTimer = 0.0f;
				_coyoteTimer = 0.0f;
				isJumpingThisFrame = true;

				_jumpSfx?.Call("play");
			}
		}

		// Variable Jump Cut
		if (Input.IsActionJustReleased("jump") && velocity.Y < 0)
		{
			velocity.Y *= 0.4f;
		}

		// Gravity & Apex Float
		if (!IsOnFloor())
		{
			float currentGravity = velocity.Y < 0 ? GravityUp : GravityDown;

			if (Mathf.Abs(velocity.Y) < JumpApexThreshold)
			{
				currentGravity *= JumpApexGravityMult;
			}

			velocity.Y += currentGravity * dt;
		}

		// Acceleration & Friction
		if (!isJumpingThisFrame)
		{
			if (direction != 0)
			{
				velocity.X = Mathf.MoveToward(velocity.X, direction * Speed, Acceleration * dt);
			}
			else
			{
				velocity.X = Mathf.MoveToward(velocity.X, 0, Friction * dt);
			}
		}

		Velocity = velocity;
		MoveAndSlide();

		// Keep player physically inside the horizontal limits of the level
		ClampHorizontalPosition();
	}

	/// <summary>
	/// Removes one heart. Respawns at the checkpoint, or restarts the level when hearts run out.
	/// </summary>
	public void Die()
	{
		// Ignore extra hits while the level is already restarting
		if (_isDead) return;

		// Ignore repeat hits during the invincibility window
		if (_invincibleTimer > 0)
		{
			// Fell off the map while invincible: send back to checkpoint, no heart lost
			if (GlobalPosition.Y > FallDeathY)
			{
				GetTree().CallGroup("FallingPlatforms", "ResetPlatform");
				GetTree().CallGroup("BossEncounters", "ResetEncounter");
				Velocity = Vector2.Zero;
				GlobalPosition = RespawnPosition;
			}
			return;
		}

		_invincibleTimer = InvincibleTime;
		_hitSfx?.Call("play");

		// Lose one heart
		Health--;
		EmitSignal(SignalName.HealthChanged, Health, MaxHealth);
		GD.Print("HIT! Hearts left: ", Health);

		// Out of hearts: restart the level
		if (Health <= 0)
		{
			_isDead = true;
			SetPhysicsProcess(false);
			GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene);
			return;
		}

		// Still alive: respawn at the last checkpoint
		GD.Print("Respawning at checkpoint: ", RespawnPosition);
		GetTree().CallGroup("FallingPlatforms", "ResetPlatform");
		GetTree().CallGroup("BossEncounters", "ResetEncounter");
		Velocity = Vector2.Zero;
		_isDashing = false;
		_freezeTimer = 0.0f;
		_canDash = true;
		_jumpsRemaining = MaxJumps;

		GlobalPosition = RespawnPosition;
	}

	/// <summary>
	/// Restores up to <paramref name="amount"/> hearts without exceeding <see cref="MaxHealth"/>.
	/// </summary>
	public void Heal(int amount)
	{
		if (_isDead || amount <= 0 || Health >= MaxHealth)
			return;

		Health = Mathf.Min(Health + amount, MaxHealth);
		EmitSignal(SignalName.HealthChanged, Health, MaxHealth);
		GD.Print($"HEALED! Hearts now: {Health}/{MaxHealth}");
	}

	private void ClampHorizontalPosition()
	{
		if (!LockToBoundaries) return;

		Vector2 clampedPos = GlobalPosition;
		clampedPos.X = Mathf.Clamp(clampedPos.X, MinX, MaxX);
		GlobalPosition = clampedPos;
	}

	private void BeginDash()
	{
		float facing = (Mathf.IsFinite(_lastFacingDirection) && Mathf.Abs(_lastFacingDirection) > 0.001f)
			? Mathf.Sign(_lastFacingDirection)
			: 1.0f;
		_lastFacingDirection = facing;

		Vector2 fallback = new Vector2(facing, 0.0f);
		Vector2 dashInput = GetDashInput();

		if (dashInput == Vector2.Zero || !dashInput.IsFinite())
		{
			_dashDirection = fallback;
		}
		else
		{
			_dashDirection = SnapTo8Directions(dashInput, fallback);
		}

		if (!_dashDirection.IsFinite() || _dashDirection.LengthSquared() < 0.0001f)
		{
			_dashDirection = fallback;
		}

		_isDashing = true;
		_dashTimer = DashDuration;

		float activeDashSpeed = DashSpeed;
		if (Mathf.Abs(_dashDirection.Y) < 0.0001f &&
			Mathf.Abs(_preDashVelocity.X) > 0.001f &&
			Mathf.Sign(_preDashVelocity.X) == Mathf.Sign(_dashDirection.X))
		{
			activeDashSpeed = Mathf.Max(DashSpeed, Mathf.Abs(_preDashVelocity.X));
		}

		Velocity = _dashDirection * activeDashSpeed;
	}

	private Vector2 GetDashInput()
	{
		float x = Input.GetAxis("left", "right");
		float y = 0.0f;

		if (InputMap.HasAction("up") && Input.IsActionPressed("up")) y -= 1.0f;
		if (InputMap.HasAction("down") && Input.IsActionPressed("down")) y += 1.0f;

		Vector2 input = new Vector2(x, y);
		if (!input.IsFinite() || input.LengthSquared() < 0.04f)
			return Vector2.Zero;

		return input;
	}

	private static Vector2 SnapTo8Directions(Vector2 input, Vector2 fallback)
	{
		if (!input.IsFinite() || input.LengthSquared() < 0.0001f)
			return fallback;

		float angle = input.Angle();
		if (!Mathf.IsFinite(angle))
			return fallback;

		float step = Mathf.Pi / 4.0f;
		float snappedAngle = Mathf.Round(angle / step) * step;
		Vector2 dir = Vector2.FromAngle(snappedAngle);
		return dir.IsFinite() ? dir : fallback;
	}
}
