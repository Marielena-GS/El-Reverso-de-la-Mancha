using System.Collections.Generic;
using UnityEngine;
using ElReverso.Core;

namespace ElReverso.Gameplay
{
    // Ojo Cósmico (Nivel 3, Reverso). Parpadea (7 s abierto / 3 s cerrado) y mientras está abierto lanza un haz que rebota
    // en los EspejoOptico, se parte en los PrismaOptico y carga los ReceptorRunaOrigami. Todo se detecta por componentes
    // (sin etiquetas) con Physics2D.Raycast sobre la capa 'capasOpticas' (EspejoOptico).
    public class OjoProyectorCosmico : MonoBehaviour
    {
        public LayerMask capasOpticas = ~0;              // por defecto todas; solo cuentan los objetos ópticos
        public Transform origen;                         // si es null, el propio Ojo
        public float anguloHaz = 0f;                     // grados
        public float segundosAbierto = 7f, segundosCerrado = 3f;
        public int maxRebotes = 8;
        public int maxGolpes = 6;
        public float largoMaximo = 40f;

        [Header("Visual")]
        public LineRenderer lineaModelo;                 // opcional; si falta se crea una (Sprites-Default, #9FE1CB, 0,12)
        public SpriteRenderer dibujoOjo;
        public Sprite ojoAbierto, ojoCerrado;
        public float ancho = 0.12f;
        public int ordenDibujo = 20;

        public bool Abierto { get; private set; }

        readonly List<LineRenderer> lineas = new List<LineRenderer>();
        readonly List<Vector3> puntos = new List<Vector3>(16);
        readonly RaycastHit2D[] golpes = new RaycastHit2D[16];
        readonly Vector2[][] salidasPorNivel = { new Vector2[3], new Vector2[3], new Vector2[3] };
        ContactFilter2D filtro;
        int lineasUsadas;
        float cambio;
        const int ProfundidadMax = 2;

        void Awake()
        {
            filtro = new ContactFilter2D { useLayerMask = true, layerMask = capasOpticas, useTriggers = true };   // espejos, prisma y runas son triggers: no estorban al caminar
            Abierto = true;
            cambio = Time.time + segundosAbierto;
        }

        void OnValidate() { filtro.layerMask = capasOpticas; }

        void Update()
        {
            if (Time.time >= cambio)
            {
                Abierto = !Abierto;
                cambio = Time.time + (Abierto ? segundosAbierto : segundosCerrado);
                EventManager.Publish(new BeamBlinked(Abierto));
            }
            if (dibujoOjo != null)
            {
                Sprite s = Abierto ? ojoAbierto : ojoCerrado;
                if (s != null) dibujoOjo.sprite = s;
            }

            lineasUsadas = 0;
            if (Abierto)
            {
                filtro.layerMask = capasOpticas;
                Transform t = origen != null ? origen : transform;
                float r = anguloHaz * Mathf.Deg2Rad;
                Trazar(t.position, new Vector2(Mathf.Cos(r), Mathf.Sin(r)), 0);
            }
            for (int i = lineasUsadas; i < lineas.Count; i++) lineas[i].enabled = false;
        }

        void Trazar(Vector2 o, Vector2 d, int profundidad)
        {
            puntos.Clear();
            puntos.Add(o);
            Collider2D ultimo = null;

            for (int rebote = 0; rebote <= maxRebotes; rebote++)
            {
                int n = Physics2D.Raycast(o, d, filtro, golpes, largoMaximo);
                RaycastHit2D h = default(RaycastHit2D);
                bool hay = false;
                for (int i = 0; i < n; i++)
                    if (golpes[i].collider != ultimo && EsOptico(golpes[i].collider)) { h = golpes[i]; hay = true; break; }

                if (!hay) { puntos.Add(o + d * largoMaximo); break; }
                puntos.Add(h.point);

                EspejoOptico espejo;
                PrismaOptico prisma;
                ReceptorRunaOrigami runa;

                espejo = h.collider.GetComponentInParent<EspejoOptico>();
                if (espejo != null)
                {
                    Vector2 nrm = espejo.Normal;
                    if (Vector2.Dot(d, nrm) > 0f) nrm = -nrm;          // se refleja siempre desde el lado que mira al haz
                    d = Vector2.Reflect(d, nrm).normalized;
                    o = h.point;
                    ultimo = h.collider;
                    continue;
                }

                prisma = h.collider.GetComponentInParent<PrismaOptico>();
                if (prisma != null)
                {
                    Emitir();
                    if (profundidad < ProfundidadMax)
                    {
                        Vector2[] sal = salidasPorNivel[profundidad];
                        int k = prisma.Salidas(sal);
                        for (int i = 0; i < k; i++)
                            Trazar((Vector2)prisma.transform.position + sal[i] * 0.6f, sal[i], profundidad + 1);
                    }
                    return;
                }

                runa = h.collider.GetComponentInParent<ReceptorRunaOrigami>();
                if (runa != null) runa.Iluminar();
                break;                                                // runa o pared: el haz termina
            }
            Emitir();
        }

        static bool EsOptico(Collider2D c)
        {
            return c.GetComponentInParent<EspejoOptico>() != null || c.GetComponentInParent<PrismaOptico>() != null
                || c.GetComponentInParent<ReceptorRunaOrigami>() != null;
        }

        void Emitir()
        {
            if (puntos.Count < 2) return;
            LineRenderer lr = Linea(lineasUsadas++);
            lr.enabled = true;
            lr.positionCount = puntos.Count;
            for (int i = 0; i < puntos.Count; i++) lr.SetPosition(i, puntos[i]);
        }

        LineRenderer Linea(int i)
        {
            while (lineas.Count <= i)
            {
                LineRenderer lr;
                if (lineaModelo != null) lr = Instantiate(lineaModelo, transform);
                else
                {
                    GameObject go = new GameObject("Haz");
                    go.transform.SetParent(transform, false);
                    lr = go.AddComponent<LineRenderer>();
                    lr.material = new Material(Shader.Find("Sprites/Default"));
                    Color menta = new Color(0.62f, 0.88f, 0.80f, 0.95f);     // #9FE1CB
                    lr.startColor = lr.endColor = menta;
                    lr.startWidth = lr.endWidth = ancho;
                    lr.numCapVertices = 4;
                    lr.useWorldSpace = true;
                }
                lr.gameObject.layer = gameObject.layer;
                lr.sortingOrder = ordenDibujo;
                lineas.Add(lr);
            }
            return lineas[i];
        }
    }
}
