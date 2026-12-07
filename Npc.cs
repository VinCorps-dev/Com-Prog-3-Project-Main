using Godot;

public partial class Npc : Area2D
{
	[Export] public DialogueSpeaker Speaker { get; set; }
	[Export] public string[] Lines { get; set; } = { "Hello there!" };

	// Optional: set the NPC's picture from the Inspector without opening the scene
	[Export] public Texture2D SpriteTexture { get; set; }

	private bool _inRange;
	private CanvasItem _prompt;
	private DialogueBox _dialogue;

	public override void _Ready()
	{
		_dialogue = GetNodeOrNull<DialogueBox>("/root/Dialogue")
			?? GetNodeOrNull<DialogueBox>("/root/DialogueBox");

		if (_dialogue == null)
		{
			GD.PushError("Npc: dialogue box not found. Add DialogueBox.tscn as an autoload named 'Dialogue' (Project Settings > Globals).");
		}

		_prompt = GetNodeOrNull<CanvasItem>("Prompt");

		if (SpriteTexture != null)
		{
			Sprite2D sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
			if (sprite != null) sprite.Texture = SpriteTexture;
		}

		BodyEntered += OnBodyEntered;
		BodyExited += OnBodyExited;

		if (_dialogue != null) _dialogue.Finished += UpdatePrompt;

		UpdatePrompt();
	}

	public override void _ExitTree()
	{
		if (_dialogue != null) _dialogue.Finished -= UpdatePrompt;
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (_dialogue == null || !_inRange || _dialogue.IsOpen) return;
		if (!@event.IsActionPressed("interact")) return;

		GetViewport().SetInputAsHandled();
		Interact();
	}

	public void Interact()
	{
		if (_dialogue == null) return;

		if (_prompt != null) _prompt.Visible = false;
		_dialogue.Say(Speaker, Lines);
	}

	private void OnBodyEntered(Node2D body)
	{
		if (body is not Player) return;
		_inRange = true;
		UpdatePrompt();
	}

	private void OnBodyExited(Node2D body)
	{
		if (body is not Player) return;
		_inRange = false;
		UpdatePrompt();
	}

	private void UpdatePrompt()
	{
		if (_prompt == null) return;
		_prompt.Visible = _inRange && _dialogue != null && !_dialogue.IsOpen;
	}
}
