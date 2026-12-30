using UnityEngine;
using ElReverso.Core;

// Numa (Anverso) y Lumo (Reverso). Plataformas 2D: se mueven en X y caen con gravedad.
// Valores de la tabla 30 del GDD: Numa 4,5 u/s, Lumo 3,5 u/s, aceleración de ~8 cuadros.
// Controlador de plataformas (GDD 7.17): salto variable (se corta al soltar la tecla), coyote time de 0,1 s,
// búfer de salto de 0,15 s, detección de suelo con un círculo en los pies y plataformas móviles.
// Dibujo: cada estado (reposo, moverse, saltar, pedir, anclarse, dudar, celebrar) usa una pose completa
// de la hoja de personaje (Resources/Arte/Personajes), que ya trae la cara dibujada.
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

    public static bool reducirMovimiento;

    public int jugador;          // 0 = Numa, 1 = Lumo
    public bool esNuma;
    public float velMax = 4.5f;
    [System.NonSerialized] public float prisa = 1f;     // el compañero corre un poco más cuando se queda atrás
    public float fuerzaSalto = 0f;
    public int saltosAire;       // saltos extra en el aire (Lumo, en los niveles 2 y 3: pulsar otra vez salta más alto)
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
    public const float HuecoSuelo = 0.05f;   // la física deja este aire entre el cuerpo y el suelo: el dibujo lo baja para pisar
    const float LargoPaso = 1.25f;           // unidades que avanza un paso completo (los dos pies)

    public Transform cuerpo;     // hijo con el dibujo (pivote en los pies)
    public SpriteRenderer render, sombra, aro, aviso;
    public Pose[] pasos;         // cuadros del paso, en orden
    public Pose cuerpoBase, salto, ancla, celebra, duda, pedido, sopla;
    public float escalaDibujo = 1f;              // en los niveles 2 y 3 el dibujo es algo mayor, en proporción con las ilustraciones
    public Sprite aroNormal, aroFiesta;
    public float altoCapsula = 1.3f;
    public Vector2 ultimoSeguro;

    Rigidbody2D rb;
    CapsuleCollider2D cap;
    float fase, camino, coyote, bufer, dudaHasta, tempHasta, avisoHasta;
    Pose temp;
    bool enSuelo, saltando, cortar, mantPrev, paralizado;
    int saltosHechos;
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

    // Quien recibe una tarjeta ve un "!"; con "No entiendo" pone cara de duda.
    void AlRecibirTarjeta(CardReceived e)
    {
        if (e.jugador != jugador) return;
        Avisar(3f);
        if (e.carta == 6) MostrarDuda(2.5f);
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
        if (enSuelo) { coyote = Coyote; saltando = false; saltosHechos = 0; } else coyote -= dt;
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
        float aceleracion = Mathf.Max(velMax, 4.5f) / (8f / 60f);   // velocidad máxima en ~8 cuadros (también con el hongo Lento)
        float vPlat = (enSuelo && plataforma != null) ? plataforma.Velocidad.x : 0f;      // quien va sobre una plataforma móvil la acompaña
        v.x = Mathf.MoveTowards(v.x, dirX * velMax * prisa + vPlat, aceleracion * dt);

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
        else if (fuerzaSalto > 0f && bufer > 0f && !enSuelo && saltosHechos < saltosAire)
        {
            // segundo salto en el aire, un poco más alto, con un destello
            v.y = fuerzaSalto * 1.12f;
            saltosHechos++;
            AudioManager.Efecto("salto");
            bufer = 0f;
            saltando = true;
            cortar = false;
            if (PrototipoNivel1.I != null) PrototipoNivel1.I.DestelloEn(transform.position + Vector3.down * altoCapsula * 0.5f, jugador == 1);
        }
        else if (cortar)
        {
            // salto variable: si se soltó la tecla mientras sube, se corta la velocidad vertical
            if (v.y > 0f) v.y *= CorteSalto;
            cortar = false;
            saltando = false;
        }
        // en una rampa o escalera el paso sigue la pendiente: ni se frena contra ella ni resbala al quedarse quieto
        Vector2 n = Vector2.up;
        bool enRampa = !anclado && !saltando && enSuelo && v.y <= 0.5f && Pendiente(dirX, out n);
        if (enRampa)
        {
            if (Mathf.Abs(dirX) < 0.01f && vPlat == 0f) v = Vector2.zero;
            else v.y = -n.x / n.y * v.x;
        }
        // en una rampa la gravedad no lo arrastra hacia atrás: el paso ya sigue la pendiente
        if (gravedad0 < 0f) gravedad0 = rb.gravityScale;
        rb.gravityScale = enRampa ? 0f : gravedad0;
        rb.linearVelocity = v;
    }

    float gravedad0 = -1f;
    readonly RaycastHit2D[] bajoPies = new RaycastHit2D[4];

    // Inclinación del suelo: bajo los pies y un poco por delante, hacia donde camina. Se queda con la más empinada,
    // así al llegar al pie de una escalera ya sube por ella en vez de frenarse contra el escalón.
    bool Pendiente(float dirX, out Vector2 normal)
    {
        normal = Vector2.up;
        bool hay = false;
        Vector2 pies = (Vector2)transform.position + Vector2.down * (altoCapsula * 0.5f - 0.15f);
        float delante = Mathf.Abs(dirX) > 0.01f ? Mathf.Sign(dirX) * 0.35f : 0f;
        for (int r = 0; r < (delante != 0f ? 2 : 1); r++)
        {
            Vector2 desde = pies + new Vector2(r * delante, 0.2f * r);
            int k = Physics2D.Raycast(desde, Vector2.down, filtro, bajoPies, 0.45f + 0.35f * r);
            for (int i = 0; i < k; i++)
            {
                Collider2D c = bajoPies[i].collider;
                if (c == null || c == cap || c.isTrigger) continue;
                Vector2 nn = bajoPies[i].normal;
                if (nn.y > 0.45f && nn.y < 0.995f && (!hay || nn.y < normal.y)) { normal = nn; hay = true; }
                break;
            }
        }
        return hay;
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

        float vSuelo = vx - (plataforma != null ? plataforma.Velocidad.x : 0f);   // sobre una plataforma móvil, quieto es quieto

        // ---- qué dibujo toca
        Pose p;
        if (celebrando) p = celebra;
        else if (t < tempHasta) p = temp;
        else if (anclado) p = ancla;
        else if (t < dudaHasta) p = duda;
        else if (!enSuelo) p = salto;
        else if (Mathf.Abs(vSuelo) > 0.3f)
        {
            // camina: los pies avanzan con la distancia recorrida, así pisan el suelo en vez de deslizarse
            camino = Mathf.Repeat(camino + Mathf.Abs(vSuelo) * Time.deltaTime / LargoPaso, 1f);
            p = pasos[(int)(camino * pasos.Length) % pasos.Length];
        }
        else p = cuerpoBase;
        if (p.sp == null) p = cuerpoBase;

        if (render.sprite != p.sp) render.sprite = p.sp;
        float baseS = p.upp * 100f * escalaDibujo;  // los dibujos usan 100 píxeles por unidad
        if (p.voltea && Mathf.Abs(vx) > 0.1f) render.flipX = vx < 0f;
        else if (!p.voltea) render.flipX = false;

        // "Respirar" suave; con Reducir movimiento solo cambia un poco la escala (GDD)
        fase += Time.deltaTime * (anclado ? 1.5f : 3f + Mathf.Abs(vx));
        float k = (reducirMovimiento ? 0.01f : 0.03f) * Mathf.Sin(fase);
        cuerpo.localScale = new Vector3(baseS * (1f - k), baseS * (1f + k), 1f);

        // ---- sombra y aro de anclaje (en el suelo, bajo los pies)
        Vector3 pies = new Vector3(transform.position.x, transform.position.y - altoCapsula * 0.5f - HuecoSuelo + 0.03f, 0f);
        if (sombra != null)
        {
            sombra.transform.position = pies;
            Color c = sombra.color;
            c.a = enSuelo ? 0.8f : 0.2f;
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
    public void Pedir(float segundos) { temp = pedido; tempHasta = Time.time + segundos; }
    public void Soplar(float segundos) { if (sopla.sp != null) { temp = sopla; tempHasta = Time.time + segundos; } }
    public int Mira { get { return render != null && render.flipX ? -1 : 1; } }    // 1 = derecha, -1 = izquierda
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

    // Tras un tropiezo vuelve un paso atrás (hacia el último punto seguro), no lejos: así no "desaparece".
    void Reaparecer()
    {
        paralizado = false;
        Vector2 aqui = transform.position;
        Vector2 destino = Mathf.Abs(ultimoSeguro.x - aqui.x) < 2.5f ? ultimoSeguro
            : new Vector2(aqui.x + Mathf.Clamp(ultimoSeguro.x - aqui.x, -1.4f, 1.4f), aqui.y + 0.4f);
        if (PrototipoNivel1.I != null) PrototipoNivel1.I.Destello(destino, esNuma ? "destellos" : "lumo_destellos", 1.4f);
        Teletransportar(destino);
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
