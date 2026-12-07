using Godot;

public partial class UnderconstrucScene : Control
{
	[Export(PropertyHint.File, "*.tscn")]
	public string TitleMenuScenePath { get; set; } = "res://Scenes/Menus/Main Menu Controller.tscn";

	[ExportGroup("Button Animation")]
	[Export] public float SinkOffsetY { get; set; } = 4.0f;
	[Export] public float SinkScaleFactor { get; set; } = 0.97f;
	[Export] public float PressDuration { get; set; } = 0.06f;
	[Export] public float ReleaseDuration { get; set; } = 0.08f;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;

		var backBtn = GetNodeOrNull<Button>("Back") ?? FindChild("Back", true, false) as Button;
		if (backBtn != null)
		{
			backBtn.ProcessMode = ProcessModeEnum.Always;
			backBtn.Pressed += OnBackPressed;
			HookSinkAnimation(backBtn, backBtn.GetNodeOrNull<Sprite2D>("Sprite2D"));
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
			if (!IsInstanceValid(sprite)) return;

			Tween tween = CreateTween().SetParallel(true);
			tween.SetPauseMode(Tween.TweenPauseMode.Process);
			tween.TweenProperty(sprite, "position", pressedPos, PressDuration)
				.SetTrans(Tween.TransitionType.Quad)
				.SetEase(Tween.EaseType.Out);
			tween.TweenProperty(sprite, "scale", pressedScale, PressDuration)
				.SetTrans(Tween.TransitionType.Quad)
				.SetEase(Tween.EaseType.Out);
		};

		void ResetVisual()
		{
			if (!IsInstanceValid(sprite)) return;

			Tween tween = CreateTween().SetParallel(true);
			tween.SetPauseMode(Tween.TweenPauseMode.Process);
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

	private void OnBackPressed()
	{
		GetTree().Paused = false;
		string targetScene = NavigationContext.ResolveBackFromSettings(TitleMenuScenePath);
		if (!string.IsNullOrWhiteSpace(targetScene))
			GetTree().ChangeSceneToFile(targetScene);
	}
}
