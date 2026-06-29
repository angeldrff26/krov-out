using Godot;


[GlobalClass]
// Una entrada de loot dentro de un ContainerResource.
// Define qué item puede aparecer, con qué probabilidad y en qué cantidad.

public partial class ContainerLootEntry : Resource
{
	[Export] public ItemData Item;
	[Export] public float    Chance   = 1.0f; // 0.0 - 1.0
	[Export] public int      MinQty   = 1;
	[Export] public int      MaxQty   = 1;
}
