using Godot;

public partial class LevelMusic : Node
{
	[Export] public AudioStream LevelTrack { get; set; }
	[Export] public float VolumeDb { get; set; } = 0.0f;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;

		AudioManager audio = AudioManager.Instance ?? GetNodeOrNull<AudioManager>("/root/AudioManager");
		if (audio == null)
		{
			GD.PushError("LevelMusic: Autoload 'AudioManager' not found.");
			return;
		}

		if (LevelTrack == null)
			return;

		audio.PlayBgm(LevelTrack, VolumeDb);
	}
}
