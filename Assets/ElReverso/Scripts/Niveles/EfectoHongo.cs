using UnityEngine;

namespace ElReverso.Gameplay
{
    // Hongo del Eco: al tocarlo, quien lo recoge recibe el estado elegido durante 'duracion' segundos.
    // Después el hongo queda "consumido" y puede rebrotar (reaparecerEn > 0) para poder repetir el tramo.
    [RequireComponent(typeof(Collider2D))]
    public class EfectoHongo : MonoBehaviour
    {
        public EstadoHongo estado = EstadoHongo.Gigante;
        public float duracion = 8f;
        public float reaparecerEn = 20f;                 // 0 = no vuelve a salir
        public GameObject visualActivo, visualConsumido; // opcionales (hongo_activo / hongo_consumido)

        bool consumido;
        float vuelve;

        void Reset() { GetComponent<Collider2D>().isTrigger = true; }
        void Start() { Mostrar(true); }

        void OnTriggerEnter2D(Collider2D otro)
        {
            if (consumido) return;
            Personaje p = otro.GetComponent<Personaje>();
            if (p == null) return;
            HongoActivo.Aplicar(p, estado, duracion);
            if (PrototipoNivel1.I != null) PrototipoNivel1.I.HongoComido(p, estado, transform.position);
            consumido = true;
            vuelve = reaparecerEn > 0f ? Time.time + reaparecerEn : float.PositiveInfinity;
            Mostrar(false);
        }

        void Update()
        {
            if (consumido && Time.time >= vuelve) { consumido = false; Mostrar(true); }
        }

        void Mostrar(bool activo)
        {
            if (visualActivo != null) visualActivo.SetActive(activo);
            if (visualConsumido != null) visualConsumido.SetActive(!activo);
        }
    }
}
