using Godot;
using System.Reflection;

public partial class PauseMenu : CanvasLayer
{
	[ExportGroup("Buttons")]
	[Export] public BaseButton StartButton { get; set; }
	[Export] public BaseButton SettingsButton { get; set; }
	[Export] public BaseButton BackButton { get; set; }

	[ExportGroup("Scene Paths")]
	[Export(PropertyHint.File, "*.tscn")] public string LevelSelectScenePath { get; set; } = "res://Scenes/Menus/level_select.tscn";
	[Export(PropertyHint.File, "*.tscn")] public string SettingsScenePath { get; set; } = "res://Scenes/Menus/Settings.tscn";
	[Export(PropertyHint.File, "*.tscn")] public string TitleMenuScenePath { get; set; } = "res://Scenes/Menus/Main Menu Controller.tscn";

	[ExportGroup("Button Animation")]
	[Export] public float SinkOffsetY { get; set; } = 4.0f;
	[Export] public float SinkScaleFactor { get; set; } = 0.97f;
	[Export] public float PressDuration { get; set; } = 0.06f;
	[Export] public float ReleaseDuration { get; set; } = 0.08f;

	private bool _isPaused = false;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		_isPaused = false;
		GetTree().Paused = false;
		Visible = false;

		StartButton ??= FindChild("Start", true, false) as BaseButton;
		SettingsButton ??= FindChild("Settings", true, false) as BaseButton;
		BackButton ??= FindChild("Back", true, false) as BaseButton;

		SetupButton(StartButton, OnResumePressed);
		SetupButton(SettingsButton, OnSettingsPressed);
		SetupButton(BackButton, OnBackToLevelSelectPressed);
	}

	public void TogglePause()
	{
		SetPaused(!_isPaused);
	}

	public void SetPaused(bool paused)
	{
		_isPaused = paused;
		GetTree().Paused = paused;
		Visible = paused;
	}

	private void SetupButton(BaseButton button, System.Action onPressed)
	{
		if (button == null) return;

		button.ProcessMode = ProcessModeEnum.Always;
		button.Pressed += onPressed;
		HookSinkAnimation(button, button.GetNodeOrNull<Sprite2D>("Sprite2D"));
	}

	private void OnResumePressed()
	{
		SetPaused(false);
	}

	private void OnSettingsPressed()
	{
		if (string.IsNullOrWhiteSpace(SettingsScenePath)) return;

		string currentLevelPath = GetTree().CurrentScene?.SceneFilePath ?? "";
		Node2D player = FindFirstPlayerNode(GetTree().CurrentScene);

		if (player != null)
		{
			int? hearts = TryReadHearts(player);
			NavigationContext.SaveLevelState(player.GlobalPosition, hearts);
		}

		GetTree().CallGroup("BossEncounters", nameof(Bosslogic.SaveStateToNavigation));
		GetTree().CallGroup("LevelManager", nameof(Level3Manager.SaveShardsToNavigation));

		NavigationContext.GoToSettings(GetTree(), currentLevelPath, fromLevel: true);
		GetTree().ChangeSceneToFile(SettingsScenePath);
	}

	private void OnBackToLevelSelectPressed()
	{
		SetPaused(false);
		NavigationContext.ClearSavedState();
		AudioManager.Instance?.PlayMenuBgm();

		string targetScene = !string.IsNullOrWhiteSpace(LevelSelectScenePath)
			? LevelSelectScenePath
			: TitleMenuScenePath;

		if (!string.IsNullOrWhiteSpace(targetScene))
			GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, targetScene);
	}

	private Node2D FindFirstPlayerNode(Node root)
	{
		if (root == null) return null;
		if (root is Player p) return p;
		if (root is Node2D n2d && n2d.Name.ToString().ToLower().Contains("player")) return n2d;

		foreach (Node child in root.GetChildren())
		{
			Node2D found = FindFirstPlayerNode(child);
			if (found != null) return found;
		}
		return null;
	}

	private int? TryReadHearts(Node player)
	{
		string[] memberNames = { "Health", "CurrentHearts", "Hearts", "CurrentHealth" };
		foreach (string name in memberNames)
		{
			PropertyInfo prop = player.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (prop != null && prop.PropertyType == typeof(int))
				return (int)prop.GetValue(player);

			FieldInfo field = player.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null && field.FieldType == typeof(int))
				return (int)field.GetValue(player);
		}
		return null;
	}

	private void HookSinkAnimation(BaseButton button, Sprite2D sprite)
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
}
