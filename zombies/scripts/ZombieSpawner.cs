using Godot;
using System.Collections.Generic;

public partial class ZombieSpawner : Node2D
{
	[Export] public ZombieResource[] TiposZombie; 
	[Export] public PackedScene      ZombieScene;  
	[Export] public float            MinDistPlayer  = 250f; // Incrementado para evitar pop-in descarado

	private TileMapLayer       _spawnLayer;
	
	// Clasificación de Tiles por zonas de riesgo
	private List<Vector2>      _tilesAltaDensidad  = new();
	private List<Vector2>      _tilesMediaDensidad = new();
	private List<Vector2>      _tilesBajaDensidad  = new();

	private Player             _player;
	private List<Zombie>       _zombies    = new();

	public override void _Ready()
	{
		_player     = GetTree().Root.GetNodeOrNull<Main>("Main")
			?.GetNodeOrNull<Player>("Player");
		_spawnLayer = GetParent().GetNodeOrNull<TileMapLayer>("SpawneableAndWalkeable");

		if (_spawnLayer != null) 
		{
			CargarTilesPorZonas();
			// Reemplazamos las oleadas constantes por una distribución inicial del mapa (Estilo DayZ)
			GenerarPoblacionInicial();
		}
	}

	private void CargarTilesPorZonas()
	{
		_tilesAltaDensidad.Clear();
		_tilesMediaDensidad.Clear();
		_tilesBajaDensidad.Clear();

		var usedCells = _spawnLayer.GetUsedCells();
		foreach (var cell in usedCells)
		{
			var data = _spawnLayer.GetCellTileData(cell);
			if (data == null) continue;

			// Verificamos primero si es transitable
			if (data.GetCustomData("SpawneableAndWalkeable").AsBool())
			{
				// Leemos el nivel de riesgo del Tile personalizado
				string zona = data.GetCustomData("ZonaPeligro").AsString();

				switch (zona.ToLower())
				{
					case "alta":
						_tilesAltaDensidad.Add(_spawnLayer.MapToLocal(cell));
						break;
					case "media":
						_tilesMediaDensidad.Add(_spawnLayer.MapToLocal(cell));
						break;
					default:
						_tilesBajaDensidad.Add(_spawnLayer.MapToLocal(cell));
						break;
				}
			}
		}
	}

	private void GenerarPoblacionInicial()
	{
		// 1. Obtener la racha actual
		int rachaActual = 0;
		if (_player != null && _player.Stats != null)
		{
			rachaActual = _player.Stats.Racha;
		}

		// 2. Factor de escalado de dificultad por racha (Aumenta un 25% por punto de racha)
		float factorDificultad = 1.0f + (rachaActual * 0.25f);

		// 3. Cantidades fijas deseadas según el tamaño real de tu mapa
		// Al ser un mapa grande, los valores base deben ser más altos para que se sientan (Estilo DayZ)
		int baseAlta  = GD.RandRange(35, 50);   // Focos urbanos principales
		int baseMedia = GD.RandRange(20, 35);   // Alrededores y carreteras
		int baseBaja  = GD.RandRange(5, 15);    // Zonas boscosas / periféricas

		// 4. Aplicamos el factor de racha
		int cantidadAlta  = Mathf.RoundToInt(baseAlta * factorDificultad);
		int cantidadMedia = Mathf.RoundToInt(baseMedia * factorDificultad);
		int cantidadBaja  = Mathf.RoundToInt(baseBaja * factorDificultad);

		// 5. Límite de seguridad (CAP) para proteger el rendimiento de tu PC
		// Evita que si llegas a racha 20 el juego intente meter 500 zombies y te baje los FPS
		cantidadAlta  = Mathf.Min(cantidadAlta, 110);
		cantidadMedia = Mathf.Min(cantidadMedia, 70);
		cantidadBaja  = Mathf.Min(cantidadBaja, 35);

		// 6. Inundar las listas de forma directa y garantizada sin bucles infinitos de probabilidad
		ProcesarSpawnsPorLista(_tilesAltaDensidad, cantidadAlta);
		ProcesarSpawnsPorLista(_tilesMediaDensidad, cantidadMedia);
		ProcesarSpawnsPorLista(_tilesBajaDensidad, cantidadBaja);
	}

	private void ProcesarSpawnsPorLista(List<Vector2> listaTiles, int cantidad)
	{
		if (listaTiles.Count == 0) return;

		for (int i = 0; i < cantidad; i++)
		{
			Vector2 pos = ObtenerPosicionValidaDeLista(listaTiles);
			if (pos != Vector2.Inf)
			{
				SpawnZombie(pos);
			}
		}
	}

	private Vector2 ObtenerPosicionValidaDeLista(List<Vector2> listaTiles)
	{
		for (int intento = 0; intento < 15; intento++)
		{
			var tile = listaTiles[GD.RandRange(0, listaTiles.Count - 1)];
			var worldPos = _spawnLayer.ToGlobal(tile);
			
			// Si el player está cargando la escena, evitamos que le aparezcan encima
			if (_player != null && worldPos.DistanceTo(_player.GlobalPosition) < MinDistPlayer)
				continue;

			return worldPos;
		}
		return Vector2.Inf;
	}

	public override void _Process(double delta)
	{
		// Limpiador de referencias muertas optimizado (Mantiene tu sistema intacto)
		_zombies.RemoveAll(z => !IsInstanceValid(z));
		
	}

	private void SpawnZombie(Vector2 pos)
	{
		var tipo = ElegirTipoZombie();
		if (tipo == null) return;

		var z = ZombieScene.Instantiate<Zombie>();
		z.GlobalPosition = pos;
		GetParent().CallDeferred(Node.MethodName.AddChild, z);
		z.Init(tipo, _player);
		_zombies.Add(z);
	}

	private ZombieResource ElegirTipoZombie()
	{
		if (TiposZombie == null || TiposZombie.Length == 0) return null;

		int pesoTotal = 0;
		foreach (var t in TiposZombie) pesoTotal += t.PesoSpawn;

		int rand = GD.RandRange(0, pesoTotal - 1);
		int acum = 0;
		foreach (var t in TiposZombie)
		{
			acum += t.PesoSpawn;
			if (rand < acum) return t;
		}
		return TiposZombie[0];
	}

	public void LimpiarZombies()
	{
		foreach (var z in _zombies)
			if (IsInstanceValid(z)) z.QueueFree();
		_zombies.Clear();
		
		if (_spawnLayer != null) GenerarPoblacionInicial();
	}
}
