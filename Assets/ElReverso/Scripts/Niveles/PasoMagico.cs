using UnityEngine;

namespace ElReverso.Gameplay
{
    // Puente, plataforma de pigmento o raíz que se abre y se cierra. 'colisionaAbierto' = true para puentes y plataformas
    // (se pisan cuando están abiertos); false para raíces que bloquean (estorban mientras están cerradas).
    // Cerrado se ve tenue (un trazo), abierto aparece sólido.
    public class PasoMagico : MonoBehaviour
    {
        public Collider2D colision;
        public SpriteRenderer dibujo;
        public bool colisionaAbierto = true;
        public float alfaCerrado = 0.18f;

        public bool Abierto { get; private set; }
        float k;                                  // 0 cerrado, 1 abierto (animado)

        void Start() { Aplicar(); }

        public void Poner(bool abierto)
        {
            if (Abierto == abierto) return;
            Abierto = abierto;
            Aplicar();
        }

        void Aplicar()
        {
            if (colision != null) colision.enabled = colisionaAbierto ? Abierto : !Abierto;
        }

        void Update()
        {
            k = Mathf.MoveTowards(k, Abierto ? 1f : 0f, (Personaje.reducirMovimiento ? 8f : 3f) * Time.deltaTime);
            if (dibujo == null) return;
            Color c = dibujo.color;
            float visible = colisionaAbierto ? Mathf.Lerp(alfaCerrado, 1f, k) : Mathf.Lerp(1f, 0f, k);
            c.a = visible;
            dibujo.color = c;
        }
    }
}
