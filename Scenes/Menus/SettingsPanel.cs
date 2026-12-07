using Godot;

public partial class SettingsPanel : Control
{
	[ExportGroup("Volume Sliders")]
	[Export] public HSlider MasterSlider { get; set; }
	[Export] public HSlider BgmSlider { get; set; }
	[Export] public HSlider SfxSlider { get; set; }

	[ExportGroup("Navigation")]
	[Export] public Button BackButton { get; set; }
	[Export(PropertyHint.File, "*.tscn")] public string MainMenuScenePath { get; set; } = "res://Scenes/Menus/main_menu.tscn";

	[ExportGroup("Button Animation")]
	[Export] public float HoverScale { get; set; } = 1.06f;
	[Export] public float PressedScale { get; set; } = 0.95f;
	[Export] public float AnimDuration { get; set; } = 0.12f;

	private const float DefaultVolume = 0.5f;
	private AudioManager _audio;
	private bool _signalsConnected = false;
	private bool _isNavigating = false;
	private Tween _buttonTween;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		_audio = AudioManager.Instance ?? GetNodeOrNull<AudioManager>("/root/AudioManager");

		if (_audio == null)
			GD.PushError("SettingsPanel: AudioManager not found in /root or Instance.");

		SetupSlider(MasterSlider, "Master");
		SetupSlider(BgmSlider, "BGM");
		SetupSlider(SfxSlider, "SFX");

		if (!_signalsConnected)
		{
			if (MasterSlider != null)
				MasterSlider.ValueChanged += OnMasterChanged;

			if (BgmSlider != null)
				BgmSlider.ValueChanged += OnBgmChanged;

			if (SfxSlider != null)
				SfxSlider.ValueChanged += OnSfxChanged;

			if (BackButton != null)
			{
				BackButton.ProcessMode = ProcessModeEnum.Always;
				BackButton.PivotOffset = BackButton.Size * 0.5f;
				BackButton.Resized += OnBackButtonResized;
				BackButton.MouseEntered += OnBackMouseEntered;
				BackButton.MouseExited += OnBackMouseExited;
				BackButton.ButtonDown += OnBackButtonDown;
				BackButton.ButtonUp += OnBackButtonUp;
				BackButton.Pressed += OnBackPressed;
			}

			_signalsConnected = true;
		}
	}

	private void SetupSlider(HSlider slider, string busName)
	{
		if (slider == null) return;

		slider.ProcessMode = ProcessModeEnum.Always;
		slider.MinValue = 0.0;
		slider.MaxValue = 1.0;
		slider.Step = 0.01;

		slider.SetValueNoSignal(DefaultVolume);

		if (AudioServer.GetBusIndex(busName) >= 0)
			(_audio ?? AudioManager.Instance)?.SetBusVolumeLinear(busName, DefaultVolume);
		else
			GD.PushWarning($"SettingsPanel: Audio bus '{busName}' not found.");
	}

	private void AnimateBackScale(float targetScale, float duration)
	{
		if (BackButton == null || !IsInstanceValid(BackButton)) return;

		BackButton.PivotOffset = BackButton.Size * 0.5f;

		_buttonTween?.Kill();
		_buttonTween = CreateTween();
		_buttonTween.SetPauseMode(Tween.TweenPauseMode.Process);
		_buttonTween.SetTrans(Tween.TransitionType.Quad);
		_buttonTween.SetEase(Tween.EaseType.Out);
		_buttonTween.TweenProperty(BackButton, "scale", new Vector2(targetScale, targetScale), duration);
	}

	private void OnBackButtonResized()
	{
		if (BackButton != null && IsInstanceValid(BackButton))
			BackButton.PivotOffset = BackButton.Size * 0.5f;
	}

	private void OnBackMouseEntered()
	{
		if (_isNavigating || BackButton == null || BackButton.Disabled) return;
		AnimateBackScale(HoverScale, AnimDuration);
	}

	private void OnBackMouseExited()
	{
		if (_isNavigating || BackButton == null) return;
		AnimateBackScale(1.0f, AnimDuration);
	}

	private void OnBackButtonDown()
	{
		if (_isNavigating || BackButton == null || BackButton.Disabled) return;
		AnimateBackScale(PressedScale, AnimDuration * 0.65f);
	}

	private void OnBackButtonUp()
	{
		if (_isNavigating || BackButton == null) return;
		float target = BackButton.IsHovered() ? HoverScale : 1.0f;
		AnimateBackScale(target, AnimDuration * 0.75f);
	}

	private void OnMasterChanged(double value)
	{
		float v = (float)value;
		GD.Print($"Master slider -> {v:0.00}");
		(_audio ?? AudioManager.Instance)?.SetBusVolumeLinear("Master", v);
	}

	private void OnBgmChanged(double value)
	{
		float v = (float)value;
		GD.Print($"BGM slider -> {v:0.00}");
		(_audio ?? AudioManager.Instance)?.SetBusVolumeLinear("BGM", v);
	}

	private void OnSfxChanged(double value)
	{
		float v = (float)value;
		GD.Print($"SFX slider -> {v:0.00}");
		(_audio ?? AudioManager.Instance)?.SetBusVolumeLinear("SFX", v);
	}

	private async void OnBackPressed()
	{
		if (_isNavigating || string.IsNullOrEmpty(MainMenuScenePath))
			return;

		_isNavigating = true;

		if (BackButton != null && IsInstanceValid(BackButton))
		{
			BackButton.Disabled = true;
			AnimateBackScale(PressedScale, AnimDuration * 0.5f);
			await ToSignal(GetTree().CreateTimer(AnimDuration * 0.6f, processAlways: true), SceneTreeTimer.SignalName.Timeout);
		}

		GetTree().ChangeSceneToFile(MainMenuScenePath);
	}
}
