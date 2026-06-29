using Godot;
using System.Collections.Generic;

public partial class StorageUI : CanvasLayer
{
	// ── Paleta (mismo suciedad que InventoryUI) ────────────────────────
	private static readonly Color C_BG      = new(0.05f, 0.04f, 0.02f, 0.98f);
	private static readonly Color C_PANEL   = new(0.07f, 0.06f, 0.04f, 1f);
	private static readonly Color C_BORDER  = new(0.28f, 0.24f, 0.14f, 1f);
	private static readonly Color C_ACCENT  = new(0.72f, 0.62f, 0.32f, 1f);
	private static readonly Color C_TEXT    = new(0.82f, 0.80f, 0.72f, 1f);
	private static readonly Color C_DIM     = new(0.40f, 0.38f, 0.28f, 1f);
	private static readonly Color C_SLOT_BG = new(0.09f, 0.08f, 0.05f, 1f);
	private static readonly Color C_SLOT_HV = new(0.18f, 0.16f, 0.09f, 1f);
	private static readonly Color C_EMPTY   = new(0.06f, 0.05f, 0.03f, 1f);
	private static readonly Color C_HEADER  = new(0.10f, 0.09f, 0.05f, 1f);

	private const int COLS      = 5;
	private const int SLOT_SIZE = 72;

	// ── Estado ────────────────────────────────────────────────────────
	private StorageResource _resource;
	private PlayerInventory _inv;
	private GridContainer   _grid;
	private Label           _titleLabel;
	private Label           _countLabel;

	// DragItem se mantiene para compatibilidad con InventoryUI (aunque ya no hay drag)
	public ItemData DragItem { get; set; }

	private InventoryUI _invUI;

	// ══════════════════════════════════════════════════════════════════
	public override void _Ready()
	{
		Layer       = 10;
		Visible     = false;
		ProcessMode = ProcessModeEnum.Always;

		var main = GetTree().Root.GetNode<Main>("Main");
		_inv   = main.GetNode<Player>("Player").Inventory;
		_invUI = main.GetNodeOrNull<InventoryUI>("InventoryUI");

		BuildUI();
	}

	public override void _Process(double delta)
	{
		// Cerrar storage si el inventario se cierra
		if (Visible && _invUI != null && !_invUI.Visible)
			Close();
	}

	// ── Apertura / cierre ─────────────────────────────────────────────
	public void Open(StorageResource resource)
	{
		_resource = resource;
		Visible   = true;

		if (_invUI != null)
		{
			_invUI.Visible       = true;
			GetTree().Paused     = true;
			_invUI.RefreshAll();
		}

		Refresh();
	}

	public void Close()
	{
		Visible = false;
		_invUI?.Hide();
		GetTree().Paused = false;
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!Visible) return;
		if (@event is InputEventKey k && k.Pressed && k.Keycode == Key.Escape)
		{
			Close();
			GetViewport().SetInputAsHandled();
		}
	}

	// ── Construcción de la UI ─────────────────────────────────────────
	private void BuildUI()
	{
		// Panel anclado a la DERECHA (justo después del inventario que ocupa 320px)
		var panel = new PanelContainer();
		panel.AddThemeStyleboxOverride("panel", MakeSB(C_BG, C_ACCENT, 2, 0));
		panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterLeft);
		// Posicionar pegado al borde derecho del inventario (320px) con un pequeño gap
		panel.OffsetLeft   = 448;
		panel.OffsetRight  = 768;   // 320px de ancho
		panel.OffsetTop    = -260;
		panel.OffsetBottom = 260;
		panel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
		AddChild(panel);

		var root = new VBoxContainer();
		root.AddThemeConstantOverride("separation", 0);
		panel.AddChild(root);

		// ── Header ────────────────────────────────────────────────────
		var headerPanel = new PanelContainer();
		headerPanel.AddThemeStyleboxOverride("panel", MakeSB(C_HEADER, C_BORDER, 0, 10));
		root.AddChild(headerPanel);

		var headerRow = new HBoxContainer();
		headerRow.AddThemeConstantOverride("separation", 8);
		headerPanel.AddChild(headerRow);

		var storageIco = new Label();
		storageIco.Text = "▣";
		storageIco.AddThemeColorOverride("font_color", C_ACCENT);
		storageIco.AddThemeFontSizeOverride("font_size", 20);
		headerRow.AddChild(storageIco);

		var titleVbox = new VBoxContainer();
		titleVbox.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		headerRow.AddChild(titleVbox);

		_titleLabel = MakeLbl("ALMACÉN", C_ACCENT, 22);
		titleVbox.AddChild(_titleLabel);

		_countLabel = MakeLbl("—", C_DIM, 16);
		titleVbox.AddChild(_countLabel);

		var closeBtn = new Button();
		closeBtn.Text     = "✕";
		closeBtn.Flat     = true;
		closeBtn.AddThemeColorOverride("font_color", C_DIM);
		closeBtn.FocusMode = Control.FocusModeEnum.None;
		closeBtn.Pressed  += Close;
		headerRow.AddChild(closeBtn);

		// ── Separador ─────────────────────────────────────────────────
		root.AddChild(new ColorRect { Color = C_BORDER, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });

		// ── Hint ──────────────────────────────────────────────────────
		var hint = MakeLbl("  click → tomar  ·  doble click → guardar", C_DIM, 15);
		hint.AddThemeStyleboxOverride("normal", MakeSB(new Color(0.06f, 0.05f, 0.03f, 1f), C_BORDER, 0, 5));
		root.AddChild(hint);

		root.AddChild(new ColorRect { Color = C_BORDER, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });

		// ── Grid ──────────────────────────────────────────────────────
		var scrollBg = new PanelContainer();
		scrollBg.AddThemeStyleboxOverride("panel", MakeSB(C_PANEL, C_BORDER, 0, 0));
		scrollBg.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
		root.AddChild(scrollBg);

		var scroll = new ScrollContainer();
		scroll.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
		scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
		scrollBg.AddChild(scroll);

		var scrollPad = new MarginContainer();
		scrollPad.AddThemeConstantOverride("margin_left",   8);
		scrollPad.AddThemeConstantOverride("margin_right",  8);
		scrollPad.AddThemeConstantOverride("margin_top",    8);
		scrollPad.AddThemeConstantOverride("margin_bottom", 8);
		scroll.AddChild(scrollPad);

		_grid = new GridContainer();
		_grid.Columns = COLS;
		_grid.AddThemeConstantOverride("h_separation", 4);
		_grid.AddThemeConstantOverride("v_separation", 4);
		scrollPad.AddChild(_grid);
	}

	// ── Refresco de la cuadrícula ─────────────────────────────────────
	public void Refresh()
	{
		if (_resource == null) return;

		foreach (Node c in _grid.GetChildren()) c.QueueFree();

		var items = StorageManager.Instance.GetItems(_resource.StorageID);
		_titleLabel.Text = _resource.DisplayName.ToUpper();
		_countLabel.Text = $"{items.Count} / {_resource.MaxSlots}";

		for (int i = 0; i < items.Count; i++)
			_grid.AddChild(new StorageSlotControl(this, _resource, items[i], i));

		for (int i = items.Count; i < _resource.MaxSlots; i++)
			_grid.AddChild(new StorageSlotControl(this, _resource, null, i));
	}

	// ── Accesores internos ────────────────────────────────────────────
	internal PlayerInventory   Inv            => _inv;
	internal InventoryUI       InvUI          => _invUI;
	internal StorageResource   ActiveResource => _resource;

	internal static StyleBoxFlat MakeSB(Color bg, Color border, int bw, int pad)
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
// StorageSlotControl — slot del storage.
// Click → mover al inventario del jugador (sin equipar, sin efecto secundario).
// ═══════════════════════════════════════════════════════════════════════════════
public partial class StorageSlotControl : PanelContainer
{
	private static readonly Color C_SLOT_BG = new(0.09f, 0.08f, 0.05f, 1f);
	private static readonly Color C_SLOT_HV = new(0.18f, 0.16f, 0.09f, 1f);
	private static readonly Color C_BORDER  = new(0.28f, 0.24f, 0.14f, 1f);
	private static readonly Color C_ACCENT  = new(0.72f, 0.62f, 0.32f, 1f);
	private static readonly Color C_TEXT    = new(0.82f, 0.80f, 0.72f, 1f);
	private static readonly Color C_DIM     = new(0.40f, 0.38f, 0.28f, 1f);
	private static readonly Color C_EMPTY   = new(0.06f, 0.05f, 0.03f, 1f);

	private readonly StorageUI       _storageUI;
	private readonly StorageResource _resource;
	private readonly ItemData        _item;
	private readonly int             _index;

	public StorageSlotControl(StorageUI ui, StorageResource res, ItemData item, int index)
	{
		_storageUI = ui;
		_resource  = res;
		_item      = item;
		_index     = index;

		CustomMinimumSize   = new Vector2(54, 64);
		SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		MouseFilter         = MouseFilterEnum.Stop;
		MouseDefaultCursorShape = item != null ? CursorShape.PointingHand : CursorShape.Arrow;

		ApplyNormalStyle();
		BuildContent();
	}

	public override void _GuiInput(InputEvent @event)
	{
		if (_item == null) return;

		if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left && !mb.Pressed)
		{
			// Mover item al inventario del jugador (sin equipar)
			var inv = _storageUI.InvUI;
			if (inv == null) return;

			StorageManager.Instance.GetItems(_resource.StorageID).Remove(_item);
			inv.Inv.GetAllItems().Add(_item);
			inv.Inv.EmitInventoryChanged();

			inv.RefreshAll();
			_storageUI.Refresh();
			AcceptEvent();
		}
	}

	private void BuildContent()
	{
		if (_item == null)
		{
			var empty = new Label { Text = "·" };
			empty.AddThemeColorOverride("font_color", C_DIM);
			empty.AddThemeFontSizeOverride("font_size", 20);
			empty.HorizontalAlignment = HorizontalAlignment.Center;
			empty.VerticalAlignment   = VerticalAlignment.Center;
			empty.SetAnchorsPreset(Control.LayoutPreset.FullRect);
			empty.MouseFilter = MouseFilterEnum.Ignore;
			AddChild(empty);
			return;
		}

		TooltipText = _item.ItemName;

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 2);
		vbox.MouseFilter = MouseFilterEnum.Ignore;
		AddChild(vbox);

		var iconWrapper = new CenterContainer();
		iconWrapper.SizeFlagsVertical = SizeFlags.ExpandFill;
		iconWrapper.MouseFilter       = MouseFilterEnum.Ignore;

		var icon = new TextureRect { Texture = _item.Icon };
		icon.CustomMinimumSize = new Vector2(38, 38);
		icon.ExpandMode  = TextureRect.ExpandModeEnum.IgnoreSize;
		icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
		icon.MouseFilter = MouseFilterEnum.Ignore;
		iconWrapper.AddChild(icon);
		vbox.AddChild(iconWrapper);

		var sepLine = new ColorRect { Color = C_BORDER };
		sepLine.CustomMinimumSize = new Vector2(0, 1);
		sepLine.MouseFilter       = MouseFilterEnum.Ignore;
		vbox.AddChild(sepLine);

		var lbl = new Label { Text = _item.ItemName.ToUpper() };
		lbl.AddThemeFontOverride("font", ResourceLoader.Load<Font>("res://fonts/m5x7.ttf"));
		lbl.AddThemeColorOverride("font_color", C_TEXT);
		lbl.AddThemeFontSizeOverride("font_size", 11);
		lbl.HorizontalAlignment = HorizontalAlignment.Center;
		lbl.AutowrapMode        = TextServer.AutowrapMode.Word;
		lbl.MouseFilter         = MouseFilterEnum.Ignore;
		vbox.AddChild(lbl);
	}

	private void ApplyNormalStyle()
	{
		AddThemeStyleboxOverride("panel",
			_item != null
				? StorageUI.MakeSB(C_SLOT_BG, C_BORDER, 1, 3)
				: StorageUI.MakeSB(C_EMPTY,   C_DIM,    1, 3));
	}

	private void ApplyHoverStyle() =>
		AddThemeStyleboxOverride("panel", StorageUI.MakeSB(C_SLOT_HV, C_ACCENT, 1, 3));

	public override void _Notification(int what)
	{
		base._Notification(what);
		if      (what == NotificationMouseEnter) ApplyHoverStyle();
		else if (what == NotificationMouseExit)  ApplyNormalStyle();
	}
}
