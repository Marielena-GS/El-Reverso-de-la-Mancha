using UnityEngine;
using ElReverso.Core;

namespace ElReverso.Gameplay
{
    // Guardián de Origami (Nivel 3). Cuando las tres runas están cargadas al 100 % despierta: bloquea el puente
    // acordeón y abre la Puerta Rúnica (Anverso) y el Portal del Vórtice (Reverso).
    public class GuardianOrigamiPuzzle : MonoBehaviour
    {
        public ReceptorRunaOrigami[] runasRequeridas;
        public SpriteRenderer dibujo;
        public Sprite dormido, despierto;
        public PuenteAcordeonPuzzle puente;             // opcional
        public GameObject puertaRunica, portalVortice;  // desactivados hasta que despierte

        public bool Despierto { get; private set; }

        void Start() { Poner(false); }

        public void Reiniciar()
        {
            for (int i = 0; i < runasRequeridas.Length; i++) if (runasRequeridas[i] != null) runasRequeridas[i].Reiniciar();
            Poner(false);
        }

        void Update()
        {
            if (Despierto) return;
            for (int i = 0; i < runasRequeridas.Length; i++)
                if (runasRequeridas[i] == null || !runasRequeridas[i].Completa) return;

            Poner(true);
            if (puente != null) puente.Bloquear();
            EventManager.Publish(new GuardianAwakened(transform.position));
        }

        public float CargaTotal
        {
            get
            {
                if (runasRequeridas.Length == 0) return 0f;
                float s = 0f;
                for (int i = 0; i < runasRequeridas.Length; i++) if (runasRequeridas[i] != null) s += runasRequeridas[i].Carga;
                return s / runasRequeridas.Length;
            }
        }

        void Poner(bool v)
        {
            Despierto = v;
            if (dibujo != null) { Sprite s = v ? despierto : dormido; if (s != null) dibujo.sprite = s; }
            if (puertaRunica != null) puertaRunica.SetActive(v);
            if (portalVortice != null) portalVortice.SetActive(v);
        }
    }
}
