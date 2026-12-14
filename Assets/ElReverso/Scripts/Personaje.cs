using UnityEngine;
using ElReverso.Core;

// Numa (Anverso) y Lumo (Reverso). Plataformas 2D: se mueven en X y caen con gravedad.
// Valores de la tabla 30 del GDD: Numa 4,5 u/s, Lumo 3,5 u/s, aceleración de ~8 cuadros.
// Controlador de plataformas (GDD 7.17): salto variable (se corta al soltar la tecla), coyote time de 0,1 s,
// búfer de salto de 0,15 s, detección de suelo con un círculo en los pies y plataformas móviles.
// Dibujo: en reposo es un CUERPO + una CARA que cambia según la emoción (y parpadea);
// al moverse, saltar, pedir, anclarse o celebrar se usan las poses completas de la hoja de personaje.
[RequireComponent(typeof(Rigidbody2D))]
public class Personaje : MonoBehaviour
{
    [System.Serializable]
    public struct Pose
    {
        public Sprite sp;
        public float upp;        // unidades de mundo por píxel del dibujo
        public bool voltea;      // si se refleja según la dirección
    }

    // Emociones = índice de cara: 0 normal, 1 calma/concentrado, 2 feliz, 3 duda/preocupación
    public const int EmoNormal = 0, EmoCalma = 1, EmoFeliz = 2, EmoDuda = 3;

    public static bool reducirMovimiento;

    public int jugador;          // 0 = Numa, 1 = Lumo
    public bool esNuma;
    public float velMax = 4.5f;
    public float fuerzaSalto = 0f;
    public bool anclado;
    public bool controlBot;
    public Vector2 ordenBot;
    public bool bloqueado;       // el anillo de tarjetas está abierto
    public bool sinMover, sinSaltar;   // el tutorial guiado solo deja usar la tecla que está enseñando
    public bool celebrando;
    public Interruptor interruptorActual;
    public const float CorteSalto = 0.5f;    // al soltar el salto mientras sube, la velocidad vertical se multiplica por 0,5
    public const float Coyote = 0.1f;
    public const float Bufer = 0.15f;

    public Transform cuerpo;     // hijo con el dibujo (pivote en los pies)
    public SpriteRenderer render, cara, sombra, aro, aviso;
    public Pose cuerpoBase, aplasta, estira, salto, ancla, celebra, duda, pedido;
    public Sprite[] caras = new Sprite[4];
    public float caraUpp = 0.0045f;
    public float caraY = 0.70f;          // altura de la cara sobre el cuerpo (fracción)
    public Sprite aroNormal, aroFiesta;
    public float altoCapsula = 1.3f;
    public Vector2 ultimoSeguro;

    Rigidbody2D rb;
    CapsuleCollider2D cap;
    float fase, coyote, bufer, dudaHasta, tempHasta, emoHasta, avisoHasta, proxParpadeo, parpadeoHasta;
    int emo;
    Pose temp;
    bool enSuelo, saltando, cortar, mantPrev, paralizado;
    PlataformaMovil plataforma;
    float tropiezoHasta;
    int causaTropiezo;
    readonly Collider2D[] tmp = new Collider2D[8];
    ContactFilter2D filtro;

    public bool EnSuelo { get { return enSuelo; } }
    public Vector2 Velocidad { get { return rb.linearVelocity; } }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        cap = GetComponent<CapsuleCollider2D>();
        rb.gravityScale = 3f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        filtro = new ContactFilter2D();
        filtro.useTriggers = false;
        ultimoSeguro = transform.position;
        proxParpadeo = Time.time + Random.Range(2f, 4f);
    }

    void OnEnable()
    {
        EventManager.Subscribe<CardReceived>(AlRecibirTarjeta);
        EventManager.Subscribe<CardSent>(AlEnviarTarjeta);
    }

    void OnDisable()
    {
        EventManager.Unsubscribe<CardReceived>(AlRecibirTarjeta);
        EventManager.Unsubscribe<CardSent>(AlEnviarTarjeta);
    }

    // Quien recibe una tarjeta ve un "!" y cambia de cara.
    void AlRecibirTarjeta(CardReceived e)
    {
        if (e.jugador != jugador) return;
        Avisar(3f);
        if (e.carta == 5) Emocion(EmoFeliz, 2.5f);
        else if (e.carta == 6) Emocion(EmoDuda, 2.5f);
        else Emocion(EmoCalma, 1.5f);
    }

    // Numa levanta los brazos al pedir un símbolo.
    void AlEnviarTarjeta(CardSent e)
    {
        if (e.jugador == jugador && esNuma && e.carta < 3) Pedir(0.9f);
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        bool tocaSuelo = ComprobarSuelo();
        enSuelo = tocaSuelo && rb.linearVelocity.y <= 0.5f;
        if (enSuelo) { coyote = Coyote; saltando = false; } else coyote -= dt;
        bufer -= dt;

        if (paralizado)
        {
            rb.linearVelocity = (plataforma != null) ? plataforma.Velocidad : Vector2.zero;
            if (Time.time >= tropiezoHasta) Reaparecer();
            return;
        }

        float dirX = 0f;
        if (!anclado && !bloqueado)
            dirX = controlBot ? Mathf.Clamp(ordenBot.x, -1f, 1f) : (sinMover ? 0f : Entrada.Mover(jugador).x);

        Vector2 v = rb.linearVelocity;
        float aceleracion = velMax / (8f / 60f);   // velocidad máxima en ~8 cuadros
        float vPlat = (enSuelo && plataforma != null) ? plataforma.Velocidad.x : 0f;      // quien va sobre una plataforma móvil la acompaña
        v.x = Mathf.MoveTowards(v.x, dirX * velMax + vPlat, aceleracion * dt);

        if (anclado)
        {
            v = new Vector2(vPlat, 0f);
        }
        else if (fuerzaSalto > 0f && bufer > 0f && coyote > 0f)
        {
            v.y = fuerzaSalto;
            AudioManager.Efecto("salto");
            bufer = 0f;
            coyote = 0f;
            saltando = true;
            cortar = false;
        }
        else if (cortar)
        {
            // salto variable: si se soltó la tecla mientras sube, se corta la velocidad vertical
            if (v.y > 0f) v.y *= CorteSalto;
            cortar = false;
            saltando = false;
        }
        rb.linearVelocity = v;
    }

    bool ComprobarSuelo()
    {
        Vector2 pies = (Vector2)transform.position + Vector2.down * (altoCapsula * 0.5f - 0.05f);
        int n = Physics2D.OverlapCircle(pies, 0.22f, filtro, tmp);
        bool suelo = false;
        PlataformaMovil encontrada = null;
        for (int i = 0; i < n; i++)
        {
            if (tmp[i] == null || tmp[i] == cap || tmp[i].attachedRigidbody == rb) continue;
            suelo = true;
            if (tmp[i].attachedRigidbody != null)
            {
                PlataformaMovil pm = tmp[i].attachedRigidbody.GetComponent<PlataformaMovil>();
                if (pm != null) encontrada = pm;
            }
        }
        if (encontrada != plataforma)
        {
            if (encontrada != null) EventManager.Publish(new PlatformRideStarted(jugador));
            else EventManager.Publish(new PlatformRideEnded(jugador));
            plataforma = encontrada;
        }
        return suelo;
    }

    void Update()
    {
        if (fuerzaSalto > 0f && !anclado && !bloqueado && !paralizado)
        {
            // salto: pulsar arma el búfer; soltar mientras sube lo corta (el compañero usa ordenBot.y)
            bool mant = controlBot ? ordenBot.y > 0.5f : (!sinSaltar && Entrada.SaltoMantiene(jugador));
            bool pulsa = controlBot ? (mant && !mantPrev) : (!sinSaltar && Entrada.Salto(jugador));
            if (pulsa) bufer = Bufer;
            if (saltando && !mant) cortar = true;
            mantPrev = mant;
        }
        else if (controlBot) mantPrev = ordenBot.y > 0.5f;    // el compañero también "suelta" mientras tropieza o está anclado
        if (render == null || cuerpo == null) return;
        float vx = rb.linearVelocity.x;
        float t = Time.time;

        // ---- qué dibujo toca
        Pose p;
        bool compuesto = false;
        if (celebrando) p = celebra;
        else if (t < tempHasta) p = temp;
        else if (anclado) p = ancla;
        else if (t < dudaHasta) p = duda;
        else if (!enSuelo) p = salto;
        else if (Mathf.Abs(vx) > 0.3f) p = (Mathf.Sin(t * 12f) > 0f) ? aplasta : estira;   // alterna los dos cuadros de movimiento
        else { p = cuerpoBase; compuesto = true; }
        if (p.sp == null) { p = cuerpoBase; compuesto = true; }

        if (render.sprite != p.sp) render.sprite = p.sp;
        float baseS = p.upp * 100f;                 // los dibujos usan 100 píxeles por unidad
        if (p.voltea && Mathf.Abs(vx) > 0.1f) render.flipX = vx < 0f;
        else if (!p.voltea) render.flipX = false;

        // "Respirar" suave; con Reducir movimiento solo cambia un poco la escala (GDD)
        fase += Time.deltaTime * (anclado ? 1.5f : 3f + Mathf.Abs(vx));
        float k = (reducirMovimiento ? 0.01f : 0.03f) * Mathf.Sin(fase);
        cuerpo.localScale = new Vector3(baseS * (1f - k), baseS * (1f + k), 1f);

        // ---- cara
        if (cara != null)
        {
            cara.enabled = compuesto;
            if (compuesto)
            {
                int e = emo;
                if (t > emoHasta) e = EmoNormal;
                if (t >= proxParpadeo) { parpadeoHasta = t + 0.13f; proxParpadeo = t + Random.Range(2.5f, 5f); }
                if (t < parpadeoHasta && e == EmoNormal) e = EmoCalma;      // parpadeo
                Sprite sc = caras[Mathf.Clamp(e, 0, caras.Length - 1)];
                if (sc != null && cara.sprite != sc) cara.sprite = sc;
                float altoCuerpo = (cuerpoBase.sp != null) ? cuerpoBase.sp.bounds.size.y : 1f;
                cara.transform.localPosition = new Vector3(0f, altoCuerpo * caraY, 0f);
                float rel = caraUpp / Mathf.Max(0.0001f, cuerpoBase.upp);
                cara.transform.localScale = new Vector3(rel, rel, 1f);
            }
        }

        // ---- sombra y aro de anclaje (en el suelo, bajo los pies)
        Vector3 pies = new Vector3(transform.position.x, transform.position.y - altoCapsula * 0.5f + 0.04f, 0f);
        if (sombra != null)
        {
            sombra.transform.position = pies;
            Color c = sombra.color;
            c.a = enSuelo ? 0.55f : 0.22f;
            sombra.color = c;
        }
        if (aro != null)
        {
            bool vis = anclado || celebrando;
            aro.enabled = vis;
            if (vis)
            {
                Sprite sa = celebrando ? aroFiesta : aroNormal;
                if (sa != null && aro.sprite != sa) aro.sprite = sa;
                aro.transform.position = pies + new Vector3(0f, 0.03f, 0f);
                float pulso = 1f + 0.08f * Mathf.Sin(t * 5f);
                float sx = 1.7f / Mathf.Max(0.01f, aro.sprite != null ? aro.sprite.bounds.size.x : 1f);
                aro.transform.localScale = new Vector3(sx * pulso, sx * 0.40f * pulso, 1f);   // anillo aplastado como un charco de luz
                Color ca = aro.color;
                ca.a = 0.75f + 0.2f * Mathf.Sin(t * 5f);
                aro.color = ca;
            }
        }

        // ---- icono "!" al recibir una tarjeta
        if (aviso != null)
        {
            bool vis = t < avisoHasta;
            aviso.enabled = vis;
            if (vis)
            {
                float alto = (cuerpoBase.sp != null) ? cuerpoBase.sp.bounds.size.y * cuerpoBase.upp * 100f : 1.4f;
                aviso.transform.position = transform.position + new Vector3(0.55f, -altoCapsula * 0.5f + alto + 0.15f + 0.08f * Mathf.Sin(t * 10f), 0f);
            }
        }
    }

    // ---- API
    public void Emocion(int e, float segundos) { emo = e; emoHasta = Time.time + segundos; }
    public void Pedir(float segundos) { temp = pedido; tempHasta = Time.time + segundos; }
    public void Avisar(float segundos) { avisoHasta = Time.time + segundos; }
    public void MostrarDuda(float segundos) { dudaHasta = Time.time + segundos; }

    // Anclarse o soltarse en un interruptor (habilidad de Lumo)
    public void Accion()
    {
        if (esNuma) return;

        if (anclado)
        {
            if (interruptorActual != null)
                interruptorActual.Soltar(this);
            else
                anclado = false;
        }
        else if (interruptorActual != null && !interruptorActual.bloqueado)
        {
            interruptorActual.Anclar(this);
            Emocion(EmoCalma, 1.5f);
        }
    }

    // Charco de tinta o vacío: la persona queda un instante aturdida y vuelve al último punto seguro, sin castigo.
    public void Tropezar(float segundos, int causa)
    {
        if (paralizado) return;
        paralizado = true;
        causaTropiezo = causa;
        tropiezoHasta = Time.time + segundos;
        interruptorActual = null;
        if (anclado) anclado = false;
        MostrarDuda(segundos + 0.3f);
        EventManager.Publish(new HazardHit(jugador, transform.position));
    }

    void Reaparecer()
    {
        paralizado = false;
        Teletransportar(ultimoSeguro);
        EventManager.Publish(new PlayerRespawned(jugador, causaTropiezo));
    }

    public bool Paralizado { get { return paralizado; } }
    public PlataformaMovil Plataforma { get { return enSuelo ? plataforma : null; } }   // la plataforma móvil que pisa

    public void Teletransportar(Vector2 pos)
    {
        transform.position = new Vector3(pos.x, pos.y, 0f);
        rb.position = pos;
        rb.linearVelocity = Vector2.zero;
    }
}
