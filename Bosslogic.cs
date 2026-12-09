using Godot;

public partial class Bosslogic : CharacterBody2D
{
	public enum State
	{
		Startup,
		Follow,
		Telegraph,
		Dash,
		Vanish,
		Reappear
	}

	[ExportGroup("References & Animations")]
	[Export] public NodePath PlayerPath { get; set; } = "../player";
	[Export] public NodePath AnimPath { get; set; } = "AnimatedSprite2D";
	[Export] public string IdleAnim { get; set; } = "idle";
	[Export] public string DashAnim { get; set; } = "dash";

	[ExportGroup("Sound Effects")]
	[Export] public NodePath DashSfxPath { get; set; } = "DashSfx";

	[ExportGroup("Startup & Alternating Edge Follow")]
	[Export] public float StartupDelay { get; set; } = 0.75f;
	[Export] public float FollowDuration { get; set; } = 2.0f;
	[Export] public float EdgeMargin { get; set; } = 72.0f;
	[Export] public float FollowXSpeed { get; set; } = 520.0f;
	[Export] public float FollowYSpeed { get; set; } = 260.0f;
	[Export] public bool StartOnLeftEdge { get; set; } = true;

	[ExportGroup("Telegraph, Sweep & Disappear/Glide-In")]
	[Export] public float TelegraphDuration { get; set; } = 0.5f;
	[Export] public float DashSpeed { get; set; } = 460.0f;
	[Export] public float DashOvershoot { get; set; } = 96.0f;
	[Export] public float VanishDuration { get; set; } = 0.65f;
	[Export] public float GlideEntryOffset { get; set; } = 64.0f;
	[Export] public float GlideInSpeed { get; set; } = 420.0f;
	[Export] public float HitRadius { get; set; } = 46.0f;

	private Node2D _player;
	private AnimatedSprite2D _anim;
	private Node _dashSfx;
	private DialogueBox _dialogue;
	private State _state = State.Startup;
	private float _timer = 0.0f;
	private float _sideSign = -1.0f;
	private float _dashSign = 1.0f;
	private Vector2 _startPos;

	public override void _Ready()
	{
		AddToGroup("BossEncounters");
		_startPos = GlobalPosition;
		_sideSign = StartOnLeftEdge ? -1.0f : 1.0f;
		_anim = GetNodeOrNull<AnimatedSprite2D>(AnimPath);
		_player = GetNodeOrNull<Node2D>(PlayerPath);
		_dashSfx = GetNodeOrNull(DashSfxPath);

		if (_anim != null)
		{
			_anim.AnimationFinished += OnAnimationFinished;
		}

		EnterState(State.Startup);
		CallDeferred(nameof(RestoreSavedBossStateIfReturning));
	}

	public void SaveStateToNavigation()
	{
		NavigationContext.SaveBossState(
			(int)_state,
			_timer,
			_sideSign,
			_dashSign,
			GlobalPosition,
			Visible);
		GD.Print($"[BOSS SAVED] State={_state}, Timer={_timer}, Pos={GlobalPosition}, Visible={Visible}");
	}

	private void RestoreSavedBossStateIfReturning()
	{
		if (!NavigationContext.HasSavedBossState)
		{
			GD.Print("[BOSS RESTORE] No saved boss state.");
			return;
		}

		State restoredState = (State)NavigationContext.SavedBossState;
		float restoredTimer = NavigationContext.SavedBossTimer;
		float restoredSideSign = NavigationContext.SavedBossSideSign;
		float restoredDashSign = NavigationContext.SavedBossDashSign;
		Vector2 restoredPos = NavigationContext.SavedBossPosition;
		bool restoredVisible = NavigationContext.SavedBossVisible;

		NavigationContext.ClearBossState();

		_sideSign = restoredSideSign;
		_dashSign = restoredDashSign;
		GlobalPosition = restoredPos;

		EnterState(restoredState, preserveTimer: true);
		_timer = restoredTimer;
		Visible = restoredVisible;

		if (restoredState == State.Dash)
			FaceDirection(_dashSign);
		else
			FaceDirection(-_sideSign);

		GD.Print($"[BOSS RESTORED] State={_state}, Timer={_timer}, Pos={GlobalPosition}, Visible={Visible}");
	}

	public override void _PhysicsProcess(double delta)
	{
		// FIX: stay frozen while a dialogue is open (even if the game gets unpaused by mistake)
		_dialogue ??= GetNodeOrNull<DialogueBox>("/root/Dialogue");
		if (_dialogue != null && _dialogue.IsOpen) return;

		float dt = (float)delta;
		_timer -= dt;

		if (_player == null)
		{
			_player = GetNodeOrNull<Node2D>(PlayerPath);
			if (_player == null) return;
		}

		if (_anim == null)
		{
			_anim = GetNodeOrNull<AnimatedSprite2D>(AnimPath);
			if (_anim != null)
			{
				_anim.AnimationFinished -= OnAnimationFinished;
				_anim.AnimationFinished += OnAnimationFinished;
			}
		}

		if (_dashSfx == null)
		{
			_dashSfx = GetNodeOrNull(DashSfxPath);
		}

		switch (_state)
		{
			case State.Startup:
			{
				if (_timer <= 0f)
				{
					BeginGlideIn(_sideSign);
				}
				break;
			}

			case State.Follow:
			{
				Vector2 bounds = GetScreenHorizontalBounds();
				float targetX = GetEdgePositionX(bounds, _sideSign);
				float targetY = _player.GlobalPosition.Y;

				Vector2 pos = GlobalPosition;
				pos.X = Mathf.MoveToward(pos.X, targetX, FollowXSpeed * dt);
				pos.Y = Mathf.MoveToward(pos.Y, targetY, FollowYSpeed * dt);
				GlobalPosition = pos;

				FaceDirection(-_sideSign);

				if (_timer <= 0f)
				{
					EnterState(State.Telegraph);
				}
				break;
			}

			case State.Telegraph:
			{
				_dashSign = -_sideSign;
				Vector2 pos = GlobalPosition;
				pos.Y = Mathf.MoveToward(pos.Y, _player.GlobalPosition.Y, FollowYSpeed * 0.4f * dt);
				GlobalPosition = pos;
				FaceDirection(_dashSign);

				if (_timer <= 0f)
				{
					EnterState(State.Dash);
				}
				break;
			}

			case State.Dash:
			{
				Vector2 bounds = GetScreenHorizontalBounds();
				float liveTargetX = _dashSign > 0f ? bounds.Y + DashOvershoot : bounds.X - DashOvershoot;

				Vector2 pos = GlobalPosition;
				pos.X = Mathf.MoveToward(pos.X, liveTargetX, DashSpeed * dt);
				GlobalPosition = pos;

				bool reachedEnd = _dashSign > 0f
					? pos.X >= liveTargetX - 2.0f
					: pos.X <= liveTargetX + 2.0f;

				if (reachedEnd)
				{
					EnterState(State.Vanish);
				}
				break;
			}

			case State.Vanish:
			{
				if (_timer <= 0f)
				{
					_sideSign = -_sideSign;
					BeginGlideIn(_sideSign);
				}
				break;
			}

			case State.Reappear:
			{
				Vector2 bounds = GetScreenHorizontalBounds();
				float targetX = GetEdgePositionX(bounds, _sideSign);
				float targetY = _player.GlobalPosition.Y;

				Vector2 pos = GlobalPosition;
				pos.X = Mathf.MoveToward(pos.X, targetX, GlideInSpeed * dt);
				pos.Y = Mathf.MoveToward(pos.Y, targetY, FollowYSpeed * dt);
				GlobalPosition = pos;
				FaceDirection(-_sideSign);

				if (Mathf.Abs(GlobalPosition.X - targetX) <= 3.0f)
				{
					GlobalPosition = new Vector2(targetX, targetY);
					EnterState(State.Follow);
				}
				break;
			}
		}

		if (Visible && (_state == State.Follow || _state == State.Telegraph || _state == State.Dash || _state == State.Reappear))
		{
			CheckPlayerHit();
		}
	}

	private void OnAnimationFinished()
	{
		if (_anim == null || _anim.SpriteFrames == null) return;

		if (_anim.Animation == DashAnim)
		{
			int frameCount = _anim.SpriteFrames.GetFrameCount(DashAnim);
			if (frameCount > 0)
			{
				_anim.Frame = frameCount - 1;
				_anim.Pause();
			}
		}
	}

	private void BeginGlideIn(float sideSign)
	{
		Vector2 bounds = GetScreenHorizontalBounds();
		float spawnX = sideSign < 0f
			? bounds.X - GlideEntryOffset
			: bounds.Y + GlideEntryOffset;

		GlobalPosition = new Vector2(spawnX, _player.GlobalPosition.Y);
		FaceDirection(-sideSign);
		EnterState(State.Reappear);
	}

	private float GetEdgePositionX(Vector2 bounds, float sideSign)
	{
		return sideSign < 0f ? bounds.X + EdgeMargin : bounds.Y - EdgeMargin;
	}

	private Vector2 GetScreenHorizontalBounds()
	{
		Camera2D cam = GetViewport().GetCamera2D();
		Vector2 visibleSize = GetViewport().GetVisibleRect().Size;

		float halfWidth;
		float centerX;

		if (cam != null)
		{
			float zoomX = Mathf.Max(0.01f, cam.Zoom.X);
			halfWidth = (visibleSize.X * 0.5f) / zoomX;
			centerX = cam.GetScreenCenterPosition().X;
		}
		else
		{
			halfWidth = visibleSize.X * 0.5f;
			centerX = _player != null ? _player.GlobalPosition.X : GlobalPosition.X;
		}

		return new Vector2(centerX - halfWidth, centerX + halfWidth);
	}

	private void EnterState(State next, bool preserveTimer = false)
	{
		_state = next;
		switch (next)
		{
			case State.Startup:
				if (!preserveTimer) _timer = StartupDelay;
				Visible = false;
				PlayAnim(IdleAnim, loop: true);
				break;

			case State.Follow:
				if (!preserveTimer) _timer = FollowDuration;
				Visible = true;
				PlayAnim(IdleAnim, loop: true);
				break;

			case State.Telegraph:
				if (!preserveTimer) _timer = TelegraphDuration;
				Visible = true;
				PlayAnim(IdleAnim, loop: true);
				break;

			case State.Dash:
				if (!preserveTimer) _dashSign = -_sideSign;
				Visible = true;
				PlayAnim(DashAnim, loop: false);
				if (!preserveTimer) _dashSfx?.Call("play");
				break;

			case State.Vanish:
				if (!preserveTimer) _timer = VanishDuration;
				Visible = false;
				break;

			case State.Reappear:
				Visible = true;
				PlayAnim(IdleAnim, loop: true);
				break;
		}
	}

	private void CheckPlayerHit()
	{
		if (_player is Player player && !player.IsDashing)
		{
			if (GlobalPosition.DistanceTo(player.GlobalPosition) <= HitRadius)
			{
				player.Die();
				ResetEncounter();
			}
		}
	}

	public void ResetEncounter()
	{
		NavigationContext.ClearBossState();
		GlobalPosition = _startPos;
		_sideSign = StartOnLeftEdge ? -1.0f : 1.0f;
		_dashSign = -_sideSign;
		EnterState(State.Startup);
	}

	private void PlayAnim(string animName, bool loop)
	{
		if (_anim == null || _anim.SpriteFrames == null) return;

		if (_anim.SpriteFrames.HasAnimation(animName))
		{
			SpriteFrames.LoopMode loopMode = loop
				? SpriteFrames.LoopMode.Linear
				: SpriteFrames.LoopMode.None;
			_anim.SpriteFrames.SetAnimationLoopMode(animName, loopMode);
			_anim.Frame = 0;
			_anim.Play(animName);
		}
	}

	private void FaceDirection(float x)
	{
		if (_anim != null && Mathf.Abs(x) > 0.05f)
		{
			_anim.FlipH = x < 0f;
		}
	}
}
