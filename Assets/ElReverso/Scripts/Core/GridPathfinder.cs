using System.Collections.Generic;
using UnityEngine;

namespace ElReverso.Core
{
    // Un paso de la ruta: la celda y si se llega a ella con un salto desde la anterior.
    public struct Paso
    {
        public int x, y;
        public bool salto;
    }

    // Buscador de rutas A* sobre una cuadrícula de celdas (GDD 7.19).
    //  - Una celda es "caminable" si tiene suelo y no está bloqueada (charcos de tinta).
    //  - Caminar a una celda vecina cuesta 1.
    //  - Saltar sobre un hueco o un charco cuesta (distancia + 2) y solo sale de un borde.
    //  - Heurística: distancia Manhattan, admisible porque ningún paso cuesta menos que su distancia.
    public class GridPathfinder
    {
        public readonly int ancho, alto;
        public readonly float celda;
        public readonly Vector2 origen;
        public int maxSalto = 10;                  // en celdas (10 x 0,25 = 2,5 u: lo que cubre un salto de Lumo)

        readonly bool[] suelo, bloqueada;
        readonly float[] g;
        readonly int[] padre;
        readonly bool[] vinoSaltando, cerrada;
        readonly List<int> abierta = new List<int>();

        public GridPathfinder(int ancho, int alto, float celda, Vector2 origen)
        {
            this.ancho = ancho; this.alto = alto; this.celda = celda; this.origen = origen;
            int n = ancho * alto;
            suelo = new bool[n]; bloqueada = new bool[n];
            g = new float[n]; padre = new int[n]; vinoSaltando = new bool[n]; cerrada = new bool[n];
        }

        int I(int x, int y) { return y * ancho + x; }
        public bool Dentro(int x, int y) { return x >= 0 && y >= 0 && x < ancho && y < alto; }
        public bool Caminable(int x, int y) { return Dentro(x, y) && suelo[I(x, y)] && !bloqueada[I(x, y)]; }
        public bool Bloqueada(int x, int y) { return Dentro(x, y) && bloqueada[I(x, y)]; }

        public Vector2Int ACelda(Vector2 p)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt((p.x - origen.x) / celda), 0, ancho - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt((p.y - origen.y) / celda), 0, alto - 1);
            return new Vector2Int(x, y);
        }

        public Vector2 ACentro(int x, int y) { return new Vector2(origen.x + (x + 0.5f) * celda, origen.y + (y + 0.5f) * celda); }
        public float BordeX(int x, int dir) { return origen.x + (dir > 0 ? x + 1 : x) * celda; }

        // Marca como suelo todas las celdas de la fila y cuyo centro cae entre x0 y x1 (una isla).
        public void MarcarSuelo(float x0, float x1, int y)
        {
            for (int x = 0; x < ancho; x++)
            {
                float cx = origen.x + (x + 0.5f) * celda;
                if (cx >= x0 && cx <= x1) suelo[I(x, y)] = true;
            }
        }

        // Bloquea (o libera) las celdas de la fila y cuyo centro cae entre x0 y x1.
        public void MarcarBloqueada(float x0, float x1, int y, bool valor)
        {
            for (int x = 0; x < ancho; x++)
            {
                float cx = origen.x + (x + 0.5f) * celda;
                if (cx >= x0 && cx <= x1) bloqueada[I(x, y)] = valor;
            }
        }

        // La celda caminable más cercana (en la misma fila) dentro de un radio, o la misma celda si ya lo es.
        public Vector2Int CaminableCercana(Vector2Int c, int radio)
        {
            if (Caminable(c.x, c.y)) return c;
            for (int d = 1; d <= radio; d++)
            {
                if (Caminable(c.x - d, 0)) return new Vector2Int(c.x - d, 0);
                if (Caminable(c.x + d, 0)) return new Vector2Int(c.x + d, 0);
            }
            return c;
        }

        // Devuelve la ruta (incluye la celda de inicio) o null si no hay camino.
        public List<Paso> Buscar(Vector2Int a, Vector2Int b)
        {
            if (!Caminable(a.x, a.y) || !Caminable(b.x, b.y)) return null;
            int n = ancho * alto;
            for (int i = 0; i < n; i++) { g[i] = float.MaxValue; padre[i] = -1; vinoSaltando[i] = false; cerrada[i] = false; }
            abierta.Clear();
            int ini = I(a.x, a.y), fin = I(b.x, b.y);
            g[ini] = 0f;
            Insertar(ini, H(a.x, a.y, b));

            while (abierta.Count > 0)
            {
                int u = ExtraerMinimo(b);
                if (u == fin) return Reconstruir(fin);
                if (cerrada[u]) continue;
                cerrada[u] = true;
                int ux = u % ancho, uy = u / ancho;

                // caminar: izquierda y derecha, y escalones de una celda arriba o abajo
                for (int dx = -1; dx <= 1; dx += 2) Relajar(u, ux + dx, uy, 1f, false, b);
                Relajar(u, ux, uy + 1, 1f, false, b);
                Relajar(u, ux, uy - 1, 1f, false, b);

                // saltar: solo desde un borde (la celda de al lado no es caminable)
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    if (Caminable(ux + dir, uy)) continue;
                    for (int d = 2; d <= maxSalto; d++)
                        for (int dy = -1; dy <= 1; dy++)
                            if (Caminable(ux + dir * d, uy + dy))
                                Relajar(u, ux + dir * d, uy + dy, d + 2f + (dy != 0 ? 1f : 0f), true, b);
                }
            }
            return null;
        }

        void Relajar(int u, int x, int y, float costo, bool salto, Vector2Int meta)
        {
            if (!Caminable(x, y)) return;
            int v = I(x, y);
            if (cerrada[v]) return;
            float nuevo = g[u] + costo;
            if (nuevo < g[v])
            {
                g[v] = nuevo; padre[v] = u; vinoSaltando[v] = salto;
                Insertar(v, nuevo + H(x, y, meta));
            }
        }

        static float H(int x, int y, Vector2Int meta) { return Mathf.Abs(x - meta.x) + Mathf.Abs(y - meta.y); }

        List<Paso> Reconstruir(int fin)
        {
            List<Paso> ruta = new List<Paso>();
            for (int v = fin; v != -1; v = padre[v])
            {
                Paso p; p.x = v % ancho; p.y = v / ancho; p.salto = vinoSaltando[v];
                ruta.Add(p);
            }
            ruta.Reverse();
            return ruta;
        }

        // ---- montículo mínimo sencillo (lista de nodos; se compara por f = g + h)
        float[] fval;
        void Insertar(int nodo, float f)
        {
            if (fval == null) fval = new float[ancho * alto * 8];
            // la lista guarda pares (nodo, f) intercalados en dos listas paralelas simuladas con el índice
            abierta.Add(nodo);
            if (abierta.Count > fval.Length) System.Array.Resize(ref fval, fval.Length * 2);
            fval[abierta.Count - 1] = f;
            int i = abierta.Count - 1;
            while (i > 0)
            {
                int p = (i - 1) / 2;
                if (fval[p] <= fval[i]) break;
                Intercambiar(i, p);
                i = p;
            }
        }

        int ExtraerMinimo(Vector2Int meta)
        {
            int raiz = abierta[0];
            int ultimo = abierta.Count - 1;
            abierta[0] = abierta[ultimo]; fval[0] = fval[ultimo];
            abierta.RemoveAt(ultimo);
            int i = 0, n = abierta.Count;
            while (true)
            {
                int l = 2 * i + 1, r = l + 1, m = i;
                if (l < n && fval[l] < fval[m]) m = l;
                if (r < n && fval[r] < fval[m]) m = r;
                if (m == i) break;
                Intercambiar(i, m);
                i = m;
            }
            return raiz;
        }

        void Intercambiar(int i, int j)
        {
            int t = abierta[i]; abierta[i] = abierta[j]; abierta[j] = t;
            float f = fval[i]; fval[i] = fval[j]; fval[j] = f;
        }
    }
}
