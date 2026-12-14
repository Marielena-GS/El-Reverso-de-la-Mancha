using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Intro animada de "El Reverso de la Mancha".
// Cuatro viñetas (hist_1..hist_4) que avanzan solas, como un cuento que se lee en voz alta:
//  - La narración se escribe DENTRO de las cintas: las que ya vienen pintadas en hist_2 y hist_3,
//    o una cinta que se despliega bajo hist_1 y hist_4. Nunca tapa el centro de los dibujos.
//  - Letra de fantasía (Almendra, OFL, en Resources/Fuentes) con contorno suave.
//  - Las letras aparecen una a una con un brillo de "pluma mágica" que va escribiendo.
//  - Ilustraciones quietas, polvo mágico flotando y fundido entre escenas.
//  - Enter, espacio o clic aceleran la historia, pero no se muestra ningún aviso: todo pasa solo.
//  - Cada escena tiene su magia: lluvia que cae (1), humo y hojas que vuelan desde la puerta (2), la estrella que
//    late y suelta destellos (3) y la luz del cristal (4), que al final estalla y se vuelve humo.
//  - Con "Movimiento suave" (tecla 8) no hay polvo ni brillos: las frases solo aparecen y se desvanecen.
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
    const float SalidaFinal = 2.6f;       // destello de luz y nubes de humo que cubren todo (la sala aparece entre ellas)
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
        float kSalida = saliendo ? Mathf.Clamp01((ahora - tSalida) / SalidaFinal) : 0f;
        float alfaSalida = saliendo ? 1f - Mathf.Clamp01((kSalida - 0.15f) / 0.3f) : 1f;     // solo afecta al texto y la cinta

        // escena anterior (debajo) durante el fundido
        if (anterior >= 0 && aEsc < 1f)
        {
            Rect marcoA;
            Rect imgA = DibujarImagen(anterior, area, 1f, tAnterior, quieto, out marcoA);
            if (Escenas[anterior].cinta.width <= 0f) DibujarCintaSuelta(cintaTex, marcoA, 1f - aEsc, 1f, s, quieto, todo);
            DibujarPolvo(anterior, marcoA, 1f - aEsc, s, quieto);
            DibujarMagia(anterior, marcoA, 1f - aEsc, s, quieto, ahora - tAnterior);
        }

        // escena actual
        Rect marco;
        Rect img = DibujarImagen(escena, area, aEsc, tEscena, quieto, out marco);
        DibujarPolvo(escena, marco, aEsc, s, quieto);
        DibujarMagia(escena, marco, aEsc, s, quieto, ahora - tEscena);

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
            float bw = 62f * s, bh = 42f * s;
            botonSaltar = new Rect(todo.xMax - bw - 18f * s, todo.y + 16f * s, bw, bh);
            Event ev = Event.current;
            bool encima = botonSaltar.Contains(ev.mousePosition);
            if (ev.type == EventType.MouseDown && ev.button == 0 && encima) { PideSaltar = true; ev.Use(); }
            float aparece = escena == 0 ? Mathf.Clamp01((ahora - tEscena) / 0.8f) : 1f;      // aparece una vez, sin parpadear
            // solo la tecla Esc, en un cuadrito translúcido (igual que en la sala)
            Estilo.Redondeado(botonSaltar, new Color(0f, 0f, 0f, (encima ? 0.65f : 0.5f) * aparece), 10f * s);
            Estilo.Redondeado(botonSaltar, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, (encima ? 0.7f : 0.35f) * aparece), 10f * s, Mathf.Max(1f, s));
            float kw = Estilo.AnchoTecla("Esc", 28f * s);
            Estilo.Tecla(new Rect(botonSaltar.center.x - kw / 2f, botonSaltar.center.y - 14f * s, kw, 28f * s), "Esc", s, encima, aparece);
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

        // final: la luz del cristal estalla y llegan nubes de humo que lo cubren todo
        if (saliendo)
        {
            float flash = Mathf.Sin(Mathf.Clamp01(kSalida / 0.5f) * Mathf.PI);
            Vector2 cristal = new Vector2(marco.x + marco.width * 0.53f, marco.y + marco.height * 0.25f);
            float dl = Mathf.Max(todo.width, todo.height) * (0.6f + 1.8f * kSalida);
            GUI.color = new Color(1f, 0.92f, 0.65f, flash);
            GUI.DrawTexture(new Rect(cristal.x - dl / 2f, cristal.y - dl / 2f, dl, dl), TexSuave);
            Rellenar(todo, new Color(1f, 0.97f, 0.88f, 0.55f * flash));
            Humo(todo, s, Suave01((kSalida - 0.25f) / 0.6f), quieto);
        }
        GUI.color = Color.white;
    }

    // Ilustración completa, sin deformar y QUIETA. (Antes tenía zoom y paneo lentos, pero en el .exe a pantalla
    // completa avanzaban de píxel en píxel y la imagen parecía temblar.) Se alinea a píxeles enteros.
    Rect DibujarImagen(int i, Rect area, float alfa, float tInicio, bool quieto, out Rect marco)
    {
        Texture2D t = Arte.Tex(Escenas[i].imagen);
        if (t == null) { marco = area; return area; }
        float k = Mathf.Min(area.width / t.width, area.height / t.height);
        float w = t.width * k, h = t.height * k;
        marco = new Rect(Mathf.Round(area.x + (area.width - w) * 0.5f), Mathf.Round(area.y + (area.height - h) * 0.5f), Mathf.Round(w), Mathf.Round(h));
        Rect dib = marco;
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

    // ================================================================== magia de cada escena
    // Margen de cada ilustración (fracción izq, arriba, der, abajo): la magia y el polvo se quedan dentro
    // del dibujo y no pisan el marco pintado ni el borde del papel.
    static readonly Vector4[] Margen = {
        new Vector4(0.03f, 0.04f, 0.03f, 0.04f),     // hist_1: papel sin marco
        new Vector4(0.095f, 0.14f, 0.095f, 0.13f),   // hist_2: marco de volutas
        new Vector4(0.065f, 0.09f, 0.065f, 0.14f),   // hist_3: marco de puntitos
        new Vector4(0.035f, 0.05f, 0.035f, 0.05f) }; // hist_4: línea fina

    // Abre un recorte con el interior del dibujo; devuelve el rectángulo de la ilustración en coordenadas del recorte.
    static Rect Recortar(int i, Rect m)
    {
        Vector4 g = Margen[Mathf.Clamp(i, 0, Margen.Length - 1)];
        Rect dentro = new Rect(m.x + m.width * g.x, m.y + m.height * g.y, m.width * (1f - g.x - g.z), m.height * (1f - g.y - g.w));
        GUI.BeginGroup(dentro);
        return new Rect(m.x - dentro.x, m.y - dentro.y, m.width, m.height);
    }

    void DibujarMagia(int i, Rect marco, float alfa, float s, bool quieto, float t)
    {
        if (alfa <= 0.01f) return;
        Rect m = Recortar(i, marco);
        DibujarMagiaDentro(i, m, alfa, s, quieto, t);
        GUI.EndGroup();
    }

    void DibujarMagiaDentro(int i, Rect m, float alfa, float s, bool quieto, float t)
    {
        if (i == 0) Lluvia(m, alfa, s, quieto);
        else if (i == 1) HumoDePuerta(m, alfa, s, quieto);
        else if (i == 2) Estrella(m, alfa, s, quieto, t);
        else if (i == 3) LuzCristal(m, alfa, s, quieto, t);
        GUI.color = Color.white;
    }

    // Lluvia: dos capas (lejos, finas y lentas; cerca, largas y rápidas), un poco inclinadas, y salpicaduras
    // que se abren sobre el cuaderno. Se recorta a la ilustración.
    void Lluvia(Rect m, float alfa, float s, bool quieto)
    {
        float t = Time.time * (quieto ? 0.35f : 1f);
        GUI.BeginGroup(m);
        Matrix4x4 antes = GUI.matrix;
        GUIUtility.RotateAroundPivot(12f, new Vector2(m.width * 0.5f, m.height * 0.5f));
        for (int capa = 0; capa < 2; capa++)
        {
            int n = capa == 0 ? 130 : 80;
            float vel = capa == 0 ? 0.9f : 1.6f;                       // alturas de imagen por segundo
            float largo = (capa == 0 ? 18f : 38f) * s, ancho = (capa == 0 ? 1.4f : 2.2f) * s;
            float a = (capa == 0 ? 0.45f : 0.75f) * alfa;
            for (int k = 0; k < n; k++)
            {
                float hx = Hash(k * 12.17f + capa * 91f), hy = Hash(k * 3.71f + capa * 17f), hv = Hash(k * 5.3f + capa);
                float x = -m.width * 0.15f + hx * m.width * 1.3f;
                float y = (Mathf.Repeat(hy + t * vel * (0.8f + 0.4f * hv), 1.15f) - 0.1f) * m.height;
                GUI.color = new Color(0.86f, 0.92f, 1f, a * (0.6f + 0.4f * hv));
                GUI.DrawTexture(new Rect(x, y, ancho, largo * (0.8f + 0.4f * hv)), Texture2D.whiteTexture);
            }
        }
        GUI.matrix = antes;
        // salpicaduras: anillos que se abren y desaparecen sobre las páginas y la mesa
        for (int k = 0; k < 24; k++)
        {
            float ciclo = 0.7f + Hash(k * 2.3f) * 0.6f;
            float f = Mathf.Repeat(t / ciclo + Hash(k * 9.1f), 1f);
            int vuelta = Mathf.FloorToInt(t / ciclo + Hash(k * 9.1f));
            float x = Hash(k * 4.1f + vuelta * 1.7f) * m.width;
            float y = (0.62f + 0.3f * Hash(k * 6.7f + vuelta * 2.9f)) * m.height;
            float w = (4f + 16f * f) * s;
            GUI.color = new Color(0.92f, 0.96f, 1f, 0.75f * (1f - f) * alfa);
            GUI.DrawTexture(new Rect(x - w / 2f, y - w * 0.15f, w, w * 0.3f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, GUI.color, Mathf.Max(1f, s), w * 0.15f);
        }
        GUI.EndGroup();
    }

    // Viento: ráfagas que soplan de la puerta hacia la izquierda. Las hojas de papel se arrastran con la ráfaga,
    // aletean (se ven de canto y de frente al girar) y caen un poco cuando el viento afloja. Hilos de humo
    // alargados marcan por dónde pasa el aire.
    static float Rafaga(float t) { return 0.55f + 0.45f * Mathf.Sin(t * 0.9f) * Mathf.Sin(t * 0.37f + 1f); }   // 0,1..1

    void HumoDePuerta(Rect m, float alfa, float s, bool quieto)
    {
        float t = Time.time * (quieto ? 0.3f : 1f);
        Vector2 puerta = new Vector2(0.765f, 0.5f);
        GUI.BeginGroup(m);
        // humo de viento: estelas largas y finas que corren hacia la izquierda y se deshacen
        for (int k = 0; k < 18; k++)
        {
            float vida = 2.4f + Hash(k * 1.9f) * 1.4f;
            float f = Mathf.Repeat(t / vida + Hash(k * 7.3f), 1f);
            float y0 = puerta.y - 0.25f + 0.5f * Hash(k * 3.1f);
            float x = (puerta.x - f * 0.85f) * m.width;
            float y = (y0 + Mathf.Sin(f * 4f + k) * 0.03f) * m.height;
            float largo = (120f + 160f * f) * s * (0.6f + 0.6f * Rafaga(t)), grueso = (14f + 26f * f) * s;
            GUI.color = new Color(1f, 0.98f, 0.95f, 0.35f * Mathf.Sin(f * Mathf.PI) * alfa);
            GUI.DrawTexture(new Rect(x - largo / 2f, y - grueso / 2f, largo, grueso), TexSuave);
        }
        // bocanadas que salen de la puerta empujadas por el viento
        for (int k = 0; k < 10; k++)
        {
            float vida = 2.6f + Hash(k * 2.3f);
            float f = Mathf.Repeat(t / vida + Hash(k * 5.1f), 1f);
            Vector2 p = puerta + new Vector2(-0.25f * f * (0.5f + Rafaga(t)), -0.08f * f + (Hash(k) - 0.5f) * 0.15f);
            float tam = (40f + 110f * f) * s;
            GUI.color = new Color(1f, 0.98f, 0.94f, 0.38f * Mathf.Sin(f * Mathf.PI) * alfa);
            GUI.DrawTexture(new Rect(p.x * m.width - tam / 2f, p.y * m.height - tam * 0.35f, tam, tam * 0.7f), TexSuave);
        }
        // hojas de papel llevadas por el viento
        for (int k = 0; k < 14; k++)
        {
            float vida = 3.5f + Hash(k * 2.7f) * 2.5f;
            float f = Mathf.Repeat(t / vida + Hash(k * 5.9f), 1f);
            float r = Rafaga(t - f * 0.8f);
            float x = (puerta.x + 0.02f - f * (0.75f + 0.25f * Hash(k * 8.3f))) * m.width;
            // sube con la ráfaga, cae cuando afloja; remolinos pequeños
            float y = (puerta.y - 0.2f + 0.4f * Hash(k * 1.1f) + 0.18f * f * (1f - r) - 0.12f * f * r) * m.height;
            y += Mathf.Sin(t * 4f + k * 1.7f) * 10f * s * (0.5f + r);
            x += Mathf.Cos(t * 3f + k) * 6f * s;
            float w = (16f + 12f * Hash(k * 4.4f)) * s, h = w * 0.72f;
            float aleteo = Mathf.Cos(t * (5f + 3f * Hash(k)) + k);           // de frente (1) a de canto (0)
            Matrix4x4 antes = GUI.matrix;
            GUIUtility.RotateAroundPivot(-20f + Mathf.Sin(t * 2.5f + k) * 35f + f * 260f * (0.5f + r), new Vector2(x, y));
            float ww = w * (0.25f + 0.75f * Mathf.Abs(aleteo));
            float a = Mathf.Clamp01(f * 6f) * Mathf.Clamp01((1f - f) * 4f) * alfa;
            GUI.color = new Color(0.45f, 0.42f, 0.4f, 0.25f * a);
            GUI.DrawTexture(new Rect(x - ww / 2f + 2f * s, y - h / 2f + 2f * s, ww, h), Texture2D.whiteTexture);
            float luz = aleteo > 0f ? 1f : 0.85f;                            // el dorso de la hoja, un poco más oscuro
            GUI.color = new Color(luz, luz * 0.98f, luz * 0.92f, 0.95f * a);
            GUI.DrawTexture(new Rect(x - ww / 2f, y - h / 2f, ww, h), Texture2D.whiteTexture);
            GUI.color = new Color(0.6f, 0.65f, 0.8f, 0.45f * a);
            for (int l = 0; l < 2; l++)
                GUI.DrawTexture(new Rect(x - ww * 0.32f, y - h * 0.2f + l * h * 0.3f, ww * 0.64f, Mathf.Max(1f, s)), Texture2D.whiteTexture);
            GUI.matrix = antes;
        }
        GUI.EndGroup();
    }

    // La estrella sobre la piedra: late, gira un destello grande, suelta chispas que suben y cada poco
    // da un fogonazo con un anillo de luz que se abre. Luciérnagas que pasean por la escena.
    void Estrella(Rect m, float alfa, float s, bool quieto, float tEsc)
    {
        float t = Time.time * (quieto ? 0.3f : 1f);
        Vector2 c = new Vector2(m.x + m.width * 0.625f, m.y + m.height * 0.575f);
        float late = 0.5f + 0.5f * Mathf.Sin(t * 2.4f);
        float crece = Mathf.Clamp01(tEsc / 3f);                     // al entrar en la escena se enciende poco a poco
        float g = (90f + 40f * late) * s * (0.6f + 0.4f * crece);
        GUI.color = new Color(0.6f, 1f, 0.95f, (0.35f + 0.25f * late) * alfa);
        GUI.DrawTexture(new Rect(c.x - g, c.y - g, g * 2f, g * 2f), TexSuave);
        // rayos que giran
        Texture2D rayos = Arte.Tex("lumo_destellos") ?? Arte.Tex("destellos");
        if (rayos != null)
        {
            Matrix4x4 antes = GUI.matrix;
            GUIUtility.RotateAroundPivot(t * 25f, c);
            float r = (70f + 20f * late) * s;
            GUI.color = new Color(1f, 1f, 1f, (0.5f + 0.4f * late) * alfa);
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), rayos, ScaleMode.ScaleToFit, true);
            GUI.matrix = antes;
        }
        // fogonazo cada 3 s: un anillo de luz que se abre
        float f = Mathf.Repeat(t / 3f, 1f);
        if (f < 0.5f)
        {
            float k = f / 0.5f;
            float rr = (20f + 120f * k) * s;
            Color cr = new Color(0.75f, 1f, 0.95f, 0.3f * (1f - k) * alfa);
            GUI.DrawTexture(new Rect(c.x - rr, c.y - rr, rr * 2f, rr * 2f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, cr, 2f * s, rr);
            GUI.color = new Color(1f, 1f, 1f, 0.5f * (1f - k) * alfa);
            float fg = 60f * s * (1f + k);
            GUI.DrawTexture(new Rect(c.x - fg, c.y - fg, fg * 2f, fg * 2f), TexSuave);
        }
        // chispas que salen de la estrella y suben
        for (int k = 0; k < 26; k++)
        {
            float vida = 1.6f + Hash(k * 3.3f) * 1.2f;
            float q = Mathf.Repeat(t / vida + Hash(k * 6.1f), 1f);
            float ang = Hash(k * 2.2f) * Mathf.PI * 2f;
            Vector2 p = c + new Vector2(Mathf.Cos(ang) * 60f * q + Mathf.Sin(t * 2f + k) * 8f, -Mathf.Abs(Mathf.Sin(ang)) * 30f * q - 110f * q * q) * s;
            float tam = (3f + 4f * (1f - q)) * s;
            GUI.color = new Color(0.8f, 1f, 0.95f, (1f - q) * alfa);
            GUI.DrawTexture(new Rect(p.x - tam * 2f, p.y - tam * 2f, tam * 4f, tam * 4f), TexSuave);
            GUI.color = new Color(1f, 1f, 1f, (1f - q) * alfa);
            GUI.DrawTexture(new Rect(p.x - tam / 2f, p.y - tam / 2f, tam, tam), Arte.Circulo.texture);
        }
        // luciérnagas que pasean
        for (int k = 0; k < 9; k++)
        {
            float x = m.x + m.width * (0.1f + 0.8f * Hash(k * 4.7f) + 0.06f * Mathf.Sin(t * 0.5f + k * 2f));
            float y = m.y + m.height * (0.2f + 0.55f * Hash(k * 8.9f) + 0.05f * Mathf.Cos(t * 0.7f + k));
            float br = 0.5f + 0.5f * Mathf.Sin(t * 3f + k * 1.3f);
            float tam = 22f * s;
            GUI.color = new Color(0.55f, 1f, 0.85f, 0.5f * br * alfa);
            GUI.DrawTexture(new Rect(x - tam / 2f, y - tam / 2f, tam, tam), TexSuave);
            GUI.color = new Color(0.9f, 1f, 0.95f, br * alfa);
            GUI.DrawTexture(new Rect(x - 2f * s, y - 2f * s, 4f * s, 4f * s), Arte.Circulo.texture);
        }
    }

    // El cristal que devuelve el color: rayos de luz que giran despacio, un halo que late y destellos alrededor.
    void LuzCristal(Rect m, float alfa, float s, bool quieto, float tEsc)
    {
        float t = Time.time * (quieto ? 0.3f : 1f);
        Vector2 c = new Vector2(m.x + m.width * 0.53f, m.y + m.height * 0.25f);
        float sube = Mathf.Clamp01(tEsc / 4f);                         // la luz crece mientras se cuenta la escena
        float late = 0.5f + 0.5f * Mathf.Sin(t * 2f);
        GUI.BeginGroup(m);
        Vector2 cl = c - new Vector2(m.x, m.y);
        Matrix4x4 antes = GUI.matrix;
        for (int k = 0; k < 10; k++)
        {
            GUI.matrix = antes;
            GUIUtility.RotateAroundPivot(t * 6f + k * 36f, cl);
            float largo = m.height * (0.7f + 0.3f * Mathf.Sin(t * 1.3f + k)) * (0.5f + 0.5f * sube);
            float ancho = (18f + 14f * Hash(k * 3f)) * s;
            GUI.color = new Color(1f, 0.9f, 0.55f, (0.12f + 0.08f * late) * alfa);
            GUI.DrawTexture(new Rect(cl.x - ancho / 2f, cl.y, ancho, largo), TexSuave);
        }
        GUI.matrix = antes;
        GUI.EndGroup();
        float g = (150f + 70f * late) * s * (0.8f + 0.6f * sube);
        GUI.color = new Color(1f, 0.88f, 0.5f, (0.55f + 0.3f * late) * alfa);
        GUI.DrawTexture(new Rect(c.x - g, c.y - g, g * 2f, g * 2f), TexSuave);
        GUI.color = new Color(1f, 0.98f, 0.9f, (0.6f + 0.35f * late) * alfa);
        float nucleo = (45f + 25f * late) * s;
        GUI.DrawTexture(new Rect(c.x - nucleo, c.y - nucleo, nucleo * 2f, nucleo * 2f), TexSuave);
        // destello en cruz: cuatro puntas largas que laten, y cada 2,5 s un fogonazo que crece
        float pulso = Mathf.Repeat(t / 2.5f, 1f);
        float fog = pulso < 0.35f ? Mathf.Sin(pulso / 0.35f * Mathf.PI) : 0f;
        Matrix4x4 m0 = GUI.matrix;
        for (int k = 0; k < 2; k++)
        {
            GUI.matrix = m0;
            GUIUtility.RotateAroundPivot(k * 90f + t * 4f, c);
            float largo = (260f + 120f * late + 260f * fog) * s, grosor = (10f + 6f * fog) * s;
            GUI.color = new Color(1f, 0.97f, 0.85f, (0.55f + 0.4f * fog) * alfa);
            GUI.DrawTexture(new Rect(c.x - largo / 2f, c.y - grosor / 2f, largo, grosor), TexSuave);
        }
        GUI.matrix = m0;
        if (fog > 0f)
        {
            float fg = (120f + 200f * fog) * s;
            GUI.color = new Color(1f, 0.95f, 0.8f, 0.5f * fog * alfa);
            GUI.DrawTexture(new Rect(c.x - fg, c.y - fg, fg * 2f, fg * 2f), TexSuave);
        }
        Texture2D chispa = Arte.Tex("destellos");
        if (chispa != null)
            for (int k = 0; k < 8; k++)
            {
                float ang = t * 0.8f + k * Mathf.PI / 4f;
                float rad = (70f + 18f * Mathf.Sin(t * 2f + k)) * s;
                Vector2 p = c + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad * 0.7f);
                float tam = (16f + 8f * Mathf.Sin(t * 4f + k)) * s;
                GUI.color = new Color(1f, 1f, 1f, 0.85f * alfa);
                GUI.DrawTexture(new Rect(p.x - tam / 2f, p.y - tam / 2f, tam, tam), chispa, ScaleMode.ScaleToFit, true);
            }
    }

    // Nubes de humo mágico. cubre = 0: no hay; 1: tapan toda la pantalla. Al subir llegan desde fuera hacia
    // el centro; al bajar se apartan hacia los bordes y dejan ver lo que hay detrás (la sala de espera).
    public static void Humo(Rect todo, float s, float cubre, bool quieto)
    {
        if (cubre <= 0.001f) return;
        float T = Time.unscaledTime * (quieto ? 0.2f : 1f);
        Rellenar(todo, new Color(0.9f, 0.88f, 0.96f, cubre * cubre));
        float lado = Mathf.Max(todo.width, todo.height);
        // humito que sube detrás de las nubes, como vapor que se escapa
        for (int i = 0; i < 40; i++)
        {
            float vida = 2.2f + Hash(i * 2.9f) * 1.6f;
            float f = Mathf.Repeat(T / vida + Hash(i * 4.3f), 1f);
            float x = todo.x + Hash(i * 6.1f) * todo.width + Mathf.Sin(f * 6f + i) * 30f * s;
            float y = todo.yMax - f * todo.height * 1.1f;
            float tam = (60f + 140f * f) * s;
            GUI.color = new Color(0.97f, 0.95f, 1f, 0.35f * Mathf.Sin(f * Mathf.PI) * Mathf.Clamp01(cubre * 2f));
            GUI.DrawTexture(new Rect(x - tam / 2f, y - tam / 2f, tam, tam), TexSuave);
        }
        for (int i = 0; i < 30; i++)
        {
            float hx = Hash(i * 1.31f + 0.5f), hy = Hash(i * 7.7f + 2f);
            Vector2 c = new Vector2(todo.x + (hx * 1.2f - 0.1f) * todo.width, todo.y + (hy * 1.2f - 0.1f) * todo.height);
            Vector2 dir = c - todo.center;
            if (dir.sqrMagnitude < 1f) dir = Vector2.up;
            c += dir.normalized * (1f - cubre) * lado * 0.6f;
            c += new Vector2(Mathf.Sin(T * 0.6f + i) * 12f, Mathf.Cos(T * 0.5f + i * 1.3f) * 8f) * s;
            float tam = lado * (0.28f + 0.22f * Hash(i * 3.3f)) * (0.7f + 0.5f * cubre);
            Color col = i % 3 == 0 ? new Color(0.85f, 0.82f, 0.97f) : i % 3 == 1 ? new Color(1f, 0.98f, 0.95f) : new Color(0.93f, 0.88f, 0.98f);
            GUI.color = new Color(col.r, col.g, col.b, 0.95f * Mathf.Clamp01(cubre * 1.5f));
            GUI.DrawTexture(new Rect(c.x - tam / 2f, c.y - tam / 2f, tam, tam), TexSuave);
            Texture2D n = Arte.Tex("nube_" + (1 + i % 4));
            if (n != null)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.9f * Mathf.Clamp01(cubre * 1.5f));
                float nw = tam * 0.9f;
                GUI.DrawTexture(new Rect(c.x - nw / 2f, c.y - nw * 0.3f, nw, nw * 0.6f), n, ScaleMode.ScaleToFit, true);
            }
        }
        GUI.color = Color.white;
    }

    // Círculo de luz con borde muy suave (para resplandores y humo).
    static Texture2D texSuave;
    static Texture2D TexSuave
    {
        get
        {
            if (texSuave != null) return texSuave;
            const int n = 64;
            texSuave = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    texSuave.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
            texSuave.Apply();
            return texSuave;
        }
    }

    static float Suave01(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    // Polvo mágico flotando sobre la ilustración.
    void DibujarPolvo(int i, Rect marcoImg, float alfa, float s, bool quieto)
    {
        if (quieto || alfa <= 0.01f) return;
        Rect marco = Recortar(i, marcoImg);
        DibujarPolvoDentro(i, marco, alfa, s);
        GUI.EndGroup();
    }

    void DibujarPolvoDentro(int i, Rect marco, float alfa, float s)
    {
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
