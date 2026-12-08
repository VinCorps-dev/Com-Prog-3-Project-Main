using Godot;

public partial class LevelSelect : Control
{
	public static int HighestUnlockedLevel { get; private set; } = 1;

	[ExportGroup("Navigation")]
	[Export] public BaseButton BackButton { get; set; }
	[Export(PropertyHint.File, "*.tscn")]
	public string TitleMenuScenePath { get; set; } = "res://Scenes/Menus/Main Menu Controller.tscn";

	[ExportGroup("Level 1")]
	[Export(PropertyHint.File, "*.tscn")] public string Level1ScenePath { get; set; } = "res://Scenes/Level 1/level_1.tscn";
	[Export] public TextureRect Level1Bar { get; set; }
	[Export] public TextureButton Level1Play { get; set; }
	[Export] public Texture2D Level1UnlockedBar { get; set; }

	[ExportGroup("Level 2")]
	[Export(PropertyHint.File, "*.tscn")] public string Level2ScenePath { get; set; } = "res://Scenes/Level 2/level_2.tscn";
	[Export] public TextureRect Level2Bar { get; set; }
	[Export] public TextureButton Level2Play { get; set; }
	[Export] public Texture2D Level2UnlockedBar { get; set; }
	[Export] public Texture2D Level2LockedBar { get; set; }

	[ExportGroup("Level 3")]
	[Export(PropertyHint.File, "*.tscn")] public string Level3ScenePath { get; set; } = "res://Scenes/Level 3/level_3.tscn";
	[Export] public TextureRect Level3Bar { get; set; }
	[Export] public TextureButton Level3Play { get; set; }
	[Export] public Texture2D Level3UnlockedBar { get; set; }
	[Export] public Texture2D Level3LockedBar { get; set; }

	[ExportGroup("Shared Play Textures")]
	[Export] public Texture2D PlayNormalTexture { get; set; }
	[Export] public Texture2D PlayLockedTexture { get; set; }

	private bool _signalsConnected = false;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		GetTree().Paused = false;
		AudioManager.Instance?.PlayMenuBgm();

		BackButton ??= FindChild("Back", true, false) as BaseButton;

		ConnectButtonsOnce();
		RefreshButtons();
	}

	public static void UnlockLevel(int levelNumber)
	{
		if (levelNumber > HighestUnlockedLevel)
			HighestUnlockedLevel = levelNumber;
	}

	public void RefreshButtons()
	{
		ApplyLevelState(Level1Bar, Level1Play, Level1UnlockedBar, Level1UnlockedBar, isUnlocked: true);
		ApplyLevelState(Level2Bar, Level2Play, Level2UnlockedBar, Level2LockedBar, isUnlocked: HighestUnlockedLevel >= 2);
		ApplyLevelState(Level3Bar, Level3Play, Level3UnlockedBar, Level3LockedBar, isUnlocked: HighestUnlockedLevel >= 3);
	}

	private void ConnectButtonsOnce()
	{
		if (_signalsConnected) return;

		if (BackButton != null)
			BackButton.Pressed += OnBackPressed;

		if (Level1Play != null)
			Level1Play.Pressed += () => TryLoadLevel(Level1Play, Level1ScenePath);

		if (Level2Play != null)
			Level2Play.Pressed += () => TryLoadLevel(Level2Play, Level2ScenePath);

		if (Level3Play != null)
			Level3Play.Pressed += () => TryLoadLevel(Level3Play, Level3ScenePath);

		_signalsConnected = true;
	}

	private void OnBackPressed()
	{
		if (!string.IsNullOrWhiteSpace(TitleMenuScenePath))
			GetTree().ChangeSceneToFile(TitleMenuScenePath);
	}

	private void ApplyLevelState(
		TextureRect bar,
		TextureButton playButton,
		Texture2D unlockedBar,
		Texture2D lockedBar,
		bool isUnlocked)
	{
		if (bar != null)
			bar.Texture = isUnlocked ? unlockedBar : lockedBar;

		if (playButton != null)
		{
			Texture2D normalTex = PlayNormalTexture ?? playButton.TextureNormal;
			Texture2D lockedTex = PlayLockedTexture ?? playButton.TextureDisabled;

			if (lockedTex != null)
				playButton.TextureDisabled = lockedTex;

			playButton.TextureNormal = isUnlocked ? normalTex : (lockedTex ?? normalTex);
			playButton.Disabled = !isUnlocked;
		}
	}

	private void TryLoadLevel(TextureButton button, string scenePath)
	{
		if (button != null && button.Disabled) return;

		if (!string.IsNullOrWhiteSpace(scenePath))
			GetTree().ChangeSceneToFile(scenePath);
	}
}
