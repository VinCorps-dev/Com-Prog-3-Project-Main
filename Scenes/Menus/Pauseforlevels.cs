using Godot;

public partial class Pauseforlevels : Button
{
	[Export] public PauseMenu PauseMenuNode { get; set; }
	[Export] public NodePath PauseMenuPath { get; set; }

	[ExportGroup("Button Animation")]
	[Export] public float SinkOffsetY { get; set; } = 4.0f;
	[Export] public float SinkScaleFactor { get; set; } = 0.97f;
	[Export] public float PressDuration { get; set; } = 0.06f;
	[Export] public float ReleaseDuration { get; set; } = 0.08f;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		Flat = true;

		if (PauseMenuNode == null && PauseMenuPath?.IsEmpty == false)
			PauseMenuNode = GetNodeOrNull<PauseMenu>(PauseMenuPath);

		PauseMenuNode ??= GetTree()?.CurrentScene?.FindChild("PauseMenu", true, false) as PauseMenu;

		Pressed += OnPauseButtonPressed;
		HookSinkAnimation(GetNodeOrNull<Sprite2D>("Sprite2D"));
	}

	private void OnPauseButtonPressed()
	{
		PauseMenuNode ??= GetTree()?.CurrentScene?.FindChild("PauseMenu", true, false) as PauseMenu;
		PauseMenuNode?.TogglePause();
	}

	private void HookSinkAnimation(Sprite2D sprite)
	{
		if (sprite == null) return;

		Vector2 restPos = sprite.Position;
		Vector2 pressedPos = restPos + new Vector2(0.0f, SinkOffsetY);
		Vector2 restScale = sprite.Scale;
		Vector2 pressedScale = restScale * SinkScaleFactor;

		ButtonDown += () =>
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

		ButtonUp += ResetVisual;
		MouseExited += ResetVisual;
	}
}
