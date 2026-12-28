using System;
using System.Collections.Generic;
using UnityEngine;
using ElReverso.Core;

namespace ElReverso.Gameplay
{
    public enum TipoMarca { Alta, Baja }      // Alta: Numa usa ALZAR (silueta alta y fina). Baja: Lumo se ancla (silueta baja y ancha).

    // Marca de silueta del Nivel 2. En el Anverso se ve la silueta (qué personaje la usa); en el Reverso, su número de orden.
    // Una marca solo se activa si lo hace el personaje correcto; si no, no pasa nada (sin penalización).
    // Un fantasmita puede absorber el pigmento de una marca ya resuelta (ISabotageable).
    public class MarcaSilueta : MonoBehaviour, ISabotageable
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
                Color c = Hecha ? new Color(1f, 0.85f, 0.35f, 1f) : Color.white;
                c = Color.Lerp(c, new Color(0.9f, 0.3f, 0.4f, 1f), destello);
                dibujo.color = c;
            }
        }

        public void Marcar(bool hecha) { Hecha = hecha; }
        public void Fallo() { destello = 1f; }

        // ----- ISabotageable
        public string ObjectId { get { return name; } }
        public Vector3 Position { get { return transform.position + new Vector3(0f, 1.6f, 0f); } }
        public CardSymbol AssociatedSymbol { get { return tipo == TipoMarca.Alta ? CardSymbol.Estrella : CardSymbol.Espiral; } }
        public bool CanBeSabotaged { get { return Hecha; } }
        public void ApplySabotage() { if (grupo != null) grupo.Retirar(this); EventManager.Publish(new ObjectSabotaged((int)AssociatedSymbol, transform.position)); }
        public void RestoreFromSabotage() { EventManager.Publish(new ObjectRestored((int)AssociatedSymbol)); }
    }

    // Las marcas de una zona: hay que resolverlas en el orden 1, 2, 3. Una fuera de orden las reinicia (sin penalización).
    public class GrupoMarcas
    {
        public readonly List<MarcaSilueta> marcas = new List<MarcaSilueta>();
        public Action<int> AlCambiar;           // número de marcas resueltas (0..n)
        public Action AlFallar;
        int siguiente = 1;

        public int Resueltas { get { return siguiente - 1; } }

        public void Agregar(MarcaSilueta m) { m.grupo = this; marcas.Add(m); }

        public void Activar(MarcaSilueta m)
        {
            if (m.orden == siguiente)
            {
                m.Marcar(true);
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

        // El fantasmita absorbe una marca: se pierde esa y las siguientes.
        public void Retirar(MarcaSilueta m)
        {
            siguiente = m.orden;
            foreach (MarcaSilueta o in marcas) if (o.orden >= m.orden) o.Marcar(false);
            if (AlCambiar != null) AlCambiar(Resueltas);
        }

        public void Reiniciar()
        {
            siguiente = 1;
            foreach (MarcaSilueta o in marcas) o.Marcar(false);
            if (AlCambiar != null) AlCambiar(0);
        }
    }
}
