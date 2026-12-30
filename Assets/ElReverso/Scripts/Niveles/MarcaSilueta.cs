using System;
using System.Collections.Generic;
using UnityEngine;
using ElReverso.Core;

namespace ElReverso.Gameplay
{
    public enum TipoMarca { Alta, Baja }      // Alta: Numa usa ALZAR (silueta alta y fina). Baja: Lumo se ancla (silueta baja y ancha).

    // Marca de silueta del Nivel 2. En el Anverso se ve la silueta (qué personaje la usa); en el Reverso, su número de orden.
    // Una marca solo se activa si lo hace el personaje correcto; si no, no pasa nada (sin penalización).
    public class MarcaSilueta : MonoBehaviour
    {
        public TipoMarca tipo;
        public int orden = 1;
        public ZonaAlzar zona;                  // Alta: la zona donde Numa mantiene la forma
        public Interruptor interruptor;         // Baja: el interruptor donde Lumo se ancla
        public SpriteRenderer dibujo;
        public GrupoMarcas grupo;
        public float segundosAlzado = 0.8f;     // cuánto debe mantener Numa la forma para que cuente

        public bool Hecha { get; private set; }
        float desde = -1f, destello;

        void Update()
        {
            bool activa = tipo == TipoMarca.Alta ? (zona != null && zona.Activo) : (interruptor != null && interruptor.activo);
            if (activa)
            {
                if (desde < 0f) desde = Time.time;
                float espera = tipo == TipoMarca.Alta ? segundosAlzado : 0f;
                if (Time.time - desde >= espera && !Hecha && grupo != null) { desde = float.PositiveInfinity; grupo.Activar(this); }
            }
            else desde = -1f;

            if (dibujo != null)
            {
                destello = Mathf.MoveTowards(destello, 0f, 2f * Time.deltaTime);
                Color c = Hecha ? new Color(1f, 0.88f, 0.45f, 1f) : Color.white;
                c = Color.Lerp(c, new Color(0.9f, 0.3f, 0.4f, 1f), destello);
                dibujo.color = c;
            }
        }

        public void Marcar(bool hecha) { Hecha = hecha; }
        public void Fallo() { destello = 1f; }
    }

    // Las marcas de una zona: hay que resolverlas en el orden 1, 2, 3. Una fuera de orden las reinicia (sin penalización).
    public class GrupoMarcas
    {
        public readonly List<MarcaSilueta> marcas = new List<MarcaSilueta>();
        public Action<int> AlCambiar;           // número de marcas resueltas (0..n)
        public Action AlFallar;
        public Action<MarcaSilueta> AlAcertar;
        int siguiente = 1;

        public int Resueltas { get { return siguiente - 1; } }

        public void Agregar(MarcaSilueta m) { m.grupo = this; marcas.Add(m); }

        public void Activar(MarcaSilueta m)
        {
            if (m.orden == siguiente)
            {
                m.Marcar(true);
                if (AlAcertar != null) AlAcertar(m);
                siguiente++;
                if (AlCambiar != null) AlCambiar(Resueltas);
            }
            else
            {
                m.Fallo();
                if (AlFallar != null) AlFallar();
                Reiniciar();
            }
        }

        public void Reiniciar()
        {
            siguiente = 1;
            foreach (MarcaSilueta o in marcas) o.Marcar(false);
            if (AlCambiar != null) AlCambiar(0);
        }
    }
}
