using Godot;

public partial class MusicManager : Node
{
	[ExportGroup("Audio Settings")]
	[Export(PropertyHint.Range, "-60,12,0.5")] public float MusicVolumeDb { get; set; } = 0.0f;
	[Export] public string MusicBus { get; set; } = "Master";

	private AudioStreamPlayer _player;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;

		_player = GetNodeOrNull<AudioStreamPlayer>("MusicPlayer");
		if (_player == null)
		{
			_player = new AudioStreamPlayer();
			_player.Name = "MusicPlayer";
			AddChild(_player);
		}

		ApplyAudioSettings();

		if (!_player.IsConnected(AudioStreamPlayer.SignalName.Finished, Callable.From(OnTrackFinished)))
		{
			_player.Connect(AudioStreamPlayer.SignalName.Finished, Callable.From(OnTrackFinished));
		}
	}

	public void ApplyAudioSettings()
	{
		if (_player == null) return;

		_player.Bus = string.IsNullOrWhiteSpace(MusicBus) ? "Master" : MusicBus;
		_player.VolumeDb = MusicVolumeDb;
	}

	public void SetVolumeDb(float volumeDb)
	{
		MusicVolumeDb = volumeDb;
		if (_player != null)
		{
			_player.VolumeDb = MusicVolumeDb;
		}
	}

	public void PlayMusic(AudioStream track)
	{
		if (track == null)
		{
			GD.PushWarning("MusicManager: track is null.");
			return;
		}

		ApplyAudioSettings();

		if (_player.Stream == track && _player.Playing)
		{
			GD.Print("MusicManager: Already playing this track.");
			return;
		}

		_player.Stream = track;
		_player.Play();
		GD.Print($"MusicManager: Playing '{track.ResourcePath}' at {MusicVolumeDb} dB | Playing={_player.Playing}");
	}

	public void StopMusic()
	{
		_player.Stop();
		_player.Stream = null;
	}

	private void OnTrackFinished()
	{
		if (_player.Stream != null)
		{
			ApplyAudioSettings();
			_player.Play();
		}
	}
}
