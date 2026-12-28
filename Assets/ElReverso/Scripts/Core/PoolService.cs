using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using ElReverso.Core;

// Efecto breve reutilizable (destello, salpicadura, gota de tinta lanzada).
// Nunca se destruye durante el nivel: al terminar vuelve a su pool.
public class Efecto : MonoBehaviour
{
    public SpriteRenderer sr;
    public System.Action<Efecto> alTerminar;
    float t, dur;
    Vector3 desde, hasta, e0;
    bool vuela, vivo;

    public void Iniciar(Sprite sp, Vector2 pos, float alto, float duracion, bool vuelo, Vector2 destino)
    {
        sr.sprite = sp;
        float s = alto / Mathf.Max(0.01f, sp.bounds.size.y);
        e0 = new Vector3(s, s, 1f);
        transform.position = new Vector3(pos.x, pos.y, 0f);
        transform.localScale = e0;
        desde = transform.position;
        hasta = new Vector3(destino.x, destino.y, 0f);
        vuela = vuelo;
        dur = Mathf.Max(0.05f, duracion);
        t = 0f;
        vivo = true;
        sr.color = Color.white;
        int capa = LayerMask.NameToLayer(pos.x < 50f ? "Anverso" : "Reverso");
        if (capa >= 0) gameObject.layer = capa;
    }

    void Update()
    {
        if (!vivo) return;
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / dur);
        transform.localScale = e0 * (Personaje.reducirMovimiento ? 1f : Mathf.Lerp(0.6f, 1.25f, k));
        if (vuela) transform.position = Vector3.Lerp(desde, hasta, k);
        sr.color = new Color(1f, 1f, 1f, (1f - k * k) * 0.95f);
        if (k >= 1f)
        {
            vivo = false;
            if (alTerminar != null) alTerminar(this);
        }
    }
}

// Servicio de Object Pooling (GDD 7.21). Usa UnityEngine.Pool.ObjectPool<T>.
// Los pools se llenan al cargar el nivel. Escucha eventos del juego, de modo que quien los emite
// (interruptor, puente, charco, fantasmita) no conoce los pools.
//   VfxDestello    destellos al anclarse                (6 / 16)
//   VfxSalpicadura salpicadura del puente               (6 / 16)
//   VfxTinta       gotas de tinta (partículas y proyectil del fantasmita)  (6 / 16)
public class PoolService : MonoBehaviour
{
    public static PoolService I;
    public static int Creados;        // objetos creados (cuesta memoria)
    public static int Reutilizados;   // veces que se sirvió uno ya existente

    class Reserva
    {
        public string nombre;
        public int max;
        public ObjectPool<Efecto> pool;
    }
    readonly Dictionary<string, Reserva> reservas = new Dictionary<string, Reserva>();

    void Awake()
    {
        I = this;
        Creados = 0;
        Reutilizados = 0;
        Registrar("VfxDestello", 6, 16);
        Registrar("VfxSalpicadura", 6, 16);
        Registrar("VfxTinta", 6, 16);
    }

    void OnEnable()
    {
        EventManager.Subscribe<SwitchAnchored>(AlAnclar);
        EventManager.Subscribe<BridgeShown>(AlAparecerPuente);
        EventManager.Subscribe<HazardHit>(AlTropezar);
        EventManager.Subscribe<GhostStateChanged>(AlCambiarFantasmita);
        EventManager.Subscribe<ObjectSabotaged>(AlSabotear);
        EventManager.Subscribe<StickerCollected>(AlRecoger);
    }

    void OnDisable()
    {
        EventManager.Unsubscribe<SwitchAnchored>(AlAnclar);
        EventManager.Unsubscribe<BridgeShown>(AlAparecerPuente);
        EventManager.Unsubscribe<HazardHit>(AlTropezar);
        EventManager.Unsubscribe<GhostStateChanged>(AlCambiarFantasmita);
        EventManager.Unsubscribe<ObjectSabotaged>(AlSabotear);
        EventManager.Unsubscribe<StickerCollected>(AlRecoger);
        if (I == this) I = null;
    }

    void Registrar(string nombre, int inicial, int max)
    {
        Reserva r = new Reserva { nombre = nombre, max = max };
        r.pool = new ObjectPool<Efecto>(
            () => Nuevo(r),
            e => e.gameObject.SetActive(true),
            e => e.gameObject.SetActive(false),
            e => { if (e != null) Destroy(e.gameObject); },
#if UNITY_EDITOR
            true,
#else
            false,
#endif
            inicial, max);
        reservas[nombre] = r;
        // se llenan por adelantado para que no haya picos durante el nivel
        List<Efecto> tmp = new List<Efecto>();
        for (int i = 0; i < inicial; i++) tmp.Add(r.pool.Get());
        for (int i = 0; i < tmp.Count; i++) r.pool.Release(tmp[i]);
    }

    Efecto Nuevo(Reserva r)
    {
        GameObject g = new GameObject(r.nombre);
        g.transform.SetParent(transform, false);
        Efecto e = g.AddComponent<Efecto>();
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 15;
        e.sr = sr;
        e.alTerminar = x => r.pool.Release(x);
        Creados++;
        return e;
    }

    // Saca un efecto del pool. Si el pool ya está en su máximo avisa (solo en desarrollo) y crea uno temporal.
    public void Lanzar(string pool, string sprite, Vector2 pos, float alto, float dur, bool vuela = false, Vector2 destino = default(Vector2))
    {
        Reserva r;
        if (!reservas.TryGetValue(pool, out r)) return;
        Sprite sp = Arte.Spr(sprite, 0.5f);
        if (sp == null) return;
        if (r.pool.CountActive >= r.max) EventManager.Publish(new PoolExhausted(pool));
        else if (r.pool.CountInactive > 0) Reutilizados++;
        Efecto e = r.pool.Get();
        e.Iniciar(sp, pos, alto, dur, vuela, destino);
    }

    // ---- eventos -> efectos
    void AlAnclar(SwitchAnchored e) { Lanzar("VfxDestello", "Efectos/fx_magia_21", e.posicion + new Vector2(0f, 0.8f), 1.9f, 0.9f); }   // estela de magia turquesa
    void AlAparecerPuente(BridgeShown e) { Lanzar("VfxSalpicadura", "Efectos/fx_mancha_oro_1", e.posicion, 2.2f, 0.9f); }   // mancha de pintura dorada
    void AlTropezar(HazardHit e) { Lanzar("VfxTinta", "fant_gotas", e.posicion + new Vector2(0f, 0.5f), 1.4f, 0.8f); }
    void AlSabotear(ObjectSabotaged e) { Lanzar("VfxTinta", "fant_gotas", e.posicion, 1.6f, 0.9f); }
    void AlRecoger(StickerCollected e) { Lanzar("VfxDestello", e.posicion.x < 50f ? "Efectos/fx_magia_40" : "Efectos/fx_magia_36", e.posicion, 1.8f, 0.9f); }
    void AlCambiarFantasmita(GhostStateChanged e)
    {
        // estado 2 = Sabotear: el fantasmita lanza una gota de tinta hacia el objeto
        if (e.estado == 2) Lanzar("VfxTinta", "fant_gotas", e.posicion, 0.9f, 0.7f, true, e.destino);
        // estado 3 = Aturdido: salpicadura de tinta
        else if (e.estado == 3) Lanzar("VfxTinta", "fant_gotas", e.posicion, 1.3f, 0.8f);
    }
}
