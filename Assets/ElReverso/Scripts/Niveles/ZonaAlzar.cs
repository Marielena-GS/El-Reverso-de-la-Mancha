using System;
using UnityEngine;

namespace ElReverso.Gameplay
{
    // Zona donde Numa usa ALZAR (mantener F): nicho de silueta del puente, nicho central del prisma o marca alta.
    // Activo = Numa está dentro y mantiene la forma. En modo individual el compañero la sostiene con 'forzarActivo'.
    [RequireComponent(typeof(Collider2D))]
    public class ZonaAlzar : MonoBehaviour
    {
        public bool forzarActivo;               // lo usa BotNuma o una prueba
        public SpriteRenderer halo;             // brillo dorado opcional

        public bool Activo { get; private set; }
        public static ZonaAlzar ConNuma { get; private set; }   // zona donde está Numa (pista flotante "F")
        public event Action<bool> Cambio;

        Personaje numa;

        void Reset() { GetComponent<Collider2D>().isTrigger = true; }

        void OnTriggerStay2D(Collider2D otro)
        {
            Personaje p = otro.GetComponent<Personaje>();
            if (p != null && p.esNuma) { numa = p; ConNuma = this; }
        }

        void OnTriggerExit2D(Collider2D otro)
        {
            if (numa != null && otro.gameObject == numa.gameObject) Salir();
        }

        void OnDisable() { Salir(); Poner(false); }

        void Salir()
        {
            numa = null;
            if (ConNuma == this) ConNuma = null;
        }

        void Update()
        {
            bool manda = numa != null && !numa.bloqueado && !numa.Paralizado &&
                         (numa.controlBot ? forzarActivo : Entrada.AlzarMantiene());
            Poner(manda || (forzarActivo && numa != null));

            if (halo != null)
            {
                Color c = halo.color;
                c.a = Mathf.MoveTowards(c.a, Activo ? 0.85f : 0.2f, 3f * Time.deltaTime);
                halo.color = c;
            }
        }

        void Poner(bool v)
        {
            if (Activo == v) return;
            Activo = v;
            if (Cambio != null) Cambio(v);
        }
    }
}
