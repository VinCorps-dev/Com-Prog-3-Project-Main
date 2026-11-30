using Godot;
using System.Collections.Generic;

public partial class HeartsUi : CanvasLayer
{
	[ExportGroup("Heart Colors")]
	[Export] public Color FullColor { get; set; } = Colors.White;
	[Export] public Color EmptyColor { get; set; } = new Color(0.2f, 0.2f, 0.2f, 0.6f);

	private readonly List<CanvasItem> _hearts = new List<CanvasItem>();
	private Player _player;

	public override void _Ready()
	{
		Layer = 100;

		// Find the container by type, whatever it's named
		HBoxContainer container = null;
		foreach (Node child in GetChildren())
		{
			if (child is HBoxContainer box)
			{
				container = box;
				break;
			}
		}

		if (container == null)
		{
			GD.Print("HeartsUI: no HBoxContainer found under this node!");
			return;
		}

		foreach (Node child in container.GetChildren())
		{
			if (child is CanvasItem heart)
			{
				_hearts.Add(heart);
			}
		}

		// Wait a frame so the Player has set its health first
		CallDeferred(nameof(ConnectToPlayer));
	}

	private void ConnectToPlayer()
	{
		_player = GetParent() as Player;

		if (_player == null)
		{
			GD.Print("HeartsUI: must be a child of the Player node!");
			return;
		}

		_player.HealthChanged += UpdateHearts;
		UpdateHearts(_player.Health, _player.MaxHealth);
		GD.Print("HeartsUI: found ", _hearts.Count, " hearts");
	}

	private void UpdateHearts(int current, int max)
	{
		for (int i = 0; i < _hearts.Count; i++)
		{
			_hearts[i].Modulate = i < current ? FullColor : EmptyColor;
		}
	}
}
