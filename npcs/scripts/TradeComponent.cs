using Godot;

// ═══════════════════════════════════════════════════════════════════════════════
// TradeComponent — Mejoras de este sprint:
//  • PlayerSells: el ítem vendido se AGREGA al catálogo activo del mercader
//  • PlayerBuys/Sells: gana reputación con el mercader
//  • GetDisplaySellPrice: ya no acepta lo que no compra (retorna 0 como señal)
//  • Stock con cantidades (QuantityMin/Max del MarketTable)
// ═══════════════════════════════════════════════════════════════════════════════
public partial class TradeComponent : Node
{
	[Export] public MarketTable Market { get; set; }

	// Catálogo activo: ItemData → stock restante
	public System.Collections.Generic.Dictionary<ItemData, int> ActiveCatalog { get; private set; } = new();

	// ── Generar catálogo aleatorio del pool ───────────────────────────
	public void GenerateCatalog()
	{
		ActiveCatalog.Clear();
		if (Market == null || Market.ItemPool.Count == 0) return;

		int count = (int)GD.RandRange(Market.StockMin, Market.StockMax);
		count = Mathf.Min(count, Market.ItemPool.Count);

		// Fisher-Yates sobre una copia del pool
		var pool = new System.Collections.Generic.List<ItemData>(Market.ItemPool);
		for (int i = pool.Count - 1; i > 0; i--)
		{
			int j = (int)GD.RandRange(0, i);
			(pool[i], pool[j]) = (pool[j], pool[i]);
		}

		for (int i = 0; i < count; i++)
		{
			int qty = (int)GD.RandRange(Market.QuantityMin, Market.QuantityMax);
			ActiveCatalog[pool[i]] = qty;
		}
	}

	// ── Precios ───────────────────────────────────────────────────────
	private float GetRegateo()
	{
		var player = GetTree().Root.GetNodeOrNull<Main>("Main")?.GetNodeOrNull<Player>("Player");
		return player?.Stats?.Regateo ?? 1.0f;
	}

	public int GetDisplayBuyPrice(ItemData item)  => Market?.GetBuyPrice(item,  GetRegateo()) ?? 0;

	/// <summary>
	/// Retorna el precio de venta. Retorna -1 si el mercader NO acepta ese ítem,
	/// para que la UI pueda mostrar "No acepta" en lugar de un precio.
	/// </summary>
	public int GetDisplaySellPrice(ItemData item)
	{
		if (Market == null) return -1;
		if (!Market.AcceptsItem(item)) return -1;
		return Market.GetSellPrice(item, GetRegateo());
	}

	// ── Transacciones ─────────────────────────────────────────────────
	public bool PlayerBuys(ItemData item, PlayerInventory inv)
	{
		if (Market == null || item == null) return false;
		if (!ActiveCatalog.TryGetValue(item, out int stock) || stock <= 0)
		{ ChatLog.Instance?.Warn("Sin existencias."); return false; }

		int precio = GetDisplayBuyPrice(item);
		if (!(PlayerWallet.Instance?.TieneCredito(precio) ?? false))
		{ ChatLog.Instance?.Warn("Sin fondos suficientes."); return false; }

		PlayerWallet.Instance.Cobrar(precio);
		inv.AddItem(item.Duplicate() as ItemData);
		ActiveCatalog[item] = stock - 1;

		// Ganar reputación por compra
		Market.GainRep();

		ChatLog.Instance?.Bought(item.ItemName, precio);
		return true;
	}

	public bool PlayerSells(ItemData item, PlayerInventory inv)
	{
		if (Market == null || item == null) return false;
		if (item.IsMission) { ChatLog.Instance?.Warn("Ese ítem es de misión."); return false; }
		if (item.Value <= 0) { ChatLog.Instance?.Warn("Ese ítem no tiene valor."); return false; }
		if (!Market.AcceptsItem(item)) { ChatLog.Instance?.Warn("No me interesa ese ítem."); return false; }

		int precio = GetDisplaySellPrice(item);
		if (precio < 0) { ChatLog.Instance?.Warn("No me interesa ese ítem."); return false; }

		inv.RemoveItem(item);

		// Limpiar slot si era arma equipada
		if (item is WeaponResource w)
			for (int i = 0; i < inv.EquippedWeapons.Length; i++)
				if (inv.EquippedWeapons[i] == w) { inv.EquipWeapon(null, i); break; }

		PlayerWallet.Instance?.Pagar(precio);

		// ── Sell-back: el ítem vendido entra al catálogo del mercader ──
		// Buscar si ya existe una entrada con el mismo ItemName (puede ser distinta instancia)
		ItemData catalogKey = null;
		foreach (var k in ActiveCatalog.Keys)
			if (k.ItemName == item.ItemName) { catalogKey = k; break; }

		if (catalogKey != null)
			ActiveCatalog[catalogKey] += 1;
		else
			ActiveCatalog[item] = 1; // nueva entrada con el ítem vendido

		// Ganar reputación por venta
		Market.GainRep();

		ChatLog.Instance?.Sold(item.ItemName, precio);
		return true;
	}
}
