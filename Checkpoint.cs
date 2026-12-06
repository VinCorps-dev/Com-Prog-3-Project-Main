using Godot;

public partial class Checkpoint : Area2D
{
	[Export] public int HeartsToRestore { get; set; } = 3;

	private bool _respawnSet = false;
	private bool _healUsed = false;

	public override void _Ready()
	{
		BodyEntered += OnBodyEntered;
	}

	private void OnBodyEntered(Node2D body)
	{
		if (body is not Player player)
			return;

		// Set respawn position on first contact
		if (!_respawnSet)
		{
			player.RespawnPosition = GlobalPosition;
			_respawnSet = true;
			GD.Print("SUCCESS: Respawn position set to: ", GlobalPosition);
		}

		// Only spend the heal if health is below max and hasn't been used yet
		if (!_healUsed && player.Health < player.MaxHealth)
		{
			player.Heal(HeartsToRestore);
			_healUsed = true;
		}
	}
}
