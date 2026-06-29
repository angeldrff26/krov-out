using Godot;
using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────────────────────
// BulletPool — Autoload singleton. Gestiona un pool global de balas.
// Tanto el jugador como los NPCs/enemigos llaman a BulletPool.Shoot().
// Añadir como Autoload en Project Settings con nombre "BulletPool".
// ─────────────────────────────────────────────────────────────────────────────
public partial class BulletPool : Node
{
	private const int POOL_SIZE = 128;

	private readonly List<Bullet> _pool = new();

	public static BulletPool Instance { get; private set; }

	// Path de la escena de bala — ajusta si tu archivo está en otra carpeta
	private const string BULLET_PATH = "res://scenes/bullet.tscn";

	public override void _Ready()
	{
		Instance = this;
		var bulletScene = GD.Load<PackedScene>(BULLET_PATH);
		if (bulletScene == null)
		{
			GD.PushError($"BulletPool: no se encontró {BULLET_PATH}");
			return;
		}
		for (int i = 0; i < POOL_SIZE; i++)
		{
			var b = bulletScene.Instantiate<Bullet>();
			b.Visible = false;
			b.SetProcess(false);
			b.SetPhysicsProcess(false);
			AddChild(b);
			_pool.Add(b);
		}
	}

	// Llamado por cualquier entidad que dispare
	public void Shoot(
		Vector2    origin,
		Vector2    direction,
		WeaponResource weapon,
		Node       shooter,        // para no dañar al propio tirador
		float      spreadOverride = -1f) // -1 = usa el Recoil del arma
	{
		if (weapon == null) return;

		int pellets = weapon.PelletsPerShot > 0 ? weapon.PelletsPerShot : 1;
		float spread = spreadOverride >= 0 ? spreadOverride : weapon.Recoil;

		for (int p = 0; p < pellets; p++)
		{
			var b = GetFreeBullet();
			if (b == null) return;

			// Dispersión aleatoria dentro del cono del arma
			float angle = direction.Angle() + (float)GD.RandRange(-spread, spread);
			var dir = Vector2.Right.Rotated(angle);

			b.Launch(origin, dir, weapon, shooter);
		}
	}

	private Bullet GetFreeBullet()
	{
		foreach (var b in _pool)
			if (!b.Visible) return b;
		return null; // pool lleno
	}
}
