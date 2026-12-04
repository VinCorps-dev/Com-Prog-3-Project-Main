using System.Collections.Generic;
using Godot;

public partial class ShardHud : CanvasLayer
{
	[Export] public Color UncollectedTint { get; set; } = new Color(0.25f, 0.25f, 0.25f, 0.55f);
	[Export] public Color CollectedTint { get; set; } = Colors.White;

	private readonly List<TextureRect> _icons = new();

	public override void _Ready()
	{
		AddToGroup("ShardHud");

		HBoxContainer container = GetNodeOrNull<HBoxContainer>("HBoxContainer");
		if (container != null)
		{
			foreach (Node child in container.GetChildren())
			{
				if (child is TextureRect icon)
				{
					_icons.Add(icon);
				}
			}
		}

		ResetAll();
	}

	public void LightUpShard(int shardIndex)
	{
		int idx = shardIndex - 1;
		if (idx >= 0 && idx < _icons.Count)
		{
			_icons[idx].Modulate = CollectedTint;
		}
	}

	public void ResetAll()
	{
		foreach (TextureRect icon in _icons)
		{
			icon.Modulate = UncollectedTint;
		}
	}
}
