using Godot;

public partial class Bullet : Area2D
{
	// Configuración copiada del arma al disparar
	private float  _speed        = 600f;
	private float  _damage;
	private float  _critDamage;
	private float  _maxDistance;
	private float  _armorPen;
	private float  _bleedChance;
	private float  _burnChance;
	private float  _stunChance;
	private float  _radChance;
	private WeaponResource.AmmoType _ammoType;

	private Vector2 _direction;
	private Vector2 _origin;
	private float   _distanceTraveled;
	private Node    _shooter;

	// _Ready no crea nada — colisión, shape y visual se configuran en el editor
	// desde bullet.tscn. Solo conectamos las señales.
	public override void _Ready()
	{
		BodyEntered += OnBodyEntered;
		AreaEntered += OnAreaEntered;
	}

	public void Launch(Vector2 origin, Vector2 direction, WeaponResource w, Node shooter)
	{
		GlobalPosition    = origin;
		_origin           = origin;
		_direction        = direction;
		_distanceTraveled = 0f;
		_shooter          = shooter;

		_damage       = w.Damage;
		_critDamage   = w.CritDamage;
		_maxDistance  = w.Distance * 1.5f; // distancia antes de desaparecer
		_armorPen     = w.ArmorPenetration;
		_bleedChance  = w.BleedChance;
		_burnChance   = w.BurnChance;
		_stunChance   = w.StunChance;
		_radChance    = w.RadiationChance;
		_ammoType     = w.RequiredAmmo;

		// Las balas Heavy y Shells suman 45% de penetración extra
		if (_ammoType == WeaponResource.AmmoType.Heavy ||
			_ammoType == WeaponResource.AmmoType.Shells)
			_armorPen = Mathf.Min(_armorPen + 0.45f, 1.0f);

		Rotation = direction.Angle();
		Visible  = true;
		SetProcess(true);
		SetPhysicsProcess(true);
	}

	public override void _PhysicsProcess(double delta)
	{
		float d   = (float)delta;
		var  move = _direction * _speed * d;
		GlobalPosition    += move;
		_distanceTraveled += move.Length();

		if (_distanceTraveled >= _maxDistance)
			Deactivate();
	}

	private void OnBodyEntered(Node target)
	{
		// 1. Si el target es directamente el shooter que la disparó, se apaga.
		if (target == _shooter) { Deactivate(); return; }

		if (target is Player || _shooter is Player)
		{
			if (target is Player)
			{
				Deactivate();
				return; // Desaparece la bala inmediatamente sin procesar daño
			}
		}

		// 3. Daño directo a Zombie
		Zombie zombie = target as Zombie ?? target.GetParent() as Zombie;
		if (zombie != null)
		{
			// Si el zombie ya está muerto (capas limpias), la bala se desvanece
			if (zombie.CollisionLayer == 0)
			{
				Deactivate();
				return;
			}

			bool critico = false;
			if (_shooter is Player p)
			{
				float probCrit = (p.Stats?.Punteria ?? 1f) * 0.15f;
				critico = GD.Randf() < probCrit;
			}
			float dmg = critico ? _critDamage : _damage;
			zombie.TakeDamage(dmg, "bala", critico);
			AplicarEfectosEstado(zombie.GetNodeOrNull<HealthComponent>("HealthComponent"));
			Deactivate();
			return;
		}

		// 4. Daño a otros elementos del entorno (Cajas, NPCs enemigos, etc.)
		// Solo entra aquí si NO es el Player quien recibe el impacto
		if (!(target is Player))
		{
			HealthComponent health =
				target.GetNodeOrNull<HealthComponent>("HealthComponent") ??
				target.GetParent()?.GetNodeOrNull<HealthComponent>("HealthComponent");

			if (health != null)
			{
				float dmg = _damage * (1f - _armorPen);
				health.TakeDamage(dmg, "bala");
				AplicarEfectosEstado(health);
			}
		}

		Deactivate();
	}

	private bool IsZombieMuerto(Zombie z)
	{
		return z.CollisionLayer == 0; 
	}

	private void OnAreaEntered(Area2D area)
	{
		if (area == _shooter) return;
		ApplyHit(area);
	}

	private void ApplyHit(Node target)
	{
		if (target == _shooter) { Deactivate(); return; }

		// Daño directo a Zombie — usa su propio TakeDamage con crítico
		Zombie zombie = target as Zombie ?? target.GetParent() as Zombie;
		if (zombie != null)
		{
			// Crítico basado en Punteria del shooter (Player u otro)
			bool critico = false;
			if (_shooter is Player p)
			{
				float probCrit = (p.Stats?.Punteria ?? 1f) * 0.15f; // base 15% con Punteria=1
				critico = GD.Randf() < probCrit;
			}
			float dmg = critico ? _critDamage : _damage;
			zombie.TakeDamage(dmg, "bala", critico);
			AplicarEfectosEstado(zombie.GetNodeOrNull<HealthComponent>("HealthComponent"));
			Deactivate();
			return;
		}

		// Daño a player u otro nodo con HealthComponent
		HealthComponent health =
			target.GetNodeOrNull<HealthComponent>("HealthComponent") ??
			target.GetParent()?.GetNodeOrNull<HealthComponent>("HealthComponent");

		if (health != null)
		{
			float dmg = _damage * (1f - _armorPen);
			health.TakeDamage(dmg, "bala");
			AplicarEfectosEstado(health);
		}

		Deactivate();
	}

	private void AplicarEfectosEstado(HealthComponent health)
	{
		if (health == null) return;
		if (_bleedChance > 0 && GD.Randf() < _bleedChance)
			health.ApplyBleeding(8f, 3f);
		if (_burnChance  > 0 && GD.Randf() < _burnChance)
			health.ApplyBurn(5f, 4f);
		if (_radChance   > 0 && GD.Randf() < _radChance)
			health.ApplyRadiation(20f, 10f);
	}

	private void Deactivate()
	{
		Visible  = false;
		SetProcess(false);
		SetPhysicsProcess(false);
		_shooter = null;
	}
}
