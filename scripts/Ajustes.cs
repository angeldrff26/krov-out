using Godot;
using System;

public partial class Ajustes : Control
{
	private HSlider _sliderMaster;
	private HSlider _sliderMusica;
	private HSlider _sliderSFX;
	private HSlider _sliderAmbientacion;
	private Button _btnVolver;

	[Export] public string EscenaMenuPrincipal { get; set; } = "res://scenes/Menuprincipal.tscn"; 

	public override void _Ready()
	{
		_sliderMaster = GetNode<HSlider>("SliderMaster");
		_sliderMusica = GetNode<HSlider>("SliderMusica");
		_sliderSFX = GetNode<HSlider>("SliderSFX");
		_sliderAmbientacion = GetNode<HSlider>("SliderAmbientacion");
		_btnVolver = GetNode<Button>("BtnVolver");

		_sliderMaster.Value = GetBusVolumeLinear("Master");
		_sliderMusica.Value = GetBusVolumeLinear("Musica");
		_sliderSFX.Value = GetBusVolumeLinear("SFX");
		_sliderAmbientacion.Value = GetBusVolumeLinear("Ambientacion");

		_sliderMaster.ValueChanged += (value) => SetBusVolumeLinear("Master", (float)value);
		_sliderMusica.ValueChanged += (value) => SetBusVolumeLinear("Musica", (float)value);
		_sliderSFX.ValueChanged += (value) => SetBusVolumeLinear("SFX", (float)value);
		_sliderAmbientacion.ValueChanged += (value) => SetBusVolumeLinear("Ambientacion", (float)value);

		_btnVolver.Pressed += OnVolverPressed;
	}

	private void SetBusVolumeLinear(string busName, float linearValue)
	{
		int busIndex = AudioServer.GetBusIndex(busName);
		if (busIndex != -1)
		{
			float dbValue = Mathf.LinearToDb(linearValue);
			AudioServer.SetBusVolumeDb(busIndex, dbValue);
			AudioServer.SetBusMute(busIndex, linearValue <= 0.0001f);
		}
		else
		{
			GD.PushError($"Ajustes: No se encontró el Bus de audio llamado '{busName}'.");
		}
	}

	private float GetBusVolumeLinear(string busName)
	{
		int busIndex = AudioServer.GetBusIndex(busName);
		if (busIndex != -1)
		{
			if (AudioServer.IsBusMute(busIndex)) return 0f;
			return Mathf.DbToLinear(AudioServer.GetBusVolumeDb(busIndex));
		}
		return 1.0f;
	}

	private void OnVolverPressed()
	{
		if (!string.IsNullOrEmpty(EscenaMenuPrincipal))
		{
			GetTree().ChangeSceneToFile(EscenaMenuPrincipal);
		}
		else
		{
			GD.PushError("Ajustes: No se ha asignado la ruta de EscenaMenuPrincipal.");
		}
	}
}
