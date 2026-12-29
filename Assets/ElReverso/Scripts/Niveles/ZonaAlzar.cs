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
        public SpriteRenderer luz;              // la silueta pintada en dorado, encima de su versión gris: se enciende con la magia

        public bool Activo { get; private set; }
        public static ZonaAlzar ConNuma { get; private set; }   // zona donde está Numa (pista flotante "F")
        public event Action<bool> Cambio;

        Personaje numa;
        float haloBase;

        void Start() { if (halo != null) haloBase = halo.transform.localScale.magnitude; }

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

            // La silueta es gris y respira con un brillo suave (aquí se puede alzar). Con Numa dentro late más fuerte, y al
            // mantener F se enciende entera en dorado.
            float late = 0.5f + 0.5f * Mathf.Sin(Time.time * (numa != null ? 5f : 2.2f));
            float meta = Activo ? 1f : (numa != null ? 0.35f + 0.35f * late : 0.08f + 0.17f * late);
            if (luz != null)
            {
                Color c = luz.color;
                c.a = Mathf.MoveTowards(c.a, meta, (Activo ? 4f : 2f) * Time.deltaTime);
                luz.color = c;
            }
            if (halo != null)
            {
                Color c = halo.color;
                c.a = Mathf.MoveTowards(c.a, Activo ? 0.8f : meta * 0.6f, 3f * Time.deltaTime);
                halo.color = c;
                halo.transform.localScale = halo.transform.localScale.normalized * haloBase * (1f + (Activo ? 0.08f : 0.05f) * late);
            }
        }

        void Poner(bool v)
        {
            if (Activo == v) return;
            Activo = v;
            if (v && PrototipoNivel1.I != null) PrototipoNivel1.I.Destello((Vector2)transform.position + Vector2.up * 0.4f, "destellos", 1.6f);
            if (Cambio != null) Cambio(v);
        }
    }
}
