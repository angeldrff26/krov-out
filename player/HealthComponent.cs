using Godot;

public partial class HealthComponent : Node
{
	[Signal] public delegate void DamageReceivedEventHandler(float amount);
	[Signal] public delegate void BleedingChangedEventHandler(bool active);
	[Signal] public delegate void BurningChangedEventHandler(bool active);
	[Signal] public delegate void InfectionChangedEventHandler(bool active);
	[Signal] public delegate void RadiationChangedEventHandler(bool active);
	[Signal] public delegate void ContaminationChangedEventHandler(bool active);
	public float CurrentHealth { get; private set; }
	private MercenaryStats _stats;

	// Timers y daño por segundo de efectos activos
	private float _bleedingTimer = 0f;
	private float _bleedDamage  = 0f;

	private float _burningTimer = 0f;
	private float _burnDamage   = 0f;

	// Infección: baja vida lentamente hasta matar. Solo se detiene con antídoto.
	private bool  _isInfected      = false;
	private float _infectionDamage = 1.5f; // vida por segundo que quita la infección

	// Radiación: reduce el techo de vida temporalmente (reemplaza al sistema de infección anterior).
	private float _radiationTimer  = 0f;
	private float _radiationMod    = 0f; // cuánta vida máxima se ha reducido

	public override void _Ready()
	{
		var player = GetParent<Player>();
		_stats = player.Stats;
		CurrentHealth = _stats.VidaMax;
	}

	public override void _Process(double delta)
	{
		float d = (float)delta;

		if (_bleedingTimer > 0)
		{
			_bleedingTimer -= d;
			ApplyDirectDamage(_bleedDamage * d);
			if (_bleedingTimer <= 0) EmitSignal(SignalName.BleedingChanged, false);
		}

		// La quemadura ignora protecciones. TODO: añadir multiplicador pequeño de daño recibido mientras esté activa.
		if (_burningTimer > 0)
		{
			_burningTimer -= d;
			ApplyDirectDamage(_burnDamage * d);
			if (_burningTimer <= 0) EmitSignal(SignalName.BurningChanged, false);
		}

		// Infección: daño continuo, no tiene timer, solo se detiene con antídoto.
		if (_isInfected)
			ApplyDirectDamage(_infectionDamage * d);

		if (_contaminado)
			ApplyDirectDamage(_contaminDamage * d);

		// Radiación: efecto temporal, expira solo.
		if (_radiationTimer > 0)
		{
			_radiationTimer -= d;
			if (_radiationTimer <= 0)
			{
				_radiationMod   = 0f;
				_radiationTimer = 0f;
				CheckHealth(); // Recalcular por si la vida actual superó el nuevo máximo
			}
		}
	}

	// Daño con protecciones aplicadas
	public void TakeDamage(float amount, string type)
	{
		float finalDamage = amount;

		switch (type)
		{
			case "golpe": finalDamage *= 1.0f - _stats.ProtGolpes;   break;
			case "corte": finalDamage *= 1.0f - _stats.ProtCortadas; break;
			case "bala":  finalDamage *= 1.0f - _stats.ProtBalas;    break;
			case "fuego":
			case "acido": break; // Ignoran protección
		}

		ApplyDirectDamage(finalDamage);
	}

	// Daño directo sin protecciones (efectos de estado, infección, etc.)
	private void ApplyDirectDamage(float amount)
	{
		if (amount <= 0) return;
		CurrentHealth -= amount;
		EmitSignal(SignalName.DamageReceived, amount);
		CheckHealth();
	}

	// --- EFECTOS DE ESTADO ---

	public void ApplyBleeding(float duration, float damagePerSecond)
	{
		_bleedingTimer = duration;
		_bleedDamage   = damagePerSecond;
		EmitSignal(SignalName.BleedingChanged, true);
	}

	public void ApplyBurn(float duration, float damagePerSecond)
	{
		_burningTimer = duration;
		_burnDamage   = damagePerSecond;
		EmitSignal(SignalName.BurningChanged, true);
	}

	// La infección no tiene timer: dura hasta que se use un antídoto.
	public void ApplyInfection()
	{
		_isInfected = true;
		EmitSignal(SignalName.InfectionChanged, true);
	}

	// La radiación reduce el techo de vida durante un tiempo y luego desaparece.
	public void ApplyRadiation(float amount, float duration)
	{
		_radiationMod   = amount;
		_radiationTimer = duration;
		CheckHealth();
	}

	// --- CURACIÓN Y TRATAMIENTOS ---

	public void StopBleeding() { _bleedingTimer = 0; EmitSignal(SignalName.BleedingChanged, false); }

	public void CureInfection()
	{
		_isInfected = false;
		EmitSignal(SignalName.InfectionChanged, false);
	}

	public void Heal(float amount)
	{
		CurrentHealth = Mathf.Min(CurrentHealth + amount, GetMaxHealth());
	}

	// Vida máxima real: VidaMax menos lo que reduzca la radiación activa.
	public float GetMaxHealth() => _stats.VidaMax - _radiationMod;

	private void CheckHealth()
	{
		CurrentHealth = Mathf.Min(CurrentHealth, GetMaxHealth());
		if (CurrentHealth <= 0) Die();
	}

	// ── Contaminación por esporas ────────────────────────────────────
	private bool  _contaminado    = false;
	private float _contaminDamage = 8f; // HP/s

	public void IniciarContaminacion()
	{
		if (_contaminado) return;
		_contaminado = true;
		EmitSignal(SignalName.ContaminationChanged, true);
	}

	public void DetenerContaminacion()
	{
		_contaminado = false;
		EmitSignal(SignalName.ContaminationChanged, false);
	}

	// Restaurar vida al volver al búnker
	public void RestaurarVida()
	{
		DetenerContaminacion();
		
		var parent = GetParent<CanvasItem>();
		if (parent != null) parent.Modulate = new Color(1, 1, 1, 1);

		if (_bleedingTimer > 0) { _bleedingTimer = 0; EmitSignal(SignalName.BleedingChanged, false); }
		if (_burningTimer  > 0) { _burningTimer  = 0; EmitSignal(SignalName.BurningChanged,  false); }
		if (_isInfected)        { _isInfected    = false; EmitSignal(SignalName.InfectionChanged, false); }
		if (_radiationTimer > 0){ _radiationTimer = 0; _radiationMod = 0; EmitSignal(SignalName.RadiationChanged, false); }
		
		CurrentHealth = _stats.VidaMax;
	}

	private void Die()
	{
		_contaminado = false;
		
		// 1. Resetear el color para que no seas invisible al reaparecer
		var player = GetParent<Player>();
		player.Modulate = new Color(1, 1, 1, 1); 

		// 2. Restauramos la vida ANTES de avisar al Main
		CurrentHealth = _stats.VidaMax; 

		// 3. Avisar al sistema para el respawn
		GetTree().Root.GetNodeOrNull<Main>("Main")?.MorirEnKrov();
	}
}
