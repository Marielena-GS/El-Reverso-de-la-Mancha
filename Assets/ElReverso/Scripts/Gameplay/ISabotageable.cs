using UnityEngine;

namespace ElReverso.Gameplay
{
    // Las 7 tarjetas de comunicación, en el mismo orden que los índices 0 a 6 del juego.
    public enum CardSymbol
    {
        Circulo,
        Estrella,
        Espiral,
        Espera,
        Avanza,
        Listo,
        NoEntiendo
    }

    // Contrato de lo que un fantasmita puede sabotear. El fantasmita no conoce clases concretas:
    // el interruptor (Nivel 1), la marca (Nivel 2) y el símbolo del eco (Nivel 3) implementan esta interfaz.
    public interface ISabotageable
    {
        string ObjectId { get; }
        Vector3 Position { get; }
        CardSymbol AssociatedSymbol { get; }

        // True si el objeto está activo y puede ser saboteado.
        bool CanBeSabotaged { get; }

        // Apaga el interruptor / marca o retira el símbolo del pedestal.
        void ApplySabotage();

        // Devuelve el estado si el fantasmita es aturdido antes de terminar.
        void RestoreFromSabotage();
    }
}
