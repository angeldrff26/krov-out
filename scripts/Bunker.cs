using Godot;
using System;
using Godot.Collections;

public partial class Bunker : Node2D
{
	[Export] public Array<AudioStream> ListaAmbientacion;

	private GestorAudio _gestorAudio;
	private int _indiceActual = -1;

	public override void _Ready()
	{
		_gestorAudio = GetNode<GestorAudio>("/root/GestorAudio");
		_gestorAudio.OnMusicaTerminada += ReproducirSiguienteAleatorio;

		ReproducirSiguienteAleatorio();
	}

	public override void _ExitTree()
	{
		if (_gestorAudio != null)
		{
			_gestorAudio.OnMusicaTerminada -= ReproducirSiguienteAleatorio;
		}
	}

	private void ReproducirSiguienteAleatorio()
	{
		if (ListaAmbientacion == null || ListaAmbientacion.Count == 0)
			return;

		if (ListaAmbientacion.Count == 1)
		{
			_gestorAudio.CambiarMusica(ListaAmbientacion[0]);
			return;
		}

		int nuevoIndice;
		do
		{
			nuevoIndice = (int)(GD.Randi() % ListaAmbientacion.Count);
		} 
		while (nuevoIndice == _indiceActual);

		_indiceActual = nuevoIndice;
		_gestorAudio.CambiarMusica(ListaAmbientacion[_indiceActual]);
	}
}
