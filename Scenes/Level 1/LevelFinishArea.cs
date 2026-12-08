using Godot;

public partial class LevelFinishArea : Area2D
{
	[Export(PropertyHint.File, "*.tscn")]
	public string CongratsScenePath { get; set; } = "res://Scenes/Menus/congrats.tscn";

	// Set to 2 in level_1.tscn, and 3 in level_2.tscn
	[Export] public int UnlockNextLevelNumber { get; set; } = 2;

	private bool _triggered = false;

	public override void _Ready()
	{
		BodyEntered += OnBodyEntered;
	}

	private void OnBodyEntered(Node2D body)
	{
		if (_triggered)
			return;

		if (body is not Player)
			return;

		_triggered = true;
		LevelSelect.UnlockLevel(UnlockNextLevelNumber);

		if (!string.IsNullOrWhiteSpace(CongratsScenePath))
		{
			GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, CongratsScenePath);
		}
	}
}
