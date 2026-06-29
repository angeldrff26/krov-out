using Godot;
using System;

public partial class Menuprincipal : Control
{
	private Button _btnPlay;
	private Button _btnOpciones;
	
	[Export] public AudioStream MusicaDeEsteNivel;

	[Export] public string EscenaControlPartidas { get; set; } = "res://scenes/ControlPartidas.tscn";
	[Export] public string EscenaAjustes { get; set; } = "res://scenes/ajustes.tscn";

	public override void _Ready()
	{
		GetTree().Paused = false;

		_btnPlay = GetNode<Button>("Play"); 
		_btnOpciones = GetNode<Button>("Opciones");

		var gestorAudio = GetNode<GestorAudio>("/root/GestorAudio");
		if (MusicaDeEsteNivel != null)
		{
			gestorAudio.CambiarMusica(MusicaDeEsteNivel);
		}

		_btnPlay.Pressed += OnPlayPressed;
		_btnOpciones.Pressed += OnOpcionesPressed;
	}

	private void OnPlayPressed()
	{
		if (!string.IsNullOrEmpty(EscenaControlPartidas))
		{
			GetTree().ChangeSceneToFile(EscenaControlPartidas);
		}
		else
		{
			GD.PushError("menuprincipal: No se ha asignado la ruta de EscenaControlPartidas.");
		}
	}

	private void OnOpcionesPressed()
	{
		if (!string.IsNullOrEmpty(EscenaAjustes))
		{
			GetTree().ChangeSceneToFile(EscenaAjustes);
		}
		else
		{
			GD.PushError("menuprincipal: No se ha asignado la ruta de la escena de Ajustes.");
		}
	}
}
