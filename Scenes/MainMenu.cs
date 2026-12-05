using Godot;

public partial class MainMenu : Control
{
	private const float FlashHoldSec = 0.15f;
	private const float FlashFadeSec = 0.75f;
	private const float EcoDelayAfterFlashSec = 1.0f;
	private const float EvilDelayAfterEcoSec = 0.75f;
	private const float ButtonDelayAfterFlashSec = 3.5f;

	private static readonly Vector2 EvilCenter = new Vector2(342.5f - 155.0f + 10.0f, 38.5f + 120.0f - 10.0f);
	private static readonly Vector2 C3Center = new Vector2(342.5f, 192.5f);
	private static readonly Vector2 F6Center = new Vector2(713.5f, 383.5f);
	private static readonly Vector2 EvilSize = new Vector2(175.0f, 125.0f);

	[Export] public string TitleTexturePath = "res://Title.png";
	[Export] public NodePath TitleImagePath = "Title";
	[Export] public NodePath SettingsScreenPath = "SettingsScreen";
	[Export] public NodePath ButtonWrapperPath = "SettingsScreen/ButtonWrapper";
	[Export] public NodePath BackButtonPath = "SettingsScreen/ButtonWrapper/BackButton";
	[Export] public NodePath SettingsAnimPath = "SettingsAnim";

	[Export] public int SettingsFrameCount = 19;
	[Export] public int SettingsColumns = 7;
	[Export] public float ClickFrameSec = 0.03f;
	[Export] public float SettingsAnimFloatAmplitudeY = 6.0f;
	[Export] public float SettingsAnimFloatHalfCycleSec = 0.95f;

	[Export] public float TitleFloatAmplitudeX = 0.0f;
	[Export] public float TitleFloatAmplitudeY = 8.0f;
	[Export] public float TitleFloatHalfCycleSec = 1.4f;

	[Export] public float BackFloatAmplitudeY = 6.0f;
	[Export] public float BackFloatHalfCycleSec = 1.0f;

	[Export] public int GlitchFlashCount = 6;
	[Export] public float GlitchFlashIntervalSec = 0.04f;
	[Export] public float EvilScale = 1.0f;
	[Export] public float EvilFadeDurationSec = 0.8f;
	[Export] public float EcoMoveDurationSec = 1.5f;
	[Export] public float EcoStartScale = 0.1f;
	[Export] public float EcoTargetWidth = 400.0f;
	[Export] public float EcoTargetHeight = 300.0f;

	[Export] public float EcoFloatDistance = 12.0f;
	[Export] public float EcoFloatHalfCycleSec = 1.2f;

	private ColorRect _flashOverlay;
	private TextureButton _startButton;
	private TextureButton _settingsButton;
	private TextureButton _backButton;
	private Control _titleControl;
	private TextureRect _evilRect;
	private TextureRect _ecoRect;
	private Control _settingsScreen;
	private TextureRect _settingsAnim;

	private Tween _ecoFloatTween;
	private Tween _titleFloatTween;
	private Tween _backFloatTween;
	private Tween _backHoverTween;
	private Tween _settingsSlideTween;
	private Tween _settingsAnimFloatTween;

	private Vector2 _settingsTargetPos;
	private Vector2 _backBasePos;
	private Vector2 _settingsAnimBasePos;
	private Rect2 _settingsBaseRegion;
	private bool _hasSettingsBaseRegion = false;

	private bool _menuReady = false;
	private bool _settingsOpen = false;
	private bool _settingsBusy = false;
	private bool _startClicked = false;

	private bool _playingSettingsAnim = false;
	private bool _reversingSettingsAnim = false;
	private bool _settingsAnimActive = false;
	private int _currentSettingsFrame = 0;
	private float _settingsFrameTimer = 0.0f;

	public override async void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;

		_flashOverlay = GetNode<ColorRect>("FlashOverlay");
		_startButton = GetNode<TextureButton>("VBoxContainer/StartButton");
		_settingsButton = GetNode<TextureButton>("VBoxContainer2/SettingsButton");
		_titleControl = GetNodeOrNull<Control>(TitleImagePath);
		_evilRect = GetNodeOrNull<TextureRect>("Evil");
		_ecoRect = GetNodeOrNull<TextureRect>("Eco");
		_settingsScreen = GetNodeOrNull<Control>(SettingsScreenPath);
		_backButton = GetNodeOrNull<TextureButton>(BackButtonPath);
		_settingsAnim = GetNodeOrNull<TextureRect>(SettingsAnimPath);

		_startButton.Pressed += OnStartButtonPressed;
		_settingsButton.Pressed += OnSettingsButtonPressed;

		if (_settingsAnim != null)
		{
			_settingsAnim.MouseFilter = Control.MouseFilterEnum.Ignore;
			_settingsAnim.Visible = false;
			_settingsAnimBasePos = _settingsAnim.Position;

			if (_settingsAnim.Texture is AtlasTexture atlas)
			{
				_settingsBaseRegion = atlas.Region;
				_hasSettingsBaseRegion = true;
			}

			CallDeferred(nameof(StartSettingsAnimFloat));
		}

		if (_backButton != null)
		{
			_backButton.Pressed += OnBackButtonPressed;
			_backButton.MouseEntered += OnBackButtonMouseEntered;
			_backButton.MouseExited += OnBackButtonMouseExited;

			_backButton.MouseFilter = Control.MouseFilterEnum.Stop;
			_backButton.Visible = false;
			_backButton.Disabled = true;
			_backBasePos = _backButton.Position;
			_backButton.PivotOffset = _backButton.Size * 0.5f;
		}

		_startButton.Visible = false;
		_settingsButton.Visible = false;

		if (_settingsScreen != null)
		{
			_settingsTargetPos = _settingsScreen.Position;
			_settingsScreen.Position = OffScreenPos();
			_settingsScreen.Visible = false;
			_settingsScreen.MouseFilter = Control.MouseFilterEnum.Ignore;
		}

		if (_titleControl != null)
		{
			_titleControl.Visible = false;
			if (!string.IsNullOrEmpty(TitleTexturePath) && ResourceLoader.Exists(TitleTexturePath))
			{
				Texture2D titleTex = ResourceLoader.Load<Texture2D>(TitleTexturePath);
				if (titleTex != null && _titleControl is TextureRect titleRect)
				{
					titleRect.Texture = titleTex;
				}
			}
		}

		if (_evilRect != null)
		{
			_evilRect.SetAnchorsPreset(LayoutPreset.TopLeft);
			_evilRect.OffsetLeft = 0.0f;
			_evilRect.OffsetTop = 0.0f;
			_evilRect.OffsetRight = 0.0f;
			_evilRect.OffsetBottom = 0.0f;
			_evilRect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
			_evilRect.StretchMode = TextureRect.StretchModeEnum.Scale;
			_evilRect.CustomMinimumSize = EvilSize;
			_evilRect.Size = EvilSize;

			Vector2 evilPivot = EvilSize * 0.5f;
			_evilRect.PivotOffset = evilPivot;
			_evilRect.Position = EvilCenter - evilPivot;
			_evilRect.Scale = new Vector2(EvilScale, EvilScale);
			_evilRect.ZIndex = 10;
			_evilRect.Visible = true;

			Color evilStart = _evilRect.Modulate;
			evilStart.A = 0.0f;
			_evilRect.Modulate = evilStart;
		}

		Vector2 ecoBaseSize = ResolveEcoBaseSize();
		Vector2 ecoPivot = ecoBaseSize * 0.5f;

		_ecoRect.PivotOffset = ecoPivot;
		_ecoRect.Position = C3Center - ecoPivot;
		_ecoRect.Scale = new Vector2(EcoStartScale, EcoStartScale);
		_ecoRect.Modulate = new Color(_ecoRect.Modulate.R, _ecoRect.Modulate.G, _ecoRect.Modulate.B, 0.0f);

		float flashDuration = FlashHoldSec + FlashFadeSec;
		Color flashColor = _flashOverlay.Modulate;
		flashColor.A = 1.0f;
		_flashOverlay.Modulate = flashColor;

		Tween introTween = MakeTween();
		introTween.TweenInterval(FlashHoldSec);
		introTween.TweenProperty(_flashOverlay, "modulate:a", 0.0f, FlashFadeSec)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.Out);

		await ToSignal(GetTree().CreateTimer(flashDuration + EcoDelayAfterFlashSec), SceneTreeTimer.SignalName.Timeout);

		if (!IsInsideTree())
			return;

		PlayMoveAndEnlarge();

		float remainingButtonWait = Mathf.Max(0.0f, ButtonDelayAfterFlashSec - EcoDelayAfterFlashSec);
		ScheduleButtonGlitchIn(remainingButtonWait);

		await ToSignal(GetTree().CreateTimer(EcoMoveDurationSec + EvilDelayAfterEcoSec), SceneTreeTimer.SignalName.Timeout);

		if (!IsInsideTree())
			return;

		PlayEvilFadeIn();
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		int frameCount = Mathf.Max(1, SettingsFrameCount);
		int maxFrame = frameCount - 1;
		float stepDuration = Mathf.Max(0.01f, ClickFrameSec);

		bool animShowing = _settingsAnim != null && IsInstanceValid(_settingsAnim) && _settingsAnimActive && _settingsAnim.Visible;
		if (_settingsButton != null && IsInstanceValid(_settingsButton) && _menuReady)
		{
			_settingsButton.Visible = !animShowing;
		}

		if (_startButton != null && IsInstanceValid(_startButton) && _startClicked)
		{
			_startButton.Visible = false;
			_startButton.Disabled = true;
		}

		if (_playingSettingsAnim)
		{
			if (_settingsAnim == null || !IsInstanceValid(_settingsAnim) || _settingsAnim.Texture is not AtlasTexture atlas)
			{
				_playingSettingsAnim = false;
				OpenSettingsPanelAfterAnim();
				return;
			}

			_settingsAnim.Visible = true;
			_settingsFrameTimer += dt;

			while (_settingsFrameTimer >= stepDuration && _playingSettingsAnim)
			{
				_settingsFrameTimer -= stepDuration;

				if (_currentSettingsFrame < maxFrame)
				{
					_currentSettingsFrame++;
					SetAtlasFrame(atlas, _currentSettingsFrame);
				}
				else
				{
					_currentSettingsFrame = maxFrame;
					SetAtlasFrame(atlas, _currentSettingsFrame);
					_playingSettingsAnim = false;
					OpenSettingsPanelAfterAnim();
					break;
				}
			}
		}
		else if (_reversingSettingsAnim)
		{
			if (_settingsAnim == null || !IsInstanceValid(_settingsAnim) || _settingsAnim.Texture is not AtlasTexture atlas)
			{
				FinishReverseAndShowButton();
				return;
			}

			_settingsAnim.Visible = true;
			_settingsFrameTimer += dt;

			while (_settingsFrameTimer >= stepDuration && _reversingSettingsAnim)
			{
				_settingsFrameTimer -= stepDuration;

				if (_currentSettingsFrame > 0)
				{
					_currentSettingsFrame--;
					SetAtlasFrame(atlas, _currentSettingsFrame);
				}
				else
				{
					_currentSettingsFrame = 0;
					SetAtlasFrame(atlas, 0);
					FinishReverseAndShowButton();
					break;
				}
			}
		}
	}

	public override void _ExitTree()
	{
		_ecoFloatTween?.Kill();
		_titleFloatTween?.Kill();
		_backFloatTween?.Kill();
		_backHoverTween?.Kill();
		_settingsSlideTween?.Kill();
		_settingsAnimFloatTween?.Kill();
	}

	private void SetAtlasFrame(AtlasTexture atlas, int frameIndex)
	{
		if (!_hasSettingsBaseRegion)
		{
			_settingsBaseRegion = atlas.Region;
			_hasSettingsBaseRegion = true;
		}

		int cols = Mathf.Max(1, SettingsColumns);
		int col = frameIndex % cols;
		int row = frameIndex / cols;

		atlas.Region = new Rect2(
			_settingsBaseRegion.Position.X + col * _settingsBaseRegion.Size.X,
			_settingsBaseRegion.Position.Y + row * _settingsBaseRegion.Size.Y,
			_settingsBaseRegion.Size.X,
			_settingsBaseRegion.Size.Y
		);
	}

	private void FinishReverseAndShowButton()
	{
		_reversingSettingsAnim = false;
		_playingSettingsAnim = false;
		_settingsAnimActive = false;
		_settingsFrameTimer = 0.0f;
		_currentSettingsFrame = 0;

		if (_settingsAnim != null && IsInstanceValid(_settingsAnim))
		{
			_settingsAnim.Visible = false;
			if (_settingsAnim.Texture is AtlasTexture atlas && _hasSettingsBaseRegion)
			{
				atlas.Region = _settingsBaseRegion;
			}
		}

		if (_settingsButton != null && IsInstanceValid(_settingsButton) && _menuReady)
		{
			_settingsButton.Visible = true;
		}
	}

	private void StartSettingsAnimFloat()
	{
		if (_settingsAnim == null || !IsInstanceValid(_settingsAnim) || !IsInsideTree())
			return;

		_settingsAnimFloatTween?.Kill();

		_settingsAnimBasePos = _settingsAnim.Position;
		float downY = _settingsAnimBasePos.Y + SettingsAnimFloatAmplitudeY;
		float upY = _settingsAnimBasePos.Y - SettingsAnimFloatAmplitudeY;

		_settingsAnimFloatTween = MakeTween();
		_settingsAnimFloatTween.SetLoops();
		_settingsAnimFloatTween.SetTrans(Tween.TransitionType.Sine)
							   .SetEase(Tween.EaseType.InOut);

		_settingsAnimFloatTween.TweenProperty(_settingsAnim, "position:y", downY, SettingsAnimFloatHalfCycleSec);
		_settingsAnimFloatTween.TweenProperty(_settingsAnim, "position:y", upY, SettingsAnimFloatHalfCycleSec);
	}

	private Tween MakeTween()
	{
		Tween t = CreateTween();
		t.SetPauseMode(Tween.TweenPauseMode.Process);
		return t;
	}

	private Vector2 OffScreenPos()
	{
		float screenHeight = GetViewportRect().Size.Y;
		return new Vector2(_settingsTargetPos.X, -screenHeight - 200.0f);
	}

	private void OnStartButtonPressed()
	{
		if (!_menuReady || _settingsOpen || _startClicked)
			return;

		_startClicked = true;
		_startButton.Disabled = true;
		_startButton.Visible = false;
	}

	private void OnSettingsButtonPressed()
	{
		if (!_menuReady || _settingsOpen || _settingsBusy || _settingsScreen == null)
			return;

		_settingsBusy = true;

		if (_settingsAnim != null && _settingsAnim.Texture is AtlasTexture atlas)
		{
			if (!_hasSettingsBaseRegion)
			{
				_settingsBaseRegion = atlas.Region;
				_hasSettingsBaseRegion = true;
			}

			_currentSettingsFrame = 0;
			_settingsFrameTimer = 0.0f;
			_reversingSettingsAnim = false;
			_playingSettingsAnim = true;
			_settingsAnimActive = true;

			_settingsAnim.Modulate = new Color(_settingsAnim.Modulate.R, _settingsAnim.Modulate.G, _settingsAnim.Modulate.B, 1.0f);
			_settingsAnim.Visible = true;
			SetAtlasFrame(atlas, 0);

			if (_settingsButton != null)
			{
				_settingsButton.Visible = false;
			}
			return;
		}

		OpenSettingsPanelAfterAnim();
	}

	private void OpenSettingsPanelAfterAnim()
	{
		if (_settingsScreen == null)
		{
			_settingsBusy = false;
			return;
		}

		_settingsOpen = true;
		_settingsScreen.Visible = true;
		_settingsScreen.MouseFilter = Control.MouseFilterEnum.Stop;

		_settingsSlideTween?.Kill();
		_settingsSlideTween = MakeTween();
		_settingsSlideTween.SetTrans(Tween.TransitionType.Elastic);
		_settingsSlideTween.SetEase(Tween.EaseType.Out);
		_settingsSlideTween.TweenProperty(_settingsScreen, "position", _settingsTargetPos, 0.5f);
		_settingsSlideTween.TweenCallback(Callable.From(() =>
		{
			_settingsBusy = false;

			if (_backButton != null && _settingsOpen)
			{
				_backButton.Disabled = false;
				PlayGlitchFlicker(_backButton, GlitchFlashCount, startBackFloatAfter: true);
			}
		}));
	}

	private async void OnBackButtonPressed()
	{
		if (_settingsScreen == null || _backButton == null || !_settingsOpen || _settingsBusy)
			return;

		_settingsBusy = true;

		_backButton.Disabled = true;
		_backButton.Visible = false;

		_backFloatTween?.Kill();
		_backHoverTween?.Kill();
		_backButton.Position = _backBasePos;
		_backButton.Scale = Vector2.One;

		if (_settingsAnim != null && IsInstanceValid(_settingsAnim) && _settingsAnim.Texture is AtlasTexture atlas)
		{
			if (!_hasSettingsBaseRegion)
			{
				_settingsBaseRegion = atlas.Region;
				_hasSettingsBaseRegion = true;
			}

			int maxFrame = Mathf.Max(0, SettingsFrameCount - 1);
			_currentSettingsFrame = _playingSettingsAnim
				? Mathf.Clamp(_currentSettingsFrame, 0, maxFrame)
				: maxFrame;
			_settingsFrameTimer = 0.0f;
			_playingSettingsAnim = false;
			_reversingSettingsAnim = true;
			_settingsAnimActive = true;

			_settingsAnim.Modulate = new Color(_settingsAnim.Modulate.R, _settingsAnim.Modulate.G, _settingsAnim.Modulate.B, 1.0f);
			_settingsAnim.Visible = true;
			SetAtlasFrame(atlas, _currentSettingsFrame);
		}
		else
		{
			FinishReverseAndShowButton();
		}

		_settingsSlideTween?.Kill();
		_settingsSlideTween = MakeTween();
		_settingsSlideTween.SetTrans(Tween.TransitionType.Back);
		_settingsSlideTween.SetEase(Tween.EaseType.In);
		_settingsSlideTween.TweenProperty(_settingsScreen, "position", OffScreenPos(), 0.3f);

		await ToSignal(_settingsSlideTween, Tween.SignalName.Finished);

		if (!IsInsideTree())
			return;

		_settingsScreen.Visible = false;
		_settingsScreen.MouseFilter = Control.MouseFilterEnum.Ignore;

		_settingsOpen = false;
		_settingsBusy = false;
	}

	private void OnBackButtonMouseEntered()
	{
		if (_backButton == null || _backButton.Disabled)
			return;

		_backHoverTween?.Kill();
		_backHoverTween = MakeTween();
		_backHoverTween.SetTrans(Tween.TransitionType.Quad);
		_backHoverTween.SetEase(Tween.EaseType.Out);
		_backHoverTween.TweenProperty(_backButton, "scale", new Vector2(1.1f, 1.1f), 0.15f);
	}

	private void OnBackButtonMouseExited()
	{
		if (_backButton == null)
			return;

		_backHoverTween?.Kill();
		_backHoverTween = MakeTween();
		_backHoverTween.SetTrans(Tween.TransitionType.Quad);
		_backHoverTween.SetEase(Tween.EaseType.Out);
		_backHoverTween.TweenProperty(_backButton, "scale", Vector2.One, 0.15f);
	}

	private void StartBackFloat(Vector2 basePos)
	{
		if (_backButton == null || !IsInstanceValid(_backButton) || !IsInsideTree())
			return;

		_backFloatTween?.Kill();

		Vector2 origin = basePos != Vector2.Zero ? basePos : _backBasePos;
		Vector2 topPos = origin + new Vector2(0.0f, -BackFloatAmplitudeY);
		Vector2 bottomPos = origin + new Vector2(0.0f, BackFloatAmplitudeY);

		_backFloatTween = MakeTween();
		_backFloatTween.SetLoops();
		_backFloatTween.SetTrans(Tween.TransitionType.Sine);
		_backFloatTween.SetEase(Tween.EaseType.InOut);

		_backFloatTween.TweenProperty(_backButton, "position", topPos, BackFloatHalfCycleSec);
		_backFloatTween.TweenProperty(_backButton, "position", bottomPos, BackFloatHalfCycleSec * 2.0f);
		_backFloatTween.TweenProperty(_backButton, "position", origin, BackFloatHalfCycleSec);
	}

	private void StartTitleFloat(Vector2 basePos)
	{
		if (_titleControl == null || !IsInstanceValid(_titleControl) || !IsInsideTree())
			return;

		_titleFloatTween?.Kill();

		Vector2 delta = new Vector2(TitleFloatAmplitudeX, TitleFloatAmplitudeY);
		Vector2 positivePos = basePos + delta;
		Vector2 negativePos = basePos - delta;

		_titleFloatTween = MakeTween();
		_titleFloatTween.SetLoops();
		_titleFloatTween.SetTrans(Tween.TransitionType.Sine);
		_titleFloatTween.SetEase(Tween.EaseType.InOut);

		_titleFloatTween.TweenProperty(_titleControl, "position", positivePos, TitleFloatHalfCycleSec);
		_titleFloatTween.TweenProperty(_titleControl, "position", negativePos, TitleFloatHalfCycleSec * 2.0f);
		_titleFloatTween.TweenProperty(_titleControl, "position", basePos, TitleFloatHalfCycleSec);
	}

	private void StartEcoDiagonalFloat(Vector2 basePos)
	{
		if (_ecoRect == null || !IsInstanceValid(_ecoRect) || !IsInsideTree())
			return;

		_ecoFloatTween?.Kill();

		Vector2 topLeftPos = basePos + new Vector2(-EcoFloatDistance, -EcoFloatDistance);
		Vector2 bottomRightPos = basePos + new Vector2(EcoFloatDistance, EcoFloatDistance);

		_ecoFloatTween = MakeTween();
		_ecoFloatTween.SetLoops();
		_ecoFloatTween.SetTrans(Tween.TransitionType.Sine);
		_ecoFloatTween.SetEase(Tween.EaseType.InOut);

		_ecoFloatTween.TweenProperty(_ecoRect, "position", bottomRightPos, EcoFloatHalfCycleSec);
		_ecoFloatTween.TweenProperty(_ecoRect, "position", topLeftPos, EcoFloatHalfCycleSec * 2.0f);
		_ecoFloatTween.TweenProperty(_ecoRect, "position", basePos, EcoFloatHalfCycleSec);
	}

	private async void ScheduleButtonGlitchIn(float delaySec)
	{
		if (delaySec > 0.0f)
		{
			await ToSignal(GetTree().CreateTimer(delaySec), SceneTreeTimer.SignalName.Timeout);

			if (!IsInsideTree())
				return;
		}

		PlayGlitchFlicker(_startButton, GlitchFlashCount);
		PlayGlitchFlicker(_settingsButton, GlitchFlashCount);

		_menuReady = true;

		if (_titleControl != null)
		{
			PlayGlitchFlicker(_titleControl, GlitchFlashCount, startFloatAfter: true);
		}
	}

	private void PlayEvilFadeIn()
	{
		if (_evilRect == null || !IsInstanceValid(_evilRect))
			return;

		Vector2 evilPivot = EvilSize * 0.5f;
		_evilRect.CustomMinimumSize = EvilSize;
		_evilRect.Size = EvilSize;
		_evilRect.PivotOffset = evilPivot;
		_evilRect.Position = EvilCenter - evilPivot;
		_evilRect.Scale = new Vector2(EvilScale, EvilScale);
		_evilRect.ZIndex = 10;
		_evilRect.Visible = true;

		Color startColor = _evilRect.Modulate;
		startColor.A = 0.0f;
		_evilRect.Modulate = startColor;

		Color endColor = new Color(startColor.R, startColor.G, startColor.B, 1.0f);

		Tween fadeTween = MakeTween();
		fadeTween.SetTrans(Tween.TransitionType.Sine);
		fadeTween.SetEase(Tween.EaseType.Out);
		fadeTween.TweenProperty(_evilRect, "modulate", endColor, EvilFadeDurationSec);
	}

	private Vector2 ResolveEcoBaseSize()
	{
		if (_ecoRect == null || !IsInstanceValid(_ecoRect))
			return Vector2.Zero;

		Vector2 size = _ecoRect.Size;
		if ((size.X <= 0.0f || size.Y <= 0.0f) && _ecoRect.Texture != null)
		{
			size = _ecoRect.Texture.GetSize();
			_ecoRect.Size = size;
		}

		return size;
	}

	private void PlayMoveAndEnlarge()
	{
		if (_ecoRect == null || !IsInstanceValid(_ecoRect))
			return;

		Vector2 baseSize = ResolveEcoBaseSize();
		if (baseSize.X <= 0.0f || baseSize.Y <= 0.0f)
			return;

		Vector2 pivot = baseSize * 0.5f;
		_ecoRect.PivotOffset = pivot;

		Tween tween = MakeTween();
		tween.SetParallel(true);
		tween.SetTrans(Tween.TransitionType.Sine);
		tween.SetEase(Tween.EaseType.Out);

		Vector2 targetPos = F6Center - pivot;
		Vector2 targetScale = new Vector2(EcoTargetWidth / baseSize.X, EcoTargetHeight / baseSize.Y);

		tween.TweenProperty(_ecoRect, "position", targetPos, EcoMoveDurationSec);
		tween.TweenProperty(_ecoRect, "scale", targetScale, EcoMoveDurationSec);
		tween.TweenProperty(_ecoRect, "modulate:a", 1.0f, EcoMoveDurationSec);

		tween.Chain().TweenCallback(Callable.From(() => StartEcoDiagonalFloat(targetPos)));
	}

	private async void PlayGlitchFlicker(CanvasItem target, int flashes = 10, bool startFloatAfter = false, bool startBackFloatAfter = false)
	{
		if (target == null || !IsInstanceValid(target))
			return;

		Color originalColor = target.Modulate;
		RandomNumberGenerator rng = new RandomNumberGenerator();
		rng.Randomize();

		target.Visible = true;

		for (int i = 0; i < flashes; i++)
		{
			if (!IsInsideTree() || !IsInstanceValid(target))
				return;

			target.Modulate = (i % 2 == 0)
				? new Color(1.0f, 0.3f, 0.35f, 1.0f)
				: new Color(0.35f, 1.0f, 0.95f, 1.0f);
			target.Visible = rng.Randf() > 0.25f;

			await ToSignal(GetTree().CreateTimer(GlitchFlashIntervalSec), SceneTreeTimer.SignalName.Timeout);
		}

		if (!IsInsideTree() || !IsInstanceValid(target))
			return;

		target.Visible = true;
		target.Modulate = originalColor;

		if (startFloatAfter && target is Control ctrl)
		{
			StartTitleFloat(ctrl.Position);
		}

		if (startBackFloatAfter && _settingsOpen && target is Control backCtrl)
		{
			StartBackFloat(backCtrl.Position);
		}
	}
}
