using UnityEngine;
using ElReverso.Core;

namespace ElReverso.Gameplay
{
    // Puente de los Dos Mundos (Nivel 2). Lumo se ancla en el anillo/contrapeso del Reverso (Interruptor) y, a la vez,
    // Numa mantiene ALZAR en el nicho con su silueta: el puente acordeón se despliega. Al llegar al final, un trinquete
    // lo sujeta y ya no se pliega. Si se suelta antes, retrocede despacio (sin castigo).
    public class PuenteAcordeonPuzzle : MonoBehaviour
    {
        public Interruptor anilloLumo;
        public ZonaAlzar nichoNuma;
        public Transform[] tramos;               // piezas del acordeón, de la orilla al final
        public Collider2D pasoPuente;            // se activa cuando está desplegado del todo
        public GameObject[] salidas;             // salidas que se abren al bloquear (opcional)
        public float segundosDespliegue = 2.5f, factorRetroceso = 0.4f;
        public float escalaPlegada = 0.12f;

        Vector3[] escalaTramo;
        Vector3[] posTramo;

        public float Progreso { get; private set; }
        public bool Bloqueado { get; private set; }

        void Awake()
        {
            if (tramos == null) tramos = new Transform[0];
            escalaTramo = new Vector3[tramos.Length];
            posTramo = new Vector3[tramos.Length];
            for (int i = 0; i < tramos.Length; i++) { escalaTramo[i] = tramos[i].localScale; posTramo[i] = tramos[i].localPosition; }
            Aplicar();
        }

        public void Reiniciar() { Progreso = 0f; Bloqueado = false; Aplicar(); }

        // Lo llama el Guardián al despertar: el trinquete deja el puente fijo.
        public void Bloquear() { if (!Bloqueado) { Bloqueado = true; Progreso = 1f; Aplicar(); Avisar(); } }

        void Update()
        {
            if (Bloqueado) return;
            bool dos = anilloLumo != null && anilloLumo.activo && nichoNuma != null && nichoNuma.Activo;
            float antes = Progreso;
            Progreso = Mathf.Clamp01(Progreso + (dos ? 1f : -factorRetroceso) * Time.deltaTime / segundosDespliegue);
            if (Progreso >= 1f) { Bloqueado = true; Avisar(); }
            if (!Mathf.Approximately(antes, Progreso) || Bloqueado) Aplicar();
        }

        void Avisar() { EventManager.Publish(new AccordionBridgeChanged(Progreso, Bloqueado)); }

        void Aplicar()
        {
            int n = tramos.Length;
            for (int i = 0; i < n; i++)
            {
                float k = Mathf.Clamp01(Progreso * n - i);
                k = k * k * (3f - 2f * k);
                Vector3 e = escalaTramo[i];
                tramos[i].localScale = new Vector3(Mathf.Lerp(e.x * escalaPlegada, e.x, k), e.y, e.z);
                tramos[i].gameObject.SetActive(k > 0.01f);
            }
            if (pasoPuente != null) pasoPuente.enabled = Progreso >= 1f;
            if (salidas != null && Bloqueado)
                for (int i = 0; i < salidas.Length; i++) if (salidas[i] != null) salidas[i].SetActive(true);
        }
    }
}
