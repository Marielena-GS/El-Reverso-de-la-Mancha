using System.Collections.Generic;
using UnityEngine;
using ElReverso.Core;

// Compañero controlado por el juego que hace el papel de Numa (modo individual jugando con Lumo).
// Numa no salta: camina hacia la derecha y, al llegar a un hueco sin puente, le pide a Lumo el símbolo
// del hueco con una tarjeta. Cuando aparece el puente lo cruza y envía "Listo"; al llegar a la puerta
// envía "Avanza" para llamar a Lumo. Como una persona, solo sabe lo que ve en el Anverso y las tarjetas que recibe.
public class BotNuma : MonoBehaviour
{
    public Personaje yo;

    readonly BotAcertijo acertijo = new BotAcertijo(0, true);

    int puentePedido = -1;          // índice del puente cuyo símbolo se pidió (para enviar "Listo" al cruzarlo)
    float repetirPedido;            // cuándo volver a pedir el símbolo si el puente no aparece
    float repetirAvanza;            // cuándo volver a enviar "Avanza" desde la puerta
    int cartaPendiente = -1;        // tarjeta que se enviará tras un pequeño retardo "humano"
    float enviarEn;
    string estado = "Caminando";

    const float RepetirPedido = 7f;
    const float RepetirAvanza = 10f;

    public string EstadoActual { get { return PrototipoNivel1.I != null && PrototipoNivel1.I.PuzzleBloqueaJuego ? "PuzzlePuerta" : estado; } }

    void OnEnable() { EventManager.Subscribe<CardSent>(AlOirTarjeta); }
    void OnDisable() { EventManager.Unsubscribe<CardSent>(AlOirTarjeta); }

    // "No entiendo" de Lumo: vuelve a pedir el símbolo enseguida.
    void AlOirTarjeta(CardSent e)
    {
        if (e.jugador != 1 || yo == null || !yo.controlBot) return;
        if (PrototipoNivel1.I != null && PrototipoNivel1.I.PuzzleBloqueaJuego) return;
        if (e.carta == 6 && puentePedido >= 0) repetirPedido = Time.time + 1.2f;
    }

    public void Reiniciar()
    {
        acertijo.Reiniciar();
        puentePedido = -1;
        repetirPedido = 0f;
        repetirAvanza = 0f;
        cartaPendiente = -1;
        estado = "Caminando";
        if (yo != null) yo.ordenBot = Vector2.zero;
    }

    void Programar(int carta)
    {
        if (cartaPendiente >= 0) return;
        cartaPendiente = carta;
        enviarEn = Time.time + Random.Range(0.7f, 1.1f);
    }

    void Update()
    {
        if (yo == null || !yo.controlBot || Time.deltaTime <= 0f) return;
        PrototipoNivel1 juego = PrototipoNivel1.I;
        if (juego == null) return;
        if (juego.PuzzleBloqueaJuego)
        {
            yo.ordenBot = Vector2.zero;
            cartaPendiente = -1;
            acertijo.Actualizar(juego);
            return;
        }
        if (juego.completado || yo.Paralizado) { yo.ordenBot = Vector2.zero; return; }

        if (cartaPendiente >= 0 && Time.time >= enviarEn)
        {
            juego.Enviar(0, cartaPendiente);
            cartaPendiente = -1;
        }

        IList<Puente> puentes = juego.Puentes;
        float x = yo.transform.position.x;

        // Puente ya cruzado: "Listo", Lumo puede soltar el interruptor.
        if (puentePedido >= 0 && puentePedido < puentes.Count && x > puentes[puentePedido].xDer + 0.6f && yo.EnSuelo)
        {
            Programar(5);
            puentePedido = -1;
        }

        // El primer puente que aún queda por delante.
        int sig = -1;
        for (int i = 0; i < puentes.Count; i++)
            if (x < puentes[i].xDer + 0.3f) { sig = i; break; }

        float dir;
        Sello hoja = juego.SelloNuma;
        if (sig == 0 && puentePedido < 0 && hoja != null && !hoja.recogido && hoja.gameObject.activeInHierarchy)
        {
            // antes de pedir el primer puente, recoge la Hoja (cambia de sitio en la primera isla)
            float dh = hoja.transform.position.x - x;
            dir = Mathf.Abs(dh) < 0.1f ? 0f : Mathf.Sign(dh);
            estado = "BuscandoSello";
        }
        else if (sig >= 0)
        {
            Puente p = puentes[sig];
            float alto = p.xIzq - 0.55f;            // se detiene junto al borde del hueco
            if (p.activo || x > p.xIzq)
            {
                dir = 1f;
                estado = "Cruzando";
            }
            else if (x < alto - 0.1f)
            {
                dir = 1f;
                estado = "Caminando";
            }
            else
            {
                dir = 0f;
                estado = "PidiendoSimbolo";
                // pide el símbolo del hueco; si el puente no aparece, lo repite de vez en cuando
                // (mientras Lumo está anclado construyéndolo, espera con paciencia)
                if (p.control != null && p.control.activo) repetirPedido = Time.time + RepetirPedido;
                if (p.control != null && (puentePedido != sig || Time.time >= repetirPedido))
                {
                    Programar(p.control.simbolo);
                    puentePedido = sig;
                    repetirPedido = Time.time + RepetirPedido;
                }
            }
        }
        else
        {
            float dx = juego.XPuertaNuma - x;
            if (Mathf.Abs(dx) < 0.25f)
            {
                dir = 0f;
                estado = "EnPuerta";
                if (juego.PuzzleEnPreparacion && yo.EnSuelo && Time.time >= repetirAvanza)
                {
                    Programar(4);
                    repetirAvanza = Time.time + RepetirAvanza;
                }
            }
            else
            {
                dir = Mathf.Sign(dx);
                estado = "YendoAPuerta";
            }
        }
        yo.ordenBot = new Vector2(dir, 0f);
    }
}

// Turnos del acertijo de la puerta para un compañero controlado por el juego (Numa o Lumo).
// Solo usa lo que vería una persona: los símbolos de su propia puerta y las tarjetas que el otro ya envió;
// nunca consulta la respuesta.
public sealed class BotAcertijo
{
    readonly int yo;                    // 0 Numa, 1 Lumo
    readonly bool iniciaRonda;          // si abre el primer intercambio de cada ronda
    int ronda = -1, revision = -1, ultimaAjena = -1;
    readonly bool[] propuestas = new bool[7];
    float espera;

    public BotAcertijo(int jugador, bool inicia) { yo = jugador; iniciaRonda = inicia; }

    public void Reiniciar()
    {
        ronda = -1;
        revision = -1;
        ultimaAjena = -1;
        espera = 0f;
        System.Array.Clear(propuestas, 0, propuestas.Length);
    }

    bool Candidata(PuzzlePuertaNivel1 p, int c)
    {
        if (c < 0 || c >= 7) return false;
        bool presente = p.Contiene(yo, c);
        return p.EstadoActual == PuzzlePuertaNivel1.Estado.SimboloComun ? presente : !presente;
    }

    int Elegir(PuzzlePuertaNivel1 p)
    {
        int propuesta = p.Seleccion(1 - yo);   // una tarjeta que el otro ya envió, no su pista privada
        if (Candidata(p, propuesta)) return propuesta;
        if (!p.ErrorUltimoIntento && Candidata(p, ultimaAjena)) return ultimaAjena;
        for (int pasada = 0; pasada < 2; pasada++)
        {
            for (int c = 0; c < 7; c++)
                if (Candidata(p, c) && !propuestas[c]) return c;
            System.Array.Clear(propuestas, 0, propuestas.Length);
        }
        return -1;
    }

    public void Actualizar(PrototipoNivel1 juego)
    {
        PuzzlePuertaNivel1 p = juego.PuzzlePuerta;
        if (ronda != p.LucesEncendidas)
        {
            ronda = p.LucesEncendidas;
            revision = -1;
            ultimaAjena = -1;
            System.Array.Clear(propuestas, 0, propuestas.Length);
        }
        if (!p.EnPrueba || Time.deltaTime <= 0f) return;
        // Conserva una propuesta compatible aunque se reinicie el intercambio.
        // Un fallo de validación descarta esa evidencia.
        int ajena = p.Seleccion(1 - yo);
        if (p.ErrorUltimoIntento) ultimaAjena = -1;
        else if (Candidata(p, ajena)) ultimaAjena = ajena;
        // Respeta el turno; al empezar una ronda solo abre quien inicia (el otro deja leer su puerta).
        if (!p.PuedeEnviar(yo) || (p.Turno == -1 && !iniciaRonda)) { revision = -1; return; }
        if (revision != p.RevisionTurno)
        {
            revision = p.RevisionTurno;
            espera = p.Turno == -1 ? Random.Range(1.8f, 2.6f) : Random.Range(1f, 1.5f);
        }
        espera -= Time.deltaTime;
        if (espera > 0f) return;
        int carta;
        bool eraPropuesta = !p.EnConfirmacion;
        if (p.EnConfirmacion)
        {
            int propia = p.Seleccion(yo);
            carta = propia == ajena && Candidata(p, propia) ? 5 : 6;
        }
        else carta = Elegir(p);
        if (carta < 0) return;
        if (juego.Enviar(yo, carta))
        {
            if (eraPropuesta) propuestas[carta] = true;
            revision = -1;
        }
    }
}
