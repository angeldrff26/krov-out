using Godot;
using System;
using System.Collections.Generic;

public partial class Main : Node
{
	private Node2D _currentMap;
	private Player _player;
	private HUD    _hud;

	public bool EnExtraccion { get; private set; } = false;
	public int  DiaActual    { get; private set; } = 0;
	private bool _cargando   = false;

	private bool _sistemaInicializado = false;
	
	private Dictionary<string, string> _itemRegistry = new();
	[Export] public string CarpetaDeItems { get; set; } = "res://diccionarios/items/";

	public List<string> ArmasLooteadasEnEstaExtraccion { get; private set; } = new();

	public override void _Ready()
	{
		_currentMap = GetNode<Node2D>("CurrentMap");
		_player     = GetNode<Player>("Player");
		_hud        = GetNode<HUD>("HUD");
		
		GetNode<GestorAudio>("/root/GestorAudio").CambiarMusica(null);

		if (_hud != null)
			_hud.TimerAgotado += IniciarContaminacion;

		RegistrarItemsAutomaticamente(CarpetaDeItems);

		CallDeferred(MethodName.IniciarJuego);
	}

	public void CargarMapa(string path)
	{
		foreach (Node n in _currentMap.GetChildren()) n.QueueFree();
		var escena = GD.Load<PackedScene>(path).Instantiate<Node2D>();
		_currentMap.AddChild(escena);
		var spawn = escena.GetNodeOrNull<Marker2D>("SpawnPoint");
		if (spawn != null) _player.GlobalPosition = spawn.GlobalPosition;

		if (path.Contains("bunker"))
		{
			_player.GetNodeOrNull<HealthComponent>("HealthComponent")?.RestaurarVida();

			// No guardamos inmediatamente en el mismo frame del cambio de escena.
			if (_sistemaInicializado)
			{
				CallDeferred(MethodName.EjecutarGuardadoPostCarga);
			}
		}

		_cargando = false;
	}

	private async void EjecutarGuardadoPostCarga()
	{
		// Esperamos 2 frames de física para que el PlayerInventory recupere sus recursos
		await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
		await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
		EjecutarGuardadoAutomatico();
	}

	// ════════════════════════════════════════════════════════════════════════════
	//  INICIO DE JUEGO
	// ════════════════════════════════════════════════════════════════════════════

	private async void IniciarJuego()
	{
		_sistemaInicializado = false;

		var canvas = CrearCanvasOverlay(out var overlay);
		overlay.Color = new Color(0, 0, 0, 1);
		AddChild(canvas);
		_player.SetProcessMode(ProcessModeEnum.Disabled);

		if (GameManager.Instance != null &&
			GameManager.Instance.SlotTieneDatos(GameManager.Instance.SlotActivo))
		{
			SaveData save = GameManager.Instance.CargarPartida();
			if (save != null)
			{
				DiaActual = save.Dia;
				GameManager.Instance.RolSeleccionado = save.Rol;
				PlayerWallet.Instance.Pagar(save.Dinero - PlayerWallet.Instance.Dinero);
				var restoredStorages = new Dictionary<string, List<ItemData>>();
				foreach (var kvp in save.Storages)
				{
					var list = new List<ItemData>();
					foreach (var path in kvp.Value)
					{
						// Reutiliza tu lógica de carga de items (similar a AplicarDatosAlInventario)
						var item = CargarItemDesdePathOId(path); 
						if (item != null) list.Add(item);
					}
					restoredStorages[kvp.Key] = list;
				}
				StorageManager.Instance.SetAllStorages(restoredStorages);

				if (_player?.Stats != null)
					_player.Stats.Racha = save.Racha;

				AplicarDatosAlInventario(save);

				GD.Print($"[CARGA COMPLETA] Datos asignados al inventario. Continuando Día: {DiaActual}");
			}
		}

		if (_player?.Stats != null)
			AplicarStatsDeRol(_player.Stats);

		// ── Visual de inicio "K R O V  O U T" ────────────────────────────────
		var labelImpacto = new Label();
		labelImpacto.Text = "K R O V    O U T";
		labelImpacto.AddThemeFontOverride("font", ResourceLoader.Load<Font>("res://fonts/m5x7.ttf"));
		labelImpacto.AddThemeFontSizeOverride("font_size", 48);
		labelImpacto.AddThemeColorOverride("font_color", new Color(0.72f, 0.62f, 0.32f, 1f));
		labelImpacto.HorizontalAlignment = HorizontalAlignment.Center;
		labelImpacto.VerticalAlignment   = VerticalAlignment.Center;
		labelImpacto.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		canvas.AddChild(labelImpacto);

		labelImpacto.Modulate = new Color(1, 1, 1, 0);
		var tTexto = CreateTween();
		tTexto.TweenProperty(labelImpacto, "modulate", Colors.White, 0.8f);

		CargarMapa("res://scenes/bunker.tscn");

		await ToSignal(GetTree().CreateTimer(1.5f), Timer.SignalName.Timeout);

		var tTextoOut = CreateTween();
		tTextoOut.TweenProperty(labelImpacto, "modulate", new Color(1, 1, 1, 0), 0.4f);
		await ToSignal(tTextoOut, Tween.SignalName.Finished);
		labelImpacto.QueueFree();

		await FadeOverlay(overlay, 1f, 0f, 0.6f);

		canvas.QueueFree();
		_player.SetProcessMode(ProcessModeEnum.Always);

		_sistemaInicializado = true;
	}

	private ItemData CargarItemDesdePathOId(string r)
	{
		if (r.StartsWith("res://") && ResourceLoader.Exists(r))
		{
			var itemRes = GD.Load<ItemData>(r);
			if (itemRes != null) 
			{ 
				return (ItemData)itemRes.Duplicate(); 
			}
		}
		// 2. Si no es ruta, buscamos en nuestro registro de IDs
		else if (_itemRegistry.TryGetValue(r, out string pathEnRegistro))
		{
			var itemBase = GD.Load<ItemData>(pathEnRegistro);
			if (itemBase != null)
			{
				return (ItemData)itemBase.Duplicate();
			}
		}
		
		GD.PrintErr($"[ERROR CARGA] No se pudo encontrar el ítem: {r}");
		return null;
	}
	// ════════════════════════════════════════════════════════════════════════════
	//  CARGA DE INVENTARIO DESDE SaveData
	// ════════════════════════════════════════════════════════════════════════════

	private void AplicarDatosAlInventario(SaveData save)
	{
		if (_player?.Inventory == null) return;
		var inv = _player.Inventory;
		inv.LimpiarSesion(); 

		var itemsMochila = inv.GetAllItems();

		foreach (string r in save.Mochila)
		{
			var item = CargarItemDesdePathOId(r);
			if (item != null)
			{
				itemsMochila.Add(item);
			}
		}

		inv.EmitInventoryChanged();
		GD.Print($"[CARGA] Inventario cargado con {itemsMochila.Count} items.");
	}

	private void AplicarStatsDeRol(MercenaryStats stats)
	{
		if (stats == null || GameManager.Instance == null) return;
		string rol = GameManager.Instance.RolSeleccionado;
		switch (rol)
		{
			case "Deportista": stats.VelocidadSprint += 10f; stats.VelocidadBase += 10f; break;
			case "Policia":    stats.Punteria += 0.2f; stats.Tecnica += 0.5f; break;
			case "Cazador":    stats.Punteria += 0.7f; break;
			case "Medico":     stats.Medicina += 1.5f; break;
			case "Criminal":   stats.Punteria += 0.2f; stats.ProtGolpes += 0.5f; break;
			case "Empresario": stats.Regateo  += 1.25f; break;
		}
	}

	// ════════════════════════════════════════════════════════════════════════════
	//  GUARDADO AUTOMÁTICO
	// ════════════════════════════════════════════════════════════════════════════

	public void EjecutarGuardadoAutomatico()
	{
		if (_player?.Inventory == null || _player.Stats == null)
		{
			GD.PrintErr("[Main] No se puede guardar: referencias del jugador nulas.");
			return;
		}

		var inv  = _player.Inventory;
		var save = new SaveData
		{
			Dia    = DiaActual,
			Racha  = _player.Stats.Racha,
			Rol    = GameManager.Instance?.RolSeleccionado ?? "Civil",
			Dinero = PlayerWallet.Instance?.Dinero ?? 0
		};

		foreach (var kvp in StorageManager.Instance.GetAllStorages())
			{
				var itemsPaths = new List<string>();
				foreach (var item in kvp.Value)
					itemsPaths.Add(!string.IsNullOrWhiteSpace(item.ResourcePath) ? item.ResourcePath : item.ItemID);
				
				save.Storages[kvp.Key] = itemsPaths;
			}
		// 1. Mochila (lista unificada de almacenamiento plano)
		foreach (var item in inv.ObtenerItemsMochila())
		{
			if (item == null) continue;

			// Priorizamos el ResourcePath si existe, si no, usamos el ItemID que deberías tener en tu clase ItemData
			string idAGuardar = !string.IsNullOrWhiteSpace(item.ResourcePath) ? item.ResourcePath : item.ItemID;

			if (!string.IsNullOrWhiteSpace(idAGuardar))
			{
				save.Mochila.Add(idAGuardar);
			}
			else
			{
				GD.PrintErr($"[ERROR] El item {item} no tiene ni ResourcePath ni ItemID. No se puede guardar.");
			}
		}

		// 2. Armas equipadas — Mapea el array completo respetando su estructura interna
		if (inv.EquippedWeapons != null)
		{
			foreach (var w in inv.EquippedWeapons)
			{
				save.Armas.Add(w != null && !string.IsNullOrWhiteSpace(w.ResourcePath)
					? w.ResourcePath : string.Empty);
			}
		}

		// 3. Ropa equipada
		if (inv.EquippedClothing != null)
			foreach (var kvp in inv.EquippedClothing)
				if (kvp.Value != null && !string.IsNullOrWhiteSpace(kvp.Value.ResourcePath))
					save.Ropa[kvp.Key.ToString()] = kvp.Value.ResourcePath;

		// GUARD DE SEGURIDAD CONTRA CORRUPCIÓN: Solo bloqueamos si la mochila está totalmente vacía
		// y no se registran armas en ninguna ranura de equipo.
		bool mochilaVacia = save.Mochila.Count == 0;
		bool armasVacias  = true;
		if (inv.EquippedWeapons != null)
		{
			foreach (var w in inv.EquippedWeapons)
				if (w != null) { armasVacias = false; break; }
		}

		bool storagesVacios = true;
		foreach (var kvp in StorageManager.Instance.GetAllStorages())
			if (kvp.Value.Count > 0) { storagesVacios = false; break; }

		if (mochilaVacia && armasVacias && storagesVacios &&
			GameManager.Instance != null &&
			GameManager.Instance.SlotTieneDatos(GameManager.Instance.SlotActivo))
		{
			int diaGuardado = GameManager.Instance.ObtenerDiaDeSlot(GameManager.Instance.SlotActivo);
			if (diaGuardado > 0)
			{
				GD.Print("[AUTO-GUARDADO] Guard activado: almacenamiento vacío pero el slot registra progreso previo. No se sobreescribe.");
				return;
			}
		}

		GameManager.Instance?.GuardarPartida(save);

		GD.Print($"[AUTO-GUARDADO KROV OUT] Slot {GameManager.Instance?.SlotActivo}. " +
				 $"Mochila: {save.Mochila.Count} | Armas: {save.Armas.FindAll(a => !string.IsNullOrEmpty(a)).Count}");
	}
	
	private void RegistrarItemsAutomaticamente(string path, int depth = 0)
	{
		if (depth > 8) return; // tope de seguridad anti-recursión infinita

		using var dir = DirAccess.Open(path);
		if (dir == null) return;

		dir.ListDirBegin();
		var entries = new System.Collections.Generic.List<(string name, bool isDir)>();
		string fileName = dir.GetNext();
		while (fileName != "")
		{
			// DirAccess en Windows puede devolver . y .. — los ignoramos siempre
			if (fileName != "." && fileName != "..")
				entries.Add((fileName, dir.CurrentIsDir()));
			fileName = dir.GetNext();
		}
		dir.ListDirEnd(); // liberar el handle antes de recursar

		foreach (var (name, isDir) in entries)
		{
			if (isDir)
			{
				RegistrarItemsAutomaticamente(path + name + "/", depth + 1);
			}
			else if (name.EndsWith(".tres"))
			{
				var fullPath = path + name;
				var res = GD.Load<ItemData>(fullPath);
				if (res != null && !string.IsNullOrEmpty(res.ItemID))
					_itemRegistry[res.ItemID] = fullPath;
			}
		}
	}

	// ════════════════════════════════════════════════════════════════════════════
	//  FLUJO DE EXTRACCIÓN / RETORNO
	// ════════════════════════════════════════════════════════════════════════════

	public void IniciarExtraccion(string destinoKrov)
	{
		if (EnExtraccion || _cargando) return;
		_cargando    = true;
		EnExtraccion = true;
		DiaActual++;

		ArmasLooteadasEnEstaExtraccion.Clear();
		MostrarTransicionDia(destinoKrov);
	}

	private async void MostrarTransicionDia(string destinoKrov)
	{
		var canvas = CrearCanvasOverlay(out var overlay);
		AddChild(canvas);
		_player.SetProcessMode(ProcessModeEnum.Disabled);

		await FadeOverlay(overlay, 0f, 1f, 0.4f);
		CargarMapa(destinoKrov);
		_hud?.StartExtractTimer(_player.Stats.Respiracion * 60f);

		var label = new Label();
		label.Text = $"DAY  {DiaActual}";
		label.AddThemeFontSizeOverride("font_size", 32);
		label.AddThemeColorOverride("font_color", new Color(0.72f, 0.62f, 0.32f, 1f));
		label.HorizontalAlignment = HorizontalAlignment.Center;
		label.VerticalAlignment   = VerticalAlignment.Center;
		label.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		canvas.AddChild(label);

		await ToSignal(GetTree().CreateTimer(0.8f), Timer.SignalName.Timeout);

		await FadeOverlay(overlay, 1f, 0f, 0.5f);
		canvas.QueueFree();
		_player.SetProcessMode(ProcessModeEnum.Always);
	}

	public void CompletarExtraccion(string destinoBunker)
	{
		if (!EnExtraccion || _cargando) return;
		_cargando    = true;
		EnExtraccion = false;
		_hud?.StopExtractTimer();
		_hud?.SetExposureVisible(false);
		LimpiarZombies();

		if (_player?.Stats != null)
			_player.Stats.Racha++;

		ArmasLooteadasEnEstaExtraccion.Clear();
		MostrarTransicionBunker(destinoBunker);
	}

	private async void MostrarTransicionBunker(string destinoBunker)
	{
		var canvas = CrearCanvasOverlay(out var overlay);
		AddChild(canvas);
		_player.SetProcessMode(ProcessModeEnum.Disabled);

		await FadeOverlay(overlay, 0f, 1f, 0.4f);
		CallDeferred(MethodName.CargarMapa, destinoBunker);
		await ToSignal(GetTree().CreateTimer(0.3f), Timer.SignalName.Timeout);
		await FadeOverlay(overlay, 1f, 0f, 0.4f);

		canvas.QueueFree();
		_player.SetProcessMode(ProcessModeEnum.Always);
	}

	public void IniciarContaminacion()
	{
		if (!EnExtraccion) return;
		_hud?.SetExposureVisible(true);
		_player.GetNodeOrNull<HealthComponent>("HealthComponent")?.IniciarContaminacion();
	}

	// ════════════════════════════════════════════════════════════════════════════
	//  MUERTE EN KROV
	// ════════════════════════════════════════════════════════════════════════════

	public void MorirEnKrov()
	{
		if (_cargando) return;
		_cargando    = true;
		EnExtraccion = false;
		_hud?.StopExtractTimer();
		_hud?.SetExposureVisible(false);
		LimpiarZombies();

		int rachaAlMorir = 0;
		if (_player?.Stats != null)
		{
			rachaAlMorir = _player.Stats.Racha;
			_player.Stats.Racha = Mathf.Max(_player.Stats.Racha - 5, 0);
		}

		_player.Inventory.LimpiarSesion();

		// Al morir se pierden armas y ropa — guardamos mochila cruda restante
		if (GameManager.Instance != null && _player?.Stats != null)
		{
			var inv        = _player.Inventory;
			var saveMuerte = new SaveData
			{
				Dia   = DiaActual,
				Racha = _player.Stats.Racha,
				Rol   = GameManager.Instance.RolSeleccionado
			};

			foreach (var item in inv.ObtenerItemsMochila())
				if (item != null && !string.IsNullOrWhiteSpace(item.ResourcePath))
					saveMuerte.Mochila.Add(item.ResourcePath);

			// Los storages del bunker persisten aunque el jugador muera en Krov
			foreach (var kvp in StorageManager.Instance.GetAllStorages())
			{
				var itemsPaths = new List<string>();
				foreach (var item in kvp.Value)
					itemsPaths.Add(!string.IsNullOrWhiteSpace(item.ResourcePath) ? item.ResourcePath : item.ItemID);
				saveMuerte.Storages[kvp.Key] = itemsPaths;
			}

			GameManager.Instance.GuardarPartida(saveMuerte);
		}

		MostrarPantallaMuerte(rachaAlMorir);
	}

	private async void MostrarPantallaMuerte(int rachaMostrada)
	{
		_player.SetProcessMode(ProcessModeEnum.Disabled);

		var deathCanvas = new CanvasLayer();
		deathCanvas.Layer = 99;
		AddChild(deathCanvas);

		var deathScene = GD.Load<PackedScene>("res://scenes/death_screen.tscn").Instantiate<Control>();
		deathCanvas.AddChild(deathScene);

		var rachaLabel = deathScene.GetNodeOrNull<Label>("RachaLabel");
		if (rachaLabel != null)
			rachaLabel.Text = $"YOU REACHED {rachaMostrada} DAYS IN KROV";

		deathScene.Modulate = new Color(1, 1, 1, 0);
		var tIn = CreateTween();
		tIn.TweenProperty(deathScene, "modulate", Colors.White, 1.0f);
		await ToSignal(tIn, Tween.SignalName.Finished);

		var btn = deathScene.GetNodeOrNull<Button>("Respawn");
		if (btn != null)
			btn.Pressed += async () =>
			{
				btn.Disabled = true;
				var c2 = CrearCanvasOverlay(out var ov2);
				ov2.Color = new Color(0, 0, 0, 0);
				AddChild(c2);
				await FadeOverlay(ov2, 0f, 1f, 0.4f);
				deathCanvas.QueueFree();
				CargarMapa("res://scenes/bunker.tscn");
				await ToSignal(GetTree().CreateTimer(0.2f), Timer.SignalName.Timeout);
				await FadeOverlay(ov2, 1f, 0f, 0.6f);
				c2.QueueFree();
				_player.SetProcessMode(ProcessModeEnum.Always);
			};
	}

	// ════════════════════════════════════════════════════════════════════════════
	//  HELPERS VISUALES
	// ════════════════════════════════════════════════════════════════════════════

	private void LimpiarZombies()
	{
		var spawner = _currentMap.GetNodeOrNull<ZombieSpawner>("ZombieSpawner");
		spawner?.LimpiarZombies();
	}

	private CanvasLayer CrearCanvasOverlay(out ColorRect overlay)
	{
		overlay = new ColorRect();
		overlay.Color = new Color(0, 0, 0, 0);
		overlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		overlay.MouseFilter = Control.MouseFilterEnum.Stop;

		var canvas = new CanvasLayer();
		canvas.Layer = 100;
		canvas.AddChild(overlay);
		return canvas;
	}

	private async System.Threading.Tasks.Task FadeOverlay(
		ColorRect overlay, float from, float to, float duration)
	{
		overlay.Color = new Color(0, 0, 0, from);
		var t = CreateTween();
		t.TweenProperty(overlay, "color", new Color(0, 0, 0, to), duration);
		await ToSignal(t, Tween.SignalName.Finished);
	}
}
