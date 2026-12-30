using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using ElReverso.Core;
using ElReverso.Gameplay;
using ElReverso.AI;

// Niveles 2 y 3 jugables. Esta mitad de la clase contiene lo que comparten: estado, fondos largos, suelos con huecos,
// ayudas para crear objetos, fantasmitas, cámara, color, meta y paso entre niveles.
// El Nivel 1 no cambia: todo lo de aquí solo se usa cuando nivelActual > 1.
public partial class PrototipoNivel1
{
    // ---- estado
    int nivelActual = 1;
    float limIzqNivel, limDerNivel = LargoNivel, camYNivel = 1.8f;
    const float AnchoPanel = 29.16f, AltoPanel = 12.5f;       // cada ilustración de 1493x640 se coloca a 29,16 x 12,5 unidades
    const float LargoNivel = AnchoPanel * 3f;                 // tres paneles = 87,5 unidades por mundo
    const float CorteReverso = OFS - 5f;                      // todo lo que está a la derecha de esta x pertenece al Reverso

    readonly List<Vector2> huecosA = new List<Vector2>(), huecosR = new List<Vector2>();
    // Caminos que siguen el dibujo (Anverso [0] y Reverso [1]): cada uno es una polilínea en x local y altura de mundo.
    // Si un mundo no tiene caminos, su suelo es la línea plana y = 0 con huecos (ConstruirSuelos).
    readonly List<Vector2[]>[] caminos = { new List<Vector2[]>(), new List<Vector2[]>() };
    readonly float[,] filaCero = new float[2, 3];             // fila del dibujo (de 640) que queda en y = 0, por mundo y panel
    const float PxPorU = 1493f / AnchoPanel;                   // 51,2 píxeles de ilustración por unidad
    readonly bool[] sellosExtra = new bool[6];
    readonly List<SpriteRenderer> coloresA = new List<SpriteRenderer>(), fondosR = new List<SpriteRenderer>();
    readonly List<ShadowGhost> fantasmasExtra = new List<ShadowGhost>();
    readonly List<ZonaTunel> tuneles = new List<ZonaTunel>();
    readonly List<Pista> pistas = new List<Pista>();
    AyudanteNiveles ayudanteLumo, ayudanteNuma;
    MetaNivel metaA, metaR;
    bool soloGuardado;
    int jugadorGuardado;
    Action actualizarNivel;
    Func<int, string> objetivoNivel;        // qué hacer ahora, para Numa (0) o Lumo (1); null = la última pista alcanzada

    class Pista { public int quien; public float x; public string texto; public bool vista; }

    // El objetivo del momento en los niveles 2 y 3: lo que diga el nivel o, si no, la última pista que el jugador alcanzó.
    string ObjetivoActual(int j)
    {
        if (nivelActual == 1) return null;
        if (objetivoNivel != null) return objetivoNivel(j);
        Personaje p = j == 0 ? numa : lumo;
        float x = p.transform.position.x - (j == 0 ? 0f : OFS);
        string texto = null; float mejor = float.MinValue;
        foreach (Pista pi in pistas)
            if (pi.x <= x + 0.5f && pi.x > mejor) { mejor = pi.x; texto = Entrada.ConTeclas(pi.texto); }
        return texto;
    }

    float LimIzq { get { return nivelActual == 1 ? -MitadNivel : limIzqNivel; } }
    float LimDer { get { return nivelActual == 1 ? LimiteDer : limDerNivel; } }
    float CamYActual { get { return nivelActual == 1 ? CamY : camYNivel; } }
    int BaseSello { get { return nivelActual == 1 ? 0 : (nivelActual - 1) * 2; } }

    string NombreNivel()
    {
        if (nivelActual == 2) return "Nivel 2 · El camino de las manchas";
        if (nivelActual == 3) return "Nivel 3 · El eco del color";
        return "Nivel 1 · La puerta que no existe";
    }

    bool SelloVisto(int i) { return nivelActual == 1 ? recogido[i] : sellosExtra[BaseSello + i]; }

    float ZoomNivel(Camera c)
    {
        for (int i = 0; i < tuneles.Count; i++)
        {
            ZonaTunel z = tuneles[i];
            if (z != null && z.camara == c && z.Activa) return z.ZoomActual;
        }
        return MitadAlto;
    }

    // ================================================================== paso entre niveles
    // Se llama al terminar la transición (torbellino) o la narrativa. Conserva el modo de juego (1 o 2 jugadores).
    void IniciarNivelExtra(int n)
    {
        LimpiarNivel();
        nivelActual = n;
        reiniciando = false;
        tutHecho[0] = tutHecho[1] = true; anclaAprendida = true;      // el tutorial del Nivel 1 ya se hizo
        Construir();
        if (lumo != null) lumo.saltosAire = 1;                           // en los niveles 2 y 3 Lumo tiene doble salto
        CambiarFase(Fase.Nivel1);
        if (soloGuardado) CambiarModo(true, jugadorGuardado);
    }

    // ================================================================== construcción común
    void ConstruirNivelExtra(int n)
    {
        coloresA.Clear(); fondosR.Clear(); huecosA.Clear(); huecosR.Clear(); fantasmasExtra.Clear(); tuneles.Clear(); pistas.Clear();
        caminos[0].Clear(); caminos[1].Clear();
        System.Array.Clear(sellosExtra, 0, sellosExtra.Length);
        for (int k = 0; k < 2; k++) tRecogido[k] = -10f;
        metaA = metaR = null;
        actualizarNivel = null;
        objetivoNivel = null;
        limIzqNivel = 0f; limDerNivel = LargoNivel;          // la cámara no enseña nada fuera de las ilustraciones
        camYNivel = 1.8f;
        camA.transform.position = new Vector3(2f, camYNivel, -10f);
        camR.transform.position = new Vector3(OFS + 2f, camYNivel, -10f);

        CrearPersonajes();
        numa.Teletransportar(new Vector2(2f, 0.7f));
        lumo.Teletransportar(new Vector2(OFS + 2f, 0.8f));
        numa.ultimoSeguro = new Vector2(2f, 0.7f);
        lumo.ultimoSeguro = new Vector2(OFS + 2f, 0.8f);

        // los compañeros del Nivel 1 se apagan; en estos niveles ayuda AyudanteNiveles
        if (bot != null) bot.enabled = false;
        if (botNuma != null) botNuma.enabled = false;
        GameObject ga = new GameObject("AyudantesNiveles");
        ga.transform.SetParent(raiz);
        ayudanteLumo = ga.AddComponent<AyudanteNiveles>();
        ayudanteLumo.yo = lumo; ayudanteLumo.persona = numa; ayudanteLumo.offsetYo = OFS; ayudanteLumo.offsetPersona = 0f;
        ayudanteNuma = ga.AddComponent<AyudanteNiveles>();
        ayudanteNuma.yo = numa; ayudanteNuma.persona = lumo; ayudanteNuma.offsetYo = 0f; ayudanteNuma.offsetPersona = OFS;

        if (n == 2) ConstruirNivel2(); else ConstruirNivel3();

        // de pie sobre el suelo real del inicio (en el Nivel 2 sigue el dibujo)
        for (int k = 0; k < 2; k++)
        {
            Personaje p = k == 0 ? numa : lumo;
            Vector2 ini = new Vector2((k == 0 ? 0f : OFS) + 1.5f, SueloY(1.5f, k == 1) + p.altoCapsula * 0.5f + 0.15f);
            p.Teletransportar(ini);
            p.ultimoSeguro = ini;
        }

        ConstruirSuelos(LargoNivel);
        VeloYBrumas();
        AsignarCapasExtra();
        // cada compañero recoge las estampas de su propio mundo
        ayudanteNuma.sellos.Clear(); ayudanteLumo.sellos.Clear();
        foreach (Sello sl in raiz.GetComponentsInChildren<Sello>(true))
            (sl.transform.position.x < CorteReverso ? ayudanteNuma : ayudanteLumo).sellos.Add(sl);
    }

    void FondoPanel(int i, string aGris, string aColor, string rBase, float fracA, float fracR, bool flip)
    {
        float cx = i * AnchoPanel + AnchoPanel * 0.5f;
        Sprite sg = Arte.Fondo(aGris, AnchoPanel), sc = Arte.Fondo(aColor, AnchoPanel), sr = Arte.Fondo(rBase, AnchoPanel);
        float cyA = (fracA - 0.5f) * AltoPanel, cyR = (fracR - 0.5f) * AltoPanel;      // la línea de suelo del dibujo queda en y = 0
        filaCero[0, i] = fracA * 640f; filaCero[1, i] = fracR * 640f;
        if (sg != null) Pieza(sg, "FondoA" + i, new Vector2(cx, cyA), 0f, Color.white, -20).flipX = flip;
        else Caja("FondoA" + i, new Vector2(cx, 1.5f), new Vector2(AnchoPanel, 12f), Arte.GrisNube, -20);
        if (sc != null)
        {
            SpriteRenderer c = Pieza(sc, "FondoAColor" + i, new Vector2(cx, cyA), 0f, new Color(1f, 1f, 1f, 0f), -19);
            c.flipX = flip;
            coloresA.Add(c);
        }
        // Roca de delante (opcional, "<fondo>_frente"): el trozo del dibujo que tapa a los personajes cuando pasan
        // por detrás de él, como al entrar en una cueva. Va encima de ellos y toma el color con el resto del fondo.
        Sprite fg = Arte.Fondo(aGris + "_frente", AnchoPanel), fc = Arte.Fondo(aColor + "_frente", AnchoPanel);
        if (fg != null) Pieza(fg, "FrenteA" + i, new Vector2(cx, cyA), 0f, Color.white, 18).flipX = flip;
        if (fc != null)
        {
            SpriteRenderer c = Pieza(fc, "FrenteAColor" + i, new Vector2(cx, cyA), 0f, new Color(1f, 1f, 1f, 0f), 19);
            c.flipX = flip;
            coloresA.Add(c);
        }
        Sprite fr = Arte.Fondo(rBase + "_frente", AnchoPanel);
        if (fr != null) fondosR.Add(Pieza(fr, "FrenteR" + i, new Vector2(OFS + cx, cyR), 0f, Color.white, 18));
        if (sr != null)
        {
            SpriteRenderer r = Pieza(sr, "FondoR" + i, new Vector2(OFS + cx, cyR), 0f, Color.white, -20);
            r.flipX = flip;
            fondosR.Add(r);
        }
        else Caja("FondoR" + i, new Vector2(OFS + cx, 1.5f), new Vector2(AnchoPanel, 12f), Arte.Indigo, -20);
    }

    // Suelo de cada mundo con los huecos de huecosA / huecosR (la cara superior está en y = 0) y muros en los extremos.
    void ConstruirSuelos(float largo)
    {
        for (int w = 0; w < 2; w++)
        {
            float ox = w == 0 ? 0f : OFS;
            List<Vector2> h = w == 0 ? huecosA : huecosR;
            h.Sort((a, b) => a.x.CompareTo(b.x));
            float x = 0f;
            int k = 0;
            for (int i = 0; i < h.Count; i++)
            {
                if (caminos[w].Count == 0 && h[i].x > x) { Piso("Suelo" + w + "_" + k++, x, h[i].x, ox); SueloVisible(x, h[i].x, w == 1); }
                x = h[i].y;
            }
            if (caminos[w].Count == 0 && largo > x) { Piso("Suelo" + w + "_" + k, x, largo, ox); SueloVisible(x, largo, w == 1); }
            Muro(new Vector2(ox - 0.5f, 0f), new Vector2(1f, 40f));
            Muro(new Vector2(ox + largo + 0.5f, 0f), new Vector2(1f, 40f));
        }
    }

    // ---- caminos pintados ----------------------------------------------------------------------------------
    // Punto de la ilustración (x en píxeles del panel, fila de 0 a 640) en coordenadas del nivel (x local, y de mundo).
    // El suelo se hunde HundirPx en el dibujo: los pies pisan la piedra pintada en vez de su borde de atrás.
    const float HundirPx = 13f;
    Vector2 PuntoDibujo(int panel, bool rev, float px, float fila)
    {
        return new Vector2(panel * AnchoPanel + px / PxPorU, (filaCero[rev ? 1 : 0, panel] - fila - HundirPx) / PxPorU);
    }

    // Una tabla de madera (Puente/tabla_0…6): en el Anverso, gris como el mundo, y su versión de color aparece al
    // resolver el nivel. 'giro' en grados sigue la pendiente del puente.
    SpriteRenderer Tabla(string arte, Vector2 pos, float ancho, float alto, bool rev, float giro = 0f)
    {
        SpriteRenderer sr = PiezaAncha(rev ? arte : arte + "_gris", pos, ancho, alto, 2, rev);
        sr.transform.rotation = Quaternion.Euler(0f, 0f, giro);
        if (!rev)
        {
            SpriteRenderer c = PiezaAncha(arte, pos, ancho, alto, 3, false);
            c.transform.SetParent(sr.transform, true);
            c.transform.localRotation = Quaternion.identity;
            c.color = new Color(1f, 1f, 1f, 0f);
            coloresA.Add(c);
        }
        return sr;
    }

    // Hueco por donde se cae: una boca de tinta negra con su sombra hacia abajo, para que se vea que ahí no hay suelo.
    void Hueco(int panel, bool rev, float px0, float px1, float fila)
    {
        Vector2 a = PuntoDibujo(panel, rev, px0, fila), b = PuntoDibujo(panel, rev, px1, fila);
        float ancho = Mathf.Max(1.6f, (b.x - a.x) * 2.2f);
        SpriteRenderer h = PiezaAncha("Trampas/hueco_tinta", new Vector2((a.x + b.x) * 0.5f, a.y + 0.05f), ancho, ancho * 0.625f, -14, rev, 0.75f);
        h.color = rev ? new Color(0.75f, 0.8f, 1f, 1f) : Color.white;
    }

    Vector2[] Puntos(int panel, bool rev, float[] pf)
    {
        Vector2[] p = new Vector2[pf.Length / 2];
        for (int i = 0; i < p.Length; i++) p[i] = PuntoDibujo(panel, rev, pf[2 * i], pf[2 * i + 1]);
        return p;
    }

    EdgeCollider2D Borde(string nombre, Vector2[] pts, bool rev)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(raiz);
        g.transform.position = new Vector3(rev ? OFS : 0f, 0f, 0f);
        EdgeCollider2D e = g.AddComponent<EdgeCollider2D>();
        e.points = pts;
        e.edgeRadius = 0.04f;
        return e;
    }

    // Un tramo de suelo que sigue el dibujo: pares (x, fila) en píxeles del panel.
    void Camino(int panel, bool rev, params float[] pf)
    {
        Vector2[] pts = Puntos(panel, rev, pf);
        caminos[rev ? 1 : 0].Add(pts);
        Borde("Camino" + panel, pts, rev);
    }

    // Altura del suelo en x (local) de un mundo: la del camino que pasa por ahí (el más alto) o, en un hueco, la del
    // extremo más cercano. Sin caminos, 0 (suelo plano de los niveles que no siguen el dibujo).
    float SueloY(float x, bool rev)
    {
        List<Vector2[]> l = caminos[rev ? 1 : 0];
        if (l.Count == 0) return 0f;
        float y = float.NegativeInfinity, cerca = float.MaxValue, yCerca = 0f;
        foreach (Vector2[] p in l)
            for (int i = 0; i < p.Length - 1; i++)
            {
                if (x >= p[i].x && x <= p[i + 1].x) y = Mathf.Max(y, Mathf.Lerp(p[i].y, p[i + 1].y, (x - p[i].x) / Mathf.Max(0.001f, p[i + 1].x - p[i].x)));
                for (int k = i; k <= i + 1; k++) { float d = Mathf.Abs(p[k].x - x); if (d < cerca) { cerca = d; yCerca = p[k].y; } }
            }
        return float.IsNegativeInfinity(y) ? yCerca : y;
    }

    // Puente pintado tapado por una niebla de papel: no se pisa hasta que se abre; al abrirse, la niebla se disipa con
    // destellos y el puente del dibujo queda a la vista. pf: puntos del tablero, como en Camino.
    PasoMagico NuevoPuenteNiebla(string nombre, int panel, bool rev, params float[] pf)
    {
        Vector2[] pts = Puntos(panel, rev, pf);
        EdgeCollider2D e = Borde(nombre, pts, rev);
        PasoMagico p = e.gameObject.AddComponent<PasoMagico>();
        p.colision = e;
        p.colisionaAbierto = true;
        p.esNiebla = true;
        Vector2 a = pts[0], b = pts[pts.Length - 1];
        float yMin = Mathf.Min(a.y, b.y), yMax = Mathf.Max(a.y, b.y);
        foreach (Vector2 q in pts) { yMin = Mathf.Min(yMin, q.y); yMax = Mathf.Max(yMax, q.y); }
        // nubes grises de tormenta (las mismas que bloquean el Nivel 1), repartidas a lo largo del puente
        float largo = b.x - a.x, ox = rev ? OFS : 0f;
        int n = Mathf.Max(2, Mathf.CeilToInt(largo / 1.6f));
        SpriteRenderer[] nubes = new SpriteRenderer[n];
        for (int i = 0; i < n; i++)
        {
            float u = (i + 0.5f) / n, x = Mathf.Lerp(a.x, b.x, u);
            float y = SueloY(x, rev);
            for (int k = 0; k < pts.Length - 1; k++)
                if (x >= pts[k].x && x <= pts[k + 1].x) y = Mathf.Lerp(pts[k].y, pts[k + 1].y, (x - pts[k].x) / Mathf.Max(0.001f, pts[k + 1].x - pts[k].x));
            nubes[i] = Obj("nube_" + (1 + i % 4), x, y + (i % 2 == 0 ? 0.15f : 0.55f), 1.5f + 0.25f * (i % 3), -10 + i % 2, rev, 0.5f);
            nubes[i].color = new Color(1f, 1f, 1f, 0.95f);
        }
        p.nubes = nubes;
        return p;
    }

    // Puente que la magia arma sobre un hueco sin puente pintado: un puente colgante de tablas y cuerdas, como los del
    // cuaderno, que cuelga en curva de orilla a orilla. Cada tabla llega volando a su sitio al abrirse el paso.
    void TablasMagicas(PasoMagico p, bool rev)
    {
        EdgeCollider2D borde = (EdgeCollider2D)p.colision;
        Vector2[] o = borde.points;
        float x0 = o[0].x, x1 = o[o.Length - 1].x, y0 = o[0].y, y1 = o[o.Length - 1].y, largo = x1 - x0;
        float comba = Mathf.Min(0.35f, largo * 0.06f);
        Func<float, float> alto = x => { float u = Mathf.Clamp01((x - x0) / largo); return Mathf.Lerp(y0, y1, u) - comba * 4f * u * (1f - u); };
        // se pisa la misma curva que se ve
        Vector2[] curva = new Vector2[13];
        for (int i = 0; i < curva.Length; i++) { float x = Mathf.Lerp(x0, x1, i / 12f); curva[i] = new Vector2(x, alto(x)); }
        borde.points = curva;

        Color cuerda = rev ? new Color(0.55f, 0.42f, 0.3f, 1f) : new Color(0.42f, 0.4f, 0.38f, 1f);
        int n = Mathf.Max(3, Mathf.RoundToInt(largo / 0.7f));
        float ancho = largo / n;
        Transform[] tramos = new Transform[n];
        for (int i = 0; i < n; i++)
        {
            float xa = x0 + ancho * i, xb = xa + ancho, xc = (xa + xb) * 0.5f;
            float giro = Mathf.Atan2(alto(xb) - alto(xa), ancho) * Mathf.Rad2Deg;
            float l = ancho * 1.12f, grosor = l * 0.28f;
            Transform tramo = new GameObject("Tramo").transform;
            tramo.SetParent(raiz, false);
            tramo.position = new Vector3((rev ? OFS : 0f) + xc, alto(xc), 0f);
            Tabla("Puente/tabla_" + (i * 3 % 7), new Vector2(xc, alto(xc) - grosor * 0.3f), l, grosor, rev, giro + ((i % 2 == 0) ? 1.5f : -1.5f)).transform.SetParent(tramo, true);
            Cuerda(new Vector2(xa, alto(xa) + 0.95f), new Vector2(xb, alto(xb) + 0.95f), 0.06f, rev, cuerda).transform.SetParent(tramo, true);
            Cuerda(new Vector2(xc, alto(xc)), new Vector2(xc, alto(xc) + 0.95f), 0.04f, rev, cuerda).transform.SetParent(tramo, true);
            tramos[i] = tramo;
        }
        p.piezas = tramos;
    }

    // El suelo por donde se camina, a la vista: una franja de papel con borde de tinta (Anverso) o de noche con borde de
    // musgo que brilla (Reverso). Así el fondo ilustrado queda detrás y se ve dónde se pisa y dónde hay un hueco.
    void SueloVisible(float x0, float x1, bool rev)
    {
        string arte = rev ? "suelo_reverso" : "suelo_anverso";
        int n = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 4f));
        float w = (x1 - x0) / n;
        for (int i = 0; i < n; i++)
            PiezaAncha(arte, new Vector2(x0 + w * (i + 0.5f), 0.12f), w + 0.04f, 3.2f, -5, rev, 1f);
    }

    // Un velo sobre el fondo (para que los personajes, marcas y bichos resalten) y bruma en el empalme de cada
    // ilustración, para que no se vea el corte entre una y otra.
    void VeloYBrumas()
    {
        for (int w = 0; w < 2; w++)
        {
            bool rev = w == 1;
            float ox = rev ? OFS : 0f;
            Color tono = rev ? Arte.Indigo : Arte.Crema;
            float velo = caminos[w].Count > 0 ? 0.1f : 0.32f;           // con caminos pintados el dibujo manda: velo muy suave
            Caja("Velo" + w, new Vector2(ox + LargoNivel * 0.5f, 1.5f), new Vector2(LargoNivel + 20f, 16f), new Color(tono.r, tono.g, tono.b, velo), -16);
            for (int k = 1; k < 3; k++)
            {
                Costura(k, rev);
                // bruma de papel que respira sobre la unión: no se ve el paso de un dibujo al otro
                Color niebla = rev ? new Color(0.17f, 0.19f, 0.32f) : new Color(0.6f, 0.59f, 0.57f);      // tono del propio dibujo, nada de blanco
                BrumaMagica.Crear(new Vector2(ox + AnchoPanel * k, 1.8f), 12f, niebla, -15).transform.SetParent(raiz, true);
            }
        }
    }

    // Unión entre dos ilustraciones (Costuras/n<nivel>_<mundo>_<k>.png, hechas a partir de los dos fondos): un fundido
    // de 300 px que sustituye al corte. Nada de la unión pasa por delante de los personajes: no hay cueva que los esconda.
    void Costura(int k, bool rev)
    {
        float ancho = 300f / PxPorU, ox = rev ? OFS : 0f;
        float cy = (filaCero[rev ? 1 : 0, k] / 640f - 0.5f) * AltoPanel;
        Vector2 pos = new Vector2(ox + AnchoPanel * k, cy);
        string pre = "Costuras/n" + nivelActual + "_";
        if (rev)
        {
            Sprite c = Arte.Fondo(pre + "r_" + k, ancho);
            if (c != null) fondosR.Add(Pieza(c, "CosturaR" + k, pos, 0f, Color.white, -18));
            return;
        }
        Sprite g = Arte.Fondo(pre + "a_gris_" + k, ancho), col = Arte.Fondo(pre + "a_color_" + k, ancho);
        if (g == null) return;
        Pieza(g, "CosturaA" + k, pos, 0f, Color.white, -18);
        if (col != null) coloresA.Add(Pieza(col, "CosturaAColor" + k, pos, 0f, new Color(1f, 1f, 1f, 0f), -17));
    }

    // Anverso a la izquierda de CorteReverso, Reverso a la derecha (las capas "Anverso" / "Reverso" del proyecto).
    void AsignarCapasExtra()
    {
        int cA = LayerMask.NameToLayer("Anverso");
        int cR = LayerMask.NameToLayer("Reverso");
        maskA = -1; maskR = -1;
        if (cA < 0 || cR < 0) return;
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = t.position.x < CorteReverso ? cA : cR;
        maskA = 1 << cA;
        maskR = 1 << cR;
    }

    // ================================================================== ayudas para crear objetos
    // Pieza de arte de Resources/Arte (pivote en los pies por defecto). Si falta el arte, deja una mancha visible.
    SpriteRenderer Obj(string arte, float x, float y, float altura, int orden, bool rev, float pivote = 0f)
    {
        Sprite sp = Arte.Spr(arte, pivote);
        Vector2 pos = new Vector2((rev ? OFS : 0f) + x, y);
        if (sp == null) return Pieza(Arte.Circulo, arte, pos, altura, new Color(1f, 0f, 1f, 0.35f), orden);
        return Pieza(sp, arte, pos, altura, Color.white, orden);
    }

    // Un trozo de cuerda recto entre dos puntos (pasamanos, tirantes, pies y cadenas).
    SpriteRenderer Cuerda(Vector2 a, Vector2 b, float grosor, bool rev, Color color)
    {
        Vector2 d = b - a;
        SpriteRenderer sr = PiezaAncha("Cuerda", (a + b) * 0.5f, d.magnitude + grosor, grosor, 1, rev);
        sr.sprite = Arte.Cuadrado;
        Vector2 t = Arte.Cuadrado.bounds.size;
        sr.transform.localScale = new Vector3((d.magnitude + grosor) / t.x, grosor / t.y, 1f);
        sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        sr.color = color;
        return sr;
    }

    // Pieza estirada a un ancho y un alto concretos (puentes, raíces, suelos pintados).
    SpriteRenderer PiezaAncha(string arte, Vector2 pos, float ancho, float alto, int orden, bool rev, float pivote = 0.5f)
    {
        Sprite sp = Arte.Spr(arte, pivote);
        GameObject g = new GameObject(arte);
        g.transform.SetParent(raiz);
        g.transform.position = new Vector3((rev ? OFS : 0f) + pos.x, pos.y, 0f);
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = sp != null ? sp : Arte.Cuadrado;
        sr.sortingOrder = orden;
        if (sp == null) sr.color = new Color(0.75f, 0.62f, 0.4f, 1f);
        Vector2 b = sr.sprite.bounds.size;
        g.transform.localScale = new Vector3(ancho / Mathf.Max(0.01f, b.x), alto / Mathf.Max(0.01f, b.y), 1f);
        return sr;
    }

    GameObject Zona(string nombre, float x, float y, float w, float h, bool rev, bool trigger = true)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(raiz);
        g.transform.position = new Vector3((rev ? OFS : 0f) + x, y, 0f);
        BoxCollider2D bc = g.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(w, h);
        bc.isTrigger = trigger;
        return g;
    }

    // Las plataformas de pigmento del Reverso toman la luz de menta de su mundo (el dibujo es de papel claro).
    static readonly Color TonoPigmento = new Color(0.5f, 0.84f, 0.78f, 1f);

    // Puente o plataforma sobre un hueco [x0, x1]: se pisa cuando está abierto.
    PasoMagico NuevoPuente(string nombre, float x0, float x1, bool rev, string arte, float y = 0f)
    {
        GameObject g = Zona(nombre, (x0 + x1) * 0.5f, y, x1 - x0 + 0.2f, 0.3f, rev, false);
        g.GetComponent<BoxCollider2D>().offset = new Vector2(0f, -0.15f);
        PasoMagico p = g.AddComponent<PasoMagico>();
        p.colision = g.GetComponent<BoxCollider2D>();
        p.colisionaAbierto = true;
        p.dibujo = PiezaAncha(arte, new Vector2((x0 + x1) * 0.5f, y - 0.1f), x1 - x0 + 0.5f, 0.8f, 2, rev);
        if (rev) p.dibujo.color = TonoPigmento;
        return p;
    }

    // Raíz o zarza que bloquea el camino mientras está cerrada.
    PasoMagico NuevaRaiz(string nombre, float x, bool rev, string arte)
    {
        float y = SueloY(x, rev);
        GameObject g = Zona(nombre, x, y + 1.6f, 0.8f, 3.2f, rev, false);
        PasoMagico p = g.AddComponent<PasoMagico>();
        p.colision = g.GetComponent<BoxCollider2D>();
        p.colisionaAbierto = false;
        p.dibujo = Obj(arte, x, y - 0.1f, 2.6f, 3, rev);              // con su forma, sin estirarlo
        if (rev) p.dibujo.color = new Color(0.55f, 0.6f, 0.78f, 1f);  // de noche, como el Reverso
        return p;
    }

    ZonaAlzar NuevaZonaAlzar(string nombre, float x, bool rev, float ancho = 1.8f)
    {
        float y = SueloY(x, rev);
        GameObject g = Zona(nombre, x, y + 1.0f, ancho, 2.4f, rev);
        ZonaAlzar z = g.AddComponent<ZonaAlzar>();
        z.halo = Pieza(Arte.Brillo, nombre + "Halo", new Vector2((rev ? OFS : 0f) + x, y + 1.1f), 3.4f, new Color(1f, 0.85f, 0.45f, 0.1f), 1);
        return z;
    }

    // Objeto del Anverso que, como el mundo, es gris hasta resolver el nivel (su versión "_gris" y la de color encima).
    void ObjSinColor(string arte, float x, float y, float alto, int orden)
    {
        Obj(arte + "_gris", x, y, alto, orden, false);
        SpriteRenderer c = Obj(arte, x, y, alto, orden + 1, false);
        c.color = new Color(1f, 1f, 1f, 0f);
        coloresA.Add(c);
    }

    // La silueta pintada de una zona de ALZAR: gris, con su versión dorada encima que se enciende con la magia.
    void SiluetaAlzar(ZonaAlzar z, string arte, float x, float y, float alto)
    {
        Obj(arte + "_gris", x, y, alto, 2, false);
        z.luz = Obj(arte, x, y, alto, 3, false);
        z.luz.color = new Color(1f, 1f, 1f, 0f);
    }

    Interruptor NuevoAnclaje(int simbolo, float x, Color brillo)
    {
        CrearInterruptor(simbolo, new Vector2(OFS + x, SueloY(x, true)), brillo);
        return interruptores[interruptores.Count - 1];
    }

    MetaNivel NuevaMeta(string nombre, float x, bool rev, int rol, string arte, float alto)
    {
        float y = SueloY(x, rev);
        GameObject g = Zona(nombre, x, y + 1.6f, 1.4f, 3.2f, rev);
        MetaNivel m = g.AddComponent<MetaNivel>();
        m.rol = rol;
        if (arte != null) Obj(arte, x, y, alto, 4, rev).transform.SetParent(g.transform, true);
        else                                                         // la puerta ya está pintada: solo se enciende
            Pieza(Arte.Brillo, nombre + "Luz", new Vector2((rev ? OFS : 0f) + x, y + alto * 0.5f), alto * 1.3f,
                rev ? new Color(0.6f, 0.9f, 1f, 0.7f) : new Color(1f, 0.9f, 0.6f, 0.7f), 3).transform.SetParent(g.transform, true);
        return m;
    }

    // Enemigo con sus cuadros de animación (alternan al moverse) y el dibujo de cuando lo derrotan.
    //   Piojito (escarabajo): patrulla el suelo · Polilla: vuela ondulando · Erizo: se enciende y se apaga.
    EnemigoPatrulla NuevoEnemigo(TipoEnemigo tipo, float xA, float xB, float y, bool rev, float alto)
    {
        string[] cuadros;
        string derrota = null;
        switch (tipo)
        {
            case TipoEnemigo.Escarabajo: cuadros = new[] { "Enemigos/escarabajo_idle", "Enemigos/escarabajo_corre" }; derrota = "Enemigos/escarabajo_aplastado"; break;
            case TipoEnemigo.Polilla: cuadros = new[] { "Enemigos/polilla_vuela", "Enemigos/polilla_idle" }; derrota = "Enemigos/polilla_golpeada"; break;
            default: cuadros = new[] { "Enemigos/erizo_electrico" }; break;
        }
        float pivote = tipo == TipoEnemigo.Polilla ? 0.5f : 0f;
        y += SueloY((xA + xB) * 0.5f, rev);                    // 'y' es la altura sobre el suelo del tramo
        SpriteRenderer sr = Obj(cuadros[0], xA, y, 0f, 8, rev, pivote);   // sin escalar: cada cuadro ya trae su alto
        Sprite[] sp = new Sprite[cuadros.Length];
        for (int i = 0; i < sp.Length; i++) sp[i] = CuadroEnemigo(cuadros[i], alto, pivote);
        if (sp[0] != null) sr.sprite = sp[0];
        GameObject g = sr.gameObject;
        BoxCollider2D bc = g.AddComponent<BoxCollider2D>();
        bc.size = bc.size * 0.65f;
        EnemigoPatrulla e = g.AddComponent<EnemigoPatrulla>();
        e.tipo = tipo;
        float ox = rev ? OFS : 0f;
        e.xA = ox + xA; e.xB = ox + xB;
        e.velocidad = tipo == TipoEnemigo.Polilla ? 1.6f : 1.1f;
        e.dibujo = sr;
        e.cuadros = sp;
        e.derrotado = derrota != null ? CuadroEnemigo(derrota, alto * 0.8f, pivote) : null;
        return e;
    }

    // Cuadro escalado para medir 'alto' unidades (así todos los cuadros de un enemigo tienen el mismo tamaño).
    static Sprite CuadroEnemigo(string arte, float alto, float pivote)
    {
        Texture2D t = Arte.Tex(arte);
        return t != null ? Arte.Spr(arte, pivote, t.height / alto) : null;
    }

    void NuevaTinta(string arte, float x, float ancho, bool rev, float alto = 0.55f)
    {
        float y = SueloY(x, rev);
        Obj(arte, x, y - 0.05f, alto, 3, rev);
        GameObject g = Zona("Tinta", x, y + 0.2f, ancho, 0.4f, rev);
        g.AddComponent<ZonaTinta>();
    }

    void NuevoHongo(EstadoHongo estado, float x, bool rev)
    {
        float y = SueloY(x, rev);
        SpriteRenderer activo = Obj("Hongo/hongo_activo", x, y, 1.4f, 5, rev);
        SpriteRenderer gastado = Obj("Hongo/hongo_consumido", x, y, 0.7f, 5, rev);
        Color brillo = estado == EstadoHongo.Dorado ? Estilo.Oro : estado == EstadoHongo.Lento ? new Color(0.5f, 0.7f, 1f) : new Color(0.55f, 1f, 0.85f);
        SpriteRenderer halo = Pieza(Arte.Brillo, "HaloHongo", new Vector2((rev ? OFS : 0f) + x, y + 0.7f), 2.4f, new Color(brillo.r, brillo.g, brillo.b, 0.45f), 4);
        halo.transform.SetParent(activo.transform, true);           // el brillo se va con el hongo al comerlo
        gastado.gameObject.SetActive(false);
        activo.color = estado == EstadoHongo.Dorado ? new Color(1f, 0.88f, 0.4f, 1f) : estado == EstadoHongo.Lento ? new Color(0.6f, 0.75f, 1f, 1f) : Color.white;
        GameObject g = Zona("Hongo" + estado, x, y + 0.5f, 1.0f, 1.0f, rev);
        EfectoHongo h = g.AddComponent<EfectoHongo>();
        h.estado = estado;
        h.duracion = 8f;
        h.visualActivo = activo.gameObject;
        h.visualConsumido = gastado.gameObject;
    }

    // Al comer un hongo: estallido de luz donde estaba y un aviso que dice qué poder da.
    public void HongoComido(Personaje p, EstadoHongo estado, Vector3 donde)
    {
        bool rev = p == lumo;
        Destello(donde + new Vector3(0f, 0.6f, 0f), rev ? "lumo_destellos" : "destellos", 2.8f);
        Destello(p.transform.position + new Vector3(0f, 0.9f, 0f), rev ? "lumo_destellos" : "destellos", 2.2f);
        string quien = rev ? "Lumo" : "Numa";
        Aviso(estado == EstadoHongo.Gigante ? "¡" + quien + " comió un hongo GIGANTE! Crece y aplasta a los bichos (8 s)."
            : estado == EstadoHongo.Dorado ? "¡Hongo DORADO! " + quien + " brilla y la tinta no le hace nada (8 s)."
            : "Hongo LENTO: " + quien + " camina más despacio un rato.");
    }

    void NuevaPista(int quien, float x, string texto) { pistas.Add(new Pista { quien = quien, x = x, texto = texto }); }

    // Sello: Numa y Lumo lo recogen tocándolo. 'rev' lo coloca en el Reverso.
    void NuevoSello(int id, float x, float y, bool rev) { CrearSello(id, new Vector2((rev ? OFS : 0f) + x, y + SueloY(x, rev))); }

    // ================================================================== fantasmitas (2 en los niveles 2 y 3)
    void CrearFantasmasExtra(int nivel, float xIni, float xFin, List<ISabotageable> objetivos)
    {
        poolFantasmas = new ObjectPool<ShadowGhost>(NuevoFantasma, g => g.gameObject.SetActive(true), g => g.gameObject.SetActive(false),
            g => { if (g != null) Destroy(g.gameObject); }, false, 2, 4);
        GhostDifficultyConfig cfg = GhostDifficultyConfig.ParaNivel(nivel);
        GameObject ruta = new GameObject("RutaFantasmitas");
        ruta.transform.SetParent(raiz);
        for (int i = 0; i < cfg.cantidad; i++)
        {
            float a = xIni + (xFin - xIni) * (i * 0.5f), b = xIni + (xFin - xIni) * (0.5f + i * 0.5f);
            Vector2[] pts = { new Vector2(OFS + a, 4.6f), new Vector2(OFS + (a + b) * 0.5f, 4.1f), new Vector2(OFS + b, 4.8f), new Vector2(OFS + (a + b) * 0.5f, 5.1f) };
            Transform[] patrulla = new Transform[pts.Length];
            for (int k = 0; k < pts.Length; k++)
            {
                GameObject p = new GameObject("F" + i + "P" + k);
                p.transform.SetParent(ruta.transform);
                p.transform.position = new Vector3(pts[k].x, pts[k].y, 0f);
                patrulla[k] = p.transform;
            }
            GameObject casa = new GameObject("CasaFantasmita" + i);
            casa.transform.SetParent(ruta.transform);
            casa.transform.position = new Vector3(OFS + (i == 0 ? xFin : xIni), 5.2f, 0f);

            ShadowGhost g = poolFantasmas.Get();
            g.Configurar(cfg, patrulla, casa.transform, objetivos, g.GetComponentInChildren<SpriteRenderer>(), g.transform.Find("Aviso").gameObject, SpritesFantasmita());
            if (i == 0) Fantasma = g; else fantasmasExtra.Add(g);
        }
    }

    void LimpiarExtra()
    {
        fantasmasExtra.Clear();
        tuneles.Clear();
        coloresA.Clear(); fondosR.Clear();
        pistas.Clear();
        actualizarNivel = null;
        ayudanteLumo = ayudanteNuma = null;
        metaA = metaR = null;
        EventManager.Unsubscribe<CardSent>(AlOirTarjetaEco);
    }

    // Lumo (jugador) pulsa E o Enter: ahuyenta a cualquier fantasmita cercano.
    bool AhuyentarCualquiera(Vector3 pos)
    {
        if (Fantasma != null && Fantasma.TryRepelByInteraction(pos)) return true;
        for (int i = 0; i < fantasmasExtra.Count; i++)
            if (fantasmasExtra[i] != null && fantasmasExtra[i].TryRepelByInteraction(pos)) return true;
        return false;
    }

    // Soplar: el personaje pone su pose de soplo y ahuyenta a los bichos que tenga delante (S Numa, Enter Lumo).
    // 'siempre' = soplar aunque no haya ningún bicho (Numa tiene tecla propia); devuelve si ahuyentó alguno.
    bool Soplar(Personaje p, bool siempre = false)
    {
        if (nivelActual == 1 || p == null || p.Paralizado || p.anclado) return false;
        bool alguno = false;
        for (int i = EnemigoPatrulla.Activos.Count - 1; i >= 0; i--)
            if (EnemigoPatrulla.Activos[i].Ahuyentar(p.transform.position, p.Mira, 2.8f)) alguno = true;
        if (!alguno && !siempre) return false;
        p.Soplar(0.7f);
        // el soplo se ve: un orbe de luz (Numa) o de agua (Lumo) sale disparado y deja destellos donde golpea
        Vector3 boca = p.transform.position + new Vector3(p.Mira * 0.6f, 0.35f, 0f);
        OrbeMagico.Lanzar(Arte.Spr(p == numa ? "Efectos/orbe_numa" : "Efectos/orbe_lumo", 0.5f), boca, p.Mira, p == numa ? 0.9f : 0.7f, 14);
        if (alguno && p == lumo) OrbeMagico.Lanzar(Arte.Spr("Efectos/torbellino_lumo", 0.5f), boca + new Vector3(p.Mira * 1.2f, 0.2f, 0f), p.Mira, 1.3f, 13);
        Vector3 frente = p.transform.position + new Vector3(p.Mira * 1.8f, 0.3f, 0f);
        Destello(frente, p == numa ? "destellos" : "lumo_destellos", alguno ? 1.8f : 1.1f);
        AudioManager.Efecto("mensaje");
        return alguno;
    }

    // ¿Hay un bicho peligroso (no erizo) cerca de este personaje? Para mostrar la tecla de soplar.
    bool BichoCerca(Personaje p)
    {
        if (p == null) return false;
        Vector3 q = p.transform.position;
        foreach (EnemigoPatrulla e in EnemigoPatrulla.Activos)
            if (!e.EsErizo && e.Peligroso && Mathf.Abs(e.transform.position.x - q.x) < 3.6f && Mathf.Abs(e.transform.position.y - q.y) < 2f) return true;
        return false;
    }

    // ================================================================== bucle de los niveles 2 y 3
    readonly float[] soploBot = new float[2];

    void ActualizarNivelExtra()
    {
        if (reiniciando || numa == null) return;
        for (int i = 0; i < pistas.Count; i++)
        {
            Pista p = pistas[i];
            if (p.vista) continue;
            Personaje q = p.quien == 0 ? numa : lumo;
            if (q.transform.position.x - (p.quien == 0 ? 0f : OFS) >= p.x) { p.vista = true; Aviso(Entrada.ConTeclas(p.texto)); }
        }
        if (actualizarNivel != null) actualizarNivel();

        // el compañero mágico también sopla cuando un bicho se le acerca: se ve su orbe y el bicho sale volando
        for (int k = 0; k < 2; k++)
        {
            Personaje b = k == 0 ? numa : lumo;
            if (b.controlBot && Time.time > soploBot[k] && BichoCerca(b) && Soplar(b)) soploBot[k] = Time.time + 1.2f;
        }

        bool debenEstar = !reducirPeligros && !completado;
        for (int i = 0; i < fantasmasExtra.Count; i++)
        {
            ShadowGhost g = fantasmasExtra[i];
            if (g == null) continue;
            if (g.gameObject.activeSelf != debenEstar) g.gameObject.SetActive(debenEstar);
            g.SetReduceMotion(reducirMov);
        }
        if (!completado && metaA != null && metaR != null && metaA.gameObject.activeInHierarchy && metaR.gameObject.activeInHierarchy && metaA.Dentro && metaR.Dentro)
            CompletarExtra();
    }

    void CompletarExtra()
    {
        if (completado) return;
        completado = true;
        AudioManager.Efecto("freesound_gamestudio-level-complete-394515");
        tCompletado = Time.time;
        numa.celebrando = true; lumo.celebrando = true;
        if (poolFantasmas != null)
        {
            if (Fantasma != null) { poolFantasmas.Release(Fantasma); Fantasma = null; }
            for (int i = 0; i < fantasmasExtra.Count; i++) if (fantasmasExtra[i] != null) poolFantasmas.Release(fantasmasExtra[i]);
            fantasmasExtra.Clear();
        }
        EventManager.Publish(new CloudDispersed(nivelActual));
        EventManager.Publish(new ColorChanged(nivelActual, 1f));
        EventManager.Publish(new LevelCompleted(nivelActual, Time.time - tNivel));
        Destello(numa.transform.position + new Vector3(0f, 0.9f, 0f), "destellos", 2.6f);
        Destello(lumo.transform.position + new Vector3(0f, 0.9f, 0f), "lumo_destellos", 2.6f);
    }

    void ActualizarColorExtra()
    {
        // como en el Nivel 1: se juega sin color y el mundo lo recupera al resolver el nivel
        colorT = Mathf.MoveTowards(colorT, completado ? 1f : 0f, Time.deltaTime / 2.5f);
        for (int i = 0; i < coloresA.Count; i++)
            if (coloresA[i] != null) { Color c = coloresA[i].color; c.a = colorT; coloresA[i].color = c; }   // conserva su tono
        Color r = Color.Lerp(new Color(0.82f, 0.82f, 0.9f, 1f), Color.white, colorT);
        for (int i = 0; i < fondosR.Count; i++) if (fondosR[i] != null) fondosR[i].color = r;
    }

    // Sin castigo: quien cae o se sale del escenario vuelve al último punto seguro (nunca junto a un hueco).
    void RecolocarExtra(Personaje p, float ox)
    {
        float lx = p.transform.position.x - ox;
        List<Vector2> h = ox == 0f ? huecosA : huecosR;
        bool cerca = false;
        for (int i = 0; i < h.Count; i++) if (lx > h[i].x - 0.9f && lx < h[i].y + 0.9f) { cerca = true; break; }
        if (p.EnSuelo && !p.anclado && !p.Paralizado && !cerca && p.Plataforma == null && p.transform.position.y < 6f)
            p.ultimoSeguro = new Vector2(p.transform.position.x, p.transform.position.y + 0.05f);
        if (p.transform.position.y < -6f)
        {
            p.Teletransportar(p.ultimoSeguro);
            EventManager.Publish(new PlayerRespawned(p.jugador, 0));
        }
    }

    // Un compañero que mantiene (ancla / alza) o suelta, para AyudanteNiveles.
    static void AnclarCompanero(Personaje p, bool mantener)
    {
        if (mantener) { if (!p.anclado) p.Accion(); }
        else if (p.anclado) p.Accion();
    }

    static Action<Personaje, bool> AlzarCompanero(ZonaAlzar z) { return (p, v) => { if (z != null) z.forzarActivo = v; }; }
}
