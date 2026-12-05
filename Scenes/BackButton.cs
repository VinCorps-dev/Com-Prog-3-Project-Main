using Godot;

public partial class BackButton : TextureButton
{
	[Signal]
	public delegate void BackPressedEventHandler();

	private Color _baseColor;

	public override void _Ready()
	{
		_baseColor = SelfModulate;
		MouseEntered += () => SelfModulate = Colors.White;
		MouseExited += () => SelfModulate = _baseColor;
		Pressed += () =>
		{
			if (!Disabled)
				EmitSignal(SignalName.BackPressed);
		};
	}
}
