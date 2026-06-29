using Godot;
using System;

public partial class DeathScreen : Control
{
	private AudioStreamPlayer _muerte;

	public override void _Ready()
	{
		_muerte = GetNode<AudioStreamPlayer>("Muerte");
		_muerte.Bus = "SFX";
		_muerte.ProcessMode = ProcessModeEnum.Always;
		_muerte.Play();

		GetNode<GestorAudio>("/root/GestorAudio").CambiarMusica(null);
	}
}
