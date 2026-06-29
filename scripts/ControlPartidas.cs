using Godot;
using System;
using System.Collections.Generic;

public partial class ControlPartidas : Control
{
	// Referencias a los componentes de tus nodos exactos
	private Label _lblDia1;
	private Label _lblDia2;
	private Label _lblDia3;

	// Referencias a las imágenes de tus nodos exactos
	private TextureRect _img1;
	private TextureRect _img2;
	private TextureRect _img3;

	private Button _btnPlay1;
	private Button _btnPlay2;
	private Button _btnPlay3;

	// Botones para borrar progreso (Asegúrate de añadirlos en el editor bajo cada ranura)
	private Button _btnBorrar1;
	private Button _btnBorrar2;
	private Button _btnBorrar3;
	
	private Button _btnAtras;

	// Rutas de tus texturas de impacto visual
	[Export] public string RutaImgVacia { get; set; } = "res://sprites/ui/freeimg.png"; 
	[Export] public string RutaImgGuardada { get; set; } = "res://sprites/ui/saveimg.png";

	// Rutas exactas de tus escenas
	[Export] public string EscenaMenuPrincipal { get; set; } = "res://scenes/menuprincipal.tscn";
	[Export] public string EscenaSelectRol { get; set; } = "res://scenes/select_rol.tscn";
	[Export] public string EscenaJuegoMain { get; set; } = "res://scenes/main.tscn";

	public override void _Ready()
	{
		// 1. Encontrar los nodos respetando tu jerarquía de rutas exacta
		_lblDia1 = GetNode<Label>("Ranuras/Ranura1/Dia");
		_lblDia2 = GetNode<Label>("Ranuras/Ranura2/Dia");
		_lblDia3 = GetNode<Label>("Ranuras/Ranura3/Dia");

		_img1 = GetNode<TextureRect>("Ranuras/Ranura1/ImgGuardado");
		_img2 = GetNode<TextureRect>("Ranuras/Ranura2/ImgGuardado");
		_img3 = GetNode<TextureRect>("Ranuras/Ranura3/ImgGuardado");

		_btnPlay1 = GetNode<Button>("Ranuras/Ranura1/Play1");
		_btnPlay2 = GetNode<Button>("Ranuras/Ranura2/Play2");
		_btnPlay3 = GetNode<Button>("Ranuras/Ranura3/Play3");
		
		// Vinculación de los nuevos nodos destructores
		_btnBorrar1 = GetNode<Button>("Ranuras/Ranura1/Borrar1");
		_btnBorrar2 = GetNode<Button>("Ranuras/Ranura2/Borrar2");
		_btnBorrar3 = GetNode<Button>("Ranuras/Ranura3/Borrar3");

		_btnAtras = GetNode<Button>("Atras");

		// 2. Conectar las señales de tus botones
		_btnPlay1.Pressed += () => OnPlaySlotPressed(1);
		_btnPlay2.Pressed += () => OnPlaySlotPressed(2);
		_btnPlay3.Pressed += () => OnPlaySlotPressed(3);

		_btnBorrar1.Pressed += () => OnBorrarSlotPressed(1);
		_btnBorrar2.Pressed += () => OnBorrarSlotPressed(2);
		_btnBorrar3.Pressed += () => OnBorrarSlotPressed(3);

		_btnAtras.Pressed += OnAtrasPressed;

		// 3. Inicializar la vista de las ranuras
		ActualizarTextoRanuras();
	}

	private void ActualizarTextoRanuras()
	{
		var texVacia = GD.Load<Texture2D>(RutaImgVacia);
		var texGuardada = GD.Load<Texture2D>(RutaImgGuardada);

		Color colorActivo = new Color(1f, 1f, 1f, 1f);
		Color colorApagado = new Color(1f, 1f, 1f, 0.35f);

		// Configurar dinámicamente cada bloque visual
		ConfigurarRanura(1, _lblDia1, _img1, _btnBorrar1, texGuardada, texVacia, colorActivo, colorApagado);
		ConfigurarRanura(2, _lblDia2, _img2, _btnBorrar2, texGuardada, texVacia, colorActivo, colorApagado);
		ConfigurarRanura(3, _lblDia3, _img3, _btnBorrar3, texGuardada, texVacia, colorActivo, colorApagado);
	}

	private void ConfigurarRanura(int slot, Label lbl, TextureRect img, Button btnBorrar, Texture2D save, Texture2D free, Color act, Color apag)
	{
		if (GameManager.Instance.SlotTieneDatos(slot))
		{
			lbl.Text = $"DIA {GameManager.Instance.ObtenerDiaDeSlot(slot)}";
			img.Texture = save;
			img.Modulate = act;
			btnBorrar.Visible = true; 
		}
		else
		{
			lbl.Text = "VACIO";
			img.Texture = free;
			img.Modulate = apag;
			btnBorrar.Visible = false; 
		}
	}

	private void OnPlaySlotPressed(int slot)
	{
		GameManager.Instance.SlotActivo = slot;

		if (GameManager.Instance.SlotTieneDatos(slot))
		{
			GetTree().ChangeSceneToFile(EscenaJuegoMain);
		}
		else
		{
			GetTree().ChangeSceneToFile(EscenaSelectRol);
		}
	}

	private void OnBorrarSlotPressed(int slot)
	{
		GameManager.Instance.BorrarSlot(slot);
		ActualizarTextoRanuras();
	}

	private void OnAtrasPressed()
	{
		if (!string.IsNullOrEmpty(EscenaMenuPrincipal))
		{
			GetTree().ChangeSceneToFile(EscenaMenuPrincipal);
		}
	}
}
