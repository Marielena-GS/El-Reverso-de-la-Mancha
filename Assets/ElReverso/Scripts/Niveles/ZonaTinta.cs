using UnityEngine;

namespace ElReverso.Gameplay
{
    // Trampa de tinta (charcos, goteos, zarzas, rodillos). Igual que ZonaPeligro, pero respeta el estado Dorado
    // del Hongo del Eco, que da inmunidad a la tinta. Con "Reducir peligros" solo es decoración.
    [RequireComponent(typeof(BoxCollider2D))]
    public class ZonaTinta : MonoBehaviour
    {
        void Reset() { GetComponent<BoxCollider2D>().isTrigger = true; }

        void OnTriggerEnter2D(Collider2D otro) { Golpear(otro); }
        void OnTriggerStay2D(Collider2D otro) { Golpear(otro); }

        static void Golpear(Collider2D otro)
        {
            if (PrototipoNivel1.reducirPeligros) return;
            Personaje p = otro.GetComponent<Personaje>();
            if (p == null || p.Paralizado || HongoActivo.EsInmune(p)) return;
            p.Tropezar(0.6f, 1);
        }
    }
}
