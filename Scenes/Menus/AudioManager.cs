using Godot;
using System.Collections.Generic;

public partial class AudioManager : Node
{
	public static AudioManager Instance { get; private set; }

	[ExportGroup("Players & Pool")]
	[Export] public AudioStreamPlayer BgmPlayer { get; set; }
	[Export] public int SfxPoolSize { get; set; } = 10;

	[ExportGroup("BGM")]
	[Export] public AudioStream MenuBgm { get; set; }
	[Export] public float MenuBgmVolumeDb { get; set; } = 0.0f;

	[ExportGroup("Player SFX")]
	[Export] public AudioStream PlayerJumpSfx { get; set; }
	[Export] public AudioStream PlayerDashSfx { get; set; }
	[Export] public AudioStream PlayerHitSfx { get; set; }

	[ExportGroup("Boss SFX")]
	[Export] public AudioStream BossDashSfx { get; set; }

	private readonly List<AudioStreamPlayer> _sfxPlayers = new();
	private readonly Dictionary<AudioStream, float> _bgmPositions = new();
	private int _nextSfxIndex = 0;

	public override void _EnterTree()
	{
		Instance = this;
		ProcessMode = ProcessModeEnum.Always;
	}

	public override void _Ready()
	{
		if (BgmPlayer == null)
		{
			BgmPlayer = GetNodeOrNull<AudioStreamPlayer>("BgmPlayer") ?? new AudioStreamPlayer { Name = "BgmPlayer" };
			if (BgmPlayer.GetParent() == null)
				AddChild(BgmPlayer);
		}

		BgmPlayer.ProcessMode = ProcessModeEnum.Always;
		if (AudioServer.GetBusIndex("BGM") >= 0)
			BgmPlayer.Bus = "BGM";

		Node poolParent = GetNodeOrNull("SfxPool") ?? this;
		_sfxPlayers.Clear();

		foreach (Node child in poolParent.GetChildren())
		{
			if (child is AudioStreamPlayer existing)
			{
				existing.ProcessMode = ProcessModeEnum.Always;
				if (AudioServer.GetBusIndex("SFX") >= 0)
					existing.Bus = "SFX";
				_sfxPlayers.Add(existing);
			}
		}

		int needed = Mathf.Max(0, SfxPoolSize - _sfxPlayers.Count);
		for (int i = 0; i < needed; i++)
		{
			var player = new AudioStreamPlayer
			{
				Bus = AudioServer.GetBusIndex("SFX") >= 0 ? "SFX" : "Master",
				ProcessMode = ProcessModeEnum.Always
			};
			poolParent.AddChild(player);
			_sfxPlayers.Add(player);
		}
	}

	public void PlayMenuBgm()
	{
		if (MenuBgm != null)
		{
			PlayBgm(MenuBgm, MenuBgmVolumeDb);
		}
	}

	public void PlayBgm(AudioStream stream, float volumeDb = 0.0f, bool restart = false)
	{
		StopStraySceneMusic(GetTree()?.CurrentScene);

		if (stream == null || BgmPlayer == null) return;

		if (BgmPlayer.Stream == stream && BgmPlayer.Playing && !restart)
		{
			BgmPlayer.VolumeDb = volumeDb;
			return;
		}

		if (BgmPlayer.Stream != null && BgmPlayer.Playing)
		{
			_bgmPositions[BgmPlayer.Stream] = BgmPlayer.GetPlaybackPosition();
		}

		if (restart)
		{
			_bgmPositions.Remove(stream);
		}

		BgmPlayer.Stream = stream;
		BgmPlayer.VolumeDb = volumeDb;

		float resumePos = (!restart && _bgmPositions.TryGetValue(stream, out float savedPos))
			? savedPos
			: 0.0f;

		BgmPlayer.Play(resumePos);
	}

	public void StopBgm()
	{
		if (BgmPlayer != null && BgmPlayer.Stream != null && BgmPlayer.Playing)
		{
			_bgmPositions[BgmPlayer.Stream] = BgmPlayer.GetPlaybackPosition();
		}

		BgmPlayer?.Stop();
		StopStraySceneMusic(GetTree()?.CurrentScene);
	}

	private void StopStraySceneMusic(Node node)
	{
		if (node == null) return;

		if (node is AudioStreamPlayer asp && asp != BgmPlayer && !_sfxPlayers.Contains(asp))
		{
			asp.Stop();
		}
		else if (node is AudioStreamPlayer2D asp2d)
		{
			asp2d.Stop();
		}

		foreach (Node child in node.GetChildren())
		{
			StopStraySceneMusic(child);
		}
	}

	public void PlaySfx(AudioStream stream, float pitchVariance = 0.0f, float volumeDb = 0.0f)
	{
		if (stream == null || _sfxPlayers.Count == 0) return;

		AudioStreamPlayer player = _sfxPlayers[_nextSfxIndex];
		_nextSfxIndex = (_nextSfxIndex + 1) % _sfxPlayers.Count;

		player.Stream = stream;
		player.VolumeDb = volumeDb;
		player.PitchScale = pitchVariance > 0.0f
			? (float)GD.RandRange(1.0 - pitchVariance, 1.0 + pitchVariance)
			: 1.0f;
		player.Play();
	}

	public void PlayPlayerJump() => PlaySfx(PlayerJumpSfx, 0.05f);
	public void PlayPlayerDash() => PlaySfx(PlayerDashSfx, 0.04f);
	public void PlayPlayerHit() => PlaySfx(PlayerHitSfx, 0.03f);
	public void PlayBossDash() => PlaySfx(BossDashSfx, 0.04f);

	public void SetBusVolumeLinear(string busName, float linearValue)
	{
		int idx = AudioServer.GetBusIndex(busName);
		if (idx < 0) return;

		AudioServer.SetBusMute(idx, linearValue <= 0.001f);
		AudioServer.SetBusVolumeDb(idx, Mathf.LinearToDb(Mathf.Max(linearValue, 0.0001f)));
	}
}
