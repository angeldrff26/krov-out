using Godot;
using System.Collections.Generic;

public partial class LootContainer : Area2D
{
	[Export] public ContainerResource Data;
	[Export] public bool Reopenable = false; // si true, se puede vaciar más de una vez
	[Export] public Godot.Collections.Array<AudioStream> SonidosApertura;

	private AudioStreamPlayer _reproductorAudio;
	private bool           _opened   = false;
	private List<ItemData> _lastLoot = new();

	private bool _procesandoInteraccion = false;

	private ShaderMaterial _materialBorde;

	private static Shader _shaderBorde;

	// Las señales usan LootContainer como tipo en lugar de Container (nombre reservado de Godot).
	[Signal] public delegate void ContainerOpenedEventHandler(LootContainer container);
	[Signal] public delegate void ContainerLockedEventHandler(string requiredKeyID);

	public override void _Ready()
	{

		if (_shaderBorde == null)
		{
			_shaderBorde = GD.Load<Shader>("res://shaders/Borde.gdshader");
			if (_shaderBorde == null)
				GD.PushWarning("LootContainer: No se pudo cargar 'res://shaders/Borde.gdshader'. El borde visual estará desactivado.");
		}

		if (Data == null)
		{
			GD.PushWarning($"LootContainer '{Name}': Data (ContainerResource) no asignado. Desactivando.");
			SetProcess(false);
			SetPhysicsProcess(false);
			// Conectamos igual para que OnBodyEntered/Exited limpien al jugador si se acerca.
			// (sin Data no hay loot, pero el jugador no debe quedar "atrapado" con _nearbyContainer sucio)
			BodyEntered += OnBodyEntered;
			BodyExited  += OnBodyExited;
			return;
		}

		// Crear el ShaderMaterial UNA sola vez aquí y reutilizarlo.
		// Solo lo creamos si el shader cargó bien.
		if (_shaderBorde != null)
		{
			_materialBorde        = new ShaderMaterial();
			_materialBorde.Shader = _shaderBorde;
		}

		// Asignar textura al Sprite2D si Data trae una.
		var sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		if (sprite != null && Data.Sprite != null)
			sprite.Texture = Data.Sprite;

		// Conectar señales de proximidad para HUD y borde visual.
		BodyEntered += OnBodyEntered;
		BodyExited  += OnBodyExited;
		_reproductorAudio = new AudioStreamPlayer();
		AddChild(_reproductorAudio);
		_reproductorAudio.Bus = "SFX";
	}

	// ── Interacción ──────────────────────────────────────────────────

	public void TryOpen(PlayerInventory inventory)
	{
		// Salida temprana: sin datos o interacción ya en curso.
		if (Data == null || _procesandoInteraccion) return;

		// Si ya fue abierto y no es reabribile, solo informamos al HUD.
		if (_opened && !Reopenable)
		{
			ShowHudText("(vacío)");
			return;
		}

		_procesandoInteraccion = true;

		try
		{
			bool requiereLlave = !string.IsNullOrEmpty(Data.RequiredKeyID);

			// ── Verificar llave ───────────────────────────────────────
			if (requiereLlave)
			{
				ItemData key = inventory.FindFirst(Data.RequiredKeyID);
				if (key == null)
				{
					// Contenedor bloqueado: emitir señal y avisar al jugador.
					EmitSignal(SignalName.ContainerLocked, Data.RequiredKeyID);
					ShowHudText($"Bloqueado — necesitas: {Data.RequiredKeyID}");
					return; // 'finally' se ejecuta igual al salir por aquí.
				}
				// Llave encontrada: consumirla antes de abrir.
				inventory.RemoveItem(key);
			}

			_opened = true;

			// LÍNEAS DE AUDIO CORREGIDAS: Suena aquí, cuando el cofre se abre de verdad (tenga llave o no)
			if (SonidosApertura != null && SonidosApertura.Count > 0)
			{
				int indiceAleatorio = (int)(GD.Randi() % SonidosApertura.Count);
				_reproductorAudio.Stream = SonidosApertura[indiceAleatorio];
				_reproductorAudio.PitchScale = (float)GD.RandRange(0.95, 1.05);
				_reproductorAudio.Play();
			}

			// ── Sistema de filtrado y capeo de loot ───────────────────
			var mainNode     = GetTree().Root.GetNodeOrNull<Main>("Main");
			var armasVetadas = mainNode?.ArmasLooteadasEnEstaExtraccion;

			List<ItemData> rawLoot = new();
			int intentos = 0;

			// Hasta 5 intentos para obtener loot no vetado.
			while (intentos < 5)
			{
				intentos++;
				rawLoot = Data.RollLoot() ?? new List<ItemData>();

				// Quitar armas que ya fueron looteadas en esta extracción.
				if (armasVetadas != null && rawLoot.Count > 0)
					rawLoot.RemoveAll(item => item is WeaponResource && armasVetadas.Contains(item.ItemID));

				// Si obtuvimos algo, o si no era de llave (contenedor normal vacío es válido), salimos.
				if (rawLoot.Count > 0 || !requiereLlave)
					break;
			}

			// Último intento sin filtro si era de llave y salió todo vetado.
			if (rawLoot.Count == 0 && requiereLlave)
				rawLoot = Data.RollLoot() ?? new List<ItemData>();

			// ── Deduplicar y capear a 3 objetos ──────────────────────
			List<ItemData> filteredLoot        = new();
			HashSet<string> tiposDeObjetoUnicos = new();

			foreach (var item in rawLoot)
			{
				if (item == null) continue;

				// Saltar duplicados por ItemID.
				if (tiposDeObjetoUnicos.Contains(item.ItemID)) continue;

				tiposDeObjetoUnicos.Add(item.ItemID);
				filteredLoot.Add(item);

				// Registrar arma como looteada para vetarla en otros containers de esta extracción.
				if (item is WeaponResource && armasVetadas != null && !armasVetadas.Contains(item.ItemID))
					armasVetadas.Add(item.ItemID);

				// Máximo 3 objetos por apertura.
				if (filteredLoot.Count >= 3) break;
			}

			_lastLoot = filteredLoot;

			// ── Entregar loot al jugador ──────────────────────────────
			if (_lastLoot.Count == 0)
			{
				ShowHudText("(vacío)");
			}
			else
			{
				foreach (var item in _lastLoot)
					inventory.AddItem(item);

				ShowHudText($"Recogido: {_lastLoot.Count} objeto(s)");
			}

			// ── Limpiar borde visual al abrir ─────────────────────────
			var spriteNormal = GetNodeOrNull<Sprite2D>("Sprite2D");
			if (spriteNormal != null) spriteNormal.Material = null;

			var openedSprite = GetNodeOrNull<Sprite2D>("OpenedSprite");
			if (openedSprite != null) openedSprite.Material = null;

			// ── Cambiar apariencia a "abierto" ────────────────────────
			EmitSignal(SignalName.ContainerOpened, this);

			if (openedSprite != null)
			{
				GetNodeOrNull<Sprite2D>("Sprite2D")?.Hide();
				openedSprite.Show();
			}
		}
		finally
		{
			// Siempre se desactiva el candado de interacción al salir, pase lo que pase.
			_procesandoInteraccion = false;
		}
	}

	public List<ItemData> GetLastLoot() => _lastLoot;
	public bool IsOpened()              => _opened;

	// ── Proximidad → HUD y borde visual ──────────────────────────────

	private void OnBodyEntered(Node2D body)
	{
		if (body is not Player player) return;
		// Registrar proximidad de forma inmediata (seguro desde física)
		player.SetNearbyContainer(this);
		// Toda manipulación de materiales y árbol de escena va a CallDeferred
		// para ejecutarse en el hilo principal, no en el hilo de física.
		CallDeferred(MethodName.AplicarVisualEntrada);
	}

	private void AplicarVisualEntrada()
	{
		// Aplicar borde solo si el shader cargó bien Y hay un sprite en este container.
		if (_materialBorde != null)
		{
			Color colorBorde = (_opened && !Reopenable)
				? new Color(0.82f, 0.80f, 0.74f)
				: new Color(0.72f, 0.62f, 0.38f);

			_materialBorde.SetShaderParameter("line_color",     colorBorde);
			_materialBorde.SetShaderParameter("line_thickness", 1.0f);

			var sprite = GetNodeOrNull<Sprite2D>("Sprite2D") ?? GetNodeOrNull<Sprite2D>("OpenedSprite");
			if (sprite != null)
				sprite.Material = _materialBorde;
		}

		string label = (_opened && !Reopenable)
			? $"{Data?.ContainerName ?? "Contenedor"} (vacío)"
			: $"[E] Abrir {Data?.ContainerName ?? "Contenedor"}";

		GetHUD()?.SetActionText(label);
	}

	private void OnBodyExited(Node2D body)
	{
		if (body is not Player player) return;
		player.ClearNearbyContainer();
		CallDeferred(MethodName.AplicarVisualSalida);
	}

	private void AplicarVisualSalida()
	{
		GetHUD()?.SetActionText("");

		var sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		if (sprite != null) sprite.Material = null;

		var openedSprite = GetNodeOrNull<Sprite2D>("OpenedSprite");
		if (openedSprite != null) openedSprite.Material = null;
	}

	// ── Helpers ──────────────────────────────────────────────────────

	private void ShowHudText(string text)
	{
		GetHUD()?.SetActionText(text);
	}

	private HUD GetHUD()
	{
		return GetTree().Root.GetNodeOrNull<Main>("Main")
			?.GetNodeOrNull<HUD>("HUD");
	}
}
