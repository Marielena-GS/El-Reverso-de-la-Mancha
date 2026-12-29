using System.Collections.Generic;
using UnityEngine;

namespace ElReverso.Gameplay
{
    public enum TipoEnemigo { Escarabajo, Polilla, Erizo }

    // Enemigos reversibles de los niveles 2 y 3. Ninguno hace daño: si te tocan, tropiezas y vuelves al último punto seguro.
    //  Escarabajo (piojito): patrulla el suelo; un personaje GIGANTE lo aplasta.  Polilla: vuela ondulando; también se la derrota gigante.
    //  Erizo eléctrico: se enciende y se apaga; solo es peligroso encendido.
    //  Numa (S) y Lumo (Enter) soplan: el piojito o la polilla que esté delante sale volando (Ahuyentar).
    // Los cuadros alternan mientras se mueve; al derrotarlo se ve su dibujo de derrota y vuelve a los 12 s.
    [RequireComponent(typeof(Collider2D))]
    public class EnemigoPatrulla : MonoBehaviour
    {
        public TipoEnemigo tipo;
        public float xA, xB, velocidad = 1.2f;
        public float amplitud = 0.6f, periodo = 2.4f;        // polilla (vertical) y erizo (ciclo de encendido)
        public SpriteRenderer dibujo;
        public Sprite[] cuadros;          // animación (vuela / camina)
        public Sprite derrotado;          // aplastado o golpeado
        public static readonly System.Collections.Generic.List<EnemigoPatrulla> Activos = new System.Collections.Generic.List<EnemigoPatrulla>();
        public bool Peligroso { get { return derrotadoHasta < 0f && col != null && col.enabled; } }
        public bool EsErizo { get { return tipo == TipoEnemigo.Erizo; } }

        Collider2D col;
        float y0, derrotadoHasta = -1f;
        int dir = 1;
        bool encendido = true;
        float alfa = 1f, aparece = -10f;                // transparencia actual (cambia suave) y cuándo reapareció

        void Awake() { col = GetComponent<Collider2D>(); col.isTrigger = true; }
        void Start() { y0 = transform.position.y; }
        void OnEnable() { Activos.Add(this); }
        void OnDisable() { Activos.Remove(this); }

        void Update()
        {
            if (derrotadoHasta > 0f)
            {
                // el dibujo de derrota se desvanece en 1,2 s (no desaparece de golpe)
                Alfa(Mathf.Clamp01(1f - (Time.time - (derrotadoHasta - 12f)) / 1.2f));
                if (Time.time < derrotadoHasta) return;
                derrotadoHasta = -1f; aparece = Time.time; Mostrar(true);
                if (PrototipoNivel1.I != null) PrototipoNivel1.I.Destello(transform.position, "destellos", 1.2f);
            }
            float entra = Mathf.Clamp01((Time.time - aparece) / 0.8f);   // al volver, aparece poco a poco
            if (dibujo != null && cuadros != null && cuadros.Length > 1)
            {
                Sprite c = cuadros[(int)(Time.time * (tipo == TipoEnemigo.Polilla ? 7f : 5f)) % cuadros.Length];
                if (c != null) dibujo.sprite = c;
            }
            if (tipo == TipoEnemigo.Erizo)
            {
                encendido = Mathf.Repeat(Time.time, periodo) < periodo * 0.55f;
                col.enabled = encendido;
                alfa = Mathf.MoveTowards(alfa, encendido ? 1f : 0.45f, Time.deltaTime * 2.5f);   // se apaga y se enciende suave
                Alfa(alfa * entra);
                return;
            }
            Vector3 p = transform.position;
            p.x += dir * velocidad * Time.deltaTime;
            if (p.x > xB) { p.x = xB; dir = -1; }
            if (p.x < xA) { p.x = xA; dir = 1; }
            if (tipo == TipoEnemigo.Polilla) p.y = y0 + Mathf.Sin(Time.time * 2.2f) * amplitud * (Personaje.reducirMovimiento ? 0.3f : 1f);
            transform.position = p;
            if (dibujo != null) dibujo.flipX = dir < 0;
            Alfa(entra);
        }

        void Alfa(float a)
        {
            if (dibujo == null) return;
            Color c = dibujo.color; c.a = a; dibujo.color = c;
        }

        void OnTriggerEnter2D(Collider2D otro) { Tocar(otro); }
        void OnTriggerStay2D(Collider2D otro) { Tocar(otro); }

        void Tocar(Collider2D otro)
        {
            if (derrotadoHasta > 0f) return;
            Personaje p = otro.GetComponent<Personaje>();
            if (p == null || p.Paralizado) return;
            if (p.controlBot)                              // el compañero mágico lo espanta: el bicho da media vuelta
            {
                if (tipo != TipoEnemigo.Erizo) dir = p.transform.position.x > transform.position.x ? -1 : 1;
                return;
            }
            HongoActivo h = p.GetComponent<HongoActivo>();
            if (h != null && h.Estado == EstadoHongo.Gigante && tipo != TipoEnemigo.Erizo) { Derrotar(); return; }
            if (PrototipoNivel1.reducirPeligros) return;
            p.Tropezar(0.6f, 2);
        }

        // Soplido desde 'desde' hacia 'dir' (1 derecha, -1 izquierda): ahuyenta al bicho si está delante y cerca.
    public bool Ahuyentar(Vector2 desde, int dir, float alcance)
    {
        if (!Peligroso || EsErizo) return false;
        Vector2 d = (Vector2)transform.position - desde;
        if (d.x * dir < -0.4f || d.x * dir > alcance || Mathf.Abs(d.y) > 1.8f) return false;
        Derrotar();
        return true;
    }

    void Derrotar()
    {
        derrotadoHasta = Time.time + 12f;              // vuelve a aparecer: así se puede repetir el tramo
        col.enabled = false;
        if (dibujo != null && derrotado != null) dibujo.sprite = derrotado;
    }

    void Mostrar(bool v)
        {
            if (dibujo != null) dibujo.enabled = v;
            col.enabled = v;
        }
    }

    // Goteo de tinta del techo: la gota cae, salpica y vuelve a formarse. Solo es peligrosa cerca del suelo.
    [RequireComponent(typeof(BoxCollider2D))]
    public class GoteoTinta : MonoBehaviour
    {
        public float yTecho = 5f, ySuelo = 0.3f, periodo = 2.6f, fase;
        public SpriteRenderer gota;

        BoxCollider2D col;
        public static readonly List<GoteoTinta> Activas = new List<GoteoTinta>();
        // la gota va cayendo o está a punto: el compañero espera antes de pasar por debajo
        public bool Cayendo { get { return transform.position.y < yTecho - 0.3f; } }

        void Awake() { col = GetComponent<BoxCollider2D>(); col.isTrigger = true; col.size = new Vector2(0.5f, 0.6f); }
        void OnEnable() { Activas.Add(this); }
        void OnDisable() { Activas.Remove(this); }

        void Update()
        {
            float u = Mathf.Repeat(Time.time + fase, periodo) / periodo;        // 0..1
            float caida = Mathf.Clamp01((u - 0.45f) / 0.35f);                  // primero se forma; luego cae
            float y = Mathf.Lerp(yTecho, ySuelo, caida * caida);
            transform.position = new Vector3(transform.position.x, y, 0f);
            bool peligro = caida > 0.8f && u < 0.9f;
            col.enabled = peligro;
            if (gota != null) { Color c = gota.color; c.a = u < 0.9f ? 1f : 0f; gota.color = c; }
        }

        void OnTriggerEnter2D(Collider2D otro)
        {
            if (PrototipoNivel1.reducirPeligros) return;
            Personaje p = otro.GetComponent<Personaje>();
            if (p != null && !p.Paralizado && !HongoActivo.EsInmune(p)) p.Tropezar(0.6f, 1);
        }
    }
}
