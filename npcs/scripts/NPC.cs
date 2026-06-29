using Godot;

// ═══════════════════════════════════════════════════════════════════════════════
//   Convención de SpriteFrames (para el ROL, ya no para el nombre):
//   mercenario_{weaponID}   ej: "mercenario_ak47"
//   comerciante             ej: "comerciante"
//   mision                  ej: "mision"
//
//   El NOMBRE del NPC se lee de MarketTable.NPCName (o QuestData, MercData en futuro).
//   Esto permite cambiar nombre desde el editor sin tocar el SpriteFrames.
// ═══════════════════════════════════════════════════════════════════════════════
public partial class NPC : CharacterBody2D
{
	public enum NPCRole { Trader, Quest, Mercenary }

	// ── Datos del NPC ─────────────────────────────────────────────────
	public NPCRole Role     { get; private set; } = NPCRole.Trader;
	public string  WeaponID { get; private set; } = "none";

	/// <summary>
	/// Nombre resuelto en este orden:
	/// 1. MarketTable.NPCName (si tiene TradeComponent)
	/// 2. Export directo [Export] FallbackName
	/// 3. "Desconocido"
	/// </summary>
	public string NPCName => ResolveNPCName();

	// Nombre de respaldo configurable desde el editor (útil para Quest/Merc sin resource propio aún)
	[Export] public string FallbackName { get; set; } = "";

	// ── Señal de muerte ───────────────────────────────────────────────
	[Signal] public delegate void NPCDiedEventHandler(NPC npc);

	// ── Nodos ─────────────────────────────────────────────────────────
	protected AnimatedSprite2D _sprite;
	protected Area2D           _interactionArea;
	protected Node             _componentManager;

	// ── Componentes opcionales ────────────────────────────────────────
	public TradeComponent Trade { get; private set; }
	// public QuestComponent Quest { get; private set; }
	// public MercenaryComponent Merc { get; private set; }

	private bool _playerNearby = false;

	// ═════════════════════════════════════════════════════════════════
	public override void _Ready()
	{
		_sprite           = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
		_interactionArea  = GetNodeOrNull<Area2D>("InteractionArea");
		_componentManager = GetNodeOrNull<Node>("Component_Manager");

		ParseSpriteConvention();
		InitSprite();

		if (_componentManager != null)
		{
			Trade = _componentManager.GetNodeOrNull<TradeComponent>("TradeComponent");
		}

		if (_interactionArea != null)
		{
			_interactionArea.BodyEntered += OnBodyEntered;
			_interactionArea.BodyExited  += OnBodyExited;
		}
	}

	// ── Resolución de nombre ──────────────────────────────────────────
	private string ResolveNPCName()
	{
		// Prioridad 1: MarketTable del TradeComponent
		if (Trade?.Market != null && !string.IsNullOrEmpty(Trade.Market.NPCName))
			return Trade.Market.NPCName;

		// Prioridad 2: FallbackName exportado
		if (!string.IsNullOrEmpty(FallbackName))
			return FallbackName;

		return "Desconocido";
	}

	// ── Parseo de convención (solo ROL, ya no nombre) ─────────────────
	private void ParseSpriteConvention()
	{
		if (_sprite?.SpriteFrames == null) return;

		string raw    = _sprite.SpriteFrames.ResourceName.ToLower().Trim();
		string[] parts = raw.Split('_', System.StringSplitOptions.RemoveEmptyEntries);
		if (parts.Length < 1) return;

		switch (parts[0])
		{
			case "mercenario":
				Role     = NPCRole.Mercenary;
				WeaponID = parts.Length > 1 ? parts[1] : "none";
				break;
			case "comerciante":
				Role = NPCRole.Trader;
				break;
			case "mision":
				Role = NPCRole.Quest;
				break;
		}
	}

	// ── Sprite inicial ────────────────────────────────────────────────
	private void InitSprite()
	{
		if (_sprite == null) return;
		_sprite.Play("idle");
		_sprite.Stop();
	}

	// ── API de animación ──────────────────────────────────────────────
	public void PlayAnim(string anim)
	{
		if (_sprite == null) return;
		if (!_sprite.SpriteFrames.HasAnimation(anim)) return;
		if (_sprite.Animation == anim && _sprite.IsPlaying()) return;
		_sprite.Play(anim);
	}

	public void PauseOnIdle()
	{
		if (_sprite == null) return;
		if (_sprite.Animation != "idle") _sprite.Play("idle");
		_sprite.Stop();
	}

	// ── Interacción ───────────────────────────────────────────────────
	private void OnBodyEntered(Node2D body)
	{
		if (body is not Player) return;
		_playerNearby = true;

		var hud = GetTree().Root.GetNodeOrNull<Main>("Main")?.GetNodeOrNull<HUD>("HUD");
		hud?.SetActionText($"[E] Hablar con {NPCName}", esRecarga: false);

		if (Trade != null)
		{
			string greeting = Trade.Market?.Greeting ?? "...";
			ChatLog.Instance?.NpcSays(NPCName, greeting);
		}
	}

	private void OnBodyExited(Node2D body)
	{
		if (body is not Player) return;
		_playerNearby = false;

		var hud = GetTree().Root.GetNodeOrNull<Main>("Main")?.GetNodeOrNull<HUD>("HUD");
		hud?.SetActionText("", esRecarga: false);
		CloseTradeIfOpen();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!_playerNearby || !@event.IsActionPressed("interact") || GetTree().Paused) return;
		if (Trade != null) OpenTradeUI();
	}

	// ── Trade ─────────────────────────────────────────────────────────
	private void OpenTradeUI()
	{
		var marketUI = GetTree().Root.GetNodeOrNull<Main>("Main")?.GetNodeOrNull<MarketUI>("MarketUI");
		if (marketUI == null) { GD.PrintErr("[NPC] MarketUI no encontrado en Main."); return; }

		var player = GetTree().Root.GetNodeOrNull<Main>("Main")?.GetNodeOrNull<Player>("Player");
		if (player == null) return;

		marketUI.Open(Trade, player.Inventory, NPCName);
	}

	private void CloseTradeIfOpen()
	{
		GetTree().Root.GetNodeOrNull<Main>("Main")?.GetNodeOrNull<MarketUI>("MarketUI")?.Close();
	}

	// ── Muerte ────────────────────────────────────────────────────────
	public virtual void OnDeath()
	{
		EmitSignal(SignalName.NPCDied, this);
		QueueFree();
	}
}
