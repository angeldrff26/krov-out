using Godot;
using System;

public partial class SelectRol : Control
{
	private Button _btnAtras;
	
	// Botones de roles
	private Button _btnDeportista;
	private Button _btnPolicia;
	private Button _btnCazador;
	private Button _btnMedico;
	private Button _btnCriminal;
	private Button _btnEmpresario;

	[Export] public string EscenaControlPartidas { get; set; } = "res://scenes/ControlPartidas.tscn";
	[Export] public string EscenaJuegoMain { get; set; } = "res://scenes/main.tscn";

	public override void _Ready()
	{
		// Botón atrás existente
		_btnAtras = GetNode<Button>("Atras");
		_btnAtras.Pressed += OnAtrasPressed;

		// Vinculamos los nuevos botones de roles (Asegúrate de crearlos en el árbol de la escena)
		_btnDeportista = GetNode<Button>("Deportista");
		_btnPolicia = GetNode<Button>("Policia");
		_btnCazador = GetNode<Button>("Cazador");
		_btnMedico = GetNode<Button>("Medico");
		_btnCriminal = GetNode<Button>("Criminal");
		_btnEmpresario = GetNode<Button>("Empresario");

		// Conectamos cada botón enviando su nombre exacto de rol
		_btnDeportista.Pressed += () => SeleccionarRolYJugar("Deportista");
		_btnPolicia.Pressed += () => SeleccionarRolYJugar("Policia");
		_btnCazador.Pressed += () => SeleccionarRolYJugar("Cazador");
		_btnMedico.Pressed += () => SeleccionarRolYJugar("Medico");
		_btnCriminal.Pressed += () => SeleccionarRolYJugar("Criminal");
		_btnEmpresario.Pressed += () => SeleccionarRolYJugar("Empresario");
	}

	private void SeleccionarRolYJugar(string rol)
	{
		// Guardamos la elección en el Autoload global
		GameManager.Instance.RolSeleccionado = rol;

		// Pasamos directo a iniciar la partida (donde se ejecutará tu intro K R O V  O U T)
		if (!string.IsNullOrEmpty(EscenaJuegoMain))
		{
			GetTree().ChangeSceneToFile(EscenaJuegoMain);
		}
	}

	private void OnAtrasPressed()
	{
		if (!string.IsNullOrEmpty(EscenaControlPartidas))
		{
			GetTree().ChangeSceneToFile(EscenaControlPartidas);
		}
	}
}
