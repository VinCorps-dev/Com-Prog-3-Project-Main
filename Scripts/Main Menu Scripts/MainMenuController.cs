using Godot;

public partial class MainMenuController : Control
{
	public override void _Ready()
	{
		// Gamit ang eksaktong pangalan ng nodes mo sa Scene Tree
		GetNode<Button>("Start").Pressed += OnStartPressed;
		GetNode<Button>("Settings").Pressed += OnSettingPressed;
		GetNode<Button>("Quit").Pressed += OnQuitPressed;
	}

	private void OnStartPressed()
	{
		GetTree().ChangeSceneToFile("res://Scenes/Level 2/level_2.tscn");
	}

	private void OnSettingPressed()
	{
		GetTree().ChangeSceneToFile("res://Scenes/underconstruc_scene.tscn");
	}

	private void OnQuitPressed()
	{
		GetTree().Quit();
	}
}
