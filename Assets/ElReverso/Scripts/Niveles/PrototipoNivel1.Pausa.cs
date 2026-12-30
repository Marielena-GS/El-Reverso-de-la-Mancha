using UnityEngine;
using ElReverso.Core;

// Menú de pausa mágico: fondo de galaxia con el arco, Numa, Lumo y las siluetas doradas, y los carteles de papel pintado.
// Si falta algún dibujo, devuelve false y el menú de siempre (GUIConfirmarMenu) se dibuja como antes.
public partial class PrototipoNivel1
{
    static readonly string[] CartelesPausa4 = { "UI/pausa_continuar", "UI/pausa_reintentar", "UI/pausa_opciones", "UI/pausa_salir" };
    static readonly string[] CartelesPausa2 = { "UI/pausa_continuar", "UI/pausa_salir" };

    // El fondo de la pausa a pantalla completa (recortado), con un velo suave para que se lean los carteles y polvo dorado.
    // Lo comparten la pausa y la ventana de teclas.
    void FondoPausa(Rect todo, float s, float a)
    {
        Texture2D fondo = Arte.Tex("pausa_fondo");
        GUI.color = new Color(1f, 1f, 1f, a);
        if (fondo != null) GUI.DrawTexture(todo, fondo, ScaleMode.ScaleAndCrop, true);
        GUI.color = new Color(0.02f, 0.02f, 0.08f, (fondo != null ? 0.35f : 0.85f) * a);
        GUI.DrawTexture(todo, Texture2D.whiteTexture);
        PolvoMagico(todo, a, s);
    }

    bool PausaMagica(Rect todo, float s)
    {
        string[] op = OpcionesMenu();
        string[] nombres = op.Length == 4 ? CartelesPausa4 : (op.Length == 2 ? CartelesPausa2 : null);
        Texture2D titulo = Arte.Tex("UI/pausa_titulo");
        if (nombres == null || Arte.Tex("pausa_fondo") == null || titulo == null) return false;
        Texture2D[] carteles = new Texture2D[nombres.Length];
        for (int i = 0; i < nombres.Length; i++)
        {
            carteles[i] = Arte.Tex(nombres[i]);
            if (carteles[i] == null) return false;
        }

        float W = todo.width, H = todo.height, T = Time.unscaledTime;
        float a = Estilo.Suave((T - tMenu) / 0.3f);
        Event ev = Event.current;

        FondoPausa(todo, s, a);

        // adornos laterales (opcionales)
        Texture2D ai = Arte.Tex("UI/pausa_adorno_izq"), ad = Arte.Tex("UI/pausa_adorno_der");
        float wAd = W * 0.22f;                                     // caben entre el borde y los carteles, sin cruzarse con ellos
        GUI.color = new Color(1f, 1f, 1f, 0.9f * a);
        if (ai != null) GUI.DrawTexture(new Rect(W * 0.08f, H * 0.42f, wAd, wAd * ai.height / ai.width), ai, ScaleMode.ScaleToFit, true);
        if (ad != null) GUI.DrawTexture(new Rect(W * 0.92f - wAd, H * 0.42f, wAd, wAd * ad.height / ad.width), ad, ScaleMode.ScaleToFit, true);

        // título
        float wt = Mathf.Min(W * 0.24f, H * 0.13f * titulo.width / titulo.height);
        float ht = wt * titulo.height / titulo.width;
        float yTit = H * 0.07f + (1f - a) * 16f * s;
        GUI.color = new Color(1f, 1f, 1f, a);
        GUI.DrawTexture(new Rect(W * 0.5f - wt * 0.5f, yTit, wt, ht), titulo, ScaleMode.ScaleToFit, true);

        // carteles
        int n = carteles.Length;
        float libre = H * 0.93f - (yTit + ht + H * 0.03f);
        float hMax = libre / (n * 1.1f);
        float y = yTit + ht + H * 0.03f;
        for (int i = 0; i < n; i++)
        {
            Texture2D c = carteles[i];
            float h = Mathf.Min(hMax, W * 0.3f * c.height / c.width), w = h * c.width / c.height;
            Rect r = new Rect(W * 0.5f - w * 0.5f, y + i * h * 1.1f, w, h);
            bool encima = r.Contains(ev.mousePosition);
            if (encima && ev.type == EventType.Repaint && ev.mousePosition != ratonMenu) menuSel = i;
            if (encima && ev.type == EventType.MouseDown && ev.button == 0) { clicMenu = i; ev.Use(); }
            bool elegida = i == menuSel;
            float ap = Estilo.Suave((T - tMenu - 0.07f * i) / 0.3f) * a;
            float k = elegida ? 1.08f + 0.02f * Mathf.Sin(T * 4f) : 1f;
            Rect rk = new Rect(r.center.x - w * k * 0.5f, r.center.y - h * k * 0.5f, w * k, h * k);
            if (elegida)
            {
                GUI.color = new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.45f * ap);
                GUI.DrawTexture(new Rect(r.center.x - w * 0.62f, r.center.y - h * 0.9f, w * 1.24f, h * 1.8f), Arte.BrilloSuave);
            }
            GUI.color = new Color(1f, 1f, 1f, (elegida ? 1f : 0.78f) * ap);
            GUI.DrawTexture(rk, c, ScaleMode.ScaleToFit, true);
            GUI.color = Color.white;
        }
        if (ev.type == EventType.Repaint) ratonMenu = ev.mousePosition;
        Estilo.AtajosCentrados(new Rect(0f, H * 0.94f, W, 26f * s), 24f * s, s, true,
            new[] { "↑|↓", "elegir", "Enter", "aceptar", "Esc", "seguir" }, -1, 0.9f * a);
        return true;
    }
}
