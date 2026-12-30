using System.Collections.Generic;
using UnityEngine;
using ElReverso.Core;

// Opciones de la pausa: las teclas de cada personaje a gusto de quien juega (en 1 jugador, solo las suyas; el
// compañero mágico no usa teclas) y el cambio de personaje. Se elige con el ratón o con el teclado (↑ ↓ ← →, Enter),
// y se pulsa la tecla nueva; si ya la usaba otra acción, las dos se intercambian. Todo el juego (pistas, tutorial,
// ayuda) muestra después la tecla elegida.
public partial class PrototipoNivel1
{
    bool verOpciones;
    int esperaJ = -1, esperaA = -1;               // tecla que se está cambiando (personaje y acción)
    int selOpcion;                                // elemento marcado: primero las filas de teclas, luego los 3 botones
    int clicOpcion = -1;                          // elemento tocado con el ratón
    string avisoOpciones = "";
    float tOpciones, tAvisoOpciones, tEspera;
    Vector2 ratonOpciones;

    static readonly string[] BotonesOpciones = { "Restablecer", "Personaje", "Listo" };

    // Filas visibles: (personaje, acción). En 1 jugador solo las de quien juega.
    List<Vector2Int> FilasOpciones()
    {
        List<Vector2Int> f = new List<Vector2Int>();
        foreach (int j in modoSolo ? new[] { jugadorSolo } : new[] { 0, 1 })
            for (int i = 0; i < Entrada.NombreAccion.Length; i++)
                if (Entrada.Usa(j, (Entrada.Accion)i)) f.Add(new Vector2Int(j, i));
        return f;
    }

    void AbrirOpciones()
    {
        verOpciones = true; esperaJ = -1; esperaA = -1; avisoOpciones = ""; tOpciones = Time.unscaledTime;
        clicOpcion = -1; selOpcion = 0; ratonOpciones = new Vector2(-1f, -1f);
    }

    // Devuelve true mientras las opciones están abiertas (el menú de pausa espera detrás).
    bool ManejarOpciones()
    {
        if (!verOpciones) return false;
        if (esperaJ >= 0) { clicOpcion = -1; return true; }            // la tecla nueva se recoge en OnGUI
        List<Vector2Int> filas = FilasOpciones();
        int nF = filas.Count, total = nF + BotonesOpciones.Length;
        selOpcion = Mathf.Clamp(selOpcion, 0, total - 1);
        int elegido = clicOpcion;
        clicOpcion = -1;
        bool enBotones = selOpcion >= nF;
        int antes = selOpcion;
        if (Entrada.Abajo()) selOpcion = enBotones ? selOpcion : SiguienteFila(filas, selOpcion, +1);
        if (Entrada.Arriba()) selOpcion = enBotones ? UltimaFilaDe(filas, modoSolo ? jugadorSolo : 0) : SiguienteFila(filas, selOpcion, -1);
        if (Entrada.Derecha() || Entrada.Izquierda())
        {
            int d = Entrada.Derecha() ? 1 : -1;
            if (enBotones) selOpcion = nF + (selOpcion - nF + d + BotonesOpciones.Length) % BotonesOpciones.Length;
            else if (!modoSolo)                                       // de una columna a la otra, a la misma acción si la tiene
            {
                int otro = 1 - filas[selOpcion].x, k = filas.FindIndex(f => f.x == otro);
                if (k >= 0) selOpcion = k;
            }
        }
        if (selOpcion != antes) AudioManager.Efecto("mensaje");
        if (elegido < 0 && Entrada.Avanzar()) elegido = selOpcion;
        if (Entrada.Menu()) elegido = nF + 2;                         // Esc: como "Listo"
        if (elegido < 0) return true;

        selOpcion = elegido;
        if (elegido < nF) { esperaJ = filas[elegido].x; esperaA = filas[elegido].y; avisoOpciones = ""; tEspera = Time.unscaledTime; AudioManager.Efecto("mensaje"); }
        else if (elegido == nF) { Entrada.Restablecer(); AvisoOpciones("Volvieron las teclas de siempre."); AudioManager.Efecto("recogerSello"); }
        else if (elegido == nF + 1) { verOpciones = false; confirmarMenu = false; Time.timeScale = 1f; AbrirEleccion(); }
        else { verOpciones = false; tMenu = Time.unscaledTime; AudioManager.Efecto("mensaje"); }
        return true;
    }

    // ↓ baja por la columna del mismo personaje; al final de la columna pasa a los botones
    int SiguienteFila(List<Vector2Int> filas, int i, int d)
    {
        int j = filas[i].x;
        for (int k = i + d; k >= 0 && k < filas.Count; k += d) if (filas[k].x == j) return k;
        return d > 0 ? filas.Count + 2 : i;                           // abajo del todo: "Listo"
    }

    int UltimaFilaDe(List<Vector2Int> filas, int j) { int k = filas.FindLastIndex(f => f.x == j); return k >= 0 ? k : 0; }

    void AvisoOpciones(string t) { avisoOpciones = t; tAvisoOpciones = Time.unscaledTime; }

    void GUIOpciones(Rect todo, float s)
    {
        float W = todo.width, H = todo.height, T = Time.unscaledTime;
        float a = Estilo.Suave((T - tOpciones) / 0.3f);
        Event ev = Event.current;
        bool raton = ev.mousePosition != ratonOpciones && ev.type == EventType.Repaint;
        if (ev.type == EventType.Repaint) ratonOpciones = ev.mousePosition;

        // la tecla nueva (se ignora la misma pulsación que abrió la espera)
        if (esperaJ >= 0 && ev.type == EventType.KeyDown && ev.keyCode != KeyCode.None && T - tEspera > 0.25f)
        {
            KeyCode k = ev.keyCode;
            if (k == KeyCode.Escape) AvisoOpciones("Sin cambios.");
            else if (Entrada.Reservada(k)) AvisoOpciones("La tecla " + Entrada.NombreTecla(k) + " ya la usa el juego. Elige otra.");
            else
            {
                Entrada.Cambiar(esperaJ, (Entrada.Accion)esperaA, k);
                AvisoOpciones((esperaJ == 0 ? "Numa" : "Lumo") + ": " + Entrada.NombreAccion[esperaA] + " con " + Entrada.NombreTecla(k) + ".");
                AudioManager.Efecto("recogerSello");
            }
            if (k == KeyCode.Escape || !Entrada.Reservada(k)) { esperaJ = -1; esperaA = -1; }
            ev.Use();
        }

        // viene de la pausa, que ya tenía este fondo: se queda puesto y solo aparecen los letreros
        FondoPausa(todo, s, 1f);

        List<Vector2Int> filas = FilasOpciones();
        int[] quienes = modoSolo ? new[] { jugadorSolo } : new[] { 0, 1 };
        float wCol = Mathf.Min(370f * s, W * 0.4f), filaH = 40f * s;
        int maxFilas = 0;
        foreach (int j in quienes) maxFilas = Mathf.Max(maxFilas, filas.FindAll(f => f.x == j).Count);
        float hTitulo = 78f * s, hBoton = 60f * s, wPanel = wCol * quienes.Length + 60f * s, hPanel = 92f * s + maxFilas * filaH + 42f * s;
        float arriba = Mathf.Max(8f * s, (H - (hTitulo + hPanel + hBoton + 48f * s)) / 2f) + (1f - a) * 16f * s;
        Rect panel = new Rect(W * 0.5f - wPanel / 2f, arriba + hTitulo + 4f * s, wPanel, hPanel);
        TextoEnCinta(new Rect(W * 0.5f - 260f * s, arriba, 520f * s, hTitulo), "Tus teclas", 34f * s, a);
        Estilo.Redondeado(panel, new Color(0.03f, 0.03f, 0.08f, 0.74f * a), 22f * s);
        Estilo.Redondeado(panel, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.6f * a), 22f * s, 2f * s);
        TextoMagico(new Rect(panel.x + 16f * s, panel.y + 8f * s, panel.width - 32f * s, 26f * s),
            esperaJ >= 0 ? "Pulsa la tecla nueva… (Esc: dejarla como estaba)" : "Elige una acción y pulsa Enter para cambiarla", 17f * s, true, 0.9f * a);

        for (int c = 0; c < quienes.Length; c++)
        {
            int j = quienes[c];
            float x = panel.x + 30f * s + c * wCol, y = panel.y + 38f * s;
            TextoEnCinta(new Rect(x, y, wCol - 10f * s, 48f * s), j == 0 ? "Numa" : "Lumo", 21f * s, a);
            y += 52f * s;
            for (int k = 0; k < filas.Count; k++)
            {
                if (filas[k].x != j) continue;
                int i = filas[k].y;
                Rect fila = new Rect(x, y, wCol - 10f * s, filaH - 4f * s);
                bool esperando = esperaJ == j && esperaA == i, encima = fila.Contains(ev.mousePosition);
                if (encima && raton && esperaJ < 0) selOpcion = k;
                bool marcada = selOpcion == k || esperando;
                if (marcada)
                    Estilo.Redondeado(fila, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, (esperando ? 0.22f + 0.1f * Mathf.Sin(T * 6f) : 0.14f) * a), 10f * s);
                if (marcada) Estilo.Rombo(new Vector2(fila.x + 8f * s, fila.center.y), 7f * s, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, a));
                TextoMagico(new Rect(fila.x + 20f * s, fila.y, fila.width * 0.62f, fila.height), Entrada.NombreAccion[i], 17f * s, true, (marcada ? 1f : 0.8f) * a);
                string tecla = esperando ? "…" : Entrada.Nombre(j, (Entrada.Accion)i);
                float wt = Estilo.Atajos(0f, 0f, 26f * s, s, true, new[] { tecla, "" }, false);
                Estilo.Atajos(fila.xMax - wt - 12f * s, fila.center.y - 13f * s, 26f * s, s, true, new[] { tecla, "" }, true, esperando ? 0 : -1, a);
                if (encima && ev.type == EventType.MouseDown && ev.button == 0 && esperaJ < 0) { clicOpcion = k; ev.Use(); }
                y += filaH;
            }
        }

        if (!string.IsNullOrEmpty(avisoOpciones) && T - tAvisoOpciones < 3.5f)
            TextoMagico(new Rect(panel.x, panel.yMax - 36f * s, panel.width, 26f * s), avisoOpciones, 17f * s, true, a * Mathf.Clamp01((3.5f - (T - tAvisoOpciones)) / 0.6f));

        // botones: pergaminos como los de la pausa; el marcado brilla, crece un poco y tiene destellos que giran
        string[] textos = { "Restablecer", modoSolo ? "Cambiar de personaje" : "Jugar en 1 jugador", "Listo" };
        float wb = Mathf.Min(320f * s, W * 0.32f), yb = panel.yMax + 8f * s;
        for (int b = 0; b < 3; b++)
        {
            int idx = filas.Count + b;
            Rect r = new Rect(W * 0.5f + (b - 1.5f) * (wb + 8f * s) + 4f * s, yb, wb, hBoton);
            bool encima = r.Contains(ev.mousePosition);
            if (encima && raton && esperaJ < 0) selOpcion = idx;
            bool marcada = selOpcion == idx && esperaJ < 0;
            float k = marcada ? 1.06f + 0.015f * Mathf.Sin(T * 4f) : 1f;
            Rect rk = new Rect(r.center.x - r.width * k / 2f, r.center.y - r.height * k / 2f, r.width * k, r.height * k);
            if (marcada)
            {
                GUI.color = new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.6f * a);
                GUI.DrawTexture(new Rect(rk.x - 24f * s, rk.y - 26f * s, rk.width + 48f * s, rk.height + 52f * s), Arte.BrilloSuave);
                GUI.color = Color.white;
            }
            TextoEnCinta(rk, textos[b], 19f * s * k, (marcada ? 1f : 0.82f) * a);
            if (marcada)
                for (int d = 0; d < 2; d++)
                {
                    float ang = T * 2.2f + d * Mathf.PI;
                    Vector2 c = rk.center + new Vector2(Mathf.Cos(ang) * rk.width * 0.52f, Mathf.Sin(ang) * rk.height * 0.62f);
                    Estilo.Rombo(c, (5f + 2f * Mathf.Sin(T * 6f + d)) * s, new Color(1f, 0.95f, 0.75f, 0.9f * a));
                }
            if (encima && ev.type == EventType.MouseDown && ev.button == 0 && esperaJ < 0) { clicOpcion = idx; ev.Use(); }
        }
        Estilo.AtajosCentrados(new Rect(0f, yb + hBoton + 8f * s, W, 24f * s), 22f * s, s, true,
            new[] { "↑|↓|←|→", "elegir", "Enter", "cambiar", "Esc", "volver" }, -1, 0.85f * a);
    }
}
