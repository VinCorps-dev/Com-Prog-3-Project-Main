using Godot;

public partial class MainMenuController : Control
{
	[Export] public float SinkOffsetY { get; set; } = 4.0f;
	[Export] public float SinkScaleFactor { get; set; } = 0.97f;
	[Export] public float PressDuration { get; set; } = 0.06f;
	[Export] public float ReleaseDuration { get; set; } = 0.08f;

	public override void _Ready()
	{
		var startBtn = GetNodeOrNull<Button>("Start");
		var settingsBtn = GetNodeOrNull<Button>("Settings");
		var quitBtn = GetNodeOrNull<Button>("Quit");

		if (startBtn != null)
		{
			startBtn.Pressed += OnStartPressed;
			HookSinkAnimation(startBtn, startBtn.GetNodeOrNull<Sprite2D>("Sprite2D"));
		}

		if (settingsBtn != null)
		{
			settingsBtn.Pressed += OnSettingPressed;
			HookSinkAnimation(settingsBtn, settingsBtn.GetNodeOrNull<Sprite2D>("Sprite2D"));
		}

		if (quitBtn != null)
		{
			quitBtn.Pressed += OnQuitPressed;
			HookSinkAnimation(quitBtn, quitBtn.GetNodeOrNull<Sprite2D>("Sprite2D"));
		}
	}

	private void HookSinkAnimation(Button button, Sprite2D sprite)
	{
		if (sprite == null) return;

		Vector2 restPos = sprite.Position;
		Vector2 pressedPos = restPos + new Vector2(0.0f, SinkOffsetY);
		Vector2 restScale = sprite.Scale;
		Vector2 pressedScale = restScale * SinkScaleFactor;

		button.ButtonDown += () =>
		{
			Tween tween = CreateTween().SetParallel(true);
			tween.TweenProperty(sprite, "position", pressedPos, PressDuration)
				.SetTrans(Tween.TransitionType.Quad)
				.SetEase(Tween.EaseType.Out);
			tween.TweenProperty(sprite, "scale", pressedScale, PressDuration)
				.SetTrans(Tween.TransitionType.Quad)
				.SetEase(Tween.EaseType.Out);
		};

		void ResetVisual()
		{
			Tween tween = CreateTween().SetParallel(true);
			tween.TweenProperty(sprite, "position", restPos, ReleaseDuration)
				.SetTrans(Tween.TransitionType.Quad)
				.SetEase(Tween.EaseType.Out);
			tween.TweenProperty(sprite, "scale", restScale, ReleaseDuration)
				.SetTrans(Tween.TransitionType.Quad)
				.SetEase(Tween.EaseType.Out);
		}

		button.ButtonUp += ResetVisual;
		button.MouseExited += ResetVisual;
	}

	private void OnStartPressed()
	{
		GetTree().ChangeSceneToFile("res://Scenes/Level 2/level_2.tscn");
	}

	private void OnSettingPressed()
	{
		GetTree().ChangeSceneToFile("res://Scenes/Menus/Settings.tscn");
	}

	private void OnQuitPressed()
	{
		GetTree().Quit();
	}
}
