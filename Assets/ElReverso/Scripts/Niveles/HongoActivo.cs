using UnityEngine;
using ElReverso.Core;

namespace ElReverso.Gameplay
{
    // Efecto temporal sobre un Personaje. Se añade solo al recoger un hongo y se destruye al terminar,
    // devolviendo escala, masa y velocidad a los valores que tenía antes.
    //   Gigante: escala x2,5 y masa 100 (empuja y aguanta)  |  Dorado: inmune a la tinta  |  Lento: 30 % de velocidad
    public class HongoActivo : MonoBehaviour
    {
        public const float EscalaGigante = 2.5f, MasaGigante = 100f, FactorLento = 0.3f;

        Personaje p;
        Rigidbody2D rb;
        EstadoHongo estado;
        float termina, masa0, vel0;
        Vector3 escala0;
        Color color0;
        bool aplicado;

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
            termina = Time.time + segundos;

            escala0 = p.transform.localScale;
            masa0 = rb != null ? rb.mass : 1f;
            vel0 = p.velMax;
            color0 = p.render != null ? p.render.color : Color.white;

            switch (estado)
            {
                case EstadoHongo.Gigante:
                    p.transform.localScale = escala0 * EscalaGigante;
                    if (rb != null) rb.mass = MasaGigante;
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
            EventManager.Publish(new PowerUpChanged(p.jugador, (int)estado, true));
        }

        void Update()
        {
            if (aplicado && Time.time >= termina) Terminar();
        }

        void Terminar()
        {
            EstadoHongo fin = estado;
            Personaje persona = p;
            Restaurar();
            if (persona != null) EventManager.Publish(new PowerUpChanged(persona.jugador, (int)fin, false));
            Destroy(this);
        }

        void OnDisable() { Restaurar(); }

        void Restaurar()
        {
            if (!aplicado || p == null) { aplicado = false; return; }
            p.transform.localScale = escala0;
            if (rb != null) rb.mass = masa0;
            p.velMax = vel0;
            if (p.render != null) p.render.color = color0;
            aplicado = false;
        }
    }
}
