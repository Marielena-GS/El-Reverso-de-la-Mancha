using UnityEngine;

namespace ElReverso.Gameplay
{
    // Prisma del Nivel 3. Recibe el haz y lo emite hacia 'direccionBase' girada uno de tres ángulos (-35°, 0°, +35°).
    // Lumo se ancla en la polea (Interruptor) y cada anclaje avanza al siguiente ángulo. Mientras Numa mantiene
    // ALZAR en el nicho central, el haz se divide en tres (el central y dos a ±28°).
    public class PrismaOptico : MonoBehaviour
    {
        public Interruptor polea;               // Lumo se ancla aquí para girar el prisma
        public ZonaAlzar nichoTriple;           // Numa mantiene ALZAR aquí para dividir el haz
        public float direccionBase = 0f;        // grados (0 = hacia la derecha)
        public float[] angulos = { -35f, 0f, 35f };
        public float divisionTriple = 28f;
        public int indiceInicial = 1;
        public Transform flecha;                // opcional: pivote que apunta hacia donde emite el prisma

        int indice;
        bool poleaAntes;

        public int Indice { get { return indice; } }

        void Start() { indice = Mathf.Clamp(indiceInicial, 0, angulos.Length - 1); }

        void Update()
        {
            bool ahora = polea != null && polea.activo;
            if (ahora && !poleaAntes) indice = (indice + 1) % angulos.Length;
            poleaAntes = ahora;
            if (flecha != null)
                flecha.rotation = Quaternion.Euler(0f, 0f, Mathf.MoveTowardsAngle(flecha.eulerAngles.z, direccionBase + angulos[indice], 240f * Time.deltaTime));
        }

        // Llena 'salidas' con las direcciones de los haces emitidos y devuelve cuántas son (1 o 3).
        public int Salidas(Vector2[] salidas)
        {
            float centro = direccionBase + angulos[indice];
            salidas[0] = Dir(centro);
            if (nichoTriple == null || !nichoTriple.Activo || salidas.Length < 3) return 1;
            salidas[1] = Dir(centro + divisionTriple);
            salidas[2] = Dir(centro - divisionTriple);
            return 3;
        }

        static Vector2 Dir(float grados)
        {
            float r = grados * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), Mathf.Sin(r));
        }
    }
}
