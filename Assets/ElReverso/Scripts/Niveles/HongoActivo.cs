using UnityEngine;
using ElReverso.Core;

namespace ElReverso.Gameplay
{
    // Efecto temporal sobre un Personaje. Se añade solo al recoger un hongo y se destruye al terminar,
    // devolviendo escala, masa y velocidad a los valores que tenía antes.
    //   Gigante: crece x2,5 con un rebote y masa 100 (aplasta bichos)  |  Dorado: brilla como oro, inmune a la tinta  |  Lento: azul, 30 % de velocidad
    // Al tomarlo salen destellos y un aura de color lo rodea; en el último segundo y medio el aura parpadea.
    public class HongoActivo : MonoBehaviour
    {
        public const float EscalaGigante = 2.5f, MasaGigante = 100f, FactorLento = 0.3f;

        const float Crecer = 0.5f, Aviso = 1.6f;          // segundos que tarda en crecer / parpadeo antes de acabar

        Personaje p;
        Rigidbody2D rb;
        EstadoHongo estado;
        float empieza, termina, masa0, vel0;
        int orden0;
        float escala0;
        Color color0;
        bool aplicado;
        SpriteRenderer aura;                               // resplandor mágico mientras dura el poder
        float auraBase = 1f;                               // escala local para que mida ~1,6 veces al personaje

        public EstadoHongo Estado { get { return estado; } }
        public float Restante { get { return Mathf.Max(0f, termina - Time.time); } }

        public static bool EsInmune(Personaje persona)
        {
            HongoActivo h = persona != null ? persona.GetComponent<HongoActivo>() : null;
            return h != null && h.estado == EstadoHongo.Dorado;
        }

        public static void Aplicar(Personaje persona, EstadoHongo nuevo, float segundos)
        {
            if (persona == null || nuevo == EstadoHongo.Normal) return;
            HongoActivo h = persona.GetComponent<HongoActivo>();
            if (h == null) h = persona.gameObject.AddComponent<HongoActivo>();
            h.Iniciar(persona, nuevo, segundos);
        }

        void Iniciar(Personaje persona, EstadoHongo nuevo, float segundos)
        {
            Restaurar();                         // un hongo nuevo reemplaza al anterior sin acumular valores
            p = persona;
            rb = p.GetComponent<Rigidbody2D>();
            estado = nuevo;
            empieza = Time.time;
            termina = Time.time + segundos;

            escala0 = p.escalaDibujo;
            orden0 = p.render != null ? p.render.sortingOrder : 10;
            masa0 = rb != null ? rb.mass : 1f;
            vel0 = p.velMax;
            color0 = p.render != null ? p.render.color : Color.white;

            switch (estado)
            {
                case EstadoHongo.Gigante:                  // crece con un rebote (en Update)
                    if (rb != null) rb.mass = MasaGigante;
                    if (p.render != null) p.render.sortingOrder = orden0 + 10;   // no cabe en las cuevas: pasa por delante de la roca
                    break;
                case EstadoHongo.Dorado:
                    if (p.render != null) p.render.color = new Color(1f, 0.85f, 0.4f, color0.a);
                    break;
                case EstadoHongo.Lento:
                    p.velMax = vel0 * FactorLento;
                    if (p.render != null) p.render.color = new Color(0.75f, 0.8f, 1f, color0.a);
                    break;
            }
            aplicado = true;
            CrearAura();
            Chispas(2.6f);
            EventManager.Publish(new PowerUpChanged(p.jugador, (int)estado, true));
        }

        void Update()
        {
            if (!aplicado) return;
            if (Time.time >= termina) { Terminar(); return; }
            float t = Time.time - empieza, resta = termina - Time.time;
            bool mov = !Personaje.reducirMovimiento;

            // Gigante: crece con un rebote elástico, como si el papel se inflara
            if (estado == EstadoHongo.Gigante)
            {
                float u = Mathf.Clamp01(t / Crecer);
                float rebote = mov ? 1f + Mathf.Sin(u * Mathf.PI * 2.5f) * (1f - u) * 0.25f : 1f;
                p.escalaDibujo = escala0 * Mathf.Lerp(1f, EscalaGigante, u) * rebote;   // crece el dibujo; el cuerpo que choca no (no se atasca en cuevas)
            }
            // Dorado: el color brilla y cambia como oro líquido
            if (estado == EstadoHongo.Dorado && p.render != null)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
                p.render.color = Color.Lerp(new Color(1f, 0.78f, 0.25f, color0.a), new Color(1f, 0.97f, 0.75f, color0.a), k);
            }
            // aura que respira; al final parpadea para avisar que el poder se acaba
            if (aura != null)
            {
                float late = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
                float parpadeo = resta < Aviso && Mathf.Repeat(Time.time * 6f, 1f) < 0.4f ? 0.15f : 1f;
                Color c = aura.color; c.a = 0.55f * late * parpadeo; aura.color = c;
                aura.transform.localScale = Vector3.one * auraBase * (1f + (mov ? 0.1f * Mathf.Sin(Time.time * 3f) : 0f));
            }
        }

        void CrearAura()
        {
            if (p.render == null) return;
            GameObject g = new GameObject("AuraHongo");
            g.transform.SetParent(p.transform, false);
            g.transform.localPosition = Vector3.zero;           // la raíz del personaje está en el centro de su cuerpo
            auraBase = p.altoCapsula * 1.6f;
            aura = g.AddComponent<SpriteRenderer>();
            aura.sprite = Arte.Brillo;
            aura.sortingLayerID = p.render.sortingLayerID;
            aura.sortingOrder = p.render.sortingOrder - 1;
            aura.color = estado == EstadoHongo.Gigante ? new Color(1f, 0.55f, 0.85f, 0.5f)
                       : estado == EstadoHongo.Dorado ? new Color(1f, 0.85f, 0.3f, 0.5f) : new Color(0.5f, 0.7f, 1f, 0.5f);
        }

        void Chispas(float tam)
        {
            if (p != null && PrototipoNivel1.I != null)
                PrototipoNivel1.I.Destello(p.transform.position, estado == EstadoHongo.Lento ? "lumo_destellos" : "destellos", tam);
        }

        void Terminar()
        {
            EstadoHongo fin = estado;
            Personaje persona = p;
            Chispas(1.8f);
            Restaurar();
            if (persona != null) EventManager.Publish(new PowerUpChanged(persona.jugador, (int)fin, false));
            Destroy(this);
        }

        void OnDisable() { Restaurar(); }

        void Restaurar()
        {
            if (!aplicado || p == null) { aplicado = false; return; }
            p.escalaDibujo = escala0;
            if (rb != null) rb.mass = masa0;
            p.velMax = vel0;
            if (p.render != null) { p.render.color = color0; p.render.sortingOrder = orden0; }
            if (aura != null) { Destroy(aura.gameObject); aura = null; }
            aplicado = false;
        }
    }
}
