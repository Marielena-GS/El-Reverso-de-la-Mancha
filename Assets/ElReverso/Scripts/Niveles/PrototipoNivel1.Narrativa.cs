using UnityEngine;
using ElReverso.Core;

// Narrativa del Nivel 3: entre el Nivel 2 y el Nivel 3. Numa y Lumo caminan por separado sobre la ilustración
// mientras las hojas del cuaderno vuelan en el viento. Enter avanza, Esc la salta.
public partial class PrototipoNivel1
{
    int narrPag;
    float tNarrPag;

    static readonly string[] TextoNarrativa3 =
    {
        "Las manchas del camino se secaron, pero el cuaderno siguió abriéndose, página tras página.",
        "Entonces llegó un viento sin dirección. Arrancó las hojas y las echó a volar.\nNuma y Lumo caminaron, cada uno por su lado del papel.",
        "Al fondo de la galería, el eco del color repetía lo que nadie había dicho todavía.",
        "Dicen que más allá hay un Ojo que nunca duerme y un Guardián de papel que solo despierta\ncuando los dos dicen lo mismo a la vez.",
        "—Si nos separamos, no pasa nada —pensó Numa.\n—Si nos perdemos, nos buscamos —pensó Lumo.\nY entraron.",
    };

    void IniciarNarrativa3()
    {
        narrPag = 0;
        tNarrPag = Time.time;
        CambiarFase(Fase.Narrativa);
    }

    void ActualizarNarrativa()
    {
        if (Entrada.Menu()) { IniciarNivelExtra(3); return; }
        bool auto = Time.time - tNarrPag > 7f;
        if (Time.time - tNarrPag > 0.6f && (Entrada.Avanzar() || auto))
        {
            narrPag++;
            tNarrPag = Time.time;
            if (narrPag >= TextoNarrativa3.Length) IniciarNivelExtra(3);
        }
    }

    void GUINarrativa(Rect todo, float s)
    {
        float W = todo.width, H = todo.height, T = Time.time;
        float total = Mathf.Clamp01((narrPag + Mathf.Clamp01((T - tNarrPag) / 7f)) / TextoNarrativa3.Length);

        GUI.color = new Color(0.05f, 0.04f, 0.1f, 1f);
        GUI.DrawTexture(todo, Texture2D.whiteTexture);
        Texture2D fondo = Arte.Tex("esc_narrativa");
        if (fondo != null)
        {
            GUI.color = new Color(1f, 1f, 1f, Estilo.Suave((T - tFase) / 1.2f));
            GUI.DrawTexture(todo, fondo, ScaleMode.ScaleAndCrop, true);
        }
        GUI.color = new Color(0f, 0f, 0.05f, 0.25f);
        GUI.DrawTexture(todo, Texture2D.whiteTexture);

        // hojas del cuaderno en el viento
        for (int i = 0; i < 9; i++)
        {
            Texture2D h = Arte.Tex("Narrativa/hoja_" + (1 + i % 5));
            if (h == null) continue;
            float vel = reducirMov ? 0.015f : 0.05f + 0.012f * (i % 4);
            float u = Mathf.Repeat(T * vel + i * 0.137f, 1.2f) - 0.1f;
            float x = u * W;
            float y = H * (0.12f + 0.62f * ((i * 0.37f) % 1f)) + Mathf.Sin(T * (0.9f + 0.15f * i) + i) * 28f * s;
            float tam = (70f + 18f * (i % 3)) * s;
            float w = tam * h.width / h.height;
            Matrix4x4 m = GUI.matrix;
            GUIUtility.RotateAroundPivot(reducirMov ? 0f : Mathf.Sin(T * 1.3f + i * 2f) * 35f + u * 120f, new Vector2(x, y));
            GUI.color = new Color(1f, 1f, 1f, 0.85f);
            GUI.DrawTexture(new Rect(x - w * 0.5f, y - tam * 0.5f, w, tam), h, ScaleMode.ScaleToFit, true);
            GUI.matrix = m;
        }
        GUI.color = Color.white;

        // Numa (suelo, de izquierda a derecha) y Lumo (flota, de derecha a izquierda): caminan por separado
        float paso = reducirMov ? 0f : Mathf.Sin(T * 7f);
        DibujarCaminante(todo, s, "Personajes/numa_camina", "Personajes/numa_idle", Mathf.Lerp(0.08f, 0.42f, total), 0.86f, 0.26f, false, Mathf.Abs(paso) * 6f * s);
        DibujarCaminante(todo, s, "Personajes/lumo_flota", "Personajes/lumo_idle", Mathf.Lerp(0.92f, 0.58f, total), 0.74f, 0.22f, true, Mathf.Sin(T * 2.2f) * 10f * s);

        // texto
        float a = Estilo.Suave((T - tNarrPag) / 0.8f);
        Rect caja = new Rect(W * 0.12f, H * 0.04f, W * 0.76f, H * 0.2f);
        Estilo.Redondeado(caja, new Color(0.03f, 0.03f, 0.08f, 0.55f * a), 18f * s);
        TextoMagico(new Rect(caja.x + 20f * s, caja.y + 8f * s, caja.width - 40f * s, caja.height - 16f * s), TextoNarrativa3[Mathf.Clamp(narrPag, 0, TextoNarrativa3.Length - 1)], 26f * s, true, a);
        Estilo.AtajosCentrados(new Rect(0f, H * 0.94f, W, 26f * s), 24f * s, s, true, new[] { "Enter", "seguir", "Esc", "saltar" }, -1, 0.8f);
    }

    void DibujarCaminante(Rect todo, float s, string camina, string quieto, float fx, float fy, float altoRel, bool flipX, float rebote)
    {
        Texture2D t = Arte.Tex(camina) ?? Arte.Tex(quieto);
        if (t == null) return;
        float h = todo.height * altoRel, w = h * t.width / t.height;
        Rect r = new Rect(todo.width * fx - w * 0.5f, todo.height * fy - h - rebote, w, h);
        GUI.color = new Color(0f, 0f, 0f, 0.25f);
        GUI.DrawTexture(new Rect(r.center.x - w * 0.35f, todo.height * fy - 6f * s, w * 0.7f, 12f * s), Arte.Circulo.texture, ScaleMode.StretchToFill, true);
        GUI.color = Color.white;
        if (flipX) GUI.DrawTexture(new Rect(r.xMax, r.y, -r.width, r.height), t, ScaleMode.ScaleToFit, true);
        else GUI.DrawTexture(r, t, ScaleMode.ScaleToFit, true);
    }
}
