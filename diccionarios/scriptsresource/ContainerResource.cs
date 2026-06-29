using Godot;
using System.Collections.Generic;

[GlobalClass]
public partial class ContainerResource : Resource
{
	[Export] public string    ContainerName = "Caja";
	[Export] public Texture2D Sprite;

	[Export] public string RequiredKeyID = "";

	[Export] public Godot.Collections.Array<ContainerLootEntry> LootTable = new();

	public List<ItemData> RollLoot()
	{
		var result = new List<ItemData>();
		var rng    = new RandomNumberGenerator();
		rng.Randomize();

		foreach (var entry in LootTable)
		{
			if (entry?.Item == null) continue;
			if (rng.Randf() <= entry.Chance)
			{
				int qty = rng.RandiRange(entry.MinQty, entry.MaxQty);
				for (int i = 0; i < qty; i++)
					result.Add((ItemData)entry.Item.Duplicate(false));
			}
		}
		return result;
	}
}
