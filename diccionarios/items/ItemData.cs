using Godot;
using System;

[GlobalClass]
public partial class ItemData : Resource
{
	[ExportGroup("Información Básica")]
	[Export] public string ItemName  = "Item";
	[Export] public string ItemID    = "";
	[Export] public Texture2D Icon;
	
	[ExportGroup("Propiedades")]
	[Export] public int Value        = 0;         // Valor en dinero
	[Export] public bool IsMission   = false;     // Si es item de misión
	[Export] public int Level        = 0;         // Nivel del item (estrella en la UI)
	[Export] public int StackMax     = 99; //armas, vestimenta, throwable y books solo 1
}
