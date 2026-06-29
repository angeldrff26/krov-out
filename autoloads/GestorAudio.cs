using Godot;
using System;

public partial class GestorAudio : Node
{
	private AudioStreamPlayer _reproductorMusica;
	private Tween _tweenVolumen;

	public Action OnMusicaTerminada;

	public override void _Ready()
	{
		_reproductorMusica = new AudioStreamPlayer();
		AddChild(_reproductorMusica); 
		_reproductorMusica.Bus = "Musica"; 
		_reproductorMusica.Finished += () => OnMusicaTerminada?.Invoke();
	}

	public void CambiarMusica(AudioStream nuevaMusica)
	{
		if (nuevaMusica == null)
		{
			if (_reproductorMusica != null && _reproductorMusica.Playing)
			{
				if (_tweenVolumen != null && _tweenVolumen.IsValid())
					_tweenVolumen.Kill();

				_tweenVolumen = CreateTween();
				_tweenVolumen.TweenProperty(_reproductorMusica, "volume_db", -60.0f, 0.4f);
				_tweenVolumen.TweenCallback(Callable.From(() => {
					_reproductorMusica.Stop();
				}));
			}
			return;
		}

		if (_reproductorMusica.Stream == nuevaMusica && _reproductorMusica.Playing)
			return;

		if (_tweenVolumen != null && _tweenVolumen.IsValid())
			_tweenVolumen.Kill();

		_tweenVolumen = CreateTween();
		
		_tweenVolumen.TweenProperty(_reproductorMusica, "volume_db", -60.0f, 0.4f);
		_tweenVolumen.TweenCallback(Callable.From(() => {
			_reproductorMusica.Stream = nuevaMusica;
			_reproductorMusica.Play();
		}));
		_tweenVolumen.TweenProperty(_reproductorMusica, "volume_db", 0.0f, 0.4f);
	}
}
