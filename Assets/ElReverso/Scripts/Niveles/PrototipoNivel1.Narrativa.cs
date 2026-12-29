using UnityEngine;
using ElReverso.Core;

// Narrativa del Nivel 3: entre el Nivel 2 y el Nivel 3. Cuenta la historia de la parte difícil y, de paso, enseña cómo
// funciona: cada página tiene su magia (tinta que se evapora, un torbellino de hojas, el eco de tres colores, el Ojo
// Cósmico cuyo haz rebota en el espejo y se parte en el prisma, el Guardián que despierta y el portal que se los traga).
// La ilustración ya los muestra a los dos. Enter avanza, Esc la salta; cada página pasa sola a los 8 s.
public partial class PrototipoNivel1
{
    int narrPag;
    float tNarrPag;
    const float PaginaNarrativa = 8f;

    static readonly string[] TextoNarrativa3 =
    {
        "Las manchas del camino se secaron y subieron al cielo como humo de tinta.\nPero el cuaderno siguió abriéndose, página tras página.",
        "Entonces llegó un viento sin dirección. Hizo un torbellino con las hojas\ny Numa y Lumo siguieron caminando, cada uno por su lado del papel.",
        "Al fondo de la galería, el eco del color repite tres colores…\ny la tercera vez los dice al revés. Hay que escucharlo bien.",
        "En lo alto vive el Ojo Cósmico: mira siete segundos y descansa tres.\nSu luz rebota en los espejos de Numa ([C]) y se parte en el prisma de Lumo ([Enter]).",
        "Cuando las tres runas brillan a la vez, el Guardián de Origami despierta…\npero solo si los dos dicen lo mismo, al mismo tiempo.",
        "—Si nos separamos, no pasa nada —pensó Numa.\n—Si nos perdemos, nos buscamos —pensó Lumo.\nY el portal se abrió.",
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
        bool auto = Time.time - tNarrPag > PaginaNarrativa;
        if (Time.time - tNarrPag > 0.6f && (Entrada.Avanzar() || auto))
        {
            narrPag++;
            tNarrPag = Time.time;
            if (narrPag >= TextoNarrativa3.Length) IniciarNivelExtra(3);
        }
    }

    // Cada página mira una parte de la ilustración (centro normalizado y acercamiento): la cámara se acerca despacio.
    static readonly Vector3[] FocoNarrativa =
    {
        new Vector3(0.50f, 0.50f, 1.00f),   // la cueva de origami
        new Vector3(0.20f, 0.58f, 1.35f),   // el remolino de la izquierda
        new Vector3(0.12f, 0.40f, 1.40f),   // las runas de la pared
        new Vector3(0.50f, 0.22f, 1.45f),   // el Ojo Cósmico
        new Vector3(0.46f, 0.38f, 1.35f),   // el Guardián
        new Vector3(0.50f, 0.50f, 1.05f),   // el portal
    };

    Rect vistaNarr;                          // dónde queda la ilustración en pantalla (con el acercamiento)
    Vector2 PuntoNarr(float nx, float ny) { return new Vector2(vistaNarr.x + vistaNarr.width * nx, vistaNarr.y + vistaNarr.height * ny); }

    void GUINarrativa(Rect todo, float s)
    {
        float W = todo.width, H = todo.height, T = Time.time, u = T - tNarrPag;
        float mov = reducirMov ? 0.2f : 1f;
        int pag = Mathf.Clamp(narrPag, 0, TextoNarrativa3.Length - 1);

        GUI.color = new Color(0.05f, 0.04f, 0.1f, 1f);
        GUI.DrawTexture(todo, Texture2D.whiteTexture);

        // la ilustración, con un acercamiento lento hacia lo que cuenta la página
        Texture2D fondo = Arte.Tex("esc_narrativa");
        float aspecto = fondo != null ? (float)fondo.width / fondo.height : 16f / 9f;
        // la ilustración cubre toda la pantalla (se recorta lo que sobra)
        Rect base0 = W / H < aspecto ? new Rect((W - H * aspecto) / 2f, 0f, H * aspecto, H) : new Rect(0f, (H - W / aspecto) / 2f, W, W / aspecto);
        Vector3 f = FocoNarrativa[pag];
        float k = Estilo.Suave(Mathf.Clamp01(u / PaginaNarrativa)) * mov;
        float zoom = Mathf.Lerp(1.02f, f.z, k);
        Vector2 foco = new Vector2(base0.x + base0.width * f.x, base0.y + base0.height * f.y);
        Vector2 desde = Vector2.Lerp(new Vector2(W / 2f, H / 2f), new Vector2(W / 2f, H * 0.46f), k);     // lo que se mira queda encima del pergamino
        vistaNarr = new Rect(desde.x - (foco.x - base0.x) * zoom, desde.y - (foco.y - base0.y) * zoom, base0.width * zoom, base0.height * zoom);
        // que nunca quede un borde vacío
        vistaNarr.x = Mathf.Clamp(vistaNarr.x, W - vistaNarr.width, 0f);
        vistaNarr.y = Mathf.Clamp(vistaNarr.y, Mathf.Min(0f, H - vistaNarr.height), Mathf.Max(0f, H - vistaNarr.height));
        if (fondo != null)
        {
            GUI.color = new Color(1f, 1f, 1f, Estilo.Suave((T - tFase) / 1.2f));
            GUI.DrawTexture(vistaNarr, fondo, ScaleMode.StretchToFill, true);
        }
        GUI.color = new Color(0f, 0f, 0.05f, 0.18f);
        GUI.DrawTexture(todo, Texture2D.whiteTexture);

        // la magia de cada página, sobre las partes del dibujo
        float ap = Estilo.Suave(u / 1.2f);
        switch (pag)
        {
            case 0: TintaQueSube(todo, s, T, mov); Grullas(todo, s, T, mov, ap); break;
            case 1: Torbellino(PuntoNarr(0.14f, 0.62f), vistaNarr.width * 0.12f, s, T, mov, ap); Grullas(todo, s, T, mov, ap); break;
            case 2: EcoDelColor(s, u, ap); break;
            case 3: OjoQueMira(s, u, T, ap); break;
            case 4: OjoQueMira(s, u + 6f, T, ap); GuardianDespierta(s, u, T, mov); break;
            default: Portal(new Vector2(W * 0.5f, H * 0.45f), Mathf.Lerp(0.15f, 1.3f, Estilo.Suave(u / PaginaNarrativa)) * Mathf.Max(W, H) * 0.5f, s, T, mov); break;
        }

        // al final el portal lo cubre todo con un destello blanco
        if (narrPag == TextoNarrativa3.Length - 1)
        {
            GUI.color = new Color(1f, 0.98f, 0.92f, Mathf.Clamp01((u - PaginaNarrativa + 1.6f) / 1.6f));
            GUI.DrawTexture(todo, Texture2D.whiteTexture);
        }

        // el texto, en un pergamino abajo (como en la historia del principio)
        float a = Estilo.Suave(u / 0.8f);
        float wc = Mathf.Min(W * 0.78f, 980f * s), hc = 128f * s;
        Rect caja = new Rect(W / 2f - wc / 2f, H - hc - 46f * s + (1f - a) * 16f * s, wc, hc);
        Estilo.Pergamino(caja, s, a);
        if (estEleSub == null) estEleSub = new GUIStyle(estCentro) { wordWrap = true, richText = true, fontStyle = FontStyle.Italic };
        TextoMagico(new Rect(caja.x + 34f * s, caja.y + 14f * s, caja.width - 68f * s, caja.height - 28f * s), Entrada.ConTeclas(TextoNarrativa3[pag]), 21f * s, false, a);
        Estilo.AtajosCentrados(new Rect(0f, H - 36f * s, W, 26f * s), 22f * s, s, true, new[] { "Enter", "seguir", "Esc", "saltar" }, -1, 0.75f);
        GUI.color = Color.white;
    }

    // ---- efectos de la narrativa (todo con dibujos del juego y el resplandor suave)
    void Luz(Vector2 c, float d, Color col)
    {
        GUI.color = col;
        GUI.DrawTexture(new Rect(c.x - d / 2f, c.y - d / 2f, d, d), Arte.BrilloSuave, ScaleMode.StretchToFill, true);
    }

    // Rayo de luz suave entre dos puntos.
    void Rayo(Vector2 a, Vector2 b, float grosor, Color col)
    {
        Vector2 d = b - a;
        float largo = d.magnitude;
        if (largo < 1f) return;
        Matrix4x4 m = GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
        GUI.color = col;
        GUI.DrawTexture(new Rect(a.x, a.y - grosor / 2f, largo, grosor), Arte.BrilloSuave, ScaleMode.StretchToFill, true);
        GUI.color = new Color(1f, 1f, 1f, col.a * 0.8f);
        GUI.DrawTexture(new Rect(a.x, a.y - grosor * 0.12f, largo, grosor * 0.24f), Arte.BrilloSuave, ScaleMode.StretchToFill, true);
        GUI.matrix = m;
    }

    void Dibujo(string arte, Vector2 centro, float alto, float alfa, float giro = 0f)
    {
        Texture2D t = Arte.Tex(arte);
        if (t == null) return;
        float w = alto * t.width / t.height;
        Matrix4x4 m = GUI.matrix;
        if (giro != 0f) GUIUtility.RotateAroundPivot(giro, centro);
        GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.DrawTexture(new Rect(centro.x - w / 2f, centro.y - alto / 2f, w, alto), t, ScaleMode.StretchToFill, true);
        GUI.matrix = m;
    }

    // Página 1: la tinta seca sube al cielo en volutas moradas.
    void TintaQueSube(Rect todo, float s, float T, float mov)
    {
        for (int i = 0; i < 14; i++)
        {
            float f = Mathf.Repeat(T * 0.09f * mov + i / 14f, 1f);
            float x = todo.width * (0.06f + 0.88f * Mathf.Repeat(i * 0.618f, 1f)) + Mathf.Sin(T + i) * 20f * s;
            float y = todo.height * (0.95f - 0.75f * f);
            Dibujo("Efectos/fx_magia_36", new Vector2(x, y), (60f + 50f * f) * s, Mathf.Sin(f * Mathf.PI) * 0.8f, Mathf.Sin(T * 0.7f + i) * 20f);
        }
    }

    // Página 2: torbellino de hojas y viento que gira hacia el centro.
    void Torbellino(Vector2 c, float radio, float s, float T, float mov, float a)
    {
        Luz(c, radio * 1.4f, new Color(0.7f, 0.85f, 1f, 0.18f * a));
        for (int i = 0; i < 40; i++)                                   // estelas de viento
        {
            float f = Mathf.Repeat(i / 40f - T * 0.25f * mov, 1f);
            float ang = i * 2.4f + T * 2.2f * mov + f * 6f;
            float r = radio * (1f - f);
            Vector2 p = c + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.55f);
            Luz(p, (8f + 10f * (1f - f)) * s, new Color(0.85f, 0.95f, 1f, 0.55f * a * Mathf.Sin(f * Mathf.PI)));
        }
        for (int i = 0; i < 12; i++)                                   // hojas que giran y caen al centro
        {
            float f = Mathf.Repeat(i / 12f - T * 0.12f * mov, 1f);
            float ang = i * 0.52f + T * 1.6f * mov + f * 5f;
            float r = radio * (0.15f + 0.85f * (1f - f));
            Vector2 p = c + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.55f);
            Dibujo("Narrativa/hoja_" + (1 + i % 5), p, (30f + 50f * (1f - f)) * s, a * 0.9f * Mathf.Clamp01(f * 4f), ang * Mathf.Rad2Deg);
        }
    }

    // Página 3: el eco del color — las runas de la pared se encienden en oro, menta y rosa; la tercera ronda, al revés.
    void EcoDelColor(float s, float u, float ap)
    {
        Color[] col = { Estilo.Oro, Arte.Menta, Arte.Rosa };
        Vector2[] runas = { PuntoNarr(0.075f, 0.17f), PuntoNarr(0.115f, 0.32f), PuntoNarr(0.075f, 0.73f) };
        int ronda = (int)(u / 2.4f) % 3;
        float paso = Mathf.Repeat(u / 2.4f, 1f) * 3f;
        for (int k = 0; k < 3; k++)
        {
            int i = ronda == 2 ? 2 - k : k;
            float f = Mathf.Clamp01(1f - Mathf.Abs(paso - k - 0.5f) * 1.6f);
            Luz(runas[i], (60f + 110f * f) * s, new Color(col[i].r, col[i].g, col[i].b, (0.25f + 0.6f * f) * ap));
            if (f > 0.4f) Destello(runas[i], s * (0.6f + 0.6f * f), col[i], ap * f);
        }
    }

    // Páginas 4 y 5: el Ojo Cósmico del dibujo late; su haz pintado se ilumina hasta la cabeza del Guardián.
    void OjoQueMira(float s, float u, float T, float ap)
    {
        Vector2 ojo = PuntoNarr(0.50f, 0.13f), cabeza = PuntoNarr(0.43f, 0.40f);
        bool abierto = Mathf.Repeat(u, 5f) < 3.5f;
        float late = 0.75f + 0.25f * Mathf.Sin(T * 5f);
        Luz(ojo, vistaNarr.width * (abierto ? 0.16f : 0.08f), new Color(0.55f, 0.95f, 1f, (abierto ? 0.55f : 0.2f) * ap * late));
        if (abierto)
        {
            float viaja = Mathf.Clamp01(Mathf.Repeat(u, 5f) / 1.2f);
            Rayo(ojo, Vector2.Lerp(ojo, cabeza, viaja), vistaNarr.width * 0.05f, new Color(0.7f, 1f, 0.95f, 0.45f * late * ap));
            if (viaja >= 1f) Luz(cabeza, vistaNarr.width * 0.07f, new Color(0.8f, 1f, 0.95f, 0.5f * late * ap));
        }
    }

    // Página 5: el ojo del Guardián se enciende y estalla una luz dorada.
    void GuardianDespierta(float s, float u, float T, float mov)
    {
        Vector2 c = PuntoNarr(0.465f, 0.335f);
        float despierta = Mathf.Clamp01((u - 2.2f) / 0.6f);
        if (u > 2.2f && u < 3.8f)
        {
            float f = (u - 2.2f) / 1.6f;
            Luz(c, (120f + 900f * f) * s, new Color(1f, 0.95f, 0.8f, 0.75f * (1f - f)));
        }
        Luz(c, 90f * s, new Color(0.6f, 1f, 0.95f, 0.7f * despierta * (0.8f + 0.2f * Mathf.Sin(T * 3f))));
        if (despierta > 0f) for (int i = 0; i < 8; i++)
        {
            float ang = T * 1.2f * mov + i * Mathf.PI / 4f;
            Dibujo("Efectos/fx_magia_40", c + new Vector2(Mathf.Cos(ang) * 120f * s, Mathf.Sin(ang) * 60f * s), 34f * s, despierta);
        }
    }

    void Destello(Vector2 c, float s, Color col, float a)
    {
        Luz(c, 40f * s, new Color(1f, 1f, 1f, 0.8f * a));
        Estilo.Rombo(c, 14f * s, new Color(col.r, col.g, col.b, a));
    }

    // Grullas de papel que cruzan volando, aleteando (Narrativa/paloma_1…9).
    void Grullas(Rect todo, float s, float T, float mov, float a)
    {
        for (int i = 0; i < 4; i++)
        {
            float vel = (0.045f + 0.012f * i) * Mathf.Max(0.3f, mov);
            float x = (Mathf.Repeat(T * vel + i * 0.29f, 1.3f) - 0.15f) * todo.width;
            float y = todo.height * (0.12f + 0.09f * i) + Mathf.Sin(T * 1.4f + i * 2f) * 14f * s;
            int cuadro = 1 + (int)(T * 12f + i * 3) % 9;
            Dibujo("Narrativa/paloma_" + cuadro, new Vector2(x, y), (46f + 10f * (i % 2)) * s, 0.9f * a);
        }
    }

    // Página 6: un portal en espiral que crece hasta tragarse la pantalla.
    void Portal(Vector2 c, float radio, float s, float T, float mov)
    {
        Luz(c, radio * 2.2f, new Color(0.45f, 0.3f, 0.9f, 0.45f));
        Luz(c, radio * 1.1f, new Color(0.6f, 1f, 0.95f, 0.5f));
        for (int brazo = 0; brazo < 4; brazo++)
            for (int i = 0; i < 46; i++)
            {
                float f = i / 46f;
                float ang = brazo * Mathf.PI / 2f + f * 7f + T * 2.4f * mov;
                Vector2 p = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radio * f;
                Color col = Color.Lerp(Estilo.Oro, Arte.Menta, (brazo % 2 == 0 ? f : 1f - f));
                Luz(p, (6f + 26f * f) * s, new Color(col.r, col.g, col.b, 0.85f * (1f - f * 0.5f)));
            }
        Luz(c, radio * 0.35f, new Color(1f, 1f, 1f, 0.9f));
        for (int i = 0; i < 6; i++)                                     // hojas que el portal se traga
        {
            float f = Mathf.Repeat(i / 6f - T * 0.2f * mov, 1f);
            float ang = i * 1.05f + T * 1.8f * mov;
            Dibujo("Narrativa/hoja_" + (1 + i % 5), c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radio * 0.9f * f, (20f + 50f * f) * s, f, ang * Mathf.Rad2Deg);
        }
    }
}
