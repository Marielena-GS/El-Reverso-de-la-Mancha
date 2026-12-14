using UnityEngine;
using ElReverso.Core;

// Plataforma de luz a la deriva (Reverso): se desliza entre dos puntos con una pausa en cada extremo.
// Cuerpo cinemático movido con MovePosition en FixedUpdate y ANTES que los personajes (orden -50),
// para que quien va encima no se hunda ni salga despedido. Es de un solo sentido (se puede subir desde abajo).
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Rigidbody2D))]
public class PlataformaMovil : MonoBehaviour
{
    public Vector2 a, b;
    public float velocidad = 1.2f;
    public float pausa = 1f;
    public Vector2 Velocidad { get; private set; }

    Rigidbody2D rb;
    int haciaB = 1;
    float esperaHasta;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    // Se llama justo después de AddComponent: así la plataforma nace en su punto A y no en (0, 0).
    public void Configurar(Vector2 puntoA, Vector2 puntoB, float vel, float tiempoPausa)
    {
        a = puntoA; b = puntoB; velocidad = vel; pausa = tiempoPausa;
        haciaB = 1;
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        rb.position = a;
        transform.position = new Vector3(a.x, a.y, 0f);
        esperaHasta = Time.time + pausa;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector2 pos = rb.position;
        if (Time.time < esperaHasta) { Velocidad = Vector2.zero; return; }
        Vector2 meta = (haciaB == 1) ? b : a;
        Vector2 nueva = Vector2.MoveTowards(pos, meta, velocidad * dt);
        Velocidad = (nueva - pos) / dt;
        rb.MovePosition(nueva);
        if ((nueva - meta).sqrMagnitude < 0.0004f)
        {
            haciaB = 1 - haciaB;
            esperaHasta = Time.time + pausa;
        }
    }
}

// Charco de tinta (Reverso): zona de peligro reversible. Si Lumo entra, tropieza y reaparece en el último
// punto seguro, sin perder progreso. Con "Reducir peligros" (F6) es solo decoración.
[RequireComponent(typeof(BoxCollider2D))]
public class ZonaPeligro : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D otro)
    {
        if (PrototipoNivel1.reducirPeligros) return;
        Personaje p = otro.GetComponent<Personaje>();
        if (p != null) p.Tropezar(0.6f, 1);
    }
}

// Sello coleccionable: al tocarlo se recoge y se guarda para pegarlo en el Diario al terminar el nivel.
public class Sello : MonoBehaviour
{
    public int id;
    public bool recogido;
    Vector3 p0;
    float fase;
    // Optativo: los demás niveles mantienen el comportamiento original.
    Vector3[] posiciones;
    SpriteRenderer visual;
    Color colorOriginal;
    int posicionActual;
    float intervaloCambio = 10f, siguienteCambio;
    public bool SuspenderCambios { get; set; }
    // Si se asigna, el sello baja flotando hasta esa persona (lo usa el compañero cuando no alcanza a saltar tanto).
    public Transform atraidoPor;

    public void ConfigurarMovimiento(Vector3[] puntos, float intervalo = 10f)
    {
        if (puntos == null || puntos.Length < 2) return;
        posiciones = (Vector3[])puntos.Clone();
        intervaloCambio = Mathf.Max(1f, intervalo);
        posicionActual = 0;
        p0 = posiciones[0];
        transform.position = p0;
        siguienteCambio = Time.time + intervaloCambio;
    }

    void Start()
    {
        p0 = transform.position; fase = id * 1.3f;
        visual = GetComponent<SpriteRenderer>();
        if (visual != null) colorOriginal = visual.color;
    }

    void Update()
    {
        if (recogido) return;
        if (posiciones != null && !SuspenderCambios && Time.deltaTime > 0f && Time.time >= siguienteCambio)
        {
            posicionActual = (posicionActual + 1) % posiciones.Length;
            p0 = posiciones[posicionActual];
            siguienteCambio = Time.time + intervaloCambio;
        }
        if (posiciones != null && visual != null)
        {
            // Un aviso suave durante el último segundo. No parpadea ni pierde la colisión.
            float aviso = SuspenderCambios || Personaje.reducirMovimiento ? 0f : Mathf.Clamp01(1f - (siguienteCambio - Time.time));
            Color c = colorOriginal;
            c.a *= 1f - 0.30f * aviso;
            visual.color = c;
        }
        if (atraidoPor != null) p0 = Vector3.MoveTowards(p0, atraidoPor.position, 2.2f * Time.deltaTime);
        float k = Personaje.reducirMovimiento ? 0.2f : 1f;
        transform.position = p0 + new Vector3(0f, Mathf.Sin(Time.time * 2.2f + fase) * 0.12f * k, 0f);
    }

    void OnTriggerEnter2D(Collider2D otro)
    {
        if (recogido) return;
        Personaje p = otro.GetComponent<Personaje>();
        if (p == null || (posiciones != null && p.jugador != id)) return;
        recogido = true;
        EventManager.Publish(new StickerCollected(id, transform.position));
        gameObject.SetActive(false);
    }
}

// Capa de paralaje (GDD 7.17): factor f del plano de juego. La capa se desplaza en pantalla a f veces la
// velocidad del plano de juego: x = x0 + dCamara * (1 - f). f < 1: lejos; f = 1: plano de juego; f > 1: primer plano.
// Se calcula en LateUpdate, después de mover la cámara, para evitar temblores. Con "Reducir movimiento" f = 1.
public class Paralaje : MonoBehaviour
{
    public Camera cam;
    public float factor = 1f;
    public float centro;       // x de la cámara cuando la capa está en su sitio
    Vector3 p0;

    void Start() { p0 = transform.position; }

    void LateUpdate()
    {
        if (cam == null) return;
        float f = Personaje.reducirMovimiento ? 1f : factor;
        float d = cam.transform.position.x - centro;
        transform.position = new Vector3(p0.x + d * (1f - f), p0.y, p0.z);
    }
}
