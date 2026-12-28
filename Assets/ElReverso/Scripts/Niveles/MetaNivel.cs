using UnityEngine;

namespace ElReverso.Gameplay
{
    // Puerta (Anverso, para Numa) o portal (Reverso, para Lumo) al final de un nivel. 'Dentro' = su personaje la está tocando.
    [RequireComponent(typeof(Collider2D))]
    public class MetaNivel : MonoBehaviour
    {
        public int rol;                       // 0 Numa, 1 Lumo
        public bool Dentro { get; private set; }

        void Reset() { GetComponent<Collider2D>().isTrigger = true; }

        void OnTriggerStay2D(Collider2D otro)
        {
            Personaje p = otro.GetComponent<Personaje>();
            if (p != null && p.jugador == rol && p.EnSuelo && !p.Paralizado) Dentro = true;
        }

        void OnTriggerExit2D(Collider2D otro)
        {
            Personaje p = otro.GetComponent<Personaje>();
            if (p != null && p.jugador == rol) Dentro = false;
        }

        void OnDisable() { Dentro = false; }
    }
}
