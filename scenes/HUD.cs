using Godot;

public partial class HUD : CanvasLayer
{
	[Signal] public delegate void TimerAgotadoEventHandler();

	private static readonly Color C_BG     = new(0.05f, 0.04f, 0.03f, 0.88f);
	private static readonly Color C_ACCENT = new(0.72f, 0.62f, 0.38f, 1f);
	private static readonly Color C_TEXT   = new(0.82f, 0.80f, 0.74f, 1f);
	private static readonly Color C_DIM    = new(0.42f, 0.40f, 0.35f, 1f);
	private static readonly Color C_DANGER = new(0.85f, 0.22f, 0.14f, 1f);
	private static readonly Color C_WARN   = new(0.88f, 0.65f, 0.10f, 1f);
	private static readonly Color C_VAL    = new(0.52f, 0.74f, 0.32f, 1f);
	private static readonly Color C_NPC    = new(0.72f, 0.62f, 0.32f, 1f);

	private TextureRect        _damageOverlay;
	private float              _damageFlash = 0f;

	private PanelContainer     _handEQPanel;   // contenedor del arma activa
	private TextureRect        _handEQIcon;
	private Label              _handEQLabel;
	private TextureProgressBar _healthBar;
	private Label              _actionLabel;
	private Label              _extractTimer;
	private VBoxContainer      _effectsList;
	private Label              _dineroLabel;

	// ── PickupFeed ────────────────────────────────────────────────────
	private class FeedEntry { public Label Lbl; public string Key; public bool IsPickup; public int Count; public float Timer; public Tween Tween; }
	private readonly System.Collections.Generic.List<FeedEntry> _feedEntries = new();
	private VBoxContainer _feedContainer;
	private const float FEED_FADE_IN = 0.12f, FEED_FADE_OUT = 0.45f, FEED_DURATION = 3.5f;
	private const int FEED_MAX = 6;

	// ── ChatLog ───────────────────────────────────────────────────────
	private class ChatEntry { public Label Lbl; public float Timer; public Tween Tween; }
	private readonly System.Collections.Generic.List<ChatEntry> _chatEntries = new();
	private VBoxContainer _chatContainer;
	private const int   CHAT_MAX      = 5;
	private const float CHAT_DURATION = 5.0f;
	private const float CHAT_FADE_OUT = 0.6f;

	private float _extractTimerSeconds = 0f;
	private Tween _blinkTween;
	private bool  _lowAmmoBlink = false;
	private const float LOW_AMMO_RATIO = 0.20f;

	private Player          _player;
	private HealthComponent _health;
	private PlayerInventory _inv;
	private Font            _font;

	// ═════════════════════════════════════════════════════════════════
	public override void _Ready()
	{
		_font   = ResourceLoader.Load<Font>("res://fonts/m5x7.ttf");
		_player = GetTree().Root.GetNode<Main>("Main").GetNode<Player>("Player");
		_health = _player.GetNode<HealthComponent>("HealthComponent");
		_inv    = _player.Inventory;

		_inv.InventoryChanged += OnInventoryChanged;
		_inv.ItemPickedUp     += OnItemPickedUp;
		_inv.ItemDropped      += OnItemDropped;

		_handEQPanel   = GetNode<PanelContainer>    ("Bottom/HandEQ");
		_handEQIcon    = GetNode<TextureRect>        ("Bottom/HandEQ/VBoxContainer/WeaponIcon");
		_handEQLabel   = GetNode<Label>              ("Bottom/HandEQ/VBoxContainer/AmmoLabel");
		_healthBar     = GetNode<TextureProgressBar> ("HealthBar");
		_actionLabel   = GetNode<Label>              ("ActionLabel");
		_extractTimer  = GetNode<Label>              ("Top/ExtractTimer");
		_effectsList   = GetNode<VBoxContainer>      ("EffectsList");
		_damageOverlay = GetNodeOrNull<TextureRect>  ("DamageOverlay");

		// PickupFeed
		var origFeed = GetNode<Label>("Left/PickupFeed");
		_feedContainer = new VBoxContainer();
		_feedContainer.Name        = origFeed.Name;
		_feedContainer.MouseFilter = Control.MouseFilterEnum.Ignore;
		_feedContainer.AddThemeConstantOverride("separation", 3);
		origFeed.ReplaceBy(_feedContainer, false);
		origFeed.QueueFree();

		// ChatLog
		_chatContainer = GetNode<VBoxContainer>("ChatLog");

		// Dinero
		_dineroLabel = new Label();
		_dineroLabel.AddThemeFontOverride("font", _font);
		_dineroLabel.AddThemeFontSizeOverride("font_size", 26);
		_dineroLabel.AddThemeColorOverride("font_color", C_VAL);
		_dineroLabel.AddThemeStyleboxOverride("normal",
			MakeSB(new Color(0.02f, 0.04f, 0.02f, 0.82f), C_VAL, bw: 1, pad: 4));
		SetLabelShadow(_dineroLabel);
		GetNode<Control>("Top").AddChild(_dineroLabel);
		RefreshDinero();

		if (PlayerWallet.Instance != null)
			PlayerWallet.Instance.DineroChanged += (_) => RefreshDinero();
		if (ChatLog.Instance != null)
			ChatLog.Instance.MessageAdded += OnChatMessage;

		_extractTimer.Visible = false;

		var health = _player.GetNodeOrNull<HealthComponent>("HealthComponent");
		if (health != null)
		{
			health.DamageReceived       += OnDamageReceived;
			health.BleedingChanged      += (on) => SetEffectIcon("Bleeding",   on);
			health.BurningChanged       += (on) => SetEffectIcon("Burn",       on);
			health.InfectionChanged     += (on) => SetEffectIcon("Infection",  on);
			health.RadiationChanged     += (on) => SetEffectIcon("Radiation",  on);
			health.ContaminationChanged += (on) => SetExposureVisible(on);
		}

		ApplyHUDStyles();
		RefreshHandEQ();
		RefreshHealth();
	}

	private void ApplyHUDStyles()
	{
		if (_handEQPanel != null)
		{
			StyleBoxFlat estiloCrudo = new StyleBoxFlat();
			
			// Fondo: Un gris oscuro muy translúcido para que se note la tira del scroll
			estiloCrudo.BgColor = new Color(0.04f, 0.04f, 0.04f, 0.4f); 
			
			// EFECTO SCROLL: Quitamos las paredes de los lados (0). 
			// Solo dejamos las líneas horizontales arriba y abajo para hacer el carril continuo.
			estiloCrudo.BorderWidthTop    = 1; 
			estiloCrudo.BorderWidthBottom = 1; 
			estiloCrudo.BorderWidthLeft   = 0; 
			estiloCrudo.BorderWidthRight  = 0;
			
			// Color de las líneas del carril: Tu dorado original
			estiloCrudo.BorderColor = C_ACCENT;
			
			// Márgenes internos para que la escopeta y el texto no queden aplastados
			estiloCrudo.ContentMarginLeft   = 10;
			estiloCrudo.ContentMarginRight  = 10;
			estiloCrudo.ContentMarginTop    = 4;
			estiloCrudo.ContentMarginBottom = 4;
			
			estiloCrudo.ShadowSize = 0;

			estiloCrudo.CornerRadiusTopLeft     = 0;
			estiloCrudo.CornerRadiusTopRight    = 0;
			estiloCrudo.CornerRadiusBottomLeft  = 0;
			estiloCrudo.CornerRadiusBottomRight = 0;

			_handEQPanel.AddThemeStyleboxOverride("panel", estiloCrudo);
		}

		_handEQLabel.AddThemeColorOverride("font_color", C_TEXT);
		_handEQLabel.AddThemeFontSizeOverride("font_size", 24);
		SetLabelShadow(_handEQLabel);

		_actionLabel.AddThemeStyleboxOverride("normal", MakeSB(new Color(0.02f, 0.02f, 0.02f, 0.75f), C_DIM, bw: 1, pad: 4));
		_actionLabel.AddThemeColorOverride("font_color", C_TEXT);
		_actionLabel.AddThemeFontSizeOverride("font_size", 24);
		_actionLabel.AddThemeFontOverride("font", _font);

		_extractTimer.AddThemeColorOverride("font_color", C_ACCENT);
		_extractTimer.AddThemeFontSizeOverride("font_size", 34);
		SetLabelShadow(_extractTimer);
	}

	public override void _Process(double delta)
	{
		RefreshHealth();
		TickDamageOverlay((float)delta);
		TickFeedTimer((float)delta);
		TickExtractTimer((float)delta);
		TickChatTimer((float)delta);
	}

	// ── Damage ────────────────────────────────────────────────────────
	private void TickDamageOverlay(float delta)
	{
		if (_damageOverlay == null) return;
		float hp = _health.CurrentHealth, maxHp = _health.GetMaxHealth();
		if (maxHp <= 0) return;
		float baseAlpha  = Mathf.Clamp((1f - hp / maxHp) * 0.65f, 0f, 0.5f);
		_damageFlash     = Mathf.Max(_damageFlash - delta * 2f, 0f);
		float totalAlpha = Mathf.Min(baseAlpha + _damageFlash * 0.5f, 0.88f);
		bool  vis        = totalAlpha > 0.01f;
		if (_damageOverlay.Visible != vis) _damageOverlay.Visible = vis;
		var m = _damageOverlay.Modulate;
		_damageOverlay.Modulate = new Color(m.R, m.G, m.B, totalAlpha);
	}

	private void OnDamageReceived(float amount)
	{
		if (_damageOverlay != null) _damageOverlay.Visible = true;
		_damageFlash = Mathf.Clamp(amount / 15f, 0.2f, 1.0f);
	}

	private void SetEffectIcon(string name, bool active)
	{ var i = _effectsList.GetNodeOrNull<TextureRect>(name); if (i != null) i.Visible = active; }

	public void SetExposureVisible(bool visible)
	{ var i = _effectsList.GetNodeOrNull<TextureRect>("Exposure"); if (i != null) i.Visible = visible; }

	// ── Extract timer ─────────────────────────────────────────────────
	private void TickExtractTimer(float delta)
	{
		if (_extractTimerSeconds <= 0) return;
		_extractTimerSeconds -= delta;
		_extractTimer.Text = $"{(int)(_extractTimerSeconds / 60)}:{(int)(_extractTimerSeconds % 60):D2}";
		_extractTimer.AddThemeColorOverride("font_color", _extractTimerSeconds < 60f ? C_DANGER : C_ACCENT);
		if (_extractTimerSeconds <= 0) { StopExtractTimer(); EmitSignal(SignalName.TimerAgotado); }
	}

	// ── Feed ──────────────────────────────────────────────────────────
	private void TickFeedTimer(float delta)
	{
		for (int i = _feedEntries.Count - 1; i >= 0; i--)
		{ _feedEntries[i].Timer -= delta; if (_feedEntries[i].Timer <= 0) RemoveFeedEntry(i); }
	}

	private void ShowFeed(string itemName, bool isPickup)
	{
		string key = itemName.ToLower();
		foreach (var e in _feedEntries)
		{
			if (e.Key == key && e.IsPickup == isPickup && e.Timer > 0.8f)
			{
				e.Count++; e.Timer = FEED_DURATION; RefreshFeedLabel(e);
				e.Tween?.Kill(); e.Tween = CreateTween();
				e.Tween.TweenProperty(e.Lbl, "modulate", new Color(1.4f, 1.4f, 1.4f, 1f), 0.08f);
				e.Tween.TweenProperty(e.Lbl, "modulate", Colors.White, 0.15f);
				return;
			}
		}
		if (_feedEntries.Count >= FEED_MAX) RemoveFeedEntry(0, immediate: true);
		var lbl = new Label();
		lbl.AddThemeFontOverride("font", _font);
		lbl.AddThemeFontSizeOverride("font_size", 24);
		lbl.AddThemeStyleboxOverride("normal", MakeSB(new Color(0.04f, 0.04f, 0.03f, 0.80f), C_DIM, bw: 1, pad: 4));
		SetLabelShadow(lbl); lbl.Modulate = new Color(1, 1, 1, 0);
		_feedContainer.AddChild(lbl);
		var entry = new FeedEntry { Lbl = lbl, Key = key, IsPickup = isPickup, Count = 1, Timer = FEED_DURATION };
		RefreshFeedLabel(entry); _feedEntries.Add(entry);
		entry.Tween = CreateTween();
		entry.Tween.TweenProperty(lbl, "modulate", Colors.White, FEED_FADE_IN);
	}

	private void RefreshFeedLabel(FeedEntry e)
	{
		e.Lbl.Text = $"{(e.IsPickup ? "+" : "−")}  {e.Key.ToUpper()}{(e.Count > 1 ? $"  ×{e.Count}" : "")}";
		e.Lbl.AddThemeColorOverride("font_color", e.IsPickup ? C_ACCENT : C_DANGER);
	}

	private void RemoveFeedEntry(int idx, bool immediate = false)
	{
		var e = _feedEntries[idx]; _feedEntries.RemoveAt(idx); e.Tween?.Kill();
		if (immediate) { if (IsInstanceValid(e.Lbl)) e.Lbl.QueueFree(); return; }
		e.Tween = CreateTween();
		e.Tween.TweenProperty(e.Lbl, "modulate", new Color(1, 1, 1, 0), FEED_FADE_OUT);
		e.Tween.TweenCallback(Callable.From(() => { if (IsInstanceValid(e.Lbl)) e.Lbl.QueueFree(); }));
	}

	// ── ChatLog ───────────────────────────────────────────────────────
	private void OnChatMessage(string texto, int tipo)
	{
		if (_chatContainer == null) return;
		if (tipo == (int)ChatLog.MsgType.Buy || tipo == (int)ChatLog.MsgType.Sell) return;
		if (_chatEntries.Count >= CHAT_MAX) RemoveChatEntry(0, immediate: true);

		Color color = (ChatLog.MsgType)tipo switch { ChatLog.MsgType.NPC => C_NPC, _ => C_TEXT };

		var lbl = new Label { Text = texto };
		lbl.AddThemeFontOverride("font", _font);
		lbl.AddThemeFontSizeOverride("font_size", 22);
		lbl.AddThemeColorOverride("font_color", color);
		lbl.AddThemeStyleboxOverride("normal", MakeSB(new Color(0.03f, 0.03f, 0.02f, 0.82f), C_DIM, bw: 1, pad: 5));
		lbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		lbl.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		lbl.Modulate = new Color(1, 1, 1, 0);
		SetLabelShadow(lbl);
		_chatContainer.AddChild(lbl);

		var entry = new ChatEntry { Lbl = lbl, Timer = CHAT_DURATION };
		_chatEntries.Add(entry);
		entry.Tween = CreateTween();
		entry.Tween.TweenProperty(lbl, "modulate", Colors.White, FEED_FADE_IN);
	}

	private void TickChatTimer(float delta)
	{
		for (int i = _chatEntries.Count - 1; i >= 0; i--)
		{ _chatEntries[i].Timer -= delta; if (_chatEntries[i].Timer <= 0) RemoveChatEntry(i); }
	}

	private void RemoveChatEntry(int idx, bool immediate = false)
	{
		var e = _chatEntries[idx]; _chatEntries.RemoveAt(idx); e.Tween?.Kill();
		if (immediate) { if (IsInstanceValid(e.Lbl)) e.Lbl.QueueFree(); return; }
		e.Tween = CreateTween();
		e.Tween.TweenProperty(e.Lbl, "modulate", new Color(1, 1, 1, 0), CHAT_FADE_OUT);
		e.Tween.TweenCallback(Callable.From(() => { if (IsInstanceValid(e.Lbl)) e.Lbl.QueueFree(); }));
	}

	// ── Dinero ────────────────────────────────────────────────────────
	private void RefreshDinero()
	{
		if (_dineroLabel == null) return;
		_dineroLabel.Text = $"$  {PlayerWallet.Instance?.Dinero ?? 0}";
	}

	// ── API pública ───────────────────────────────────────────────────
	public void SetActionText(string text, bool esRecarga = false)
	{
		_actionLabel.Text    = text;
		_actionLabel.Visible = !string.IsNullOrEmpty(text);
		_actionLabel.AddThemeColorOverride("font_color", esRecarga ? C_WARN : C_TEXT);
	}

	public void SetActionLabel(string text)
	{
		if (_actionLabel == null) return;
		_actionLabel.Text    = text;
		_actionLabel.Visible = !string.IsNullOrEmpty(text);
	}

	public void StartExtractTimer(float seconds) { _extractTimer.Visible = true; _extractTimerSeconds = seconds; }
	public void StopExtractTimer()               { _extractTimer.Visible = false; _extractTimerSeconds = 0f; }

	public void AddEffect(Texture2D icon, string effectName)
	{
		if (_effectsList.GetNodeOrNull(effectName) != null) return;
		var tex = new TextureRect { Texture = icon, Name = effectName };
		tex.CustomMinimumSize = new Vector2(28, 28);
		tex.ExpandMode  = TextureRect.ExpandModeEnum.IgnoreSize;
		tex.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
		_effectsList.AddChild(tex);
	}

	public void RemoveEffect(string effectName) => _effectsList.GetNodeOrNull(effectName)?.QueueFree();

	// ── HandEQ ────────────────────────────────────────────────────────
	private void RefreshHealth()
	{
		_healthBar.MaxValue = _health.GetMaxHealth();
		_healthBar.Value    = _health.CurrentHealth;
	}

	// HandEQ: visible SOLO si el jugador tiene al menos una arma en el inventario
	private void RefreshHandEQ()
	{
		if (_inv == null) return;

		// Comprobar si hay alguna arma equipada
		bool hayArma = false;
		for (int i = 0; i < 4; i++)
			if (_inv.EquippedWeapons[i] != null) { hayArma = true; break; }

		if (!hayArma)
		{
			// Sin arma → ocultar panel completo
			if (_handEQPanel != null) _handEQPanel.Visible = false;
			StopAmmoBlink();
			return;
		}

		if (_handEQPanel != null) _handEQPanel.Visible = true;

		var weapon = _inv.GetActiveWeapon();
		if (weapon == null)
		{
			// Slot activo no tiene arma pero hay otras → mostrar vacío
			_handEQIcon.Texture = null;
			_handEQIcon.Visible = false;
			_handEQLabel.Text   = "";
			StopAmmoBlink();
			return;
		}

		_handEQIcon.Visible  = true;
		_handEQIcon.Texture  = weapon.Icon;

		bool lowAmmo = weapon.AmmoCapacity > 0 &&
					   (float)weapon.CurrentAmmo / weapon.AmmoCapacity <= LOW_AMMO_RATIO;

		int slot = _inv.ActiveSlot + 1;
		_handEQLabel.Text = $"[{slot}]  {weapon.ItemName.ToUpper()}   {weapon.CurrentAmmo}/{weapon.AmmoCapacity}";

		if (lowAmmo) StartAmmoBlink(); else StopAmmoBlink();
	}

	private void StartAmmoBlink()
	{
		if (_lowAmmoBlink) return;
		_lowAmmoBlink = true; _blinkTween?.Kill();
		_blinkTween = CreateTween().SetLoops();
		_blinkTween.TweenProperty(_handEQIcon, "modulate", new Color(1f, 0.25f, 0.15f, 1f), 0.4f);
		_blinkTween.TweenProperty(_handEQIcon, "modulate", new Color(1f, 1f, 1f, 1f),        0.4f);
	}

	private void StopAmmoBlink()
	{
		if (!_lowAmmoBlink) return;
		_lowAmmoBlink = false; _blinkTween?.Kill();
		_handEQIcon.Modulate = new Color(1f, 1f, 1f, 1f);
	}

	private void OnInventoryChanged() => RefreshHandEQ();
	private void OnItemPickedUp(string n) => ShowFeed(n, true);
	private void OnItemDropped(string n)  => ShowFeed(n, false);

	private static StyleBoxFlat MakeSB(Color bg, Color border, int bw = 1, int pad = 4, int cornerRadius = 0)
	{
		var s = new StyleBoxFlat();
		s.BgColor = bg;
		s.BorderWidthTop = s.BorderWidthBottom = s.BorderWidthLeft = s.BorderWidthRight = bw;
		s.BorderColor = border;
		s.ContentMarginLeft = s.ContentMarginRight = s.ContentMarginTop = s.ContentMarginBottom = pad;
		s.CornerRadiusTopLeft = s.CornerRadiusTopRight = s.CornerRadiusBottomLeft = s.CornerRadiusBottomRight = cornerRadius;
		return s;
	}

	private static void SetLabelShadow(Label lbl)
	{
		lbl.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.8f));
		lbl.AddThemeConstantOverride("shadow_offset_x", 1);
		lbl.AddThemeConstantOverride("shadow_offset_y", 1);
	}
}
