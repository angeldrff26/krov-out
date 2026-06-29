using Godot;
using System.Collections.Generic;

// ═══════════════════════════════════════════════════════════════════════════════
// MarketUI — misma paleta sucia que InventoryUI y StorageUI.
// Sin cambios en mecánicas de compra/venta, solo visual y estilo.
// ═══════════════════════════════════════════════════════════════════════════════
public partial class MarketUI : CanvasLayer
{
	private static readonly Color C_BG      = new(0.05f, 0.04f, 0.02f, 0.98f);
	private static readonly Color C_BG2     = new(0.07f, 0.06f, 0.04f, 1f);
	private static readonly Color C_BORDER  = new(0.28f, 0.24f, 0.14f, 1f);
	private static readonly Color C_ACCENT  = new(0.72f, 0.62f, 0.32f, 1f);
	private static readonly Color C_TEXT    = new(0.82f, 0.80f, 0.72f, 1f);
	private static readonly Color C_DIM     = new(0.40f, 0.38f, 0.28f, 1f);
	private static readonly Color C_VAL     = new(0.52f, 0.74f, 0.32f, 1f);
	private static readonly Color C_DANGER  = new(0.82f, 0.22f, 0.14f, 1f);
	private static readonly Color C_SELL    = new(0.90f, 0.72f, 0.28f, 1f);
	private static readonly Color C_BUY     = new(0.36f, 0.78f, 0.44f, 1f);
	private static readonly Color C_REJECT  = new(0.28f, 0.22f, 0.14f, 1f);
	private static readonly Color C_HEADER  = new(0.08f, 0.07f, 0.04f, 1f);

	private TradeComponent  _trade;
	private PlayerInventory _inv;
	private string          _npcName;
	private int             _lastDia = -1;

	private Label         _titleLabel;
	private Label         _walletLabel;
	private VBoxContainer _playerList;
	private VBoxContainer _catalogList;
	private Label         _repLabel;
	private ColorRect     _repBarFill;
	private Font          _font;

	// ═════════════════════════════════════════════════════════════════
	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		Visible     = false;
		Layer       = 10;
		_font       = ResourceLoader.Load<Font>("res://fonts/m5x7.ttf");
		BuildUI();
		if (PlayerWallet.Instance != null)
			PlayerWallet.Instance.DineroChanged += (_) => RefreshWallet();
	}

	// ── API pública ───────────────────────────────────────────────────
	public void Open(TradeComponent trade, PlayerInventory inv, string npcName)
	{
		_trade   = trade;
		_inv     = inv;
		_npcName = npcName;

		int diaActual = GetTree().Root.GetNodeOrNull<Main>("Main")?.DiaActual ?? 0;
		if (_lastDia != diaActual)
		{
			_trade.GenerateCatalog();
			_lastDia = diaActual;
		}

		var invUI = GetTree().Root.GetNodeOrNull<Main>("Main")?.GetNodeOrNull<InventoryUI>("InventoryUI");
		if (invUI != null && invUI.Visible)
			invUI.Visible = false;

		GetTree().Paused = true;
		Visible = true;
		RefreshAll();
	}

	public void Close()
	{
		if (!Visible) return;
		Visible = false;
		GetTree().Paused = false;
	}

	// ── Build ─────────────────────────────────────────────────────────
	private void BuildUI()
	{
		// Backdrop
		var backdrop = new ColorRect();
		backdrop.Color = new Color(0, 0, 0, 0.55f);
		backdrop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		backdrop.MouseFilter = Control.MouseFilterEnum.Stop;
		AddChild(backdrop);

		var margin = new MarginContainer();
		margin.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		margin.AddThemeConstantOverride("margin_left",   160);
		margin.AddThemeConstantOverride("margin_right",  160);
		margin.AddThemeConstantOverride("margin_top",    50);
		margin.AddThemeConstantOverride("margin_bottom", 50);
		AddChild(margin);

		var root = new PanelContainer();
		root.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		root.SizeFlagsVertical   = Control.SizeFlags.ExpandFill;
		root.AddThemeStyleboxOverride("panel", MakeSB(C_BG, C_ACCENT, 2, 0));
		margin.AddChild(root);

		var vMain = new VBoxContainer();
		vMain.AddThemeConstantOverride("separation", 0);
		root.AddChild(vMain);

		// ── Header ────────────────────────────────────────────────────
		var header = new PanelContainer();
		header.AddThemeStyleboxOverride("panel", MakeSB(C_HEADER, C_BORDER, 0, 10));
		vMain.AddChild(header);

		var headerRow = new HBoxContainer();
		headerRow.AddThemeConstantOverride("separation", 12);
		header.AddChild(headerRow);

		_titleLabel = MakeLbl("◈  TRADE", C_ACCENT, 28);
		_titleLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		headerRow.AddChild(_titleLabel);

		// Reputación
		var repBox = new VBoxContainer();
		repBox.AddThemeConstantOverride("separation", 2);
		headerRow.AddChild(repBox);

		_repLabel = MakeLbl("—", C_DIM, 18);
		_repLabel.HorizontalAlignment = HorizontalAlignment.Right;
		repBox.AddChild(_repLabel);

		var repBarBg = new PanelContainer();
		repBarBg.CustomMinimumSize = new Vector2(90, 6);
		repBarBg.AddThemeStyleboxOverride("panel", MakeSB(C_BG2, C_BORDER, 1, 0));
		repBox.AddChild(repBarBg);

		_repBarFill = new ColorRect { Color = C_VAL };
		_repBarFill.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_repBarFill.AnchorRight = 0.25f;
		repBarBg.AddChild(_repBarFill);

		_walletLabel = MakeLbl("$---", C_VAL, 26);
		headerRow.AddChild(_walletLabel);

		var btnClose = new Button();
		btnClose.Text = "✕";
		btnClose.AddThemeFontSizeOverride("font_size", 20);
		btnClose.AddThemeColorOverride("font_color", C_DANGER);
		btnClose.FocusMode = Control.FocusModeEnum.None;
		btnClose.Pressed  += Close;
		headerRow.AddChild(btnClose);

		// Separador
		vMain.AddChild(new ColorRect { Color = C_BORDER, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });

		// ── Cuerpo ────────────────────────────────────────────────────
		var body = new HBoxContainer();
		body.AddThemeConstantOverride("separation", 1);
		body.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
		vMain.AddChild(body);

		var leftPanel = BuildPanel("▸ MOCHILA  ·  vender", out _playerList);
		leftPanel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		body.AddChild(leftPanel);

		body.AddChild(new ColorRect { Color = C_BORDER, CustomMinimumSize = new Vector2(1, 0), SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });

		var rightPanel = BuildPanel("▸ STOCK  ·  comprar", out _catalogList);
		rightPanel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		body.AddChild(rightPanel);

		// ── Footer ────────────────────────────────────────────────────
		vMain.AddChild(new ColorRect { Color = C_BORDER, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });

		var hint = new PanelContainer();
		hint.AddThemeStyleboxOverride("panel", MakeSB(C_HEADER, C_BORDER, 0, 5));
		vMain.AddChild(hint);

		var hintLbl = MakeLbl("Stock se renueva al día siguiente  ·  [ESC] cerrar", C_DIM, 17);
		hintLbl.HorizontalAlignment = HorizontalAlignment.Center;
		hint.AddChild(hintLbl);
	}

	private PanelContainer BuildPanel(string title, out VBoxContainer list)
	{
		var panel = new PanelContainer();
		panel.AddThemeStyleboxOverride("panel", MakeSB(C_BG2, C_BORDER, 0, 0));

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 0);
		panel.AddChild(vbox);

		// Sub-header
		var subHeader = new PanelContainer();
		subHeader.AddThemeStyleboxOverride("panel", MakeSB(C_HEADER, C_BORDER, 0, 8));
		vbox.AddChild(subHeader);
		subHeader.AddChild(MakeLbl(title, C_ACCENT, 20));

		vbox.AddChild(new ColorRect { Color = C_BORDER, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });

		var scroll = new ScrollContainer();
		scroll.SizeFlagsVertical      = Control.SizeFlags.ExpandFill;
		scroll.HorizontalScrollMode   = ScrollContainer.ScrollMode.Disabled;
		vbox.AddChild(scroll);

		var pad = new MarginContainer();
		pad.AddThemeConstantOverride("margin_left",   6);
		pad.AddThemeConstantOverride("margin_right",  6);
		pad.AddThemeConstantOverride("margin_top",    4);
		pad.AddThemeConstantOverride("margin_bottom", 4);
		scroll.AddChild(pad);

		list = new VBoxContainer();
		list.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		list.AddThemeConstantOverride("separation", 2);
		pad.AddChild(list);

		return panel;
	}

	// ── Refresh ───────────────────────────────────────────────────────
	private void RefreshAll()
	{
		RefreshWallet();
		RefreshRep();
		RefreshPlayerList();
		RefreshCatalog();
		_titleLabel.Text = $"◈  {_npcName.ToUpper()}  —  TRADE";
	}

	private void RefreshWallet() =>
		_walletLabel.Text = $"${PlayerWallet.Instance?.Dinero ?? 0}";

	private void RefreshRep()
	{
		if (_trade?.Market == null || _repLabel == null) return;
		_repLabel.Text = _trade.Market.GetRepLabel();
		_repLabel.AddThemeColorOverride("font_color", _trade.Market.GetRepColor());
		if (_repBarFill != null)
		{
			_repBarFill.AnchorRight = _trade.Market.GetRepProgress();
			_repBarFill.Color       = _trade.Market.GetRepColor();
		}
	}

	private void RefreshPlayerList()
	{
		foreach (Node n in _playerList.GetChildren()) n.QueueFree();
		if (_inv == null || _trade == null) return;

		bool anyAdded = false;
		foreach (var item in _inv.GetAllItems())
		{
			if (item.IsMission) continue;

			bool accepted  = _trade.Market?.AcceptsItem(item) ?? false;
			int  sellPrice = accepted ? _trade.GetDisplaySellPrice(item) : -1;

			if (accepted && sellPrice > 0)
			{
				var row = BuildTradeRow(
					item.Icon, item.ItemName,
					$"+${sellPrice}", C_SELL,
					badge: null, active: true,
					() => { if (_trade.PlayerSells(item, _inv)) RefreshAll(); }
				);
				_playerList.AddChild(row);
			}
			else
			{
				var row = BuildTradeRow(
					item.Icon, item.ItemName,
					"—", C_REJECT, badge: null, active: false, null
				);
				row.Modulate = new Color(0.45f, 0.42f, 0.36f, 1f);
				_playerList.AddChild(row);
			}
			anyAdded = true;
		}
		if (!anyAdded)
			_playerList.AddChild(MakeLbl("— vacío —", C_DIM, 22));
	}

	private void RefreshCatalog()
	{
		foreach (Node n in _catalogList.GetChildren()) n.QueueFree();
		if (_trade == null) return;

		var poolNames = new HashSet<string>();
		if (_trade.Market?.ItemPool != null)
			foreach (var p in _trade.Market.ItemPool)
				if (p != null) poolNames.Add(p.ItemName);

		bool anyAdded = false;
		foreach (var (item, stock) in _trade.ActiveCatalog)
		{
			if (item == null) continue;

			bool isPlayerSellback = !poolNames.Contains(item.ItemName);
			bool inStock          = stock > 0;
			int  buyPrice         = _trade.GetDisplayBuyPrice(item);
			bool canAfford        = PlayerWallet.Instance?.TieneCredito(buyPrice) ?? false;

			Color  priceCol = !inStock ? C_DIM : !canAfford ? C_DANGER : C_BUY;
			string priceStr = inStock ? $"−${buyPrice}  ×{stock}" : "AGOTADO";
			string badge    = isPlayerSellback ? "TÚ" : null;

			var row = BuildTradeRow(
				item.Icon, item.ItemName, priceStr, priceCol,
				badge: badge, active: inStock && canAfford,
				() => { if (_trade.PlayerBuys(item, _inv)) RefreshAll(); }
			);
			if (!inStock || !canAfford) row.Modulate = new Color(0.50f, 0.50f, 0.50f, 1f);
			_catalogList.AddChild(row);
			anyAdded = true;
		}
		if (!anyAdded)
			_catalogList.AddChild(MakeLbl("— sin stock —", C_DIM, 22));
	}

	// ── Row de trade ──────────────────────────────────────────────────
	private PanelContainer BuildTradeRow(
		Texture2D icon, string nombre, string precio, Color precioColor,
		string badge, bool active, System.Action onClick)
	{
		var sbNormal = MakeSB(new Color(0.08f, 0.07f, 0.05f, 1f), C_BORDER,  1, 5);
		var sbHover  = MakeSB(new Color(0.14f, 0.12f, 0.07f, 1f), C_ACCENT,  1, 5);
		var sbOff    = MakeSB(new Color(0.06f, 0.05f, 0.03f, 1f), C_REJECT,  1, 5);

		var row = new PanelContainer();
		row.AddThemeStyleboxOverride("panel", active ? sbNormal : sbOff);
		row.SizeFlagsHorizontal     = Control.SizeFlags.ExpandFill;
		row.MouseFilter             = active ? Control.MouseFilterEnum.Stop : Control.MouseFilterEnum.Pass;
		row.MouseDefaultCursorShape = active ? Control.CursorShape.PointingHand : Control.CursorShape.Arrow;

		var hbox = new HBoxContainer();
		hbox.AddThemeConstantOverride("separation", 8);
		hbox.MouseFilter = Control.MouseFilterEnum.Ignore;
		row.AddChild(hbox);

		if (icon != null)
		{
			var tex = new TextureRect { Texture = icon };
			tex.CustomMinimumSize = new Vector2(26, 26);
			tex.ExpandMode  = TextureRect.ExpandModeEnum.IgnoreSize;
			tex.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
			tex.MouseFilter = Control.MouseFilterEnum.Ignore;
			hbox.AddChild(tex);
		}

		if (!string.IsNullOrEmpty(badge))
		{
			var badgeLbl = MakeLbl($"[{badge}]", new Color(0.90f, 0.72f, 0.28f, 1f), 16);
			badgeLbl.MouseFilter = Control.MouseFilterEnum.Ignore;
			hbox.AddChild(badgeLbl);
		}

		var nameLbl = MakeLbl(nombre.ToUpper(), active ? C_TEXT : C_DIM, 22);
		nameLbl.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		nameLbl.MouseFilter         = Control.MouseFilterEnum.Ignore;
		hbox.AddChild(nameLbl);

		var priceLbl = MakeLbl(precio, precioColor, 22);
		priceLbl.MouseFilter = Control.MouseFilterEnum.Ignore;
		hbox.AddChild(priceLbl);

		if (active && onClick != null)
		{
			row.GuiInput += (ev) =>
			{
				if (ev is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left && !mb.Pressed)
					onClick?.Invoke();
			};
			row.MouseEntered += () => row.AddThemeStyleboxOverride("panel", sbHover);
			row.MouseExited  += () => row.AddThemeStyleboxOverride("panel", sbNormal);
		}

		return row;
	}

	// ── Input ─────────────────────────────────────────────────────────
	public override void _UnhandledInput(InputEvent @event)
	{
		if (Visible && @event.IsActionPressed("ui_cancel")) Close();
		if (Visible && @event.IsActionPressed("inventory"))
			GetViewport().SetInputAsHandled();
	}

	// ── Helpers ───────────────────────────────────────────────────────
	private Label MakeLbl(string text, Color color, int size)
	{
		var lbl = new Label { Text = text };
		lbl.AddThemeFontOverride("font", _font);
		lbl.AddThemeFontSizeOverride("font_size", size);
		lbl.AddThemeColorOverride("font_color", color);
		lbl.MouseFilter = Control.MouseFilterEnum.Ignore;
		return lbl;
	}

	private static StyleBoxFlat MakeSB(Color bg, Color border, int bw, int pad)
	{
		var s = new StyleBoxFlat();
		s.BgColor = bg; s.BorderColor = border;
		s.BorderWidthTop = s.BorderWidthBottom = s.BorderWidthLeft = s.BorderWidthRight = bw;
		s.ContentMarginLeft = s.ContentMarginRight = s.ContentMarginTop = s.ContentMarginBottom = pad;
		return s;
	}
}
