using Godot;
using System;

// ESTO es lo que el Zombie busca. Si aquí dice otra cosa, no lo encontrará.
public partial class DamagePopup : Label 
{
	public override void _Ready()
	{
		var tween = CreateTween().SetParallel(true);
		tween.TweenProperty(this, "position:y", Position.Y - 30, 0.8f);
		tween.TweenProperty(this, "modulate:a", 0.0f, 0.8f);
		tween.Chain().TweenCallback(Callable.From(QueueFree));
	}
}
