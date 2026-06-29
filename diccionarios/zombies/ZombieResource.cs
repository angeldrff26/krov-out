using Godot;
using System;

[GlobalClass]

public partial class ZombieResource : Resource
{
	[ExportGroup("Visual")]
	[Export] public string AnimID = "zombie";
	[Export] public Texture2D Sprite;

	[ExportGroup("Stats")]
	[Export] public float VidaMax         = 60f;
	[Export] public float VelocidadBase   = 25f;  // merodeando
	[Export] public float VelocidadPerseguir = 45f;
	[Export] public float Regeneracion    = 0f;   // HP/s, 0 = sin regen

	[ExportGroup("Protecciones (0-1)")]
	[Export] public float ProtBalas       = 0f;
	[Export] public float ProtSangrado    = 0f;   // reduce duración/daño de sangrado
	[Export] public float ProtRadiacion   = 0f;   // reduce duración de radiación

	[ExportGroup("Ataque")]
	[Export] public float DañoGolpe       = 8f;   // rasguño/golpe
	[Export] public float DañoMordida     = 20f;  // crítico
	[Export] public float ProbMordida     = 0.25f; // prob de mordida vs golpe
	[Export] public float ProbInfectar    = 0.3f;  // solo si muerde
	[Export] public float RangoAtaque     = 28f;
	[Export] public float CooldownAtaque  = 1.2f;

	[ExportGroup("Especiales")]
	[Export] public bool  EscupeAcido     = false; // ranged, aplica quemadura
	[Export] public bool  ExplosionAlMorir= false; // daño en área al morir
	[Export] public float RadioExplosion  = 64f;
	[Export] public float DañoExplosion   = 40f;
	[Export] public bool  Vampirismo      = false; // mordida cura y sube vida máx
	[Export] public bool  EsporasAura     = false; // área de esporas aplica radiación (el área la pones tú)
	[Export] public float RangoDeteccion  = 200f; // con raycast (línea de visión)

	[ExportGroup("Loot")]
	[Export] public ContainerResource LootTable; // mismo sistema que containers

	[ExportGroup("Spawn")]
	[Export] public int PesoSpawn = 10; // mayor peso = más probable de aparecer
}
