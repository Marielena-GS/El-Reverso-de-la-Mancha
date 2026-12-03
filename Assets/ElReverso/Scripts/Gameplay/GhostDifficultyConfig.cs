using UnityEngine;

namespace ElReverso.Gameplay
{
    // Datos de balance de los fantasmitas por nivel. Se pueden crear como recurso (clic derecho en Unity:
    // Create > ElReverso > AI > Ghost Difficulty Config) o generar con ParaNivel(n) en tiempo de ejecución.
    [CreateAssetMenu(fileName = "GhostConfig_N1", menuName = "ElReverso/AI/Ghost Difficulty Config")]
    public class GhostDifficultyConfig : ScriptableObject
    {
        [Header("Movimiento (u/s)")]
        [Tooltip("N1: 1.5 | N2: 2.0 | N3: 2.5 (siempre menor que Lumo: 3.5 u/s)")]
        public float patrolSpeed = 1.5f;
        public float stalkSpeed = 1.8f;
        public float retreatSpeed = 3.2f;

        [Header("Tiempos de espera y sabotaje (s)")]
        [Tooltip("Segundos que espera desde que se activa un mecanismo antes de acecharlo.")]
        public float reactionDelay = 6.0f;
        [Tooltip("Tiempo que tarda en apagar/robar el objeto al llegar (da margen visual).")]
        public float sabotageDuration = 3.0f;
        [Tooltip("Tiempo aturdido con ojos en espiral si Lumo lo espanta.")]
        public float stunDuration = 1.5f;
        [Tooltip("Enfriamiento tras sabotear o retirarse (N1: 25 s | N2: 18 s | N3: 12 s).")]
        public float cooldownAfterRetreat = 25.0f;

        [Header("Defensa de Lumo")]
        [Tooltip("Distancia a la que Lumo puede espantarlo pulsando E o enviando una tarjeta.")]
        public float repelRadius = 2.8f;
        [Tooltip("En el Nivel 3, si es true, solo se espanta con la tarjeta del mismo símbolo o con E.")]
        public bool requireMatchingCard = false;

        [Header("Fantasmitas en escena")]
        public int cantidad = 1;

        // Valores por nivel (Tabla de dificultad del GDD, 7.19).
        public static GhostDifficultyConfig ParaNivel(int nivel)
        {
            GhostDifficultyConfig c = CreateInstance<GhostDifficultyConfig>();
            c.name = "GhostConfig_N" + nivel;
            if (nivel <= 1)
            {
                c.patrolSpeed = 1.5f; c.stalkSpeed = 1.8f; c.reactionDelay = 6.0f; c.sabotageDuration = 3.0f;
                c.cooldownAfterRetreat = 25.0f; c.requireMatchingCard = false; c.cantidad = 1;
            }
            else if (nivel == 2)
            {
                c.patrolSpeed = 2.0f; c.stalkSpeed = 2.4f; c.reactionDelay = 4.0f; c.sabotageDuration = 2.2f;
                c.cooldownAfterRetreat = 18.0f; c.requireMatchingCard = false; c.cantidad = 2;
            }
            else
            {
                c.patrolSpeed = 2.5f; c.stalkSpeed = 3.0f; c.reactionDelay = 2.5f; c.sabotageDuration = 1.6f;
                c.cooldownAfterRetreat = 12.0f; c.requireMatchingCard = true; c.cantidad = 2;
            }
            return c;
        }
    }
}
