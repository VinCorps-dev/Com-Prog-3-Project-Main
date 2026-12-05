using Godot;

public partial class SettingsButton : TextureButton
{
	private float _fadeDuration = 0.15f;

	private TextureRect _hoverOverlay;
	private Tween _hoverTween;
	private Tween _floatTween;
	private float _baseY;

	[Export] public float FloatAmplitudePx = 6.0f;
	[Export] public float FloatHalfPeriodSec = 0.95f;

	public override void _Ready()
	{
		_hoverOverlay = GetNodeOrNull<TextureRect>("HoverOverlay2")
			?? GetNodeOrNull<TextureRect>("HoverOverlay");

		MouseEntered += OnMouseEntered;
		MouseExited += OnMouseExited;

		CallDeferred(nameof(StartFloatLoop));
	}

	public override void _ExitTree()
	{
		_floatTween?.Kill();
		_hoverTween?.Kill();
	}

	private void StartFloatLoop()
	{
		_floatTween?.Kill();

		_baseY = Position.Y;
		float downY = _baseY + FloatAmplitudePx;
		float upY = _baseY - FloatAmplitudePx;
		_floatTween = CreateTween();
		_floatTween.SetLoops();
		_floatTween.SetTrans(Tween.TransitionType.Sine)
				   .SetEase(Tween.EaseType.InOut);

		_floatTween.TweenProperty(this, "position:y", downY, FloatHalfPeriodSec);
		_floatTween.TweenProperty(this, "position:y", upY, FloatHalfPeriodSec);
	}

	private void OnMouseEntered()
	{
		AnimateHoverAlpha(1.0f);
	}

	private void OnMouseExited()
	{
		AnimateHoverAlpha(0.0f);
	}

	private void AnimateHoverAlpha(float targetAlpha)
	{
		if (_hoverOverlay == null)
			return;

		_hoverTween?.Kill();
		_hoverTween = CreateTween();
		_hoverTween.SetTrans(Tween.TransitionType.Sine)
				   .SetEase(Tween.EaseType.Out);
		_hoverTween.TweenProperty(_hoverOverlay, "modulate:a", targetAlpha, _fadeDuration);
	}
}
