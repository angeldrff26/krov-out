using Godot;
using System.Collections.Generic;

/// <summary>
/// Autoload singleton. Guarda los ítems de cada storage en memoria
/// </summary>
public partial class StorageManager : Node
{
	public static StorageManager Instance { get; private set; }
	
	public Dictionary<string, List<ItemData>> GetAllStorages() => _data;

	// storageID → lista de ítems guardados
	private readonly Dictionary<string, List<ItemData>> _data = new();

	public override void _Ready()
	{
		Instance = this;
		ProcessMode = ProcessModeEnum.Always;
	}

	// Devuelve la lista (nunca null). Crea una vacía si no existe.
	public List<ItemData> GetItems(string storageID)
	{
		if (!_data.TryGetValue(storageID, out var list))
		{
			list = new List<ItemData>();
			_data[storageID] = list;
		}
		return list;
	}

	public bool CanAdd(string storageID, int maxSlots) =>
		GetItems(storageID).Count < maxSlots;

	public bool AddItem(string storageID, int maxSlots, ItemData item)
	{
		var list = GetItems(storageID);
		if (list.Count >= maxSlots) return false;
		list.Add(item);
		return true;
	}

	public void RemoveItem(string storageID, ItemData item) =>
		GetItems(storageID).Remove(item);

	public void RemoveAt(string storageID, int index)
	{
		var list = GetItems(storageID);
		if (index >= 0 && index < list.Count)
			list.RemoveAt(index);
	}

	public void SetAllStorages(Dictionary<string, List<ItemData>> newData) 
	{
		_data.Clear();
		foreach(var kvp in newData) _data[kvp.Key] = kvp.Value;
	}
}
