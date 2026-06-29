using Godot;

[GlobalClass]
public partial class BookResource : ItemData
{
	// Stat que mejora al leer/ver el libro y cuánto la mejora.
	// Usar el mismo nombre de campo que en MercenaryStats para aplicarlo por reflexión o switch.
	[Export] public string StatName  = "";   // Ej: "Strength", "Medicine", "Agility"
	[Export] public int    StatBonus = 1;
}
