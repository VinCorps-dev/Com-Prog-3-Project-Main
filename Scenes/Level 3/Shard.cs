using Godot;

[Tool]
public partial class Shard : Area2D
{
	private Texture2D _shardTexture;

	[Export] public int ShardIndex { get; set; } = 1;

	[Export]
	public Texture2D ShardTexture
	{
		get => _shardTexture;
		set
		{
			_shardTexture = value;
			ApplyTexture();
		}
	}

	private bool _collected = false;
	private CollisionShape2D _shape;
	private Sprite2D _sprite;

	public override void _Ready()
	{
		_shape = GetNodeOrNull<CollisionShape2D>("CollisionShape2D");
		_sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		ApplyTexture();

		if (Engine.IsEditorHint())
			return;

		AddToGroup("Shards");
		BodyEntered += OnBodyEntered;
	}

	private void ApplyTexture()
	{
		_sprite ??= GetNodeOrNull<Sprite2D>("Sprite2D");
		if (_sprite != null && _shardTexture != null)
		{
			_sprite.Texture = _shardTexture;
		}
	}

	private void OnBodyEntered(Node2D body)
	{
		if (_collected || Engine.IsEditorHint())
			return;

		if (body is Player)
		{
			_collected = true;
			Visible = false;
			SetDeferred(PropertyName.Monitoring, false);

			if (_shape != null)
			{
				_shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
			}

			Node levelManager = GetTree().GetFirstNodeInGroup("LevelManager");
			levelManager?.Call("CollectShard", ShardIndex);
		}
	}
}
