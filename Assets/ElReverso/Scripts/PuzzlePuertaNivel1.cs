using System;

// Acertijo exclusivo del Nivel 1. Las siete tarjetas conservan sus índices originales.
// En propuestas todas son símbolos; en confirmación 5 = Listo y 6 = No entiendo.
public sealed class PuzzlePuertaNivel1
{
    public enum Estado { Inactivo, Preparando, SimboloComun, EntrePruebas, SimboloAusente, Resuelto }
    public Estado EstadoActual { get; private set; }
    public int LucesEncendidas { get; private set; }
    public int Version { get; private set; }
    public int RevisionTurno { get; private set; }
    // -1: cualquiera puede iniciar; 0: Numa; 1: Lumo.
    public int Turno { get; private set; }
    public bool EnConfirmacion { get; private set; }
    public bool ErrorUltimoIntento { get; private set; }
    public bool EnPrueba { get { return EstadoActual == Estado.SimboloComun || EstadoActual == Estado.SimboloAusente; } }
    public bool BloqueaJuego { get { return EnPrueba || EstadoActual == Estado.EntrePruebas || EstadoActual == Estado.Resuelto; } }

    readonly Random azar;
    readonly int[,] simbolos = new int[2, 3];
    readonly int[] seleccion = { -1, -1 };
    readonly bool[] confirmado = new bool[2];
    int respuestaCorrecta;

    public PuzzlePuertaNivel1() : this(new Random()) { }
    public PuzzlePuertaNivel1(int semilla) : this(new Random(semilla)) { }
    PuzzlePuertaNivel1(Random random) { azar = random; Reiniciar(); }

    public void Reiniciar()
    {
        EstadoActual = Estado.Inactivo;
        LucesEncendidas = 0;
        respuestaCorrecta = -1;
        LimpiarRespuestas(-1, false);
    }

    public void Preparar()
    {
        if (EstadoActual == Estado.Inactivo) EstadoActual = Estado.Preparando;
    }

    public void Iniciar()
    {
        if (EstadoActual != Estado.Preparando) return;
        Generar(false);
        EstadoActual = Estado.SimboloComun;
    }

    public void SiguientePrueba()
    {
        if (EstadoActual != Estado.EntrePruebas) return;
        Generar(true);
        EstadoActual = Estado.SimboloAusente;
    }

    void Generar(bool ausencia)
    {
        int[] p = { 0, 1, 2, 3, 4, 5, 6 };
        Mezclar(p);
        if (!ausencia)
        {
            // Cinco tarjetas distintas en total; la única coincidencia es p[0].
            Poner(0, p[0], p[1], p[2]);
            Poner(1, p[0], p[3], p[4]);
            respuestaCorrecta = p[0];
        }
        else
        {
            // Seis tarjetas distintas; la séptima está ausente en ambas puertas.
            Poner(0, p[0], p[1], p[2]);
            Poner(1, p[3], p[4], p[5]);
            respuestaCorrecta = p[6];
        }
        LimpiarRespuestas(-1, false);
    }

    void Mezclar(int[] p)
    {
        for (int i = p.Length - 1; i > 0; i--)
        {
            int j = azar.Next(i + 1);
            int tmp = p[i]; p[i] = p[j]; p[j] = tmp;
        }
    }

    void Poner(int jugador, int a, int b, int c)
    {
        int[] p = { a, b, c };
        Mezclar(p);
        for (int i = 0; i < 3; i++) simbolos[jugador, i] = p[i];
    }

    public int Simbolo(int jugador, int indice) { return simbolos[jugador, indice]; }
    public int Seleccion(int jugador) { return seleccion[jugador]; }
    public bool Confirmado(int jugador) { return confirmado[jugador]; }
    public bool Contiene(int jugador, int carta)
    {
        for (int i = 0; i < 3; i++) if (simbolos[jugador, i] == carta) return true;
        return false;
    }

    public bool PuedeEnviar(int jugador)
    {
        return EnPrueba && jugador >= 0 && jugador < 2 && (Turno == -1 || Turno == jugador)
            && (!EnConfirmacion ? seleccion[jugador] < 0 : !confirmado[jugador]);
    }

    public bool PuedeEnviar(int jugador, int carta)
    {
        return PuedeEnviar(jugador) && carta >= 0 && carta < 7
            && (!EnConfirmacion || carta == 5 || carta == 6);
    }

    void LimpiarRespuestas(int siguienteTurno, bool error)
    {
        for (int i = 0; i < 2; i++) { seleccion[i] = -1; confirmado[i] = false; }
        EnConfirmacion = false;
        ErrorUltimoIntento = error;
        Turno = siguienteTurno;
        Version++;
        RevisionTurno++;
    }

    // La validación también se hace aquí: no basta con bloquear la interfaz.
    public bool RecibirTarjeta(int jugador, int carta)
    {
        if (!PuedeEnviar(jugador, carta)) return false;
        int otro = 1 - jugador;
        Turno = otro;
        RevisionTurno++;
        if (!EnConfirmacion)
        {
            seleccion[jugador] = carta;
            ErrorUltimoIntento = false;
            if (seleccion[0] >= 0 && seleccion[1] >= 0) EnConfirmacion = true;
            return true;
        }
        if (carta == 6)
        {
            // Rechazar no quita ninguna luz ni cambia las pistas. El otro abre el nuevo intercambio.
            LimpiarRespuestas(otro, false);
            return true;
        }
        confirmado[jugador] = true;
        if (confirmado[0] && confirmado[1]) Validar(otro);
        return true;
    }

    void Validar(int siguienteTurno)
    {
        if (seleccion[0] != respuestaCorrecta || seleccion[1] != respuestaCorrecta)
        {
            LimpiarRespuestas(siguienteTurno, true);
            return;
        }
        ErrorUltimoIntento = false;
        LucesEncendidas++;
        EstadoActual = LucesEncendidas == 1 ? Estado.EntrePruebas : Estado.Resuelto;
        Turno = -1;
        Version++;
    }
}
