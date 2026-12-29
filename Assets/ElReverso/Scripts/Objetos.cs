
using UnityEngine;
using ElReverso.Core;
using ElReverso.Gameplay;

// Interruptor del Reverso
public class Interruptor : MonoBehaviour, ISabotageable
{
    public int simbolo;
    public bool activo;
    public bool bloqueado;
    public SpriteRenderer halo;
    public Transform dibujo;
    public Vector3 escalaDibujo = Vector3.one;
    public Sprite apagado, encendido;            // la placa apagada y encendida (la encendida brilla con su color)

    float pulso, tintaHasta;
    Personaje anclador;

    public static readonly Vector3 AlturaFantasmita =
        new Vector3(0f, 1.7f, 0f);

    // ISabotageable
    public string ObjectId { get { return name; } }
    public Vector3 Position { get { return transform.position + AlturaFantasmita; } }

    public CardSymbol AssociatedSymbol
    {
        get { return (CardSymbol)Mathf.Clamp(simbolo, 0, 6); }
    }

    public bool CanBeSabotaged
    {
        get { return activo && !bloqueado && anclador != null; }
    }

    public void ApplySabotage()
    {
        if (anclador != null)
        {
            Personaje p = anclador;
            p.MostrarDuda(2f);
            Soltar(p);
        }

        tintaHasta = Time.time + 2.5f;

        EventManager.Publish(
            new ObjectSabotaged(simbolo, transform.position)
        );
    }

    public void RestoreFromSabotage()
    {
        EventManager.Publish(new ObjectRestored(simbolo));
    }

    void OnTriggerEnter2D(Collider2D otro)
    {
        Personaje p = otro.GetComponent<Personaje>();

        if (p != null && !p.esNuma)
            p.interruptorActual = this;
    }

    void OnTriggerStay2D(Collider2D otro)
    {
        Personaje p = otro.GetComponent<Personaje>();

        if (p != null && !p.esNuma && p.interruptorActual == null)
            p.interruptorActual = this;
    }

    void OnTriggerExit2D(Collider2D otro)
    {
        Personaje p = otro.GetComponent<Personaje>();

        if (p != null && p.interruptorActual == this && !p.anclado)
            p.interruptorActual = null;
    }

    public void Anclar(Personaje p)
    {
        if (p == null || bloqueado) return;

        p.anclado = true;
        p.interruptorActual = this;
        p.ordenBot = Vector2.zero;

        p.Teletransportar(new Vector2(
            transform.position.x,
            p.transform.position.y
        ));

        activo = true;
        anclador = p;

        Debug.Log("LUMO ANCLADO: " + name +
                  " | Simbolo: " + simbolo +
                  " | Activo: " + activo);

        EventManager.Publish(
            new SwitchAnchored(simbolo, transform.position)
        );
    }

    public void Soltar(Personaje p)
    {
        if (p == null) return;

        p.anclado = false;

        if (p.interruptorActual == this)
            p.interruptorActual = null;

        activo = false;
        anclador = null;

        EventManager.Publish(new SwitchReleased(simbolo));
    }

    void Update()
    {
        if (halo != null)
        {
            Color c = halo.color;
            c.a = Mathf.MoveTowards(
                c.a,
                activo ? 0.7f : 0f,
                Time.deltaTime * 2f
            );

            halo.color = c;
        }

        if (dibujo != null)
        {
            pulso = Mathf.MoveTowards(
                pulso,
                activo ? 1f : 0f,
                Time.deltaTime * 5f
            );

            float s = 1f - 0.10f * pulso +
                (activo ? 0.02f * Mathf.Sin(Time.time * 6f) : 0f);

            dibujo.localScale = new Vector3(
                escalaDibujo.x * (1f + 0.05f * pulso),
                escalaDibujo.y * s,
                1f
            );

            SpriteRenderer sr = dibujo.GetComponent<SpriteRenderer>();

            if (sr != null)
            {
                Sprite cara = activo ? encendido : apagado;
                if (cara != null) sr.sprite = cara;
                sr.color = (Time.time < tintaHasta)
                    ? new Color(0.45f, 0.4f, 0.6f, 1f)
                    : Color.white;
            }
        }
    }
}

// Puerta del Anverso
public class Puerta : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D otro)
    {
        Personaje p = otro.GetComponent<Personaje>();

        if (p != null && p.esNuma)
            EventManager.Publish(new DoorReached(p.jugador));
    }
}

// "La puerta que no existe": la puerta pintada de la tercera isla. Al tocarla, Numa descubre que es un dibujo.
public class PuertaDibujada : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D otro)
    {
        Personaje p = otro.GetComponent<Personaje>();
        if (p != null && p.esNuma && PrototipoNivel1.I != null) PrototipoNivel1.I.AlTocarPuertaDibujada();
    }
}

// Puente del Anverso
public class Puente : MonoBehaviour
{
    public Interruptor control;
    public Personaje numa;
    public float xIzq, xDer;
    public bool activo;
    public BoxCollider2D col;
    public BoxCollider2D bloqueo;
    public Transform[] tablas;
    public Vector3[] escalaBase;

    public int indice;

    // Puente roto que Lumo reconstruye: mientras esté anclado en su interruptor, las piezas vuelan a su sitio
    // una a una; el avance no se pierde si se suelta, y una vez construido ya no desaparece.
    public bool construible;
    public float progreso;
    public Vector3[] posBase;
    public const float DuracionConstruccion = 3f;
    public bool Construido { get { return progreso >= 1f; } }
    public bool Construyendo { get { return construible && !Construido && control != null && control.activo; } }
    SpriteRenderer[] dibujos;

    float sinDesde = -1f;
    float aparece;

    void ActualizarConstruccion()
    {
        int n = tablas.Length;
        if (dibujos == null)
        {
            dibujos = new SpriteRenderer[n];
            for (int i = 0; i < n; i++) { dibujos[i] = tablas[i].GetComponent<SpriteRenderer>(); tablas[i].gameObject.SetActive(true); }
        }
        if (Construyendo)
        {
            float antes = progreso;
            progreso = Mathf.MoveTowards(progreso, 1f, Time.deltaTime / DuracionConstruccion);
            for (int i = 0; i < n; i++)
            {
                float umbral = (i + 1f) / n;
                if (antes < umbral && progreso >= umbral && PrototipoNivel1.I != null)
                    PrototipoNivel1.I.Destello(tablas[i].position + new Vector3(0f, 0.3f, 0f), "destellos", 1.6f);
            }
            if (Construido)
            {
                EventManager.Publish(new BridgeShown(indice, new Vector2((xIzq + xDer) * 0.5f, 0.4f)));
                if (PrototipoNivel1.I != null) PrototipoNivel1.I.AlConstruirPuente();
            }
        }
        activo = Construido;
        if (col != null) col.enabled = activo;
        if (bloqueo != null) bloqueo.enabled = !activo;

        // cada pieza pasa de "rota" (caída, torcida y gris, meciéndose en el vacío) a su sitio
        for (int i = 0; i < n; i++)
        {
            float k = Mathf.Clamp01(progreso * n - i);
            k = k * k * (3f - 2f * k);
            float mece = Personaje.reducirMovimiento ? 0f : Mathf.Sin(Time.time * 1.3f + i * 1.7f) * 0.08f;
            Vector3 roto = posBase[i] + new Vector3(0.1f * (i - 1), -0.9f - 0.25f * i + mece, 0f);
            float ang = (i % 2 == 0 ? 18f : -14f) + mece * 40f;
            tablas[i].localPosition = Vector3.Lerp(roto, posBase[i], k);
            tablas[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(ang, 0f, k));
            tablas[i].localScale = escalaBase[i];
            if (dibujos[i] != null)
            {
                float gris = Mathf.Lerp(0.7f, 1f, k);
                dibujos[i].color = new Color(gris, gris, gris, Mathf.Lerp(0.6f, 1f, k));
            }
        }
    }

    void Update()
    {
        if (construible) { ActualizarConstruccion(); return; }
        bool pedido = control != null && control.activo;

        if (control != null && pedido && !activo)
        {
            Debug.Log("PUENTE ACTIVADO: " + name +
                      " | Control: " + control.name +
                      " | Simbolo: " + control.simbolo);
        }

        if (pedido)
        {
            if (!activo)
            {
                EventManager.Publish(
                    new BridgeShown(
                        indice,
                        new Vector2((xIzq + xDer) * 0.5f, 0.4f)
                    )
                );
            }

            activo = true;
            sinDesde = -1f;
        }
        else if (activo)
        {
            if (sinDesde < 0f)
                sinDesde = Time.time;

            if (Time.time - sinDesde >= 0.5f)
            {
                activo = false;
                sinDesde = -1f;

                EventManager.Publish(new BridgeHidden(indice));

                EmpujarNuma();
            }
        }

        if (col != null)
            col.enabled = activo;

        if (bloqueo != null)
            bloqueo.enabled = !activo;

        aparece = Mathf.MoveTowards(
            aparece,
            activo ? 1f : 0f,
            Time.deltaTime * 2.5f
        );

        for (int i = 0; i < tablas.Length; i++)
        {
            float k = Mathf.Clamp01(aparece * tablas.Length - i);
            float rebote = k < 1f ? k : 1f;
            float e = rebote *
                (1f + 0.15f * Mathf.Sin(rebote * Mathf.PI));

            tablas[i].gameObject.SetActive(k > 0.01f);
            tablas[i].localScale = escalaBase[i] * e;
        }
    }

    void EmpujarNuma()
    {
        if (numa == null) return;

        Vector2 p = numa.transform.position;

        if (p.x > xIzq && p.x < xDer && p.y > -1.5f)
        {
            float x = (p.x < (xIzq + xDer) * 0.5f)
                ? xIzq - 0.8f
                : xDer + 0.8f;

            numa.Teletransportar(new Vector2(x, 0.9f));
        }
    }
}

// Nubes decorativas
public class Deriva : MonoBehaviour
{
    public float amp = 0.6f, vel = 0.25f, fase;

    Vector3 p0;

    void Start()
    {
        p0 = transform.localPosition;
    }

    void Update()
    {
        float k = Personaje.reducirMovimiento ? 0.15f : 1f;

        transform.localPosition = p0 + new Vector3(
            Mathf.Sin(Time.time * vel + fase) * amp * k,
            Mathf.Sin(Time.time * vel * 1.7f + fase) * 0.08f * k,
            0f
        );
    }
}
