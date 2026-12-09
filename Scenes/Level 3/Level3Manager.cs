using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public partial class Level3Manager : Node
{
	[ExportGroup("Fragments")]
	[Export] public int TotalShardsRequired { get; set; } = 4;

	// The ShardIndex of your first shard (1 if your shards are numbered 1 to 4, 0 if 0 to 3)
	[Export] public int FirstShardIndex { get; set; } = 1;

	[Export(PropertyHint.File, "*.tscn")]
	public string CongratsScenePath { get; set; } = "res://Scenes/Menus/Congrats.tscn";

	// Optional fallback scene once all fragments are collected (only used if CongratsScenePath is empty)
	[Export] public bool ChangeSceneWhenAllCollected { get; set; } = false;
	[Export] public string NextScenePath { get; set; } = "";

	[ExportGroup("Boss Intro Dialogue")]
	[Export] public DialogueSpeaker BossSpeaker { get; set; }
	[Export] public string BossDisplayName { get; set; } = "";
	[Export] public Texture2D BossBoxTexture { get; set; }
	[Export] public string[] IntroLines { get; set; } = { };
	[Export] public float IntroDelay { get; set; } = 0.5f;

	// True = skips intro on retry; False = plays every time Level 3 loads
	[Export] public bool SkipIntroOnRetry { get; set; } = true;

	[ExportGroup("Final Dialogue")]
	// Lines shown after the 4th fragment, spoken by the boss (BossSpeaker).
	// Start Echo's lines with "me: " (same as your NPC Lines). Alpha's lines need no prefix.
	// You can edit these in the Inspector like IntroLines.
	[Export] public string[] FinalLines { get; set; } =
	{
		"me: Alpha, it's over. The fragments are all mine.",
		"You... came back. After so long.",
		"me: Spectros told me everything. I'm sorry I left you.",
		"You didn't leave. You sealed yourself away to save System. I only wished you had remembered sooner.",
		"me: I remember now. I'm Echo, the Lost Knowledge of System.",
		"Then finish it. Restore the Core and let this end.",
		"me: What happens to you?",
		"The corruption ends, and so do I. But I'll be free.",
		"me: Thank you, Alpha, for waiting.",
		"me: Zeron, Nyra, Spectros... thank you for never giving up on me. Rest now. It's finished.",
	};

	private static bool _introPlayed = false;

	private readonly HashSet<int> _collectedShards = new();
	private ShardHud _hud;
	private bool _allCollected = false;
	private bool _finalPlaying = false;

	public override void _EnterTree()
	{
		if (!NavigationContext.HasSavedShards)
		{
			ShardProgress.Reset();
		}
	}

	public override void _Ready()
	{
		AddToGroup("LevelManager");
		_hud = GetTree().GetFirstNodeInGroup("ShardHud") as ShardHud;
		_hud?.ResetAll();

		if (NavigationContext.HasSavedShards)
		{
			RestoreSavedShards();
			CallDeferred(nameof(ClearSavedShardsAfterSpawnCheck));
		}

		PlayIntro();
	}

	public bool IsShardAlreadyCollected(int shardIndex)
	{
		if (_collectedShards.Contains(shardIndex))
			return true;

		if (NavigationContext.HasSavedShards && NavigationContext.SavedShardIndices != null)
		{
			return NavigationContext.SavedShardIndices.Contains(shardIndex);
		}

		return false;
	}

	public void SaveShardsToNavigation()
	{
		NavigationContext.SaveShardsState(
			_collectedShards.ToArray(),
			ShardProgress.ExportArray());
	}

	private void RestoreSavedShards()
	{
		_collectedShards.Clear();
		foreach (int idx in NavigationContext.SavedShardIndices)
		{
			_collectedShards.Add(idx);
			_hud?.LightUpShard(idx);
		}

		ShardProgress.ImportArray(NavigationContext.SavedShardProgressArray);
		_allCollected = _collectedShards.Count >= TotalShardsRequired;

		if (_allCollected)
		{
			CallDeferred(nameof(PlayFinalThenComplete));
		}
	}

	private void ClearSavedShardsAfterSpawnCheck()
	{
		NavigationContext.ClearShardsState();
	}

	// Called by Shard.cs when the player touches a fragment
	public void CollectShard(int shardIndex)
	{
		GD.Print($"Shard {shardIndex} touched. Total unique: {_collectedShards.Count}");

		if (!_collectedShards.Add(shardIndex))
			return;

		_hud ??= GetTree().GetFirstNodeInGroup("ShardHud") as ShardHud;
		_hud?.LightUpShard(shardIndex);

		// Weakens the boss as Core Fragments are collected during the chase
		ShardProgress.Collect(shardIndex - FirstShardIndex);

		if (!_allCollected && _collectedShards.Count >= TotalShardsRequired)
		{
			_allCollected = true;
			GD.Print("All 4 fragments collected! Playing final dialogue...");
			PlayFinalThenComplete();
		}
	}

	// Plays the final dialogue, waits for it to close, then completes the level
	private async void PlayFinalThenComplete()
	{
		if (_finalPlaying) return;
		_finalPlaying = true;

		DialogueBox dialogue = GetNodeOrNull<DialogueBox>("/root/Dialogue");
		if (dialogue == null)
		{
			GD.PushError("Level3Manager: autoload 'Dialogue' not found. Skipping final dialogue.");
			TriggerLevelComplete();
			return;
		}

		ApplyBossStyle();

		// If another dialogue (like the intro) is still open, let it finish first
		await WaitForDialogueClose(dialogue);

		if (FinalLines != null && FinalLines.Length > 0)
		{
			if (!IsInsideTree()) return;

			dialogue.Say(BossSpeaker, FinalLines);

			// Wait one frame so IsOpen is updated, then wait until the player closes it
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			await WaitForDialogueClose(dialogue);
		}

		if (!IsInsideTree()) return;
		TriggerLevelComplete();
	}

	private async System.Threading.Tasks.Task WaitForDialogueClose(DialogueBox dialogue)
	{
		while (IsInsideTree() && dialogue.IsOpen)
		{
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		}
	}

	private void ApplyBossStyle()
	{
		if (BossSpeaker == null) return;

		if (!string.IsNullOrWhiteSpace(BossDisplayName))
			BossSpeaker.Set("DisplayName", BossDisplayName);

		if (BossBoxTexture != null)
			BossSpeaker.Set("BoxTexture", BossBoxTexture);
	}

	private void TriggerLevelComplete()
	{
		if (!string.IsNullOrWhiteSpace(CongratsScenePath))
		{
			GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, CongratsScenePath);
			return;
		}

		if (ChangeSceneWhenAllCollected && !string.IsNullOrEmpty(NextScenePath))
		{
			GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, NextScenePath);
		}
	}

	private async void PlayIntro()
	{
		if (NavigationContext.HasSavedBossState) return;
		if (IntroLines == null || IntroLines.Length == 0) return;
		if (SkipIntroOnRetry && _introPlayed) return;

		await ToSignal(GetTree().CreateTimer(IntroDelay), SceneTreeTimer.SignalName.Timeout);

		if (!IsInsideTree()) return;
		if (SkipIntroOnRetry && _introPlayed) return;

		DialogueBox dialogue = GetNodeOrNull<DialogueBox>("/root/Dialogue");
		if (dialogue == null)
		{
			GD.PushError("Level3Manager: autoload 'Dialogue' not found.");
			return;
		}

		if (dialogue.IsOpen) return;

		ApplyBossStyle();

		_introPlayed = true;
		dialogue.Say(BossSpeaker, IntroLines);
	}
}

public static class ShardProgress
{
	public const int Total = 4;
	private static readonly bool[] _collected = new bool[Total];

	public static event Action<int> ShardCollected;
	public static event Action AllCollected;

	public static int Count
	{
		get
		{
			int n = 0;
			foreach (bool c in _collected) if (c) n++;
			return n;
		}
	}

	public static bool IsCollected(int id) => id >= 0 && id < Total && _collected[id];

	public static void Collect(int id)
	{
		if (id < 0 || id >= Total || _collected[id]) return;
		_collected[id] = true;
		ShardCollected?.Invoke(id);
		if (Count >= Total) AllCollected?.Invoke();
	}

	public static void Reset() => Array.Clear(_collected, 0, Total);

	public static bool[] ExportArray()
	{
		bool[] copy = new bool[Total];
		Array.Copy(_collected, copy, Total);
		return copy;
	}

	public static void ImportArray(bool[] source)
	{
		Reset();
		if (source == null) return;
		int len = Math.Min(Total, source.Length);
		Array.Copy(source, _collected, len);
	}
}
