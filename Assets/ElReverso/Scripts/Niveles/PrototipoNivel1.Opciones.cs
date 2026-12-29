using UnityEngine;
using ElReverso.Core;

// Opciones de la pausa: las teclas de cada personaje a gusto de quien juega (en 1 jugador, solo las suyas; el
// compañero mágico no usa teclas) y el cambio de personaje. Se toca la tecla y se pulsa la nueva; si ya la usaba
// otra acción, las dos se intercambian. Todo el juego (pistas, tutorial, ayuda) muestra después la tecla elegida.
public partial class PrototipoNivel1
{
    bool verOpciones;
    int esperaJ = -1, esperaA = -1;               // tecla que se está cambiando (personaje y acción)
    int clicOpcion = -1;                          // 0 listo · 1 personaje · 2 restablecer
    string avisoOpciones = "";
    float tOpciones, tAvisoOpciones;

    void AbrirOpciones() { verOpciones = true; esperaJ = -1; esperaA = -1; avisoOpciones = ""; tOpciones = Time.unscaledTime; clicOpcion = -1; }

    // Devuelve true mientras las opciones están abiertas (el menú de pausa espera detrás).
    bool ManejarOpciones()
    {
        if (!verOpciones) return false;
        int clic = clicOpcion;
        clicOpcion = -1;
        if (esperaJ >= 0) return true;                                 // la tecla nueva se recoge en OnGUI
        if (Entrada.Menu() || clic == 0) { verOpciones = false; tMenu = Time.unscaledTime; AudioManager.Efecto("mensaje"); }
        else if (clic == 1) { verOpciones = false; confirmarMenu = false; Time.timeScale = 1f; AbrirEleccion(); }
        else if (clic == 2) { Entrada.Restablecer(); AvisoOpciones("Volvieron las teclas de siempre."); }
        return true;
    }

    void AvisoOpciones(string t) { avisoOpciones = t; tAvisoOpciones = Time.unscaledTime; }

    void GUIOpciones(Rect todo, float s)
    {
        float W = todo.width, H = todo.height, T = Time.unscaledTime;
        float a = Estilo.Suave((T - tOpciones) / 0.3f);
        Event ev = Event.current;

        // la tecla nueva
        if (esperaJ >= 0 && ev.type == EventType.KeyDown && ev.keyCode != KeyCode.None)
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

        GUI.color = new Color(Estilo.Noche.r, Estilo.Noche.g, Estilo.Noche.b, 0.82f * a);
        GUI.DrawTexture(todo, Texture2D.whiteTexture);
        NebulosasPintura(todo, s, 0.7f * a);
        PolvoMagico(todo, a, s);

        // en 1 jugador solo las teclas de quien juega; en pareja, las de los dos
        int[] quienes = modoSolo ? new[] { jugadorSolo } : new[] { 0, 1 };
        float wCol = Mathf.Min(360f * s, W * 0.4f), filaH = 40f * s;
        int filas = 0;
        foreach (int j in quienes) { int n = 0; for (int i = 0; i < Entrada.NombreAccion.Length; i++) if (Entrada.Usa(j, (Entrada.Accion)i)) n++; filas = Mathf.Max(filas, n); }
        float wPanel = wCol * quienes.Length + 60f * s, hPanel = 150f * s + filas * filaH + 120f * s;
        Rect panel = new Rect(W * 0.5f - wPanel / 2f, H * 0.5f - hPanel / 2f + (1f - a) * 16f * s, wPanel, hPanel);
        Estilo.Redondeado(new Rect(panel.x + 4f * s, panel.y + 8f * s, panel.width, panel.height), new Color(0f, 0f, 0f, 0.3f * a), 22f * s);
        Estilo.Redondeado(panel, new Color(0.03f, 0.03f, 0.08f, 0.76f * a), 22f * s);
        Estilo.Redondeado(panel, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.55f * a), 22f * s, 2f * s);

        TituloMagico(new Rect(panel.x, panel.y + 18f * s, panel.width, 50f * s), "Tus teclas", 36f * s, true, a, TextAnchor.MiddleCenter);
        TextoMagico(new Rect(panel.x + 20f * s, panel.y + 70f * s, panel.width - 40f * s, 26f * s),
            esperaJ >= 0 ? "Pulsa la tecla nueva… (Esc: dejarla como estaba)" : "Toca una tecla para cambiarla", 17f * s, true, 0.8f * a);

        for (int c = 0; c < quienes.Length; c++)
        {
            int j = quienes[c];
            float x = panel.x + 30f * s + c * wCol, y = panel.y + 108f * s;
            TituloMagico(new Rect(x, y, wCol, 34f * s), j == 0 ? "Numa" : "Lumo", 24f * s, true, a, TextAnchor.MiddleCenter);
            y += 42f * s;
            for (int i = 0; i < Entrada.NombreAccion.Length; i++)
            {
                if (!Entrada.Usa(j, (Entrada.Accion)i)) continue;
                Rect fila = new Rect(x, y, wCol - 10f * s, filaH - 4f * s);
                bool esperando = esperaJ == j && esperaA == i, encima = fila.Contains(ev.mousePosition);
                if (encima || esperando)
                    Estilo.Redondeado(fila, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, (esperando ? 0.22f + 0.1f * Mathf.Sin(T * 6f) : 0.1f) * a), 10f * s);
                TextoMagico(new Rect(fila.x + 10f * s, fila.y, fila.width * 0.62f, fila.height), Entrada.NombreAccion[i], 17f * s, true, a);
                string tecla = esperando ? "…" : Entrada.Nombre(j, (Entrada.Accion)i);
                float wt = Estilo.Atajos(0f, 0f, 26f * s, s, true, new[] { tecla, "" }, false);
                Estilo.Atajos(fila.xMax - wt - 12f * s, fila.center.y - 13f * s, 26f * s, s, true, new[] { tecla, "" }, true, esperando ? 0 : -1, a);
                if (encima && ev.type == EventType.MouseDown && ev.button == 0 && esperaJ < 0)
                {
                    esperaJ = j; esperaA = i; avisoOpciones = ""; AudioManager.Efecto("mensaje"); ev.Use();
                }
                y += filaH;
            }
        }

        if (!string.IsNullOrEmpty(avisoOpciones) && T - tAvisoOpciones < 3.5f)
            TextoMagico(new Rect(panel.x, panel.yMax - 112f * s, panel.width, 26f * s), avisoOpciones, 17f * s, true, a * Mathf.Clamp01((3.5f - (T - tAvisoOpciones)) / 0.6f));

        // botones en la cinta de papel: restablecer · cambiar de personaje · listo
        string[] botones = { "Restablecer", modoSolo ? "Cambiar de personaje" : "Jugar en 1 jugador", "Listo" };
        int[] accion = { 2, 1, 0 };
        float wb = (panel.width - 60f * s) / 3f;
        for (int i = 0; i < 3; i++)
        {
            Rect area = new Rect(panel.x + 30f * s + i * wb, panel.yMax - 76f * s, wb - 10f * s, 42f * s);
            bool encima = area.Contains(ev.mousePosition);
            if (encima)
            {
                GUI.color = new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.4f * a);
                GUI.DrawTexture(new Rect(area.x - 10f * s, area.y - 10f * s, area.width + 20f * s, area.height + 20f * s), Arte.BrilloSuave);
                GUI.color = Color.white;
            }
            TextoEnCinta(area, botones[i], 17f * s, (encima ? 1f : 0.85f) * a);
            if (encima && ev.type == EventType.MouseDown && ev.button == 0 && esperaJ < 0) { clicOpcion = accion[i]; ev.Use(); }
        }
    }
}
