using Godot;
using System.Collections.Generic;

public partial class DialogueBox : CanvasLayer
{
	[Signal] public delegate void FinishedEventHandler();

	[ExportGroup("Speakers")]
	[Export] public DialogueSpeaker Hero { get; set; }

	[ExportGroup("Text")]
	[Export] public float CharsPerSecond { get; set; } = 40.0f;
	[Export] public string InteractAction { get; set; } = "interact";

	[ExportGroup("Layout")]
	[Export] public int ScreenMargin { get; set; } = 16;

	public bool IsOpen { get; private set; }

	private TextureRect _panel;
	private Label _name;                 // optional
	private RichTextLabel _text;
	private Label _continue;             // optional

	private Texture2D _defaultBox;
	private readonly Queue<(DialogueSpeaker who, string text)> _lines = new();

	private bool _ready;
	private bool _typing;
	private float _shown;
	private int _total;
	private float _blink;

	private T Find<T>(string nodeName, bool required) where T : Node
	{
		T node = FindChild(nodeName, true, false) as T;
		if (node == null && required)
		{
			GD.PushError($"DialogueBox: could not find a {typeof(T).Name} named '{nodeName}'. Check the node name and type in DialogueBox.tscn.");
		}
		return node;
	}

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;   // keeps working while the game is paused
		Layer = 110;

		_panel = Find<TextureRect>("Panel", true);
		_text = Find<RichTextLabel>("TextLabel", true);
		_name = Find<Label>("NameLabel", false);
		_continue = Find<Label>("Continue", false);

		if (_panel == null || _text == null)
		{
			GD.PushError("DialogueBox: scene is incomplete, dialogue is disabled until the node names are fixed.");
			SetProcess(false);
			return;
		}

		_defaultBox = _panel.Texture;
		_text.BbcodeEnabled = false;
		_text.ScrollActive = false;

		_panel.Visible = false;
		FitToScreen();
		GetViewport().SizeChanged += FitToScreen;

		_ready = true;
	}

	// ---------- public API ----------

	// Start a conversation. Lines starting with "me:" are spoken by the hero.
	// Lines without a prefix are spoken by `speaker` (or the hero if speaker is null).
	public void Say(DialogueSpeaker speaker, params string[] lines)
	{
		if (!_ready || IsOpen || lines == null || lines.Length == 0) return;

		_lines.Clear();
		foreach (string raw in lines)
		{
			DialogueSpeaker who = speaker ?? Hero;
			string text = raw;

			if (raw.StartsWith("me:"))
			{
				who = Hero;
				text = raw.Substring(3).Trim();
			}

			_lines.Enqueue((who, text));
		}

		IsOpen = true;
		GetTree().Paused = true;
		_panel.Visible = true;
		ShowNext();
	}

	public void SayAsHero(params string[] lines) => Say(Hero, lines);

	// ---------- internals ----------

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!_ready || !IsOpen || !@event.IsActionPressed(InteractAction)) return;

		GetViewport().SetInputAsHandled();

		if (_typing) FinishTyping();
		else ShowNext();
	}

	public override void _Process(double delta)
	{
		if (!_ready || !IsOpen) return;

		// FIX: keep the game paused while a dialogue is open, even if something
		// else (like the pause menu's Resume button) tries to unpause it.
		if (!GetTree().Paused) GetTree().Paused = true;

		if (_typing)
		{
			_shown += CharsPerSecond * (float)delta;
			int n = Mathf.Min((int)_shown, _total);
			_text.VisibleCharacters = n;
			if (n >= _total) FinishTyping();
		}
		else if (_continue != null)
		{
			_blink += (float)delta;
			_continue.Modulate = new Color(1, 1, 1, Mathf.Sin(_blink * 6.0f) * 0.5f + 0.5f);
		}
	}

	private void ShowNext()
	{
		if (_lines.Count == 0)
		{
			Close();
			return;
		}

		var (who, text) = _lines.Dequeue();
		ApplySpeaker(who);

		_text.Text = text;
		_total = text.Length;
		_text.VisibleCharacters = 0;
		_shown = 0.0f;
		_typing = true;
		if (_continue != null) _continue.Visible = false;
	}

	private void FinishTyping()
	{
		_typing = false;
		_text.VisibleCharacters = -1;   // show everything
		if (_continue != null) _continue.Visible = true;
		_blink = 0.0f;
	}

	private void ApplySpeaker(DialogueSpeaker who)
	{
		_panel.Texture = (who != null && who.BoxTexture != null) ? who.BoxTexture : _defaultBox;

		if (_name != null)
		{
			_name.Text = who != null ? who.DisplayName : "";
			_name.Modulate = who != null ? who.NameColor : Colors.White;
		}

		FitToScreen();
	}

	private void Close()
	{
		IsOpen = false;
		_typing = false;
		_panel.Visible = false;
		GetTree().Paused = false;
		EmitSignal(SignalName.Finished);
	}

	// Centers the box at the bottom and shrinks it if the screen is narrower than the image
	private void FitToScreen()
	{
		if (_panel == null || _panel.Texture == null) return;

		Vector2 view = GetViewport().GetVisibleRect().Size;
		Vector2 size = _panel.Texture.GetSize();

		float s = Mathf.Min(1.0f, (view.X - ScreenMargin * 2) / size.X);

		_panel.Size = size;
		_panel.Scale = Vector2.One * s;
		_panel.Position = new Vector2((view.X - size.X * s) / 2.0f, view.Y - size.Y * s - ScreenMargin);
	}
}
