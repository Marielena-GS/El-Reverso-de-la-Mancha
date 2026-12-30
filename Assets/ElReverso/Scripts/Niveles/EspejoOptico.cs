using UnityEngine;
using ElReverso.Core;

namespace ElReverso.Gameplay
{
    // Espejo del Nivel 3. Cada espejo del Anverso (donde actúa Numa) tiene un gemelo en el Reverso (donde rebota el
    // haz): al girar uno, el otro copia el ángulo. Numa lo gira 45° con C.
    //  - Anverso: collider en modo Trigger (zona de uso de Numa).
    //  - Reverso: collider sólido en la capa EspejoOptico (lo que ve el rayo). La superficie es transform.up.
    public class EspejoOptico : MonoBehaviour
    {
        public int id;
        public bool esAnverso;
        public EspejoOptico gemelo;
        public float anguloSolucion;                    // ángulo que refleja el haz hacia la runa
        public CardSymbol simbolo = CardSymbol.Espiral;
        public float velocidadGiro = 360f;              // grados por segundo
        public float pasoGrados = 45f;

        float anguloObjetivo;

        public Vector2 Normal { get { return transform.up; } }
        public bool Alineado { get { float d = Mathf.Repeat(anguloObjetivo - anguloSolucion, 180f); return d < 1f || d > 179f; } }

        void Start() { anguloObjetivo = transform.eulerAngles.z; }

        // ----- giro
        public void Rotar()
        {
            Poner(anguloObjetivo + pasoGrados, true);
        }

        void Poner(float grados, bool avisar)
        {
            anguloObjetivo = Mathf.Repeat(grados, 360f);
            if (gemelo != null) gemelo.Copiar(anguloObjetivo);
            if (avisar) EventManager.Publish(new MirrorRotated(id, Mathf.RoundToInt(anguloObjetivo)));
        }

        void Copiar(float grados) { anguloObjetivo = Mathf.Repeat(grados, 360f); }

        public static EspejoOptico CercaDeNuma { get; private set; }   // para la pista flotante "C"
        Personaje numaCerca;

        void Update()
        {
            if (numaCerca != null && !numaCerca.controlBot && !numaCerca.bloqueado && Entrada.GirarEspejoPulsa()) Rotar();
            float z = Mathf.MoveTowardsAngle(transform.eulerAngles.z, anguloObjetivo, velocidadGiro * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, 0f, z);
        }

        // ----- uso de Numa (solo el espejo del Anverso); la tecla se lee en Update para no perder pulsaciones
        void OnTriggerStay2D(Collider2D otro)
        {
            if (!esAnverso) return;
            Personaje p = otro.GetComponent<Personaje>();
            if (p != null && p.esNuma) { numaCerca = p; CercaDeNuma = this; }
        }

        void OnTriggerExit2D(Collider2D otro)
        {
            if (numaCerca != null && otro.gameObject == numaCerca.gameObject) Alejar();
        }

        void OnDisable() { Alejar(); }

        void Alejar()
        {
            numaCerca = null;
            if (CercaDeNuma == this) CercaDeNuma = null;
        }
    }
}
