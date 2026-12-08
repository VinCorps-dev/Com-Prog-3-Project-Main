using Godot;

public partial class Congrats : Control
{
	[Export(PropertyHint.File, "*.tscn")]
	public string LevelSelectScenePath { get; set; } = "res://Scenes/Menus/level_select.tscn";

	[Export] public Button MainMenuButton { get; set; }

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		GetTree().Paused = false;
		NavigationContext.ClearSavedState();

		MainMenuButton ??= FindChild("MainMenu", true, false) as Button
			?? FindChild("MainMenuButton", true, false) as Button
			?? FindChild("LevelSelectButton", true, false) as Button
			?? FindChild("Back", true, false) as Button;

		if (MainMenuButton != null)
		{
			MainMenuButton.ProcessMode = ProcessModeEnum.Always;
			MainMenuButton.Pressed += OnMainMenuPressed;
		}
	}

	private void OnMainMenuPressed()
	{
		GetTree().Paused = false;
		NavigationContext.ClearSavedState();

		if (!string.IsNullOrWhiteSpace(LevelSelectScenePath))
		{
			GetTree().ChangeSceneToFile(LevelSelectScenePath);
		}
	}
}
