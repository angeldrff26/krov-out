using Godot;
using System.Collections.Generic;

// ═══════════════════════════════════════════════════════════════════════════════
// InventoryUI  —  Panel izquierdo ancho (400px), click-only, tooltip compacto.
//
// MECÁNICAS REFINADAS:
//   • Cuadrícula fija de 6x7 (42 slots). Panel ensanchado para evitar compresión.
//   • Auto-Equipado de Armas: Las armas se registran automáticamente en slots al refrescar.
//   • Consumibles directos: Click derecho en la cuadrícula usa el objeto inmediatamente.
//   • Ropa: Doble clic en el inventario equipa, doble clic en slot superior desequipa.
//   • Tooltip rediseñado: Más pequeño, compacto y con textos limpios sin redundancias.
// ═══════════════════════════════════════════════════════════════════════════════
public partial class InventoryUI : CanvasLayer
{
	[Signal] public delegate void ActiveSlotChangedEventHandler(int slot);

	// ── Paleta sucia ──────────────────────────────────────────────────
	private static readonly Color C_BG        = new(0.05f, 0.04f, 0.02f, 0.97f);
	private static readonly Color C_PANEL     = new(0.07f, 0.06f, 0.04f, 1f);
	private static readonly Color C_ROW       = new(0.08f, 0.07f, 0.05f, 1f);
	private static readonly Color C_ROW_SEL   = new(0.15f, 0.13f, 0.07f, 1f);
	private static readonly Color C_BORDER    = new(0.28f, 0.24f, 0.14f, 1f);
	private static readonly Color C_ACCENT    = new(0.72f, 0.62f, 0.32f, 1f);
	private static readonly Color C_TEXT      = new(0.82f, 0.80f, 0.72f, 1f);
	private static readonly Color C_DIM       = new(0.40f, 0.38f, 0.28f, 1f);
	private static readonly Color C_VAL       = new(0.52f, 0.74f, 0.32f, 1f);
	private static readonly Color C_DANGER    = new(0.82f, 0.22f, 0.14f, 1f);
	private static readonly Color C_ACTIVE    = new(0.88f, 0.72f, 0.28f, 1f);

	internal static readonly Color CStaticBorder = new(0.28f, 0.24f, 0.14f, 1f);

	// Exponer colores para los slots de la cuadrícula
	public Color AccentColor => C_ACCENT;
	public Color TextColor   => C_TEXT;
	public Color DimColor    => C_DIM;
	public Color ValColor    => C_VAL;
	public Color RowColor    => C_ROW;
	public Color RowSelColor => C_ROW_SEL;
	public Color BorderColor => C_BORDER;

	// ── Slots ropa ────────────────────────────────────────────────────
	private static readonly string[] _equipSlotNames =
	{
		"Cabeza","Torso","Sobretorso","Pantalones","Calzado","Accesorio"
	};
	private static readonly Dictionary<string, ClothingResource.EquipSlot> _slotMap = new()
	{
		{"Cabeza",     ClothingResource.EquipSlot.Cabeza},
		{"Torso",      ClothingResource.EquipSlot.Torso},
		{"Sobretorso", ClothingResource.EquipSlot.Sobretorso},
		{"Pantalones", ClothingResource.EquipSlot.Pantalones},
		{"Calzado",    ClothingResource.EquipSlot.Calzado},
		{"Accesorio",  ClothingResource.EquipSlot.Anillo},
	};

	// ── Nodos UI ──────────────────────────────────────────────────────
	private PanelContainer   _mainPanel;
	private GridContainer    _clothingGrid;
	private ClothingSlotCtrl[] _clothingSlots = new ClothingSlotCtrl[6];
	private GridContainer    _itemGrid;
	private ScrollContainer  _scrollContainer;

	// Tooltip flotante
	private PanelContainer   _tooltip;
	private Label            _ttName, _ttStats, _ttHint;

	// ── Estado ────────────────────────────────────────────────────────
	private Player          _player;
	private HealthComponent _health;
	private PlayerInventory _inv;
	private ItemData        _selectedItem;
	private float           _lastClickTime = 0f;
	private ItemData        _lastClickItem;

	public ItemData _dragItem = null;

	// ══════════════════════════════════════════════════════════════════
	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		
		_player     = GetTree().Root.GetNode<Main>("Main").GetNode<Player>("Player");
		_health     = _player.GetNode<HealthComponent>("HealthComponent");
		_inv        = _player.Inventory;
		_inv.InventoryChanged += RefreshAll;
		
		BuildUI();
		BuildTooltip();

		Visible = false;
	}

	// ── Construcción ─────────────────────────────────────────────────
	private void BuildUI()
	{
		var bd = new ColorRect();
		bd.Color = new Color(0, 0, 0, 0.28f);
		bd.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		bd.MouseFilter = Control.MouseFilterEnum.Stop;
		AddChild(bd);

		_mainPanel = new PanelContainer();
		_mainPanel.AddThemeStyleboxOverride("panel", MakeSB(C_BG, C_ACCENT, 2, 0));
		_mainPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.LeftWide);
		_mainPanel.OffsetRight = 400; // Incrementado a 400px para mayor amplitud
		AddChild(_mainPanel);

		bd.MouseFilter = Control.MouseFilterEnum.Ignore;

		var vMain = new VBoxContainer();
		vMain.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		vMain.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		vMain.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
		vMain.AddThemeConstantOverride("separation", 0);
		_mainPanel.AddChild(vMain);

		// ── Header ────────────────────────────────────────────────────
		var header = new PanelContainer();
		header.AddThemeStyleboxOverride("panel", MakeSB(new Color(0.08f, 0.07f, 0.04f, 1f), C_BORDER, 0, 10));
		vMain.AddChild(header);

		var hdrRow = new HBoxContainer();
		hdrRow.AddThemeConstantOverride("separation", 8);
		header.AddChild(hdrRow);

		var hdrLbl = MakeLbl("▸ INVENTARIO", C_ACCENT, 28);
		hdrLbl.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		hdrRow.AddChild(hdrLbl);

		var vidaLbl = MakeLbl("", C_VAL, 22);
		vidaLbl.Name = "_VidaLbl";
		hdrRow.AddChild(vidaLbl);

		vMain.AddChild(new ColorRect { Color = C_BORDER, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });

		// ── Slots de ropa ─────────────────────────────────────────────
		var clothingSep = MakeLbl("  EQUIPO RESIDENTE", C_DIM, 18);
		clothingSep.AddThemeStyleboxOverride("normal", MakeSB(new Color(0.06f, 0.05f, 0.03f, 1f), C_BORDER, 0, 6));
		vMain.AddChild(clothingSep);

		_clothingGrid = new GridContainer();
		_clothingGrid.Columns = 6;
		_clothingGrid.AddThemeConstantOverride("h_separation", 4);
		_clothingGrid.AddThemeConstantOverride("v_separation", 4);
		var clothPad = new MarginContainer();
		clothPad.AddThemeConstantOverride("margin_left",   8);
		clothPad.AddThemeConstantOverride("margin_right",  8);
		clothPad.AddThemeConstantOverride("margin_top",    6);
		clothPad.AddThemeConstantOverride("margin_bottom", 6);
		clothPad.AddChild(_clothingGrid);
		vMain.AddChild(clothPad);

		for (int i = 0; i < _equipSlotNames.Length; i++)
		{
			var slot = new ClothingSlotCtrl(this, i);
			_clothingSlots[i] = slot;
			_clothingGrid.AddChild(slot);
		}

		vMain.AddChild(new ColorRect { Color = C_BORDER, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });

		// ── Cabecera lista ────────────────────────────────────────────
		var listHeader = new HBoxContainer();
		listHeader.AddThemeStyleboxOverride("panel", MakeSB(new Color(0.06f, 0.05f, 0.03f, 1f), C_BORDER, 0, 6));
		listHeader.AddThemeConstantOverride("separation", 4);
		var pad2 = new MarginContainer();
		pad2.AddThemeConstantOverride("margin_left", 8);
		pad2.AddThemeConstantOverride("margin_right", 8);
		pad2.AddThemeConstantOverride("margin_top", 4);
		pad2.AddThemeConstantOverride("margin_bottom", 4);
		pad2.AddChild(listHeader);
		vMain.AddChild(pad2);

		var invTitle = MakeLbl("  ALMACENAMIENTO", C_DIM, 18);
		invTitle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		listHeader.AddChild(invTitle);

		var hintLbl = MakeLbl("Shift+Click: soltar | Clic Der: usar", C_DIM, 15);
		listHeader.AddChild(hintLbl);

		// ── Cuadrícula fija con scroll ────────────────────────────────
		_scrollContainer = new ScrollContainer();
		_scrollContainer.SizeFlagsVertical  = Control.SizeFlags.ExpandFill;
		_scrollContainer.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
		vMain.AddChild(_scrollContainer);

		var padGrid = new MarginContainer();
		padGrid.AddThemeConstantOverride("margin_left", 12);
		padGrid.AddThemeConstantOverride("margin_right", 12);
		padGrid.AddThemeConstantOverride("margin_top", 8);
		padGrid.AddThemeConstantOverride("margin_bottom", 8);
		_scrollContainer.AddChild(padGrid);

		_itemGrid = new GridContainer();
		_itemGrid.Columns = 6;
		_itemGrid.AddThemeConstantOverride("h_separation", 6);
		_itemGrid.AddThemeConstantOverride("v_separation", 6);
		_itemGrid.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		padGrid.AddChild(_itemGrid);

		// ── Stats en footer ───────────────────────────────────────────
		vMain.AddChild(new ColorRect { Color = C_BORDER, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });
		var statsPanel = new PanelContainer();
		statsPanel.AddThemeStyleboxOverride("panel", MakeSB(new Color(0.06f, 0.05f, 0.03f, 1f), C_BORDER, 0, 6));
		vMain.AddChild(statsPanel);

		var statGrid = new GridContainer();
		statGrid.Columns = 2;
		statGrid.AddThemeConstantOverride("h_separation", 20);
		statGrid.AddThemeConstantOverride("v_separation", 2);
		var statPad = new MarginContainer();
		statPad.AddThemeConstantOverride("margin_left", 12);
		statPad.AddThemeConstantOverride("margin_right", 12);
		statPad.AddThemeConstantOverride("margin_top", 6);
		statPad.AddThemeConstantOverride("margin_bottom", 6);
		statPad.AddChild(statGrid);
		statsPanel.AddChild(statPad);

		var statDefs = new (string name, string label)[]
		{
			("_sVidaMax", "VIDA"), ("_sRespi", "RESPIRACIÓN"),
			("_sPunteria","PUNTERÍA"), ("_sControl","CONTROL"),
			("_sProtGolpes","P.GOLPES"), ("_sProtBalas","P.BALAS"),
			("_sDestreza","DESTREZA"),("_sMedicina","MEDICINA"),
		};
		foreach (var (nm, lbl) in statDefs)
		{
			var k = MakeLbl(lbl, C_DIM, 17);
			var v = MakeLbl("—", C_TEXT, 17);
			v.Name = nm;
			statGrid.AddChild(k);
			statGrid.AddChild(v);
		}
	}

	private void BuildTooltip()
	{
		_tooltip = new PanelContainer();
		_tooltip.AddThemeStyleboxOverride("panel", MakeSB(new Color(0.05f, 0.04f, 0.02f, 0.97f), C_ACCENT, 1, 6));
		_tooltip.MouseFilter = Control.MouseFilterEnum.Ignore;
		_tooltip.Visible     = false;
		_tooltip.ZIndex      = 200;

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 2);
		// Forzamos al contenedor vertical a encogerse al tamaño de su contenido real
		vbox.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; 
		_tooltip.AddChild(vbox);

		_ttName  = MakeLbl("", C_ACCENT, 20);
		_ttStats = MakeLbl("", C_TEXT,   17); // Subido 2px (De 15 a 17)
		_ttStats.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_ttHint  = MakeLbl("", C_DIM,    14);

		vbox.AddChild(_ttName);
		vbox.AddChild(new ColorRect { Color = C_BORDER, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });
		vbox.AddChild(_ttStats);
		vbox.AddChild(_ttHint);

		AddChild(_tooltip);
	}

	// ── Toggle ────────────────────────────────────────────────────────
	public void Toggle()
	{
		Visible = !Visible;
		GetTree().Paused = Visible;
		if (Visible)
		{
			RefreshAll();
			HideTooltip();
			GetViewport().GuiReleaseFocus();
		}
		else
		{
			HideTooltip();
			_selectedItem = null;
		}
	}

	// ── Input ─────────────────────────────────────────────────────────
	public override void _Input(InputEvent @event)
	{
		if (@event.IsActionPressed("inventory"))
		{
			GetViewport().SetInputAsHandled();
			Toggle();
			return;
		}

		if (!Visible && @event is InputEventMouseButton mb && mb.Pressed)
		{
			bool hasWeapon = false;
			for (int i = 0; i < 4; i++)
				if (_inv.EquippedWeapons[i] != null) { hasWeapon = true; break; }

			if (hasWeapon)
			{
				if (mb.ButtonIndex == MouseButton.WheelUp)
				{ CycleSoloArmas(-1); GetViewport().SetInputAsHandled(); }
				else if (mb.ButtonIndex == MouseButton.WheelDown)
				{ CycleSoloArmas(1);  GetViewport().SetInputAsHandled(); }
			}
		}

		if (!Visible && @event is InputEventKey key && key.Pressed && !key.Echo)
		{
			int slot = key.Keycode switch
			{ Key.Key1 => 0, Key.Key2 => 1, Key.Key3 => 2, Key.Key4 => 3, _ => -1 };
			if (slot >= 0 && _inv.EquippedWeapons[slot] != null)
			{
				_inv.SetActiveSlot(slot);
				NotifySlotChange();
				GetViewport().SetInputAsHandled();
			}
		}
	}

	private void CycleSoloArmas(int dir)
	{
		var slots = new List<int>();
		for (int i = 0; i < 4; i++)
			if (_inv.EquippedWeapons[i] != null) slots.Add(i);
		if (slots.Count == 0) return;
		int idx = slots.IndexOf(_inv.ActiveSlot);
		if (idx < 0) idx = 0;
		else idx = ((idx + dir) % slots.Count + slots.Count) % slots.Count;
		_inv.SetActiveSlot(slots[idx]);
		NotifySlotChange();
	}

	public void DestroyInventoryItem(ItemData item)
	{
		if (item == null) return;
		
		// Evitar que destruyan ropa equipada directamente desde la cuadrícula por error
		if (IsItemEquipped(item) && item is ClothingResource)
		{
			return; 
		}

		_inv.RemoveItem(item);
		AutoEquipWeaponsInInventory(); // Recalcular armas
		_inv.EmitInventoryChanged();
		
		if (_selectedItem == item)
		{
			_selectedItem = null;
			HideTooltip();
		}
		
		RefreshAll();
	}

	private void NotifySlotChange()
	{
		EmitSignal(SignalName.ActiveSlotChanged, _inv.ActiveSlot);
		_inv.EmitInventoryChanged();
	}

	// ── Sincronización Automática de Armas ────────────────────────────
	private void AutoEquipWeaponsInInventory()
	{
		// Escribimos directamente en el array SIN llamar a EquipWeapon(),
		// porque EquipWeapon() emite InventoryChanged → RefreshAll() → aquí
		// → bucle infinito → stack overflow.
		for (int i = 0; i < 4; i++)
			_inv.EquippedWeapons[i] = null;

		int currentSlot = 0;
		foreach (var item in _inv.GetAllItems())
		{
			if (item is WeaponResource weapon && currentSlot < 4)
			{
				_inv.EquippedWeapons[currentSlot] = weapon;
				currentSlot++;
			}
		}
	}

	// ── Refresh ───────────────────────────────────────────────────────
	public void RefreshAll()
	{
		AutoEquipWeaponsInInventory();

		RefreshClothingSlots();
		RefreshItemList();
		RefreshStats();
	}

	private void RefreshClothingSlots()
	{
		for (int i = 0; i < _equipSlotNames.Length; i++)
		{
			ClothingResource equipped = null;
			if (_slotMap.TryGetValue(_equipSlotNames[i], out var es))
				_inv.EquippedClothing.TryGetValue(es, out equipped);
			_clothingSlots[i].SetItem(equipped, _equipSlotNames[i]);
		}
	}

	private void RefreshStats()
	{
		var s   = _player.Stats;
		float hp = _health.CurrentHealth;
		float hm = (float)_health.GetMaxHealth();

		SetStat("_sVidaMax",   $"{hp:0}/{hm:0}",  hp < hm * 0.3f ? C_DANGER : hp < hm * 0.6f ? C_ACTIVE : C_VAL);
		SetStat("_sRespi",     $"{s.Respiracion:0.0}s", C_TEXT);
		SetStat("_sPunteria",  $"{s.Punteria:0.#}",     C_TEXT);
		SetStat("_sControl",   $"{s.Control:0.#}",      C_TEXT);
		SetStat("_sProtGolpes",$"{s.ProtGolpes*100:0}%", C_TEXT);
		SetStat("_sProtBalas", $"{s.ProtBalas*100:0}%",  C_TEXT);
		SetStat("_sDestreza",  $"{s.Destreza:0.#}",     C_TEXT);
		SetStat("_sMedicina",  $"{s.Medicina:0.#}",     C_TEXT);

		var vidaLbl = _mainPanel.GetNodeOrNull<Label>("./_VidaLbl") ??
			_mainPanel.FindChild("_VidaLbl", true, false) as Label;
		if (vidaLbl != null)
		{
			vidaLbl.Text = $"♥ {hp:0}";
			vidaLbl.AddThemeColorOverride("font_color", hp < hm * 0.3f ? C_DANGER : hp < hm * 0.6f ? C_ACTIVE : C_VAL);
		}
	}

	private void SetStat(string name, string val, Color col)
	{
		var lbl = _mainPanel.FindChild(name, true, false) as Label;
		if (lbl == null) return;
		lbl.Text = val;
		lbl.AddThemeColorOverride("font_color", col);
	}

	private void RefreshItemList()
	{
		foreach (Node c in _itemGrid.GetChildren()) c.QueueFree();

		var items = _inv.GetAllItems();
		int totalSlots = 42; 

		for (int i = 0; i < totalSlots; i++)
		{
			if (i < items.Count)
			{
				var item = items[i];
				bool equipped = IsItemEquipped(item);
				_itemGrid.AddChild(new InventorySlotCtrl(this, item, equipped));
			}
			else
			{
				_itemGrid.AddChild(new InventorySlotCtrl(this, null, false));
			}
		}
	}

	private bool IsItemEquipped(ItemData item)
	{
		for (int i = 0; i < 4; i++)
			if (_inv.EquippedWeapons[i] == item) return true;
		foreach (var kv in _inv.EquippedClothing)
			if (kv.Value == item) return true;
		return false;
	}

	// ── Selección y equipado ──────────────────────────────────────────
	public void OnItemClicked(ItemData item)
	{
		if (item == null) return;
		float now = Time.GetTicksMsec() / 1000f;
		bool isDouble = (_lastClickItem == item && now - _lastClickTime < 0.35f);
		_lastClickTime = now;
		_lastClickItem = item;

		if (isDouble)
		{
			if (item is ClothingResource)
			{
				QuickEquip(item);
				HideTooltip();
				_selectedItem = null;
			}
		}
		else
		{
			_selectedItem = item;
			RefreshItemList();
			ShowTooltip(item);
		}
	}

	public void OnItemRightClicked(ItemData item)
	{
		if (item is MedicResource med)
		{
			UseMedic(med, item);
		}
	}

	private void QuickEquip(ItemData item)
	{
		if (item is ClothingResource c)
		{
			_inv.EquipClothing(c);
			ApplyClothingStats();
		}
		RefreshAll();
	}

	public void UnequipClothing(int slotIndex)
	{
		if (!_slotMap.TryGetValue(_equipSlotNames[slotIndex], out var es)) return;
		if (_inv.EquippedClothing.TryGetValue(es, out var old) && old != null)
		{
			_inv.EquippedClothing[es] = null;
			ApplyClothingStats();
			_inv.EmitInventoryChanged();
		}
	}

	private void ApplyClothingStats()
	{
		var s = _player.Stats;
		s.ProtGolpes = s.ProtCortadas = s.ProtBalas = 0f;
		foreach (var kv in _inv.EquippedClothing)
		{
			if (kv.Value == null) continue;
			s.ProtGolpes    += kv.Value.ProtGolpes;
			s.ProtCortadas  += kv.Value.ProtCortadas;
			s.ProtBalas     += kv.Value.ProtBalas;
		}
		s.ProtGolpes   = Mathf.Min(s.ProtGolpes,   0.95f);
		s.ProtCortadas = Mathf.Min(s.ProtCortadas,  0.95f);
		s.ProtBalas    = Mathf.Min(s.ProtBalas,     0.95f);
		RefreshStats();
	}

	public void UseQuickItem(ItemData item, int slotIndex)
	{
		if (item is MedicResource med)
		{
			UseMedic(med, item);
		}
	}

	private void UseMedic(MedicResource med, ItemData item)
	{
		switch (med.Tipo)
		{
			case MedicResource.MedicType.Medkit:
				_health.Heal(med.HealAmount);
				break;
			case MedicResource.MedicType.Bandage:
				_health.StopBleeding();
				_health.Heal(med.HealAmount);
				break;
			case MedicResource.MedicType.Antidote:
				_health.CureInfection();
				break;
		}
		_inv.RemoveItem(item);
		AutoEquipWeaponsInInventory(); // Recalcular slots automáticos tras remover ítems
		_inv.EmitInventoryChanged();
		RefreshAll();
	}

	// ── Tooltip flotante ──────────────────────────────────────────────
	public void ShowTooltip(ItemData item)
	{
		if (item == null) { HideTooltip(); return; }
		_ttName.Text  = item.ItemName.ToUpper();
		_ttStats.Text = BuildStatText(item);
		_ttHint.Text  = BuildHintText(item);

		_tooltip.Visible = true;
		
		float coordenadaX = IsStorageOpen() ? 778f : 410f;
		_tooltip.Position = new Vector2(coordenadaX, 80);
		
		_tooltip.CustomMinimumSize = new Vector2(220, 0); 
		_tooltip.ResetSize(); 
	}

	public void HideTooltip() => _tooltip.Visible = false;

	private string BuildStatText(ItemData item)
	{
		string stats = "";

		switch (item)
		{
			case WeaponResource w:
				stats = $"Mira:         {w.Mira + "x"}\n" +
						$"Daño:         {w.Damage}\n" +
						$"Crítico:      {w.CritDamage}\n" +
						$"Cadencia:     {w.FireRate:0.##}s\n" +
						$"Munición:     {w.CurrentAmmo}/{w.AmmoCapacity}\n" +
						$"Retroceso:    {w.Recoil:0.##}\n" +
						$"Pen. Armadura:{w.ArmorPenetration * 100:0}%\n" +
						$"Prob. Sangrado:{w.BleedChance * 100:0}%\n" +
						$"Prob. Aturdir: {w.StunChance * 100:0}%\n" +
						$"Prob. Quemar:  {w.BurnChance * 100:0}%\n" +
						$"Prob. Radiar:  {w.RadiationChance * 100:0}%";
				break;

			case MedicResource m:
				stats = $"Tipo:         {m.Tipo}\n" +
						$"Curación:     +{m.HealAmount} HP";
				break;

			case AmmoResource a:
				stats = $"Tipo:         {a.Tipo}\n" +
						$"Cantidad:     ×{a.Cantidad}";
				break;

			case ClothingResource c:
				stats = $"P. Golpes:    {c.ProtGolpes * 100:0}%\n" +
						$"P. Corte:     {c.ProtCortadas * 100:0}%\n" +
						$"P. Balas:     {c.ProtBalas * 100:0}%\n" +
						$"Slot:         {c.Slot}";
				break;

			case ThrowableResource t:
				stats = $"Tipo:         {t.Tipo}\n" +
						$"Daño:         {t.Damage}\n" +
						$"Radio:        {t.Radio}m";
				break;

			default:
				stats = "Objeto común";
				break;
		}

		// Añadir el valor monetario a absolutamente todos los objetos al final de sus stats
		stats += $"\nValor:        ${item.Value}";
		return stats;
	}

	private string BuildHintText(ItemData item)
	{
		bool equipped = IsItemEquipped(item);
		if (item is ClothingResource) return equipped ? "2× click → quitar" : "2× click → usar";
		if (item is MedicResource) return "clic der. → usar";
		if (item is WeaponResource) return "listo en HandEq";
		return "";
	}

	// ── Storage helpers (compatibilidad con StorageUI) ────────────────
	public bool IsStorageOpen()
	{
		var storage = GetTree().Root.GetNodeOrNull<Main>("Main")
								   ?.GetNodeOrNull<StorageUI>("StorageUI");
		return storage != null && storage.Visible;
	}

	public void MoveInventoryItemToStorage(ItemData item)
	{
		if (item == null) return;
		var storage = GetTree().Root.GetNodeOrNull<Main>("Main")
								   ?.GetNodeOrNull<StorageUI>("StorageUI");
		if (storage?.ActiveResource == null) return;

		_inv.GetAllItems().Remove(item);
		StorageManager.Instance.GetItems(storage.ActiveResource.StorageID).Add(item);
		
		AutoEquipWeaponsInInventory(); // Recalcular slots automáticamente tras enviar al baúl
		_inv.EmitInventoryChanged();
		RefreshAll();
		storage.Refresh();
	}

	public List<ItemData> GetItemsPublic() => _inv.GetAllItems();
	public bool IsSelected(ItemData item)  => item != null && item == _selectedItem;
	public PlayerInventory Inv             => _inv;

	public ItemData GetStorageDragItem()
	{
		var storage = GetTree().Root.GetNodeOrNull<Main>("Main")
								   ?.GetNodeOrNull<StorageUI>("StorageUI");
		return storage?.DragItem;
	}

	// ── Helpers estilo ────────────────────────────────────────────────
	internal static StyleBoxFlat MakeSB(Color bg, Color border, int bw = 1, int pad = 0)
	{
		var s = new StyleBoxFlat();
		s.BgColor = bg; s.BorderColor = border;
		s.BorderWidthTop = s.BorderWidthBottom = s.BorderWidthLeft = s.BorderWidthRight = bw;
		s.ContentMarginLeft = s.ContentMarginRight = s.ContentMarginTop = s.ContentMarginBottom = pad;
		return s;
	}

	private static Label MakeLbl(string text, Color color, int size)
	{
		var f   = ResourceLoader.Load<Font>("res://fonts/m5x7.ttf");
		var lbl = new Label { Text = text };
		lbl.AddThemeFontOverride("font", f);
		lbl.AddThemeFontSizeOverride("font_size", size);
		lbl.AddThemeColorOverride("font_color", color);
		lbl.MouseFilter = Control.MouseFilterEnum.Ignore;
		return lbl;
	}
}

// ═══════════════════════════════════════════════════════════════════════════════
// ClothingSlotCtrl — slot de ropa con etiqueta de slot, doble-clic para desequipar
// ═══════════════════════════════════════════════════════════════════════════════
public partial class ClothingSlotCtrl : PanelContainer
{
	private readonly InventoryUI _ui;
	private readonly int         _idx;
	private ClothingResource     _item;
	private string               _slotName;

	private static readonly Color C_BORDER = new(0.28f, 0.24f, 0.14f, 1f);
	private static readonly Color C_ACTIVE = new(0.88f, 0.72f, 0.28f, 1f);
	private static readonly Color C_DIM    = new(0.40f, 0.38f, 0.28f, 1f);
	private static readonly Color C_BG     = new(0.07f, 0.06f, 0.04f, 1f);
	private static readonly Color C_BG_EQ  = new(0.12f, 0.10f, 0.06f, 1f);

	private TextureRect _icon;
	private Label       _label;
	private float       _lastClick = 0f;

	public ClothingSlotCtrl(InventoryUI ui, int idx)
	{
		_ui  = ui;
		_idx = idx;
		CustomMinimumSize   = new Vector2(54, 54); // Ajustado proporcionalmente al nuevo ancho
		SizeFlagsHorizontal = SizeFlags.ExpandFill;
		MouseFilter             = MouseFilterEnum.Stop;
		MouseDefaultCursorShape = CursorShape.PointingHand;
		ApplyStyle(false);

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 0);
		vbox.MouseFilter = MouseFilterEnum.Ignore;
		AddChild(vbox);

		_icon = new TextureRect();
		_icon.CustomMinimumSize = new Vector2(36, 36);
		_icon.ExpandMode  = TextureRect.ExpandModeEnum.IgnoreSize;
		_icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
		_icon.MouseFilter = MouseFilterEnum.Ignore;
		_icon.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		vbox.AddChild(_icon);

		_label = new Label();
		_label.AddThemeFontOverride("font", ResourceLoader.Load<Font>("res://fonts/m5x7.ttf"));
		_label.AddThemeFontSizeOverride("font_size", 13);
		_label.AddThemeColorOverride("font_color", C_DIM);
		_label.HorizontalAlignment = HorizontalAlignment.Center;
		_label.MouseFilter         = MouseFilterEnum.Ignore;
		_label.ClipText            = true;
		vbox.AddChild(_label);
	}

	public void SetItem(ClothingResource item, string slotName)
	{
		_item     = item;
		_slotName = slotName;
		_icon.Texture = item?.Icon;
		_label.Text   = (item != null ? item.ItemName : slotName).ToUpper();
		_label.AddThemeColorOverride("font_color", item != null ? C_ACTIVE : C_DIM);
		ApplyStyle(item != null);
		TooltipText = item != null ? $"{item.ItemName}\n2× click para quitar" : slotName;
	}

	public override void _GuiInput(InputEvent @event)
	{
		if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left && !mb.Pressed)
		{
			float now = Time.GetTicksMsec() / 1000f;
			if (now - _lastClick < 0.35f && _item != null)
			{
				_ui.UnequipClothing(_idx);
				_lastClick = 0f;
			}
			else
			{
				if (_item != null) _ui.ShowTooltip(_item);
				_lastClick = now;
			}
			AcceptEvent();
		}
	}

	private void ApplyStyle(bool equipped)
	{
		var s = new StyleBoxFlat();
		s.BgColor = equipped ? C_BG_EQ : C_BG;
		s.BorderColor = equipped ? C_ACTIVE : C_BORDER;
		s.BorderWidthTop = s.BorderWidthBottom = s.BorderWidthLeft = s.BorderWidthRight = 1;
		s.ContentMarginLeft = s.ContentMarginRight = s.ContentMarginTop = s.ContentMarginBottom = 3;
		AddThemeStyleboxOverride("panel", s);
	}
}

// ═══════════════════════════════════════════════════════════════════════════════
// InventorySlotCtrl — Slot cuadrado individual para la cuadrícula fija de objetos.
// ═══════════════════════════════════════════════════════════════════════════════
public partial class InventorySlotCtrl : PanelContainer
{
	private readonly InventoryUI _ui;
	private readonly ItemData    _item;
	private readonly bool        _equipped;

	private static readonly Color C_BORDER = InventoryUI.CStaticBorder;
	private static readonly Color C_ACCENT = new(0.72f, 0.62f, 0.32f, 1f);
	private static readonly Color C_ROW    = new(0.08f, 0.07f, 0.05f, 1f);
	private static readonly Color C_SEL    = new(0.15f, 0.13f, 0.07f, 1f);

	public InventorySlotCtrl(InventoryUI ui, ItemData item, bool equipped)
	{
		_ui = ui; _item = item; _equipped = equipped;
		
		CustomMinimumSize = new Vector2(56, 56); // Ampliado a 56x56 para un estilo visual óptimo
		SizeFlagsHorizontal = SizeFlags.ExpandFill;
		SizeFlagsVertical = SizeFlags.ExpandFill;
		MouseFilter = MouseFilterEnum.Stop;

		bool sel = ui.IsSelected(item);
		var style = new StyleBoxFlat();
		style.BgColor = sel ? C_SEL : C_ROW;
		style.BorderWidthTop = style.BorderWidthBottom = style.BorderWidthLeft = style.BorderWidthRight = 1;
		style.BorderColor = equipped ? C_ACCENT : (sel ? C_ACCENT : C_BORDER);
		style.ContentMarginLeft = style.ContentMarginRight = style.ContentMarginTop = style.ContentMarginBottom = 2;
		AddThemeStyleboxOverride("panel", style);

		if (item != null)
		{
			MouseDefaultCursorShape = CursorShape.PointingHand;
			
			var center = new CenterContainer();
			center.MouseFilter = MouseFilterEnum.Ignore;
			AddChild(center);

			var icon = new TextureRect { Texture = item.Icon };
			icon.CustomMinimumSize = new Vector2(40, 40); // Iconos proporcionalmente más grandes
			icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
			icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
			icon.MouseFilter = MouseFilterEnum.Ignore;
			center.AddChild(icon);

			if (equipped)
			{
				var eMargin = new MarginContainer();
				eMargin.AddThemeConstantOverride("margin_left", 3);
				eMargin.AddThemeConstantOverride("margin_top", -1);
				eMargin.MouseFilter = MouseFilterEnum.Ignore;
				
				var eLbl = new Label { Text = "E" };
				eLbl.AddThemeFontOverride("font", ResourceLoader.Load<Font>("res://fonts/m5x7.ttf"));
				eLbl.AddThemeFontSizeOverride("font_size", 14);
				eLbl.AddThemeColorOverride("font_color", C_ACCENT);
				eLbl.MouseFilter = MouseFilterEnum.Ignore;
				
				eMargin.AddChild(eLbl);
				AddChild(eMargin);
			}

			MouseEntered += () => { if (!_ui.IsSelected(_item)) style.BgColor = new Color(0.11f, 0.10f, 0.06f, 1f); };
			MouseExited  += () => { if (!_ui.IsSelected(_item)) style.BgColor = C_ROW; };

			GuiInput += (ev) =>
			{
				if (ev is InputEventMouseButton mb)
				{
					if (mb.ButtonIndex == MouseButton.Left && !mb.Pressed)
					{
						// ¡NUEVO! Detectar Shift + Click Izquierdo para borrar
						if (Input.IsKeyPressed(Key.Shift))
						{
							_ui.DestroyInventoryItem(_item);
						}
						else if (_ui.IsStorageOpen() && _ui.IsSelected(_item))
						{
							_ui.MoveInventoryItemToStorage(_item);
						}
						else
						{
							_ui.OnItemClicked(_item);
						}
					}
					else if (mb.ButtonIndex == MouseButton.Right && !mb.Pressed)
					{
						_ui.OnItemRightClicked(_item);
					}
				}
			};
		}
		else
		{
			MouseDefaultCursorShape = CursorShape.Arrow;
		}
	}
}
