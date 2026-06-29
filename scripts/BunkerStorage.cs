using Godot;

public partial class BunkerStorage : Area2D
{
	[Export] public StorageResource Resource;
	[Export] public string UniqueStorageID = "default_storage";

	private bool      _playerNear = false;
	private StorageUI _storageUI;
	private Sprite2D _sprite;

	public override void _Ready()
	{
		BodyEntered += OnBodyEntered;
		BodyExited  += OnBodyExited;

		_storageUI = GetTree().Root.FindChild("StorageUI", true, false) as StorageUI;

		if (Resource != null)
		{
			Resource = (StorageResource)Resource.Duplicate();
			Resource.StorageID = UniqueStorageID;
			
			GD.Print($"[DEBUG] Cofre inicializado con ID: {Resource.StorageID}");
		}

		_sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		if (_sprite != null && Resource?.Icon != null)
			_sprite.Texture = Resource.Icon;
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!_playerNear || _storageUI == null) return;

		// Si presionas la tecla de interactuar (E), abre o cierra el baúl
		if (@event.IsActionPressed("interact"))
		{
			if (_storageUI.Visible)
				_storageUI.Close();
			else
				_storageUI.Open(Resource);

			GetViewport().SetInputAsHandled();
		}
	}

	private void OnBodyEntered(Node2D body)
	{
		if (body is Player) 
		{
			_playerNear = true;
			
			// Buscamos el HUD para mostrar el mensaje
			var hud = GetTree().Root.FindChild("HUD", true, false) as HUD;
			if (hud != null && Resource != null)
			{
				// Usamos el DisplayName del recurso para que sea dinámico
				hud.SetActionLabel($"[E] OPEN {Resource.DisplayName.ToUpper()}");
			}
		}
	}

	private void OnBodyExited(Node2D body)
	{
		if (body is Player)
		{
			_playerNear = false;
			_storageUI?.Close();

			// Limpiamos el mensaje del HUD
			var hud = GetTree().Root.FindChild("HUD", true, false) as HUD;
			hud?.SetActionLabel(""); 
		}
	}
}
