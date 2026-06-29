using Godot;
using Godot.Collections;

// ═══════════════════════════════════════════════════════════════════════════════
// MarketTable — Resource con REGLAS + IDENTIDAD del mercader.
// El nombre vive aquí, no en el SpriteFrames.
//
// Nueva mecánica: Reputación
//   Cada transacción con este mercader sube su Reputacion (0.0–2.0).
//   Reputacion actúa como multiplicador adicional sobre Regateo:
//     precio_compra  = valor / (regateo * reputacionMult)
//     precio_venta   = valor * (regateo * reputacionMult)
//   Con reputacion max (2.0) + regateo max (2.0) → precios muy favorables.
// ═══════════════════════════════════════════════════════════════════════════════
[GlobalClass]
public partial class MarketTable : Resource
{
	// ── Identidad del mercader ────────────────────────────────────────
	[Export] public string NPCName  { get; set; } = "Desconocido";
	[Export] public string Greeting { get; set; } = "¿Qué necesitas?";

	// ── Pool de ítems que el NPC PUEDE vender ─────────────────────────
	[Export] public Array<ItemData> ItemPool { get; set; } = new();

	// ── Cuántos ítems distintos aparecen por día en el catálogo ───────
	[Export] public int StockMin    { get; set; } = 3;
	[Export] public int StockMax    { get; set; } = 8;

	// ── Cantidad máxima de cada ítem en el stock inicial ──────────────
	[Export] public int QuantityMin { get; set; } = 1;
	[Export] public int QuantityMax { get; set; } = 3;

	// ── Categorías que el NPC acepta COMPRAR del jugador ─────────────
	[Export] public bool BuysWeapons    { get; set; } = true;
	[Export] public bool BuysAmmo       { get; set; } = true;
	[Export] public bool BuysMeds       { get; set; } = true;
	[Export] public bool BuysClothing   { get; set; } = false;
	[Export] public bool BuysThrowables { get; set; } = true;
	[Export] public bool BuysJunk       { get; set; } = true;

	// ── Reputación ────────────────────────────────────────────────────
	// 4 fases: Stranger → Acquaintance → Regular → Friend
	// Rango: 0 → 300 transacciones acumuladas (int, sin decimales flotantes)
	//   0–9    → Stranger       (sin bonus)
	//   10–49  → Acquaintance   (+2% precio compra, +2% precio venta)
	//   50–149 → Regular        (+4% precio compra, +4% precio venta)
	//   150+   → Friend         (+5% precio compra, +5% precio venta)
	// El bonus máximo es +5%: cosmético, no game-breaking.
	[Export] public int RepXP { get; set; } = 0;

	// ── Precios ───────────────────────────────────────────────────────
	// La reputación añade un bonus porcentual PEQUEÑO encima del regateo base.
	private float RepBonus() => RepXP switch
	{
		< 10  => 0.00f,
		< 50  => 0.02f,
		< 150 => 0.04f,
		_     => 0.05f
	};

	// NPC→Jugador (jugador compra): regateo baja el precio, rep baja un poco más
	public int GetBuyPrice(ItemData item, float regateo) =>
		Mathf.Max(1, Mathf.RoundToInt(item.Value / Mathf.Max(regateo + RepBonus(), 0.1f)));

	// Jugador→NPC (jugador vende): rep sube ligeramente lo que recibe
	public int GetSellPrice(ItemData item, float regateo) =>
		Mathf.Max(1, Mathf.RoundToInt(item.Value * (regateo + RepBonus()) * 0.6f));

	// ── Progresión de reputación ──────────────────────────────────────
	// +1 XP por transacción. Requiere muchas para subir de fase.
	public void GainRep() => RepXP = Mathf.Min(300, RepXP + 1);

	public int  GetRepTier()   => RepXP switch { < 10 => 0, < 50 => 1, < 150 => 2, _ => 3 };
	public string GetRepLabel() => RepXP switch
	{
		< 10  => "Stranger",
		< 50  => "Acquaintance",
		< 150 => "Regular",
		_     => "Friend"
	};

	public Color GetRepColor() => RepXP switch
	{
		< 10  => new Color(0.55f, 0.50f, 0.40f),
		< 50  => new Color(0.70f, 0.65f, 0.40f),
		< 150 => new Color(0.52f, 0.74f, 0.32f),
		_     => new Color(0.92f, 0.82f, 0.22f)
	};

	// Progreso dentro de la fase actual (0.0 → 1.0) para la barra de UI
	public float GetRepProgress() => RepXP switch
	{
		< 10  => RepXP / 10f,
		< 50  => (RepXP - 10)  / 40f,
		< 150 => (RepXP - 50)  / 100f,
		_     => 1f
	};

	// ── Filtro de aceptación ──────────────────────────────────────────
	public bool AcceptsItem(ItemData item) => item switch
	{
		WeaponResource    => BuysWeapons,
		AmmoResource      => BuysAmmo,
		MedicResource     => BuysMeds,
		ClothingResource  => BuysClothing,
		ThrowableResource => BuysThrowables,
		_                 => BuysJunk,
	};
}
