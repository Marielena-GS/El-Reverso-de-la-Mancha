using UnityEngine;

namespace ElReverso.Gameplay
{
    // Puente, plataforma de pigmento o raíz que se abre y se cierra. 'colisionaAbierto' = true para puentes y plataformas
    // (se pisan cuando están abiertos); false para raíces que bloquean (estorban mientras están cerradas).
    // Cerrado se ve tenue (un trazo), abierto aparece sólido.
    public class PasoMagico : MonoBehaviour
    {
        public Collider2D colision;
        public SpriteRenderer dibujo;
        public bool colisionaAbierto = true;
        public float alfaCerrado = 0.18f;
        public bool esNiebla;                     // nubes que tapan el puente: se ven cerrado y se apartan y desvanecen al abrirse
        public SpriteRenderer[] nubes;
        Vector3[] baseNubes;
        public Transform[] piezas;                // tablas y cuerdas que la magia arma al abrirse (vuelan a su sitio una tras otra)
        Vector3[] basePiezas, escalaPiezas;
        Quaternion[] giroPiezas;
        float kp;                                 // avance del armado de las tablas

        public bool Abierto { get; private set; }
        float k;                                  // 0 cerrado, 1 abierto (animado)

        void Start() { Aplicar(); }

        public void Poner(bool abierto)
        {
            if (Abierto == abierto) return;
            Abierto = abierto;
            Aplicar();
            if (abierto && esNiebla && nubes != null && PrototipoNivel1.I != null)
                foreach (SpriteRenderer n in nubes) if (n != null) PrototipoNivel1.I.Destello(n.transform.position, "destellos", 1.8f);
        }

        void Aplicar()
        {
            if (colision != null) colision.enabled = colisionaAbierto ? Abierto : !Abierto;
        }

        void Update()
        {
            k = Mathf.MoveTowards(k, Abierto ? 1f : 0f, (Personaje.reducirMovimiento ? 8f : 3f) * Time.deltaTime);
            if (nubes != null)
            {
                if (baseNubes == null) { baseNubes = new Vector3[nubes.Length]; for (int i = 0; i < nubes.Length; i++) baseNubes[i] = nubes[i].transform.position; }
                float mov = Personaje.reducirMovimiento ? 0f : 1f;
                for (int i = 0; i < nubes.Length; i++)
                {
                    if (nubes[i] == null) continue;
                    float lado = (i % 2 == 0 ? -1f : 1f) * (0.6f + 0.4f * i);
                    nubes[i].transform.position = baseNubes[i] + new Vector3(lado * 2.2f * k, 1.4f * k + Mathf.Sin(Time.time * 0.8f + i) * 0.08f * mov, 0f);
                    Color cn = nubes[i].color; cn.a = 0.95f * (1f - k); nubes[i].color = cn;
                }
            }
            if (piezas != null && piezas.Length > 0)
            {
                if (basePiezas == null)
                {
                    basePiezas = new Vector3[piezas.Length]; escalaPiezas = new Vector3[piezas.Length]; giroPiezas = new Quaternion[piezas.Length];
                    for (int i = 0; i < piezas.Length; i++) { basePiezas[i] = piezas[i].position; escalaPiezas[i] = piezas[i].localScale; giroPiezas[i] = piezas[i].rotation; }
                }
                kp = Mathf.MoveTowards(kp, Abierto ? 1f : 0f, (Personaje.reducirMovimiento ? 4f : 0.8f) * Time.deltaTime);
                for (int i = 0; i < piezas.Length; i++)
                {
                    float orden = piezas.Length > 1 ? i / (piezas.Length - 1f) : 0f;
                    float ki = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(kp * 1.6f - orden * 0.6f));
                    Transform t = piezas[i];
                    t.gameObject.SetActive(ki > 0.01f);
                    t.position = basePiezas[i] + new Vector3(0.5f * (1f - ki), 1.8f * (1f - ki), 0f);
                    t.localScale = escalaPiezas[i] * Mathf.Lerp(0.4f, 1f, ki);
                    t.rotation = giroPiezas[i] * Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 60f : -60f) * (1f - ki));
                    if (ki > 0.98f && ki < 0.995f && PrototipoNivel1.I != null && i % 3 == 0) PrototipoNivel1.I.Destello(t.position, "destellos", 0.7f);
                }
            }
            if (dibujo == null) return;
            Color c = dibujo.color;
            float visible = esNiebla ? Mathf.Lerp(0.97f, 0f, k) : colisionaAbierto ? Mathf.Lerp(alfaCerrado, 1f, k) : Mathf.Lerp(1f, 0f, k);
            c.a = visible;
            dibujo.color = c;
        }
    }
}
