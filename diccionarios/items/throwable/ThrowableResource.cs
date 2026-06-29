using Godot;
using System;

[GlobalClass]
public partial class ThrowableResource : ItemData
{
	public enum ThrowableType { Explosive, Incendiary}

	[Export] public ThrowableType Tipo;
	[Export] public int Damage = 50;
	[Export] public float Radio = 5.0f;
	[Export] public float TiempoMecha = 3.0f; // duracion para explotar tras lanzar, si aplica.
	[Export] public float effectDuration = 7.0f; // duracion del fuego si aplica.
}
