using UnityEngine;

namespace ElReverso.Gameplay
{
    // La luz que Numa ve en sus espejos (Anverso). El haz del Ojo vive en el Reverso; aquí su eco sale del cristal del
    // nicho, llega a cada espejo y rebota según cómo esté girado: al girarlo con C el rayo barre el aire, y cuando el
    // espejo queda bien puesto el rayo sube recto a su runa, que se enciende en dorado. Late con el Ojo (abierto/cerrado).
    public class LuzEspejos : MonoBehaviour
    {
        public Vector3 fuente;                    // el cristal del nicho de Numa
        public EspejoOptico[] espejos;            // los de Numa (Anverso)
        public SpriteRenderer[] runas;            // una runa gris sobre cada espejo
        public OjoProyectorCosmico ojo;
        const float LargoRebote = 2.6f;

        LineRenderer[] entra, sale, halo;
        float brillo;

        void Start()
        {
            int n = espejos.Length;
            entra = new LineRenderer[n]; sale = new LineRenderer[n]; halo = new LineRenderer[n];
            for (int i = 0; i < n; i++)
            {
                entra[i] = Linea("Entra" + i, 0.07f, 7);
                sale[i] = Linea("Sale" + i, 0.09f, 7);
                halo[i] = Linea("Halo" + i, 0.36f, 6);
            }
        }

        LineRenderer Linea(string nombre, float ancho, int orden)
        {
            GameObject g = new GameObject(nombre);
            g.transform.SetParent(transform, false);
            g.layer = gameObject.layer;
            LineRenderer lr = g.AddComponent<LineRenderer>();
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startWidth = lr.endWidth = ancho;
            lr.numCapVertices = 4;
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.sortingOrder = orden;
            return lr;
        }

        void Update()
        {
            brillo = Mathf.MoveTowards(brillo, ojo == null || ojo.Abierto ? 1f : 0f, 3f * Time.deltaTime);
            float pulso = 0.85f + 0.15f * Mathf.Sin(Time.time * 6f);
            for (int i = 0; i < espejos.Length; i++)
            {
                EspejoOptico e = espejos[i];
                if (e == null) continue;
                Vector3 p = e.transform.position;
                // el rebote gira el doble que el espejo: bien puesto, sube recto
                float delta = Mathf.DeltaAngle(e.anguloSolucion, e.transform.eulerAngles.z);
                float r = (90f + 2f * delta) * Mathf.Deg2Rad;
                Vector3 fin = p + new Vector3(Mathf.Cos(r), Mathf.Sin(r), 0f) * LargoRebote;
                bool bien = e.Alineado && (Mathf.Abs(delta) < 2f || Mathf.Abs(delta) > 178f);   // ya terminó de girar
                Color oro = new Color(1f, 0.86f, 0.45f);
                float a = brillo * pulso;
                entra[i].SetPosition(0, fuente); entra[i].SetPosition(1, p);
                entra[i].startColor = new Color(oro.r, oro.g, oro.b, 0.15f * a); entra[i].endColor = new Color(oro.r, oro.g, oro.b, 0.55f * a);
                sale[i].SetPosition(0, p); sale[i].SetPosition(1, fin);
                sale[i].startColor = new Color(oro.r, oro.g, oro.b, (bien ? 1f : 0.6f) * a); sale[i].endColor = new Color(oro.r, oro.g, oro.b, (bien ? 0.9f : 0f) * a);
                halo[i].SetPosition(0, p); halo[i].SetPosition(1, fin);
                halo[i].startColor = new Color(oro.r, oro.g, oro.b, (bien ? 0.35f : 0.12f) * a); halo[i].endColor = new Color(oro.r, oro.g, oro.b, 0f);
                if (runas != null && i < runas.Length && runas[i] != null)
                {
                    Color c = runas[i].color;
                    Color meta = bien ? new Color(1f, 0.85f, 0.4f, 0.6f + 0.4f * a) : new Color(0.55f, 0.55f, 0.58f, 0.55f);
                    runas[i].color = Color.Lerp(c, meta, 4f * Time.deltaTime);
                }
            }
        }
    }
}
