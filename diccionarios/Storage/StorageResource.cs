using Godot;

[GlobalClass]
public partial class StorageResource : Resource
{
	[Export] public string StorageID   = "storage_default";
	[Export] public string DisplayName = "Storage";
	[Export] public int    MaxSlots    = 20;
	[Export] public Texture2D Icon     = null;
}
