using Godot;
using System;

public partial class ZombieRadar : Node2D
{
	[Export] public int NumRayos = 8;
	[Export] public float RadioDeteccion = 32f;

	private Vector2[] _direcciones;
	private float[] _interes;
	private float[] _peligro;

	public override void _Ready()
	{
		_direcciones = new Vector2[NumRayos];
		_interes = new float[NumRayos];
		_peligro = new float[NumRayos];

		// Inicializar las direcciones en un círculo completo
		for (int i = 0; i < NumRayos; i++)
		{
			float angulo = i * Mathf.Tau / NumRayos;
			_direcciones[i] = Vector2.Right.Rotated(angulo);
		}
	}

	public Vector2 ObtenerDireccionOptima(Vector2 posicionActual, Vector2 posicionObjetivo, PhysicsDirectSpaceState2D espacioFisico, uint mascaraColision, Godot.Rid ridExcluir)
	{
		// 1. Resetear arrays
		Array.Clear(_interes, 0, NumRayos);
		Array.Clear(_peligro, 0, NumRayos);

		// 2. Calcular Interés (Hacia dónde está el jugador)
		Vector2 dirHaciaObjetivo = (posicionObjetivo - posicionActual).Normalized();
		for (int i = 0; i < NumRayos; i++)
		{
			float punto = _direcciones[i].Dot(dirHaciaObjetivo);
			_interes[i] = Mathf.Max(0, punto);
		}

		// 3. Calcular Peligro (Uso de Raycasts directos)
		for (int i = 0; i < NumRayos; i++)
		{
			var query = PhysicsRayQueryParameters2D.Create(
				posicionActual, 
				posicionActual + _direcciones[i] * RadioDeteccion, 
				mascaraColision
			);
			
			// Asignamos el RID de exclusión usando la colección nativa de Godot
			query.Exclude = new Godot.Collections.Array<Godot.Rid> { ridExcluir };

			var resultado = espacioFisico.IntersectRay(query);

			if (resultado.Count > 0)
			{
				Vector2 colPos = (Vector2)resultado["position"];
				float distancia = posicionActual.DistanceTo(colPos);
				_peligro[i] = 1.0f - (distancia / RadioDeteccion);
			}
		}

		// 4. Contrastar Contexto y Elegir el mejor vector
		Vector2 direccionFinal = Vector2.Zero;
		for (int i = 0; i < NumRayos; i++)
		{
			if (_peligro[i] > 0.0f)
			{
				_interes[i] -= _peligro[i];
			}
			
			direccionFinal += _direcciones[i] * _interes[i];
		}

		return direccionFinal.Normalized();
	}
}
