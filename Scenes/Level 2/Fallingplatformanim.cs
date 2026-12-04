using Godot;

public partial class Fallingplatformanim : RigidBody2D
{
	private enum Phase
	{
		Idle,
		CountingToFall,
		WaitingToGlideBack,
		GlidingBack
	}

	[ExportGroup("Falling & Respawn Settings")]
	[Export] public float FallDelay { get; set; } = 0.2f;
	[Export] public float RespawnDelay { get; set; } = 2.0f;
	[Export] public float GlideBackSpeed { get; set; } = 450.0f;

	private Phase _phase = Phase.Idle;
	private float _timer = 0.0f;

	private Area2D _detectorArea;
	private CollisionShape2D _collisionShape;
	private Transform2D _startTransform;

	public override void _Ready()
	{
		_startTransform = GlobalTransform;
		AddToGroup("FallingPlatforms");

		Freeze = true;
		FreezeMode = FreezeModeEnum.Static;
		Sleeping = true;

		_collisionShape = GetNodeOrNull<CollisionShape2D>("CollisionShape2D");
		if (_collisionShape == null)
		{
			foreach (Node child in GetChildren())
			{
				if (child is CollisionShape2D shape)
				{
					_collisionShape = shape;
					break;
				}
			}
		}

		_detectorArea = GetNode<Area2D>("DetectorArea");
		_detectorArea.BodyEntered += OnBodyEntered;
	}

	private void OnBodyEntered(Node2D body)
	{
		if (body == this || body is RigidBody2D) return;

		if (_phase == Phase.Idle && (body is CharacterBody2D || body.Name == "Player"))
		{
			_phase = Phase.CountingToFall;
			_timer = FallDelay;
			GD.Print("Platform triggered -> falling in ", _timer, "s");
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;

		switch (_phase)
		{
			case Phase.Idle:
				break;

			case Phase.CountingToFall:
				_timer -= dt;
				if (_timer <= 0f)
				{
					Sleeping = false;
					Freeze = false;
					_phase = Phase.WaitingToGlideBack;
					_timer = RespawnDelay;
					GD.Print("Platform fell -> waiting ", _timer, "s to glide back");
				}
				break;

			case Phase.WaitingToGlideBack:
				_timer -= dt;
				if (_timer <= 0f)
				{
					Freeze = true;
					FreezeMode = FreezeModeEnum.Static;
					Sleeping = true;
					LinearVelocity = Vector2.Zero;
					AngularVelocity = 0f;
					SetCollisionDisabled(true);
					Modulate = new Color(1, 1, 1, 0.55f);
					_phase = Phase.GlidingBack;
					GD.Print("Platform gliding back to start position");
				}
				break;

			case Phase.GlidingBack:
				Vector2 targetPos = _startTransform.Origin;
				GlobalPosition = GlobalPosition.MoveToward(targetPos, GlideBackSpeed * dt);
				Rotation = Mathf.MoveToward(Rotation, _startTransform.Rotation, 10.0f * dt);

				if (GlobalPosition.DistanceTo(targetPos) <= 2.0f)
				{
					GlobalTransform = _startTransform;
					LinearVelocity = Vector2.Zero;
					AngularVelocity = 0f;
					Sleeping = true;
					Modulate = Colors.White;
					SetCollisionDisabled(false);
					_phase = Phase.Idle;
					GD.Print("Platform respawned and ready");
				}
				break;
		}
	}

	public void ResetPlatform()
	{
		CallDeferred(nameof(DoReset));
	}

	private void DoReset()
	{
		Freeze = true;
		FreezeMode = FreezeModeEnum.Static;
		Sleeping = true;

		LinearVelocity = Vector2.Zero;
		AngularVelocity = 0f;

		GlobalTransform = _startTransform;
		Modulate = Colors.White;
		SetCollisionDisabled(false);

		_phase = Phase.Idle;
		_timer = 0.0f;
		SetPhysicsProcess(true);
	}

	private void SetCollisionDisabled(bool disabled)
	{
		if (_collisionShape != null)
		{
			_collisionShape.SetDeferred(CollisionShape2D.PropertyName.Disabled, disabled);
		}
	}
}
