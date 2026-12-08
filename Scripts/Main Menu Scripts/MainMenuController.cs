using Godot;

public partial class MainMenuController : Control
{
	[Export(PropertyHint.File, "*.tscn")]
	public string LevelSelectScenePath { get; set; } = "res://Scenes/Menus/level_select.tscn";

	[Export(PropertyHint.File, "*.tscn")]
	public string SettingsScenePath { get; set; } = "res://Scenes/Menus/Settings.tscn";

	[Export] public CanvasLayer TutorialOverlay { get; set; }
	[Export] public BaseButton ContinueButton { get; set; }

	[Export] public float SinkOffsetY { get; set; } = 4.0f;
	[Export] public float SinkScaleFactor { get; set; } = 0.97f;
	[Export] public float PressDuration { get; set; } = 0.06f;
	[Export] public float ReleaseDuration { get; set; } = 0.08f;

	private static bool _hasShownTutorialThisSession = false;
	private bool _continueBound;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		GetTree().Paused = false;
		AudioManager.Instance?.PlayMenuBgm();

		Node root = GetTree().CurrentScene ?? this;
		TutorialOverlay ??= root.FindChild("Tutorial Overlay", true, false) as CanvasLayer;
		ContinueButton ??= root.FindChild("ContinueButton", true, false) as BaseButton;

		GD.Print($"[MainMenuController] Overlay={(TutorialOverlay?.Name ?? "NULL")}, Continue={(ContinueButton?.Name ?? "NULL")}, Shown={_hasShownTutorialThisSession}");

		if (TutorialOverlay != null)
		{
			if (!_hasShownTutorialThisSession)
			{
				TutorialOverlay.Visible = true;
				_hasShownTutorialThisSession = true;
			}
			else
			{
				TutorialOverlay.Visible = false;
			}
		}

		if (ContinueButton != null)
		{
			ContinueButton.Disabled = false;
			ContinueButton.MouseFilter = MouseFilterEnum.Stop;

			if (!_continueBound)
			{
				ContinueButton.Pressed += OnContinuePressed;
				_continueBound = true;
			}
		}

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

	private void OnContinuePressed()
	{
		GD.Print("[MainMenuController] Continue pressed!");
		_hasShownTutorialThisSession = true;
		if (TutorialOverlay != null)
		{
			TutorialOverlay.Visible = false;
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
		if (!string.IsNullOrWhiteSpace(LevelSelectScenePath))
			GetTree().ChangeSceneToFile(LevelSelectScenePath);
	}

	private void OnSettingPressed()
	{
		if (!string.IsNullOrWhiteSpace(SettingsScenePath))
			GetTree().ChangeSceneToFile(SettingsScenePath);
	}

	private void OnQuitPressed()
	{
		GetTree().Quit();
	}
}
