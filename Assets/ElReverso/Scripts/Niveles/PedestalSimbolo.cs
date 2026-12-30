using System;
using UnityEngine;
using ElReverso.Core;

namespace ElReverso.Gameplay
{
    // Pedestal del eco (Nivel 3). Quien lo pulsa lo hace de pie sobre él: Numa con F, Lumo con Enter/E.
    // El compañero usa Pulsar() directamente. Un fantasmita puede robar el símbolo: su pedestal queda
    // vacío unos segundos en los dos mundos (gemelo), o hasta que Lumo lo ahuyenta.
    [RequireComponent(typeof(Collider2D))]
    public class PedestalSimbolo : MonoBehaviour, ISabotageable
    {
        public int simbolo;                      // 0 círculo, 1 estrella, 2 espiral
        public int rol;                          // quién lo pulsa: 0 Numa, 1 Lumo
        public Action<PedestalSimbolo> AlPulsar;
        public SpriteRenderer dibujo;
        public PedestalSimbolo gemelo;           // el mismo símbolo en el otro mundo
        public bool sabotajePosible;             // lo activa el nivel mientras hay una ronda en curso
        public float segundosBloqueo = 4f;

        Personaje dentro;
        float bloqueadoHasta, destello, luzHasta;

        public bool Bloqueado { get { return Time.time < bloqueadoHasta; } }

        void Reset() { GetComponent<Collider2D>().isTrigger = true; }

        void OnTriggerStay2D(Collider2D otro)
        {
            Personaje p = otro.GetComponent<Personaje>();
            if (p != null && p.jugador == rol) dentro = p;
        }

        void OnTriggerExit2D(Collider2D otro)
        {
            if (dentro != null && otro.gameObject == dentro.gameObject) dentro = null;
        }

        void Update()
        {
            if (dentro != null && !dentro.controlBot && !dentro.bloqueado)
            {
                bool pulsa = rol == 0 ? Entrada.AlzarPulsa() : Entrada.AccionLumo();
                if (pulsa) Pulsar();
            }
            destello = Mathf.MoveTowards(destello, 0f, 2.5f * Time.deltaTime);
            if (dibujo != null)
            {
                float a = Bloqueado ? 0.12f : (Time.time < luzHasta ? 1f : 0.5f);
                float v = Time.time < luzHasta ? 1.25f : 1f;
                dibujo.color = new Color(Mathf.Min(1f, v), Mathf.Min(1f, v), Mathf.Min(1f, v), a);
                float k = 1f + 0.25f * destello;
                dibujo.transform.localScale = new Vector3(k, k, 1f) * escala0;
            }
        }

        float escala0 = 1f;
        void Start() { if (dibujo != null) escala0 = dibujo.transform.localScale.x; }

        // El eco ilumina los pedestales en el orden de la secuencia.
        public void Iluminar(float segundos) { luzHasta = Time.time + segundos; }

        public void Pulsar()
        {
            if (Bloqueado) return;
            destello = 1f;
            if (AlPulsar != null) AlPulsar(this);
        }

        void Vaciar(float hasta) { bloqueadoHasta = hasta; if (gemelo != null) gemelo.bloqueadoHasta = hasta; }

        // ----- ISabotageable
        public string ObjectId { get { return name; } }
        public Vector3 Position { get { return transform.position + new Vector3(0f, 1.5f, 0f); } }
        public CardSymbol AssociatedSymbol { get { return (CardSymbol)Mathf.Clamp(simbolo, 0, 2); } }
        public bool CanBeSabotaged { get { return sabotajePosible && !Bloqueado; } }
        public void ApplySabotage() { Vaciar(Time.time + segundosBloqueo); EventManager.Publish(new ObjectSabotaged(simbolo, transform.position)); }
        public void RestoreFromSabotage() { Vaciar(0f); EventManager.Publish(new ObjectRestored(simbolo)); }
    }

    // Generación determinista de las secuencias del eco (GDD 3.5.5): misma semilla -> misma secuencia en ambos equipos.
    // No usa el generador global del motor; cada ronda deriva su propia sub-semilla.
    public class EcoColor
    {
        public static readonly int[] Semillas = { 11, 23, 37, 41, 58 };      // conjunto fijo de semillas aprobadas
        public static readonly int[] Largo = { 2, 3, 3 };                    // ronda 1 (2), ronda 2 (3), ronda 3 invertida (3)
        public enum Resultado { Avanza, Falla, NuevaRonda, Fin }

        public int Ronda { get; private set; }
        public int Avance { get; private set; }
        public int[] Secuencia { get; private set; }
        public bool Terminado { get; private set; }
        public bool Invertida { get { return Ronda >= 2; } }      // en la ronda 3 quien ve los símbolos es Numa
        readonly int semilla;

        public EcoColor(int indiceSemilla)
        {
            semilla = Semillas[Mathf.Abs(indiceSemilla) % Semillas.Length];
            Secuencia = Generar(semilla, 0, Largo[0]);
        }

        public static int[] Generar(int semilla, int ronda, int n)
        {
            System.Random rng = new System.Random(semilla * 7919 + ronda * 104729 + 17);
            int[] s = new int[n];
            for (int i = 0; i < n; i++)
            {
                int v;
                do { v = rng.Next(3); } while (i > 0 && v == s[i - 1]);
                s[i] = v;
            }
            return s;
        }

        public Resultado Pulsar(int simbolo)
        {
            if (Terminado) return Resultado.Fin;
            if (simbolo != Secuencia[Avance]) { Avance = 0; return Resultado.Falla; }
            Avance++;
            if (Avance < Secuencia.Length) return Resultado.Avanza;
            Avance = 0;
            Ronda++;
            if (Ronda >= Largo.Length) { Terminado = true; return Resultado.Fin; }
            Secuencia = Generar(semilla, Ronda, Largo[Ronda]);
            return Resultado.NuevaRonda;
        }
    }
}
