using System.Collections.Generic;
using UnityEngine;
using ElReverso.Core;
using ElReverso.AI;

// Compañero controlado por el juego (modo individual). Hace el papel de Lumo.
// Ciclo SENSAR (tarjetas recibidas, su propio mundo, el fantasmita), PENSAR (máquina de estados de 6 estados)
// y ACTUAR (ruta A* sobre la cuadrícula del Reverso, anclarse, enviar tarjetas con retardo "humano").
// No conoce el mundo de Numa: solo lo que llega por tarjetas y lo que hay en el Reverso.
public class CompaneroBot : MonoBehaviour
{
    enum Ev { TarjetaRecibida, EsValida, EsDudosa, Cancelar, EsperaAnclado, Listo, Llego, SinRuta, Terminado, TerminadoAnclado, SinRespuesta }

    public Personaje yo;

    StateMachine<CompaneroBot, Ev> fsm;
    Siguiendo sSiguiendo; Leyendo sLeyendo; Buscando sBuscando; Anclado sAnclado; Esperando sEsperando; Ayudando sAyudando;
    bool iniciado;

    Interruptor objetivo;
    int cartaPendiente = -1;
    int cartaAyuda = 6;
    float susto;                       // tiempo que lleva el fantasmita amenazando cerca

    // ruta A*
    List<Paso> ruta;
    int paso;
    bool enSalto;
    bool saltoDespego;
    float tSalto, tProgreso;
    int ultimaCelda = -1;

    public string EstadoActual { get { return (fsm != null && fsm.CurrentState != null) ? fsm.CurrentState.GetType().Name : "-"; } }

    void Awake()
    {
        fsm = new StateMachine<CompaneroBot, Ev>("Companero");
        sSiguiendo = new Siguiendo(this); sLeyendo = new Leyendo(this); sBuscando = new Buscando(this);
        sAnclado = new Anclado(this); sEsperando = new Esperando(this); sAyudando = new Ayudando(this);

        fsm.AddTransition(sSiguiendo, Ev.TarjetaRecibida, sLeyendo);
        fsm.AddTransition(sBuscando, Ev.TarjetaRecibida, sLeyendo);
        fsm.AddTransition(sEsperando, Ev.TarjetaRecibida, sLeyendo);
        // una tarjeta que llega mientras se ancla o mientras pide ayuda tampoco se pierde
        fsm.AddTransition(sAnclado, Ev.TarjetaRecibida, sLeyendo);
        fsm.AddTransition(sAyudando, Ev.TarjetaRecibida, sLeyendo);

        fsm.AddTransition(sLeyendo, Ev.EsValida, sBuscando);
        fsm.AddTransition(sLeyendo, Ev.EsDudosa, sAyudando);
        fsm.AddTransition(sLeyendo, Ev.Cancelar, sSiguiendo);
        fsm.AddTransition(sLeyendo, Ev.EsperaAnclado, sEsperando);
        fsm.AddTransition(sLeyendo, Ev.Listo, sSiguiendo);

        fsm.AddTransition(sBuscando, Ev.Llego, sAnclado);
        fsm.AddTransition(sBuscando, Ev.SinRuta, sAyudando);

        fsm.AddTransition(sAnclado, Ev.Terminado, sEsperando);

        fsm.AddTransition(sEsperando, Ev.Listo, sSiguiendo);
        fsm.AddTransition(sEsperando, Ev.SinRespuesta, sAyudando);

        fsm.AddTransition(sAyudando, Ev.Terminado, sSiguiendo);
        fsm.AddTransition(sAyudando, Ev.TerminadoAnclado, sEsperando);
    }

    void OnEnable() { EventManager.Subscribe<CardSent>(AlOirTarjeta); }
    void OnDisable() { EventManager.Unsubscribe<CardSent>(AlOirTarjeta); }

    // SENSAR (oído): solo "oye" lo que oiría una persona: las tarjetas que Numa le envía.
    void AlOirTarjeta(CardSent e)
    {
        if (e.jugador != 0 || yo == null || !yo.controlBot || !iniciado)
            return;

        cartaPendiente = e.carta;

        if (!fsm.Fire(Ev.TarjetaRecibida))
        {
            if (fsm.CurrentState == sLeyendo)
            {
                sLeyendo.Reiniciar();
            }
        }
    }

    public void Reiniciar()
    {
        objetivo = null;
        cartaPendiente = -1;
        ruta = null;
        enSalto = false;
        if (yo != null) yo.ordenBot = Vector2.zero;
        if (iniciado && fsm.CurrentState != null) fsm.SetInitialState(sSiguiendo);
    }

    void Update()
    {
        if (yo == null || !yo.controlBot) return;
        if (!iniciado) { iniciado = true; fsm.SetInitialState(sSiguiendo); }
        fsm.Tick(Time.deltaTime);
    }

    Vector2 Pies() { return new Vector2(yo.transform.position.x, yo.transform.position.y - yo.altoCapsula * 0.5f); }

    // Reflejo de defensa: si un fantasmita amenaza dentro del radio, lo ahuyenta tras un tiempo humano de reacción.
    void RevisarFantasmita(float dt)
    {
        ShadowGhost g = PrototipoNivel1.I != null ? PrototipoNivel1.I.Fantasma : null;
        if (g == null || !g.gameObject.activeInHierarchy || !g.Amenaza || !yo.anclado) { susto = 0f; return; }
        if (Vector2.Distance(g.transform.position, yo.transform.position) > g.RadioDefensa) { susto = 0f; return; }
        susto += dt;
        if (susto >= 1.3f)
        {
            susto = 0f;
            g.TryRepelByInteraction(yo.transform.position);
        }
    }

    // ============================================================ estados
    class Siguiendo : IState
    {
        readonly CompaneroBot b;
        public Siguiendo(CompaneroBot b) { this.b = b; }
        public void Enter()
        {
            b.yo.ordenBot = Vector2.zero;
            b.ruta = null;
            if (b.yo.anclado) b.yo.Accion();          // suelta el interruptor
        }
        public void Tick(float dt) { }
        public void Exit() { }
    }

    class Leyendo : IState
    {
        readonly CompaneroBot b;
        float t;
        public Leyendo(CompaneroBot b) { this.b = b; }
        public void Reiniciar() 
        {
            t = 0.5f;
        }
        public void Enter() { b.yo.ordenBot = Vector2.zero; Reiniciar(); }
        public void Tick(float dt)
        {
            t -= dt;
            if (t > 0f) return;
            int c = b.cartaPendiente;
            b.cartaPendiente = -1;
            if (c <= 2)
            {
                Interruptor sw = PrototipoNivel1.I.BuscarInterruptor(c);
                if (sw == null || sw.bloqueado) { b.cartaAyuda = 6; b.fsm.Fire(Ev.EsDudosa); }    // tapado por la nube: "no entiendo"
                else { b.objetivo = sw; b.fsm.Fire(Ev.EsValida); }
            }
            else if (c == 3 || c == 4)                       // espera / avanza: sigue como estaba
            {
                if (b.yo.anclado) b.fsm.Fire(Ev.EsperaAnclado); else b.fsm.Fire(Ev.Cancelar);
            }
            else if (c == 5) b.fsm.Fire(Ev.Listo);           // listo: suelta
            else { b.cartaAyuda = 4; b.fsm.Fire(Ev.EsDudosa); }   // no entiendo: repite su tarjeta
        }
        public void Exit() { }
    }

    class Buscando : IState
    {
        readonly CompaneroBot b;
        public Buscando(CompaneroBot b) { this.b = b; }

        public void Enter()
        {
            // Si sigue anclado en otro interruptor (p. ej. la estrella y ahora le piden la espiral), primero se suelta:
            // anclado no puede caminar y se quedaba quieto para siempre recalculando la ruta.
            if (b.yo.anclado) b.yo.Accion();
            b.enSalto = false;
            b.saltoDespego = false;
            b.ultimaCelda = -1;
            b.tProgreso = Time.time;
            Calcular();
        }

        // A*: ruta desde la celda de Lumo hasta la celda del interruptor.
        void Calcular()
        {
            GridPathfinder g = PrototipoNivel1.I.Rejilla;
            Vector2 p = b.Pies();
            b.ruta = (g != null && b.objetivo != null)
                ? g.Buscar(g.CaminableCercana(g.ACelda(new Vector2(p.x, p.y + 0.1f)), 3), g.ACelda(new Vector2(b.objetivo.transform.position.x, 0.1f)))
                : null;
            b.paso = 1;
        }

        public void Tick(float dt)
        {
            if (b.ruta == null) { b.cartaAyuda = 6; b.fsm.Fire(Ev.SinRuta); return; }
            GridPathfinder g = PrototipoNivel1.I.Rejilla;
            Vector2 pies = b.Pies();
            Vector2Int celda = g.ACelda(new Vector2(pies.x, pies.y + 0.1f));
            Personaje yo = b.yo;

            // si pasan 4 s sin avanzar de celda, se vuelve a calcular la ruta
            int id = celda.y * g.ancho + celda.x;
            if (id != b.ultimaCelda) { b.ultimaCelda = id; b.tProgreso = Time.time; }
            else if (Time.time - b.tProgreso > 4f) { Calcular(); b.tProgreso = Time.time; b.enSalto = false; return; }

            // un salto en curso se mantiene pulsado (salto completo) hasta aterrizar
            if (b.enSalto)
            {
                if (!yo.EnSuelo)
                    b.saltoDespego = true;

                if (b.saltoDespego && yo.EnSuelo && Time.time - b.tSalto > 0.2f)
                {
                    b.enSalto = false;
                    b.saltoDespego = false;
                }
                else
                {
                    Vector2 o = yo.ordenBot;
                    o.y = 1f;
                    yo.ordenBot = o;
                }
            }

            while (b.paso < b.ruta.Count && celda.x == b.ruta[b.paso].x) b.paso++;

            float dirX;
            if (b.paso >= b.ruta.Count)
            {
                // llegó a la celda del interruptor: ajuste fino hasta quedar encima
                float dx = b.objetivo.transform.position.x - pies.x;
                if (Mathf.Abs(dx) < 0.15f)
                {
                    yo.ordenBot = Vector2.zero;
                    b.fsm.Fire(Ev.Llego);
                    return;
                }
                dirX = Mathf.Sign(dx);
            }
            else
            {
                Paso sig = b.ruta[b.paso];
                dirX = Mathf.Sign(sig.x - celda.x);
                if (dirX == 0f) dirX = 1f;
                // Detectar el charco directamente delante de Lumo.
                if (!b.enSalto && yo.EnSuelo)
                {
                    int direccion = (int)dirX;

                    bool charcoDelante = g.Bloqueada(celda.x + direccion, celda.y);

                    float distanciaBorde =
                        (g.BordeX(celda.x, direccion) - pies.x) * direccion;

                    // Salta si encuentra el charco o si la ruta indica un salto.
                    if (charcoDelante || (sig.salto && distanciaBorde <= 0.5f))
                    {
                        b.enSalto = true;
                        b.saltoDespego = false;
                        b.tSalto = Time.time;
                    }
                }
            }

            // Detectar el objeto del charco antes de llegar a tocarlo.
            if (!b.enSalto && yo.EnSuelo && dirX != 0)
            {
                Vector2 punto = new Vector2(
                    pies.x + dirX * 0.65f,
                    pies.y + 0.25f
                );

                Collider2D[] cercanos = Physics2D.OverlapBoxAll(
                    punto,
                    new Vector2(0.55f, 0.45f),
                    0f
                );

                bool hayCharco = false;

                foreach (Collider2D col in cercanos)
                {
                    if (col != null && col.gameObject.name == "CharcoDeTinta")
                    {
                        hayCharco = true;
                        break;
                    }
                }

                if (hayCharco)
                {
                    b.enSalto = true;
                    b.saltoDespego = false;
                    b.tSalto = Time.time;
                }
            }
            yo.ordenBot = new Vector2(dirX, b.enSalto ? 1f : 0f);
        }

        public void Exit()
        {
            b.yo.ordenBot = Vector2.zero;
            b.enSalto = false;
            b.saltoDespego = false;
        }
    }

    class Anclado : IState
    {
        readonly CompaneroBot b;
        bool enviado;
        public Anclado(CompaneroBot b) { this.b = b; }
        public void Enter() { enviado = false; b.yo.ordenBot = Vector2.zero; b.yo.Accion(); }      // se ancla
        public void Tick(float dt)
        {
            if (enviado) return;
            enviado = true;
            if (b.yo.anclado) PrototipoNivel1.I.Enviar(1, 4);       // envía "avanza"
            b.fsm.Fire(Ev.Terminado);
        }
        public void Exit() { }
    }

    class Esperando : IState
    {
        readonly CompaneroBot b;
        float sinRespuesta;
        public Esperando(CompaneroBot b) { this.b = b; }
        public void Enter() { sinRespuesta = 0f; }
        public void Tick(float dt)
        {
            b.RevisarFantasmita(dt);
            if (!b.yo.anclado) { b.fsm.Fire(Ev.Listo); return; }       // un fantasmita lo soltó: vuelve a esperar órdenes
            if (PrototipoNivel1.I.completado) { b.fsm.Fire(Ev.Listo); return; }
            sinRespuesta += dt;
            if (sinRespuesta >= 20f) { b.cartaAyuda = 4; b.fsm.Fire(Ev.SinRespuesta); }     // 20 s sin respuesta: repite
        }
        public void Exit() { }
    }

    class Ayudando : IState
    {
        readonly CompaneroBot b;
        float t;
        public Ayudando(CompaneroBot b) { this.b = b; }
        public void Enter()
        {
            t = 1.5f;
            b.yo.ordenBot = Vector2.zero;
            b.yo.MostrarDuda(2f);
            PrototipoNivel1.I.Enviar(1, b.cartaAyuda);
        }
        public void Tick(float dt)
        {
            t -= dt;
            if (t > 0f) return;
            b.fsm.Fire(b.yo.anclado ? Ev.TerminadoAnclado : Ev.Terminado);
        }
        public void Exit() { }
    }
}
