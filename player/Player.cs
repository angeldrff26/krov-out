using Godot;
using Godot.Collections;

public partial class Player : CharacterBody2D
{
	[Export] public MercenaryStats Stats;
	[Export] public Camera2D PlayerCamera;

	[Export] public Array<AudioStream> PasosConcreto;
	[Export] public Array<AudioStream> PasosPasto;
	[Export] public Array<AudioStream> PasosTierra;
	
	[Export] public AudioStream SonidoRecargaGeneral;
	private AudioStreamPlayer _reproductorArmas;

	public TileMapLayer floor { get; set; }

	private float _targetZoom = 3.0f;
	private float _timerAnim  = 0.0f;
	private AnimatedSprite2D _sprite;
	private Marker2D         _bulletSpawn;
	private HealthComponent  _health;

	private float _fireCooldown   = 0f;
	private float _reloadTimer    = 0f;
	private float _reloadDuration = 0f;
	private bool  _isReloading    = false;

	public PlayerInventory Inventory { get; private set; }
	private LootContainer _nearbyContainer = null;

	private AudioStreamPlayer _reproductorPasos;

	public override void _Ready()
	{
		_sprite      = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
		_bulletSpawn = GetNode<Marker2D>("BulletSpawn");
		_health      = GetNodeOrNull<HealthComponent>("HealthComponent");
		if (Stats == null) Stats = new MercenaryStats();
		Inventory = GetNodeOrNull<PlayerInventory>("PlayerInventory");
		
		_reproductorPasos = new AudioStreamPlayer();
		AddChild(_reproductorPasos);
		_reproductorPasos.Bus = "SFX";
		
		_reproductorArmas = new AudioStreamPlayer();
		AddChild(_reproductorArmas);
		_reproductorArmas.Bus = "SFX";

		if (GetTree().CurrentScene != null)
		{
			floor = GetTree().CurrentScene.FindChild("floor", true, false) as TileMapLayer;
		}

		if (_health != null)
		{
			_health.DamageReceived += (amount) => PlayHitFlash();
		}
		if (Inventory == null)
		{
			Inventory = new PlayerInventory();
			Inventory.Name = "PlayerInventory";
			AddChild(Inventory);
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (GetTree().Paused) return;

		if (@event.IsActionPressed("interact"))
		{
			if (_nearbyContainer != null)
				_nearbyContainer.TryOpen(Inventory);
		}

		if (@event.IsActionPressed("reload") && !_isReloading)
			TryReload();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (GetTree().Paused) return;
		float d = (float)delta;

		Vector2 inputDir  = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
		bool isSprinting  = Input.IsActionPressed("sprint") && inputDir.Length() > 0;
		float targetSpeed = isSprinting ? Stats.VelocidadSprint : Stats.VelocidadBase;

		if (inputDir.Length() > 0)
		{
			Vector2 lookDir       = GlobalPosition.DirectionTo(GetGlobalMousePosition());
			float dot             = inputDir.Normalized().Dot(lookDir);
			float speedMultiplier = Mathf.Remap(dot, -1.0f, 1.0f, 0.5f, 1.0f);
			targetSpeed *= speedMultiplier;
		}

		Velocity = inputDir * targetSpeed;
		MoveAndSlide();
		LookAt(GetGlobalMousePosition());

		float baseZoom = Inventory.GetActiveWeapon()?.Mira ?? 3.0f;
		_targetZoom    = isSprinting ? Mathf.Max(baseZoom - 0.1f, 1.0f) : baseZoom;
		if (PlayerCamera != null)
		{
			float newZoom     = Mathf.Lerp(PlayerCamera.Zoom.X, _targetZoom, d * 5.0f);
			PlayerCamera.Zoom = new Vector2(newZoom, newZoom);
		}

		_fireCooldown = Mathf.Max(_fireCooldown - d, 0f);

		if (!_isReloading)
		{
			var invUI    = GetTree().Root.GetNodeOrNull<InventoryUI>("Main/InventoryUI");
			bool invAbierto = invUI != null && invUI.Visible;

			var weapon = Inventory.GetActiveWeapon();
			if (weapon != null && !invAbierto)
			{
				bool triggerHeld = weapon.IsAutomatic
					? Input.IsActionPressed("shoot")
					: Input.IsActionJustPressed("shoot");

				if (triggerHeld && _fireCooldown <= 0f)
					TryShoot(weapon);
			}
		}

		if (_isReloading)
		{
			_reloadTimer -= d;
			var hud = GetTree().Root.GetNodeOrNull<Main>("Main")?.GetNodeOrNull<HUD>("HUD");
			hud?.SetActionText($"Recargando...  {Mathf.Max(_reloadTimer, 0f):0.0}s", esRecarga: true);
			if (_reloadTimer <= 0f)
				FinishReload();
		}

		UpdateAnimation(inputDir, isSprinting);
	}

	private void TryShoot(WeaponResource weapon)
	{
		if (weapon.CurrentAmmo <= 0) return;

		float spread = weapon.Recoil / Mathf.Max(Stats.Control, 0.1f);
		if (Velocity.Length() > 10f)
			spread *= 1.4f;

		Vector2 shootDir = (GetGlobalMousePosition() - _bulletSpawn.GlobalPosition).Normalized();

		BulletPool.Instance?.Shoot(
			_bulletSpawn.GlobalPosition,
			shootDir,
			weapon,
			this,
			spread
		);
		
		// Reproducir el sonido específico que tenga asignado este recurso de arma
		if (weapon.SonidoDisparo != null)
		{
			_reproductorArmas.Stream = weapon.SonidoDisparo;
			_reproductorArmas.PitchScale = (float)GD.RandRange(0.96, 1.04); // Variación orgánica
			_reproductorArmas.Play();
		}

		weapon.CurrentAmmo--;
		_fireCooldown = weapon.FireRate;
		Inventory.EmitInventoryChanged();
	}

	private void TryReload()
	{
		var weapon = Inventory.GetActiveWeapon();
		if (weapon == null || _isReloading) return;
		if (weapon.CurrentAmmo >= weapon.AmmoCapacity) return;
		if (weapon.RequiredAmmo == WeaponResource.AmmoType.NONE) return;

		int available = Inventory.GetAmmoCount(weapon.RequiredAmmo);
		if (available <= 0) return;

		_reloadTimer    = weapon.TimeReload / Mathf.Max(Stats.Destreza, 0.1f);
		_reloadDuration = _reloadTimer;
		_isReloading    = true;
	}

	private void FinishReload()
	{
		_isReloading = false;

		if (SonidoRecargaGeneral != null)
		{
			_reproductorArmas.Stream = SonidoRecargaGeneral;
			_reproductorArmas.PitchScale = 1.0f; // Tono limpio y constante para la acción mecánica
			_reproductorArmas.Play();
		}

		var weapon   = Inventory.GetActiveWeapon();
		if (weapon == null) return;

		int needed   = weapon.AmmoCapacity - weapon.CurrentAmmo;
		int consumed = Inventory.ConsumeAmmo(weapon.RequiredAmmo, needed);
		weapon.CurrentAmmo += consumed;

		GetTree().Root.GetNodeOrNull<Main>("Main")
			?.GetNodeOrNull<HUD>("HUD")
			?.SetActionText("", esRecarga: false);

		Inventory.EmitInventoryChanged();
	}

	public void SetNearbyContainer(LootContainer c) => _nearbyContainer = c;
	public void ClearNearbyContainer()          => _nearbyContainer = null;

	private void PlayHitFlash()
	{
		if (_sprite == null) return;
		_sprite.Modulate     = new Color(1, 1, 1, 1);
		_sprite.SelfModulate = new Color(10, 10, 10, 1);
		GetTree().CreateTimer(0.05f).Timeout += () =>
		{
			if (_sprite != null)
			{
				_sprite.Modulate     = new Color(1, 1, 1, 1);
				_sprite.SelfModulate = new Color(1, 1, 1, 1);
			}
		};
	}

	private void UpdateAnimation(Vector2 direction, bool isSprinting)
	{
		bool isMoving    = direction.Length() > 0;
		string action    = isMoving ? "walk" : "idle";
		WeaponResource w = Inventory.GetActiveWeapon();
		string weaponID  = !string.IsNullOrEmpty(w?.AnimID) ? w.AnimID.ToLower() : "none";

		string animToPlay = $"{action}_{weaponID}";
		if (_sprite.SpriteFrames.HasAnimation(animToPlay) &&
			_sprite.Animation != animToPlay)
			_sprite.Play(animToPlay);

		if (isMoving)
		{
			float speedMult  = isSprinting ? 1.5f : 1.0f;
			float antes = _timerAnim;
			_timerAnim      += (float)GetProcessDeltaTime() * (10.0f * speedMult);
			_sprite.Rotation = Mathf.Sin(_timerAnim) * Mathf.DegToRad(5.0f);

			if ((Mathf.Sin(antes) <= 0 && Mathf.Sin(_timerAnim) > 0) || (Mathf.Sin(antes) >= 0 && Mathf.Sin(_timerAnim) < 0))
			{
				SonarPaso();
			}
		}
		else
		{
			_sprite.Rotation = Mathf.Lerp(_sprite.Rotation, 0, 0.2f);
			_timerAnim       = 0;
		}
	}

	private void SonarPaso()
	{
		// Si el nodo no es válido en Godot (porque se cambió de mapa y se destruyó), lo volvemos null
		if (!GodotObject.IsInstanceValid(floor))
		{
			floor = null;
		}

		// Si es null, buscamos el "floor" de la nueva escena activa
		if (floor == null)
		{
			if (GetTree().CurrentScene != null)
			{
				floor = GetTree().CurrentScene.FindChild("floor", true, false) as TileMapLayer;
			}
			
			// Si aun así no hay un mapa de suelo en esta escena, cancelamos para evitar errores
			if (floor == null) return;
		}

		Vector2I coords = floor.LocalToMap(GlobalPosition);
		TileData datosTile = floor.GetCellTileData(coords);

		Array<AudioStream> listaElegida = PasosConcreto;

		if (datosTile != null)
		{
			var data = datosTile.GetCustomData("tipo_suelo");
			if (data.VariantType != Variant.Type.Nil)
			{
				string tipoSuelo = data.ToString().ToLower().Trim();
				if (tipoSuelo == "pasto")
					listaElegida = PasosPasto;
				else if (tipoSuelo == "tierra")
					listaElegida = PasosTierra;
			}
		}

		if (listaElegida != null && listaElegida.Count > 0)
		{
			int indiceAleatorio = (int)(GD.Randi() % listaElegida.Count);
			_reproductorPasos.Stream = listaElegida[indiceAleatorio];
			_reproductorPasos.PitchScale = (float)GD.RandRange(0.90, 1.10);
			_reproductorPasos.Play();
		}
	}
}
