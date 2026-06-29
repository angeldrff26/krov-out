using Godot;
using System.Collections.Generic;

public partial class PlayerInventory : Node
{
	// ── Inventario general plano (Cuadrícula de 42 slots gestionada por UI) ──
	private List<ItemData> _items = new();

	// ── Armas auto-equipadas desde el almacenamiento ───────────────────────
	public WeaponResource[] EquippedWeapons = new WeaponResource[4];
	public int              ActiveSlot      = 0; // 0 a 3 (Slots de armas)

	// ── Ropa equipada ────────────────────────────────────────────────────────
	public Dictionary<ClothingResource.EquipSlot, ClothingResource> EquippedClothing = new();

	// ── Señales ──────────────────────────────────────────────────────────────
	[Signal] public delegate void InventoryChangedEventHandler();
	[Signal] public delegate void ItemPickedUpEventHandler(string itemName);
	[Signal] public delegate void ItemDroppedEventHandler(string itemName);

	// ── Muerte — pierde todo excepto ítems de misión ────────────────────────
	public void LimpiarSesion()
	{
		// Conservar solo ítems de misión
		_items = _items.FindAll(i => i.IsMission);

		// Limpiar armas y ropa equipada
		for (int i = 0; i < 4; i++) EquippedWeapons[i] = null;
		EquippedClothing.Clear();

		EmitSignal(SignalName.InventoryChanged);
	}

	// ── Gestión de Almacenamiento Plano ──────────────────────────────────────
	public void AddItem(ItemData item)
	{
		_items.Add(item);
		
		if (item is WeaponResource)
		{
			AutoEquipWeaponsInBackground();
		}

		EmitSignal(SignalName.InventoryChanged);
		EmitSignal(SignalName.ItemPickedUp, item.ItemName);
	}

	public void RemoveItem(ItemData item)
	{
		if (!_items.Remove(item)) return;
		EmitSignal(SignalName.InventoryChanged);
		EmitSignal(SignalName.ItemDropped, item.ItemName);
	}

	private void AutoEquipWeaponsInBackground()
	{
		for (int i = 0; i < 4; i++)
		{
			EquippedWeapons[i] = null;
		}

		int currentSlot = 0;
		foreach (var item in _items)
		{
			if (item is WeaponResource weapon)
			{
				if (currentSlot < 4)
				{
					EquippedWeapons[currentSlot] = weapon;
					currentSlot++;
				}
			}
		}
	}

	public ItemData FindFirst(string itemID) => _items.Find(i => i.ItemID == itemID);
	public bool     HasItem(string itemID)   => FindFirst(itemID) != null;
	public List<ItemData> GetAllItems()      => _items;
	public void EmitInventoryChanged()       => EmitSignal(SignalName.InventoryChanged);

	// ── Sistema de Armas (Mano Activa) ───────────────────────────────────────

	// Devuelve el arma activa en base al slot actual (0-3)
	public ItemData GetActiveItem()
	{
		if (ActiveSlot >= 0 && ActiveSlot < 4) return EquippedWeapons[ActiveSlot];
		return null;
	}

	// Compatibilidad heredada para sistemas de disparo/animación
	public WeaponResource GetActiveWeapon() => GetActiveItem() as WeaponResource;

	public void EquipWeapon(WeaponResource weapon, int slot)
	{
		if (slot < 0 || slot > 3) return;
		EquippedWeapons[slot] = weapon;
		EmitSignal(SignalName.InventoryChanged);
	}

	// Cicla únicamente entre las 4 armas disponibles (vía rueda del ratón)
	public void CycleSlot(int dir)
	{
		ActiveSlot = ((ActiveSlot + dir) % 4 + 4) % 4;
		EmitSignal(SignalName.InventoryChanged);
	}

	public void SetActiveSlot(int slot)
	{
		if (slot < 0 || slot > 3) return;
		ActiveSlot = slot;
		EmitSignal(SignalName.InventoryChanged);
	}

	// ── Ropa ─────────────────────────────────────────────────────────────────
	public void EquipClothing(ClothingResource clothing)
	{
		EquippedClothing[clothing.Slot] = clothing;
		EmitSignal(SignalName.InventoryChanged);
	}

	// ── Munición ─────────────────────────────────────────────────────────────
	public int GetAmmoCount(WeaponResource.AmmoType type)
	{
		int total = 0;
		foreach (var item in _items)
			if (item is AmmoResource a && a.Tipo == type)
				total += a.Cantidad;
		return total;
	}

	public int ConsumeAmmo(WeaponResource.AmmoType type, int amount)
	{
		int remaining = amount;
		var toRemove  = new List<ItemData>();

		foreach (var item in _items)
		{
			if (remaining <= 0) break;
			if (item is AmmoResource a && a.Tipo == type)
			{
				int take   = Mathf.Min(a.Cantidad, remaining);
				a.Cantidad -= take;
				remaining  -= take;
				if (a.Cantidad == 0) toRemove.Add(item);
			}
		}

		foreach (var item in toRemove) _items.Remove(item);
		EmitSignal(SignalName.InventoryChanged);
		return amount - remaining;
	}

	public List<ItemData> ObtenerItemsMochila() => _items ?? new List<ItemData>();

	public WeaponResource[] ObtenerArmasEquipadas() => EquippedWeapons;
}
