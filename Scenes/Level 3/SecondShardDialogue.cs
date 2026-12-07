using Godot;

public partial class SecondShardDialogue : Node
{
	[Export] public DialogueSpeaker Speaker { get; set; }
	[Export] public string[] Lines { get; set; } = { };

	private bool _alreadyPlayed = false;

	public override void _Process(double delta)
	{
		if (_alreadyPlayed) return;

		if (ShardProgress.Count == 2)
		{
			DialogueBox dialogue = GetNodeOrNull<DialogueBox>("/root/Dialogue");
			if (dialogue == null || dialogue.IsOpen) return;

			_alreadyPlayed = true;
			dialogue.Say(Speaker, Lines);
		}
	}
}
