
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

    float sinDesde = -1f;
    float aparece;

    void Update()
    {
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
