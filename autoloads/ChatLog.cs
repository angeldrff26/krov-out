using Godot;
using System.Collections.Generic;

// ═══════════════════════════════════════════════════════════════════════════════
// ChatLog — Autoload singleton. Canal centralizado de mensajes en pantalla.
// Cualquier sistema (comercio, misiones, NPCs, eventos) emite mensajes aquí.
// Se muestra siempre en el HUD; el MarketUI lo alimenta desde TradeComponent.
//
// Registrar en Project → Autoloads como "ChatLog".
// ═══════════════════════════════════════════════════════════════════════════════
public partial class ChatLog : Node
{
	public static ChatLog Instance { get; private set; }

	[Signal] public delegate void MessageAddedEventHandler(string texto, int tipo);

	// Tipos de mensaje (para colorear en el HUD)
	public enum MsgType { Info, Buy, Sell, Warning, NPC }

	public override void _Ready() => Instance = this;

	public void Add(string texto, MsgType tipo = MsgType.Info) =>
		EmitSignal(SignalName.MessageAdded, texto, (int)tipo);

	// Atajos semánticos
	public void Bought(string itemName, int precio)  => Add($"Comprado: {itemName.ToUpper()}  −${precio}", MsgType.Buy);
	public void Sold(string itemName,   int precio)  => Add($"Vendido: {itemName.ToUpper()}  +${precio}",  MsgType.Sell);
	public void NpcSays(string npc,     string msg)  => Add($"{npc}: \"{msg}\"",                           MsgType.NPC);
	public void Warn(string msg)                     => Add(msg,                                           MsgType.Warning);
}
