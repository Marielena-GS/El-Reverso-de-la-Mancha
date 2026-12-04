using UnityEngine;

// Diario de Recuerdos (GDD): cuaderno abierto con 6 sellos en parejas (Anverso + Reverso por nivel).
// Página izquierda: la pareja del nivel (los sellos se pegan con animación al terminar el nivel).
// Página derecha: la colección completa (3 columnas x 2 filas) y la frase del recuerdo.
public static class Diario
{
    public static readonly string[] Nombres = { "Hoja", "Estrella", "Gota", "Espiral", "Flor", "Mancha" };
    public static readonly string[] Frases =
    {
        "Una señal. Alguien la vio.",
        "Ser distinto también sirve.",
        "Uno vio la mitad. El otro, la otra."
    };
    public const float DuracionPegado = 3.3f;

    static void Img(string nombre, Rect r, float alfa, float angulo = 0f)
    {
        Texture2D t = Arte.Tex(nombre);
        if (t == null) return;
        Matrix4x4 m = GUI.matrix;
        if (Mathf.Abs(angulo) > 0.01f) GUIUtility.RotateAroundPivot(angulo, r.center);
        GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.DrawTexture(r, t, ScaleMode.ScaleToFit, true);
        GUI.matrix = m;
        GUI.color = Color.white;
    }

    // "Back out": se pasa un poco y vuelve, como un sello que se estampa.
    static float Estampa(float p)
    {
        float q = Mathf.Clamp01(p) - 1f;
        return 1f + 2.70158f * q * q * q + 1.70158f * q * q;
    }

    public static int Coleccion(bool[] sellos)
    {
        int n = 0;
        for (int i = 0; i < sellos.Length; i++) if (sellos[i]) n++;
        return n;
    }

    // area: zona de la pantalla donde se dibuja. animNivel: 1..3 si se están pegando sellos (t = segundos desde que se abrió), 0 si solo se consulta.
    public static void Dibujar(Rect area, float s, bool[] sellos, int animNivel, float t, GUIStyle pag, GUIStyle tit, GUIStyle blanco, string pie)
    {
        GUI.color = new Color(Arte.Indigo.r, Arte.Indigo.g, Arte.Indigo.b, 0.9f);
        GUI.DrawTexture(area, Arte.Cuadrado.texture);
        GUI.color = Color.white;

        Texture2D libro = Arte.Tex("diario_abierto");
        float aspecto = (libro != null) ? (float)libro.width / libro.height : 2.6f;
        float dw = Mathf.Min(area.width * 0.94f, area.height * 0.74f * aspecto);
        float dh = dw / aspecto;
        float dx = area.x + (area.width - dw) * 0.5f;
        float dy = area.y + (area.height - dh) * 0.5f - 8f * s;
        Img("diario_abierto", new Rect(dx, dy, dw, dh), 1f);

        Rect pi = new Rect(dx + dw * 0.075f, dy + dh * 0.12f, dw * 0.40f, dh * 0.76f);
        Rect pd = new Rect(dx + dw * 0.525f, dy + dh * 0.12f, dw * 0.40f, dh * 0.76f);

        int nivel = animNivel;
        if (nivel <= 0)
        {
            nivel = 1;
            for (int i = 0; i < sellos.Length; i++) if (sellos[i]) nivel = i / 2 + 1;
        }

        // ---------------- página izquierda: la pareja del nivel
        GUI.Label(new Rect(pi.x, pi.y, pi.width, 28f * s), "Página " + nivel, tit);
        float ss = Mathf.Min(pi.width * 0.42f, pi.height * 0.52f);
        for (int k = 0; k < 2; k++)
        {
            int idx = (nivel - 1) * 2 + k;
            float cx = pi.x + pi.width * (k == 0 ? 0.27f : 0.73f);
            float cy = pi.y + pi.height * 0.46f;
            Rect r = new Rect(cx - ss / 2f, cy - ss / 2f, ss, ss);
            Img("sello_vacio", r, 0.9f);
            if (animNivel > 0 && sellos[idx])
            {
                float aterriza = 0.9f + k * 1.1f;
                float p = Mathf.Clamp01((t - aterriza) / 0.5f);
                if (p > 0f)
                {
                    float e = Estampa(p);
                    float esc = Mathf.Lerp(1.8f, 1f, e);
                    float ang = Mathf.Lerp(16f * (k == 0 ? 1f : -1f), k == 0 ? -3f : 3f, e);
                    Rect g = new Rect(cx - ss * esc / 2f, cy - ss * esc / 2f, ss * esc, ss * esc);
                    Img("sello_" + idx, g, p, ang);
                    if (p >= 1f)
                    {
                        float despues = t - aterriza - 0.5f;
                        Rect cinta = new Rect(cx - ss * 0.62f, cy - ss * 0.62f, ss * 0.55f, ss * 0.16f);
                        Img("cinta_" + (k + 1), cinta, Mathf.Clamp01(despues * 4f), -38f);
                        if (despues < 0.8f)
                        {
                            float a = 1f - despues / 0.8f;
                            float d = ss * (1.3f + despues * 0.6f);
                            Img("destellos", new Rect(cx - d / 2f, cy - d / 2f, d, d), a);
                        }
                    }
                }
            }
            else if (animNivel <= 0 && sellos[idx])
            {
                Img("sello_" + idx, r, 1f, k == 0 ? -3f : 3f);
                Img("cinta_" + (k + 1), new Rect(cx - ss * 0.62f, cy - ss * 0.62f, ss * 0.55f, ss * 0.16f), 1f, -38f);
            }
            GUI.Label(new Rect(cx - ss * 0.8f, cy + ss * 0.55f, ss * 1.6f, 22f * s), Nombres[idx] + " · " + (k == 0 ? "Anverso" : "Reverso"), pag);
            if (!sellos[idx])
                GUI.Label(new Rect(cx - ss * 0.8f, cy + ss * 0.55f + 22f * s, ss * 1.6f, 22f * s), "sin encontrar", pag);
        }

        // ---------------- página derecha: la colección
        int total = Coleccion(sellos);
        // los sellos que aún se están pegando cuentan cuando aterrizan
        if (animNivel > 0)
        {
            for (int k = 0; k < 2; k++)
            {
                int idx = (animNivel - 1) * 2 + k;
                if (sellos[idx] && t < 0.9f + k * 1.1f + 0.5f) total--;
            }
        }
        GUI.Label(new Rect(pd.x, pd.y, pd.width, 28f * s), "Colección  " + total + "/6", tit);
        float cs = Mathf.Min(pd.width / 3.5f, pd.height * 0.29f);
        for (int i = 0; i < 6; i++)
        {
            int c = i % 3, f = i / 3;
            float cx = pd.x + pd.width * (0.17f + 0.33f * c);
            float cy = pd.y + pd.height * (0.30f + 0.30f * f);
            Rect r = new Rect(cx - cs / 2f, cy - cs / 2f, cs, cs);
            bool visible = sellos[i];
            if (animNivel > 0 && i / 2 == animNivel - 1)
            {
                float aterriza = 0.9f + (i % 2) * 1.1f + 0.5f;
                visible = sellos[i] && t >= aterriza;
            }
            if (visible) Img("sello_" + i, r, 1f);
            else Img("sello_vacio", r, 0.55f);
        }
        string extra = "";
        if (sellos[3] && (animNivel <= 0 || t > 3f || animNivel > 2)) extra = "\nAyuda desbloqueada: la cola de mensajes guarda 5 tarjetas.";
        GUI.Label(new Rect(pd.x + pd.width * 0.04f, pd.y + pd.height * 0.80f, pd.width * 0.92f, pd.height * 0.2f),
            "“" + Frases[nivel - 1] + "”" + extra, pag);

        Img("marcapaginas", new Rect(dx + dw * 0.49f, dy - dh * 0.02f, dw * 0.035f, dh * 0.27f), 1f);

        if (!string.IsNullOrEmpty(pie))
            GUI.Label(new Rect(area.x, dy + dh + 14f * s, area.width, 30f * s), pie, blanco);
    }
}
