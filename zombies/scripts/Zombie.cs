using Godot;
using System;
using System.Collections.Generic;

public partial class Zombie : CharacterBody2D
{
	[Export] public ZombieResource Data;

	private static readonly PackedScene _popupScene = GD.Load<PackedScene>("res://scenes/damage_popup.tscn");
	private CpuParticles2D _bloodParticles;
		// Colores de la paleta de KROV OUT
	private static readonly Color C_DAMAGE_NORMAL = new(0.85f, 0.82f, 0.75f, 1f); // Gris/Blanco sucio (C_TEXT del HUD)
	private static readonly Color C_DAMAGE_CRIT   = new(0.88f, 0.65f, 0.10f, 1f); // Dorado/Amarillo (C_WARN/C_ACCENT del HUD)

	// ── Nodos (configurados en editor) ────────────────────────────────
	private AnimatedSprite2D _sprite;
	private RayCast2D        _visionRay;
	private HealthComponent  _health;
	private Area2D           _detectArea; // área de detección de proximidad

	// ── Estado ────────────────────────────────────────────────────────
	private enum Estado { Apareciendo, Merodeando, Persiguiendo, Atacando, Muerto }
	private Estado _estado = Estado.Apareciendo;

	private Player  _player;
	private Vector2 _targetPos;
	private float   _attackCooldown = 0f;
	private float   _wanderTimer    = 0f;
	private Vector2 _wanderDir      = Vector2.Zero;

	// Movimiento natural — añade pequeña variación sinusoidal
	private float _wiggleTimer = 0f;
	private float _wiggleFreq;  // frecuencia distinta por zombie (aleatorio)
	private ZombieRadar _radar;

	// ── Vida propia ───────────────────────────────────────────────────
	private float _currentHp;
	private float _maxHp;
	private bool  _muerto = false;

	// ── Visibilidad / culling ─────────────────────────────────────────
	private const float CULL_DISTANCE = 900f; // píxeles, se deja de procesar si está lejos
	private float _cullTimer = 0f;
	
	// ── AUDIO ─────────────────────────────────────────────────────────
	[Export] public Godot.Collections.Array<AudioStream> GruñidosAleatorios;
	[Export] public AudioStream SonidoHeadshot;

	private AudioStreamPlayer2D _reproductorAudio;
	private float _tiempoProximoGruñido = 0f;

	public override void _Ready()
	{
		_sprite     = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
		_visionRay  = GetNodeOrNull<RayCast2D>("VisionRay");
		_detectArea = GetNodeOrNull<Area2D>("DetectArea");

		// HealthComponent propio del zombie
		_health = GetNodeOrNull<HealthComponent>("HealthComponent");

		_bloodParticles = GetNodeOrNull<CpuParticles2D>("BloodParticles");

		_radar = GetNodeOrNull<ZombieRadar>("ZombieRadar");

		_player = GetTree().Root.GetNodeOrNull<Main>("Main")
			?.GetNodeOrNull<Player>("Player");

		if (_health != null)
			{
				_health.DamageReceived += (amount) => PlayHitFlash();
			}

		if (Data != null) AplicarData();

		// Frecuencia de wiggle única por zombie
		_wiggleFreq = (float)GD.RandRange(1.8f, 3.2f);

		// Empezar en estado Apareciendo — el sprite hace scale de 0 a 1
		_estado = Estado.Apareciendo;
		Scale   = Vector2.Zero;
		SetPhysicsProcess(false); // IA desactivada hasta terminar animación de spawn
		IniciarAnimacionSpawn();
		
		// Inicializar el reproductor 2D para sonido direccional y de distancia
		_reproductorAudio = new AudioStreamPlayer2D();
		AddChild(_reproductorAudio);
		_reproductorAudio.Bus = "SFX";
		_reproductorAudio.MaxDistance = 800f; // Distancia máxima a la que se escuchará el zombie
		_reproductorAudio.Attenuation = 1.5f;  // Curva de caída del volumen con la distancia

		// Definir el primer tiempo de espera para que no rujan todos al spawnear
		_tiempoProximoGruñido = (float)GD.RandRange(3.0, 10.0);
	}

	// ── Init llamado desde el spawner ─────────────────────────────────
	public void Init(ZombieResource data, Player player)
	{
		Data    = data;
		_player = player;
		if (IsNodeReady()) AplicarData();
	}

	private void AplicarData()
	{
		_maxHp      = Data.VidaMax;
		_currentHp  = _maxHp;
	}

	// ── Animación de spawn ────────────────────────────────────────────
	private async void IniciarAnimacionSpawn()
	{
		var tween = CreateTween().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
		tween.TweenProperty(this, "scale", Vector2.One, 0.5f);
		await ToSignal(tween, Tween.SignalName.Finished);
		
		_estado = Estado.Merodeando;
		SetPhysicsProcess(true);

		// --- AÑADE ESTO AQUÍ PARA ARRANCAR LA ANIMACIÓN ---
		if (_sprite != null)
		{
			string anim = !string.IsNullOrEmpty(Data?.AnimID) ? Data.AnimID.ToLower() : "zombie";
			if (_sprite.SpriteFrames.HasAnimation(anim))
			{
				_sprite.Play(anim);
			}
		}
	}

	// ═════════════════════════════════════════════════════════════════
	public override void _PhysicsProcess(double delta)
	{
		if (_muerto || Data == null || _player == null) return;

		float d = (float)delta;

		if (!_muerto && _estado != Estado.Apareciendo && _estado != Estado.Atacando)
		{
			_tiempoProximoGruñido -= d;
			if (_tiempoProximoGruñido <= 0f)
			{
				if (GruñidosAleatorios != null && GruñidosAleatorios.Count > 0)
				{
					int indice = (int)(GD.Randi() % GruñidosAleatorios.Count);
					_reproductorAudio.Stream = GruñidosAleatorios[indice];
					_reproductorAudio.PitchScale = (float)GD.RandRange(0.85, 1.15); // Variación de voz
					_reproductorAudio.Play();
				}
				// Volver a calcular un tiempo aleatorio largo (ej: entre 8 y 20 segundos) para no saturar
				_tiempoProximoGruñido = (float)GD.RandRange(8.0, 20.0);
			}
		}

		_attackCooldown = Mathf.Max(_attackCooldown - d, 0f);
		_wiggleTimer   += d * _wiggleFreq;

		// Culling — reducir proceso si está muy lejos
		_cullTimer += d;
		if (_cullTimer >= 0.3f)
		{
			_cullTimer = 0f;
			float dist = GlobalPosition.DistanceTo(_player.GlobalPosition);
			Visible = dist < CULL_DISTANCE;
			if (dist > CULL_DISTANCE + 100f) return; // no procesar IA si está muy lejos
		}

		// Regeneración
		if (Data.Regeneracion > 0 && _currentHp < _maxHp)
			_currentHp = Mathf.Min(_currentHp + Data.Regeneracion * d, _maxHp);
			
		if (_sprite != null && !_muerto)
		{
			// Agarramos el AnimID directamente del Resource (ej: "zombie", "escupidor")
			string animParaReproducir = !string.IsNullOrEmpty(Data?.AnimID) ? Data.AnimID.ToLower() : "zombie";

			// Si el sprite tiene esa animación, le damos al Play
			if (_sprite.SpriteFrames.HasAnimation(animParaReproducir) && _sprite.Animation != animParaReproducir)
			{
				_sprite.Play(animParaReproducir);
			}
		}

		ActualizarEstado();
		ActualizarMovimiento(d);
	}

	private void ActualizarEstado()
	{
		float distPlayer = GlobalPosition.DistanceTo(_player.GlobalPosition);

		switch (_estado)
		{
			case Estado.Merodeando:
				if (distPlayer < Data.RangoDeteccion && PuedeVerAlPlayer())
					_estado = Estado.Persiguiendo;
				break;

			case Estado.Persiguiendo:
				if (distPlayer <= Data.RangoAtaque)
					_estado = Estado.Atacando;
				else if (distPlayer > Data.RangoDeteccion * 1.5f)
					_estado = Estado.Merodeando; // perdió al player
				break;

			case Estado.Atacando:
				if (distPlayer > Data.RangoAtaque * 1.3f)
					_estado = Estado.Persiguiendo;
				else if (_attackCooldown <= 0f)
					EjecutarAtaque();
				break;
		}
	}

	private void ActualizarMovimiento(float d)
	{
		Vector2 vel = Vector2.Zero;

		switch (_estado)
		{
			case Estado.Merodeando:
				vel = Merodear(d);
				break;

			case Estado.Persiguiendo:
				if (_radar != null && _player != null)
				{
					// Usamos el espacio físico directo de Godot para los rayos internos
					var espacioFisico = GetWorld2D().DirectSpaceState;
					
					// Obtenemos la dirección esquivando obstáculos de forma nativa
					Vector2 dirOptima = _radar.ObtenerDireccionOptima(
						GlobalPosition, 
						_player.GlobalPosition, 
						espacioFisico, 
						CollisionMask, // Lee las capas de colisión del editor directamente
						GetRid()       // Excluirse a sí mismo de los rayos
					);

					// Si se bloquea por completo, que intente ir directo como fallback temporal
					if (dirOptima == Vector2.Zero)
						dirOptima = (_player.GlobalPosition - GlobalPosition).Normalized();

					// Tu Wiggle natural (reducido a 0.15 para que no cause microgireos en paredes)
					float wiggle = Mathf.Sin(_wiggleTimer) * 0.15f;
					Vector2 perp = dirOptima.Rotated(Mathf.Pi * 0.5f) * wiggle;
					
					vel = (dirOptima + perp).Normalized() * Data.VelocidadPerseguir;
					LookAt(_player.GlobalPosition);
				}
				else
				{
					Vector2 dir = (_player.GlobalPosition - GlobalPosition).Normalized();
					float wiggle = Mathf.Sin(_wiggleTimer) * 0.3f;
					Vector2 perp = dir.Rotated(Mathf.Pi * 0.5f) * wiggle;
					vel = (dir + perp).Normalized() * Data.VelocidadPerseguir;
					LookAt(_player.GlobalPosition);
				}
				break;

			case Estado.Atacando:
				LookAt(_player.GlobalPosition);
				vel = Vector2.Zero;
				break;
		}

		vel += ObtenerSeparacion() * 60f;

		Velocity = vel;
		MoveAndSlide();
	}

	private Vector2 Merodear(float d)
	{
		_wanderTimer -= d;
		if (_wanderTimer <= 0f)
		{
			_wanderTimer = (float)GD.RandRange(1.5f, 3.5f);
			float angle  = (float)GD.RandRange(0, Mathf.Tau);
			_wanderDir   = Vector2.Right.Rotated(angle);
		}
		// Wiggle durante merodeo
		float wiggle = Mathf.Sin(_wiggleTimer) * 0.5f;
		Vector2 wander = (_wanderDir + Vector2.Right.Rotated(_wiggleTimer * 0.3f) * wiggle).Normalized();
		if (_wanderDir != Vector2.Zero)
			LookAt(GlobalPosition + _wanderDir);
		return wander * Data.VelocidadBase;
	}

	// Separación simple — empujar si otro zombie está muy cerca
	private Vector2 ObtenerSeparacion()
	{
		Vector2 sep = Vector2.Zero;
		if (_detectArea == null) return sep;
		var bodies = _detectArea.GetOverlappingBodies();
		foreach (var b in bodies)
		{
			if (b == this || b is not Zombie z) continue;
			Vector2 away = GlobalPosition - z.GlobalPosition;
			float dist   = away.Length();
			if (dist < 24f && dist > 0f)
				sep += away.Normalized() * (24f - dist) / 24f;
		}
		return sep;
	}

	// ── Línea de visión con raycast ───────────────────────────────────
	private bool PuedeVerAlPlayer()
	{
		if (_visionRay == null) return true; // sin raycast, siempre ve
		_visionRay.TargetPosition = ToLocal(_player.GlobalPosition);
		_visionRay.ForceRaycastUpdate();
		// Si el raycast no colisiona, tiene línea de visión
		if (!_visionRay.IsColliding()) return true;
		// Si colisiona con el propio player está bien también
		return _visionRay.GetCollider() == _player;
	}

	// ── Ataque ────────────────────────────────────────────────────────
	private void EjecutarAtaque()
	{
		if (_muerto || _player == null) return;
		_attackCooldown = Data.CooldownAtaque;
		var health = _player.GetNodeOrNull<HealthComponent>("HealthComponent");
		if (health == null) return;

		bool esMordida = GD.Randf() < Data.ProbMordida;

		if (esMordida)
		{
			health.TakeDamage(Data.DañoMordida, "golpe");
			if (Data.Vampirismo)
			{
				// Cura al zombie y sube su vida máxima ligeramente
				_maxHp      += 2f;
				_currentHp   = Mathf.Min(_currentHp + Data.DañoMordida * 0.5f, _maxHp);
			}
			else if (GD.Randf() < Data.ProbInfectar)
			{
				health.ApplyInfection();
			}
		}
		else
		{
			health.TakeDamage(Data.DañoGolpe, "corte");
			// Prob de sangrado en rasguño
			if (GD.Randf() < 0.2f)
				health.ApplyBleeding(6f, 2f);
		}
	}

	// ── Recibir daño ─────────────────────────────────────────────────

	public void TakeDamage(float amount, string type, bool esCritico = false)
	{
		if (_muerto) return;

		float dmg = amount;

		// Aplicar protecciones
		switch (type)
		{
			case "bala":    dmg *= 1f - Data.ProtBalas;    break;
			case "fuego":   dmg *= 1.25f; break; // quemadura hace más daño
		}

		// Crítico (headshot desde Punteria del player)
		if (esCritico)
		{
			dmg *= 2f;

			// Reproducir sonido especial de impacto en la cabeza
			if (SonidoHeadshot != null)
			{
				_reproductorAudio.Stream = SonidoHeadshot;
				_reproductorAudio.PitchScale = (float)GD.RandRange(0.95, 1.05);
				_reproductorAudio.Play();
				
				// Evitar que un gruñido normal interrumpa este sonido inmediatamente
				_tiempoProximoGruñido += 3.0f; 
			}
		}

		SpawnDamagePopup(dmg, esCritico);
		
		TriggerBloodSplash(type);

		_currentHp -= dmg;

		if (_currentHp <= 0f) Morir();
	}

	private void PlayHitFlash()
	{
		if (_sprite == null) return;
		
		// Lo ponemos en blanco sólido (10 es para que resalte si tienes algo de brillo)
		_sprite.SelfModulate = new Color(10, 10, 10, 1); 

		GetTree().CreateTimer(0.05f).Timeout += () => {
			if (_sprite != null) _sprite.SelfModulate = new Color(1, 1, 1, 1);
		};
	}

	private void SpawnDamagePopup(float damage, bool isCrit)
	{
		if (_popupScene == null) return;

		// Instanciar el Label y añadirlo al Main (no al zombie, o se movería con él)
		var popup = _popupScene.Instantiate<DamagePopup>();
		
		// Configuramos el texto y el color antes de añadirlo al árbol
		popup.Text = Mathf.RoundToInt(damage).ToString();
		// Usamos la paleta coherente con el HUD
		popup.AddThemeColorOverride("font_color", isCrit ? C_DAMAGE_CRIT : C_DAMAGE_NORMAL);
		
		// Si es crítico, lo hacemos un poco más grande (estilo retro)
		if (isCrit)
		{
			popup.AddThemeFontSizeOverride("font_size", 14); 
			// Opcional: añadir un prefijo "[H]" o "!" para headshot
			// popup.Text = $"! {popup.Text}";
		}

		// Posición: Un poco por encima del centro del zombie
		var pos = GlobalPosition + new Vector2(0, -15);
		// Añadir una pequeña variación aleatoria para que no se apilen
		pos += new Vector2((float)GD.RandRange(-8, 8), (float)GD.RandRange(-5, 5));
		
		popup.GlobalPosition = pos;

		// Lo añadimos al nodo Main para que no dependa del movimiento del zombie
		GetTree().Root.GetNodeOrNull<Main>("Main")?.AddChild(popup);
	}

	private void TriggerBloodSplash(string damageType)
	{
		if (_bloodParticles == null) return;

		if (damageType == "bala" || damageType == "corte")
		{
			// Opcional: Hacer que la sangre salga en dirección opuesta al jugador
			Vector2 dirFuera = (GlobalPosition - _player.GlobalPosition).Normalized();
			_bloodParticles.Direction = dirFuera;
			
			_bloodParticles.Restart(); 
		}
	}

	// ── Muerte ───────────────────────────────────────────────────────
	private async void Morir()
	{
		if (_muerto) return;
		_muerto = true;

		SetPhysicsProcess(false);
		SetProcess(false); 

		CollisionLayer = 0;
		CollisionMask = 0;

		GetNodeOrNull<CollisionShape2D>("CollisionShape2D")?.SetDeferred("disabled", true);
		
		if (_detectArea != null)
		{
			_detectArea.SetDeferred("monitoring", false);
			_detectArea.SetDeferred("monitorable", false);
		}

		if (_bloodParticles != null) _bloodParticles.Emitting = false;

		if (Data.ExplosionAlMorir)
			Explotar();

		var t = CreateTween();
		t.TweenProperty(this, "modulate:a", 0.0f, 0.4f); 
		await ToSignal(t, Tween.SignalName.Finished);

		QueueFree();
	}

	private void Explotar()
	{
		var player = _player;
		if (player == null) return;
		float dist = GlobalPosition.DistanceTo(player.GlobalPosition);
		if (dist <= Data.RadioExplosion)
		{
			float dmg = Data.DañoExplosion * (1f - dist / Data.RadioExplosion);
			player.GetNodeOrNull<HealthComponent>("HealthComponent")
				?.TakeDamage(dmg, "fuego");
		}
	}

	// ── Ácido ─────────────────────────────────────────────────────────
	// Si EscupeAcido=true el spawner/editor debe añadir lógica de proyectil ácido.
	// El proyectil al impactar llama ApplyAcidHit en el target.
	public static void ApplyAcidHit(HealthComponent health)
	{
		health?.ApplyBurn(4f, 5f); // quemadura = ácido
	}
}
