using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ElReverso.Red;
using UnityEngine.Pool;
using ElReverso.Core;
using ElReverso.Gameplay;
using ElReverso.AI;

// ALFA de "El Reverso de la Mancha" (Unity 6, 2D).
//
// Cómo usarlo: crea un GameObject vacío en la escena, añádele este script y pulsa Play.
// Todo (cámaras, mundos, personajes, interfaz) se construye por código con las piezas de Resources/Arte.
//
// Flujo: Intro (4 viñetas) -> Sala de espera -> Nivel 1 JUGABLE -> torbellino
//        -> Nivel 2 (escenario, sin color y con color) -> torbellino -> Nivel 3 (idem) -> Final.
//
// DOS MUNDOS SEPARADOS: el Anverso (Numa) y el Reverso (Lumo) son escenarios distintos, 100 unidades
// uno del otro. Cada jugador ve solo el suyo (pantalla dividida = las dos computadoras; I / O = lo que
// vería cada computadora). Se comunican únicamente con las 7 tarjetas, elegidas con el anillo.
public partial class PrototipoNivel1 : MonoBehaviour
{
    public static PrototipoNivel1 I;

    enum Fase { Intro, Sala, Nivel1, Diario, Trans, Final, Narrativa }

    // ---- medidas del Nivel 1: salen de las ilustraciones (1 px de la imagen = PX2U unidades)
    const float PX2U = 0.01695f;
    const float SueloPx = 475f;
    static float X(float px) { return (px - 688f) * PX2U; }
    static float Y(float py) { return (SueloPx - py) * PX2U; }

    const float OFS = 100f;            // el Reverso está 100 unidades a la derecha del Anverso
    const float MitadNivel = 11.2f;
    const float MitadAlto = 4.5f;
    const float CamY = 1.5f;
    const float Enfriamiento = 2f;     // entre tarjetas (GDD)
    const float Caducidad = 4f;       // caducidad de la tarjeta recibida (GDD)
    // cola circular de 3 tarjetas (GDD); con el sello de la espiral (Nivel 2) guarda 5
    int MaxCola { get { return sellos[3] ? 5 : 3; } }

    // Islas (coordenadas locales de X; son las mismas en los dos mundos)
    static readonly float IzqA = X(95f), IzqB = X(470f);
    static readonly float MedA = X(570f), MedB = X(885f);
    static readonly float DerA = X(970f), DerB = X(1290f);
    static readonly float SwEstrella = X(415f), SwEspiral = X(835f), SwCirculo = X(1010f);
    static readonly float XNube = X(1060f);
    // El nivel sigue a la derecha con la misma ilustración en espejo (empalma sin costura en el borde).
    // Un punto q de la ilustración aparece reflejado en 2696 - q: la isla de la derecha se repite como cuarta isla.
    static readonly float Der2A = X(1406f), Der2B = X(1726f);
    static readonly float XPuertaDibujada = X(1222f);     // "la puerta que no existe": solo es un dibujo
    static readonly float XPuerta = X(1474f);             // la puerta de verdad, en la cuarta isla
    static readonly float LimiteDer = X(1790f);           // hasta dónde llega la cámara por la derecha
    static readonly float AnchoFondo = 1322f * PX2U;
    static readonly float FondoX = X(687f), FondoY = Y(384f);

    public bool modoSolo;
    public int jugadorSolo;                      // en modo individual: 0 la persona juega con Numa, 1 con Lumo
    public bool completado;
    public static bool reducirPeligros;          // tecla 0: sin charcos ni fantasmitas

    // Charco de tinta del Reverso (zona de peligro) y su dibujo
    const float CharcoA = 0.1f, CharcoB = 0.9f, CharcoCentro = 0.5f;

    public GridPathfinder Rejilla { get; private set; }     // cuadrícula A* del Reverso (la usa el compañero)
    public ShadowGhost Fantasma { get; private set; }
    ObjectPool<ShadowGhost> poolFantasmas;
    PoolService pools;
    readonly bool[] recogido = new bool[2];                 // sellos del Nivel 1 recogidos (Hoja, Estrella)
    string toast = "";
    float toastHasta;
    bool verEventos;

    static readonly string[] NombresCarta = { "círculo", "estrella", "espiral", "espera", "avanza", "listo", "no entiendo" };

    struct Msg { public int carta; public float t; }

    // flujo
    Fase fase = Fase.Intro;
    float tFase;
    int finalPag, destinoTrans;
    // Final: 0 jardín · 1 "Eran la misma mancha" · 2 diario completo · 3 remolino que se vuelve negro · 4 "Fin"
    static readonly float[] DuracionFinal = { 6f, 5.5f, 5f, 4f, 3.2f };
    bool reducirMov, altoContraste, verDiario;

    // Sala de espera como tutorial guiado: 0 bienvenida · 1 "pulsa H" (no deja seguir sin pulsarla)
    // · 2 páginas de "cómo se juega" · 3 ajustes mágicos y comenzar.
    int pasoSala, paginaAyuda;
    float tPaso, tRecordar = -10f;
    bool tutorialVisto;
    readonly bool[] sellos = new bool[6];     // Diario de Recuerdos: 2 sellos por nivel
    int diarioNivel, diarioDestino;
    float tNivel;

    // nivel 1
    Transform raiz;
    Camera camA, camR;
    Personaje numa, lumo;
    CompaneroBot bot;                  // mueve a Lumo cuando se juega solo con Numa
    BotNuma botNuma;                   // mueve a Numa cuando se juega solo con Lumo
    readonly List<Puente> puentes = new List<Puente>();
    public IList<Puente> Puentes { get { return puentes; } }
    public float XPuertaNuma { get { return XPuerta; } }
    public Sello SelloNuma { get { return sellosNivel1[0]; } }       // la Hoja, en el Anverso
    // Retrato de las ventanas: el dibujo nuevo (Personajes/...) si existe; si no, la pose de siempre.
    public Sello SelloLumo { get { return sellosNivel1[1]; } }       // la Estrella, en el Reverso
    public float XBajoEstrella { get { return OFS + CharcoB + 0.4f; } }   // suelo firme junto al charco, bajo la Estrella
    public void DestelloEn(Vector3 pos, bool reverso) { Destello(pos, reverso ? "lumo_destellos" : "destellos", 2f); }
    PuzzlePuertaNivel1 puzzlePuerta;
    public PuzzlePuertaNivel1 PuzzlePuerta { get { return puzzlePuerta; } }
    public bool PuzzleEnPreparacion { get { return puzzlePuerta != null && puzzlePuerta.EstadoActual == PuzzlePuertaNivel1.Estado.Preparando; } }
    public bool PuzzleBloqueaJuego { get { return puzzlePuerta != null && puzzlePuerta.BloqueaJuego && !completado; } }
    // La puerta de Lumo está en su cuarta isla, frente a la de Numa (pasada la niebla).
    public float MetaPuertaLumo { get { return OFS + XPuerta; } }
    public bool PuenteCirculoHecho { get { return puentes.Count > 2 && puentes[2].Construido; } }
    bool puertaDibujadaVista;
    float tPuertaDibujada = -10f;
    SpriteRenderer siluetaCirculo, haloSilueta;          // pista en la puerta pintada: qué símbolo repara el puente
    static Sprite anilloTinta;
    class Vapor { public SpriteRenderer sr; public Vector3 vel; public float t, vida, tam; }
    readonly List<Vapor> vapores = new List<Vapor>();
    float proxVapor;
    float cambioPuzzleDesde;
    // animación del acertijo: se anota cuándo cambia cada cosa para animarla
    PuzzlePuertaNivel1.Estado puzzleEstadoVisto;
    float tPuzzleInicio = -10f, tPuzzlePrueba = -10f, tPuzzleLuz = -10f, tPuzzleError = -10f;
    int puzzleLucesVistas;
    bool puzzleErrorVisto;
    readonly int[] puzzleSelVista = { -1, -1 };
    readonly float[] tPuzzleSel = { -10f, -10f };
    readonly bool[] puzzleConfVisto = new bool[2];
    readonly float[] limitePanelPuzzle = new float[2];     // borde inferior del panel: el anillo se abre debajo
    readonly float[] tRecogido = { -10f, -10f };           // cuándo se encontró cada sello del Nivel 1
    GUIStyle estPuzzle;
    readonly Sello[] sellosNivel1 = new Sello[2];
    SpriteRenderer puertaRMarco, puertaRInterior, puertaRArco, puertaRArcoInterior;
    readonly SpriteRenderer[,] lucesPuerta = new SpriteRenderer[2, 2];
    readonly SpriteRenderer[,] simbolosPuerta = new SpriteRenderer[2, 3];

    SpriteRenderer fondoAColor, fondoAColor2, fondoRSr, fondoRSr2, nubeSr, nubeSr2;
    Vector3 nubePos;
    BoxCollider2D barreraNube;
    int maskA = -1, maskR = -1;
    readonly List<Interruptor> interruptores = new List<Interruptor>();

    float colorT, tCompletado;
    bool reiniciando;
    int vista;                         // 0 dividida, 1 solo Anverso, 2 solo Reverso

    readonly bool[] anillo = new bool[2];
    readonly bool[] anilloRequiereSoltar = new bool[2];
    readonly float[] abreAnillo = new float[2];   // 0 = guardado en su sitio, 1 = abierto en el centro de la pantalla
    bool confirmarMenu;                           // Esc en un nivel: menú de pausa
    int menuSel, clicMenu = -1;
    float tMenu;
    Vector2 ratonMenu;
    // Tab: ventana mágica "Elige tu personaje" para el modo individual (pausa el juego mientras está abierta)
    bool eligiendo;
    int eleccion, clicEleccion = -1;              // 0 Numa, 1 Lumo · clic: 0/1 tarjeta, 2 jugar en pareja
    float tEleccion, tGiroEleccion = -10f;
    readonly float[] brilloEleccion = new float[2];
    GUIStyle estEleTit, estEleSub, estEleNombre, estEleTxt;
    Vector2 ratonEleccion;                        // al mover el ratón sobre una tarjeta, se elige

    // Tutorial guiado dentro del nivel (solo para quien juega con ese personaje): cada paso pide una tecla
    // y espera a que se pulse. Al terminarlo se guarda y la pantalla queda limpia, sin la lista de teclas.
    static readonly string[][] TutId = {
        new[] { "mover", "anillo", "girar", "enviar", "diario" },
        new[] { "mover", "saltar", "anillo", "girar", "enviar", "diario" } };
    // la tecla de cada paso del tutorial (las que la persona eligió)
    static string TeclaTut(int j, int paso)
    {
        string[] numa = { "[A|D]", "[Q]", "[A|D]", "[Q]", "[G]" }, lumo = { "[←|→]", "[↑]", "[L]", "[←|→]", "[L]", "[K]" };
        return Entrada.ConTeclas((j == 0 ? numa : lumo)[paso]);
    }
    static readonly string[][] TutPalabra = {
        new[] { "caminar", "mantén", "gira", "suelta", "diario" },
        new[] { "caminar", "saltar", "mantén", "gira", "suelta", "diario" } };
    readonly int[] pasoTut = new int[2];
    readonly Vector2[] posPista = new Vector2[2];          // dónde flota la pista (para la lluvia de destellos al acertar)
    static Texture2D mascaraNube;
    Material matNube;
    RenderTexture rtNube;
    readonly float[] tPasoTut = { -10f, -10f }, tFinTut = { -10f, -10f };
    bool confirmarSalir;                          // Esc o botón en la sala: "¿salir del juego?"
    int clicSalir;
    int salirSel = 1;                             // 0 cerrar el cuaderno, 1 quedarme
    float tSalirAbre, tCerrando = -1f;                                // clic en los botones de salir: 1 abrir / sí, 2 no
    // Respuesta visible al enviar: la tarjeta salta, brilla y sale volando; si hay que esperar, se avisa.
    readonly float[] tEnvio = { -10f, -10f }, tFallo = { -10f, -10f }, tGiro = { -10f, -10f };
    readonly int[] ultimaEnviada = new int[2];
    readonly int[] sel = new int[2];
    readonly float[] enfriaHasta = { -10f, -10f };
    readonly List<Msg>[] cola = { new List<Msg>(), new List<Msg>() };

    GUIStyle estTitulo, estTexto, estGrande, estCentro, estPag, estPagTit, estMarco;
    GUIStyle estTituloSala, estTextoSala, estTextoSalaCentro, estDepuracion;
    float tHumoSala = -10f;                                  // la sala aparece entre nubes de humo al terminar la historia
    readonly IntroHistoria historia = new IntroHistoria();   // intro animada (narración en las cintas)

    void OnEnable()
    {
        EventManager.Subscribe<DoorReached>(AlLlegarALaPuerta);
        EventManager.Subscribe<StickerCollected>(AlRecogerSello);
        EventManager.Subscribe<ObjectSabotaged>(AlSabotear);
        EventManager.Subscribe<GhostRepelled>(AlAhuyentar);
        EventManager.Subscribe<PlayerRespawned>(AlReaparecer);
        EventManager.Subscribe<GameLoaded>(AlCargar);
    }

    void OnDisable()
    {
        EventManager.Unsubscribe<DoorReached>(AlLlegarALaPuerta);
        EventManager.Unsubscribe<StickerCollected>(AlRecogerSello);
        EventManager.Unsubscribe<ObjectSabotaged>(AlSabotear);
        EventManager.Unsubscribe<GhostRepelled>(AlAhuyentar);
        EventManager.Unsubscribe<PlayerRespawned>(AlReaparecer);
        EventManager.Unsubscribe<GameLoaded>(AlCargar);
    }

    void Start()
    {
        I = this;
        Physics2D.gravity = new Vector2(0f, -9.81f);
        Registro.IniciarArchivo();
        SaveSystem.Iniciar();                  // carga save.json (o save.bak) y publica GameLoaded
        CrearCamaras();
        AudioManager.Asegurar();               // música y efectos (Resources/Audio)
        CambiarFase(Fase.Intro);
    }

    void OnApplicationQuit() { SaveSystem.Guardar(); }

    void OnDestroy()
    {
        SaveSystem.Detener();
        EventManager.Clear();
    }

    // ---- reacciones a eventos del juego
    void AlCargar(GameLoaded e)
    {
        SaveData d = SaveSystem.Datos;
        reducirMov = d.reducirMovimiento;
        altoContraste = d.altoContraste;
        reducirPeligros = d.reducirPeligros;
        for (int i = 0; i < sellos.Length && i < d.sellos.Length; i++) sellos[i] = d.sellos[i];
        hayPartida = e.habiaPartida;
    }

    bool hayPartida;

    void AlLlegarALaPuerta(DoorReached e)
    {
        if (fase != Fase.Nivel1 || completado || puzzlePuerta == null || e.jugador != 0) return;
        puzzlePuerta.Preparar();
    }

    bool NumaEnPuerta()
    {
        return numa != null && numa.EnSuelo && !numa.Paralizado && Mathf.Abs(numa.transform.position.x - XPuerta) <= 0.9f;
    }

    bool LumoEnPuerta()
    {
        return lumo != null && lumo.EnSuelo && !lumo.Paralizado && Mathf.Abs(lumo.transform.position.x - MetaPuertaLumo) <= 0.40f;
    }

    void ActualizarPuzzlePuerta()
    {
        if (puzzlePuerta == null || completado) return;
        if (PuzzleEnPreparacion && NumaEnPuerta() && LumoEnPuerta())
        {
            if (lumo.anclado) lumo.Accion();
            if (bot != null) bot.Reiniciar();
            if (botNuma != null) botNuma.Reiniciar();
            numa.Teletransportar(numa.transform.position);
            lumo.Teletransportar(lumo.transform.position);
            numa.bloqueado = lumo.bloqueado = true;
            for (int j = 0; j < 2; j++)
            {
                anillo[j] = false; anilloRequiereSoltar[j] = Entrada.AnilloMantiene(j); abreAnillo[j] = 0f; cola[j].Clear();
                if (sellosNivel1[j] != null) sellosNivel1[j].SuspenderCambios = true;
                tEnvio[j] = tFallo[j] = -10f;
            }
            if (Fantasma != null) Fantasma.gameObject.SetActive(false);
            puzzlePuerta.Iniciar();
            tPuzzleInicio = Time.time;
        }
        if (puzzlePuerta.EstadoActual == PuzzlePuertaNivel1.Estado.EntrePruebas && Time.time - cambioPuzzleDesde >= (reducirMov ? 0.6f : 1.5f))
        {
            puzzlePuerta.SiguientePrueba();
            for (int j = 0; j < 2; j++) { cola[j].Clear(); anillo[j] = false; anilloRequiereSoltar[j] = Entrada.AnilloMantiene(j); abreAnillo[j] = 0f; }
        }
        SeguirAnimacionPuzzle();
        if (puzzlePuerta.EstadoActual == PuzzlePuertaNivel1.Estado.Resuelto && Time.time - cambioPuzzleDesde >= (reducirMov ? 0.7f : 1.8f))
        {
            numa.bloqueado = lumo.bloqueado = false;
            Completar();
        }
    }

    // Anota cuándo cambia cada parte del acertijo (prueba, luces, propuestas, error) para animarla.
    void SeguirAnimacionPuzzle()
    {
        PuzzlePuertaNivel1 pz = puzzlePuerta;
        float t = Time.time;
        if (pz.EstadoActual != puzzleEstadoVisto)
        {
            puzzleEstadoVisto = pz.EstadoActual;
            if (pz.EnPrueba) tPuzzlePrueba = t;
        }
        if (pz.LucesEncendidas != puzzleLucesVistas)
        {
            if (pz.LucesEncendidas > puzzleLucesVistas) tPuzzleLuz = t;
            puzzleLucesVistas = pz.LucesEncendidas;
        }
        if (pz.ErrorUltimoIntento != puzzleErrorVisto)
        {
            puzzleErrorVisto = pz.ErrorUltimoIntento;
            if (puzzleErrorVisto) tPuzzleError = t;
        }
        for (int j = 0; j < 2; j++)
        {
            int sl = pz.Seleccion(j);
            if (sl != puzzleSelVista[j]) { puzzleSelVista[j] = sl; tPuzzleSel[j] = t; }
            bool cf = pz.Confirmado(j);
            if (cf != puzzleConfVisto[j]) { puzzleConfVisto[j] = cf; if (cf) tPuzzleSel[j] = t; }
        }
    }

    void AlRecogerSello(StickerCollected e)
    {
        if (nivelActual == 1) { if (e.id >= 0 && e.id < 2) { recogido[e.id] = true; tRecogido[e.id] = Time.time; } }
        else if (e.id >= 0 && e.id < sellosExtra.Length) { sellosExtra[e.id] = true; tRecogido[e.id % 2] = Time.time; }
        AudioManager.Efecto("recogerSello");
        Aviso("¡Sello encontrado: " + Diario.Nombres[Mathf.Clamp(e.id, 0, 5)] + "! Se pegará en el diario al terminar el nivel.");
    }

    // Anillo de tinta (el símbolo del círculo) con el trazo un poco irregular, como dibujado a mano.
    static Sprite AnilloTinta
    {
        get
        {
            if (anilloTinta != null) return anilloTinta;
            const int n = 128;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float grosor = 0.09f + 0.025f * Mathf.Sin(ang * 3f + 0.7f);          // trazo de pincel
                    float centro = 0.74f + 0.015f * Mathf.Sin(ang * 5f);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - centro) / grosor);
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a * 1.6f));
                }
            t.SetPixels(px);
            t.Apply();
            anilloTinta = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return anilloTinta;
        }
    }

    // La silueta empieza tenue (tinta); al tocar la puerta se vuelve rosa como el interruptor del círculo de Lumo
    // y late hasta que el puente se reconstruye.
    void ActualizarSilueta()
    {
        if (siluetaCirculo == null) return;
        float t = Time.time;
        bool pista = puertaDibujadaVista && !PuenteCirculoHecho;
        float pop = puertaDibujadaVista ? Mathf.Clamp01((t - tPuertaDibujada) / 0.6f) : 0f;
        float late = pista && !reducirMov ? 1f + 0.08f * Mathf.Sin(t * 4f) : 1f;
        float k = 0.75f / Mathf.Max(0.01f, AnilloTinta.bounds.size.y) * late * (1f + 0.35f * Mathf.Sin(pop * Mathf.PI));
        siluetaCirculo.transform.localScale = new Vector3(k, k, 1f);
        Color tinta = new Color(Arte.Carbon.r, Arte.Carbon.g, Arte.Carbon.b, 0.45f);
        Color rosa = new Color(Arte.Rosa.r * 0.85f, Arte.Rosa.g * 0.6f, Arte.Rosa.b * 0.75f, 0.95f);
        siluetaCirculo.color = Color.Lerp(tinta, rosa, PuenteCirculoHecho ? 0.5f : pop);
        Color h = haloSilueta.color;
        h.a = pista ? (0.35f + 0.2f * Mathf.Sin(t * 4f)) * pop : Mathf.MoveTowards(h.a, 0f, Time.deltaTime);
        haloSilueta.color = h;
    }

    // Numa toca la puerta pintada: no se abre, es solo un dibujo.
    public void AlTocarPuertaDibujada()
    {
        if (fase != Fase.Nivel1 || completado || puertaDibujadaVista || numa == null) return;
        puertaDibujadaVista = true;
        tPuertaDibujada = Time.time;
        numa.MostrarDuda(1.5f);
        Destello(new Vector2(XPuertaDibujada, 1.4f), "destellos", 2.2f);
        Aviso("¡Es solo un dibujo! Tiene la silueta de un círculo: pídeselo a Lumo para reparar el puente.");
    }

    // Bocanada de vapor mágico: sube, crece y se desvanece. Se reutilizan las que ya terminaron.
    void Soplar(Vector3 pos, bool reverso, float fuerza)
    {
        Vapor v = null;
        foreach (Vapor x in vapores) if (x.sr != null && !x.sr.gameObject.activeSelf) { v = x; break; }
        if (v == null)
        {
            v = new Vapor();
            GameObject g = new GameObject("Vapor");
            g.transform.SetParent(raiz);
            v.sr = g.AddComponent<SpriteRenderer>();
            v.sr.sprite = Arte.Brillo;
            v.sr.sortingOrder = 7;
            vapores.Add(v);
        }
        int capa = LayerMask.NameToLayer(reverso ? "Reverso" : "Anverso");
        if (capa >= 0) v.sr.gameObject.layer = capa;
        v.sr.gameObject.SetActive(true);
        v.sr.transform.position = pos;
        v.vel = new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.7f, 1.3f) * fuerza, 0f);
        v.t = 0f;
        v.vida = Random.Range(1.2f, 2f);
        v.tam = Random.Range(0.5f, 0.9f);
        v.sr.color = reverso ? new Color(0.95f, 0.75f, 0.9f, 0f) : new Color(1f, 1f, 1f, 0f);
    }

    // Mientras Lumo reconstruye el puente sale vapor del hueco (Anverso) y del interruptor del círculo (Reverso).
    void ActualizarVapor()
    {
        Puente p = puentes.Count > 2 ? puentes[2] : null;
        if (p != null && p.Construyendo && Time.time >= proxVapor)
        {
            proxVapor = Time.time + 0.08f;
            Soplar(new Vector3(Random.Range(p.xIzq + 0.2f, p.xDer - 0.2f), Random.Range(-0.8f, -0.2f), 0f), false, 1f);
            if (Random.value < 0.5f) Soplar(new Vector3(OFS + SwCirculo + Random.Range(-0.5f, 0.5f), 0.2f, 0f), true, 0.8f);
        }
        float dt = Time.deltaTime;
        foreach (Vapor v in vapores)
        {
            if (v.sr == null || !v.sr.gameObject.activeSelf) continue;
            v.t += dt;
            float k = v.t / v.vida;
            if (k >= 1f) { v.sr.gameObject.SetActive(false); continue; }
            v.sr.transform.position += v.vel * dt;
            float tam = v.tam * (0.6f + 1.4f * k);
            v.sr.transform.localScale = new Vector3(tam, tam, 1f);
            Color c = v.sr.color;
            c.a = Mathf.Sin(k * Mathf.PI) * 0.55f;
            v.sr.color = c;
        }
    }

    // Lumo terminó de reconstruir el puente del círculo.
    public void AlConstruirPuente()
    {
        for (int i = 0; i < 16; i++)
        {
            Puente p = puentes[2];
            Soplar(new Vector3(Random.Range(p.xIzq, p.xDer), Random.Range(-0.4f, 0.3f), 0f), false, 1.6f);
            if (i % 2 == 0) Soplar(new Vector3(OFS + XNube + Random.Range(-1f, 1f), Random.Range(0.2f, 2f), 0f), true, 1.2f);
        }
        AudioManager.Efecto("recogerSello");
        Destello(new Vector2((DerB + Der2A) * 0.5f, 0.6f), "destellos", 3f);
        Destello(new Vector2(OFS + XNube, 1.2f), "lumo_destellos", 3f);
        Aviso("¡La magia del cuaderno reconstruyó el puente! La niebla del Reverso se abre.");
    }

    void AlSabotear(ObjectSabotaged e) { Aviso("El fantasmita apagó el interruptor. Hay que volver a activarlo."); }
    void AlAhuyentar(GhostRepelled e) { Aviso("¡Fantasmita ahuyentado! Suelta el pigmento y se retira."); }

    void AlReaparecer(PlayerRespawned e) { if (e.causa == 1) AudioManager.Efecto("aplastar"); Aviso(e.causa == 1 ? "Un charco de tinta: vuelves al último punto seguro (sin castigo)." : "Vuelves al último punto seguro."); }

    void Aviso(string texto) { toast = texto; toastHasta = Time.time + 3.5f; }

    void CambiarFase(Fase f)
    {
        fase = f;
        tFase = Time.time;
        if (f == Fase.Sala) IrPaso(0);
        // música: la del cuento en la intro, la sala y el final; la del juego en los niveles
        AudioManager.Musica(f == Fase.Intro || f == Fase.Sala || f == Fase.Final ? "historia" : "juego");
    }

    void IrPaso(int p)
    {
        pasoSala = p;
        tPaso = Time.time;
    }

    void CrearCamaras()
    {
        camA = Camera.main;
        if (camA == null)
        {
            GameObject g = new GameObject("CamaraAnverso");
            camA = g.AddComponent<Camera>();
            g.tag = "MainCamera";
        }
        camA.orthographic = true;
        camA.orthographicSize = MitadAlto;
        camA.clearFlags = CameraClearFlags.SolidColor;
        camA.backgroundColor = Arte.Crema;
        camA.transform.position = new Vector3(0f, CamY, -10f);

        GameObject r = new GameObject("CamaraReverso");
        camR = r.AddComponent<Camera>();
        camR.orthographic = true;
        camR.orthographicSize = MitadAlto;
        camR.clearFlags = CameraClearFlags.SolidColor;
        camR.backgroundColor = Arte.Indigo;
        camR.transform.position = new Vector3(OFS, CamY, -10f);
        camR.enabled = false;
    }

    // ================================================================== NIVEL 1: construcción
    void EmpezarNivel1()
    {
        SalirDeSalaRed();
        // Cada aventura empieza en el Nivel 1 con el cuaderno vacío: el diario solo muestra
        // los sellos que se encuentran en esta partida.
        System.Array.Clear(sellos, 0, sellos.Length);
        for (int i = 0; i < SaveSystem.Datos.sellos.Length; i++) SaveSystem.Datos.sellos[i] = false;
        SaveSystem.Guardar();
        ReiniciarTutorial();                 // el tutorial guiado sale en cada aventura, en cualquier modo
        nivelActual = 1;
        Construir();
        CambiarFase(Fase.Nivel1);
        // el modo se eligió en la sala: 1 jugador con su personaje, o 2 jugadores (por ahora, pantalla partida)
        if (SalaRed.Modo == ModoSala.Solo) CambiarModo(true, SalaRed.MiPersonaje);
        else CambiarModo(false, 0);
    }

    void LimpiarNivel()
    {
        LimpiarExtra();
        if (poolFantasmas != null) { poolFantasmas.Clear(); poolFantasmas = null; }
        Fantasma = null;
        pools = null;
        Rejilla = null;
        puzzlePuerta = null;
        System.Array.Clear(sellosNivel1, 0, sellosNivel1.Length);
        if (raiz != null)
        {
            // Destroy se ejecuta al final del cuadro; desactivar evita que el bot antiguo
            // procese tarjetas o consulte la rejilla después de limpiar el nivel.
            raiz.gameObject.SetActive(false);
            Destroy(raiz.gameObject);
        }
        raiz = null;
        Time.timeScale = 1f;
        verDiario = false;
        numa = null;
        lumo = null;
        bot = null;
        botNuma = null;
        puentes.Clear();
    }

    void Construir()
    {
        raiz = new GameObject("Nivel1").transform;
        puzzlePuerta = new PuzzlePuertaNivel1();
        cambioPuzzleDesde = 0f;
        puzzleEstadoVisto = puzzlePuerta.EstadoActual;
        puzzleLucesVistas = 0; puzzleErrorVisto = false;
        tPuzzleInicio = tPuzzlePrueba = tPuzzleLuz = tPuzzleError = -10f;
        for (int k = 0; k < 2; k++) { puzzleSelVista[k] = -1; tPuzzleSel[k] = -10f; puzzleConfVisto[k] = false; tRecogido[k] = -10f; }
        GameObject gp = new GameObject("Pools");               // pools de efectos: se llenan al cargar el nivel
        gp.transform.SetParent(raiz);
        pools = gp.AddComponent<PoolService>();
        System.Array.Clear(recogido, 0, recogido.Length);
        interruptores.Clear();
        puentes.Clear();
        puertaDibujadaVista = false;
        vapores.Clear();
        completado = false;
        colorT = 0f;
        tNivel = Time.time;
        verDiario = false;
        Time.timeScale = 1f;
        modoSolo = false;
        vista = 0;
        for (int j = 0; j < 2; j++) { anillo[j] = false; anilloRequiereSoltar[j] = false; abreAnillo[j] = 0f; sel[j] = 0; cola[j].Clear(); enfriaHasta[j] = -10f; tEnvio[j] = tFallo[j] = tGiro[j] = -10f; }
        camA.transform.position = new Vector3(0f, CamY, -10f);
        camR.transform.position = new Vector3(OFS, CamY, -10f);
        if (nivelActual > 1) { ConstruirNivelExtra(nivelActual); return; }

        ConstruirAnverso();
        ConstruirReverso();
        CrearPersonajes();
        CrearPuentes();
        CrearEntorno();
        CrearRejilla();
        CrearFantasmas();
        CrearIndicadoresPuertas();
        AsignarCapas();
    }

    void ConstruirAnverso()
    {
        // Fondo: ilustración sin color + la misma con color encima (aparece al resolver el nivel)
        Sprite sg = Arte.Fondo("n1_a_gris", AnchoFondo);
        Sprite sc = Arte.Fondo("n1_a_color", AnchoFondo);
        if (sg != null)
        {
            Pieza(sg, "FondoAnverso", new Vector2(FondoX, FondoY), 0f, Color.white, -20);
            fondoAColor = Pieza(sc, "FondoAnversoColor", new Vector2(FondoX, FondoY), 0f, new Color(1f, 1f, 1f, 0f), -19);
            Pieza(sg, "FondoAnversoEspejo", new Vector2(FondoX + AnchoFondo, FondoY), 0f, Color.white, -20).flipX = true;
            fondoAColor2 = Pieza(sc, "FondoAnversoColorEspejo", new Vector2(FondoX + AnchoFondo, FondoY), 0f, new Color(1f, 1f, 1f, 0f), -19);
            fondoAColor2.flipX = true;
        }
        else Caja("FondoAnverso", new Vector2(0f, 1.5f), new Vector2(24f, 12f), Arte.GrisNube, -20);

        Piso("IslaIzq", IzqA, IzqB, 0f);
        Piso("IslaMedio", MedA, MedB, 0f);
        Piso("IslaDer", DerA, DerB, 0f);
        Piso("IslaFinal", Der2A, Der2B, 0f);

        // "La puerta que no existe": está pintada en la tercera isla, pero solo es un dibujo
        GameObject pd = new GameObject("PuertaDibujada");
        pd.transform.SetParent(raiz);
        pd.transform.position = new Vector3(XPuertaDibujada, 1.6f, 0f);
        BoxCollider2D bd = pd.AddComponent<BoxCollider2D>();
        bd.size = new Vector2(1.2f, 3.2f);
        bd.isTrigger = true;
        pd.AddComponent<PuertaDibujada>();
        // en la puerta pintada se dibuja la silueta de un círculo: es la pista del símbolo que repara el puente
        Vector2 ps = new Vector2(XPuertaDibujada, 1.85f);
        haloSilueta = Pieza(Arte.Brillo, "HaloSiluetaCirculo", ps, 1.6f, new Color(Arte.Rosa.r, Arte.Rosa.g, Arte.Rosa.b, 0f), 1);
        siluetaCirculo = Pieza(AnilloTinta, "SiluetaCirculo", ps, 0.75f, new Color(Arte.Carbon.r, Arte.Carbon.g, Arte.Carbon.b, 0.45f), 2);

        // Puerta de verdad (la de la ilustración en espejo, en la cuarta isla): solo se pone el disparador
        GameObject pg = new GameObject("PuertaTrigger");
        pg.transform.SetParent(raiz);
        pg.transform.position = new Vector3(XPuerta, 1.6f, 0f);
        BoxCollider2D bc = pg.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(1.2f, 3.2f);
        bc.isTrigger = true;
        pg.AddComponent<Puerta>();

        // (sin nubes gigantes translúcidas en el escenario de juego)
        CapasParalaje(0f, camA, false);
        CrearSello(0, new Vector2(-9.3f, 0.75f));          // Hoja: detrás del punto de partida de Numa
        Bordes(0f);
    }

    void ConstruirReverso()
    {
        Sprite sb = Arte.Fondo("n1_r_base", AnchoFondo);
        if (sb != null)
        {
            fondoRSr = Pieza(sb, "FondoReverso", new Vector2(OFS + FondoX, FondoY), 0f, Color.white, -20);
            fondoRSr2 = Pieza(sb, "FondoReversoEspejo", new Vector2(OFS + FondoX + AnchoFondo, FondoY), 0f, Color.white, -20);
            fondoRSr2.flipX = true;
        }
        else Caja("FondoReverso", new Vector2(OFS, 1.5f), new Vector2(24f, 12f), Arte.Indigo, -20);

        Piso("IslaIzq", IzqA, IzqB, OFS);
        Piso("IslaMedio", MedA, MedB, OFS);
        Piso("IslaDer", DerA, Der2B, OFS);              // la tercera y la cuarta isla quedan unidas por raíces

        // Interruptores (su dibujo ya está en el fondo): ★ turquesa, ◎ ámbar y ○ rosa (reconstruye el puente roto)
        CrearInterruptor(1, new Vector2(OFS + SwEstrella, 0f), Arte.Menta);
        CrearInterruptor(2, new Vector2(OFS + SwEspiral, 0f), Arte.Ocre);
        CrearInterruptor(0, new Vector2(OFS + SwCirculo, 0f), Arte.Rosa);

        // Nube densa que tapa la última zona (sprite aparte para poder disiparla)
        Sprite sn = Arte.Spr("nube_r_suave", 0.5f, 59f);     // bordes desvanecidos: sin rayas al moverla o reflejarla
        if (sn != null)
        {
            nubePos = new Vector3(OFS + X(1186f), Y(355f), 0f);
            nubeSr = Pieza(sn, "Nube", new Vector2(nubePos.x, nubePos.y), 0f, Color.white, 8);
            // en la continuación en espejo hay otro círculo pintado que no es un interruptor: la niebla lo cubre
            nubeSr2 = Pieza(sn, "NubeFinal", new Vector2(OFS + X(1690f), nubePos.y), 0f, Color.white, 8);
            nubeSr2.flipX = true;
        }
        GameObject bar = new GameObject("BarreraNube");
        bar.transform.SetParent(raiz);
        bar.transform.position = new Vector3(OFS + XNube, 0f, 0f);
        barreraNube = bar.AddComponent<BoxCollider2D>();
        barreraNube.size = new Vector2(0.6f, 14f);

        // (sin nubes gigantes translúcidas en el escenario de juego)
        CapasParalaje(OFS, camR, true);
        // Una pequeña puerta de pigmento visible antes de la nube, sin collider adicional.
        Vector2 basePuerta = new Vector2(MetaPuertaLumo, 0.45f);
        puertaRArco = Pieza(Arte.Circulo, "PuertaReversoArco", basePuerta + new Vector2(0f, 1.85f), 1.25f, Arte.Ocre, 1);
        puertaRMarco = Pieza(Arte.Cuadrado, "PuertaReversoMarco", basePuerta + new Vector2(0f, 0.94f), 1.88f, Arte.Ocre, 1);
        puertaRMarco.transform.localScale = new Vector3(puertaRMarco.transform.localScale.x * 1.25f / 1.88f, puertaRMarco.transform.localScale.y, 1f);
        puertaRArcoInterior = Pieza(Arte.Circulo, "PuertaReversoArcoInterior", basePuerta + new Vector2(0f, 1.85f), 1.05f, Arte.Indigo, 2);
        puertaRInterior = Pieza(Arte.Cuadrado, "PuertaReversoInterior", basePuerta + new Vector2(0f, 0.94f), 1.88f, Arte.Indigo, 2);
        puertaRInterior.transform.localScale = new Vector3(puertaRInterior.transform.localScale.x * 1.05f / 1.88f, puertaRInterior.transform.localScale.y, 1f);
        Bordes(OFS);
    }

    // Dos luces por puerta y tres símbolos; pertenecen a las capas de su propio mundo.
    void CrearIndicadoresPuertas()
    {
        for (int j = 0; j < 2; j++)
        {
            float x = j == 0 ? XPuerta : MetaPuertaLumo;
            float yLuz = j == 0 ? 3.40f : 2.47f;
            float ySimbolo = j == 0 ? 2.65f : 1.88f;
            for (int i = 0; i < 2; i++)
            {
                Vector2 p = new Vector2(x + (i == 0 ? -0.27f : 0.27f), yLuz);
                Pieza(Arte.Circulo, "MarcoLuzPuerta" + j + "_" + i, p, 0.30f, Arte.Ocre, 15);
                lucesPuerta[j, i] = Pieza(Arte.Circulo, "LuzPuerta" + j + "_" + i, p, 0.21f, Arte.Indigo, 16);
            }
            for (int i = 0; i < 3; i++)
            {
                Vector2 p = new Vector2(x + (i - 1) * 0.35f, ySimbolo);
                simbolosPuerta[j, i] = Pieza(Arte.Simbolo(i), "PistaPuerta" + j + "_" + i, p, 0.27f, j == 0 ? Arte.Carbon : Arte.Menta, 16);
                simbolosPuerta[j, i].enabled = false;
            }
        }
    }

    void ActualizarIndicadoresPuertas()
    {
        if (puzzlePuerta == null) return;
        for (int j = 0; j < 2; j++)
        {
            for (int i = 0; i < 2; i++)
                if (lucesPuerta[j, i] != null)
                    lucesPuerta[j, i].color = puzzlePuerta.LucesEncendidas > i ? Arte.Menta : Arte.Indigo;
            for (int i = 0; i < 3; i++)
            {
                SpriteRenderer sr = simbolosPuerta[j, i];
                if (sr == null) continue;
                if (!puzzlePuerta.EnPrueba) { sr.enabled = false; continue; }
                int carta = puzzlePuerta.Simbolo(j, i);
                Sprite sp = Arte.Spr("carta_" + carta, 0.5f);
                if (sp == null && carta < 3) sp = Arte.Simbolo(carta);
                sr.enabled = sp != null;
                if (sp != null)
                {
                    sr.sprite = sp;
                    float k = 0.27f / Mathf.Max(0.01f, Mathf.Max(sp.bounds.size.x, sp.bounds.size.y));
                    sr.transform.localScale = new Vector3(k, k, 1f);
                    sr.color = Color.white;
                }
            }
        }
    }

    // Nubes de acuarela que flotan arriba (sprites nube_1..4)
    void Nubes(float ox, float alfa)
    {
        float[] xs = { -7.5f, -2.5f, 3.2f, 8.0f };
        float[] ys = { 5.0f, 5.6f, 4.9f, 5.5f };
        Transform capa = CrearCapa("ParalajeIslasLejanas", ox == 0f ? camA : camR, 0.5f, ox);      // f = 0,5
        for (int i = 0; i < 4; i++)
        {
            Sprite sp = Arte.Spr("nube_" + (i + 1), 0.5f, 59f);
            if (sp == null) continue;
            SpriteRenderer sr = Pieza(sp, "NubeDeco" + i, new Vector2(ox + xs[i], ys[i]), 0f, new Color(1f, 1f, 1f, alfa), -10);
            sr.transform.SetParent(capa, true);
            Deriva d = sr.gameObject.AddComponent<Deriva>();
            d.amp = 0.5f + 0.15f * i;
            d.vel = 0.18f + 0.05f * i;
            d.fase = i * 1.7f;
        }
    }

    // Capa de paralaje: un objeto padre que se desplaza según el factor f respecto a la cámara.
    Transform CrearCapa(string nombre, Camera cam, float factor, float ox)
    {
        GameObject g = new GameObject(nombre + (ox == 0f ? "A" : "R"));
        g.transform.SetParent(raiz);
        g.transform.position = new Vector3(ox, 0f, 0f);
        Paralaje pl = g.AddComponent<Paralaje>();
        pl.cam = cam;
        pl.factor = factor;
        pl.centro = ox;
        return g.transform;
    }

    // Fondo lejano (f = 0,2): bruma muy suave. Primer plano (f = 1,3): nubes cercanas en el Anverso y raíces en el Reverso.
    void CapasParalaje(float ox, Camera cam, bool reverso)
    {
        Transform lejos = CrearCapa("ParalajeFondoLejano", cam, 0.2f, ox);
        string[] bruma = { "nube_1", "nube_3" };
        float[] bx = { -6f, 6.5f };
        for (int i = 0; i < 2; i++)
        {
            Sprite sp = Arte.Spr(bruma[i], 0.5f, 22f);
            if (sp == null) continue;
            SpriteRenderer sr = Pieza(sp, "Bruma" + i, new Vector2(ox + bx[i], 3.2f + i * 0.8f), 0f, new Color(1f, 1f, 1f, reverso ? 0.14f : 0.2f), -16);
            sr.transform.SetParent(lejos, true);
        }
        Transform cerca = CrearCapa("ParalajePrimerPlano", cam, 1.3f, ox);
        if (reverso)
        {
            float[] rx = { -9f, 1.5f, 10f };
            for (int i = 0; i < 3; i++)
            {
                Sprite sp = Arte.Spr("raices", 1f, 52f);          // cuelgan desde arriba (pivote arriba)
                if (sp == null) continue;
                SpriteRenderer sr = Pieza(sp, "RaizCercana" + i, new Vector2(ox + rx[i], 6.0f), 0f, new Color(0.7f, 0.7f, 0.85f, 0.55f), 30);
                sr.transform.SetParent(cerca, true);
            }
        }
        else
        {
            float[] nx = { -8.5f, 7.5f };
            for (int i = 0; i < 2; i++)
            {
                Sprite sp = Arte.Spr("nube_" + (i + 2), 0.5f, 30f);
                if (sp == null) continue;
                SpriteRenderer sr = Pieza(sp, "NubeCercana" + i, new Vector2(ox + nx[i], -3.2f), 0f, new Color(1f, 1f, 1f, 0.35f), 30);
                sr.transform.SetParent(cerca, true);
            }
        }
    }

    // Sello coleccionable (Hoja en el Anverso, Estrella en el Reverso).
    void CrearSello(int id, Vector2 pos)
    {
        GameObject g = new GameObject("Sello" + id);
        g.transform.SetParent(raiz);
        g.transform.position = pos;
        CircleCollider2D cc = g.AddComponent<CircleCollider2D>();
        cc.radius = 0.45f;
        cc.isTrigger = true;
        Sello sl = g.AddComponent<Sello>();
        sl.id = id;
        if (id == 0)
            sl.ConfigurarMovimiento(new Vector3[] { pos, new Vector3(-7.0f, 0.75f, 0f), new Vector3(-5.4f, 0.75f, 0f) }, 10f);
        else if (id == 1)
            sl.ConfigurarMovimiento(new Vector3[] { pos, new Vector3(OFS - 0.6f, 3.6f, 0f), new Vector3(OFS + 1.6f, 3.6f, 0f) }, 10f);
        if (id >= 0 && id < sellosNivel1.Length) sellosNivel1[id] = sl;
        Sprite sp = Arte.Spr("sello_" + id, 0.5f);
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = sp != null ? sp : Arte.Estrella;
        sr.sortingOrder = 6;
        float k = 0.9f / Mathf.Max(0.01f, sr.sprite.bounds.size.y);
        g.transform.localScale = new Vector3(k, k, 1f);
    }

    // Plataforma de luz a la deriva, charco de tinta y sello Estrella (Reverso).
    void CrearEntorno()
    {
        // ---- charco de tinta sobre la isla del medio: Lumo lo salta (el comportamiento sin derrota: vuelve al último punto seguro)
        GameObject ch = new GameObject("CharcoDeTinta");
        ch.transform.SetParent(raiz);
        ch.transform.position = new Vector3(OFS + CharcoCentro, 0f, 0f);
        BoxCollider2D bc = ch.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        bc.size = new Vector2(CharcoB - CharcoA, 0.5f);          // más estrecho que el dibujo: margen a favor de la persona
        bc.offset = new Vector2(0f, 0.25f);
        ch.AddComponent<ZonaPeligro>();
        GameObject cd = new GameObject("Dibujo");
        cd.transform.SetParent(ch.transform, false);
        Sprite sc = Arte.Spr("fant_sombra", 0.5f);
        SpriteRenderer sr = cd.AddComponent<SpriteRenderer>();
        sr.sprite = sc != null ? sc : Arte.Circulo;
        sr.sortingOrder = 4;
        sr.color = new Color(0.75f, 0.7f, 0.95f, 0.95f);
        float kx = 1.5f / Mathf.Max(0.01f, sr.sprite.bounds.size.x);
        cd.transform.localScale = new Vector3(kx, kx * 1.3f, 1f);
        cd.transform.localPosition = new Vector3(0f, 0.06f, 0f);

        // ---- plataforma de luz a la deriva (un solo sentido), a 1,2 u de altura
        GameObject pl = new GameObject("PlataformaDeLuz");
        pl.transform.SetParent(raiz);
        Rigidbody2D rb = pl.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        BoxCollider2D pc = pl.AddComponent<BoxCollider2D>();
        pc.size = new Vector2(1.7f, 0.22f);
        pc.offset = new Vector2(0f, 0.17f);
        pc.usedByEffector = true;
        PlatformEffector2D ef = pl.AddComponent<PlatformEffector2D>();
        ef.useOneWay = true;
        ef.surfaceArc = 160f;
        PlataformaMovil pm = pl.AddComponent<PlataformaMovil>();
        pm.Configurar(new Vector2(OFS - 0.9f, 0.93f), new Vector2(OFS + 2.0f, 0.93f), 1.2f, 1f);
        GameObject dib = new GameObject("Dibujo");
        dib.transform.SetParent(pl.transform, false);
        Sprite sp = Arte.Spr("plat_luz", 0.5f);
        SpriteRenderer ps = dib.AddComponent<SpriteRenderer>();
        ps.sprite = sp != null ? sp : Arte.Cuadrado;
        ps.sortingOrder = 3;
        ps.color = new Color(0.8f, 1f, 0.92f, 0.95f);
        float k = 1.8f / Mathf.Max(0.01f, ps.sprite.bounds.size.x);
        dib.transform.localScale = new Vector3(k, k, 1f);

        // ---- sello Estrella: solo se alcanza saltando desde la plataforma
        CrearSello(1, new Vector2(OFS + 0.6f, 3.6f));
    }

    // Cuadrícula A* del Reverso: celdas de 0,25 u sobre las tres islas; el charco bloquea las celdas bajo él.
    void CrearRejilla()
    {
        float celda = 0.25f;
        int ancho = Mathf.CeilToInt((MitadNivel + LimiteDer) / celda);
        Rejilla = new GridPathfinder(ancho, 2, celda, new Vector2(OFS - MitadNivel, 0f));
        Rejilla.MarcarSuelo(OFS + IzqA, OFS + IzqB, 0);
        Rejilla.MarcarSuelo(OFS + MedA, OFS + MedB, 0);
        Rejilla.MarcarSuelo(OFS + DerA, OFS + Der2B, 0);
        Rejilla.MarcarBloqueada(OFS + CharcoA - 0.1f, OFS + CharcoB + 0.1f, 0, true);
    }

    // Fantasmita saboteador del Nivel 1 (muy fácil): uno solo, lento, que solo vive en el Reverso.
    void CrearFantasmas()
    {
        poolFantasmas = new ObjectPool<ShadowGhost>(NuevoFantasma, g => g.gameObject.SetActive(true), g => g.gameObject.SetActive(false),
            g => { if (g != null) Destroy(g.gameObject); },
#if UNITY_EDITOR
            true,
#else
            false,
#endif
            2, 4);

        GameObject ruta = new GameObject("RutaFantasmita");
        ruta.transform.SetParent(raiz);
        Vector2[] pts = { new Vector2(OFS - 5f, 4.6f), new Vector2(OFS - 0.5f, 4.2f), new Vector2(OFS + 4f, 4.7f), new Vector2(OFS + 0.5f, 5.0f) };
        Transform[] patrulla = new Transform[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            GameObject p = new GameObject("P" + i);
            p.transform.SetParent(ruta.transform);
            p.transform.position = new Vector3(pts[i].x, pts[i].y, 0f);
            patrulla[i] = p.transform;
        }
        GameObject casa = new GameObject("CasaFantasmita");
        casa.transform.SetParent(ruta.transform);
        casa.transform.position = new Vector3(OFS + 8f, 4.8f, 0f);

        List<ISabotageable> objetivos = new List<ISabotageable>();
        foreach (Interruptor sw in interruptores) objetivos.Add(sw);

        Fantasma = poolFantasmas.Get();
        Fantasma.Configurar(GhostDifficultyConfig.ParaNivel(1), patrulla, casa.transform, objetivos, Fantasma.GetComponentInChildren<SpriteRenderer>(),
                            Fantasma.transform.Find("Aviso").gameObject, SpritesFantasmita());
    }

    // Un sprite por estado: Patrullar, Acechar, Sabotear, Aturdido, Retirarse (alto en unidades).
    Sprite[] SpritesFantasmita()
    {
        // dibujos del fantasmita por estado: patrulla, acecha, sabotea, aturdido y se retira
        string[] nombres = { "Enemigos/fantasma_vuela", "Enemigos/fantasma_idle", "Enemigos/fantasma_sopla", "Enemigos/fantasma_aturdido", "Enemigos/fantasma_asustado" };
        float[] altos = { 1.0f, 1.3f, 1.3f, 1.1f, 1.4f };
        Sprite[] r = new Sprite[5];
        for (int i = 0; i < 5; i++)
        {
            Texture2D t = Arte.Tex(nombres[i]);
            r[i] = (t != null) ? Arte.Spr(nombres[i], 0.5f, t.height / altos[i]) : null;
        }
        return r;
    }

    ShadowGhost NuevoFantasma()
    {
        GameObject g = new GameObject("Fantasmita");
        g.transform.SetParent(raiz);
        ShadowGhost sg = g.AddComponent<ShadowGhost>();
        GameObject dib = new GameObject("Dibujo");
        dib.transform.SetParent(g.transform, false);
        SpriteRenderer sr = dib.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 12;
        GameObject av = new GameObject("Aviso");
        av.transform.SetParent(g.transform, false);
        av.transform.localPosition = new Vector3(0.7f, 1.2f, 0f);
        SpriteRenderer sa = av.AddComponent<SpriteRenderer>();
        sa.sprite = Arte.Spr("aviso", 0.5f);
        sa.sortingOrder = 20;
        if (sa.sprite != null)
        {
            float k = 0.8f / Mathf.Max(0.01f, sa.sprite.bounds.size.y);
            av.transform.localScale = new Vector3(k, k, 1f);
        }
        av.SetActive(false);
        return sg;
    }

    void CrearInterruptor(int simbolo, Vector2 pos, Color brillo)
    {
        GameObject g = new GameObject("Interruptor" + simbolo);
        g.transform.SetParent(raiz);
        g.transform.position = pos;
        CircleCollider2D cc = g.AddComponent<CircleCollider2D>();
        cc.radius = 0.9f;
        cc.offset = new Vector2(0f, 0.5f);
        cc.isTrigger = true;
        Interruptor sw = g.AddComponent<Interruptor>();
        sw.simbolo = simbolo;
        sw.halo = Imagen(Arte.Brillo, "Halo", pos + new Vector2(0f, 0.35f), 2.8f, new Color(brillo.r, brillo.g, brillo.b, 0f), 2);
        sw.halo.transform.SetParent(g.transform);
        // placa con su símbolo, siempre a color (rosa, menta u oro); solo pierde el color si el fantasmita la mancha
        string[] nombre = { "circulo", "estrella", "espiral" };
        Sprite ss = Arte.Spr("Objetos/placa_" + nombre[simbolo % 3] + "_on", 0.08f);
        sw.encendido = ss;
        sw.manchado = Arte.Spr("Objetos/placa_" + nombre[simbolo % 3] + "_off", 0.08f);
        if (ss != null)
        {
            GameObject d = new GameObject("Boton");
            d.transform.SetParent(g.transform);
            d.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            float k = 1.8f / Mathf.Max(0.01f, ss.bounds.size.x);
            sw.escalaDibujo = new Vector3(k, k, 1f);
            d.transform.localScale = sw.escalaDibujo;
            SpriteRenderer sr = d.AddComponent<SpriteRenderer>();
            sr.sprite = ss;
            sr.sortingOrder = 3;
            sw.dibujo = d.transform;
        }
        interruptores.Add(sw);
    }

    // Piso invisible de una isla (el dibujo ya está en el fondo). La cara superior está en y = 0.
    void Piso(string nombre, float x0, float x1, float ox)
    {
        float w = x1 - x0;
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(raiz);
        g.transform.position = new Vector3(ox + (x0 + x1) * 0.5f, -1.5f, 0f);
        BoxCollider2D bc = g.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(w, 3f);
    }

    void CrearPersonajes()
    {
        // Numa camina; Lumo da saltos cortos (las islas del Reverso están unidas por lianas y distan ~1,6 u).
        numa = NuevoPersonaje("Numa", 0, true, new Vector2(-8.5f, 0.7f), 4.5f, 0f, 1.2f, "numa", 1.5f);
        lumo = NuevoPersonaje("Lumo", 1, false, new Vector2(OFS - 8.5f, 0.8f), 3.5f, 9.5f, 1.4f, "lumo", 1.4f);

        // hoja de personajes (Resources/Arte/Personajes): cada pose se escala para que el reposo mida AltoNuma / AltoLumo
        float un = UnidadesPorPixel("Personajes/numa_idle", AltoNuma);
        numa.cuerpoBase = Poner("Personajes/numa_idle", un, false);
        numa.pasos = Pasos("numa", un);
        numa.salto = Poner("Personajes/numa_cae", un, true);
        numa.celebra = Poner("Personajes/numa_celebra", un, false);
        numa.duda = Poner("Personajes/numa_asustado", un, false);
        numa.pedido = Poner("Personajes/numa_alzar", un, false);
        numa.ancla = numa.cuerpoBase;
        // soplar (ahuyenta bichos): el cuerpo ocupa la izquierda del dibujo; el pivote va en sus pies
        numa.sopla = new Personaje.Pose { sp = Arte.Spr("Habilidades/numa_sopla", 0.075f, 100f, 0.24f), upp = AltoNuma / 149f, voltea = true };

        float ul = UnidadesPorPixel("Personajes/lumo_idle", AltoLumo);
        lumo.cuerpoBase = Poner("Personajes/lumo_idle", ul, false);
        lumo.pasos = Pasos("lumo", ul);
        lumo.salto = Poner("Personajes/lumo_salta", ul, true);
        lumo.celebra = Poner("Personajes/lumo_celebra", ul, false);
        lumo.duda = Poner("Personajes/lumo_duda", ul, false);
        lumo.ancla = Poner("Personajes/lumo_ancla", ul, false);
        lumo.sopla = new Personaje.Pose { sp = Arte.Spr("Habilidades/lumo_sopla", 0.174f, 100f, 0.244f), upp = AltoLumo / 124f, voltea = true };

        lumo.aroNormal = Arte.Spr("lumo_aro_verde", 0.5f);
        lumo.aroFiesta = Arte.Spr("lumo_aro_ocre", 0.5f);
        numa.aroNormal = lumo.aroNormal;
        numa.aroFiesta = lumo.aroFiesta;

        GameObject b = new GameObject("CompaneroBot");
        b.transform.SetParent(raiz);
        bot = b.AddComponent<CompaneroBot>();
        bot.yo = lumo;
        GameObject bn = new GameObject("BotNuma");
        bn.transform.SetParent(raiz);
        botNuma = bn.AddComponent<BotNuma>();
        botNuma.yo = numa;
    }

    const float AltoNuma = 1.3f, AltoLumo = 1.4f;   // alto en reposo, en unidades de mundo

    static float UnidadesPorPixel(string nombre, float alto)
    {
        Texture2D t = Arte.Tex(nombre);
        return alto / ((t != null) ? t.height : 130f);
    }

    Personaje.Pose Poner(string nombre, float upp, bool voltea)
    {
        Personaje.Pose p = new Personaje.Pose();
        p.sp = Arte.Spr(nombre, 0f);                 // pivote en los pies
        p.upp = upp;
        p.voltea = voltea;
        if (p.sp == null)                            // sin arte: una mancha simple de ~1,3 u
        {
            p.sp = Arte.Circulo;
            p.upp = 1.3f / (100f * Mathf.Max(0.01f, p.sp.bounds.size.y));
        }
        return p;
    }

    // Los ocho cuadros de un paso completo (Personajes/<quien>_paso_0…7): los pies se adelantan y se levantan por turnos.
    Personaje.Pose[] Pasos(string quien, float upp)
    {
        Personaje.Pose[] p = new Personaje.Pose[8];
        for (int i = 0; i < p.Length; i++) p[i] = Poner("Personajes/" + quien + "_paso_" + i, upp, true);
        return p;
    }

    SpriteRenderer Hijo(string nombre, Transform padre, int orden)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(padre, false);
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sortingOrder = orden;
        return sr;
    }

    Personaje NuevoPersonaje(string nombre, int jugador, bool esNuma, Vector2 pos, float vel, float salto, float alto, string prefijo, float anchoSombra)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(raiz);
        g.transform.position = pos;
        g.AddComponent<Rigidbody2D>();
        CapsuleCollider2D cc = g.AddComponent<CapsuleCollider2D>();
        cc.size = new Vector2(0.7f, alto);
        cc.direction = CapsuleDirection2D.Vertical;
        PhysicsMaterial2D liso = new PhysicsMaterial2D("sinFriccion");
        liso.friction = 0f;
        liso.bounciness = 0f;
        cc.sharedMaterial = liso;
        Personaje p = g.AddComponent<Personaje>();
        p.jugador = jugador;
        p.esNuma = esNuma;
        p.velMax = vel;
        p.fuerzaSalto = salto;
        p.altoCapsula = alto;

        GameObject cuerpo = new GameObject("Cuerpo");
        cuerpo.transform.SetParent(g.transform);
        cuerpo.transform.localPosition = new Vector3(0f, -alto * 0.5f - Personaje.HuecoSuelo, 0f);   // el dibujo tiene el pivote en los pies
        SpriteRenderer sr = cuerpo.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 10;
        p.cuerpo = cuerpo.transform;
        p.render = sr;

        // sombra, aro de anclaje y aviso "!" viven en el mundo (no se mueven con el cuerpo)
        p.sombra = Hijo(nombre + "Sombra", raiz, 9);
        p.sombra.sprite = Arte.Brillo;                                  // sombra de tinta: óvalo oscuro y difuminado
        p.sombra.color = new Color(0.08f, 0.06f, 0.16f, 0.55f);
        p.sombra.transform.localScale = new Vector3(anchoSombra, anchoSombra * 0.24f, 1f);
        p.aro = Hijo(nombre + "Aro", raiz, 4);
        p.aro.enabled = false;
        p.aviso = Hijo(nombre + "Aviso", raiz, 20);
        p.aviso.sprite = Arte.Spr("aviso", 0.5f);
        if (p.aviso.sprite != null)
        {
            float k = 0.8f / Mathf.Max(0.01f, p.aviso.sprite.bounds.size.y);
            p.aviso.transform.localScale = new Vector3(k, k, 1f);
        }
        p.aviso.enabled = false;
        return p;
    }

    void CrearPuentes()
    {
        CrearPuente("PuenteEstrella", 0, IzqB, MedA, BuscarInterruptor(1));
        CrearPuente("PuenteEspiral", 1, MedB, DerA, BuscarInterruptor(2));
        CrearPuente("PuenteCirculo", 2, DerB, Der2A, BuscarInterruptor(0), true);   // roto: Lumo lo reconstruye
    }

    // Puente de cristal en el Anverso, hecho de 3 piezas (pu_0, pu_1, pu_2) que aparecen una tras otra.
    // Mientras no existe, una pared invisible cubre el hueco (Numa no cae).
    void CrearPuente(string nombre, int indice, float xa, float xb, Interruptor control, bool construible = false)
    {
        float w = xb - xa;
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(raiz);
        g.transform.position = new Vector3((xa + xb) * 0.5f, 0f, 0f);
        BoxCollider2D bc = g.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(w + 0.2f, 0.3f);
        bc.offset = new Vector2(0f, -0.15f);
        BoxCollider2D pared = g.AddComponent<BoxCollider2D>();
        pared.size = new Vector2(w - 0.05f, 12f);
        pared.offset = new Vector2(0f, 1f);
        Puente pu = g.AddComponent<Puente>();
        pu.indice = indice;
        pu.control = control;
        pu.numa = numa;
        pu.xIzq = xa;
        pu.xDer = xb;
        pu.col = bc;
        pu.bloqueo = pared;

        Sprite[] sp = { Arte.Spr("pu_0", 0.5f), Arte.Spr("pu_1", 0.5f), Arte.Spr("pu_2", 0.5f) };
        float suma = 0f;
        for (int i = 0; i < 3; i++) suma += (sp[i] != null) ? sp[i].bounds.size.x : 1.5f;
        float k = (w + 0.45f) / (suma * 0.92f);          // las piezas se solapan un poco para cubrir el hueco
        pu.tablas = new Transform[3];
        pu.escalaBase = new Vector3[3];
        pu.construible = construible;
        puentes.Add(pu);
        float x = -(suma * k * 0.92f) * 0.5f;
        for (int i = 0; i < 3; i++)
        {
            float ancho = ((sp[i] != null) ? sp[i].bounds.size.x : 1.5f) * k;
            GameObject t = new GameObject("Pieza" + i);
            t.transform.SetParent(g.transform);
            t.transform.localPosition = new Vector3(x + ancho * 0.5f, -0.05f, 0f);
            SpriteRenderer sr = t.AddComponent<SpriteRenderer>();
            sr.sprite = sp[i] != null ? sp[i] : Arte.Cuadrado;
            sr.sortingOrder = 1;
            pu.tablas[i] = t.transform;
            pu.escalaBase[i] = (sp[i] != null) ? new Vector3(k, k, 1f) : new Vector3(ancho, 0.3f, 1f);
            t.SetActive(construible);
            x += ancho * 0.92f;
        }
        pu.posBase = new Vector3[3];
        for (int i = 0; i < 3; i++) pu.posBase[i] = pu.tablas[i].localPosition;
    }

    // Si existen las capas "Anverso" y "Reverso" en el proyecto, cada cámara solo dibuja la suya.
    // Si no existen, la separación es física: los dos mundos están a 100 unidades uno del otro.
    void AsignarCapas()
    {
        int cA = LayerMask.NameToLayer("Anverso");
        int cR = LayerMask.NameToLayer("Reverso");
        maskA = -1;
        maskR = -1;
        if (cA < 0 || cR < 0) return;
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = (t.position.x < OFS * 0.5f) ? cA : cR;
        maskA = 1 << cA;
        maskR = 1 << cR;
    }

    // ------------------------------------------------------------------ ayudas de dibujo
    SpriteRenderer Caja(string nombre, Vector2 pos, Vector2 tam, Color c, int orden)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(raiz);
        g.transform.position = pos;
        g.transform.localScale = new Vector3(tam.x, tam.y, 1f);
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = Arte.Cuadrado;
        sr.color = c;
        sr.sortingOrder = orden;
        return sr;
    }

    // Forma generada (círculo, estrella...): tam = diámetro en unidades.
    SpriteRenderer Imagen(Sprite sp, string nombre, Vector2 pos, float tam, Color c, int orden)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(raiz);
        g.transform.position = pos;
        g.transform.localScale = new Vector3(tam, tam, 1f);
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.color = c;
        sr.sortingOrder = orden;
        return sr;
    }

    // Pieza de arte: altura en unidades (si altura = 0 se deja a su tamaño natural).
    SpriteRenderer Pieza(Sprite sp, string nombre, Vector2 pos, float altura, Color c, int orden)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(raiz);
        g.transform.position = pos;
        if (altura > 0f)
        {
            float s = altura / Mathf.Max(0.01f, sp.bounds.size.y);
            g.transform.localScale = new Vector3(s, s, 1f);
        }
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.color = c;
        sr.sortingOrder = orden;
        return sr;
    }

    void Muro(Vector2 pos, Vector2 tam)
    {
        GameObject g = new GameObject("Muro");
        g.transform.SetParent(raiz);
        g.transform.position = pos;
        BoxCollider2D bc = g.AddComponent<BoxCollider2D>();
        bc.size = tam;
    }

    void Bordes(float ox)
    {
        Muro(new Vector2(ox + IzqA + 0.2f - 0.5f, 0f), new Vector2(1f, 40f));
        Muro(new Vector2(ox + Der2B + 0.2f + 0.5f, 0f), new Vector2(1f, 40f));
    }

    // ================================================================== lógica común
    public Interruptor BuscarInterruptor(int simbolo)
    {
        foreach (Interruptor s in interruptores) if (s.simbolo == simbolo) return s;
        return null;
    }

    // Envía una tarjeta al otro jugador. Respeta el enfriamiento de 2 s (el compañero no lo necesita).

    public bool Enviar(int deJugador, int carta)
    {
        // En modo individual, solo el bot evita el enfriamiento.
        // Numa y los dos jugadores en cooperativo mantienen los 2 segundos.
        if (deJugador < 0 || deJugador > 1 || carta < 0 || carta > 6) return false;
        // Durante el encendido de una luz no se aceptan respuestas de la siguiente prueba.
        if (PuzzleBloqueaJuego && !puzzlePuerta.PuedeEnviar(deJugador, carta)) return false;
        bool esBot = modoSolo && deJugador != jugadorSolo;

        if (!esBot && Time.time < enfriaHasta[deJugador])
        {
            tFallo[deJugador] = Time.time;
            return false;
        }

        if (!esBot)
            enfriaHasta[deJugador] = Time.time + Enfriamiento;

        tEnvio[deJugador] = Time.time;
        ultimaEnviada[deJugador] = carta;
        if (!esBot) MarcarTutorial(deJugador, "enviar");

        int para = 1 - deJugador;

        Msg m;
        m.carta = carta;
        m.t = Time.time;

        cola[para].Insert(0, m);

        if (cola[para].Count > MaxCola)
            cola[para].RemoveAt(MaxCola);

        // Sonido al enviar la tarjeta.
        AudioManager.Efecto("mensaje");

        // Quien recibe, el compañero y el fantasmita se enteran por eventos.
        Personaje env = (deJugador == 0) ? numa : lumo;
        Vector2 pos = env != null
            ? (Vector2)env.transform.position
            : Vector2.zero;

        EventManager.Publish(new CardSent(deJugador, carta, pos));
        EventManager.Publish(new CardReceived(para, carta));
        if (PuzzleBloqueaJuego && puzzlePuerta.EnPrueba)
        {
            PuzzlePuertaNivel1.Estado anterior = puzzlePuerta.EstadoActual;
            puzzlePuerta.RecibirTarjeta(deJugador, carta);
            // Un atajo directo no debe dejar una tarjeta pendiente en un anillo sostenido.
            if (anillo[deJugador]) EventManager.Publish(new RingClosed(deJugador));
            anillo[deJugador] = false;
            anilloRequiereSoltar[deJugador] = Entrada.AnilloMantiene(deJugador);
            if (puzzlePuerta.EstadoActual != anterior) cambioPuzzleDesde = Time.time;
        }
        return true;
    }

    public void Completar()
    {
        if (completado || puzzlePuerta == null || puzzlePuerta.EstadoActual != PuzzlePuertaNivel1.Estado.Resuelto) return;
        completado = true;
        AudioManager.Efecto("freesound_gamestudio-level-complete-394515");
        if (puertaRInterior != null) puertaRInterior.color = Arte.Menta;
        if (puertaRArcoInterior != null) puertaRArcoInterior.color = Arte.Menta;
        tCompletado = Time.time;
        numa.celebrando = true;
        lumo.celebrando = true;
        if (Fantasma != null && poolFantasmas != null)                          // los fantasmitas vuelven al pool al cerrar el nivel
        {
            poolFantasmas.Release(Fantasma);
            Fantasma = null;
        }
        EventManager.Publish(new CloudDispersed(1));
        EventManager.Publish(new ColorChanged(1, 1f));
        EventManager.Publish(new LevelCompleted(1, Time.time - tNivel));
        Destello(numa.transform.position + new Vector3(0f, 0.9f, 0f), "destellos", 2.6f);
        Destello(lumo.transform.position + new Vector3(0f, 0.9f, 0f), "lumo_destellos", 2.6f);
    }

    // Efecto breve (destellos, salpicadura): sale de un pool, nunca se crea ni se destruye durante el nivel.
    public void Destello(Vector2 pos, string nombre, float tam)
    {
        if (pools != null) pools.Lanzar("VfxDestello", nombre, pos, tam, 0.9f);
    }

    // Pega los 2 sellos del nivel y abre el diario con la animación.
    void AbrirDiario(int nivel, int destino)
    {
        // Se pegan los sellos que la pareja recogió en el nivel.
        soloGuardado = modoSolo; jugadorGuardado = jugadorSolo;
        for (int k = 0; k < 2; k++)
        {
            int id = (nivel - 1) * 2 + k;
            if (nivel == 1 ? !recogido[k] : !sellosExtra[id]) continue;
            sellos[id] = true;
            EventManager.Publish(new StickerPasted(id));
        }
        diarioNivel = nivel;
        diarioDestino = destino;
        verDiario = false;
        Time.timeScale = 1f;
        CambiarFase(Fase.Diario);
    }

    // Ajustes 8 / 9 / 0, panel F9 y vistas U / I / O: funcionan en todas las pantallas.
    void AjustesGlobales()
    {
        if (fase == Fase.Sala && (Entrada.ReducirMovimiento() || Entrada.AltoContraste() || Entrada.ReducirPeligros())) ajustesAbiertos = true;
        if (Entrada.ReducirMovimiento()) { reducirMov = !reducirMov; EventManager.Publish(new SettingsChanged(0, reducirMov)); }
        if (Entrada.AltoContraste())
        {
            altoContraste = !altoContraste;
            EventManager.Publish(new SettingsChanged(1, altoContraste));
            if (fase != Fase.Sala) Aviso(altoContraste ? "Alto contraste: el fondo se apaga y lo importante resalta." : "Alto contraste desactivado.");
        }
        if (Entrada.ReducirPeligros()) { reducirPeligros = !reducirPeligros; EventManager.Publish(new SettingsChanged(2, reducirPeligros)); Aviso(reducirPeligros ? "Sin peligros: los bichos y la tinta no te hacen tropezar." : "Peligros activados."); }
        if (Entrada.PantallaEventos()) verEventos = !verEventos;
        Personaje.reducirMovimiento = reducirMov;
        int v = Entrada.Vista();
        if (v > 0) vista = v - 1;
    }

    // ================================================================== bucle principal
    void Update()
    {
        if (!EscribiendoEnSala) AjustesGlobales();

        if (ManejarEleccion()) { ActualizarCamarasGlobal(); return; }
        if (ManejarMenu()) { ActualizarCamarasGlobal(); return; }

        switch (fase)
        {
            case Fase.Intro:
                // la historia avanza sola; Enter, espacio o clic solo la aceleran
                historia.Actualizar(Entrada.Avanzar() || Entrada.Clic());
                // botón "Saltar historia" o Esc: directo a la sala de espera
                if (historia.Terminada || historia.PideSaltar || Entrada.Menu())
                {
                    tHumoSala = historia.Terminada ? Time.unscaledTime : Time.unscaledTime - 0.6f;   // al saltar, el humo ya va abriéndose
                    historia.Reiniciar();
                    CambiarFase(Fase.Sala);
                }

                break;
            case Fase.Sala:
                ActualizarSala();
                break;
            case Fase.Nivel1:
                JuegoUpdate();
                break;
            case Fase.Diario:
                if (Time.time - tFase > Diario.DuracionPegado + 2.8f) { IrATransicion(diarioDestino); break; }   // pasa solo
                if (Entrada.Avanzar() || Entrada.Clic())
                {
                    if (Time.time - tFase < Diario.DuracionPegado) tFase = Time.time - Diario.DuracionPegado;   // salta la animación
                    else IrATransicion(diarioDestino);
                }
                break;
            case Fase.Trans:
                {
                    float dur = reducirMov ? 1.2f : 3.2f;
                    float t = Time.time - tFase;
                    if (t > dur || (t > 0.3f && Entrada.Alguna())) FinTransicion();
                }
                break;
            case Fase.Narrativa: ActualizarNarrativa(); break;
            case Fase.Final:
                // el final avanza solo; Enter o clic adelantan (no en el remolino ni en "Fin")
                if (Time.time - tFase > DuracionFinal[finalPag] || (finalPag < 3 && Time.time - tFase > 0.6f && (Entrada.Avanzar() || Entrada.Clic())))
                {
                    finalPag++;
                    tFase = Time.time;
                    if (finalPag >= DuracionFinal.Length) { finalPag = 0; CambiarFase(Fase.Sala); }   // la partida no se borra
                }
                break;
        }
        ActualizarCamarasGlobal();
    }

    // Esc en un nivel abre el menú de pausa (seguir, 1 jugador / cambiar personaje, empezar de nuevo, volver a la sala).
    // Devuelve true mientras está abierto (el juego espera).
    string[] OpcionesMenu()
    {
        if (fase == Fase.Nivel1)
            return new[] { "Seguir jugando", "Empezar el nivel de nuevo", "Opciones (teclas y personaje)", "Volver a la sala" };
        return new[] { "Seguir", "Volver a la sala" };
    }

    bool ManejarMenu()
    {
        bool enNivel = (fase == Fase.Nivel1 && !reiniciando && numa != null);
        if (!enNivel) { confirmarMenu = false; return false; }
        if (confirmarMenu)
        {
            if (ManejarOpciones()) return true;
            string[] op = OpcionesMenu();
            int clic = clicMenu;
            clicMenu = -1;
            if (Entrada.Arriba()) menuSel = (menuSel + op.Length - 1) % op.Length;
            if (Entrada.Abajo()) menuSel = (menuSel + 1) % op.Length;
            int elegido = clic >= 0 ? clic : (Entrada.Avanzar() ? menuSel : -1);
            if (Entrada.Menu()) elegido = 0;
            if (elegido >= 0)
            {
                // en las vistas de los niveles 2 y 3 solo hay "Seguir" y "Volver a la sala"
                int accion = op.Length == 2 ? (elegido == 1 ? 3 : 0) : new[] { 0, 2, 4, 3 }[elegido];
                if (accion == 4) { AbrirOpciones(); AudioManager.Efecto("mensaje"); return true; }   // la pausa sigue detrás
                confirmarMenu = false;
                Time.timeScale = verDiario ? 0f : 1f;
                if (accion == 2) StartCoroutine(Reiniciar());
                else if (accion == 3) VolverAlMenu();
            }
            return true;
        }
        if (Entrada.Menu())
        {
            confirmarMenu = true;
            verOpciones = false;
            menuSel = 0;
            clicMenu = -1;
            tMenu = Time.unscaledTime;
            ratonMenu = new Vector2(-1f, -1f);
            if (fase == Fase.Nivel1) Time.timeScale = 0f;
            return true;
        }
        return false;
    }

    void VolverAlMenu()
    {
        if (fase == Fase.Nivel1) LimpiarNivel();
        Time.timeScale = 1f;
        tutorialVisto = true;          // ya vio cómo se juega: tras la bienvenida van directo a los ajustes
        CambiarFase(Fase.Sala);
    }

    void IrATransicion(int destino)
    {
        LimpiarNivel();
        destinoTrans = destino;
        CambiarFase(Fase.Trans);
    }

    void FinTransicion()
    {
        if (destinoTrans == 0) IniciarNivelExtra(2);
        else if (destinoTrans == 1) IniciarNarrativa3();
        else { finalPag = 0; CambiarFase(Fase.Final); }
    }

    // Fuera del Nivel 1 la cámara solo pinta el fondo; las pantallas se dibujan en OnGUI.
    void ActualizarCamarasGlobal()
    {
        if (fase == Fase.Nivel1) return;
        camA.targetTexture = null; camR.targetTexture = null;
        camA.orthographicSize = camR.orthographicSize = MitadAlto;
        camA.enabled = true;
        camA.rect = new Rect(0f, 0f, 1f, 1f);
        camA.cullingMask = 0;
        camA.backgroundColor = Arte.Crema;
        camR.enabled = false;
    }

    void JuegoUpdate()
    {
        if (reiniciando || numa == null) return;
        if (Entrada.Reiniciar() && !AlgunTutorial) { StartCoroutine(Reiniciar()); return; }
        if (completado && Time.time > tCompletado + 3f && Entrada.Avanzar()) { AbrirDiario(nivelActual, nivelActual - 1); return; }

        // Diario de consulta (G Numa / K Lumo): pausa el juego mientras está abierto
        int quienDiario = Entrada.DiarioDe(0) ? 0 : Entrada.DiarioDe(1) ? 1 : -1;
        if (!completado && quienDiario >= 0 && (verDiario || Permite(quienDiario, "diario")))
        {
            verDiario = !verDiario;
            Time.timeScale = verDiario ? 0f : 1f;
            if (verDiario) MarcarTutorial(quienDiario, "diario");
        }
        if (verDiario) return;

        // Tab: abre la ventana "Elige tu personaje" (Numa o Lumo; el juego mueve al otro)
        if (Entrada.AlternarSolo() && !AlgunTutorial) { AbrirEleccion(); return; }

        if (nivelActual == 1) ActualizarPuzzlePuerta();

        // Anillo de tarjetas y atajos directos
        for (int j = 0; j < 2; j++)
        {
            if (modoSolo && j != jugadorSolo) continue;
            if (!Permite(j, "anillo") || (j == 1 && LeccionAncla)) { anilloRequiereSoltar[j] |= Entrada.AnilloMantiene(j); continue; }
            ActualizarAnillo(j);      // las tarjetas se envían solo con el anillo (Q / L)
        }
        for (int j = 0; j < 2; j++)
        {
            if (!EsHumano(j) || PuzzleBloqueaJuego) continue;
            // caminar: cuenta cuando se camina un ratito de verdad (no basta un toque)
            if (!anillo[j] && Mathf.Abs(Entrada.Mover(j).x) > 0.1f)
            {
                tCaminando[j] += Time.deltaTime;
                if (tCaminando[j] > 0.5f) MarcarTutorial(j, "mover");
            }
            if (j == 1 && !anillo[j] && Entrada.Salto(1)) MarcarTutorial(1, "saltar");
            if (anillo[j]) MarcarTutorial(j, "anillo");
        }
        // el tutorial solo deja usar la tecla que enseña; en la lección del ancla, solo Enter
        numa.sinMover = !Permite(0, "mover");
        numa.sinSaltar = false;
        lumo.sinMover = !Permite(1, "mover") || LeccionAncla;
        lumo.sinSaltar = !Permite(1, "saltar") || LeccionAncla;
        bool leccion = LeccionAncla;
        if (nivelActual > 1 && !PuzzleBloqueaJuego && (!modoSolo || jugadorSolo == 0) && !anillo[0] && Entrada.SoplarNuma()) Soplar(numa, true);
        if (!PuzzleBloqueaJuego && (!modoSolo || jugadorSolo == 1) && !anillo[1] && PasoTut(1) == null && Entrada.AccionLumo())
        {
            // E / Enter: si un fantasmita o un bicho amenaza cerca, lo ahuyenta; si no, se ancla o se suelta
            if (!AhuyentarCualquiera(lumo.transform.position) && !Soplar(lumo)) lumo.Accion();
            if (leccion && lumo.anclado)
            {
                anclaAprendida = true;
                tPasoTut[1] = Time.unscaledTime;            // estallido de destellos en la pista
                AudioManager.Efecto("recogerSello");
            }
        }
        if (Fantasma != null)
        {
            if (Entrada.ForzarFantasmita() && !completado && !PuzzleBloqueaJuego) Fantasma.ForzarAtaque();
            bool debeEstar = !reducirPeligros && !completado && !PuzzleBloqueaJuego;
            if (Fantasma.gameObject.activeSelf != debeEstar) Fantasma.gameObject.SetActive(debeEstar);
            Fantasma.SetReduceMotion(reducirMov);
        }

        // Tarjetas caducadas
        for (int j = 0; j < 2; j++)
            for (int i = cola[j].Count - 1; i >= 0; i--)
                if (Time.time - cola[j][i].t > Caducidad)
                {
                    EventManager.Publish(new CardExpired(j, cola[j][i].carta));
                    cola[j].RemoveAt(i);
                }

        Recolocar(numa, 0f);
        Recolocar(lumo, OFS);
        if (nivelActual == 1) { ActualizarIndicadoresPuertas(); ActualizarSilueta(); ActualizarVapor(); }
        else ActualizarNivelExtra();
        ActualizarColor();
        ActualizarCamaras();
    }

    // Modo individual: la persona maneja a un personaje y el juego mueve al otro.
    void CambiarModo(bool solo, int jugador)
    {
        modoSolo = solo;
        jugadorSolo = jugador;
        lumo.controlBot = solo && jugador == 0;
        numa.controlBot = solo && jugador == 1;
        bot.Reiniciar();
        botNuma.Reiniciar();
        numa.ordenBot = lumo.ordenBot = Vector2.zero;
        for (int j = 0; j < 2; j++)
        {
            if (anillo[j]) EventManager.Publish(new RingClosed(j));
            anillo[j] = false;
            anilloRequiereSoltar[j] = Entrada.AnilloMantiene(j);
        }
        numa.bloqueado = lumo.bloqueado = PuzzleBloqueaJuego;
        EventManager.Publish(new CompanionModeChanged(solo));
        vista = solo ? jugador + 1 : 0;
        if (solo) Aviso(jugador == 0 ? "Juegas con Numa. El compañero mueve a Lumo." : "Juegas con Lumo. El compañero mueve a Numa.");
    }

    bool EsHumano(int j) { return !modoSolo || j == jugadorSolo; }
    readonly bool[] tutHecho = new bool[2];
    readonly float[] tCaminando = new float[2];
    bool anclaAprendida;                          // Lumo ya se ancló una vez guiado por la pista "Enter"
    bool TutorialHecho(int j) { return tutHecho[j]; }

    void ReiniciarTutorial()
    {
        for (int j = 0; j < 2; j++) { tutHecho[j] = false; tCaminando[j] = 0f; pasoTut[j] = 0; tPasoTut[j] = -10f; tFinTut[j] = -10f; }
        anclaAprendida = false;
    }

    // Paso que el tutorial está enseñando a ese jugador (null si ya terminó o lo mueve el compañero).
    string PasoTut(int j)
    {
        if (!EsHumano(j) || tutHecho[j]) return null;
        return TutId[j][Mathf.Clamp(pasoTut[j], 0, TutId[j].Length - 1)];
    }

    // ¿El tutorial deja hacer esta acción ahora? Solo la tecla que está enseñando (el anillo sigue abierto al girar y soltar).
    bool Permite(int j, string id)
    {
        string p = PasoTut(j);
        if (p == null) return true;
        if (id == "anillo" && (p == "girar" || p == "enviar")) return true;
        int k = System.Array.IndexOf(TutId[j], id);
        return k >= 0 && k <= pasoTut[j];          // la tecla de ahora y las ya aprendidas; las que faltan, aún no
    }

    bool AlgunTutorial { get { return PasoTut(0) != null || PasoTut(1) != null; } }

    // Lumo (persona) sobre un interruptor por primera vez: la pista "Enter" espera a que se ancle.
    bool LeccionAncla { get { return EsHumano(1) && tutHecho[1] && !anclaAprendida && lumo != null && !lumo.anclado
                                     && lumo.interruptorActual != null && !lumo.interruptorActual.bloqueado && lumo.EnSuelo && !PuzzleBloqueaJuego; } }

    // Si el paso actual del tutorial de ese jugador es "id", avanza al siguiente.
    void MarcarTutorial(int j, string id)
    {
        if (j < 0 || j > 1 || TutorialHecho(j) || !EsHumano(j)) return;
        if (pasoTut[j] >= TutId[j].Length || TutId[j][pasoTut[j]] != id) return;
        pasoTut[j]++;
        tPasoTut[j] = Time.unscaledTime;
        if (pasoTut[j] >= TutId[j].Length)
        {
            tutHecho[j] = true;
            tFinTut[j] = Time.unscaledTime;
            AudioManager.Efecto("recogerSello");
        }
    }

    // Pista mágica del tutorial: la tecla flota sobre el personaje con un resplandor y destellos, y se "aprieta"
    // sola de vez en cuando para mostrar qué hacer. Al acertar estalla en destellos. Sin cajas ni frases largas.
    void DibujarTutorial(int j, Rect r, float s)
    {
        float T = Time.unscaledTime;
        Vector2 c = anillo[j] ? new Vector2(r.center.x, r.yMax - 110f * s) : SobreCabeza(j, r, s);
        float desde = T - tPasoTut[j];
        if (desde >= 0f && desde < 0.8f) Estallido(posPista[j], desde / 0.8f, s);
        if (TutorialHecho(j))
        {
            float tf = T - tFinTut[j];
            if (tf < 0f || tf > 2.6f) return;
            float af = Estilo.Suave(tf / 0.3f) * (1f - Estilo.Suave((tf - 2f) / 0.6f));
            TextoMagico(new Rect(c.x - 200f * s, c.y - 30f * s - tf * 12f * s, 400f * s, 50f * s), "¡Ya sabes!", 34f * s, j == 1, af);
            return;
        }
        int paso = Mathf.Clamp(pasoTut[j], 0, TutId[j].Length - 1);
        posPista[j] = c;
        string id = TutId[j][paso];
        Texture2D icono = id == "anillo" || id == "girar" || id == "enviar" ? Arte.Tex("rueda") : id == "diario" ? Arte.Tex("diario_cerrado") : null;
        float a = Estilo.Suave((T - tPasoTut[j] - 0.35f) / 0.5f);
        PistaMagica(c, TeclaTut(j, paso), TutPalabra[j][paso], icono, j == 1, a, s);
    }

    // Tecla(s) que flotan con resplandor dorado, destellos que giran y una palabra suave debajo.
    void PistaMagica(Vector2 c, string teclas, string palabra, Texture2D icono, bool noche, float a, float s)
    {
        if (a <= 0.01f) return;
        float T = Time.unscaledTime;
        float mov = reducirMov ? 0.2f : 1f;
        c.y += Mathf.Sin(T * 2.2f) * 4f * s * mov;
        string[] ks = teclas.Split('|');
        float lado = 46f * s, sep = 10f * s;
        float anchoK = ks.Length * lado + (ks.Length - 1) * sep;
        float anchoIcono = icono != null ? lado * 1.1f + sep : 0f;
        float total = anchoK + anchoIcono;
        // resplandor
        float late = 0.5f + 0.5f * Mathf.Sin(T * 3f);
        float gw = total + 120f * s, gh = lado + 90f * s;
        GUI.color = new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, (0.35f + 0.2f * late) * a);
        GUI.DrawTexture(new Rect(c.x - gw / 2f, c.y - gh / 2f, gw, gh), Arte.BrilloSuave);
        // icono (rueda de tarjetas o diario)
        float x = c.x - total / 2f;
        if (icono != null)
        {
            GUI.color = new Color(1f, 1f, 1f, a);
            float ih = lado * 1.1f;
            GUI.DrawTexture(new Rect(x, c.y - ih / 2f, ih, ih), icono, ScaleMode.ScaleToFit, true);
            x += anchoIcono;
        }
        // teclas: cada 1,4 s se "aprietan" para enseñar el gesto
        float ciclo = Mathf.Repeat(T, 1.4f);
        float aprieta = ciclo < 0.18f ? Mathf.Sin(ciclo / 0.18f * Mathf.PI) : 0f;
        for (int i = 0; i < ks.Length; i++)
        {
            float w = Mathf.Max(lado, Estilo.AnchoTecla(ks[i], lado));
            Rect rk = new Rect(x, c.y - lado / 2f + aprieta * 4f * s * mov, w, lado);
            Estilo.Tecla(rk, ks[i], s, true, a);
            x += w + sep;
        }
        // destellos que giran alrededor
        Texture2D chispa = Arte.Tex("destellos");
        if (chispa != null)
            for (int i = 0; i < 5; i++)
            {
                float ang = T * 1.1f * mov + i * Mathf.PI * 2f / 5f;
                Vector2 p = c + new Vector2(Mathf.Cos(ang) * (total * 0.5f + 34f * s), Mathf.Sin(ang) * (lado * 0.5f + 26f * s));
                float tam = (14f + 6f * Mathf.Sin(T * 5f + i)) * s;
                GUI.color = new Color(1f, 1f, 1f, 0.9f * a);
                GUI.DrawTexture(new Rect(p.x - tam / 2f, p.y - tam / 2f, tam, tam), chispa, ScaleMode.ScaleToFit, true);
            }
        GUI.color = Color.white;
        // palabra
        if (!string.IsNullOrEmpty(palabra))
            TextoMagico(new Rect(c.x - 150f * s, c.y + lado / 2f + 6f * s, 300f * s, 30f * s), palabra, 20f * s, noche, a);
    }

    // Texto con sombra suave, sin caja: dorado en el Reverso (noche), tinta en el Anverso (papel).
    void TextoMagico(Rect r, string texto, float tam, bool noche, float a)
    {
        if (estEleSub == null) { estEleSub = new GUIStyle(estCentro) { wordWrap = true, richText = true, fontStyle = FontStyle.Italic }; }
        int previo = estEleSub.fontSize;
        Color previoC = estEleSub.normal.textColor;
        estEleSub.fontSize = Mathf.RoundToInt(tam);
        float o = Mathf.Max(1f, tam * 0.06f);
        estEleSub.normal.textColor = noche ? new Color(0f, 0f, 0.1f, 0.6f * a) : new Color(1f, 1f, 1f, 0.8f * a);
        GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), texto, estEleSub);
        Color t = noche ? Estilo.Oro : Estilo.Tinta; t.a = a;
        estEleSub.normal.textColor = t;
        GUI.Label(r, texto, estEleSub);
        estEleSub.fontSize = previo;
        estEleSub.normal.textColor = previoC;
    }

    // Letra mágica para títulos y nombres: halo de luz detrás, contorno de tinta, relleno dorado (o tinta con brillo
    // dorado en el Anverso claro) y dos destellos que titilan en los extremos. Se lee sobre cualquier fondo.
    GUIStyle estTituloMagico;
    void TituloMagico(Rect r, string texto, float tam, bool noche, float a, TextAnchor alin)
    {
        if (estTituloMagico == null) estTituloMagico = new GUIStyle(estCentro) { wordWrap = false, richText = false, fontStyle = FontStyle.BoldAndItalic };
        estTituloMagico.fontSize = Mathf.RoundToInt(tam);
        estTituloMagico.alignment = alin;
        Vector2 t = estTituloMagico.CalcSize(new GUIContent(texto));
        float x0 = alin == TextAnchor.MiddleLeft ? r.x : alin == TextAnchor.MiddleRight ? r.xMax - t.x : r.center.x - t.x / 2f;
        Rect caja = new Rect(x0, r.center.y - t.y / 2f, t.x, t.y);
        Color luz = noche ? Arte.Menta : Estilo.Oro;
        GUI.color = new Color(0f, 0f, 0f, 0.35f * a);
        GUI.DrawTexture(new Rect(caja.x - tam * 0.9f, caja.y - tam * 0.5f, caja.width + tam * 1.8f, caja.height + tam), Arte.BrilloSuave, ScaleMode.StretchToFill, true);
        GUI.color = new Color(luz.r, luz.g, luz.b, (0.22f + 0.08f * Mathf.Sin(Time.unscaledTime * 2.4f)) * a);
        GUI.DrawTexture(new Rect(caja.x - tam * 0.6f, caja.y - tam * 0.3f, caja.width + tam * 1.2f, caja.height + tam * 0.6f), Arte.BrilloSuave, ScaleMode.StretchToFill, true);
        GUI.color = Color.white;
        Color borde = noche ? new Color(0.05f, 0.04f, 0.14f, 0.95f * a) : new Color(1f, 0.97f, 0.88f, 0.95f * a);
        Color relleno = noche ? new Color(1f, 0.86f, 0.45f, a) : new Color(0.24f, 0.16f, 0.32f, a);
        float o = Mathf.Max(1.5f, tam * 0.07f);
        estTituloMagico.normal.textColor = borde;
        for (int i = 0; i < 8; i++)
        {
            float ang = i * Mathf.PI / 4f;
            GUI.Label(new Rect(caja.x + Mathf.Cos(ang) * o, caja.y + Mathf.Sin(ang) * o, caja.width + 4f, caja.height), texto, estTituloMagico);
        }
        estTituloMagico.normal.textColor = relleno;
        GUI.Label(new Rect(caja.x, caja.y, caja.width + 4f, caja.height), texto, estTituloMagico);
        if (!reducirMov)
            for (int k = 0; k < 2; k++)
            {
                float tw = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.2f + k * 1.7f));
                Vector2 c = new Vector2(k == 0 ? caja.x - tam * 0.35f : caja.xMax + tam * 0.35f, caja.y + caja.height * (k == 0 ? 0.3f : 0.65f));
                Estilo.Rombo(c, tam * (0.12f + 0.12f * tw), new Color(luz.r, luz.g, luz.b, (0.4f + 0.6f * tw) * a));
            }
    }

    // Pergamino enrollado (UI/pergamino, el mismo de los carteles de la pausa): se estira solo por el centro y los rollos
    // de las puntas conservan su forma. Las piezas van a píxeles enteros para que no se note la unión.
    void Pergamino(Rect r, float a)
    {
        Texture2D t = Arte.Tex("UI/pergamino");
        if (t == null) { Estilo.Pergamino(r, r.height / 50f, a); return; }
        const float corte = 0.36f;                                                       // ancho de cada punta en la textura
        float punta = Mathf.Min(r.height * corte * t.width / t.height, r.width * 0.5f);
        float x0 = Mathf.Round(r.x), x1 = Mathf.Round(r.x + punta), x2 = Mathf.Round(r.xMax - punta), x3 = Mathf.Round(r.xMax);
        GUI.color = new Color(0f, 0f, 0f, 0.3f * a);                                     // sombrita suave debajo
        GUI.DrawTexture(new Rect(r.x, r.y + r.height * 0.16f, r.width, r.height), Arte.BrilloSuave, ScaleMode.StretchToFill, true);
        GUI.color = new Color(1f, 1f, 1f, a);
        GUI.DrawTextureWithTexCoords(new Rect(x0, r.y, x1 - x0, r.height), t, new Rect(0f, 0f, corte, 1f), true);
        if (x2 > x1) GUI.DrawTextureWithTexCoords(new Rect(x1, r.y, x2 - x1, r.height), t, new Rect(corte, 0f, 1f - 2f * corte, 1f), true);
        GUI.DrawTextureWithTexCoords(new Rect(x2, r.y, x3 - x2, r.height), t, new Rect(1f - corte, 0f, corte, 1f), true);
        GUI.color = Color.white;
    }

    // Texto sobre un pergamino. El letrero se ajusta al texto (nunca al revés): una línea si cabe y, si no, dos con el
    // pergamino más alto; la letra solo se achica como último recurso. alin: a la izquierda o centrado en 'area'.
    // area.height es el alto con una línea. Devuelve el rectángulo que ocupó.
    GUIStyle estLetrero;
    Rect TextoEnCinta(Rect area, string texto, float tamMax, float a, TextAnchor alin = TextAnchor.MiddleCenter, bool crecerArriba = false)
    {
        if (a <= 0.01f) return area;
        if (estLetrero == null) estLetrero = new GUIStyle(estPagTit) { clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0) };
        GUIContent g = new GUIContent(texto);
        estLetrero.wordWrap = false;
        estLetrero.fontSize = Mathf.RoundToInt(tamMax);
        float h = area.height, margen = h * 0.9f, ancho = estLetrero.CalcSize(g).x + 2f;
        if (ancho > area.width - 2f * margen)
        {
            estLetrero.wordWrap = true;
            float una = estLetrero.CalcHeight(new GUIContent("A"), 1000f);
            h = Mathf.Max(h, una * 2f / 0.54f);
            margen = h * 0.8f;
            float hueco = area.width - 2f * margen;
            while (estLetrero.fontSize > 9 && estLetrero.CalcHeight(g, hueco) > h * 0.56f) estLetrero.fontSize--;
            // dos líneas parejas: el ancho justo para que siga cabiendo en dos
            float alto = estLetrero.CalcHeight(g, hueco);
            while (hueco > h * 2f && estLetrero.CalcHeight(g, hueco - 8f) <= alto) hueco -= 8f;
            ancho = hueco;
        }
        float w = Mathf.Max(ancho + 2f * margen, h * 2.6f);
        Rect cr = new Rect(alin == TextAnchor.MiddleLeft ? area.x : area.center.x - w / 2f, crecerArriba ? area.yMax - h : area.y, w, h);
        Pergamino(cr, a);
        estLetrero.normal.textColor = new Color(0.31f, 0.16f, 0.09f, a);                  // la tinta marrón de los carteles
        GUI.Label(new Rect(cr.center.x - ancho / 2f, cr.y, ancho, h * (estLetrero.wordWrap ? 0.9f : 0.96f)), g, estLetrero);     // el pergamino cuelga: su centro queda algo arriba
        return cr;
    }

    // Lluvia de destellos que salen en todas direcciones (al acertar un paso del tutorial).
    void Estallido(Vector2 c, float t, float s)
    {
        Texture2D chispa = Arte.Tex("destellos");
        if (chispa == null) return;
        float a = 1f - Estilo.Suave(t);
        for (int i = 0; i < 10; i++)
        {
            float ang = i * Mathf.PI * 2f / 10f + 0.3f;
            float d = Mathf.Lerp(20f, 110f, Estilo.Suave(t)) * s;
            Vector2 p = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.7f) * d;
            float tam = (22f - 10f * t) * s;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(new Rect(p.x - tam / 2f, p.y - tam / 2f, tam, tam), chispa, ScaleMode.ScaleToFit, true);
        }
        GUI.color = Color.white;
    }

    // Punto de la pantalla justo encima de la cabeza del personaje j (dentro de su vista).
    Vector2 SobreCabeza(int j, Rect r, float s)
    {
        Personaje p = j == 0 ? numa : lumo;
        Camera cam = j == 0 ? camA : camR;
        Vector3 sp = cam.WorldToScreenPoint(p.transform.position + new Vector3(0f, p.altoCapsula * 0.5f + 1.2f, 0f));
        Vector2 g = new Vector2(sp.x, Screen.height - sp.y);
        g.x = Mathf.Clamp(g.x, r.x + 130f * s, r.xMax - 130f * s);
        g.y = Mathf.Clamp(g.y, r.y + 90f * s, r.yMax - 130f * s);
        return g;
    }

    // Máscara con forma de nube (16:9): un cuerpo alargado y bolitas arriba, abajo y a los lados, con borde suave.
    static Texture2D MascaraNube
    {
        get
        {
            if (mascaraNube != null) return mascaraNube;
            const int w = 320, h = 180;
            float ax = 16f / 9f;
            Vector3[] bolas = {
                new Vector3(0.42f, 0.40f, 0.22f), new Vector3(0.72f, 0.30f, 0.27f), new Vector3(1.06f, 0.30f, 0.26f), new Vector3(1.34f, 0.42f, 0.22f),
                new Vector3(0.38f, 0.66f, 0.20f), new Vector3(0.68f, 0.72f, 0.22f), new Vector3(1.02f, 0.73f, 0.22f), new Vector3(1.34f, 0.66f, 0.20f),
                new Vector3(0.22f, 0.53f, 0.17f), new Vector3(1.56f, 0.53f, 0.17f) };
            const float borde = 0.06f;
            mascaraNube = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w * ax, v = (y + 0.5f) / h;
                    // cuerpo central (elipse)
                    float ex = (u - ax * 0.5f) / 0.62f, ey = (v - 0.52f) / 0.28f;
                    float d = (Mathf.Sqrt(ex * ex + ey * ey) - 1f) * 0.28f;
                    foreach (Vector3 b in bolas)
                        d = Mathf.Min(d, Vector2.Distance(new Vector2(u, v), new Vector2(b.x, b.y)) - b.z);
                    float a = Mathf.Clamp01(-d / borde);
                    px[y * w + x] = new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
                }
            mascaraNube.SetPixels(px);
            mascaraNube.Apply();
            return mascaraNube;
        }
    }

    // Dentro del nivel (Tab o la pausa): ¿con qué personaje jugar solo? El modo inicial se elige en la sala.
    void AbrirEleccion()
    {
        eligiendo = true;
        eleccion = modoSolo ? jugadorSolo : 0;
        clicEleccion = -1;
        tEleccion = Time.unscaledTime;
        ratonEleccion = new Vector2(-1f, -1f);
        brilloEleccion[0] = brilloEleccion[1] = 0f;
        Time.timeScale = 0f;
        AudioManager.Efecto("mensaje");
    }

    void CerrarEleccion()
    {
        eligiendo = false;
        Time.timeScale = verDiario ? 0f : 1f;
    }

    // Mientras la ventana está abierta: A/D o flechas eligen, Enter o clic confirman, Esc la cierra.
    bool ManejarEleccion()
    {
        if (!eligiendo) return false;
        if (fase != Fase.Nivel1 || numa == null || reiniciando) { CerrarEleccion(); return false; }
        int clic = clicEleccion;
        clicEleccion = -1;
        int g = Entrada.Girar(0) + Entrada.Girar(1);
        if (g != 0 && eleccion != (g < 0 ? 0 : 1)) { eleccion = g < 0 ? 0 : 1; tGiroEleccion = Time.unscaledTime; }
        if (clic == 0 || clic == 1) { eleccion = clic; ConfirmarEleccion(); }
        else if (Time.unscaledTime - tEleccion > 0.2f && Entrada.Avanzar()) ConfirmarEleccion();
        else if (clic == 2 || (modoSolo && Entrada.AlternarSolo()))
        {
            CerrarEleccion();
            CambiarModo(false, 0);
            Aviso("Juegan en pareja: cada uno con su personaje.");
        }
        else if (Entrada.Menu() || Entrada.AlternarSolo()) CerrarEleccion();
        return true;
    }

    void ConfirmarEleccion()
    {
        CerrarEleccion();
        CambiarModo(true, eleccion);
        Personaje p = eleccion == 0 ? numa : lumo;
        Destello(p.transform.position + new Vector3(0f, 0.9f, 0f), eleccion == 0 ? "destellos" : "lumo_destellos", 2.6f);
        AudioManager.Efecto("recogerSello");
    }

    // Ventana mágica: velo de noche con polvo dorado que sube, dos tarjetas (Numa en papel claro, Lumo en tinta
    // oscura) que flotan; la elegida crece, brilla y la rodean destellos.
    void GUIEleccion(Rect todo, float s)
    {
        float W = todo.width, H = todo.height;
        float T = Time.unscaledTime, t = T - tEleccion;
        float a = Estilo.Suave(t / 0.35f);
        Event ev = Event.current;
        if (estEleTit == null)
        {
            estEleTit = new GUIStyle(estPagTit) { wordWrap = true, richText = true };
            estEleSub = new GUIStyle(estCentro) { wordWrap = true, richText = true, fontStyle = FontStyle.Italic };
            estEleNombre = new GUIStyle(estPagTit) { richText = true };
            estEleTxt = new GUIStyle(estPag) { wordWrap = true, richText = true };
        }
        estEleTit.fontSize = Mathf.RoundToInt(42f * s);
        estEleSub.fontSize = Mathf.RoundToInt(19f * s);
        estEleNombre.fontSize = Mathf.RoundToInt(34f * s);
        estEleTxt.fontSize = Mathf.RoundToInt(16f * s);

        GUI.color = new Color(Estilo.Noche.r, Estilo.Noche.g, Estilo.Noche.b, 0.82f * a);
        GUI.DrawTexture(todo, Texture2D.whiteTexture);

        // polvo mágico que sube despacio
        PolvoMagico(todo, a, s);
        Texture2D chispa = Arte.Tex("destellos");
        float mov = reducirMov ? 0.15f : 1f;

        // título
        float cw = Mathf.Min(W * 0.3f, 320f * s), ch = Mathf.Min(cw * 1.42f, H * 0.5f);
        float bloque = 116f * s + ch + 150f * s;                              // título + tarjetas + pie
        float yTit = Mathf.Max(H * 0.05f, (H - bloque) * 0.5f) + (1f - a) * 20f * s;
        estEleTit.normal.textColor = new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, a);
        GUI.Label(new Rect(0f, yTit, W, 56f * s), "Elige tu personaje", estEleTit);
        Estilo.Separador(new Vector2(W * 0.5f, yTit + 60f * s), Mathf.Min(W * 0.4f, 360f * s), s, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.8f * a));
        Txt(new Rect(W * 0.1f, yTit + 68f * s, W * 0.8f, 30f * s), "¿Con quién quieres vivir la aventura? La magia guiará al otro.", estEleSub, a);

        // tarjetas
        float sep = Mathf.Min(W * 0.06f, 70f * s);
        float x0 = W * 0.5f - cw - sep * 0.5f, yC = yTit + 116f * s;
        string[] nombres = NombreSala;
        string[] mundos = { "Anverso · la cara clara de la hoja", "Reverso · la cara oscura de la hoja" };
        string[] dones = { "Camina y pide a Lumo el símbolo de cada hueco.", "Salta entre islas y se ancla en los interruptores." };
        string[] retratos = { "Retratos/numa_retrato", "Retratos/lumo_retrato" };
        for (int k = 0; k < 2; k++)
        {
            Rect baseR = new Rect(x0 + k * (cw + sep), yC, cw, ch);
            bool encima = baseR.Contains(ev.mousePosition);
            if (encima && ev.type == EventType.Repaint && ev.mousePosition != ratonEleccion && eleccion != k) { eleccion = k; tGiroEleccion = T; }
            if (ev.type == EventType.Repaint)
                brilloEleccion[k] = Mathf.MoveTowards(brilloEleccion[k], eleccion == k ? 1f : 0f, Time.unscaledDeltaTime / 0.18f);
            float e = Estilo.Suave(brilloEleccion[k]);
            float ak = Estilo.Suave((t - 0.1f - 0.12f * k) / 0.4f);           // entran una tras otra
            float salto = (eleccion == k) ? 1f + 0.05f * Mathf.Clamp01(1f - (T - tGiroEleccion) / 0.25f) : 1f;
            float esc = (1f + 0.07f * e) * salto;
            float flota = Mathf.Sin(T * 2f + k * 1.7f) * 5f * s * mov * (0.4f + 0.6f * e);
            Rect r = new Rect(baseR.center.x - cw * esc / 2f, baseR.center.y - ch * esc / 2f + flota + (1f - ak) * 40f * s, cw * esc, ch * esc);
            Color acento = k == 0 ? Estilo.Oro : Arte.Menta;

            // halo que late detrás de la elegida
            if (e > 0.01f)
            {
                float late = 0.75f + 0.25f * Mathf.Sin(T * 4f);
                float hw = r.width * 1.5f, hh = r.height * 1.3f;
                GUI.color = new Color(acento.r, acento.g, acento.b, 0.28f * e * late * ak);
                GUI.DrawTexture(new Rect(r.center.x - hw / 2f, r.center.y - hh / 2f, hw, hh), Arte.Circulo.texture, ScaleMode.StretchToFill, true);
            }

            // cuerpo de la tarjeta
            if (k == 0) Estilo.Pergamino(r, s, ak);
            else
            {
                Estilo.Redondeado(new Rect(r.x + 4f * s, r.y + 7f * s, r.width, r.height), new Color(0f, 0f, 0f, 0.35f * ak), 16f * s);
                Estilo.Redondeado(r, new Color(0.16f, 0.15f, 0.36f, 0.98f * ak), 16f * s);
                Estilo.Redondeado(r, new Color(Arte.Menta.r, Arte.Menta.g, Arte.Menta.b, 0.6f * ak), 16f * s, 2f * s);
                Rect dentro = new Rect(r.x + 6f * s, r.y + 6f * s, r.width - 12f * s, r.height - 12f * s);
                Estilo.Redondeado(dentro, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.6f * ak), 11f * s, Mathf.Max(1f, s));
            }
            if (e > 0.01f)
                Estilo.Redondeado(new Rect(r.x - 3f * s, r.y - 3f * s, r.width + 6f * s, r.height + 6f * s), new Color(acento.r, acento.g, acento.b, e * ak), 18f * s, 3f * s);

            // retrato
            Rect ri = new Rect(r.x + r.width * 0.15f, r.y + r.height * 0.06f, r.width * 0.7f, r.height * 0.42f);
            Texture2D img = Arte.Tex(retratos[k]);
            if (img != null)
            {
                GUI.color = new Color(1f, 1f, 1f, ak);
                GUI.DrawTexture(new Rect(ri.x, ri.y - 6f * s * e * mov * Mathf.Abs(Mathf.Sin(T * 3f)), ri.width, ri.height), img, ScaleMode.ScaleToFit, true);
            }

            // textos
            Color tinta = k == 0 ? Estilo.Tinta : Estilo.TextoClaro;
            estEleNombre.normal.textColor = k == 0 ? Estilo.Tinta : Estilo.Oro;
            estEleTxt.normal.textColor = tinta;
            float yt = ri.yMax + 4f * s;
            Txt(new Rect(r.x, yt, r.width, 42f * s), nombres[k], estEleNombre, ak);
            Txt(new Rect(r.x + 14f * s, yt + 40f * s, r.width - 28f * s, 24f * s), "<i>" + mundos[k] + "</i>", estEleTxt, ak);
            Txt(new Rect(r.x + 18f * s, yt + 64f * s, r.width - 36f * s, 44f * s), dones[k], estEleTxt, ak);
            float yk = Mathf.Min(yt + 114f * s, r.yMax - 68f * s);
            float alto = 22f * s;
            if (k == 0)
            {
                Estilo.AtajosCentrados(new Rect(r.x, yk, r.width, alto), alto, s, false, new[] { Entrada.Caminar(0), "caminar" }, -1, ak);
                Estilo.AtajosCentrados(new Rect(r.x, yk + alto + 8f * s, r.width, alto), alto, s, false, new[] { "Q", "tarjetas" }, -1, ak);
            }
            else
            {
                Estilo.AtajosCentrados(new Rect(r.x, yk, r.width, alto), alto, s, true, new[] { Entrada.Caminar(1), "caminar", Entrada.Nombre(1, Entrada.Accion.Saltar), "saltar" }, -1, ak);
                Estilo.AtajosCentrados(new Rect(r.x, yk + alto + 8f * s, r.width, alto), alto, s, true, new[] { Entrada.Nombre(1, Entrada.Accion.Anclar), "anclarse", Entrada.Nombre(1, Entrada.Accion.Tarjetas), "tarjetas" }, -1, ak);
            }

            // la que no está elegida se apaga un poco
            if (e < 0.99f)
                Estilo.Redondeado(r, new Color(Estilo.Noche.r, Estilo.Noche.g, Estilo.Noche.b, 0.4f * (1f - e) * ak), 16f * s);

            // destellos que giran alrededor de la elegida
            if (e > 0.01f && chispa != null)
                for (int i = 0; i < 6; i++)
                {
                    float ang = T * 0.9f * mov + i * Mathf.PI * 2f / 6f;
                    Vector2 c = r.center + new Vector2(Mathf.Cos(ang) * r.width * 0.58f, Mathf.Sin(ang) * r.height * 0.54f);
                    float tam = (18f + 8f * Mathf.Sin(T * 5f + i)) * s;
                    GUI.color = new Color(1f, 1f, 1f, e * ak * 0.9f);
                    GUI.DrawTexture(new Rect(c.x - tam / 2f, c.y - tam / 2f, tam, tam), chispa, ScaleMode.ScaleToFit, true);
                }
            GUI.color = Color.white;

            if (ev.type == EventType.MouseDown && ev.button == 0 && encima) { clicEleccion = k; ev.Use(); }
        }

        if (ev.type == EventType.Repaint) ratonEleccion = ev.mousePosition;

        // pie: qué pasará y cómo elegir
        float yp = yC + ch * 1.07f + 18f * s;
        string pie = "Jugarás con <b>" + nombres[eleccion] + "</b> · un compañero mágico moverá a <b>" + nombres[1 - eleccion] + "</b>, y lo verás en una nube.";
        Txt(new Rect(W * 0.1f, yp, W * 0.8f, 28f * s), pie, estEleSub, a);
        Estilo.AtajosCentrados(new Rect(0f, yp + 38f * s, W, 30f * s), 28f * s, s, true,
            new[] { "←|→", "elegir", "Enter", "¡a jugar!", "Esc", "volver" }, 1, a);
        if (modoSolo && Boton(new Rect(W * 0.5f - 130f * s, yp + 80f * s, 260f * s, 40f * s), "Tab", "Jugar en pareja", s, true))
            clicEleccion = 2;
    }

    void ActualizarAnillo(int j)
    {
        Personaje p = (j == 0) ? numa : lumo;
        bool mantiene = Entrada.AnilloMantiene(j);
        bool puzzle = PuzzleBloqueaJuego;
        if (!mantiene) anilloRequiereSoltar[j] = false;
        if (puzzle && !puzzlePuerta.PuedeEnviar(j))
        {
            if (anillo[j]) EventManager.Publish(new RingClosed(j));
            anillo[j] = false;
            if (mantiene) anilloRequiereSoltar[j] = true;
            p.bloqueado = true;
            return;
        }
        bool confirmacion = puzzle && puzzlePuerta.EnConfirmacion;
        if (mantiene && !anilloRequiereSoltar[j])
        {
            if (!anillo[j]) { anillo[j] = true; sel[j] = confirmacion ? 5 : SiguienteElegible(j, -1, 1); EventManager.Publish(new RingOpened(j)); }
            if (confirmacion && sel[j] != 5 && sel[j] != 6) sel[j] = 5;
            if (!confirmacion && !Elegible(j, sel[j])) sel[j] = SiguienteElegible(j, sel[j], 1);
            int g = Entrada.Girar(j);
            if (g != 0)
            {
                sel[j] = confirmacion ? (sel[j] == 5 ? 6 : 5) : SiguienteElegible(j, sel[j], g);
                tGiro[j] = Time.unscaledTime;
                MarcarTutorial(j, "girar");
            }
        }
        else if (anillo[j] && !mantiene)
        {
            anillo[j] = false;
            EventManager.Publish(new RingClosed(j));
            if (PasoTut(j) == "girar") pasoTut[j] = System.Array.IndexOf(TutId[j], "anillo");   // aún no giró: otra vez
            else Enviar(j, sel[j]);
        }
        p.bloqueado = anillo[j] || puzzle;
    }

    // En la prueba del símbolo ausente, las tarjetas de tu propia puerta no pueden ser la respuesta: no se eligen.
    bool Elegible(int j, int carta)
    {
        return true;   // todas se pueden elegir: pensar cuál falta es parte del reto (el acertijo valida la respuesta)
    }

    int SiguienteElegible(int j, int desde, int paso)
    {
        int d = paso >= 0 ? 1 : -1;
        int c = desde;
        for (int i = 0; i < 7; i++)
        {
            c = (c + d + 7) % 7;
            if (Elegible(j, c)) return c;
        }
        return Mathf.Clamp(desde, 0, 6);
    }

    // Recuerda el último punto firme y, si alguien cae al vacío, lo devuelve ahí sin castigo.
    void Recolocar(Personaje p, float ox)
    {
        if (nivelActual > 1) { RecolocarExtra(p, ox); return; }
        float lx = p.transform.position.x - ox;
        bool firme = (lx < IzqB - 0.6f) || (lx > MedA + 0.6f && lx < MedB - 0.6f) || (lx > DerA + 0.6f && lx < DerB - 0.6f) || (lx > Der2A + 0.6f);
        bool enCharco = lx > CharcoA - 0.9f && lx < CharcoB + 0.9f;                 // el punto seguro nunca es junto al charco
        if (p.EnSuelo && !p.anclado && firme && !enCharco && p.transform.position.y < 1f) p.ultimoSeguro = new Vector2(p.transform.position.x, p.transform.position.y + 0.05f);
        if (p.transform.position.y < -6f)
        {
            p.Teletransportar(p.ultimoSeguro);
            EventManager.Publish(new PlayerRespawned(p.jugador, 0));
        }
    }

    void ActualizarColor()
    {
        if (nivelActual > 1) { ActualizarColorExtra(); return; }
        if (completado) colorT = Mathf.MoveTowards(colorT, 1f, Time.deltaTime / 2.5f);
        // El Anverso recupera el color; el Reverso conserva su paleta índigo pero gana luz
        if (fondoAColor != null) fondoAColor.color = new Color(1f, 1f, 1f, colorT);
        if (fondoAColor2 != null) fondoAColor2.color = new Color(1f, 1f, 1f, colorT);
        if (fondoRSr != null) fondoRSr.color = Color.Lerp(new Color(0.82f, 0.82f, 0.9f, 1f), Color.white, colorT);
        if (fondoRSr2 != null) fondoRSr2.color = fondoRSr.color;
        if (nubeSr != null)
        {
            Color c = nubeSr.color;
            float objetivo = (1f - colorT) * (PuenteCirculoHecho ? 0.4f : 1f);      // con el puente hecho, la niebla se abre
            c.a = Mathf.MoveTowards(c.a, objetivo, Time.deltaTime * 0.8f);
            nubeSr.color = c;
            nubeSr.transform.position = nubePos + new Vector3(0.9f * colorT, 0.7f * colorT, 0f);
            nubeSr.transform.localScale = Vector3.one * (1f + 0.35f * colorT);
        }
        if (nubeSr2 != null) nubeSr2.color = new Color(1f, 1f, 1f, 1f - colorT);
        if (barreraNube != null) barreraNube.enabled = !completado && !PuenteCirculoHecho;
    }

    // Burbuja del compañero (solo en modo individual): una ventanita en la esquina con el mundo del personaje
    // que mueve el juego. No se muestra durante el acertijo de la puerta (ahí cada uno solo ve su puerta).
    bool BurbujaVisible { get { return modoSolo && vista == jugadorSolo + 1 && !PuzzleBloqueaJuego && !completado && !verDiario && numa != null; } }

    // Rectángulo de la burbuja en coordenadas de pantalla de OnGUI (origen arriba a la izquierda),
    // arriba a la derecha, como una nubecita; los mensajes del compañero quedan debajo.
    static Rect RectBurbuja()
    {
        float W = Screen.width, H = Screen.height;
        float s = Mathf.Clamp(H / 720f, 0.6f, 2f);
        float w2 = Mathf.Min(W * 0.3f, 340f * s), h2 = w2 * 9f / 16f;
        return new Rect(W - w2 - 16f * s, 10f * s, w2, h2);
    }

    void ActualizarCamaras()
    {
        camA.cullingMask = maskA;
        camR.cullingMask = maskR;
        camA.backgroundColor = Arte.Crema;
        camA.targetTexture = null; camR.targetTexture = null;
        camA.orthographicSize = ZoomNivel(camA); camR.orthographicSize = ZoomNivel(camR);
        if (BurbujaVisible)
        {
            // la cámara de la persona ocupa toda la pantalla; la del compañero pinta en una textura que
            // OnGUI muestra recortada con forma de nube (un poco más cerca, para ver bien al compañero)
            Camera propia = jugadorSolo == 0 ? camA : camR, otra = jugadorSolo == 0 ? camR : camA;
            if (rtNube == null) { rtNube = new RenderTexture(640, 360, 16); rtNube.Create(); }
            propia.enabled = true; otra.enabled = true;
            propia.rect = new Rect(0f, 0f, 1f, 1f);
            otra.rect = new Rect(0f, 0f, 1f, 1f);
            otra.targetTexture = rtNube;
            otra.orthographicSize = 3.2f;
        }
        else if (vista == 0)
        {
            camA.enabled = true; camR.enabled = true;
            camA.rect = new Rect(0f, 0f, 0.5f, 1f);
            camR.rect = new Rect(0.5f, 0f, 0.5f, 1f);
        }
        else if (vista == 1)
        {
            camA.enabled = true; camR.enabled = false;
            camA.rect = new Rect(0f, 0f, 1f, 1f);
        }
        else
        {
            camA.enabled = false; camR.enabled = true;
            camR.rect = new Rect(0f, 0f, 1f, 1f);
        }
        Seguir(camA, numa.transform.position.x, 0f);
        Seguir(camR, lumo.transform.position.x, OFS);
        VeloContraste(0, camA); VeloContraste(1, camR);
    }

    // Alto contraste: un velo pegado a cada cámara, justo encima del fondo (-20/-19) y debajo de todo lo que se usa,
    // apaga la ilustración para que personajes, puentes, marcas y bichos resalten.
    readonly SpriteRenderer[] veloContraste = new SpriteRenderer[2];
    void VeloContraste(int i, Camera cam)
    {
        if (cam == null) return;
        if (veloContraste[i] == null)
        {
            Color tono = i == 0 ? Arte.Crema : Arte.Indigo;
            veloContraste[i] = Caja("VeloContraste" + i, Vector2.zero, new Vector2(80f, 40f), new Color(tono.r, tono.g, tono.b, 0.55f), -18);
        }
        Vector3 p = cam.transform.position;
        veloContraste[i].transform.position = new Vector3(p.x, p.y, 0f);
        veloContraste[i].enabled = altoContraste;
    }

    void Seguir(Camera cam, float x, float centro)
    {
        float mitad = cam.orthographicSize * cam.aspect;
        float min = LimIzq + mitad, max = Mathf.Max(min, LimDer - mitad);
        float objetivo = Mathf.Clamp(x - centro, min, max) + centro;
        Vector3 p = cam.transform.position;
        // nunca enseña más allá del dibujo, tampoco mientras se desliza o cambia el acercamiento
        p.x = Mathf.Clamp(Mathf.Lerp(p.x, objetivo, 1f - Mathf.Exp(-8f * Time.deltaTime)), min + centro, max + centro);
        p.y = CamYActual;
        cam.transform.position = p;
    }

    IEnumerator Reiniciar()
    {
        reiniciando = true;
        bool solo = modoSolo;                 // al empezar de nuevo se conserva el modo (1 jugador y su personaje)
        int jugador = jugadorSolo;
        LimpiarNivel();
        yield return null;
        Construir();
        if (solo) CambiarModo(true, jugador);
        reiniciando = false;
    }

    // ================================================================== interfaz
    void CrearEstilos(float s)
    {
        if (estTexto == null)
        {
            estTitulo = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            estTexto = new GUIStyle(GUI.skin.label) { wordWrap = true, alignment = TextAnchor.MiddleLeft };
            estGrande = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            estCentro = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            estPag = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Italic };
            estPagTit = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            estMarco = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold };
            estPag.normal.textColor = Arte.Carbon;
            estPagTit.normal.textColor = Arte.Carbon;
            estMarco.normal.textColor = Arte.Carbon;
            estTitulo.normal.textColor = Color.white;
            estTexto.normal.textColor = Color.white;
            estGrande.normal.textColor = Color.white;
            estCentro.normal.textColor = Color.white;

            // letra de fantasía en toda la interfaz; textos claros en tono crema, títulos dorados
            Estilo.Aplicar(estTitulo, true);
            Estilo.Aplicar(estTexto, false);
            Estilo.Aplicar(estGrande, true);
            Estilo.Aplicar(estCentro, true);
            Estilo.Aplicar(estPag, false);
            Estilo.Aplicar(estPagTit, true);
            Estilo.Aplicar(estMarco, true);
            estTitulo.normal.textColor = Estilo.Oro;
            estTexto.normal.textColor = Estilo.TextoClaro;
            estGrande.normal.textColor = Estilo.TextoClaro;
            estCentro.normal.textColor = Estilo.TextoClaro;
            estPag.normal.textColor = Estilo.Tinta;
            estPagTit.normal.textColor = Estilo.Tinta;
            estMarco.normal.textColor = Estilo.Tinta;
            estTituloSala = new GUIStyle(estPagTit) { wordWrap = true };
            estTextoSala = new GUIStyle(estPag) { wordWrap = true, alignment = TextAnchor.UpperLeft };
            estTextoSalaCentro = new GUIStyle(estPag) { wordWrap = true, alignment = TextAnchor.MiddleCenter };
            estDepuracion = new GUIStyle(GUI.skin.label) { wordWrap = true, alignment = TextAnchor.UpperLeft };
            estCentro.richText = true;
            estTextoSala.richText = true;
            estTextoSalaCentro.richText = true;
        }
        // Almendra es más estrecha que la letra de Unity: un punto más de tamaño para leerse bien
        estTitulo.fontSize = Mathf.RoundToInt(21 * s);
        estTexto.fontSize = Mathf.RoundToInt(15 * s);
        estGrande.fontSize = Mathf.RoundToInt(28 * s);
        estCentro.fontSize = Mathf.RoundToInt(16 * s);
        estPag.fontSize = Mathf.RoundToInt(15 * s);
        estPagTit.fontSize = Mathf.RoundToInt(19 * s);
        estMarco.fontSize = Mathf.RoundToInt(17 * s);
        estDepuracion.fontSize = Mathf.RoundToInt(12 * s);
    }

    void OnGUI()
    {
        float W = Screen.width, H = Screen.height;
        float s = Mathf.Clamp(H / 720f, 0.6f, 2f);
        CrearEstilos(s);
        Rect todo = new Rect(0, 0, W, H);

        switch (fase)
        {
            case Fase.Intro: GUIIntro(todo, s); break;
            case Fase.Sala:
                GUISala(todo, s);
                float th = Time.unscaledTime - tHumoSala;
                if (th < 2.2f) IntroHistoria.Humo(todo, s, 1f - Estilo.Suave(th / 2.2f), reducirMov);
                break;
            case Fase.Nivel1: GUINivel1(todo, s); break;
            case Fase.Diario: GUIDiario(todo, s); break;
            case Fase.Trans: GUITransicion(todo, s); break;
            case Fase.Narrativa: GUINarrativa(todo, s); break;
            case Fase.Final: GUIFinal(todo, s); break;
        }
        if (eligiendo && fase == Fase.Nivel1) GUIEleccion(todo, s);
        if (confirmarMenu) { if (verOpciones) GUIOpciones(todo, s); else GUIConfirmarMenu(todo, s); }
        if (confirmarSalir && fase == Fase.Sala) GUIConfirmarSalir(todo, s);
        if (verEventos) GUIEventos(todo, s);
        GUI.color = Color.white;
    }

    // F9: pantalla de desarrollo con los últimos eventos publicados, las transiciones de las máquinas de estados y los pools.
    void GUIEventos(Rect todo, float s)
    {
        Rect r = new Rect(todo.width - 420f * s, 40f * s, 410f * s, 430f * s);
        GUI.color = new Color(0f, 0f, 0f, 0.78f);
        GUI.DrawTexture(r, Arte.Cuadrado.texture);
        GUI.color = Color.white;
        string compa = !modoSolo ? "-" : jugadorSolo == 0 ? (bot != null ? "Lumo " + bot.EstadoActual : "-") : (botNuma != null ? "Numa " + botNuma.EstadoActual : "-");
        string estados = "Compañero: " + compa + "   ·   Fantasmita: " + (Fantasma != null ? Fantasma.Estado.ToString() : "-");
        string pool = "Pools: creados " + PoolService.Creados + ", reutilizados " + PoolService.Reutilizados;
        string guardado = "Guardado: " + SaveSystem.Ruta;
        GUI.Label(new Rect(r.x + 8f * s, r.y + 6f * s, r.width - 16f * s, r.height - 12f * s),
            "EVENTOS (últimos publicados)\n" + EventManager.UltimosEventos(10) +
            "\nESTADOS (últimas transiciones)\n" + Registro.Ultimas(7) +
            "\n" + estados + "\n" + pool + "\nEventos publicados: " + EventManager.TotalPublicados + "  ·  tipos con suscriptores: " + EventManager.TiposConSuscriptores +
            "\n" + guardado + "\nF9: cerrar", estDepuracion);
    }

    // Dibuja una imagen completa dentro del área, sin deformarla (con franjas si hace falta).
    Rect Foto(string nombre, Rect area, float alfa, float tinte = 1f)
    {
        Texture2D t = Arte.Tex(nombre);
        if (t == null) return area;
        float k = Mathf.Min(area.width / t.width, area.height / t.height);
        float w = t.width * k, h = t.height * k;
        Rect r = new Rect(area.x + (area.width - w) * 0.5f, area.y + (area.height - h) * 0.5f, w, h);
        GUI.color = new Color(tinte, tinte, tinte, alfa);
        GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true);
        GUI.color = Color.white;
        return r;
    }

    // Imagen que llena TODA el área (recorta lo que sobre, nunca deja franjas ni la deforma).
    Rect FotoCubrir(string nombre, Rect area, float alfa)
    {
        Texture2D t = Arte.Tex(nombre);
        if (t == null) return area;
        float k = Mathf.Max(area.width / t.width, area.height / t.height);
        float w = t.width * k, h = t.height * k;
        Rect r = new Rect(area.x + (area.width - w) * 0.5f, area.y + (area.height - h) * 0.5f, w, h);
        GUI.BeginGroup(area);
        GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.DrawTexture(new Rect(r.x - area.x, r.y - area.y, w, h), t, ScaleMode.StretchToFill, true);
        GUI.EndGroup();
        GUI.color = Color.white;
        return r;
    }

    // Texto sobre un panel de tinta de noche con borde dorado (el estilo de toda la interfaz).
    // alfa se conserva por compatibilidad: el panel siempre es legible.
    void Franja(Rect r, string texto, GUIStyle st, float alfa = 0.6f)
    {
        float s = Mathf.Clamp(Screen.height / 720f, 0.6f, 2f);
        Estilo.Panel(r, s);
        GUI.Label(new Rect(r.x + 12f * s, r.y + 2f * s, r.width - 24f * s, r.height - 4f * s), texto, st);
    }

    void GUIIntro(Rect todo, float s) { historia.Dibujar(todo, s, reducirMov); }

    // ================================================================== sala de espera (tutorial guiado)
    // Páginas de "cómo se juega". Cada línea es un párrafo, o "teclas::texto" para dibujar teclas de papel
    // (teclas separadas por '|').
    struct PaginaAyuda { public string titulo, imagen; public string[] lineas; public bool tarjetas; }
    static readonly PaginaAyuda[] Ayuda =
    {
        new PaginaAyuda { titulo = "Dos mundos, una sola hoja", imagen = "desafio_n1", lineas = new[] {
            "Numa vive en el Anverso, la cara clara de la hoja.",
            "Lumo vive en el Reverso, la cara oscura.",
            "No pueden verse ni hablarse: solo se entienden con siete tarjetas mágicas.",
            "Al llegar a sus puertas, turnen las tarjetas: primero encuentren la coincidencia y luego la única tarjeta ausente de las siete." } },
        new PaginaAyuda { titulo = "Numa, en el Anverso", imagen = "Retratos/numa_retrato", lineas = new[] {
            "[A|D]::caminar",
            "[Q]::mantén para abrir las tarjetas, elige con [A / D] y suelta",
            "[F]::mantén para ALZAR (estirarse)",
            "[S]::soplar a los bichos",
            "[C]::girar el espejo",
            "[G]::diario",
            "Numa no salta: cruza por los puentes." } },
        new PaginaAyuda { titulo = "Lumo, en el Reverso", imagen = "Retratos/lumo_retrato", lineas = new[] {
            "[←|→]::caminar",
            "[↑]::saltar",
            "[L]::mantén para abrir las tarjetas, elige con [← / →] y suelta",
            "[Enter]::anclarse o soplar a los bichos",
            "[K]::diario",
            "Lumo salta entre las plataformas." } },
        new PaginaAyuda { titulo = "Las siete tarjetas", tarjetas = true, lineas = new[] {
            "Cada tarjeta es un mensaje. Al enviarla, salta, brilla y aparece <b>¡Enviaste…!</b>",
            "Después de enviar, espera 2 segundos para la siguiente." } },
        new PaginaAyuda { titulo = "La misión", imagen = "Enemigos/fantasma_idle", lineas = new[] {
            "Numa encuentra un hueco con un símbolo y se lo pide a Lumo con una tarjeta.",
            "Lumo se ancla en el interruptor de ese símbolo… ¡y aparece el puente!",
            "La primera puerta es solo un dibujo. Para el puente roto, Lumo se ancla en el círculo hasta que la magia lo reconstruya.",
            "En la puerta de verdad, Numa envía Avanza para llamar a Lumo.",
            "[Enter]::si un fantasmita se acerca, Lumo lo ahuyenta (o envía una tarjeta)",
            "Tab::en la sala, cambiar entre 1 y 2 jugadores; en el nivel, elegir con quién jugar solo",
            "Esc::volver al menú en cualquier momento; en un nivel, «Opciones» te deja cambiar las teclas a tu gusto" } },
        new PaginaAyuda { titulo = "Los niveles 2 y 3", imagen = "Enemigos/polilla_vuela", lineas = new[] {
            "Nivel 2: se camina por los caminos y puentes del dibujo. Los puentes con nubes se abren con las marcas.",
            "Polillas y piojitos rondan el Anverso: Numa lleva la tarea pesada; Lumo descansa y salta entre sus plataformas.",
            "[S]|[Enter]::soplar: Numa ([S]) y Lumo ([Enter]) ahuyentan a los bichos que tienen delante",
            "Si un bicho te toca, tropiezas. Con un hongo GIGANTE los aplastas.",
            "Nivel 3: los dos mundos tienen bichos, erizos eléctricos y fantasmitas. ¡Los dos trabajan duro!",
            "[F]|[C]::ALZAR en las marcas altas y girar los espejos" } }
    };

    void ActualizarSala()
    {
        // "Salir del juego": Esc o el botón de arriba a la izquierda, con confirmación
        int clic = clicSalir;
        clicSalir = 0;
        if (tCerrando > 0f)
        {
            if (Time.unscaledTime - tCerrando > 1.8f) SalirDelJuego();
            return;
        }
        if (confirmarSalir)
        {
            int g = Entrada.Girar(0) + Entrada.Girar(1);
            if (g != 0) { salirSel = 1 - salirSel; AudioManager.Efecto("mensaje"); }
            if (clic == 1 || clic == 2) salirSel = clic - 1;
            if ((Entrada.Avanzar() && salirSel == 0) || clic == 1) { tCerrando = Time.unscaledTime; AudioManager.Efecto("recogerSello"); }
            else if (Entrada.Menu() || clic == 2 || (Entrada.Avanzar() && salirSel == 1)) confirmarSalir = false;
            return;
        }
        if (ActualizarSalaRed()) return;                 // escribiendo un código o un mensaje
        if (chatAbierto && Entrada.Menu()) { AlternarChat(); return; }
        if (Entrada.Menu() || clic == 1) { confirmarSalir = true; salirSel = 1; tSalirAbre = Time.unscaledTime; return; }

        switch (pasoSala)
        {
            case 0:     // bienvenida: pasa sola
                if (Time.time - tPaso > 3.4f || Entrada.Avanzar() || Entrada.Clic()) IrPaso(tutorialVisto ? 3 : 1);
                break;
            case 1:     // hasta que no pulse H, no se sigue
                if (Entrada.Ayuda()) { paginaAyuda = 0; IrPaso(2); }
                else if (Entrada.Avanzar() || Entrada.Clic()) tRecordar = Time.time;
                break;
            case 2:     // páginas de cómo se juega
                if (Entrada.Avanzar() || Entrada.Clic() || Entrada.Derecha())
                {
                    paginaAyuda++;
                    tPaso = Time.time;
                    if (paginaAyuda >= Ayuda.Length) { tutorialVisto = true; IrPaso(3); }
                }
                else if (Entrada.Izquierda() && paginaAyuda > 0) { paginaAyuda--; tPaso = Time.time; }
                else if (Entrada.Ayuda()) { tutorialVisto = true; IrPaso(3); }
                break;
            case 3:     // ajustes y comenzar
                if (Entrada.NuevaPartida())
                {
                    SaveSystem.NuevaPartida();
                    System.Array.Clear(sellos, 0, sellos.Length);
                    hayPartida = false;
                    Aviso("Partida nueva: el cuaderno vuelve a empezar.");
                }
                else if (Entrada.Ayuda()) { paginaAyuda = 0; IrPaso(2); }
                else if (!ActualizarEleccionSala() && Entrada.Avanzar()) EmpezarNivel1();
                break;
        }
    }

    // Etiqueta con transparencia (GUI.color se usa como alfa del texto).
    void Txt(Rect r, string texto, GUIStyle st, float alfa)
    {
        GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.Label(r, texto, st);
        GUI.color = Color.white;
    }

    // La ilustración de la sala, ajustada al tamaño real de la pantalla: ocupa toda la ventana,
    // de borde a borde, sin recortar nada (la ilustración es 16:9, como la mayoría de pantallas).
    Rect FotoSala(Rect todo, float s) { return FotoPantalla(FondoSala, todo, 1f); }

    // Ilustración ajustada al tamaño real de la pantalla, de borde a borde (sala de espera y final).
    Rect FotoPantalla(string nombre, Rect todo, float alfa)
    {
        Texture2D t = Arte.Tex(nombre);
        if (t == null) return todo;
        GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.DrawTexture(todo, t, ScaleMode.StretchToFill, true);
        GUI.color = Color.white;
        return todo;
    }

    // Botón que se puede pulsar con el ratón: panel con su tecla y su texto; se ilumina al pasar por encima.
    bool Boton(Rect r, string tecla, string texto, float s, bool noche)
    {
        Event ev = Event.current;
        bool encima = r.Contains(ev.mousePosition);
        if (noche) Estilo.Panel(r, s, encima ? 1f : 0.85f);
        else
        {
            Estilo.Redondeado(r, new Color(Estilo.Papel.r, Estilo.Papel.g, Estilo.Papel.b, 1f), 10f * s);
            Color b = encima ? Estilo.Oro : new Color(Estilo.Tinta.r, Estilo.Tinta.g, Estilo.Tinta.b, 0.5f);
            Estilo.Redondeado(r, b, 10f * s, (encima ? 3f : 1.5f) * s);
        }
        Estilo.AtajosCentrados(r, Mathf.Min(r.height - 14f * s, 30f * s), s, noche, new[] { tecla, texto }, encima ? 0 : -1);
        if (ev.type == EventType.MouseDown && ev.button == 0 && encima) { ev.Use(); return true; }
        return false;
    }

    // "¿Salir del juego?" (Esc o botón en la sala de espera).
    // ¿Cerrar el cuaderno? Noche con nebulosas de pintura, Numa y Lumo que se despiden flotando y dos
    // opciones que brillan. Al aceptar, el humo mágico lo cubre todo y el juego se cierra.
    void GUIConfirmarSalir(Rect todo, float s)
    {
        float W = todo.width, H = todo.height, T = Time.unscaledTime;
        float a = Estilo.Suave((T - tSalirAbre) / 0.35f);
        float mov = reducirMov ? 0.2f : 1f;
        Event ev = Event.current;
        // el mismo fondo de la pausa, apagado y grisáceo
        Texture2D fondoPausa = Arte.Tex("pausa_fondo");
        if (fondoPausa != null)
        {
            GUI.color = new Color(0.62f, 0.62f, 0.68f, a);
            GUI.DrawTexture(todo, fondoPausa, ScaleMode.ScaleAndCrop, true);
            GUI.color = new Color(0.14f, 0.14f, 0.18f, 0.55f * a);
            GUI.DrawTexture(todo, Texture2D.whiteTexture);
        }
        else
        {
            GUI.color = new Color(Estilo.Noche.r, Estilo.Noche.g, Estilo.Noche.b, 0.85f * a);
            GUI.DrawTexture(todo, Texture2D.whiteTexture);
            NebulosasPintura(todo, s, a);
        }
        PolvoMagico(todo, a, s);

        float y0 = H * 0.16f + (1f - a) * 18f * s;
        {
            // cuadrito negro translúcido detrás de todo, como en la pausa
            float rh0 = Mathf.Min(H * 0.26f, 190f * s);
            Rect panel = new Rect(W * 0.5f - 340f * s, y0 - 26f * s, 680f * s, 140f * s + rh0 + 140f * s);
            float k = 0.94f + 0.06f * a;
            panel = new Rect(panel.center.x - panel.width * k / 2f, panel.center.y - panel.height * k / 2f, panel.width * k, panel.height * k);
            Estilo.Redondeado(new Rect(panel.x + 4f * s, panel.y + 8f * s, panel.width, panel.height), new Color(0f, 0f, 0f, 0.3f * a), 22f * s);
            Estilo.Redondeado(panel, new Color(0.03f, 0.03f, 0.08f, 0.72f * a), 22f * s);
            Estilo.Redondeado(panel, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.55f * a), 22f * s, 2f * s);
        }
        TextoMagico(new Rect(0f, y0, W, 60f * s), "¿Cerrar el cuaderno?", 44f * s, true, a);
        Estilo.Separador(new Vector2(W * 0.5f, y0 + 62f * s), Mathf.Min(W * 0.3f, 260f * s), s, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.8f * a));
        TextoMagico(new Rect(0f, y0 + 70f * s, W, 30f * s), "Tu aventura queda guardada entre sus páginas.", 18f * s, true, 0.8f * a);

        // Numa y Lumo se despiden
        string[] ret = { "Retratos/numa_retrato", "Retratos/lumo_retrato" };
        float rh = Mathf.Min(H * 0.26f, 190f * s);
        for (int k = 0; k < 2; k++)
        {
            Texture2D img = Arte.Tex(ret[k]);
            if (img == null) continue;
            float cx = W * 0.5f + (k == 0 ? -1f : 1f) * rh * 0.75f;
            float cy = y0 + 120f * s + rh * 0.5f + Mathf.Sin(T * 2f + k * 1.6f) * 8f * s * mov;
            Color halo = k == 0 ? Estilo.Oro : Arte.Menta;
            GUI.color = new Color(halo.r, halo.g, halo.b, 0.3f * a);
            GUI.DrawTexture(new Rect(cx - rh, cy - rh * 0.8f, rh * 2f, rh * 1.6f), Arte.BrilloSuave);
            GUI.color = new Color(1f, 1f, 1f, a);
            float w = rh * img.width / img.height;
            GUI.DrawTexture(new Rect(cx - w / 2f, cy - rh / 2f, w, rh), img, ScaleMode.ScaleToFit, true);
        }

        // opciones que brillan (como en la pausa)
        string[] op = { "Cerrar el cuaderno", "Seguir jugando" };
        float yo = y0 + 140f * s + rh;
        for (int i = 0; i < 2; i++)
        {
            Rect r = new Rect(W * 0.5f + (i == 0 ? -1f : 0f) * 300f * s, yo, 300f * s, 56f * s);
            bool encima = r.Contains(ev.mousePosition);
            if (encima && ev.type == EventType.MouseMove) salirSel = i;
            if (encima && ev.type == EventType.MouseDown && ev.button == 0) { clicSalir = i + 1; ev.Use(); }
            bool elegida = salirSel == i;
            if (elegida)
            {
                float late = 0.7f + 0.3f * Mathf.Sin(T * 4f);
                GUI.color = new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.35f * late * a);
                GUI.DrawTexture(new Rect(r.center.x - 150f * s, r.center.y - 30f * s, 300f * s, 60f * s), Arte.BrilloSuave);
                Texture2D chispa = Arte.Tex("destellos");
                if (chispa != null)
                    for (int c = 0; c < 4; c++)
                    {
                        float ang = T * 1.3f * mov + c * Mathf.PI / 2f;
                        Vector2 p = r.center + new Vector2(Mathf.Cos(ang) * 140f * s, Mathf.Sin(ang) * 26f * s);
                        float d = (16f + 5f * Mathf.Sin(T * 5f + c)) * s;
                        GUI.color = new Color(1f, 1f, 1f, 0.9f * a);
                        GUI.DrawTexture(new Rect(p.x - d / 2f, p.y - d / 2f, d, d), chispa, ScaleMode.ScaleToFit, true);
                    }
            }
            TextoMagico(r, op[i], (elegida ? 28f : 22f) * s, true, (elegida ? 1f : 0.6f) * a);
        }
        GUI.color = Color.white;
        Estilo.AtajosCentrados(new Rect(0f, yo + 74f * s, W, 26f * s), 24f * s, s, true,
            new[] { "←|→", "elegir", "Enter", "aceptar" }, -1, 0.8f * a);

        // al cerrar: el humo mágico cubre el cuaderno
        if (tCerrando > 0f)
            IntroHistoria.Humo(todo, s, Estilo.Suave((T - tCerrando) / 1.4f), reducirMov);
    }

    // Guarda y cierra el juego (en el editor, detiene el modo Play).
    void SalirDelJuego()
    {
        SaveSystem.Guardar();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // "¿Volver al menú?" (Esc en cualquier nivel).
    // Menú de pausa: velo de noche con polvo dorado y las opciones como palabras que brillan (sin botones).
    void GUIConfirmarMenu(Rect todo, float s)
    {
        if (PausaMagica(todo, s)) return;
        float W = todo.width, H = todo.height, T = Time.unscaledTime;
        float a = Estilo.Suave((T - tMenu) / 0.3f);
        Event ev = Event.current;
        GUI.color = new Color(Estilo.Noche.r, Estilo.Noche.g, Estilo.Noche.b, 0.8f * a);
        GUI.DrawTexture(todo, Texture2D.whiteTexture);
        NebulosasPintura(todo, s, 0.7f * a);
        PolvoMagico(todo, a, s);
        float y0 = H * 0.22f + (1f - a) * 16f * s;
        {
            int nOp = OpcionesMenu().Length;
            Rect panel = new Rect(W * 0.5f - 270f * s, y0 - 24f * s, 540f * s, 124f * s + nOp * 52f * s + 80f * s);
            float k = 0.94f + 0.06f * a;
            panel = new Rect(panel.center.x - panel.width * k / 2f, panel.center.y - panel.height * k / 2f, panel.width * k, panel.height * k);
            Estilo.Redondeado(new Rect(panel.x + 4f * s, panel.y + 8f * s, panel.width, panel.height), new Color(0f, 0f, 0f, 0.3f * a), 22f * s);
            Estilo.Redondeado(panel, new Color(0.03f, 0.03f, 0.08f, 0.72f * a), 22f * s);
            Estilo.Redondeado(panel, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.55f * a), 22f * s, 2f * s);
        }
        TextoMagico(new Rect(0f, y0, W, 60f * s), "Pausa", 46f * s, true, a);
        Estilo.Separador(new Vector2(W * 0.5f, y0 + 62f * s), Mathf.Min(W * 0.3f, 260f * s), s, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.8f * a));
        TextoMagico(new Rect(0f, y0 + 70f * s, W, 30f * s), "El cuaderno espera…", 18f * s, true, 0.75f * a);
        string[] op = OpcionesMenu();
        float alto = 52f * s, y = y0 + 124f * s;
        for (int i = 0; i < op.Length; i++)
        {
            Rect r = new Rect(W * 0.5f - 220f * s, y + i * alto, 440f * s, alto);
            bool encima = r.Contains(ev.mousePosition);
            if (encima && ev.type == EventType.Repaint && ev.mousePosition != ratonMenu) menuSel = i;
            if (encima && ev.type == EventType.MouseDown && ev.button == 0) { clicMenu = i; ev.Use(); }
            bool elegida = i == menuSel;
            float ai = Estilo.Suave((T - tMenu - 0.06f * i) / 0.3f) * a;
            if (elegida)
            {
                float late = 0.7f + 0.3f * Mathf.Sin(T * 4f);
                GUI.color = new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.35f * late * ai);
                GUI.DrawTexture(new Rect(r.center.x - 190f * s, r.center.y - 30f * s, 380f * s, 60f * s), Arte.BrilloSuave);
                Texture2D chispa = Arte.Tex("destellos");
                if (chispa != null)
                {
                    float d = (20f + 4f * Mathf.Sin(T * 5f)) * s;
                    GUI.color = new Color(1f, 1f, 1f, ai);
                    GUI.DrawTexture(new Rect(r.center.x - 170f * s - d / 2f, r.center.y - d / 2f, d, d), chispa, ScaleMode.ScaleToFit, true);
                    GUI.DrawTexture(new Rect(r.center.x + 170f * s - d / 2f, r.center.y - d / 2f, d, d), chispa, ScaleMode.ScaleToFit, true);
                }
                GUI.color = Color.white;
            }
            TextoMagico(r, op[i], (elegida ? 28f : 23f) * s, true, (elegida ? 1f : 0.6f) * ai);
        }
        if (ev.type == EventType.Repaint) ratonMenu = ev.mousePosition;
        Estilo.AtajosCentrados(new Rect(0f, y + op.Length * alto + 22f * s, W, 26f * s), 24f * s, s, true,
            new[] { "↑|↓", "elegir", "Enter", "aceptar", "Esc", "seguir" }, -1, 0.8f * a);
    }

    // Nebulosas de acuarela: manchas de pintura que respiran y cambian de forma despacio, con gotitas
    // salpicadas alrededor, como tinta mágica derramada en el cielo del cuaderno.
    void NebulosasPintura(Rect todo, float s, float a)
    {
        if (a <= 0.01f) return;
        float W = todo.width, H = todo.height, T = Time.unscaledTime * (reducirMov ? 0.15f : 1f);
        Vector3[] manchas = { new Vector3(0.1f, 0.2f, 150f), new Vector3(0.9f, 0.22f, 120f), new Vector3(0.86f, 0.82f, 170f),
                              new Vector3(0.12f, 0.8f, 130f), new Vector3(0.5f, 0.95f, 90f), new Vector3(0.52f, 0.04f, 80f) };
        Color[] pintura = { new Color(0.55f, 0.35f, 0.85f), new Color(0.25f, 0.7f, 0.75f), new Color(0.9f, 0.45f, 0.6f),
                            new Color(0.95f, 0.75f, 0.4f), new Color(0.4f, 0.5f, 0.95f) };
        for (int i = 0; i < manchas.Length; i++)
        {
            Vector2 c = new Vector2(manchas[i].x * W, manchas[i].y * H);
            float R = manchas[i].z * s;
            // cada mancha son varias gotas de color que se superponen y se mueven: el borde nunca es redondo
            for (int k = 0; k < 7; k++)
            {
                Color col = pintura[(i + k) % pintura.Length];
                float ang = k * 0.9f + i * 1.7f + Mathf.Sin(T * 0.25f + k + i) * 0.6f;
                float dist = R * (0.2f + 0.35f * Mathf.Abs(Mathf.Sin(k * 2.3f + i))) * (1f + 0.15f * Mathf.Sin(T * 0.4f + k));
                Vector2 p = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.8f) * dist;
                float d = R * (0.9f + 0.5f * Mathf.Sin(k * 1.3f + i)) * (1f + 0.08f * Mathf.Sin(T * 0.6f + k * 2f));
                GUI.color = new Color(col.r, col.g, col.b, 0.22f * a);
                GUI.DrawTexture(new Rect(p.x - d / 2f, p.y - d * 0.42f, d, d * 0.84f), Arte.BrilloSuave);
            }
            // corazón luminoso
            float late = 0.5f + 0.5f * Mathf.Sin(T * 1.1f + i);
            float n = R * 0.5f;
            GUI.color = new Color(1f, 0.95f, 0.9f, (0.12f + 0.1f * late) * a);
            GUI.DrawTexture(new Rect(c.x - n / 2f, c.y - n / 2f, n, n), Arte.BrilloSuave);
            // gotitas de pintura salpicadas que flotan
            for (int k = 0; k < 6; k++)
            {
                float ang = Hash01(i * 7 + k) * Mathf.PI * 2f + T * 0.1f;
                float dist = R * (0.65f + 0.35f * Hash01(i * 13 + k * 3));
                Vector2 p = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
                float g = (3f + 6f * Hash01(i * 5 + k)) * s;
                Color col = pintura[(i + k) % pintura.Length];
                GUI.color = new Color(col.r, col.g, col.b, 0.55f * a * (0.6f + 0.4f * Mathf.Sin(T * 2f + k)));
                GUI.DrawTexture(new Rect(p.x - g / 2f, p.y - g / 2f, g, g), Arte.Circulo.texture);
            }
        }
        GUI.color = Color.white;
    }

    static float Hash01(int n) { float v = Mathf.Sin(n * 12.9898f) * 43758.5453f; return v - Mathf.Floor(v); }

    // Polvo dorado que sube despacio (fondos de las ventanas mágicas).
    void PolvoMagico(Rect todo, float a, float s)
    {
        float W = todo.width, H = todo.height, T = Time.unscaledTime;
        Texture2D chispa = Arte.Tex("destellos");
        float mov = reducirMov ? 0.15f : 1f;
        for (int i = 0; i < 28; i++)
        {
            float x = Mathf.Repeat(i * 0.6180339f, 1f) * W + Mathf.Sin(T * 0.7f + i) * 18f * s * mov;
            float y = H + 30f * s - Mathf.Repeat((T * (16f + (i % 5) * 7f) * mov + i * 97f) * s, H + 60f * s);
            float tam = (12f + (i % 4) * 7f) * s;
            float brillo = 0.2f + 0.45f * Mathf.Pow(Mathf.Sin(T * 1.6f + i * 1.3f), 2f);
            GUI.color = new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, brillo * a);
            GUI.DrawTexture(new Rect(x - tam / 2f, y - tam / 2f, tam, tam), chispa != null ? chispa : Arte.Circulo.texture, ScaleMode.ScaleToFit, true);
        }
        GUI.color = Color.white;
    }

    void GUISala(Rect todo, float s)
    {
        Rect img = FotoSala(todo, s);                    // los pergaminos se colocan sobre el dibujo, no sobre la ventana
        float a = Estilo.Suave((Time.time - tPaso) / 0.45f);
        AmbienteSala(img, s);
        PersonajesSala(img, s);

        if (pasoSala == 0 || pasoSala == 1)
        {
            float w = Mathf.Min(img.width * 0.56f, 660f * s), h = 134f * s;
            Rect r = new Rect(img.center.x - w * 0.5f, img.y + 20f * s - (1f - a) * 26f * s, w, h);
            float rec = Time.time - tRecordar;
            bool recordando = pasoSala == 1 && rec < 2.2f;
            if (pasoSala == 1 && rec < 0.5f) r.x += Mathf.Sin(rec * 55f) * 9f * s * (1f - rec / 0.5f);   // "¡primero la H!"
            Estilo.Pergamino(r, s, a);

            estTituloSala.fontSize = Mathf.RoundToInt(30f * s);
            estTextoSalaCentro.fontSize = Mathf.RoundToInt(20f * s);
            if (pasoSala == 0)
            {
                Txt(new Rect(r.x + 20f * s, r.y + 20f * s, r.width - 40f * s, 46f * s), "¡Bienvenidos a la sala de espera!", estTituloSala, a);
                Txt(new Rect(r.x + 20f * s, r.y + 70f * s, r.width - 40f * s, 40f * s), "Numa y Lumo ya están listos para la aventura.", estTextoSalaCentro, a);
            }
            else
            {
                Txt(new Rect(r.x + 20f * s, r.y + 16f * s, r.width - 40f * s, 46f * s), recordando ? "¡Primero pulsa la H!" : "Antes de empezar…", estTituloSala, a);
                Estilo.AtajosCentrados(new Rect(r.x, r.y + 66f * s, r.width, 46f * s), 42f * s, s, false,
                    new[] { "H", "para aprender a jugar" }, 0, a);
            }
        }
        else if (pasoSala == 2) GUIAyuda(todo, s, a);
        else GUIAjustes(img, s, a);

        if (Time.time < toastHasta)
            TextoEnCinta(new Rect(img.center.x - img.width * 0.3f, img.y + 262f * s, img.width * 0.6f, 50f * s), toast, 18f * s,   // bajo el panel, sin tapar a nadie
                Estilo.Suave((toastHasta - Time.time) / 0.4f));

        if (!confirmarSalir && pasoSala != 2) InterfazSalaRed(img, s, a);
        if (!confirmarSalir)
        {
            Rect be = new Rect(img.x + 16f * s, img.y + 16f * s, 62f * s, 42f * s);
            bool encima = be.Contains(Event.current.mousePosition);
            Estilo.Redondeado(be, new Color(0f, 0f, 0f, encima ? 0.65f : 0.5f), 10f * s);
            Estilo.Redondeado(be, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, encima ? 0.7f : 0.35f), 10f * s, Mathf.Max(1f, s));
            float kw = Estilo.AnchoTecla("Esc", 28f * s);
            Estilo.Tecla(new Rect(be.center.x - kw / 2f, be.center.y - 14f * s, kw, 28f * s), "Esc", s, encima);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && encima) { clicSalir = 1; Event.current.Use(); }
        }
    }

    // Paso 2: "cómo se juega", página por página, en un pergamino grande. El contenido va centrado.
    void GUIAyuda(Rect todo, float s, float a)
    {
        float W = todo.width, H = todo.height;
        GUI.color = new Color(Estilo.Noche.r, Estilo.Noche.g, Estilo.Noche.b, 0.6f);
        GUI.DrawTexture(todo, Texture2D.whiteTexture);
        GUI.color = Color.white;

        float w = Mathf.Min(W * 0.92f, 1220f * s), h = Mathf.Min(H * 0.92f, 690f * s);
        Rect card = new Rect((W - w) * 0.5f, (H - h) * 0.5f, w, h);
        Estilo.Pergamino(card, s);

        PaginaAyuda p = Ayuda[Mathf.Clamp(paginaAyuda, 0, Ayuda.Length - 1)];
        float m = 38f * s;
        estTituloSala.fontSize = Mathf.RoundToInt(36f * s);
        Txt(new Rect(card.x + m, card.y + 22f * s, card.width - 2f * m, 50f * s), p.titulo, estTituloSala, a);
        Estilo.Separador(new Vector2(card.center.x, card.y + 82f * s), card.width * 0.34f, s, Estilo.Oro);

        Rect cont = new Rect(card.x + m, card.y + 100f * s, card.width - 2f * m, card.height - 100f * s - 84f * s);
        estTextoSala.fontSize = Mathf.RoundToInt(22f * s);
        float alto = 38f * s;

        if (p.tarjetas) DibujarPaginaTarjetas(p, cont, s, a);
        else
        {
            Rect img = new Rect(cont.x, cont.y, cont.width * 0.32f, cont.height);
            if (p.imagen.StartsWith("Personajes/") || p.imagen.StartsWith("Enemigos/") || p.imagen.StartsWith("Retratos/")) RetratoAyuda(p.imagen, img, s, a);
            else Foto(p.imagen, img, a);
            float x = img.xMax + 34f * s, ancho = cont.xMax - x;

            // primero se mide todo, para centrar el bloque en vertical
            float total = 0f;
            for (int i = 0; i < p.lineas.Length; i++) total += AltoLinea(p.lineas[i], ancho, alto, s) + 16f * s;
            total -= 16f * s;
            float y = cont.y + Mathf.Max(0f, (cont.height - total) * 0.5f);

            for (int i = 0; i < p.lineas.Length; i++)
            {
                float ai = Estilo.Suave((Time.time - tPaso - 0.12f * i) / 0.4f) * a;
                float dx = (1f - ai) * 18f * s;
                string linea = Entrada.ConTeclas(p.lineas[i]);
                int sep = linea.IndexOf("::", System.StringComparison.Ordinal);
                float hl = AltoLinea(linea, ancho, alto, s);
                if (sep >= 0)
                {
                    string teclas = linea.Substring(0, sep), texto = linea.Substring(sep + 2);
                    float wt = Estilo.Atajos(x + dx, y + (hl - alto) * 0.5f, alto, s, false, new[] { teclas, "" }, true, -1, ai);
                    float anchoTxt = ancho - wt - 10f * s;
                    float ht = estTextoSala.CalcHeight(new GUIContent(texto), anchoTxt);
                    Txt(new Rect(x + dx + wt + 10f * s, y + (hl - ht) * 0.5f, anchoTxt, ht), texto, estTextoSala, ai);
                }
                else
                {
                    Estilo.Rombo(new Vector2(x + dx + 7f * s, y + 15f * s), 10f * s, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, ai));
                    Txt(new Rect(x + dx + 26f * s, y, ancho - 26f * s, hl), linea, estTextoSala, ai);
                }
                y += hl + 16f * s;
            }
        }

        // pie: rombos de página y qué pulsar
        float d = 10f * s;
        for (int i = 0; i < Ayuda.Length; i++)
            Estilo.Rombo(new Vector2(card.x + m + 6f * s + i * (d + 12f * s), card.yMax - 48f * s), d,
                i == paginaAyuda ? Estilo.Oro : new Color(Estilo.Tinta.r, Estilo.Tinta.g, Estilo.Tinta.b, 0.25f));
        bool ultima = paginaAyuda >= Ayuda.Length - 1;
        string[] pie = paginaAyuda > 0
            ? new[] { "←", "atrás", "Enter", ultima ? "¡Entendido!" : "siguiente", "H", "saltar" }
            : new[] { "Enter", "siguiente", "H", "saltar" };
        Estilo.AtajosCentrados(new Rect(card.x, card.yMax - 70f * s, card.width, 44f * s), 36f * s, s, false, pie, paginaAyuda > 0 ? 1 : 0);
    }

    // Personaje de la ayuda: a un tamaño que su dibujo aguanta (sin estirarlo de más), con un resplandor suave detrás,
    // una sombra de tinta y un flotar lento.
    void RetratoAyuda(string nombre, Rect area, float s, float a)
    {
        Texture2D t = Arte.Tex(nombre);
        if (t == null) return;
        bool grande = nombre.StartsWith("Retratos/");              // retrato en alta resolución: ya trae su propio brillo
        float h = grande ? Mathf.Min(area.height * 0.72f, area.width * 0.9f) : Mathf.Min(area.height * 0.6f, t.height * 1.7f * s);
        float w = h * t.width / t.height;
        float flota = reducirMov ? 0f : Mathf.Sin(Time.time * 1.8f) * 6f * s;
        Vector2 c = new Vector2(area.center.x, area.center.y + flota);
        GUI.color = new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, (grande ? 0.15f : 0.35f) * a);
        GUI.DrawTexture(new Rect(c.x - h * 0.9f, c.y - h * 0.9f, h * 1.8f, h * 1.8f), Arte.BrilloSuave, ScaleMode.StretchToFill, true);
        GUI.color = new Color(0.1f, 0.08f, 0.18f, 0.3f * a);
        GUI.DrawTexture(new Rect(area.center.x - w * 0.45f, area.center.y + h * 0.46f, w * 0.9f, h * 0.12f), Arte.BrilloSuave, ScaleMode.StretchToFill, true);
        GUI.color = new Color(1f, 1f, 1f, a);
        GUI.DrawTexture(new Rect(c.x - w / 2f, c.y - h / 2f, w, h), t, ScaleMode.StretchToFill, true);
        GUI.color = Color.white;
    }

    float AltoLinea(string linea, float ancho, float alto, float s)
    {
        linea = Entrada.ConTeclas(linea);
        int sep = linea.IndexOf("::", System.StringComparison.Ordinal);
        if (sep < 0) return estTextoSala.CalcHeight(new GUIContent(linea), ancho - 26f * s);
        float wt = Estilo.Atajos(0f, 0f, alto, s, false, new[] { linea.Substring(0, sep), "" }, false);
        return Mathf.Max(alto, estTextoSala.CalcHeight(new GUIContent(linea.Substring(sep + 2)), ancho - wt - 10f * s));
    }

    // Página de las siete tarjetas: cada una grande, con su nombre. Se eligen en el anillo (Q Numa, L Lumo).
    void DibujarPaginaTarjetas(PaginaAyuda p, Rect cont, float s, float a)
    {
        float hueco = 14f * s;
        float tam = Mathf.Min((cont.width - 6f * hueco) / 7f, cont.height * 0.42f);
        float totalW = tam * 7f + hueco * 6f;
        float x0 = cont.center.x - totalW * 0.5f;
        float total = tam + 42f * s + 30f * s + 44f * s + 34f * s * p.lineas.Length;
        float y0 = cont.y + Mathf.Max(6f * s, (cont.height - total) * 0.5f);
        estTextoSalaCentro.fontSize = Mathf.RoundToInt(20f * s);
        for (int i = 0; i < 7; i++)
        {
            float ai = Estilo.Suave((Time.time - tPaso - 0.08f * i) / 0.4f) * a;
            float x = x0 + i * (tam + hueco);
            float sube = (1f - ai) * 16f * s;
            Tarjeta(i, new Rect(x, y0 + sube, tam, tam), ai);
            Txt(new Rect(x - 10f * s, y0 + tam + 6f * s, tam + 20f * s, 30f * s), NombresCarta[i], estTextoSalaCentro, ai);
        }
        // leyenda de las teclas
        float yl = y0 + tam + 42f * s;
        estTextoSalaCentro.fontSize = Mathf.RoundToInt(19f * s);
        Txt(new Rect(cont.x, yl, cont.width, 28f * s), "Numa: mantén Q y gira con A / D", estTextoSalaCentro, a);
        yl += 30f * s;
        Txt(new Rect(cont.x, yl, cont.width, 28f * s), "Lumo: mantén L y gira con ← / →", estTextoSalaCentro, a);
        yl += 44f * s;
        for (int i = 0; i < p.lineas.Length; i++)
        {
            Txt(new Rect(cont.x, yl, cont.width, 30f * s), p.lineas[i], estTextoSalaCentro, a);
            yl += 34f * s;
        }
    }

    // Paso 3: abajo a la izquierda, dos botones pequeños: "ajustes" (abre el pergamino de ajustes mágicos encima) y
    // "cómo se juega". Así el dibujo de la sala queda libre; arriba al centro va lo de la red y abajo al centro, Comenzar.
    // La elección de modo, los botones de la sala en red y "¡Comenzar la aventura!" están en PrototipoNivel1.Sala.cs.
    bool ajustesAbiertos;
    void GUIAjustes(Rect img, float s, float a)
    {
        float hb = 40f * s;
        Rect bAjustes = new Rect(img.x + 16f * s, img.yMax - hb - 16f * s, 190f * s, hb);
        if (Boton(bAjustes, "8·9·0", ajustesAbiertos ? "cerrar" : "ajustes", s, true)) ajustesAbiertos = !ajustesAbiertos;
        if (Boton(new Rect(bAjustes.xMax + 10f * s, bAjustes.y, 200f * s, hb), "H", "cómo se juega", s, true)) { paginaAyuda = 0; IrPaso(2); }
        if (!ajustesAbiertos) return;

        float w = Mathf.Clamp(img.width * 0.23f, 290f * s, 340f * s), alto = Mathf.Min(img.height * 0.7f, 380f * s);
        Rect r = new Rect(img.x + 16f * s, bAjustes.y - 10f * s - alto, w, alto);
        Estilo.Pergamino(r, s, a);

        float m = 20f * s, x = r.x + m, ancho = r.width - 2f * m, y = r.y + 18f * s;
        estTituloSala.fontSize = Mathf.RoundToInt(24f * s);
        Txt(new Rect(x, y, ancho, 36f * s), "Ajustes mágicos", estTituloSala, a);
        y += 34f * s;
        estTextoSalaCentro.fontSize = Mathf.RoundToInt(13f * s);
        Txt(new Rect(x, y, ancho, 20f * s), "<i>para jugar más cómodo</i>", estTextoSalaCentro, a * 0.85f);
        y += 24f * s;
        Estilo.Separador(new Vector2(r.center.x, y), ancho * 0.6f, s, Estilo.Oro);
        y += 14f * s;

        string[] teclas = { "8", "9", "0" };
        string[] nombres = { "Movimiento suave", "Alto contraste", "Sin peligros" };
        string[] ayudas = { "menos giros y temblores", "resalta lo importante", "los bichos no te hacen tropezar" };
        bool[] activos = { reducirMov, altoContraste, reducirPeligros };
        float t = 30f * s;
        estTextoSala.fontSize = Mathf.RoundToInt(15f * s);
        for (int i = 0; i < 3; i++)
        {
            Estilo.Tecla(new Rect(x, y, t, t), teclas[i], s, false, a);
            Txt(new Rect(x + t + 10f * s, y + 3f * s, ancho - t - 66f * s, t), nombres[i], estTextoSala, a);
            Rect pill = new Rect(r.xMax - m - 50f * s, y + 5f * s, 50f * s, t - 10f * s);
            Color c = activos[i] ? Arte.Verde : new Color(0.55f, 0.53f, 0.6f, 1f);
            c.a = a;
            Estilo.Redondeado(pill, c, pill.height * 0.5f);
            estTextoSalaCentro.fontSize = Mathf.RoundToInt(14f * s);
            Color previo = estTextoSalaCentro.normal.textColor;
            estTextoSalaCentro.normal.textColor = Color.white;
            Txt(pill, activos[i] ? "sí" : "no", estTextoSalaCentro, a);
            estTextoSalaCentro.normal.textColor = previo;
            estTextoSala.fontSize = Mathf.RoundToInt(12f * s);
            GUIContent ayuda = new GUIContent("<i>" + ayudas[i] + "</i>");
            float hAyuda = estTextoSala.CalcHeight(ayuda, ancho - t - 10f * s);
            Txt(new Rect(x + t + 10f * s, y + t - 2f * s, ancho - t - 10f * s, hAyuda), ayuda.text, estTextoSala, a * 0.85f);
            estTextoSala.fontSize = Mathf.RoundToInt(15f * s);
            y += t + hAyuda + 8f * s;
        }

        y += 2f * s;
        Estilo.Separador(new Vector2(r.center.x, y), ancho * 0.6f, s, Estilo.Oro);
        y += 12f * s;

        estTextoSala.fontSize = Mathf.RoundToInt(14f * s);
        string partida = hayPartida
            ? "Tu cuaderno guardado: " + Diario.Coleccion(sellos) + " de 6 sellos, nivel " + SaveSystem.Datos.nivelMaximo + "."
            : "Tu progreso se guarda solo, en cada sello que pegues.";
        float hp = estTextoSala.CalcHeight(new GUIContent(partida), ancho);
        Txt(new Rect(x, y, ancho, hp), partida, estTextoSala, a);
        y += hp + 10f * s;
        if (hayPartida)
        {
            Estilo.Atajos(x, y, 26f * s, s, false, new[] { "Supr", "empezar de nuevo" }, true, -1, a);
        }
    }

    void GUINivel1(Rect todo, float s)
    {
        if (numa == null) return;
        float W = todo.width, H = todo.height;
        if (vista == 0)
        {
            VistaJuego(0, new Rect(0, 0, W / 2f, H), s);
            VistaJuego(1, new Rect(W / 2f, 0, W / 2f, H), s);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(W / 2f - 1f, 0, 2f, H), Arte.Cuadrado.texture);
        }
        else
        {
            VistaJuego(vista - 1, todo, s);
        }

        if (BurbujaVisible) DibujarBurbuja(s);


        // cinta con el nombre del nivel al empezar
        float te = Time.time - tNivel;
        if (te < 4.5f && !completado)
        {
            float a = Mathf.Clamp01(te / 0.6f) * Mathf.Clamp01((4.5f - te) / 0.8f);
            float cw = Mathf.Min(W * 0.7f, 640f * s);
            TextoEnCinta(new Rect((W - cw) * 0.5f, 10f * s, cw, 76f * s), NombreNivel(), 29f * s, a);
        }

        if (completado)
        {
            float t = Mathf.Clamp01((Time.time - tCompletado) / 1.2f);
            GUI.color = new Color(0f, 0f, 0f, 0.5f * t);
            GUI.DrawTexture(new Rect(0, H * 0.34f, W, H * 0.34f), Arte.Cuadrado.texture);
            Texture2D cris = Arte.Tex("cristal");
            if (cris != null)
            {
                float ch = H * 0.2f, cw = ch * cris.width / cris.height;
                float bob = reducirMov ? 0f : Mathf.Sin(Time.time * 2.5f) * 5f * s;
                GUI.color = new Color(1f, 1f, 1f, t);
                GUI.DrawTexture(new Rect((W - cw) * 0.5f, H * 0.255f + bob - (1f - t) * 20f * s, cw, ch), cris, ScaleMode.StretchToFill, true);
            }
            GUI.color = new Color(1f, 1f, 1f, t);
            GUI.Label(new Rect(0, H * 0.46f, W, H * 0.1f), "¡Fragmento de pigmento recuperado!", estGrande);
            GUI.Label(new Rect(0, H * 0.54f, W, H * 0.07f), "El color vuelve al cuaderno.", estCentro);
            GUI.color = Color.white;
            if (Time.time > tCompletado + 3f)
            {
                float ap = Estilo.Suave((Time.time - tCompletado - 3f) / 0.5f);
                Estilo.AtajosCentrados(new Rect(0, H * 0.62f, W, 34f * s), 30f * s, s, true,
                    new[] { "Enter", "pegar los sellos en el diario", "R", "repetir" }, 0, ap);
            }
        }

        if (verDiario)
        {
            // el diario de consulta muestra también los sellos encontrados en este nivel (aún sin pegar del todo)
            bool[] vistos = (bool[])sellos.Clone();
            for (int i = 0; i < recogido.Length && i < vistos.Length; i++) vistos[i] |= recogido[i];
            if (nivelActual > 1) for (int i = 0; i < sellosExtra.Length && i < vistos.Length; i++) vistos[i] |= sellosExtra[i];
            Diario.Dibujar(todo, s, vistos, 0, 0f, estPag, estPagTit, estCentro, "G / K: cerrar el diario  ·  aquí aparecen los sellos que encuentres");
        }
    }

    void DibujarBurbuja(float s)
    {
        // Solo la imagen del compañero con forma de nube, flotando como un sueño; sin marco ni textos.
        if (rtNube == null || Event.current.type != EventType.Repaint) return;
        if (matNube == null)
        {
            Shader sh = Resources.Load<Shader>("Shaders/NubeSueno");
            if (sh == null) return;
            matNube = new Material(sh);
            matNube.SetTexture("_Mascara", MascaraNube);
        }
        float T = Time.unscaledTime, mov = reducirMov ? 0.2f : 1f;
        Rect b = RectBurbuja();
        b.y += Mathf.Sin(T * 1.1f) * 4f * s * mov;
        // burbujitas de pensamiento que bajan hacia la persona
        for (int i = 0; i < 3; i++)
        {
            float d = (12f - i * 3.5f) * s;
            Vector2 p = new Vector2(b.x + b.width * (0.16f - i * 0.07f), b.yMax - b.height * 0.06f + i * 15f * s + Mathf.Sin(T * 1.6f + i) * 2f * s * mov);
            GUI.color = new Color(1f, 1f, 1f, 0.75f);
            GUI.DrawTexture(new Rect(p.x - d, p.y - d, 2f * d, 2f * d), Arte.BrilloSuave);
        }
        GUI.color = Color.white;
        matNube.SetFloat("_Alfa", 1f);
        Graphics.DrawTexture(b, rtNube, matNube);
    }



    void Tarjeta(int c, Rect r, float alfa)
    {
        Texture2D t = Arte.Tex("carta_" + c);
        GUI.color = new Color(1f, 1f, 1f, alfa);
        if (t != null) GUI.DrawTexture(r, t, ScaleMode.ScaleToFit, true);
        else
        {
            GUI.DrawTexture(r, Arte.Cuadrado.texture);
            GUI.color = new Color(0f, 0f, 0f, alfa);
            GUI.Label(r, (c + 1).ToString(), estCentro);
        }
        GUI.color = Color.white;
    }

    void VistaJuego(int j, Rect r, float s)
    {
        GUI.color = Color.white;
        if (PuzzleBloqueaJuego)
        {
            DibujarPuzzlePuerta(j, r, s);
            if (puzzlePuerta.EnPrueba)
            {
                if (puzzlePuerta.PuedeEnviar(j) && !(modoSolo && j != jugadorSolo)) DibujarAnillo(j, r, s);
                else abreAnillo[j] = 0f;
                DibujarEnvio(j, r, s);
            }
            return;
        }
        // arriba a la izquierda solo el nivel (y "1 jugador" en el modo individual)
        // el nivel y el objetivo del momento van en pergaminos; esperan a que se vaya el nombre del nivel para no montarse
        float letrero = completado ? 1f : Estilo.Suave((Time.time - tNivel - 4.3f) / 0.6f);
        string titulo = "Nivel " + nivelActual + (modoSolo ? "  ·  1 jugador" : "");
        TextoEnCinta(new Rect(r.x + 8f * s, r.y + 4f * s, Mathf.Min(r.width * 0.42f, 300f * s), 42f * s), titulo, 18f * s, letrero, TextAnchor.MiddleLeft);
        string objetivo = Entrada.ConTeclas(ObjetivoActual(j));
        if (!string.IsNullOrEmpty(objetivo))
        {
            // segunda fila, al centro (no se monta sobre el título), con una estrellita que late
            float x0 = r.x + 104f * s, x1 = (BurbujaVisible ? RectBurbuja().x : r.xMax) - 14f * s;
            float wo = Mathf.Min(x1 - x0, 700f * s), xo = Mathf.Clamp(r.center.x - wo / 2f, x0, x1 - wo);
            Rect co = TextoEnCinta(new Rect(xo, r.y + 48f * s, wo, 46f * s), objetivo, 18f * s, letrero);
            Color joya = j == 1 ? Arte.Menta : Estilo.Oro; joya.a = letrero;
            Estilo.Rombo(new Vector2(co.center.x, co.y + co.height * 0.1f), (9f + 2f * Mathf.Sin(Time.time * 3f)) * s, joya);
        }
        {
            // icono de pausa (dos barritas) y la tecla Esc, en un cuadrito translúcido
            string[] par = { "Esc", "" };
            float wa = Estilo.Atajos(0f, 0f, 20f * s, s, true, par, false);
            Rect caja = new Rect(r.x + 14f * s, r.y + 46f * s, 34f * s + wa + 4f * s, 32f * s);
            Estilo.Redondeado(caja, new Color(0f, 0f, 0f, 0.55f), 10f * s);
            Estilo.Redondeado(caja, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.35f), 10f * s, Mathf.Max(1f, s));
            float bh = 16f * s, bw = 5f * s, bx = caja.x + 10f * s, by = caja.center.y - bh / 2f;
            Estilo.Redondeado(new Rect(bx, by, bw, bh), Estilo.Oro, 2f * s);
            Estilo.Redondeado(new Rect(bx + bw + 4f * s, by, bw, bh), Estilo.Oro, 2f * s);
            Estilo.Atajos(caja.x + 30f * s, caja.y + 6f * s, 20f * s, s, true, par, true, -1, 1f);
        }

        Texture2D dc = Arte.Tex("diario_cerrado");
        if (dc != null)
        {
            float dh = 54f * s, dw = dh * dc.width / dc.height;
            GUI.DrawTexture(new Rect(r.xMax - dw - 16f * s, r.yMax - dh - 94f * s, dw, dh), dc, ScaleMode.StretchToFill, true);
            if (!TutorialHecho(j)) Estilo.Atajos(r.xMax - 92f * s, r.yMax - 90f * s, 20f * s, s, true, new[] { Entrada.Nombre(j, Entrada.Accion.Diario), "diario" });
        }

        DibujarSellosNivel(r, s);

        // el fantasmita solo existe en el Reverso: solo Lumo recibe el aviso; Numa solo verá sus efectos
        if (j == 1 && Fantasma != null && Fantasma.gameObject.activeSelf && Fantasma.Amenaza)
        {
            string aviso = (Fantasma.Estado == GhostVisualState.Sabotear) ? "¡El fantasmita está apagando el interruptor!" : "¡Un fantasmita se acerca al interruptor!";
            Rect av = new Rect(r.center.x - Mathf.Min(r.width * 0.42f, 300f * s), r.y + r.height * 0.3f, Mathf.Min(r.width * 0.84f, 600f * s), 104f * s);
            Estilo.Panel(av, s);
            float late = 0.7f + 0.3f * Mathf.Sin(Time.time * 7f);
            int previo = estCentro.fontSize;
            estCentro.fontSize = Mathf.RoundToInt(23f * s);
            GUI.color = new Color(1f, 1f, 1f, late);
            GUI.Label(new Rect(av.x, av.y + 10f * s, av.width, 36f * s), aviso, estCentro);
            GUI.color = Color.white;
            estCentro.fontSize = previo;
            Estilo.AtajosCentrados(new Rect(av.x, av.y + 54f * s, av.width, 36f * s), 30f * s, s, true,
                new[] { "Enter", "o envía una tarjeta para ahuyentarlo" }, 0);
        }
        // el aviso del momento, abajo del todo: debajo de la rueda, los sellos y el diario
        if (Time.time < toastHasta)
            TextoEnCinta(new Rect(r.center.x - Mathf.Min(r.width * 0.48f, 400f * s), r.yMax - 54f * s, Mathf.Min(r.width * 0.96f, 800f * s), 50f * s), toast, 17f * s,
                Estilo.Suave((toastHasta - Time.time) / 0.4f), TextAnchor.MiddleCenter, true);

        if (PuzzleEnPreparacion)
        {
            string pista = j == 0 ? "Puerta encontrada. Envía Avanza con el anillo y espera a Lumo junto a la puerta."
                                 : "Cruza la niebla hasta la última isla: tu puerta te espera allí.";
            if (j == 1 && LumoEnPuerta()) pista = "Ya estás en tu puerta. Espera a Numa.";
            float xp = r.x + r.width * 0.08f, wp = r.width * 0.84f;
            if (BurbujaVisible) wp = Mathf.Min(wp, RectBurbuja().x - 30f * s - xp);
            Franja(new Rect(xp, r.y + r.height * 0.31f, wp, 58f * s), pista, estCentro, 0.94f);
        }
        // Lumo junto a un interruptor: recuerda cómo anclarse (solo mientras está ahí)
        if (j == 1 && EsHumano(1) && TutorialHecho(1) && !anillo[1] && lumo.interruptorActual != null && !lumo.anclado && !lumo.interruptorActual.bloqueado)
        {
            posPista[1] = SobreCabeza(1, r, s);
            PistaMagica(posPista[1], Entrada.Nombre(1, Entrada.Accion.Anclar), "anclarte", null, true, 1f, s);
        }
        // Numa en los niveles 2 y 3: recuerda ALZAR (F) en su zona y girar el espejo (C) junto a uno
        if (j == 0 && nivelActual > 1 && EsHumano(0) && TutorialHecho(0) && !anillo[0])
        {
            if (BichoCerca(numa)) PistaMagica(SobreCabeza(0, r, s), Entrada.Nombre(0, Entrada.Accion.Soplar), "soplar · ahuyenta", null, false, 1f, s);
            else if (ZonaAlzar.ConNuma != null && !ZonaAlzar.ConNuma.Activo) PistaMagica(SobreCabeza(0, r, s), Entrada.Nombre(0, Entrada.Accion.Alzar), "mantén · alzar", null, false, 1f, s);
            else if (EspejoOptico.CercaDeNuma != null) PistaMagica(SobreCabeza(0, r, s), Entrada.Nombre(0, Entrada.Accion.Espejo), "girar el espejo", null, false, 1f, s);
        }
        if (j == 1 && nivelActual > 1 && EsHumano(1) && !anillo[1] && BichoCerca(lumo))
            PistaMagica(SobreCabeza(1, r, s), Entrada.Nombre(1, Entrada.Accion.Anclar), "soplar · ahuyenta", null, true, 1f, s);
        DibujarAnillo(j, r, s);
        if (EsHumano(j)) DibujarTutorial(j, r, s);
        DibujarEnvio(j, r, s);
        DibujarMensajes(j, r, s);
        GUI.color = Color.white;
    }

    // Dónde se abre el anillo durante el acertijo: centrado en el hueco que queda debajo del panel.
    void CentroAnilloPuzzle(int j, Rect r, float s, out Vector2 c, out float k)
    {
        float arriba = limitePanelPuzzle[j] + 10f * s;
        float abajo = r.yMax - 70f * s;                    // sitio para la fila de teclas y la barra de abajo
        float alto = Mathf.Max(90f * s, abajo - arriba);
        k = Mathf.Clamp(alto / (272f * s), 0.45f, 1.1f);   // diámetro del anillo = 272 * k
        c = new Vector2(r.center.x, arriba + alto * 0.5f);
    }

    void TextoPuzzle(Rect r, string texto, float tam, Color color, float alfa, TextAnchor alin = TextAnchor.MiddleCenter, bool negrita = false)
    {
        if (estPuzzle == null)
        {
            estPuzzle = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true, clipping = TextClipping.Overflow };
            estPuzzle.padding = new RectOffset(0, 0, 0, 0);
        }
        Estilo.Aplicar(estPuzzle, negrita);
        estPuzzle.alignment = alin;
        estPuzzle.fontSize = Mathf.Max(8, Mathf.RoundToInt(tam));
        estPuzzle.normal.textColor = new Color(color.r, color.g, color.b, color.a * alfa);
        GUI.Label(r, texto, estPuzzle);
    }

    // Acertijo de la puerta, uno por jugador: cada uno ve solo SUS pistas (también en I/O y en modo individual).
    // Pergamino arriba con la pregunta, las luces, las tres tarjetas y las propuestas; debajo se abre el anillo.
    void DibujarPuzzlePuerta(int j, Rect r, float s)
    {
        PuzzlePuertaNivel1 pz = puzzlePuerta;
        string yo = j == 0 ? "Numa" : "Lumo", otro = j == 0 ? "Lumo" : "Numa";
        float ahora = Time.time;
        bool mov = !reducirMov;
        Color tinta = Estilo.Tinta, claro = Estilo.TextoClaro, oro = Estilo.Oro;

        Franja(new Rect(r.x + 10f * s, r.y + 8f * s, Mathf.Min(r.width - 20f * s, 320f * s), 34f * s),
            j == 0 ? "Anverso · Puerta de Numa" : "Reverso · Puerta de Lumo", estTitulo);

        bool entre = pz.EstadoActual == PuzzlePuertaNivel1.Estado.EntrePruebas;
        bool fin = pz.EstadoActual == PuzzlePuertaNivel1.Estado.Resuelto;
        bool segunda = pz.EstadoActual == PuzzlePuertaNivel1.Estado.SimboloAusente;
        bool confirmacion = pz.EnConfirmacion;
        bool turno = pz.PuedeEnviar(j);
        int propia = pz.Seleccion(j), ajena = pz.Seleccion(1 - j);

        // ---- el pergamino entra desde arriba y tiembla si la respuesta no era
        float entra = mov ? Estilo.Suave((ahora - tPuzzleInicio) / 0.5f) : 1f;
        float te = ahora - tPuzzleError;
        float tiembla = (mov && te >= 0f && te < 0.5f) ? Mathf.Sin(te * 55f) * 8f * s * (1f - te / 0.5f) : 0f;
        float w = Mathf.Min(r.width - 28f * s, 640f * s), h = Mathf.Min(r.height * 0.52f, 340f * s);
        Rect panel = new Rect(r.center.x - w / 2f + tiembla, r.y + 50f * s - (1f - entra) * 30f * s, w, h);
        limitePanelPuzzle[j] = panel.yMax;
        Estilo.Pergamino(panel, s, entra);
        float px = panel.x, py = panel.y, m = 20f * s;

        // ---- las dos luces, en las esquinas: se encienden con un destello
        for (int i = 0; i < 2; i++)
        {
            bool encendida = pz.LucesEncendidas > i;
            Vector2 c = new Vector2(i == 0 ? px + 46f * s : panel.xMax - 46f * s, py + 36f * s);
            float tamL = 30f * s;
            if (encendida)
            {
                float late = 1f + (mov ? 0.12f * Mathf.Sin(ahora * 3f + i) : 0f);
                float hd = tamL * 2f * late;
                GUI.color = new Color(oro.r, oro.g, oro.b, 0.4f * entra);
                GUI.DrawTexture(new Rect(c.x - hd / 2f, c.y - hd / 2f, hd, hd), Arte.Circulo.texture);
                float recien = ahora - tPuzzleLuz;
                Texture2D br = Arte.Tex("destellos");
                if (mov && br != null && pz.LucesEncendidas == i + 1 && recien >= 0f && recien < 1.2f)
                {
                    float d = tamL * Mathf.Lerp(1.5f, 4.5f, recien / 1.2f);
                    GUI.color = new Color(1f, 1f, 1f, (1f - recien / 1.2f) * entra);
                    GUI.DrawTexture(new Rect(c.x - d / 2f, c.y - d / 2f, d, d), br, ScaleMode.ScaleToFit, true);
                }
            }
            GUI.color = encendida ? new Color(oro.r, oro.g, oro.b, entra) : new Color(0.55f, 0.55f, 0.66f, 0.8f * entra);
            GUI.DrawTexture(new Rect(c.x - tamL / 2f, c.y - tamL / 2f, tamL, tamL), Arte.Circulo.texture);
            GUI.color = Color.white;
            TextoPuzzle(new Rect(c.x - 40f * s, c.y - 13f * s, 80f * s, 26f * s), (i + 1).ToString(), 15f * s, encendida ? tinta : claro, entra, TextAnchor.MiddleCenter, true);
            TextoPuzzle(new Rect(c.x - 55f * s, c.y + tamL / 2f + 2f * s, 110f * s, 18f * s), i == 0 ? "coincidencia" : "ausencia", 12f * s, tinta, 0.75f * entra);
        }

        // ---- la prueba y su pregunta
        string titulo = fin ? "¡La puerta despierta!" : entre ? "¡Primera luz encendida!" : segunda ? "Prueba 2 · La ausencia" : "Prueba 1 · La coincidencia";
        string pregunta = fin ? "Las dos luces brillan y el color vuelve al cuaderno."
                        : entre ? "Prepárense: llega la segunda prueba…"
                        : segunda ? "¿Qué tarjeta <b>no está</b> en ninguna de las dos puertas?"
                        : "¿Qué tarjeta aparece en <b>las dos</b> puertas?";
        TextoPuzzle(new Rect(px + 100f * s, py + 12f * s, w - 200f * s, 26f * s), titulo, 17f * s, new Color(tinta.r, tinta.g, tinta.b, 0.75f), entra, TextAnchor.MiddleCenter, true);
        TextoPuzzle(new Rect(px + 90f * s, py + 38f * s, w - 180f * s, 56f * s), pregunta, 22f * s, tinta, entra);
        Estilo.Separador(new Vector2(panel.center.x, py + 102f * s), w * 0.4f, s, new Color(oro.r, oro.g, oro.b, entra));

        // ---- centro: tus tarjetas (izquierda) y las propuestas (derecha)
        float y0 = py + 112f * s;
        float altoMedio = h - 112f * s - 82f * s;
        if (!fin)
        {
            float anchoIzq = w * 0.58f;
            TextoPuzzle(new Rect(px + m, y0, anchoIzq - m, 20f * s), "Tus tarjetas", 15f * s, tinta, 0.8f * entra);
            float tam = Mathf.Min(altoMedio - 46f * s, (anchoIzq - m * 2f) / 3.5f);
            float paso = tam * 1.22f;
            float cx0 = px + anchoIzq * 0.5f + m * 0.5f - paso;
            for (int i = 0; i < 3; i++)
            {
                int simbolo = pz.Simbolo(j, i);
                float aparece = mov ? Estilo.Suave((ahora - tPuzzlePrueba - 0.15f * i) / 0.45f) : 1f;
                float flota = mov ? Mathf.Sin(ahora * 2f + i * 1.4f) * 3f * s : 0f;
                float cx = cx0 + i * paso, cy = y0 + 24f * s + tam * 0.5f + flota;
                if (simbolo == propia)
                {
                    float hd = tam * 1.3f;
                    GUI.color = new Color(oro.r, oro.g, oro.b, (0.45f + 0.15f * Mathf.Sin(ahora * 5f)) * entra * aparece);
                    GUI.DrawTexture(new Rect(cx - hd / 2f, cy - hd / 2f, hd, hd), Arte.Circulo.texture);
                    GUI.color = Color.white;
                }
                float ancho = tam * Mathf.Max(0.05f, aparece);          // la tarjeta se da la vuelta al aparecer
                Tarjeta(simbolo, new Rect(cx - ancho / 2f, cy - tam / 2f, ancho, tam), entra * aparece);
                TextoPuzzle(new Rect(cx - paso / 2f, y0 + 26f * s + tam, paso, 20f * s), NombresCarta[simbolo], 14f * s, tinta, entra * aparece);
            }

            // propuestas: hueco "Tú" y hueco del compañero
            float xd = px + anchoIzq, anchoDer = panel.xMax - m - xd;
            Estilo.Redondeado(new Rect(xd - 4f * s, y0 - 2f * s, 2f * s, altoMedio), new Color(oro.r, oro.g, oro.b, 0.5f * entra), 1f * s);
            TextoPuzzle(new Rect(xd, y0, anchoDer, 20f * s), confirmacion ? "¿Están de acuerdo?" : "Propuestas", 15f * s, tinta, 0.8f * entra);
            float hueco = Mathf.Min(altoMedio - 50f * s, anchoDer * 0.38f);
            for (int k = 0; k < 2; k++)
            {
                int quien = k == 0 ? j : 1 - j;
                int carta = pz.Seleccion(quien);
                bool listo = pz.Confirmado(quien);
                float cx = xd + anchoDer * (k == 0 ? 0.28f : 0.72f), cy = y0 + 24f * s + hueco * 0.5f;
                Rect hr = new Rect(cx - hueco / 2f, cy - hueco / 2f, hueco, hueco);
                Estilo.Redondeado(hr, new Color(tinta.r, tinta.g, tinta.b, 0.08f * entra), 10f * s);
                Estilo.Redondeado(hr, new Color(listo ? oro.r : tinta.r, listo ? oro.g : tinta.g, listo ? oro.b : tinta.b, (listo ? 0.95f : 0.35f) * entra), 10f * s, (listo ? 3f : 1.5f) * s);
                if (carta >= 0)
                {
                    float tp = ahora - tPuzzleSel[quien];
                    float pop = (mov && tp >= 0f && tp < 0.35f) ? 1f + 0.35f * (1f - tp / 0.35f) : 1f;
                    float tc = hueco * 0.86f * pop;
                    Tarjeta(carta, new Rect(cx - tc / 2f, cy - tc / 2f, tc, tc), entra);
                    if (k == 1 && tp >= 0f && tp < 2.5f)
                        TextoPuzzle(new Rect(cx - 50f * s, hr.y - 20f * s, 100f * s, 18f * s), "¡Nueva!", 13f * s, oro, entra * (1f - Estilo.Suave((tp - 2f) / 0.5f)), TextAnchor.MiddleCenter, true);
                }
                else
                {
                    float late = mov ? 0.35f + 0.25f * Mathf.Sin(ahora * 4f + k) : 0.5f;
                    TextoPuzzle(hr, "?", hueco * 0.5f, tinta, late * entra, TextAnchor.MiddleCenter, true);
                }
                string nombre = (k == 0 ? "Tú" : otro) + (listo ? " · ¡listo!" : "");
                TextoPuzzle(new Rect(cx - anchoDer * 0.25f, hr.yMax + 4f * s, anchoDer * 0.5f, 20f * s), nombre, 14f * s, tinta, entra, TextAnchor.MiddleCenter, listo);
            }
        }

        // ---- cinta de abajo: de quién es el turno, qué hacer y con qué teclas
        string puntos = new string('.', 1 + (int)(ahora * 2.5f) % 3);
        string l1, l2;
        string[] teclas = null;
        bool brilla = false;
        if (fin) { l1 = "¡Lo lograron juntos!"; l2 = "La puerta se abre…"; }
        else if (entre) { l1 = "¡Bien hecho, " + yo + " y " + otro + "!"; l2 = "La primera luz ya brilla."; }
        else if (!confirmacion && turno)
        {
            l1 = "¡Tu turno, " + yo + "!";
            l2 = ajena >= 0 ? otro + " propone <b>" + NombresCarta[ajena] + "</b>. ¿Encaja? Propón la tuya:" : "Propón una tarjeta:";
            teclas = new[] { Entrada.Nombre(j, Entrada.Accion.Tarjetas), "anillo", Entrada.Caminar(j), "elegir" };
            brilla = true;
        }
        else if (!confirmacion)
        {
            l1 = otro + " responde" + puntos;
            l2 = propia >= 0 ? "Propusiste <b>" + NombresCarta[propia] + "</b>. Espera su tarjeta." : "Espera a " + otro + ".";
        }
        else if (turno)
        {
            l1 = "¿Confirmas la respuesta?";
            l2 = "Tú: <b>" + Nombre(propia) + "</b> · " + otro + ": <b>" + Nombre(ajena) + "</b>";
            teclas = new[] { Entrada.Nombre(j, Entrada.Accion.Tarjetas), "anillo", Entrada.Caminar(j), "Listo o No entiendo" };
            brilla = true;
        }
        else
        {
            l1 = otro + " decide" + puntos;
            l2 = pz.Confirmado(j) ? "Dijiste <b>Listo</b>. Espera a " + otro + "." : "Espera a " + otro + ".";
        }
        // avisos que duran un momento: respuesta incorrecta o el compañero no está de acuerdo
        if (!fin && !entre)
        {
            if (pz.ErrorUltimoIntento && te >= 0f && te < 3.5f) l1 = "¡Esa no era! Las luces se quedan: otra vez.";
            else if (!confirmacion && propia < 0 && ajena < 0 && cola[j].Count > 0 && cola[j][0].carta == 6 && ahora - cola[j][0].t < 3f)
                l1 = otro + " no está de acuerdo. ¡Prueben otra vez!";
        }

        Rect cinta = new Rect(px + m, panel.yMax - 76f * s, w - 2f * m, 64f * s);
        if (brilla)
        {
            float g = mov ? 0.5f + 0.4f * Mathf.Sin(ahora * 4f) : 0.8f;
            Rect halo = new Rect(cinta.x - 4f * s, cinta.y - 4f * s, cinta.width + 8f * s, cinta.height + 8f * s);
            Estilo.Redondeado(halo, new Color(oro.r, oro.g, oro.b, g * entra), 14f * s, 3f * s);
        }
        Estilo.Panel(cinta, s, entra);
        TextoPuzzle(new Rect(cinta.x + 10f * s, cinta.y + 4f * s, cinta.width - 20f * s, 28f * s), l1, 20f * s, brilla ? oro : claro, entra, TextAnchor.MiddleCenter, true);
        float yl = cinta.y + 34f * s, alto = 24f * s;
        TextoPuzzle(new Rect(0f, 0f, 0f, 0f), "", 15f * s, claro, 0f);          // deja el estilo con el tamaño de la línea
        float wl = estPuzzle.CalcSize(new GUIContent(l2)).x;
        float wk = teclas != null ? Estilo.Atajos(0f, 0f, alto, s, true, teclas, false) : 0f;
        float total = wl + (teclas != null ? 14f * s + wk : 0f);
        float x0 = cinta.center.x - total / 2f;
        TextoPuzzle(new Rect(x0, yl, wl + 4f * s, alto), l2, 15f * s, claro, entra, TextAnchor.MiddleLeft);
        if (teclas != null) Estilo.Atajos(x0 + wl + 14f * s, yl, alto, s, true, teclas, true, 0, entra);
        GUI.color = Color.white;
    }

    string Nombre(int carta) { return carta >= 0 && carta < NombresCarta.Length ? NombresCarta[carta] : "—"; }

    // Sellos del nivel en la pantalla de juego: dos huecos vacíos (Hoja del Anverso y Estrella del Reverso)
    // que se llenan, con un saltito y un destello, cuando la pareja encuentra cada sello.
    void DibujarSellosNivel(Rect r, float s)
    {
        float hueco = 40f * s, sep = 10f * s;
        float w = hueco * 2f + sep + 28f * s, h = hueco + 30f * s;
        Texture2D dc = Arte.Tex("diario_cerrado");
        float dw = dc != null ? 54f * s * dc.width / dc.height : 0f;
        Rect caja = new Rect(r.xMax - dw - 30f * s - w, r.yMax - 90f * s - h, w, h);      // por encima del pergamino de avisos, aunque tenga dos líneas
        Estilo.Panel(caja, s);
        TextoPuzzle(new Rect(caja.x, caja.y + 2f * s, caja.width, 18f * s), "Sellos  " + ((SelloVisto(0) ? 1 : 0) + (SelloVisto(1) ? 1 : 0)) + "/2", 12f * s, Estilo.TextoClaro, 1f);
        for (int i = 0; i < 2; i++)
        {
            Rect hr = new Rect(caja.x + 14f * s + i * (hueco + sep), caja.y + 22f * s, hueco, hueco);
            Texture2D vacio = Arte.Tex("sello_vacio");
            if (!SelloVisto(i))
            {
                if (vacio != null) { GUI.color = new Color(1f, 1f, 1f, 0.55f); GUI.DrawTexture(hr, vacio, ScaleMode.ScaleToFit, true); }
                continue;
            }
            float t = Time.time - tRecogido[i];
            float pop = (!reducirMov && t >= 0f && t < 0.5f) ? 1f + 0.6f * (1f - t / 0.5f) : 1f;
            Rect g = new Rect(hr.center.x - hueco * pop / 2f, hr.center.y - hueco * pop / 2f, hueco * pop, hueco * pop);
            Texture2D br = Arte.Tex("destellos");
            if (!reducirMov && br != null && t >= 0f && t < 1f)
            {
                float d = hueco * Mathf.Lerp(1.2f, 2.6f, t);
                GUI.color = new Color(1f, 1f, 1f, 1f - t);
                GUI.DrawTexture(new Rect(hr.center.x - d / 2f, hr.center.y - d / 2f, d, d), br, ScaleMode.ScaleToFit, true);
            }
            Texture2D st = Arte.Tex("sello_" + (BaseSello + i));
            GUI.color = Color.white;
            if (st != null) GUI.DrawTexture(g, st, ScaleMode.ScaleToFit, true);
        }
        GUI.color = Color.white;
    }

    // Anillo de tarjetas: guardado abajo a la izquierda (como en el GDD). Al mantener Q / L
    // vuela al centro de la pantalla de ese jugador y crece; al soltar, envía la tarjeta y vuelve a su sitio.
    void DibujarAnillo(int j, Rect r, float s)
    {
        float R = 84f * s;
        Vector2 casa = new Vector2(r.x + R + 62f * s, r.yMax - R - 74f * s);
        float restante = enfriaHasta[j] - Time.time;
        bool enfriando = restante > 0f;

        // animación (solo en Repaint, que se llama una vez por cuadro; con tiempo real: el juego puede estar en pausa)
        if (Event.current.type == EventType.Repaint)
            abreAnillo[j] = Mathf.MoveTowards(abreAnillo[j], anillo[j] ? 1f : 0f, Time.unscaledDeltaTime / (reducirMov ? 0.08f : 0.25f));
        float e = Estilo.Suave(abreAnillo[j]);

        // la rueda en su sitio (se desvanece mientras el anillo está fuera)
        Texture2D rueda = Arte.Tex("rueda");
        float tamR = 78f * s;
        GUI.color = new Color(1f, 1f, 1f, 0.9f * (1f - e));
        if (rueda != null) GUI.DrawTexture(new Rect(casa.x - tamR / 2f, casa.y - tamR / 2f, tamR, tamR), rueda, ScaleMode.ScaleToFit, true);
        GUI.color = Color.white;
        if (e < 0.05f)
        {
            if (!enfriando && !PuzzleBloqueaJuego && TutorialHecho(j)) return;
            string pista = enfriando ? "espera " + restante.ToString("0.0") + " s" : "tarjetas";
            Estilo.Atajos(casa.x - 50f * s, casa.y + tamR / 2f + 2f * s, 20f * s, s, true, new[] { j == 0 ? "Q" : "L", pista });
            return;
        }

        // en el acertijo se abre debajo del panel, para no tapar la pregunta ni las pistas
        bool enPuzzle = PuzzleBloqueaJuego;
        Vector2 destino = r.center;
        float kMax = Mathf.Min(1.2f, r.height / (360f * s));
        if (enPuzzle) CentroAnilloPuzzle(j, r, s, out destino, out kMax);

        // velo sobre la pantalla del jugador para que el anillo destaque (en el acertijo, solo debajo del panel)
        Rect velo = enPuzzle ? new Rect(r.x, limitePanelPuzzle[j], r.width, r.yMax - limitePanelPuzzle[j]) : r;
        GUI.color = new Color(Estilo.Noche.r, Estilo.Noche.g, Estilo.Noche.b, 0.35f * e);
        GUI.DrawTexture(velo, Texture2D.whiteTexture);
        GUI.color = Color.white;

        Vector2 c = Vector2.Lerp(casa, destino, e);
        float k = Mathf.Lerp(0.3f, kMax, e);   // crece al llegar a su sitio
        float Rk = R * k;
        float d = (R + 52f * s) * 2f * k;
        GUI.color = new Color(Arte.Crema.r, Arte.Crema.g, Arte.Crema.b, 0.92f * e);
        GUI.DrawTexture(new Rect(c.x - d / 2f, c.y - d / 2f, d, d), Arte.Circulo.texture);
        Color borde = Estilo.Oro; borde.a = 0.8f * e;
        GUI.DrawTexture(new Rect(c.x - d / 2f, c.y - d / 2f, d, d), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, borde, 2f * s, d / 2f);
        GUI.color = Color.white;
        for (int i = 0; i < 7; i++)
        {
            float ang = (-90f + i * 360f / 7f) * Mathf.Deg2Rad;
            Vector2 p = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Rk;
            bool elegida = (i == sel[j]);
            float salto = elegida ? 1f + 0.3f * Mathf.Clamp01(1f - (Time.unscaledTime - tGiro[j]) / 0.2f) : 1f;
            float tam = (elegida ? 76f : 52f) * s * k * salto;
            if (elegida)
            {
                float halo = tam + 18f * s * k;
                GUI.color = new Color(Arte.Ocre.r, Arte.Ocre.g, Arte.Ocre.b, (0.55f + 0.2f * Mathf.Sin(Time.unscaledTime * 6f)) * e);
                GUI.DrawTexture(new Rect(p.x - halo / 2f, p.y - halo / 2f, halo, halo), Arte.Circulo.texture);
            }
            bool permitida = (!PuzzleBloqueaJuego || !puzzlePuerta.EnConfirmacion || i == 5 || i == 6) && Elegible(j, i);
            Tarjeta(i, new Rect(p.x - tam / 2f, p.y - tam / 2f, tam, tam), (permitida ? (enfriando ? 0.45f : 1f) : 0.20f) * e);
        }
        if (e > 0.6f)
        {
            float al = (e - 0.6f) / 0.4f;
            GUIStyle st = new GUIStyle(estCentro);
            st.normal.textColor = Estilo.Tinta;
            GUI.color = new Color(1f, 1f, 1f, al);
            GUI.Label(new Rect(c.x - 80f * s, c.y - 16f * s, 160f * s, 30f * s), NombresCarta[sel[j]], st);
            if (enfriando)
                GUI.Label(new Rect(c.x - 80f * s, c.y + 10f * s, 160f * s, 24f * s), "espera " + restante.ToString("0.0") + " s", st);
            GUI.color = Color.white;
            if (anillo[j])
                Estilo.AtajosCentrados(new Rect(c.x - 200f * s, c.y + d / 2f + 10f * s, 400f * s, 28f * s), 24f * s, s, true,
                    new[] { Entrada.Caminar(j), "elegir", Entrada.Nombre(j, Entrada.Accion.Tarjetas), "suelta para enviar" }, -1, al);
        }
        GUI.color = Color.white;
    }

    // Al enviar: la tarjeta salta en el centro con un destello, aparece "¡Enviaste Estrella!" y sale volando
    // hacia el compañero. Si aún no se puede enviar, la rueda tiembla y se avisa cuánto falta.
    void DibujarEnvio(int j, Rect r, float s)
    {
        float t = Time.time - tEnvio[j];
        if (t >= 0f && t < 1.5f)
        {
            Vector2 c = r.center;
            if (PuzzleBloqueaJuego) { float kk; CentroAnilloPuzzle(j, r, s, out c, out kk); }
            float pop = Estilo.Suave(t / 0.25f);
            float vuela = Estilo.Suave((t - 0.55f) / 0.7f);
            // anillo de luz que se expande
            float onda = Mathf.Clamp01(t / 0.6f);
            float d = Mathf.Lerp(60f, 320f, onda) * s;
            GUI.color = new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.55f * (1f - onda));
            GUI.DrawTexture(new Rect(c.x - d / 2f, c.y - d / 2f, d, d), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, GUI.color, 6f * s, d / 2f);
            GUI.color = Color.white;
            // la tarjeta: crece, se queda un instante y vuela hacia arriba a la derecha
            Vector2 destino = BurbujaVisible && j == jugadorSolo ? RectBurbuja().center
                            : j == 0 ? new Vector2(r.xMax + 40f * s, r.center.y - 90f * s) : new Vector2(r.x - 40f * s, r.center.y - 90f * s);
            Vector2 p = Vector2.Lerp(c, destino, vuela);
            float tam = Mathf.Lerp(40f, 150f, pop) * Mathf.Lerp(1f, 0.35f, vuela) * s;
            float alfa = 1f - Estilo.Suave((t - 1.1f) / 0.4f);
            Texture2D brillo = Arte.Tex("destellos");
            if (brillo != null && t < 0.9f)
            {
                float bt = tam * 1.7f;
                GUI.color = new Color(1f, 1f, 1f, 0.8f * (1f - t / 0.9f));
                GUI.DrawTexture(new Rect(p.x - bt / 2f, p.y - bt / 2f, bt, bt), brillo, ScaleMode.ScaleToFit, true);
                GUI.color = Color.white;
            }
            Tarjeta(ultimaEnviada[j], new Rect(p.x - tam / 2f, p.y - tam / 2f, tam, tam), alfa);
            // texto de confirmación
            float at = Estilo.Suave(t / 0.2f) * (1f - Estilo.Suave((t - 1.1f) / 0.4f));
            Rect et = new Rect(c.x - 200f * s, c.y + 90f * s, 400f * s, 40f * s);
            TextoMagico(et, "¡Enviaste <b>" + NombresCarta[ultimaEnviada[j]] + "</b>!", 24f * s, j == 1 || PuzzleBloqueaJuego, at);
        }

        float tf = Time.time - tFallo[j];
        if (tf >= 0f && tf < 1.4f)
        {
            float restante = Mathf.Max(0f, enfriaHasta[j] - Time.time);
            float af = 1f - Estilo.Suave((tf - 1f) / 0.4f);
            float tiembla = Mathf.Sin(tf * 60f) * 6f * s * Mathf.Clamp01(1f - tf / 0.4f);
            Rect ef = new Rect(r.x + 20f * s + tiembla, r.yMax - 300f * s, 320f * s, 34f * s);
            TextoMagico(ef, "Espera " + restante.ToString("0.0") + " s…", 20f * s, j == 1 || PuzzleBloqueaJuego, af);
        }
    }

    // Tarjetas recibidas, sin cajas: la nueva llega volando (en solitario sale de la nube del compañero, en pareja
    // baja desde arriba), se queda flotando con un resplandor y su nombre debajo, y estalla en destellos al llegar.
    // Las anteriores quedan a su lado, pequeñas y abiertas en abanico, y se desvanecen al caducar.
    void DibujarMensajes(int j, Rect r, float s)
    {
        if (cola[j].Count == 0) return;
        float T = Time.time, mov = reducirMov ? 0.2f : 1f;
        bool nube = BurbujaVisible && j == jugadorSolo;
        Rect b = nube ? RectBurbuja() : new Rect();
        float grande = 78f * s, chica = 46f * s;
        Vector2 slot0 = nube ? new Vector2(b.x - grande * 0.5f - 22f * s, b.y + b.height * 0.5f)
                             : new Vector2(r.xMax - grande * 0.5f - 26f * s, r.y + 70f * s);
        Vector2 origen = nube ? b.center : new Vector2(slot0.x, r.y - grande);
        bool noche = j == 1;
        for (int i = cola[j].Count - 1; i >= 0; i--)
        {
            Msg m = cola[j][i];
            float edad = T - m.t;
            float restante = Caducidad - edad;
            float alfa = Mathf.Clamp01(restante / 1.2f) * (i == 0 ? 1f : 0.8f);
            float llega = reducirMov ? 1f : Estilo.Suave(edad / 0.45f);
            float tamFinal = i == 0 ? grande : chica;
            Vector2 slot = i == 0 ? slot0
                : new Vector2(slot0.x - grande * 0.5f - 16f * s - chica * 0.5f - (i - 1) * (chica + 8f * s), slot0.y + 10f * s);
            Vector2 p = Vector2.Lerp(origen, slot, llega);
            p.y -= Mathf.Sin(llega * Mathf.PI) * 30f * s * mov;                    // vuela en arco
            if (i == 0) p.y += Mathf.Sin(T * 2f) * 3f * s * mov;                    // y luego flota
            float tam = Mathf.Lerp(tamFinal * 0.4f, tamFinal, llega);
            if (i == 0)
            {
                float late = 0.6f + 0.4f * Mathf.Sin(T * 3f);
                float g = tam * 1.9f;
                GUI.color = new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.55f * late * alfa);
                GUI.DrawTexture(new Rect(p.x - g / 2f, p.y - g / 2f, g, g), Arte.BrilloSuave);
                GUI.color = Color.white;
            }
            float giro = i == 0 ? Mathf.Sin(T * 1.5f) * 3f * mov : -8f - i * 4f;   // las viejas, en abanico
            Matrix4x4 antes = GUI.matrix;
            GUIUtility.RotateAroundPivot(giro, p);
            Tarjeta(m.carta, new Rect(p.x - tam / 2f, p.y - tam / 2f, tam, tam), alfa);
            GUI.matrix = antes;
            if (i == 0)
            {
                TextoMagico(new Rect(p.x - 90f * s, p.y + tam / 2f + 4f * s, 180f * s, 26f * s), NombresCarta[m.carta], 18f * s, noche, alfa * llega);
                if (edad > 0.4f && edad < 1.1f) Estallido(slot, (edad - 0.4f) / 0.7f, s);
            }
        }
        GUI.color = Color.white;
    }

    void GUIDiario(Rect todo, float s)
    {
        float t = Time.time - tFase;
        Diario.Dibujar(todo, s, sellos, diarioNivel, t, estPag, estPagTit, estCentro, "Los sellos se pegan en el diario…");   // pasa solo, sin pedir Enter
    }

    // Torbellino de cambio de nivel: hojas y pigmento que giran y se acercan; con "Reducir movimiento" es un fundido.
    void GUITransicion(Rect todo, float s)
    {
        float dur = reducirMov ? 1.2f : 3.2f;
        float t = Mathf.Clamp01((Time.time - tFase) / dur);
        float a = (t < 0.15f) ? t / 0.15f : (t > 0.85f ? (1f - t) / 0.15f : 1f);
        Texture2D tx = Arte.Tex("torbellino");
        if (tx != null)
        {
            if (reducirMov) Foto("torbellino", todo, a);
            else
            {
                Vector2 c = todo.center;
                float k = Mathf.Lerp(1.6f, 2.8f, t);
                float w = todo.width * k, h = w * tx.height / tx.width;
                Matrix4x4 m = GUI.matrix;
                GUIUtility.RotateAroundPivot(t * 220f, c);
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(new Rect(c.x - w / 2f, c.y - h / 2f, w, h), tx, ScaleMode.StretchToFill, true);
                GUI.matrix = m;
                GUI.color = Color.white;
            }
        }
        RemolinoPersonajes(todo, t, s, a);
        string destino = destinoTrans == 0 ? "Nivel 2 · El camino de las manchas" : (destinoTrans == 1 ? "Nivel 3 · El eco del color" : "Final");
        Leyenda(todo, s, "El cuaderno pasa de página…  " + destino, estCentro, a);
    }

    void GUIFinal(Rect todo, float s)
    {
        float t = Time.time - tFase;
        float dur = DuracionFinal[Mathf.Clamp(finalPag, 0, DuracionFinal.Length - 1)];
        float entra = Estilo.Suave(t / 0.9f);
        float sale = finalPag < 2 ? 1f - Estilo.Suave((t - dur + 0.6f) / 0.6f) : 1f;

        // fondo negro bajo todo: los fundidos van hacia la noche, no hacia el blanco
        GUI.color = Color.black;
        GUI.DrawTexture(todo, Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (finalPag == 0)
        {
            FotoPantalla("jardin", todo, entra * sale);
            Leyenda(todo, s, "Tras el tercer eco, el color volvió a llenarlo todo.", estCentro, Estilo.Suave((t - 0.8f) / 0.8f) * sale);
        }
        else if (finalPag == 1)
        {
            FotoPantalla("union", todo, entra * sale);
            Leyenda(todo, s, "“Eran la misma mancha.”", estGrande, Estilo.Suave((t - 0.8f) / 1f) * sale);
        }
        else if (finalPag == 2)
        {
            GUI.color = new Color(1f, 1f, 1f, entra);
            Diario.Dibujar(todo, s, sellos, 0, 0f, estPag, estPagTit, estCentro,
                Diario.Coleccion(sellos) >= 6 ? "¡El diario está completo: 6 de 6 sellos!" : "Tu diario: " + Diario.Coleccion(sellos) + " de 6 sellos. ¡La próxima vez búscalos todos!");
            GUI.color = Color.white;
        }
        else if (finalPag == 3)
        {
            // el remolino se lleva la escena y todo se vuelve negro
            Texture2D tx = Arte.Tex("torbellino");
            float p = Mathf.Clamp01(t / dur);
            if (tx != null)
            {
                if (reducirMov) FotoPantalla("torbellino", todo, 1f);
                else
                {
                    Vector2 c = todo.center;
                    float k = Mathf.Lerp(1.2f, 3.4f, p * p);
                    float w = Mathf.Max(todo.width, todo.height * tx.width / tx.height) * k, h = w * tx.height / tx.width;
                    Matrix4x4 m = GUI.matrix;
                    GUIUtility.RotateAroundPivot(p * p * 540f, c);
                    GUI.DrawTexture(new Rect(c.x - w / 2f, c.y - h / 2f, w, h), tx, ScaleMode.StretchToFill, true);
                    GUI.matrix = m;
                }
            }
            RemolinoPersonajes(todo, p, s, 1f);
            GUI.color = new Color(0f, 0f, 0f, Estilo.Suave((t - 0.9f) / (dur - 1.1f)));
            GUI.DrawTexture(todo, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        else
        {
            // "Fin" sobre negro, y de vuelta al menú
            float a = Estilo.Suave(t / 0.9f) * (1f - Estilo.Suave((t - dur + 0.8f) / 0.8f));
            estGrande.fontSize = Mathf.RoundToInt(64f * s);
            Color previo = estGrande.normal.textColor;
            estGrande.normal.textColor = Estilo.Oro;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(0, todo.height * 0.38f, todo.width, todo.height * 0.2f), "Fin", estGrande);
            GUI.color = Color.white;
            estGrande.normal.textColor = previo;
            Estilo.Separador(new Vector2(todo.center.x, todo.height * 0.6f), 160f * s * a, s, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, a));
        }
    }

    // Numa y Lumo girando en el remolino: dan vueltas uno frente al otro y la espiral los lleva al centro.
    // p: avance de 0 a 1. Con "Movimiento suave" solo flotan a los lados y se desvanecen.
    void RemolinoPersonajes(Rect todo, float p, float s, float alfa)
    {
        string[] imgs = { "Personajes/numa_cae", "Personajes/lumo_salta" };
        Vector2 c = todo.center;
        float lado = Mathf.Min(todo.width, todo.height);
        for (int k = 0; k < 2; k++)
        {
            Texture2D tx = Arte.Tex(imgs[k]);
            if (tx == null) continue;
            float h = Mathf.Lerp(0.3f, 0.1f, p) * lado;
            float w = h * tx.width / tx.height;
            Vector2 pos;
            float giro;
            if (reducirMov)
            {
                pos = c + new Vector2((k == 0 ? -1f : 1f) * lado * 0.28f, Mathf.Sin(Time.time * 2f + k) * 6f * s);
                giro = 0f;
            }
            else
            {
                float ang = (p * 900f + k * 180f) * Mathf.Deg2Rad;
                float radio = Mathf.Lerp(0.33f, 0.03f, Mathf.Pow(p, 1.2f)) * lado;
                pos = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.75f) * radio;
                giro = p * 720f * (k == 0 ? 1f : -1f);
            }
            float a = alfa * (1f - Estilo.Suave((p - 0.8f) / 0.2f));
            Matrix4x4 m = GUI.matrix;
            if (giro != 0f) GUIUtility.RotateAroundPivot(giro, pos);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(new Rect(pos.x - w / 2f, pos.y - h / 2f, w, h), tx, ScaleMode.ScaleToFit, true);
            GUI.matrix = m;
            GUI.color = Color.white;
        }
    }

    // Frase del final en un panel ajustado a su largo, abajo y al centro.
    void Leyenda(Rect todo, float s, string texto, GUIStyle st, float alfa)
    {
        if (alfa <= 0.01f) return;
        float w = st.CalcSize(new GUIContent(texto)).x + 60f * s;
        float h = st.fontSize * 1.6f + 16f * s;
        Rect r = new Rect((todo.width - w) * 0.5f, todo.height - h - 30f * s, w, h);
        Estilo.Panel(r, s, alfa);
        GUI.color = new Color(1f, 1f, 1f, alfa);
        TextAnchor previo = st.alignment;
        st.alignment = TextAnchor.MiddleCenter;
        GUI.Label(r, texto, st);
        st.alignment = previo;
        GUI.color = Color.white;
    }
}
