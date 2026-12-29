using System;
using System.Collections.Generic;
using UnityEngine;

// Paleta del GDD, sprites básicos generados por código y carga de las piezas de arte
// (carpeta Resources/Arte). Si una pieza no existe, devuelve null y el juego usa formas simples.
public static class Arte
{
    public static Color Hex(string h)
    {
        Color c;
        ColorUtility.TryParseHtmlString(h, out c);
        return c;
    }

    // Paleta del GDD
    public static readonly Color Crema = Hex("#FBF7EE");
    public static readonly Color Violeta = Hex("#534AB7");
    public static readonly Color Azul = Hex("#86B7E8");
    public static readonly Color Verde = Hex("#0F6E56");
    public static readonly Color Menta = Hex("#9FE1CB");
    public static readonly Color Ocre = Hex("#D9A441");
    public static readonly Color Rosa = Hex("#E8A0BF");
    public static readonly Color GrisNube = Hex("#D3D1C7");
    public static readonly Color Carbon = Hex("#2C2C2A");
    public static readonly Color Indigo = Hex("#1B1A3A");

    // ------------------------------------------------------------ piezas de Resources/Arte
    static readonly Dictionary<string, Texture2D> texturas = new Dictionary<string, Texture2D>();
    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    public static Texture2D Tex(string nombre)
    {
        Texture2D t;
        if (!texturas.TryGetValue(nombre, out t))
        {
            t = Resources.Load<Texture2D>("Arte/" + nombre);
            texturas[nombre] = t;
        }
        return t;
    }

    // pivoteY: 0 = pies (abajo), 0.5 = centro. 100 píxeles = 1 unidad.
    public static Sprite Spr(string nombre, float pivoteY = 0f, float ppu = 100f, float pivoteX = 0.5f)
    {
        string clave = nombre + "|" + pivoteX + "|" + pivoteY + "|" + ppu;
        Sprite s;
        if (sprites.TryGetValue(clave, out s)) return s;
        Texture2D t = Tex(nombre);
        if (t != null)
        {
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(pivoteX, pivoteY), ppu);
        }
        sprites[clave] = s;
        return s;
    }

    // Fondo panorámico de ancho dado en unidades (pivote al centro).
    public static Sprite Fondo(string nombre, float ancho)
    {
        Texture2D t = Tex(nombre);
        if (t == null) return null;
        string clave = nombre + "|fondo|" + ancho;
        Sprite s;
        if (sprites.TryGetValue(clave, out s)) return s;
        s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width / ancho);
        sprites[clave] = s;
        return s;
    }

    // ------------------------------------------------------------ formas generadas
    static Sprite circulo, cuadrado, estrella, espiral, brillo;
    static Texture2D brilloSuave;

    // Círculo blanco con el borde muy difuminado: resplandores, auras y halos.
    public static Texture2D BrilloSuave
    {
        get
        {
            if (brilloSuave != null) return brilloSuave;
            const int n = 64;
            brilloSuave = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * n + x] = new Color(1f, 1f, 1f, a * a);
                }
            brilloSuave.SetPixels(px);
            brilloSuave.Apply();
            return brilloSuave;
        }
    }
    public static Sprite Brillo { get { if (brillo == null) brillo = Sprite.Create(BrilloSuave, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64); return brillo; } }
    public static Sprite Circulo { get { if (circulo == null) circulo = Crear(64, (x, y) => x * x + y * y <= 0.95f); return circulo; } }
    public static Sprite Cuadrado { get { if (cuadrado == null) cuadrado = Crear(8, (x, y) => true); return cuadrado; } }
    public static Sprite Estrella
    {
        get
        {
            if (estrella == null)
                estrella = Crear(96, (x, y) =>
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    float a = Mathf.Atan2(y, x);
                    float lim = 0.42f + 0.58f * Mathf.Pow((Mathf.Cos(5f * (a - Mathf.PI / 2f)) + 1f) / 2f, 1.4f);
                    return r <= lim * 0.97f;
                });
            return estrella;
        }
    }
    public static Sprite Espiral
    {
        get
        {
            if (espiral == null)
                espiral = Crear(96, (x, y) =>
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    if (r > 0.97f) return false;
                    float a = Mathf.Atan2(y, x) / (2f * Mathf.PI);
                    float f = a - r * 2.2f;
                    f = f - Mathf.Floor(f);
                    return f < 0.48f;
                });
            return espiral;
        }
    }

    // Símbolo 0 = círculo, 1 = estrella, 2 = espiral
    public static Sprite Simbolo(int i)
    {
        if (i == 0) return Circulo;
        if (i == 1) return Estrella;
        return Espiral;
    }

    // Puente de luz: arco translúcido (blanco; se tiñe con el color del renderer). 4 x 0,75 unidades.
    static Sprite puenteLuz;
    public static Sprite PuenteLuz
    {
        get
        {
            if (puenteLuz != null) return puenteLuz;
            const int W = 256, H = 48;
            Texture2D t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[W * H];
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)(W - 1);
                float centro = 16f + 10f * (1f - Mathf.Pow(2f * u - 1f, 2f));
                float extremos = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 14f);
                for (int y = 0; y < H; y++)
                {
                    float dy = y - centro;
                    float a = Mathf.Exp(-(dy * dy) / 40f) * 0.85f + Mathf.Exp(-(dy * dy) / 260f) * 0.30f;
                    if (dy > 4f && dy < 7f) a += 0.15f;                     // borde superior más claro
                    px[y * W + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a) * (0.55f + 0.45f * extremos));
                }
            }
            t.SetPixels(px);
            t.Apply();
            puenteLuz = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 64f);
            return puenteLuz;
        }
    }

    static Sprite Crear(int n, Func<float, float, bool> dentro)
    {
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        Color[] px = new Color[n * n];
        for (int j = 0; j < n; j++)
        {
            for (int i = 0; i < n; i++)
            {
                int cubiertos = 0;
                for (int sj = 0; sj < 2; sj++)
                {
                    for (int si = 0; si < 2; si++)
                    {
                        float fx = (i + (si + 0.5f) / 2f) / n * 2f - 1f;
                        float fy = (j + (sj + 0.5f) / 2f) / n * 2f - 1f;
                        if (dentro(fx, fy)) cubiertos++;
                    }
                }
                px[j * n + i] = new Color(1f, 1f, 1f, cubiertos / 4f);
            }
        }
        t.SetPixels(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }
}
