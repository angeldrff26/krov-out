using Godot;

[GlobalClass]
public partial class MedicResource : ItemData
{
	public enum MedicType { Bandage, Medkit, Antidote }

	[Export] public MedicType Tipo;

	// Bandage: cura vida por segundo (velocidad depende del stat Medicine del jugador).
	// Medkit:  cura vida de forma inmediata.
	// Antidote: cura la infección.
	// Bandage además detiene el sangrado y quemaduras de inmediato.
	[Export] public float HealAmount = 20f;     // Vida que cura (total en Medkit, por segundo en Bandage)
	[Export] public float HealDuration = 5f;    // Solo aplica a Bandage (segundos que dura el vendaje)
}
