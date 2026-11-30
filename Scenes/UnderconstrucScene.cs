using Godot;

public partial class UnderconstrucScene : Control
{
	public override void _Ready()
	{
		GetNode<Button>("Back").Pressed += OnBackPressed;
	}

	private void OnBackPressed()
	{
		GetTree().ChangeSceneToFile("res://Scenes/Main Menu Controller.tscn");
	}
}
