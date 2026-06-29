using Godot;

[GlobalClass]
public partial class ClothingResource : ItemData
{
	public enum EquipSlot
	{
		Cabeza, Cara, Collar, Torso, Sobretorso,
		Pantalones, Rodilleras, Calzado,
		Anillo, Codera, Guante, Muneca
	}

	[Export] public EquipSlot Slot;

	// Protecciones (0.0 = ninguna, 1.0 = total)
	[Export] public float ProtGolpes   = 0f;
	[Export] public float ProtCortadas = 0f;
	[Export] public float ProtBalas    = 0f;

	// Tiempo extra de respiración que añade (para mascarillas y máscaras de gas)
	[Export] public float ExtraBreath  = 0f;

	// Mejoras de stats que otorga al equiparse (usar MercenaryStats como referencia para los nombres)
	// Por ahora como campos planos; ampliar si el sistema de stats crece.
	[Export] public int BonusStrength  = 0;
	[Export] public int BonusAgility   = 0;
	[Export] public int BonusMedicine  = 0;
}
