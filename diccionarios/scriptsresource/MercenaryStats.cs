using Godot;
using System.Collections.Generic;

[GlobalClass] 
public partial class MercenaryStats : Resource
{
	[ExportGroup("Supervivencia")]
	[Export] public float VidaMax = 100f;
	[Export] public float VelocidadBase = 60f;
	[Export] public float VelocidadSprint = 90f;
	[Export] public float Respiracion = 7.0f; // Minutos que tiene el jugador durante la extraccion antes de morir

	[ExportGroup("Protecciones (0.0 a 1.0)")]
	[Export] public float ProtGolpes = 0.1f;
	[Export] public float ProtCortadas = 0.05f;
	[Export] public float ProtBalas = 0.0f;

	[ExportGroup("Combate")]
	[Export] public float Punteria = 1.0f; // Multiplicador de Headshot
	[Export] public float Control = 1.0f;  // angulo de dispercion de las balas 1.0 base
	[Export] public float Tecnica = 1.0f;  // Mitiga la velocidad de movimiento mientras disparas.
	[Export] public float Destreza = 1.0f; // aumento o disminuye el tiempo de recarga

	[ExportGroup("Habilidades Técnicas")]
	[Export] public float TiempoApertura = 3.0f; // tiempo que tarda abrir/forzar un contenedor o puerta.
	[Export] public float Robo = 0.25f; // aumenta la probabilidad de exito al abrir cerraduras
	[Export] public float Regateo = 0.5f; // mejora o disminuye precios de venta y compra
	[Export] public float Medicina = 1.0f; // cantidad de salud que se regenera x segundo
	[Export] public int Armeria = 1; // nivel maximo al que se puede mejorar un arma
	[Export] public int Sastreria = 1; // nivel maximo al que se puede mejorar la vestimenta
	[Export] public int Reciclaje = 0; // items extra otorgados al desarmar un item
	[Export] public int Modificacion = 0; // cantidad de efectos que se le puede poner a un arma/vestimenta

	[ExportGroup("Sistema Global")]
	[Export] public int Racha = 0; // Se suma al extraer, se pierde al morir, alterando stats y cantidad de ENEMIGOS
}
