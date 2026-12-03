using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Intro animada de "El Reverso de la Mancha".
// Cuatro viñetas (hist_1..hist_4) que avanzan solas, como un cuento que se lee en voz alta:
//  - La narración se escribe DENTRO de las cintas: las que ya vienen pintadas en hist_2 y hist_3,
//    o una cinta que se despliega bajo hist_1 y hist_4. Nunca tapa el centro de los dibujos.
//  - Letra de fantasía (Almendra, OFL, en Resources/Fuentes) con contorno suave.
//  - Las letras aparecen una a una con un brillo de "pluma mágica" que va escribiendo.
//  - Cámara lenta (zoom y paneo suaves), polvo mágico flotando y fundido entre escenas.
//  - Enter, espacio o clic aceleran la historia, pero no se muestra ningún aviso: todo pasa solo.
//  - Con "Movimiento suave" (tecla 8) no hay zoom, paneo, polvo ni brillos: las frases solo aparecen y se desvanecen.
public class IntroHistoria
{
    class Escena
    {
        public string imagen;
        public string[] frases;
        public Rect cinta;       // cinta pintada en la ilustración, en fracciones (x, y desde arriba). Ancho 0 = no tiene.
        public Color tinta;      // color de la letra
        public Color halo;       // contorno de la letra
        public Color polvo;      // color del polvo mágico
        public Vector2 paneo;    // hacia dónde se desliza la cámara
    }

    static readonly Color TintaClara = Arte.Hex("#3A2E7A");   // violeta tinta, sobre cinta crema
    static readonly Color HaloClaro = new Color(1f, 0.98f, 0.92f, 0.95f);
    static readonly Color TintaOscura = Arte.Hex("#F7E3A3");  // dorado suave, sobre cinta azul noche
    static readonly Color HaloOscuro = Arte.Hex("#0E1030");

    static readonly Escena[] Escenas =
    {
        new Escena {
            imagen = "hist_1",
            frases = new[] {
                "Había una vez un cuaderno pintado en acuarela…",
                "Una noche de lluvia, cayó una gota de tinta.",
                "La hoja se partió en dos: el Anverso y el Reverso.",
                "Numa quedó en la luz. Lumo, en la sombra."
            },
            tinta = TintaClara, halo = HaloClaro, polvo = new Color(0.85f, 0.92f, 1f), paneo = new Vector2(-1f, -0.4f)
        },
        new Escena {
            imagen = "hist_2",
            frases = new[] {
                "Numa despertó entre papeles que flotaban.",
                "A lo lejos esperaba una puerta…",
                "…pero Numa no sabe saltar."
            },
            cinta = new Rect(184f / 646f, 276f / 340f, 286f / 646f, 38f / 340f),
            tinta = TintaClara, halo = HaloClaro, polvo = new Color(1f, 0.93f, 0.7f), paneo = new Vector2(1f, -0.4f)
        },
        new Escena {
            imagen = "hist_3",
            frases = new[] {
                "Al otro lado de la hoja, entre raíces, vivía Lumo.",
                "Una estrella brillaba sobre una piedra.",
                "Si Lumo se ancla en ella, algo cambia del otro lado."
            },
            cinta = new Rect(180f / 648f, 271f / 346f, 288f / 648f, 42f / 346f),
            tinta = TintaOscura, halo = HaloOscuro, polvo = new Color(0.6f, 1f, 0.9f), paneo = new Vector2(-0.8f, -0.5f)
        },
        new Escena {
            imagen = "hist_4",
            frases = new[] {
                "No pueden verse ni oírse…",
                "…solo se hablan con siete tarjetas.",
                "Juntos devolverán el color al cuaderno."
            },
            tinta = TintaClara, halo = HaloClaro, polvo = new Color(1f, 0.85f, 0.45f), paneo = new Vector2(0f, -1f)
        }
    };

    // ---- ritmo
    const float LetrasPorSegundo = 24f;
    const float RampaLetras = 4f;          // cuántas letras tarda cada una en aparecer del todo
    const float EsperaEscena = 1.0f;       // tras el fundido, antes de la primera frase
    const float EntreFrases = 0.25f;
    const float SalidaFrase = 0.5f;
    const float FundidoEscena = 1.0f;
    const float DuracionCamara = 14f;
    const float SalidaFinal = 1.2f;
    static float Pausa(string f) { return 1.3f + f.Length * 0.03f; }

    // ---- estado
    int escena, frase, anterior = -1;
    float tEscena, tAnterior, tFrase, tSalida;
    bool iniciado, saliendo;
    public bool Terminada { get; private set; }
    public bool PideSaltar { get; private set; }   // botón "Saltar historia" (o Esc)
    Rect botonSaltar;

    // ---- estilos
    GUIStyle estFrase;
    readonly StringBuilder sb = new StringBuilder(512);
    readonly Dictionary<string, int> tamanos = new Dictionary<string, int>();

    public void Reiniciar()
    {
        iniciado = false;
        saliendo = false;
        Terminada = false;
        PideSaltar = false;
    }

    // ================================================================== lógica
    public void Actualizar(bool acelerar)
    {
        float ahora = Time.time;
        if (!iniciado)
        {
            iniciado = true;
            escena = 0; frase = 0; anterior = -1;
            tEscena = ahora; tAnterior = ahora;
            tFrase = ahora + EsperaEscena;
        }
        if (Terminada) return;
        if (saliendo)
        {
            if (ahora - tSalida >= SalidaFinal) Terminada = true;
            return;
        }

        string f = Escenas[escena].frases[frase];
        float escribir = f.Length / LetrasPorSegundo;
        float pausa = Pausa(f);
        float e = ahora - tFrase;

        // Enter / espacio / clic: adelanta un paso (espera -> escribir -> leída -> siguiente)
        if (acelerar)
        {
            if (e < 0f) tFrase = ahora;
            else if (e < escribir) tFrase = ahora - escribir;
            else if (e < escribir + pausa) tFrase = ahora - escribir - pausa;
            e = ahora - tFrase;
        }

        if (e >= escribir + pausa + SalidaFrase) Siguiente(ahora);
    }

    void Siguiente(float ahora)
    {
        frase++;
        if (frase < Escenas[escena].frases.Length)
        {
            tFrase = ahora + EntreFrases;
            return;
        }
        if (escena + 1 < Escenas.Length)
        {
            anterior = escena;
            tAnterior = tEscena;
            escena++;
            frase = 0;
            tEscena = ahora;
            tFrase = ahora + EsperaEscena;
            return;
        }
        saliendo = true;
        tSalida = ahora;
    }

    // ================================================================== dibujo
    public void Dibujar(Rect todo, float s, bool quieto)
    {
        if (!iniciado) return;
        CrearEstilos();
        float ahora = Time.time;

        // fondo de noche de tinta
        Rellenar(todo, new Color(0.10f, 0.09f, 0.19f, 1f));

        Texture2D cintaTex = Arte.Tex("cinta");
        float m = 14f * s;
        float reservaAbajo = 64f * s;                 // sitio para la cinta que se despliega bajo hist_1 y hist_4
        Rect area = new Rect(m, m, todo.width - 2f * m, todo.height - 2f * m - reservaAbajo);

        float aEsc = Suave(Mathf.Clamp01((ahora - tEscena) / FundidoEscena));
        float alfaSalida = saliendo ? 1f - Mathf.Clamp01((ahora - tSalida) / SalidaFinal) : 1f;

        // escena anterior (debajo) durante el fundido
        if (anterior >= 0 && aEsc < 1f)
        {
            Rect marcoA;
            Rect imgA = DibujarImagen(anterior, area, 1f, tAnterior, quieto, out marcoA);
            if (Escenas[anterior].cinta.width <= 0f) DibujarCintaSuelta(cintaTex, marcoA, 1f - aEsc, 1f, s, quieto, todo);
            DibujarPolvo(anterior, marcoA, 1f - aEsc, s, quieto);
        }

        // escena actual
        Rect marco;
        Rect img = DibujarImagen(escena, area, aEsc * alfaSalida, tEscena, quieto, out marco);
        DibujarPolvo(escena, marco, aEsc * alfaSalida, s, quieto);

        // la cinta donde se escribe
        Escena es = Escenas[escena];
        Rect zona;
        if (es.cinta.width > 0f)
        {
            Rect c = new Rect(img.x + es.cinta.x * img.width, img.y + es.cinta.y * img.height,
                              es.cinta.width * img.width, es.cinta.height * img.height);
            zona = new Rect(c.x + c.width * 0.05f, c.y + c.height * 0.06f, c.width * 0.90f, c.height * 0.88f);
        }
        else
        {
            float despliegue = quieto ? 1f : Suave(Mathf.Clamp01((ahora - tEscena - 0.2f) / 0.7f));
            zona = DibujarCintaSuelta(cintaTex, marco, Mathf.Clamp01((ahora - tEscena) / 0.4f) * alfaSalida, despliegue, s, quieto, todo);
        }

        if (frase < es.frases.Length)
            DibujarFrase(es, es.frases[frase], ahora - tFrase, zona, s, quieto, alfaSalida);

        // botón para saltar la historia, arriba a la derecha (fuera de las cintas): se ilumina al pasar el ratón
        if (!saliendo)
        {
            float bw = 220f * s, bh = 42f * s;
            botonSaltar = new Rect(todo.xMax - bw - 18f * s, todo.y + 16f * s, bw, bh);
            Event ev = Event.current;
            bool encima = botonSaltar.Contains(ev.mousePosition);
            if (ev.type == EventType.MouseDown && ev.button == 0 && encima) { PideSaltar = true; ev.Use(); }
            float aparece = escena == 0 ? Mathf.Clamp01((ahora - tEscena) / 0.8f) : 1f;      // aparece una vez, sin parpadear
            Estilo.Panel(botonSaltar, s, (encima ? 1f : 0.8f) * aparece);
            Estilo.AtajosCentrados(botonSaltar, 26f * s, s, true, new[] { "Esc", "Saltar historia ›" }, encima ? 0 : -1, aparece);
        }

        // puntitos de avance, discretos
        float d = 6f * s;
        for (int i = 0; i < Escenas.Length; i++)
        {
            Color c = i == escena ? new Color(1f, 0.92f, 0.7f, 0.85f) : new Color(1f, 1f, 1f, i < escena ? 0.45f : 0.18f);
            c.a *= alfaSalida;
            GUI.color = c;
            GUI.DrawTexture(new Rect(todo.width - m - (Escenas.Length - i) * (d + 7f * s), todo.height - m - d, d, d), Arte.Circulo.texture);
        }

        // fundido final hacia la sala de espera
        if (saliendo) Rellenar(todo, new Color(0.10f, 0.09f, 0.19f, 1f - alfaSalida));
        GUI.color = Color.white;
    }

    // Ilustración completa, sin deformar, con zoom/paneo lento recortado a su marco. Devuelve el rect con zoom.
    Rect DibujarImagen(int i, Rect area, float alfa, float tInicio, bool quieto, out Rect marco)
    {
        Texture2D t = Arte.Tex(Escenas[i].imagen);
        if (t == null) { marco = area; return area; }
        float k = Mathf.Min(area.width / t.width, area.height / t.height);
        float w = t.width * k, h = t.height * k;
        marco = new Rect(area.x + (area.width - w) * 0.5f, area.y + (area.height - h) * 0.5f, w, h);
        Rect dib = marco;
        if (!quieto)
        {
            float p = Suave(Mathf.Clamp01((Time.time - tInicio) / DuracionCamara));
            float z = 1f + 0.06f * p;
            Vector2 pan = Escenas[i].paneo * (0.018f * p);
            dib = new Rect(marco.center.x - w * z * 0.5f + pan.x * w, marco.center.y - h * z * 0.5f + pan.y * h, w * z, h * z);
        }
        if (alfa <= 0.001f) return dib;
        GUI.BeginGroup(marco);
        GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.DrawTexture(new Rect(dib.x - marco.x, dib.y - marco.y, dib.width, dib.height), t, ScaleMode.StretchToFill, true);
        GUI.EndGroup();
        GUI.color = Color.white;
        return dib;
    }

    // Cinta de papel (cinta.png) que se despliega bajo la ilustración, montada sobre el borde inferior.
    // Devuelve la zona interior donde va el texto.
    Rect DibujarCintaSuelta(Texture2D tex, Rect marco, float alfa, float despliegue, float s, bool quieto, Rect todo)
    {
        float aspecto = tex != null ? (float)tex.height / tex.width : 112f / 394f;
        float rw = Mathf.Min(marco.width * 0.46f, 560f * s);
        float rh = rw * aspecto;
        float y = marco.yMax - rh * 0.38f;
        if (y + rh > todo.height - 4f * s) y = todo.height - 4f * s - rh;
        if (!quieto) y += Mathf.Sin(Time.time * 1.7f) * 2.5f * s;
        Rect r = new Rect(marco.center.x - rw * 0.5f, y, rw, rh);

        if (alfa > 0.001f)
        {
            float w = rw * Mathf.Lerp(0.12f, 1f, despliegue);
            Rect rd = new Rect(marco.center.x - w * 0.5f, y, w, rh);
            // sombra suave
            GUI.color = new Color(0f, 0f, 0f, 0.25f * alfa);
            if (tex != null) GUI.DrawTexture(new Rect(rd.x + 3f * s, rd.y + 5f * s, rd.width, rd.height), tex, ScaleMode.StretchToFill, true);
            GUI.color = new Color(1f, 1f, 1f, alfa * Mathf.Clamp01(despliegue * 2f));
            if (tex != null) GUI.DrawTexture(rd, tex, ScaleMode.StretchToFill, true);
            else Rellenar(rd, new Color(1f, 0.98f, 0.92f, alfa));
            GUI.color = Color.white;
        }
        return new Rect(r.x + rw * 0.13f, r.y + rh * 0.2f, rw * 0.74f, rh * 0.6f);
    }

    // Una frase escrita letra a letra, con brillo de pluma en la letra que aparece.
    void DibujarFrase(Escena es, string f, float e, Rect zona, float s, bool quieto, float alfaGlobal)
    {
        if (e < 0f) return;
        float escribir = f.Length / LetrasPorSegundo;
        float salida = Mathf.Clamp01((e - escribir - Pausa(f)) / SalidaFrase);
        float alfa = (1f - salida) * alfaGlobal;
        if (quieto) alfa *= Mathf.Clamp01(e / 0.4f);
        if (alfa <= 0.001f) return;

        estFrase.fontSize = Tamano(f, zona);
        float r = quieto ? f.Length + RampaLetras : e * LetrasPorSegundo;
        Rect z = zona;
        if (!quieto) z.y -= salida * 8f * s;

        ConHaloRico(z, f, r, es, alfa, Mathf.Max(1f, 1.3f * s));

        // pluma mágica: un destello en la letra que se está escribiendo y chispas que suben de las anteriores
        if (!quieto && r < f.Length + 1f)
        {
            GUIContent plano = new GUIContent(f);
            float lh = estFrase.lineHeight;
            Texture2D brillo = Arte.Tex("destellos");
            int idx = Mathf.Clamp(Mathf.FloorToInt(r), 0, f.Length);
            Vector2 p = estFrase.GetCursorPixelPosition(z, plano, idx);
            float tam = estFrase.fontSize * 1.3f * (0.85f + 0.15f * Mathf.Sin(Time.time * 22f));
            GUI.color = new Color(1f, 1f, 1f, 0.9f * alfa * (1f - Mathf.Clamp01(r - f.Length)));
            if (brillo != null) GUI.DrawTexture(new Rect(p.x - tam * 0.5f, p.y + lh * 0.5f - tam * 0.5f, tam, tam), brillo, ScaleMode.ScaleToFit, true);
            for (int j = 1; j <= 5; j++)
            {
                int k = idx - j * 2;
                if (k < 0) break;
                float edad = (r - k) / LetrasPorSegundo;           // segundos desde que apareció esa letra
                float vida = Mathf.Clamp01(1f - edad / 0.9f);
                if (vida <= 0f) continue;
                Vector2 q = estFrase.GetCursorPixelPosition(z, plano, k);
                float dx = Mathf.Sin(k * 1.7f) * 6f * s;
                float cs = (2.5f + 1.5f * Mathf.Sin(k)) * s;
                GUI.color = new Color(es.polvo.r, es.polvo.g, es.polvo.b, 0.9f * vida * alfa);
                GUI.DrawTexture(new Rect(q.x + dx, q.y + lh * 0.3f - edad * 28f * s, cs, cs), Arte.Circulo.texture);
            }
            GUI.color = Color.white;
        }
    }

    // Polvo mágico flotando sobre la ilustración.
    void DibujarPolvo(int i, Rect marco, float alfa, float s, bool quieto)
    {
        if (quieto || alfa <= 0.01f) return;
        float t = Time.time;
        Color c = Escenas[i].polvo;
        for (int n = 0; n < 26; n++)
        {
            float hx = Hash(n * 12.9898f + i), hy = Hash(n * 78.233f + i * 3f), hv = Hash(n * 3.17f);
            float x = Mathf.Repeat(hx + Mathf.Sin(t * 0.35f + n) * 0.015f, 1f);
            float y = Mathf.Repeat(hy - t * (0.012f + 0.025f * hv), 1f);
            float brillo = 0.5f + 0.5f * Mathf.Sin(t * (1.4f + hx * 2.2f) + n * 1.7f);
            float tam = (2f + 3.5f * Hash(n * 5.71f)) * s;
            GUI.color = new Color(c.r, c.g, c.b, 0.55f * brillo * alfa);
            GUI.DrawTexture(new Rect(marco.x + x * marco.width, marco.y + y * marco.height, tam, tam), Arte.Circulo.texture);
        }
        GUI.color = Color.white;
    }

    // ================================================================== texto
    // Texto con contorno: 8 copias del halo alrededor y la letra encima. Cada letra con su propia opacidad.
    void ConHaloRico(Rect z, string f, float r, Escena es, float alfa, float g)
    {
        string halo = Rico(f, r, es.halo, alfa * 0.8f);
        for (int k = 0; k < 8; k++)
        {
            float ang = k * Mathf.PI * 0.25f;
            GUI.Label(new Rect(z.x + Mathf.Cos(ang) * g, z.y + Mathf.Sin(ang) * g, z.width, z.height), halo, estFrase);
        }
        GUI.Label(z, Rico(f, r, es.tinta, alfa), estFrase);
    }

    // Cadena con etiquetas <color> por tramos: las letras aún no escritas van transparentes,
    // así las líneas no saltan mientras se escribe.
    string Rico(string f, float r, Color c, float alfa)
    {
        sb.Length = 0;
        string rgb = ColorUtility.ToHtmlStringRGB(c);
        int previo = -1;
        for (int i = 0; i < f.Length; i++)
        {
            float a = Mathf.Clamp01((r - i) / RampaLetras) * alfa * c.a;
            int q = Mathf.RoundToInt(a * 15f);
            if (q != previo)
            {
                if (previo >= 0) sb.Append("</color>");
                sb.Append("<color=#").Append(rgb).Append((q * 17).ToString("X2")).Append('>');
                previo = q;
            }
            sb.Append(f[i]);
        }
        if (previo >= 0) sb.Append("</color>");
        return sb.ToString();
    }

    // El tamaño de letra más grande con el que la frase cabe en la cinta (en una o dos líneas).
    int Tamano(string f, Rect zona)
    {
        string clave = f + "|" + Mathf.RoundToInt(zona.width) + "x" + Mathf.RoundToInt(zona.height);
        int t;
        if (tamanos.TryGetValue(clave, out t)) return t;
        GUIContent c = new GUIContent(f);
        t = Mathf.Max(10, Mathf.RoundToInt(zona.height * 0.62f));
        for (; t > 10; t--)
        {
            estFrase.fontSize = t;
            if (estFrase.CalcHeight(c, zona.width) <= zona.height * 1.04f) break;
        }
        if (tamanos.Count > 200) tamanos.Clear();
        tamanos[clave] = t;
        return t;
    }

    void CrearEstilos()
    {
        if (estFrase != null) return;
        estFrase = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true, clipping = TextClipping.Overflow };
        estFrase.normal.textColor = Color.white;
        estFrase.padding = new RectOffset(0, 0, 0, 0);
        Estilo.Aplicar(estFrase, false);
    }

    // ================================================================== utilidades
    static void Rellenar(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Arte.Cuadrado.texture);
        GUI.color = Color.white;
    }

    static float Suave(float x) { return x * x * (3f - 2f * x); }
    static float Hash(float x) { float v = Mathf.Sin(x) * 43758.5453f; return v - Mathf.Floor(v); }
}
