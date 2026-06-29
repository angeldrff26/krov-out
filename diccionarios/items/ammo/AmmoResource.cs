using Godot;

[GlobalClass]
public partial class AmmoResource : ItemData
{
	[Export] public WeaponResource.AmmoType Tipo = WeaponResource.AmmoType.NONE;
	[Export] public int Cantidad = 30;

	// Heavy y Shells ignoran el 45% de la protección del enemigo (se suma a ArmorPenetration del arma).
}
