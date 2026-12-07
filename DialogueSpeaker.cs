using Godot;

[GlobalClass]
public partial class DialogueSpeaker : Resource
{
	[Export] public string DisplayName { get; set; } = "???";
	[Export] public Color NameColor { get; set; } = Colors.White;

	// This character's full box image (like EcoBox1.png for the hero).
	// Leave empty to use the default empty box.
	[Export] public Texture2D BoxTexture { get; set; }
}
