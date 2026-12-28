using UnityEngine;

namespace ElReverso.Gameplay
{
    // Vacío de los niveles 2 y 3. En el Nivel 1 Numa no cae; desde el Nivel 2 sí. Quien entra tropieza y
    // reaparece en su último punto seguro, sin perder progreso (misma regla sin castigo del GDD).
    [RequireComponent(typeof(BoxCollider2D))]
    public class ZonaVacio : MonoBehaviour
    {
        public bool afectaANuma = true;
        public bool afectaALumo = true;

        void Reset() { GetComponent<BoxCollider2D>().isTrigger = true; }

        void OnTriggerEnter2D(Collider2D otro)
        {
            Personaje p = otro.GetComponent<Personaje>();
            if (p == null) return;
            if (p.esNuma ? !afectaANuma : !afectaALumo) return;
            p.Tropezar(0.6f, 0);
        }
    }
}
