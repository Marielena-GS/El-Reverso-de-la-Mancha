using UnityEngine;

// Estilo visual de toda la interfaz, a juego con el arte de acuarela del cuaderno:
//  - Letra de fantasía Almendra (Resources/Fuentes, licencia OFL) para todos los textos.
//  - Paneles de "tinta de noche" con borde dorado y rombos en los costados (sobre el juego).
//  - Pergaminos crema con doble borde (tarjetas de la sala y del tutorial).
//  - Teclas dibujadas como piezas de papel, para decir qué pulsar sin escribir "F4" o "ENTER:".
// Almendra no trae flechas ni símbolos (★ ◎ ←): las teclas usan la letra de Unity, que sí los tiene.
public static class Estilo
{
    public static readonly Color Noche = Arte.Hex("#1B1A3A");
    public static readonly Color Oro = Arte.Hex("#E9C46A");
    public static readonly Color TextoClaro = Arte.Hex("#FBF0C8");
    public static readonly Color Tinta = Arte.Hex("#3A2E7A");
    public static readonly Color Papel = Arte.Hex("#FBF5E6");

    // ------------------------------------------------------------ letras
    static Font fuente, negrita;
    static bool cargadas;

    public static Font Fuente { get { Cargar(); return fuente; } }
    public static Font Negrita { get { Cargar(); return negrita; } }

    static void Cargar()
    {
        if (cargadas) return;
        cargadas = true;
        fuente = Resources.Load<Font>("Fuentes/Almendra-Regular");
        negrita = Resources.Load<Font>("Fuentes/Almendra-Bold");
        if (fuente == null) fuente = DelSistema();
        if (negrita == null) negrita = fuente;
    }

    static Font DelSistema()
    {
        try
        {
            string[] instaladas = Font.GetOSInstalledFontNames();
            string[] opciones = { "Gabriola", "Papyrus", "Palatino Linotype", "Georgia" };
            for (int i = 0; i < opciones.Length; i++)
                if (System.Array.IndexOf(instaladas, opciones[i]) >= 0)
                    return Font.CreateDynamicFontFromOSFont(opciones[i], 32);
        }
        catch (System.Exception) { }
        return null;
    }

    // Aplica la letra de fantasía a un estilo (la negrita usa el archivo Bold, sin negrita sintética).
    public static void Aplicar(GUIStyle st, bool enNegrita)
    {
        Font f = enNegrita ? Negrita : Fuente;
        if (f == null) return;
        st.font = f;
        st.fontStyle = FontStyle.Normal;
    }

    static GUIStyle etiquetaClara, etiquetaTinta, tecla;

    // Etiqueta de una línea, centrada en vertical (para las filas de teclas).
    public static GUIStyle Etiqueta(bool clara, int tamano)
    {
        if (etiquetaClara == null)
        {
            etiquetaClara = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow };
            etiquetaClara.padding = new RectOffset(0, 0, 0, 0);
            Aplicar(etiquetaClara, false);
            etiquetaClara.normal.textColor = TextoClaro;
            etiquetaTinta = new GUIStyle(etiquetaClara);
            etiquetaTinta.normal.textColor = Tinta;
        }
        GUIStyle st = clara ? etiquetaClara : etiquetaTinta;
        st.fontSize = Mathf.Max(8, tamano);
        return st;
    }

    static GUIStyle EstiloTecla(float alto)
    {
        if (tecla == null)
        {
            tecla = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow };
            tecla.padding = new RectOffset(0, 0, 0, 0);
            tecla.normal.textColor = Tinta;
        }
        tecla.fontSize = Mathf.Max(8, Mathf.RoundToInt(alto * 0.5f));
        return tecla;
    }

    // ------------------------------------------------------------ formas
    public static void Redondeado(Rect r, Color c, float radio, float borde = 0f)
    {
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, borde, radio);
    }

    public static void Rombo(Vector2 c, float lado, Color color)
    {
        Matrix4x4 m = GUI.matrix;
        GUIUtility.RotateAroundPivot(45f, c);
        GUI.color = color;
        GUI.DrawTexture(new Rect(c.x - lado * 0.5f, c.y - lado * 0.5f, lado, lado), Texture2D.whiteTexture);
        GUI.matrix = m;
        GUI.color = Color.white;
    }

    // Panel de tinta de noche con borde dorado (para los textos sobre el juego).
    public static void Panel(Rect r, float s, float alfa = 1f)
    {
        float radio = Mathf.Min(10f * s, r.height * 0.5f);
        Color f = Noche; f.a = 0.86f * alfa;
        Color b = Oro; b.a = 0.7f * alfa;
        Redondeado(r, f, radio);
        Redondeado(r, b, radio, Mathf.Max(1f, 1.2f * s));
        if (r.height >= 18f * s)
        {
            Color d = Oro; d.a = 0.9f * alfa;
            Rombo(new Vector2(r.x, r.center.y), 6f * s, d);
            Rombo(new Vector2(r.xMax, r.center.y), 6f * s, d);
        }
    }

    // Pergamino crema con doble borde y un rombo arriba (tarjetas grandes).
    public static void Pergamino(Rect r, float s, float alfa = 1f)
    {
        float radio = 16f * s;
        Color sombra = new Color(0f, 0f, 0f, 0.28f * alfa);
        Redondeado(new Rect(r.x + 4f * s, r.y + 7f * s, r.width, r.height), sombra, radio);
        Color p = Papel; p.a = 0.97f * alfa;
        Redondeado(r, p, radio);
        Color b = Tinta; b.a = 0.55f * alfa;
        Redondeado(r, b, radio, 2f * s);
        Color o = Oro; o.a = 0.8f * alfa;
        Rect dentro = new Rect(r.x + 6f * s, r.y + 6f * s, r.width - 12f * s, r.height - 12f * s);
        Redondeado(dentro, o, radio * 0.7f, Mathf.Max(1f, 1f * s));
        Rombo(new Vector2(r.center.x, r.y + 6f * s), 10f * s, o);
        Rombo(new Vector2(r.center.x, r.yMax - 6f * s), 10f * s, o);
    }

    // Línea decorativa con un rombo en el centro.
    public static void Separador(Vector2 centro, float ancho, float s, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(centro.x - ancho * 0.5f, centro.y - 0.6f * s, ancho, 1.2f * s), Texture2D.whiteTexture);
        GUI.color = Color.white;
        Rombo(centro, 7f * s, c);
    }

    // ------------------------------------------------------------ teclas
    public static float AnchoTecla(string t, float alto)
    {
        GUIStyle st = EstiloTecla(alto);
        float w = st.CalcSize(new GUIContent(t)).x;
        return Mathf.Max(alto, w + alto * 0.6f);
    }

    // Una tecla de papel. brillo = halo dorado que late (la tecla que hay que pulsar ahora).
    public static void Tecla(Rect r, string t, float s, bool brillo = false, float alfa = 1f)
    {
        float radio = Mathf.Min(7f * s, r.height * 0.3f);
        if (brillo)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            float g = (4f + 4f * k) * s;
            Color h = Oro; h.a = (0.35f + 0.35f * k) * alfa;
            Redondeado(new Rect(r.x - g, r.y - g, r.width + 2f * g, r.height + 2f * g), h, radio + g);
        }
        Color sombra = Tinta; sombra.a = 0.45f * alfa;
        Redondeado(new Rect(r.x, r.y + 2.5f * s, r.width, r.height), sombra, radio);
        Color p = Papel; p.a = alfa;
        Redondeado(r, p, radio);
        Color b = Tinta; b.a = 0.8f * alfa;
        Redondeado(r, b, radio, Mathf.Max(1f, 1.3f * s));
        GUIStyle st = EstiloTecla(r.height);
        Color c = Tinta; c.a = alfa;
        st.normal.textColor = c;
        GUI.Label(r, t, st);
    }

    // Fila de atajos: pares (teclas, texto). Las teclas van separadas por '|', p. ej. "A|D" o "Enter".
    // Devuelve el ancho total. Si dibujar = false solo mide.
    public static float Atajos(float x, float y, float alto, float s, bool clara, string[] pares, bool dibujar = true, int brilla = -1, float alfa = 1f)
    {
        float x0 = x;
        GUIStyle lbl = Etiqueta(clara, Mathf.RoundToInt(alto * 0.62f));
        Color c = clara ? TextoClaro : Tinta; c.a = alfa;
        lbl.normal.textColor = c;
        for (int i = 0; i + 1 < pares.Length; i += 2)
        {
            if (!string.IsNullOrEmpty(pares[i]))
            {
                string[] teclas = pares[i].Split('|');
                for (int k = 0; k < teclas.Length; k++)
                {
                    float w = AnchoTecla(teclas[k], alto);
                    if (dibujar) Tecla(new Rect(x, y, w, alto), teclas[k], s, brilla == i / 2, alfa);
                    x += w + 3f * s;
                }
                x += 4f * s;
            }
            if (!string.IsNullOrEmpty(pares[i + 1]))
            {
                float w = lbl.CalcSize(new GUIContent(pares[i + 1])).x;
                if (dibujar) GUI.Label(new Rect(x, y - 1f * s, w + 4f, alto), pares[i + 1], lbl);
                x += w;
            }
            if (i + 2 < pares.Length) x += 16f * s;
        }
        return x - x0;
    }

    // Fila de atajos centrada en una zona.
    public static void AtajosCentrados(Rect zona, float alto, float s, bool clara, string[] pares, int brilla = -1, float alfa = 1f)
    {
        float w = Atajos(0f, 0f, alto, s, clara, pares, false);
        Atajos(zona.center.x - w * 0.5f, zona.center.y - alto * 0.5f, alto, s, clara, pares, true, brilla, alfa);
    }

    // Panel de noche ajustado a una fila de atajos centrada.
    public static void BarraAtajos(Rect zona, float alto, float s, string[] pares, float alfa = 1f)
    {
        float w = Atajos(0f, 0f, alto, s, true, pares, false);
        Rect p = new Rect(zona.center.x - w * 0.5f - 18f * s, zona.center.y - alto * 0.5f - 7f * s, w + 36f * s, alto + 14f * s);
        Panel(p, s, alfa);
        Atajos(zona.center.x - w * 0.5f, zona.center.y - alto * 0.5f, alto, s, true, pares, true, -1, alfa);
    }

    public static float Suave(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
}
