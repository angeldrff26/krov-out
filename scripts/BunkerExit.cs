using Godot;

public partial class BunkerExit : Area2D
{
	[Export] public string DestinationPath = "res://scenes/krov.tscn";

	public override void _Ready()
	{
		BodyEntered += OnPlayerEntered;
	}

	private void OnPlayerEntered(Node2D body)
	{
		if (body is not Player) return;
		var main = GetTree().Root.GetNode<Main>("Main");
		if (main.EnExtraccion) return;
		main.IniciarExtraccion(DestinationPath);
	}
}
