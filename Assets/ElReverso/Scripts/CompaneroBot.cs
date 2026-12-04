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
    enum Ev { TarjetaRecibida, EsValida, EsDudosa, Cancelar, EsperaAnclado, Listo, Llego, SinRuta, Terminado, TerminadoAnclado, SinRespuesta, LlegoPuerta }

    public Personaje yo;

    StateMachine<CompaneroBot, Ev> fsm;
    Siguiendo sSiguiendo; Leyendo sLeyendo; Buscando sBuscando; Anclado sAnclado; Esperando sEsperando; Ayudando sAyudando;
    bool iniciado;

    Interruptor objetivo;
    bool haciaPuerta;
    int rondaPuzzle = -1, revisionPuzzle = -1, ultimaPropuestaNuma = -1;
    readonly bool[] propuestasBot = new bool[7];
    float tiempoPuzzle;

    // Solo se usan las cartas de la propia puerta y las propuestas ya comunicadas.
    bool CandidataPuzzle(PuzzlePuertaNivel1 p, int c)
    {
        if (c < 0 || c >= 7) return false;
        bool presente = p.Contiene(1, c);
        return p.EstadoActual == PuzzlePuertaNivel1.Estado.SimboloComun ? presente : !presente;
    }

    void SincronizarPuzzle(PuzzlePuertaNivel1 p)
    {
        if (rondaPuzzle != p.LucesEncendidas)
        {
            rondaPuzzle = p.LucesEncendidas;
            revisionPuzzle = -1;
            ultimaPropuestaNuma = -1;
            System.Array.Clear(propuestasBot, 0, propuestasBot.Length);
        }
    }

    int ElegirPropuesta(PuzzlePuertaNivel1 p)
    {
        int propuesta = p.Seleccion(0); // una tarjeta que Numa ya envió, no su pista privada
        if (CandidataPuzzle(p, propuesta)) return propuesta;
        if (!p.ErrorUltimoIntento && CandidataPuzzle(p, ultimaPropuestaNuma))
            return ultimaPropuestaNuma;
        for (int pasada = 0; pasada < 2; pasada++)
        {
            for (int c = 0; c < 7; c++)
                if (CandidataPuzzle(p, c) && !propuestasBot[c]) return c;
            System.Array.Clear(propuestasBot, 0, propuestasBot.Length);
        }
        return -1;
    }

    void ActualizarPuzzle(PrototipoNivel1 juego)
    {
        PuzzlePuertaNivel1 p = juego.PuzzlePuerta;
        SincronizarPuzzle(p);
        yo.ordenBot = Vector2.zero;
        if (!p.EnPrueba || Time.deltaTime <= 0f) return;
        // Conserva una propuesta compatible aunque se reinicie el intercambio.
        // Un fallo de validación descarta esa evidencia; no se consulta la solución.
        if (p.ErrorUltimoIntento) ultimaPropuestaNuma = -1;
        else if (CandidataPuzzle(p, p.Seleccion(0))) ultimaPropuestaNuma = p.Seleccion(0);
        // Al empezar una ronda, el bot deja que Numa lea su puerta e inicie.
        // Después de cada intercambio respeta el turno obligatorio, incluso tras un rechazo.
        if (!p.PuedeEnviar(1) || p.Turno == -1) { revisionPuzzle = -1; return; }
        if (revisionPuzzle != p.RevisionTurno)
        {
            revisionPuzzle = p.RevisionTurno;
            tiempoPuzzle = Random.Range(1f, 1.5f);
        }
        tiempoPuzzle -= Time.deltaTime;
        if (tiempoPuzzle > 0f) return;
        int carta;
        if (p.EnConfirmacion)
        {
            int propia = p.Seleccion(1), ajena = p.Seleccion(0);
            carta = propia == ajena && CandidataPuzzle(p, propia) ? 5 : 6;
        }
        else carta = ElegirPropuesta(p);
        if (carta < 0) return;
        bool eraPropuesta = !p.EnConfirmacion;
        if (juego.Enviar(1, carta))
        {
            if (eraPropuesta) propuestasBot[carta] = true;
            revisionPuzzle = -1;
        }
    }

    int cartaPendiente = -1;
    int cartaAyuda = 6;
    float susto;                       // tiempo que lleva el fantasmita amenazando cerca

    // ruta A*
    List<Paso> ruta;
    int paso;
    bool enSalto;
    bool saltoDespego;
    bool soltarSalto;                  // un cuadro con el salto suelto antes de volver a pulsarlo
    bool recalcular;                   // la ruta se pidió en el aire: se recalcula al pisar suelo
    Vector2 ultimaPos;                 // para notar si reapareció en otro sitio (caída o charco)
    PlataformaMovil plataformaLuz;     // la plataforma que va y viene sobre el charco
    float tSalto, tProgreso;
    int ultimaCelda = -1;

    public string EstadoActual { get { return PrototipoNivel1.I != null && PrototipoNivel1.I.PuzzleBloqueaJuego ? "PuzzlePuerta" : (fsm != null && fsm.CurrentState != null) ? (haciaPuerta ? "YendoAPuerta" : fsm.CurrentState.GetType().Name) : "-"; } }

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
        fsm.AddTransition(sBuscando, Ev.LlegoPuerta, sSiguiendo);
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
        if (e.jugador != 0 || yo == null || !yo.controlBot) return;
        PrototipoNivel1 juego = PrototipoNivel1.I;
        if (juego != null && juego.PuzzleBloqueaJuego)
        {
            return; // ActualizarPuzzle lee las propuestas públicas ya aceptadas y respeta el turno.
        }
        if (!iniciado) { iniciado = true; fsm.SetInitialState(sSiguiendo); }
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
        haciaPuerta = false;
        rondaPuzzle = -1;
        revisionPuzzle = -1;
        ultimaPropuestaNuma = -1;
        tiempoPuzzle = 0f;
        System.Array.Clear(propuestasBot, 0, propuestasBot.Length);
        cartaPendiente = -1;
        ruta = null;
        enSalto = false;
        if (yo != null) yo.ordenBot = Vector2.zero;
        if (iniciado && fsm.CurrentState != null) fsm.SetInitialState(sSiguiendo);
    }

    void Update()
    {
        if (yo == null || !yo.controlBot || Time.deltaTime <= 0f) return;
        PrototipoNivel1 juego = PrototipoNivel1.I;
        if (juego != null && juego.PuzzleBloqueaJuego) { ActualizarPuzzle(juego); return; }
        if (juego != null && juego.completado) { yo.ordenBot = Vector2.zero; return; }
        if (!iniciado) { iniciado = true; fsm.SetInitialState(sSiguiendo); }
        fsm.Tick(Time.deltaTime);
    }

    Vector2 Pies() { return new Vector2(yo.transform.position.x, yo.transform.position.y - yo.altoCapsula * 0.5f); }

    // ¿La plataforma de luz estará encima del sitio donde Lumo baja del salto? Si es así, aterrizaría sobre ella
    // en vez de cruzar el charco. Se mira hacia dónde va y, si está parada, se supone lo peor (que viene hacia aquí).
    bool PlataformaEstorba(float xBajada, float tiempo)
    {
        if (plataformaLuz == null) plataformaLuz = FindFirstObjectByType<PlataformaMovil>();
        if (plataformaLuz == null || !plataformaLuz.gameObject.activeInHierarchy) return false;
        float c = plataformaLuz.transform.position.x;
        float v = plataformaLuz.Velocidad.x;
        float hacia = Mathf.Sign(xBajada - c);
        float avance = Mathf.Abs(v) < 0.01f ? plataformaLuz.velocidad * tiempo
                     : (Mathf.Sign(v) == hacia ? Mathf.Abs(v) : -Mathf.Abs(v)) * tiempo;
        return Mathf.Abs(xBajada - c) - avance < 1.25f;     // medio ancho de la plataforma (0,85) + medio Lumo y margen
    }

    // ¿Hay suelo firme (sin hueco ni charco) en todo el tramo [x0, x1]?
    static bool Seguro(GridPathfinder g, float x0, float x1)
    {
        for (float x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1) + 0.001f; x += g.celda)
        {
            Vector2Int c = g.ACelda(new Vector2(x, 0.1f));
            if (!g.Caminable(c.x, 0)) return false;
        }
        return true;
    }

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
            b.haciaPuerta = false;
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
            if (c == 4 && PrototipoNivel1.I.PuzzleEnPreparacion)
            {
                // Avanza, después de encontrar la puerta: llama a Lumo a su mitad.
                b.haciaPuerta = true;
                b.objetivo = null;
                b.fsm.Fire(Ev.EsValida);
            }
            else if (c >= 0 && c <= 2)
            {
                b.haciaPuerta = false;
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
            b.soltarSalto = true;
            b.ultimaCelda = -1;
            b.tProgreso = Time.time;
            Calcular();
        }

        // A*: ruta desde la celda de Lumo hasta la celda del interruptor.
        void Calcular()
        {
            GridPathfinder g = PrototipoNivel1.I.Rejilla;
            Vector2 p = b.Pies();
            float xMeta = b.haciaPuerta ? PrototipoNivel1.I.MetaPuertaLumo : b.objetivo != null ? b.objetivo.transform.position.x : 0f;
            b.ruta = (g != null && (b.haciaPuerta || b.objetivo != null))
                ? g.Buscar(g.CaminableCercana(g.ACelda(new Vector2(p.x, p.y + 0.1f)), 3), g.ACelda(new Vector2(xMeta, 0.1f)))
                : null;
            b.paso = 1;
            b.recalcular = !b.yo.EnSuelo;
            b.ultimaPos = b.Pies();
        }

        public void Tick(float dt)
        {
            if (b.ruta == null) { b.cartaAyuda = 6; b.fsm.Fire(Ev.SinRuta); return; }
            GridPathfinder g = PrototipoNivel1.I.Rejilla;
            Vector2 pies = b.Pies();
            Personaje yo = b.yo;
            // si reapareció en otro sitio (cayó a un hueco o pisó el charco), la ruta vieja ya no sirve
            bool reaparecio = (pies - b.ultimaPos).sqrMagnitude > 1.5f * 1.5f;
            b.ultimaPos = pies;
            if (reaparecio || (b.recalcular && yo.EnSuelo && !yo.Paralizado))
            {
                b.enSalto = false; b.saltoDespego = false; b.soltarSalto = true;
                yo.ordenBot = Vector2.zero;
                if (yo.EnSuelo) Calcular(); else b.recalcular = true;
                return;
            }
            if (b.recalcular) { yo.ordenBot = Vector2.zero; return; }   // espera a tocar suelo
            Vector2Int celda = g.ACelda(new Vector2(pies.x, pies.y + 0.1f));

            // si pasan 4 s sin avanzar de celda, se vuelve a calcular la ruta
            int id = celda.y * g.ancho + celda.x;
            if (id != b.ultimaCelda) { b.ultimaCelda = id; b.tProgreso = Time.time; }
            else if (Time.time - b.tProgreso > 4f) { Calcular(); b.tProgreso = Time.time; b.enSalto = false; return; }

            // un salto en curso se mantiene pulsado (salto completo) hasta aterrizar
            if (b.enSalto)
            {
                if (!yo.EnSuelo)
                    b.saltoDespego = true;

                bool aterrizo = b.saltoDespego && yo.EnSuelo && Time.time - b.tSalto > 0.2f;
                // si la pulsación no lo despegó (tropiezo, borde), suelta y vuelve a intentarlo:
                // mantener el salto apretado no es pulsarlo, y se quedaba quieto para siempre
                bool noDespego = !b.saltoDespego && (yo.Paralizado || (yo.EnSuelo && Time.time - b.tSalto > 0.3f));
                if (aterrizo || noDespego)
                {
                    b.enSalto = false;
                    b.saltoDespego = false;
                    b.soltarSalto = true;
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
                float xMeta = b.haciaPuerta ? PrototipoNivel1.I.MetaPuertaLumo : b.objetivo.transform.position.x;
                float dx = xMeta - pies.x;
                if (Mathf.Abs(dx) < 0.15f)
                {
                    yo.ordenBot = Vector2.zero;
                    if (!b.haciaPuerta || yo.EnSuelo)
                        b.fsm.Fire(b.haciaPuerta ? Ev.LlegoPuerta : Ev.Llego);
                    return;
                }
                dirX = Mathf.Sign(dx);
            }
            else
            {
                Paso sig = b.ruta[b.paso];
                dirX = Mathf.Sign(sig.x - celda.x);
                if (dirX == 0f) dirX = 1f;
                // En el suelo: salta justo antes del charco, o en el mismo borde de un hueco. El hueco mide 1,7
                // y el salto de Lumo llega a ~1,8, así que despegar antes lo hacía caer.
                if (!b.enSalto && !b.soltarSalto && yo.EnSuelo && !yo.Paralizado && yo.Plataforma == null)
                {
                    int direccion = (int)dirX;

                    // Charco cerca: antes de saltarlo, espera a que la plataforma de luz no esté donde va a caer.
                    // El charco atrapa a Lumo en cuanto su cuerpo lo roza (~0,3 antes de la celda bloqueada), así que
                    // despega a ~0,5-0,6 del borde: con el salto de ~2 de alcance cae bien pasado el otro lado.
                    // La orden se aplica en el siguiente FixedUpdate (un frame después), y a pocos FPS ese frame
                    // son más de 0,1 de avance: se adelanta la orden lo que Lumo recorre en un frame.
                    bool charcoDelante = false;
                    for (int k = 1; k <= 6; k++)
                    {
                        if (!g.Bloqueada(celda.x + direccion * k, celda.y)) continue;
                        float inicio = g.BordeX(celda.x + direccion * (k - 1), direccion);   // donde empieza el charco
                        float falta = (inicio - pies.x) * direccion;
                        float despegue = inicio - direccion * 0.3f;
                        float xBajada = despegue + direccion * 1.4f;
                        float tiempo = Mathf.Max(0f, falta - 0.3f) / Mathf.Max(1f, yo.velMax) + 0.55f;
                        if (falta > 0.6f && falta < 1.4f && b.PlataformaEstorba(xBajada, tiempo)) dirX = 0f;
                        charcoDelante = falta <= 0.6f + Mathf.Abs(yo.Velocidad.x) * Time.deltaTime;
                        break;
                    }

                    float distanciaBorde = (g.BordeX(celda.x, direccion) - pies.x) * direccion;
                    // Solo salta en un borde de verdad: la ruta A* admite saltos más largos que los de Lumo y a veces
                    // "saltaba" el charco desde muy lejos (caía dentro). Mientras haya suelo delante, sigue caminando.
                    bool bordeReal = !g.Caminable(celda.x + direccion, 0);
                    if (dirX != 0f && (charcoDelante || (sig.salto && bordeReal && distanciaBorde <= 0.12f)))
                    {
                        b.enSalto = true;
                        b.saltoDespego = false;
                        b.tSalto = Time.time;
                    }
                }
            }

            // Subido en la plataforma de luz (flota y va y viene sobre el charco), la rejilla del suelo no sirve:
            // camina hasta el borde y salta (o se deja caer) solo si va a aterrizar en suelo firme;
            // si no, espera quieto a que la plataforma lo acerque a un sitio seguro.
            PlataformaMovil pl = yo.Plataforma;
            if (pl != null && pies.y > 0.6f && dirX != 0f && !b.enSalto)
            {
                int d = (int)dirX;
                float borde = pl.transform.position.x + d * 0.85f;
                if ((borde - pies.x) * d <= 0.35f)
                {
                    bool saltoSeguro = Seguro(g, borde + d * 1.4f, borde + d * 2.8f);
                    bool caidaSegura = Seguro(g, borde + d * 0.1f, borde + d * 0.7f);
                    if (saltoSeguro && !b.soltarSalto && !yo.Paralizado)
                    {
                        b.enSalto = true;
                        b.saltoDespego = false;
                        b.tSalto = Time.time;
                    }
                    else if (!saltoSeguro && !caidaSegura) dirX = 0f;
                }
            }

            yo.ordenBot = new Vector2(dirX, b.enSalto ? 1f : 0f);
            b.soltarSalto = false;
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
