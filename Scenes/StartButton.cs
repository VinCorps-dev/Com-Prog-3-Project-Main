using Godot;

public static class MenuTransitionState
{
	public static bool IsFrozen { get; private set; }

	public static event System.Action MenuFrozen;

	public static void TriggerFreeze()
	{
		if (IsFrozen)
			return;

		IsFrozen = true;
		MenuFrozen?.Invoke();
	}
}

public partial class StartButton : TextureButton
{
	private float _fadeDuration = 0.15f;

	private TextureRect _hoverOverlay;
	private TextureRect _startAnim;
	private AtlasTexture _clickAtlas;
	private Tween _hoverTween;
	private Tween _appearTween;
	private Tween _floatTween;
	private bool _isStarting;
	private float _baseY;

	private static bool _startAnimPlayed = false;

	[Export] public float FloatAmplitudePx = 6.0f;      // How many pixels up/down it floats
	[Export] public float FloatHalfPeriodSec = 1.15f;  // Slightly slower than SettingsButton

	private int _columns = 12;
	private int _totalFrames = 150;
	private int _frameWidth = 300;
	private int _frameHeight = 300;
	private int _spacing = 1;
	private double _fps = 150.0;
	private double _maxPlayDuration = 1.0;
	private float _snapAfterSec = 0.5f;
	private float _targetRotationDeg = 0f;

	public override void _Ready()
	{
		_hoverOverlay = GetNode<TextureRect>("HoverOverlay");
		_startAnim = FindStartAnim();

		if (_startAnim != null)
		{
			_startAnim.Visible = false;
			_startAnim.CustomMinimumSize = Vector2.Zero;
			_startAnim.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
			_startAnim.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
			_clickAtlas = _startAnim.Texture as AtlasTexture;
		}

		MouseEntered += OnMouseEntered;
		MouseExited += OnMouseExited;
		Pressed += OnStartPressed;

		CallDeferred(nameof(StartFloatLoop));
	}

	public override void _ExitTree()
	{
		_floatTween?.Kill();
		_hoverTween?.Kill();
		_appearTween?.Kill();
	}

	private bool IsInsideSettingsScreen()
	{
		Node n = GetParent();
		while (n != null)
		{
			if (n.Name == "SettingsScreen")
				return true;
			n = n.GetParent();
		}
		return false;
	}

	private TextureRect FindStartAnim()
	{
		Node root = Owner ?? GetTree().CurrentScene;
		return root?.FindChild("StartAnim", true, false) as TextureRect;
	}

	private void StartFloatLoop()
	{
		if (IsInsideSettingsScreen())
			return;

		_floatTween?.Kill();

		_baseY = Position.Y;
		float upY = _baseY - FloatAmplitudePx;
		float downY = _baseY + FloatAmplitudePx;
		_floatTween = CreateTween();
		_floatTween.SetLoops();
		_floatTween.SetTrans(Tween.TransitionType.Sine)
				   .SetEase(Tween.EaseType.InOut);

		_floatTween.TweenProperty(this, "position:y", upY, FloatHalfPeriodSec);
		_floatTween.TweenProperty(this, "position:y", downY, FloatHalfPeriodSec);
	}

	public void PlayAppearAnimation(float appearDuration = 0.35f)
	{
		Disabled = true;
		Modulate = new Color(Modulate.R, Modulate.G, Modulate.B, 0f);
		Visible = true;

		_appearTween?.Kill();
		_appearTween = CreateTween();
		_appearTween.SetTrans(Tween.TransitionType.Sine)
					.SetEase(Tween.EaseType.Out);
		_appearTween.TweenProperty(this, "modulate:a", 1f, appearDuration);
		_appearTween.Finished += OnAppearFinished;
	}

	private void OnAppearFinished()
	{
		if (!_isStarting)
			Disabled = false;
	}

	private void OnMouseEntered()
	{
		if (Disabled)
			return;

		AnimateAlpha(1.0f);
	}

	private void OnMouseExited()
	{
		AnimateAlpha(0.0f);
	}

	private void AnimateAlpha(float targetAlpha)
	{
		_hoverTween?.Kill();
		_hoverTween = CreateTween();
		_hoverTween.SetTrans(Tween.TransitionType.Sine)
				   .SetEase(Tween.EaseType.Out);
		_hoverTween.TweenProperty(_hoverOverlay, "modulate:a", targetAlpha, _fadeDuration);
	}

	private async void OnStartPressed()
	{
		if (_isStarting || Disabled || _startAnimPlayed || IsInsideSettingsScreen())
			return;

		_isStarting = true;
		_startAnimPlayed = true;
		Rect2 buttonRect = GetGlobalRect();
		_startAnim ??= FindStartAnim();
		if (_startAnim != null)
		{
			_startAnim.CustomMinimumSize = Vector2.Zero;
			_startAnim.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;

			Vector2 baseSize = _startAnim.Size.X > 0 && _startAnim.Size.Y > 0
				? _startAnim.Size
				: new Vector2(_frameWidth, _frameHeight);
			_startAnim.Size = baseSize;

			Vector2 startVisualSize = baseSize * _startAnim.Scale;
			_startAnim.Scale = Vector2.One;
			_startAnim.Rotation = 0f;
			_startAnim.GlobalPosition = buttonRect.Position + (buttonRect.Size - startVisualSize) * 0.5f;
			_startAnim.PivotOffset = baseSize * 0.5f;

			Vector2 viewportSize = GetViewportRect().Size;
			Vector2 screenCenterPos = (viewportSize - baseSize) * 0.5f;
			float coverScale = Mathf.Max(
				viewportSize.X / Mathf.Max(baseSize.X, 1f),
				viewportSize.Y / Mathf.Max(baseSize.Y, 1f)
			);
			Vector2 fullScreenScale = new Vector2(coverScale, coverScale);
			float targetRotationRad = Mathf.DegToRad(_targetRotationDeg);

			_clickAtlas ??= _startAnim.Texture as AtlasTexture;

			if (_clickAtlas != null)
			{
				_startAnim.Visible = true;

				double frameDelay = 1.0 / _fps;
				ulong startTimeMs = Time.GetTicksMsec();
				ulong snapTimeMs = startTimeMs + (ulong)(_snapAfterSec * 1000.0);
				ulong maxDurationMs = (ulong)(_maxPlayDuration * 1000.0);
				bool hasSnapped = false;

				for (int i = 0; i < _totalFrames; i++)
				{
					if (!IsInsideTree() || !IsInstanceValid(_startAnim))
						return;

					ulong nowMs = Time.GetTicksMsec();

					if (i > 0 && nowMs - startTimeMs >= maxDurationMs)
						break;

					if (!hasSnapped && nowMs >= snapTimeMs)
					{
						hasSnapped = true;
						_startAnim.GlobalPosition = screenCenterPos;
						_startAnim.Scale = fullScreenScale;
						_startAnim.Rotation = targetRotationRad;
					}

					int col = i % _columns;
					int row = i / _columns;

					int x = col * (_frameWidth + _spacing);
					int y = row * (_frameHeight + _spacing);

					_clickAtlas.Region = new Rect2(x, y, _frameWidth, _frameHeight);

					await ToSignal(GetTree().CreateTimer(frameDelay), SceneTreeTimer.SignalName.Timeout);
				}
				_startAnim.Visible = false;
				_startAnim.Scale = Vector2.One;
				_startAnim.Rotation = 0f;
			}
			else
			{
				GD.PrintErr("StartButton: StartAnim.Texture is not an AtlasTexture.");
			}
		}
		else
		{
			GD.PrintErr("StartButton: no node named StartAnim found in the scene.");
		}
	}
}
