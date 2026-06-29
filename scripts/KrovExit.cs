using Godot;

public partial class KrovExit : Area2D
{
	[Export] public string DestinationPath = "res://scenes/bunker.tscn";

	public override void _Ready()
	{
		BodyEntered += OnPlayerEntered;
	}

	private void OnPlayerEntered(Node2D body)
	{
		if (body is not Player) return;
		GetTree().Root.GetNode<Main>("Main").CompletarExtraccion(DestinationPath);
	}
}
