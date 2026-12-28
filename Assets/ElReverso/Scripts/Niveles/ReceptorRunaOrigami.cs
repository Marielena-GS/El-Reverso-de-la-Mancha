using UnityEngine;
using ElReverso.Core;

namespace ElReverso.Gameplay
{
    // Runa del Nivel 3: se carga mientras el haz la ilumina (0,45/s) y se descarga si no (0,15/s).
    // Con 'fijarAlCompletar' se queda cargada al llegar a 100 %, para que el avance no se pierda.
    public class ReceptorRunaOrigami : MonoBehaviour
    {
        public int id;
        public float cargaPorSegundo = 0.45f, descargaPorSegundo = 0.15f;
        public bool fijarAlCompletar = true;
        public SpriteRenderer brillo;

        public float Carga { get; private set; }
        public bool Completa { get; private set; }

        float ultimaLuz = -10f, ultimaCarga = -1f;
        const float Tolerancia = 0.2f;

        // La llama el Ojo cada cuadro en que el haz llega aquí.
        public void Iluminar() { ultimaLuz = Time.time; }

        public void Reiniciar() { Carga = 0f; Completa = false; ultimaCarga = -1f; }

        void Update()
        {
            if (Completa && fijarAlCompletar) { Pintar(); return; }
            bool luz = Time.time - ultimaLuz < Tolerancia;
            Carga = Mathf.Clamp01(Carga + (luz ? cargaPorSegundo : -descargaPorSegundo) * Time.deltaTime);
            if (Carga >= 1f) Completa = true; else if (!fijarAlCompletar) Completa = false;

            if (Mathf.Abs(Carga - ultimaCarga) > 0.02f || ((Carga == 0f || Carga == 1f) && !Mathf.Approximately(Carga, ultimaCarga)))
            {
                ultimaCarga = Carga;
                EventManager.Publish(new RuneChargeChanged(id, Carga));
            }
            Pintar();
        }

        void Pintar()
        {
            if (brillo == null) return;
            Color c = brillo.color;
            c.a = Mathf.Lerp(0.4f, 1f, Carga);
            brillo.color = c;
        }
    }
}
