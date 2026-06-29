using Godot;

public partial class PlayerWallet : Godot.Node
{
	public static PlayerWallet Instance { get; private set; }

	private int _dinero = 0;

	public int Dinero
	{
		get => _dinero;
		private set
		{
			_dinero = Godot.Mathf.Max(value, 0);
			EmitSignal(SignalName.DineroChanged, _dinero);
		}
	}

	[Signal] public delegate void DineroChangedEventHandler(int nuevo);

	public override void _Ready() => Instance = this;

	public bool TieneCredito(int cantidad) => _dinero >= cantidad;
	public void Cobrar(int cantidad) => Dinero -= cantidad;
	public void Pagar(int cantidad)  => Dinero += cantidad;

	public void LimpiarSesion() => Dinero = 0;
}
