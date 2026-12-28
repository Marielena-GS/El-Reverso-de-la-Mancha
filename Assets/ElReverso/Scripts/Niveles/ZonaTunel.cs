using UnityEngine;

namespace ElReverso.Gameplay
{
    // Túnel: al entrar, la cámara se acerca (zoom 4,5 -> 3,7), el techo se vuelve transparente y salen
    // partículas de polvo. Al salir, todo vuelve. Con "Reducir movimiento" el cambio es inmediato.
    // La zona NO toca la cámara: el controlador del nivel lee ZoomActual (ver PrototipoNivel1.ZoomNivel).
    [RequireComponent(typeof(BoxCollider2D))]
    public class ZonaTunel : MonoBehaviour
    {
        public Camera camara;
        public float zoomNormal = 4.5f, zoomTunel = 3.7f, velocidad = 2.5f;
        public SpriteRenderer mascaraTecho;

        int dentro;
        public float ZoomActual { get; private set; }
        public bool Activa { get { return dentro > 0 || !Mathf.Approximately(ZoomActual, zoomNormal); } }
        float alfaMascara = 1f;

        void Reset() { GetComponent<BoxCollider2D>().isTrigger = true; }

        void OnTriggerEnter2D(Collider2D otro) { if (otro.GetComponent<Personaje>() != null) dentro++; }
        void OnTriggerExit2D(Collider2D otro) { if (otro.GetComponent<Personaje>() != null) dentro = Mathf.Max(0, dentro - 1); }
        void Awake() { ZoomActual = zoomNormal; }
        void OnDisable() { dentro = 0; }

        public float ZoomObjetivo { get { return dentro > 0 ? zoomTunel : zoomNormal; } }

        void Update()
        {
            bool queremos = dentro > 0;
            float meta = ZoomObjetivo;
            ZoomActual = Personaje.reducirMovimiento ? meta : Mathf.MoveTowards(ZoomActual, meta, velocidad * Time.deltaTime);

            if (mascaraTecho != null)
            {
                alfaMascara = Mathf.MoveTowards(alfaMascara, queremos ? 0f : 1f, 2f * Time.deltaTime);
                Color c = mascaraTecho.color; c.a = alfaMascara; mascaraTecho.color = c;
            }
        }
    }
}
