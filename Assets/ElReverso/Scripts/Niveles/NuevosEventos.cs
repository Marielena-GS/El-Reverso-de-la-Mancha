using UnityEngine;

namespace ElReverso.Core
{
    // Eventos de los niveles 2 y 3 (se suman al catálogo de Eventos.cs, que no se modifica).
    // Siguen la misma regla: structs de solo lectura, sin referencias a la escena.

    public readonly struct RuneChargeChanged
    {
        public readonly int id; public readonly float carga;          // carga de 0 a 1
        public RuneChargeChanged(int id, float carga) { this.id = id; this.carga = carga; }
    }
    public readonly struct GuardianAwakened
    {
        public readonly Vector2 posicion;
        public GuardianAwakened(Vector2 posicion) { this.posicion = posicion; }
    }
    public readonly struct MirrorRotated
    {
        public readonly int id, grados;
        public MirrorRotated(int id, int grados) { this.id = id; this.grados = grados; }
    }
    public readonly struct BeamBlinked
    {
        public readonly bool abierto;
        public BeamBlinked(bool abierto) { this.abierto = abierto; }
    }
    public readonly struct AccordionBridgeChanged
    {
        public readonly float progreso; public readonly bool bloqueado;   // bloqueado = el trinquete lo sujeta
        public AccordionBridgeChanged(float progreso, bool bloqueado) { this.progreso = progreso; this.bloqueado = bloqueado; }
    }
    public readonly struct PowerUpChanged
    {
        public readonly int jugador, estado; public readonly bool activo;   // estado = (int)EstadoHongo
        public PowerUpChanged(int jugador, int estado, bool activo) { this.jugador = jugador; this.estado = estado; this.activo = activo; }
    }
}
