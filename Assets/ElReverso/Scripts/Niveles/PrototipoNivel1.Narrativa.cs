using UnityEngine;
using ElReverso.Core;

// Narrativa del Nivel 3: entre el Nivel 2 y el Nivel 3. Cuenta la historia de la parte difícil y, de paso, enseña cómo
// funciona: cada página tiene su magia (tinta que se evapora, un torbellino de hojas, el eco de tres colores, el Ojo
// Cósmico cuyo haz rebota en el espejo y se parte en el prisma, el Guardián que despierta y el portal que se los traga).
// Numa y Lumo caminan por separado. Enter avanza, Esc la salta; cada página pasa sola a los 8 s.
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
        "En lo alto vive el Ojo Cósmico: mira siete segundos y descansa tres.\nSu luz rebota en los espejos de Numa (C) y se parte en el prisma de Lumo (Enter).",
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

    void GUINarrativa(Rect todo, float s)
    {
        float W = todo.width, H = todo.height, T = Time.time, u = T - tNarrPag;
        float total = Mathf.Clamp01((narrPag + Mathf.Clamp01(u / PaginaNarrativa)) / TextoNarrativa3.Length);
        float mov = reducirMov ? 0.2f : 1f;

        GUI.color = new Color(0.05f, 0.04f, 0.1f, 1f);
        GUI.DrawTexture(todo, Texture2D.whiteTexture);
        Texture2D fondo = Arte.Tex("esc_narrativa");
        if (fondo != null)
        {
            GUI.color = new Color(1f, 1f, 1f, Estilo.Suave((T - tFase) / 1.2f));
            GUI.DrawTexture(todo, fondo, ScaleMode.ScaleAndCrop, true);
        }
        GUI.color = new Color(0f, 0f, 0.05f, 0.25f + 0.1f * Mathf.Clamp01(narrPag - 2));   // más de noche al acercarse al Ojo
        GUI.DrawTexture(todo, Texture2D.whiteTexture);

        // la magia de cada página
        switch (narrPag)
        {
            case 0: TintaQueSube(todo, s, T, mov); HojasAlViento(todo, s, T, mov, 5); break;
            case 1: Torbellino(new Vector2(W * 0.5f, H * 0.5f), Mathf.Min(W, H) * 0.42f, s, T, mov, Estilo.Suave(u / 1.5f)); break;
            case 2: EcoDelColor(new Vector2(W * 0.5f, H * 0.5f), s, u, mov); HojasAlViento(todo, s, T, mov, 3); break;
            case 3: OjoYHaz(todo, s, u, T, mov, false); break;
            case 4: OjoYHaz(todo, s, u + 4f, T, mov, true); GuardianDespierta(todo, s, u, T, mov); break;
            default: Portal(new Vector2(W * 0.5f, H * 0.48f), Mathf.Lerp(0.15f, 1.3f, Estilo.Suave(u / PaginaNarrativa)) * Mathf.Max(W, H) * 0.5f, s, T, mov); break;
        }

        // Numa (suelo, de izquierda a derecha) y Lumo (flota, de derecha a izquierda): caminan por separado
        float paso = reducirMov ? 0f : Mathf.Sin(T * 7f);
        DibujarCaminante(todo, s, "Personajes/numa_camina", "Personajes/numa_idle", Mathf.Lerp(0.08f, 0.42f, total), 0.86f, 0.26f, false, Mathf.Abs(paso) * 6f * s);
        DibujarCaminante(todo, s, "Personajes/lumo_flota", "Personajes/lumo_idle", Mathf.Lerp(0.92f, 0.58f, total), 0.74f, 0.22f, true, Mathf.Sin(T * 2.2f) * 10f * s);

        // al final el portal lo cubre todo con un destello blanco
        if (narrPag == TextoNarrativa3.Length - 1)
        {
            GUI.color = new Color(1f, 0.98f, 0.92f, Mathf.Clamp01((u - PaginaNarrativa + 1.6f) / 1.6f));
            GUI.DrawTexture(todo, Texture2D.whiteTexture);
        }

        // texto
        float a = Estilo.Suave(u / 0.8f);
        Rect caja = new Rect(W * 0.12f, H * 0.04f, W * 0.76f, H * 0.2f);
        Estilo.Redondeado(caja, new Color(0.03f, 0.03f, 0.08f, 0.55f * a), 18f * s);
        TextoMagico(new Rect(caja.x + 20f * s, caja.y + 8f * s, caja.width - 40f * s, caja.height - 16f * s), TextoNarrativa3[Mathf.Clamp(narrPag, 0, TextoNarrativa3.Length - 1)], 25f * s, true, a);
        Estilo.AtajosCentrados(new Rect(0f, H * 0.94f, W, 26f * s), 24f * s, s, true, new[] { "Enter", "seguir", "Esc", "saltar" }, -1, 0.8f);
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

    void HojasAlViento(Rect todo, float s, float T, float mov, int cuantas)
    {
        float W = todo.width, H = todo.height;
        for (int i = 0; i < cuantas; i++)
        {
            float vel = 0.05f * mov + 0.012f * (i % 4);
            float x = (Mathf.Repeat(T * vel + i * 0.137f, 1.2f) - 0.1f) * W;
            float y = H * (0.2f + 0.55f * ((i * 0.37f) % 1f)) + Mathf.Sin(T * (0.9f + 0.15f * i) + i) * 28f * s;
            Dibujo("Narrativa/hoja_" + (1 + i % 5), new Vector2(x, y), (70f + 18f * (i % 3)) * s, 0.85f, Mathf.Sin(T * 1.3f + i * 2f) * 35f * mov + x / W * 120f);
        }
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

    // Página 3: el eco del color — tres ondas (oro, menta, rosa) y la tercera ronda al revés.
    void EcoDelColor(Vector2 c, float s, float u, float mov)
    {
        Color[] col = { Estilo.Oro, Arte.Menta, Arte.Rosa };
        int ronda = (int)(u / 2.4f) % 3;
        for (int k = 0; k < 3; k++)
        {
            int i = ronda == 2 ? 2 - k : k;                              // la tercera ronda, al revés
            float f = Mathf.Repeat(u / 2.4f, 1f) * 3f - k;
            if (f < 0f || f > 1.6f) continue;
            float d = (80f + 520f * Mathf.Clamp01(f / 1.6f)) * s;
            Color cc = col[i];
            Estilo.Redondeado(new Rect(c.x - d / 2f, c.y - d * 0.3f, d, d * 0.6f), new Color(cc.r, cc.g, cc.b, 0.8f * (1f - f / 1.6f)), d * 0.3f, 4f * s);
            Luz(c, d * 0.5f, new Color(cc.r, cc.g, cc.b, 0.35f * (1f - f / 1.6f)));
        }
        Estilo.AtajosCentrados(new Rect(c.x - 100f * s, c.y + 160f * s, 200f * s, 26f * s), 24f * s, s, true, new[] { ronda == 2 ? "3 · 2 · 1" : "1 · 2 · 3" }, 0, 0.8f);
    }

    // Páginas 4 y 5: el Ojo Cósmico (7 s abierto, 3 s cerrado, aquí más rápido); su haz rebota en el espejo,
    // se parte en el prisma y enciende tres runas.
    void OjoYHaz(Rect todo, float s, float u, float T, float mov, bool runasCargadas)
    {
        float W = todo.width, H = todo.height;
        bool abierto = runasCargadas || Mathf.Repeat(u, 5f) < 3.5f;
        Vector2 ojo = new Vector2(W * 0.5f, H * 0.33f), espejo = new Vector2(W * 0.22f, H * 0.6f), prisma = new Vector2(W * 0.5f, H * 0.66f);
        Vector2[] runas = { new Vector2(W * 0.7f, H * 0.5f), new Vector2(W * 0.8f, H * 0.64f), new Vector2(W * 0.7f, H * 0.78f) };
        string[] artesRuna = { "Nivel3/runa_espiral", "Nivel3/runa_gancho", "Nivel3/runa_rombo_ojo" };
        Color[] col = { Estilo.Oro, Arte.Menta, Arte.Rosa };
        float aparecer = Estilo.Suave(u / 1.2f);

        Luz(ojo, 360f * s, new Color(0.55f, 0.45f, 1f, (abierto ? 0.35f : 0.12f) * aparecer));
        Dibujo(abierto ? "Nivel3/ojo_abierto" : "Nivel3/ojo_cerrado", ojo + new Vector2(0f, Mathf.Sin(T * 1.3f) * 6f * s * mov), 150f * s, aparecer);
        Dibujo("Nivel3/espejo", espejo, 110f * s, aparecer, Mathf.Sin(T * 0.8f) * 8f * mov);
        Dibujo("Nivel3/prisma_engranaje", prisma, 100f * s, aparecer);

        // el haz viaja: ojo → espejo → prisma → runas
        float carga = runasCargadas ? 1f : Mathf.Clamp01((Mathf.Repeat(u, 5f) - 0.4f) / 2.4f);
        if (abierto)
        {
            float tramo1 = Mathf.Clamp01(carga * 3f), tramo2 = Mathf.Clamp01(carga * 3f - 1f), tramo3 = Mathf.Clamp01(carga * 3f - 2f);
            float late = 0.75f + 0.25f * Mathf.Sin(T * 9f);
            Rayo(ojo, Vector2.Lerp(ojo, espejo, tramo1), 22f * s, new Color(0.85f, 0.8f, 1f, 0.8f * late * aparecer));
            if (tramo2 > 0f) Rayo(espejo, Vector2.Lerp(espejo, prisma, tramo2), 22f * s, new Color(0.85f, 0.8f, 1f, 0.8f * late));
            for (int i = 0; i < 3 && tramo3 > 0f; i++) Rayo(prisma, Vector2.Lerp(prisma, runas[i], tramo3), 16f * s, new Color(col[i].r, col[i].g, col[i].b, 0.85f * late));
            if (tramo2 > 0f) Luz(espejo, 90f * s, new Color(1f, 1f, 1f, 0.5f * late));
            if (tramo3 > 0f) Luz(prisma, 120f * s, new Color(1f, 1f, 1f, 0.6f * late));
        }
        for (int i = 0; i < 3; i++)
        {
            float encendida = abierto ? Mathf.Clamp01(carga * 3f - 2f) : (runasCargadas ? 1f : 0f);
            Luz(runas[i], 140f * s * encendida, new Color(col[i].r, col[i].g, col[i].b, 0.6f * encendida));
            Dibujo(artesRuna[i], runas[i], 70f * s, aparecer * (0.5f + 0.5f * encendida));
        }
    }

    // Página 5: las runas cargadas despiertan al Guardián de Origami con un estallido de luz.
    void GuardianDespierta(Rect todo, float s, float u, float T, float mov)
    {
        Vector2 c = new Vector2(todo.width * 0.5f, todo.height * 0.58f);
        float despierta = Mathf.Clamp01((u - 2.2f) / 0.6f);
        if (u > 2.2f && u < 3.6f)
        {
            float f = (u - 2.2f) / 1.4f;
            Luz(c, (200f + 900f * f) * s, new Color(1f, 0.95f, 0.8f, 0.8f * (1f - f)));
            Estilo.Redondeado(new Rect(c.x - 400f * f * s, c.y - 140f * f * s, 800f * f * s, 280f * f * s), new Color(1f, 0.9f, 0.6f, 0.9f * (1f - f)), 140f * f * s, 4f * s);
        }
        Luz(c, 260f * s, new Color(0.6f, 1f, 0.95f, 0.35f * despierta * (0.8f + 0.2f * Mathf.Sin(T * 3f))));
        float salto = despierta > 0f && !reducirMov ? Mathf.Abs(Mathf.Sin((u - 2.2f) * 5f)) * 10f * s * Mathf.Clamp01(1f - (u - 2.2f) / 2f) : 0f;
        Dibujo(despierta > 0.5f ? "Nivel3/guardian_despierto" : "Nivel3/guardian_dormido", c - new Vector2(0f, salto), 150f * s, Estilo.Suave(u / 1f));
        if (despierta > 0f) for (int i = 0; i < 8; i++)
        {
            float ang = T * 1.2f * mov + i * Mathf.PI / 4f;
            Dibujo("Efectos/fx_magia_40", c + new Vector2(Mathf.Cos(ang) * 130f * s, Mathf.Sin(ang) * 60f * s), 36f * s, despierta);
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
