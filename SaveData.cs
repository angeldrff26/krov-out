using System.Collections.Generic;

/// <summary>
/// Contenedor serializable de TODA la información de partida.
/// Agrega aquí cualquier dato nuevo: nunca romperá las firmas de GuardarPartida/CargarPartida.
/// </summary>
public class SaveData
{
	// ── Progresión ──────────────────────────────────────────────────────────────
	public int    Dia   { get; set; } = 0;
	public int    Racha { get; set; } = 0;
	public string Rol   { get; set; } = "Civil";

	// ── Inventario ──────────────────────────────────────────────────────────────
	/// <summary>Lista de resource paths de los ítems en la cuadrícula (mochila).</summary>
	public List<string> Mochila    { get; set; } = new();

	/// <summary>Slots 0-3: armas equipadas (string vacío = slot vacío).</summary>
	public List<string> Armas      { get; set; } = new();

	/// <summary>Slots 4-9: quick items equipados (string vacío = slot vacío).</summary>
	public List<string> QuickSlots { get; set; } = new();

	/// <summary>Ropa equipada: clave = nombre del EquipSlot, valor = resource path.</summary>
	public Dictionary<string, string> Ropa { get; set; } = new();

	// ── Economía ─────────────────────────────────────────────────────────────────
	public int Dinero { get; set; } = 0;

	public Dictionary<string, List<string>> Storages { get; set; } = new();
	
	// Nuevo: Guardar reputación por mercader (Key: MarketID, Value: Reputación int)
	public Dictionary<string, int> MerchantReputation { get; set; } = new();
}
