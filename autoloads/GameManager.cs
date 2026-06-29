using Godot;
using System.Collections.Generic;

public partial class GameManager : Node
{
	public static GameManager Instance { get; private set; }
	public int    SlotActivo       { get; set; } = 1;
	public string RolSeleccionado  { get; set; } = "Civil";

	public override void _Ready()
	{
		Instance = this;
	}

	// ════════════════════════════════════════════════════════════════════════════
	//  UTILIDADES DE SLOT
	// ════════════════════════════════════════════════════════════════════════════

	public bool SlotTieneDatos(int slot) =>
		FileAccess.FileExists($"user://save_slot_{slot}.json");

	public int ObtenerDiaDeSlot(int slot)
	{
		if (!SlotTieneDatos(slot)) return 0;
		using var file = FileAccess.Open($"user://save_slot_{slot}.json", FileAccess.ModeFlags.Read);
		if (file == null) return 0;
		var json = new Json();
		if (json.Parse(file.GetAsText()) == Error.Ok)
		{
			var datos = (Godot.Collections.Dictionary)json.Data;
			if (datos.ContainsKey("Dia")) return datos["Dia"].AsInt32();
		}
		return 0;
	}

	public void BorrarSlot(int slot)
	{
		string path = $"user://save_slot_{slot}.json";
		if (FileAccess.FileExists(path))
		{
			DirAccess.RemoveAbsolute(path);
			GD.Print($"[GameManager] Slot {slot} borrado correctamente.");
		}
	}

	// ════════════════════════════════════════════════════════════════════════════
	//  GUARDADO  —  única firma, infinitamente extensible
	// ════════════════════════════════════════════════════════════════════════════

	/// <summary>
	/// Serializa el objeto <see cref="SaveData"/> completo a JSON y lo escribe en disco.
	/// Para añadir un dato nuevo al juego basta con añadirlo a <see cref="SaveData"/>;
	/// esta firma nunca cambia.
	/// </summary>
	public void GuardarPartida(SaveData data)
	{
		var datos = new Godot.Collections.Dictionary
		{
			{ "Dia",   data.Dia   },
			{ "Racha", data.Racha },
			{ "Rol",   data.Rol   },
			{ "Dinero", data.Dinero }
		};

		var arrMochila = new Godot.Collections.Array();
		foreach (var m in data.Mochila)    arrMochila.Add(m);
		datos["Mochila"] = arrMochila;

		var arrArmas = new Godot.Collections.Array();
		foreach (var a in data.Armas)      arrArmas.Add(a);
		datos["Armas"] = arrArmas;

		var arrQuick = new Godot.Collections.Array();
		foreach (var q in data.QuickSlots) arrQuick.Add(q);
		datos["QuickSlots"] = arrQuick;

		var dictRopa = new Godot.Collections.Dictionary();
		foreach (var kvp in data.Ropa)     dictRopa[kvp.Key] = kvp.Value;
		datos["Ropa"] = dictRopa;

		var dictStorages = new Godot.Collections.Dictionary();
		foreach (var kvp in data.Storages)
		{
			var arrItems = new Godot.Collections.Array();
			foreach (var itemPath in kvp.Value) arrItems.Add(itemPath);
			dictStorages[kvp.Key] = arrItems;
		}
		datos["Storages"] = dictStorages;

		string jsonString = Json.Stringify(datos, "\t");
		using var file = FileAccess.Open(
			$"user://save_slot_{SlotActivo}.json", FileAccess.ModeFlags.Write);
		file.StoreString(jsonString);

		GD.Print($"[GameManager] Partida guardada en Slot {SlotActivo}. " +
				 $"Día: {data.Dia} | Racha: {data.Racha} | Mochila: {data.Mochila.Count} ítems");
	}

	// ════════════════════════════════════════════════════════════════════════════
	//  CARGA  —  única firma, infinitamente extensible
	// ════════════════════════════════════════════════════════════════════════════

	/// <summary>
	/// Lee el JSON del slot activo y devuelve un <see cref="SaveData"/> listo para usar.
	/// Devuelve <c>null</c> si el slot no existe o el JSON está corrupto.
	/// Los campos ausentes en el JSON (datos de versiones anteriores) conservan
	/// su valor por defecto definido en <see cref="SaveData"/>.
	/// </summary>
	public SaveData CargarPartida()
	{
		if (!SlotTieneDatos(SlotActivo)) return null;

		using var file = FileAccess.Open(
			$"user://save_slot_{SlotActivo}.json", FileAccess.ModeFlags.Read);
		if (file == null) return null;

		var json = new Json();
		if (json.Parse(file.GetAsText()) != Error.Ok) return null;

		var datos = (Godot.Collections.Dictionary)json.Data;
		var save  = new SaveData();

		if (datos.ContainsKey("Dia"))    save.Dia    = datos["Dia"].AsInt32();
		if (datos.ContainsKey("Racha"))  save.Racha  = datos["Racha"].AsInt32();
		if (datos.ContainsKey("Rol"))    save.Rol    = datos["Rol"].AsString();
		if (datos.ContainsKey("Dinero")) save.Dinero = datos["Dinero"].AsInt32();

		if (datos.ContainsKey("Mochila"))
			foreach (var item in datos["Mochila"].AsGodotArray())
			{
				string path = item.AsString();
				if (!string.IsNullOrEmpty(path)) save.Mochila.Add(path);
			}

		if (datos.ContainsKey("Armas"))
			foreach (var item in datos["Armas"].AsGodotArray())
			{
				string path = item.AsString();
				// Preservamos slots vacíos para mantener la correspondencia de índice
				save.Armas.Add(path);
			}

		if (datos.ContainsKey("QuickSlots"))
			foreach (var item in datos["QuickSlots"].AsGodotArray())
			{
				string path = item.AsString();
				save.QuickSlots.Add(path);
			}

		if (datos.ContainsKey("Ropa"))
		{
			var ropaDict = datos["Ropa"].AsGodotDictionary();
			foreach (var key in ropaDict.Keys)
				save.Ropa[key.AsString()] = ropaDict[key].AsString();
		}

		if (datos.ContainsKey("Storages"))
		{
			var storagesDict = datos["Storages"].AsGodotDictionary();
			foreach (var key in storagesDict.Keys)
			{
				var list = new System.Collections.Generic.List<string>();
				foreach (var item in storagesDict[key].AsGodotArray())
				{
					string p = item.AsString();
					if (!string.IsNullOrEmpty(p)) list.Add(p);
				}
				save.Storages[key.AsString()] = list;
			}
		}

		GD.Print($"[GameManager] Partida cargada de Slot {SlotActivo}. " +
				 $"Día: {save.Dia} | Racha: {save.Racha}");
		return save;
	}
}
