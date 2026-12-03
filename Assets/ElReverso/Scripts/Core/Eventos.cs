using UnityEngine;

namespace ElReverso.Core
{
    // Catálogo de eventos del juego (mapa de eventos del GDD, 7.20). Son datos mínimos, sin referencias a la escena.

    // Tarjetas
    public readonly struct CardSent
    {
        public readonly int jugador, carta; public readonly Vector2 posicion;
        public CardSent(int jugador, int carta, Vector2 posicion) { this.jugador = jugador; this.carta = carta; this.posicion = posicion; }
    }
    public readonly struct CardReceived
    {
        public readonly int jugador, carta;
        public CardReceived(int jugador, int carta) { this.jugador = jugador; this.carta = carta; }
    }

    // Interruptores y puentes
    public readonly struct SwitchAnchored
    {
        public readonly int simbolo; public readonly Vector2 posicion;
        public SwitchAnchored(int simbolo, Vector2 posicion) { this.simbolo = simbolo; this.posicion = posicion; }
    }
    public readonly struct SwitchReleased
    {
        public readonly int simbolo;
        public SwitchReleased(int simbolo) { this.simbolo = simbolo; }
    }
    public readonly struct BridgeShown
    {
        public readonly int indice; public readonly Vector2 posicion;
        public BridgeShown(int indice, Vector2 posicion) { this.indice = indice; this.posicion = posicion; }
    }
    public readonly struct BridgeHidden
    {
        public readonly int indice;
        public BridgeHidden(int indice) { this.indice = indice; }
    }

    // Nivel
    public readonly struct DoorReached
    {
        public readonly int jugador;
        public DoorReached(int jugador) { this.jugador = jugador; }
    }
    public readonly struct LevelCompleted
    {
        public readonly int nivel; public readonly float tiempo;
        public LevelCompleted(int nivel, float tiempo) { this.nivel = nivel; this.tiempo = tiempo; }
    }

    // Sellos del Diario
    public readonly struct StickerCollected
    {
        public readonly int id; public readonly Vector2 posicion;
        public StickerCollected(int id, Vector2 posicion) { this.id = id; this.posicion = posicion; }
    }
    public readonly struct StickerPasted
    {
        public readonly int id;
        public StickerPasted(int id) { this.id = id; }
    }

    // Fantasmitas saboteadores
    public readonly struct GhostStateChanged
    {
        public readonly int estado; public readonly Vector2 posicion, destino;
        public GhostStateChanged(int estado, Vector2 posicion, Vector2 destino) { this.estado = estado; this.posicion = posicion; this.destino = destino; }
    }
    public readonly struct ObjectSabotaged
    {
        public readonly int simbolo; public readonly Vector2 posicion;
        public ObjectSabotaged(int simbolo, Vector2 posicion) { this.simbolo = simbolo; this.posicion = posicion; }
    }
    public readonly struct ObjectRestored
    {
        public readonly int simbolo;
        public ObjectRestored(int simbolo) { this.simbolo = simbolo; }
    }
    public readonly struct GhostRepelled
    {
        public readonly Vector2 posicion;
        public GhostRepelled(Vector2 posicion) { this.posicion = posicion; }
    }

    // Obstáculos y plataformas
    public readonly struct HazardHit
    {
        public readonly int jugador; public readonly Vector2 posicion;
        public HazardHit(int jugador, Vector2 posicion) { this.jugador = jugador; this.posicion = posicion; }
    }
    public readonly struct PlayerRespawned
    {
        public readonly int jugador, causa;      // causa: 0 vacío, 1 charco de tinta
        public PlayerRespawned(int jugador, int causa) { this.jugador = jugador; this.causa = causa; }
    }
    public readonly struct PlatformRideStarted
    {
        public readonly int jugador;
        public PlatformRideStarted(int jugador) { this.jugador = jugador; }
    }
    public readonly struct PlatformRideEnded
    {
        public readonly int jugador;
        public PlatformRideEnded(int jugador) { this.jugador = jugador; }
    }

    // Ajustes, guardado y pools
    public readonly struct SettingsChanged
    {
        public readonly int clave; public readonly bool valor;      // clave: 0 reducir movimiento, 1 alto contraste, 2 reducir peligros
        public SettingsChanged(int clave, bool valor) { this.clave = clave; this.valor = valor; }
    }
    public readonly struct GameSaved
    {
        public readonly int version;
        public GameSaved(int version) { this.version = version; }
    }
    public readonly struct GameLoaded
    {
        public readonly int version; public readonly bool habiaPartida;
        public GameLoaded(int version, bool habiaPartida) { this.version = version; this.habiaPartida = habiaPartida; }
    }
    public readonly struct PoolExhausted
    {
        public readonly string pool;
        public PoolExhausted(string pool) { this.pool = pool; }
    }

    // Anillo de tarjetas, caducidad, nube, color y modo individual (completan el mapa de eventos de 7.20)
    public readonly struct RingOpened { public readonly int jugador; public RingOpened(int jugador) { this.jugador = jugador; } }
    public readonly struct RingClosed { public readonly int jugador; public RingClosed(int jugador) { this.jugador = jugador; } }
    public readonly struct CardExpired { public readonly int jugador, carta; public CardExpired(int jugador, int carta) { this.jugador = jugador; this.carta = carta; } }
    public readonly struct CloudDispersed { public readonly int nivel; public CloudDispersed(int nivel) { this.nivel = nivel; } }
    public readonly struct ColorChanged { public readonly int nivel; public readonly float saturacion; public ColorChanged(int nivel, float saturacion) { this.nivel = nivel; this.saturacion = saturacion; } }
    public readonly struct CompanionModeChanged { public readonly bool activo; public CompanionModeChanged(bool activo) { this.activo = activo; } }
}
