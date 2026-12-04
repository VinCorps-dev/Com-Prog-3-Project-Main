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
	private State _state = State.Startup;
	private float _timer = 0.0f;
	private float _sideSign = -1.0f; // -1 = left edge (dashes right), +1 = right edge (dashes left)
	private float _dashSign = 1.0f;
	private Vector2 _startPos;

	public override void _Ready()
	{
		AddToGroup("BossEncounters");
		_startPos = GlobalPosition;
		_sideSign = StartOnLeftEdge ? -1.0f : 1.0f;
		_anim = GetNodeOrNull<AnimatedSprite2D>(AnimPath);
		_player = GetNodeOrNull<Node2D>(PlayerPath);

		if (_anim != null)
		{
			_anim.AnimationFinished += OnAnimationFinished;
		}

		EnterState(State.Startup);
	}

	public override void _PhysicsProcess(double delta)
	{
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

	private void EnterState(State next)
	{
		_state = next;
		switch (next)
		{
			case State.Startup:
				_timer = StartupDelay;
				Visible = false;
				PlayAnim(IdleAnim, loop: true);
				break;

			case State.Follow:
				_timer = FollowDuration;
				Visible = true;
				PlayAnim(IdleAnim, loop: true);
				break;

			case State.Telegraph:
				_timer = TelegraphDuration;
				Visible = true;
				PlayAnim(IdleAnim, loop: true);
				break;

			case State.Dash:
				_dashSign = -_sideSign;
				Visible = true;
				PlayAnim(DashAnim, loop: false);
				break;

			case State.Vanish:
				_timer = VanishDuration;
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
