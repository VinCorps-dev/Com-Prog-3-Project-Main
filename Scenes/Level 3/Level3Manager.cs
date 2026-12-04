using System.Collections.Generic;
using Godot;

public partial class Level3Manager : Node
{
	[Export] public int TotalShardsRequired { get; set; } = 4;
	[Export] public string NextScenePath { get; set; } = "";

	private readonly HashSet<int> _collectedShards = new();
	private ShardHud _hud;
	private bool _levelCompleted = false;

	public override void _Ready()
	{
		AddToGroup("LevelManager");
		_hud = GetTree().GetFirstNodeInGroup("ShardHud") as ShardHud;
		_hud?.ResetAll();
	}

	public void CollectShard(int shardIndex)
	{
		GD.Print($"Shard {shardIndex} touched. Total unique: {_collectedShards.Count}");

		if (_levelCompleted)
			return;

		if (!_collectedShards.Add(shardIndex))
			return;

		_hud ??= GetTree().GetFirstNodeInGroup("ShardHud") as ShardHud;
		_hud?.LightUpShard(shardIndex);

		if (_collectedShards.Count >= TotalShardsRequired)
		{
			_levelCompleted = true;
			GD.Print("All shards collected! Exiting game...");
			GetTree().Quit();
		}
	}
}
