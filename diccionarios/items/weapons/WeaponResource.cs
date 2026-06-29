using Godot;

[GlobalClass]
public partial class WeaponResource : ItemData
{
	public enum WeaponType
	{
		Pistol,       // Semi | Ligera | < 25m   | Equilibrada
		SMG,          // Auto | Ligera | < 50m   | Cadencia Máxima
		AssaultRifle, // Auto | Ligera | 50-200m | Versátil

		Revolver,     // Semi | Pesada | < 50m   | Daño Alto
		Rifle,        // Auto | Pesada | 100-300m| Daño + Retroceso
		Sniper,       // Semi | Pesada | > 400m  | Daño Letal
		LMG,          // Auto | Pesada | 50-200m | Fuego Continuo

		Shotgun,      // Semi | Perdigón | < 15m | Dispersión

		NONE
	}

	public enum AmmoType { Light, Heavy, Shells, NONE }

	// true = dispara al mantener. false = dispara al click.
	[Export] public bool IsAutomatic = false;
	
	[Export] public AudioStream SonidoDisparo;

	[Export] public string AnimID; // "Uzi" -> el player busca idle_uzi / walk_uzi

	[Export] public int Damage = 10;
	[Export] public int CritDamage = 30;         // Daño de headshot
	[Export] public float Distance = 100f;        // Distancia a la que la bala empieza a perder daño
	[Export] public float Recoil = 0.05f;         // Radio de dispersión de balas
	[Export] public float Mira = 3.0f;            // Zoom de la cámara al equipar el arma
	[Export] public float FireRate = 0.15f;       // Tiempo en segundos entre disparos

	[Export] public AmmoType RequiredAmmo = AmmoType.NONE;
	[Export] public int AmmoCapacity = 30;
	[Export] public int CurrentAmmo = 0;
	[Export] public float TimeReload = 2.0f;

	[Export] public int PelletsPerShot = 1;       // Para escopetas: perdigones por disparo

	// Probabilidades de efectos de estado al impactar (0.0 - 1.0)
	[Export] public float BleedChance     = 0f;
	[Export] public float BurnChance      = 0f;
	[Export] public float StunChance      = 0f;
	[Export] public float RadiationChance = 0f;

	// Porcentaje de protección que ignora el arma.
	// Si usa Heavy o Shells, se suma el 45% adicional al aplicar el daño.
	[Export] public float ArmorPenetration = 0f;
}
