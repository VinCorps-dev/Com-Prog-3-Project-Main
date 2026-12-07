using Godot;

public static class NavigationContext
{
	public static string PreviousScenePath { get; set; } = "";
	public static bool CameFromLevel { get; set; } = false;
	public static Vector2? SavedPlayerPosition { get; set; } = null;
	public static int? SavedHearts { get; set; } = null;

	public static bool HasSavedBossState { get; set; } = false;
	public static int SavedBossState { get; set; } = 0;
	public static float SavedBossTimer { get; set; } = 0.0f;
	public static float SavedBossSideSign { get; set; } = -1.0f;
	public static float SavedBossDashSign { get; set; } = 1.0f;
	public static Vector2 SavedBossPosition { get; set; } = Vector2.Zero;
	public static bool SavedBossVisible { get; set; } = false;

	public static bool HasSavedShards { get; set; } = false;
	public static int[] SavedShardIndices { get; set; } = System.Array.Empty<int>();
	public static bool[] SavedShardProgressArray { get; set; } = System.Array.Empty<bool>();

	public static void GoToSettings(SceneTree tree, string currentScenePath, bool fromLevel)
	{
		if (tree == null) return;

		if (string.IsNullOrWhiteSpace(currentScenePath))
			currentScenePath = tree.CurrentScene?.SceneFilePath ?? "";

		PreviousScenePath = currentScenePath;
		CameFromLevel = fromLevel;
		tree.Paused = false;
	}

	public static void SaveLevelState(Vector2 playerPosition, int? hearts = null)
	{
		SavedPlayerPosition = playerPosition;
		SavedHearts = hearts;
	}

	public static void SaveBossState(
		int state,
		float timer,
		float sideSign,
		float dashSign,
		Vector2 position,
		bool visible)
	{
		HasSavedBossState = true;
		SavedBossState = state;
		SavedBossTimer = timer;
		SavedBossSideSign = sideSign;
		SavedBossDashSign = dashSign;
		SavedBossPosition = position;
		SavedBossVisible = visible;
	}

	public static void SaveShardsState(int[] collectedIndices, bool[] shardProgressArray)
	{
		HasSavedShards = true;
		SavedShardIndices = collectedIndices ?? System.Array.Empty<int>();
		SavedShardProgressArray = shardProgressArray ?? System.Array.Empty<bool>();
	}

	public static void ClearSavedState()
	{
		SavedPlayerPosition = null;
		SavedHearts = null;
		ClearBossState();
		ClearShardsState();
	}

	public static void ClearBossState()
	{
		HasSavedBossState = false;
		SavedBossState = 0;
		SavedBossTimer = 0.0f;
		SavedBossSideSign = -1.0f;
		SavedBossDashSign = 1.0f;
		SavedBossPosition = Vector2.Zero;
		SavedBossVisible = false;
	}

	public static void ClearShardsState()
	{
		HasSavedShards = false;
		SavedShardIndices = System.Array.Empty<int>();
		SavedShardProgressArray = System.Array.Empty<bool>();
	}

	public static string ResolveBackFromSettings(string titleMenuScenePath)
	{
		if (!string.IsNullOrWhiteSpace(PreviousScenePath))
			return PreviousScenePath;

		return titleMenuScenePath;
	}
}
