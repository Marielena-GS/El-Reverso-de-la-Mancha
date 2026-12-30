using System;
using System.Collections.Generic;
using UnityEngine;
using ElReverso.Core;
using ElReverso.Gameplay;

// Nivel 3 · El eco del color + el Ojo y el Guardián. Se recorre la ilustración tal como está pintada:
// Galería (paneles 0 y 1, el mismo dibujo en espejo): Numa sube escaleras y cruza puentes colgantes; Lumo salta entre
// islas flotantes. Los puentes que se ganan con ayuda del otro están tapados por nubes de tormenta (Lumo se ancla →
// se abre el de Numa; Numa mantiene F → se abre el de Lumo). Al fondo, el eco del color con tres rondas.
// Cueva (panel 2): el Ojo lanza un haz; Lumo gira el prisma, Numa gira los espejos (C) y triplica el haz (F).
// Tres runas cargadas a la vez despiertan al Guardián pintado, que abre su puente y las dos puertas.
public partial class PrototipoNivel1
{
    const float Cx = 58.32f;                                  // inicio de la cueva (x local) = 2 ilustraciones
    static readonly float[] pedXA = { 57.4f, 52.6f, 54.4f };   // x del pedestal de cada símbolo en el Anverso (al fondo de la galería)
    static readonly float[] pedXR = { 54.0f, 55.8f, 57.6f };   // y en el Reverso
    static int intentosEco;

    EcoColor eco;
    readonly PedestalSimbolo[] pedA = new PedestalSimbolo[3], pedR = new PedestalSimbolo[3];
    PasoMagico barreraA, barreraR;
    float ecoInicio;
    int ecoPaso = -1;

    EspejoOptico[] espejosR = new EspejoOptico[3], espejosA = new EspejoOptico[3];
    PrismaOptico prisma;
    GuardianOrigamiPuzzle guardian;
    float proximaCorreccion;

    // ---------------------------------------------------------------- piezas propias del nivel
    PedestalSimbolo NuevoPedestal(int simbolo, float x, bool rev)
    {
        string[] n = { "circulo", "estrella", "espiral" };
        float y = SueloY(x, rev);
        SpriteRenderer sr = Obj("Objetos/pedestal_" + n[simbolo], x, y, 1.1f, 3, rev);
        GameObject g = Zona("Pedestal" + n[simbolo] + (rev ? "R" : "A"), x, y + 0.6f, 1.6f, 1.4f, rev);
        PedestalSimbolo p = g.AddComponent<PedestalSimbolo>();
        p.simbolo = simbolo; p.rol = rev ? 1 : 0; p.dibujo = sr; p.AlPulsar = PulsarPedestal;
        return p;
    }

    // Espejo del Reverso (real, con colisión sólida para el haz) y su gemelo del Anverso (Numa lo gira con C).
    EspejoOptico NuevoEspejo(int id, bool anverso, Vector2 pos, float anguloInicial, float anguloSolucion, CardSymbol simbolo)
    {
        GameObject g = new GameObject((anverso ? "EspejoA" : "EspejoR") + id);
        g.transform.SetParent(raiz);
        g.transform.position = new Vector3((anverso ? 0f : OFS) + pos.x, pos.y, 0f);
        g.transform.rotation = Quaternion.Euler(0f, 0f, anguloInicial);
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = Arte.Spr("Nivel3/espejo", 0.5f);
        if (sr.sprite != null) { float k = 1.1f / sr.sprite.bounds.size.y; g.transform.localScale = new Vector3(k, k, 1f); }
        sr.sortingOrder = 6;
        BoxCollider2D bc = g.AddComponent<BoxCollider2D>();
        if (anverso) { Destroy(bc); CircleCollider2D cc = g.AddComponent<CircleCollider2D>(); cc.isTrigger = true; cc.radius = 1.6f / g.transform.localScale.x; }
        else { bc.size = new Vector2(0.9f / g.transform.localScale.x, 0.16f / g.transform.localScale.y); bc.isTrigger = true; }   // el haz lo ve; Lumo pasa por debajo
        // cara reflectante (visible aunque la ilustración no gire bien)
        GameObject cara = new GameObject("Cara");
        cara.transform.SetParent(g.transform, false);
        SpriteRenderer cr = cara.AddComponent<SpriteRenderer>();
        cr.sprite = Arte.Cuadrado;
        cr.color = new Color(0.62f, 0.88f, 0.80f, anverso ? 0.55f : 0.9f);
        cr.sortingOrder = 7;
        Vector2 b = cr.sprite.bounds.size;
        cara.transform.localScale = new Vector3(0.9f / b.x / g.transform.localScale.x, 0.09f / b.y / g.transform.localScale.y, 1f);
        EspejoOptico e = g.AddComponent<EspejoOptico>();
        e.id = id; e.esAnverso = anverso; e.anguloSolucion = anguloSolucion; e.simbolo = simbolo;
        return e;
    }

    ReceptorRunaOrigami NuevaRuna(int id, string arte, Vector2 pos)
    {
        SpriteRenderer sr = Obj(arte, pos.x, pos.y, 1.0f, 5, true, 0.5f);
        BoxCollider2D bc = sr.gameObject.AddComponent<BoxCollider2D>();
        bc.size = bc.size * 0.8f;
        bc.isTrigger = true;
        ReceptorRunaOrigami r = sr.gameObject.AddComponent<ReceptorRunaOrigami>();
        r.id = id; r.brillo = sr; r.fijarAlCompletar = false;
        return r;
    }

    // Normal que lleva el haz de 'dIn' hacia 'dOut' (la reflexión cumple n ∝ dOut - dIn). Devuelve el ángulo z del espejo (transform.up = normal).
    static float AnguloEspejo(Vector2 dIn, Vector2 dOut)
    {
        Vector2 n = (dOut.normalized - dIn.normalized);
        return Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - 90f;
    }

    // ================================================================== ayudas de trazado
    // El panel 1 es el mismo dibujo en espejo: los puntos se dan en píxeles del dibujo original y aquí se reflejan.
    static float[] Esp(params float[] pf)
    {
        int n = pf.Length / 2;
        float[] r = new float[pf.Length];
        for (int i = 0; i < n; i++) { r[2 * i] = 1493f - pf[2 * i]; r[2 * i + 1] = pf[2 * i + 1]; }
        if (n > 1 && r[0] > r[2 * (n - 1)])                                         // de izquierda a derecha
            for (int i = 0; i < n / 2; i++)
                for (int k = 0; k < 2; k++) { float t = r[2 * i + k]; r[2 * i + k] = r[2 * (n - 1 - i) + k]; r[2 * (n - 1 - i) + k] = t; }
        return r;
    }
    float XD(int panel, float px) { return PuntoDibujo(panel, false, px, 0f).x; }
    float XO(float pxOriginal) { return XD(1, 1493f - pxOriginal); }                 // x en el panel 1 de un punto del dibujo original

    // Escalera de piedra (recortada de la propia cueva) donde el dibujo no deja subir: se pisa en rampa.
    void Escalera(int panel, float px0, float f0, float px1, float f1)
    {
        Camino(panel, false, px0, f0, px1, f1);
        Vector2 a = PuntoDibujo(panel, false, px0, f0), b = PuntoDibujo(panel, false, px1, f1);
        Vector2 c = new Vector2((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f - 0.12f);
        float w = (b.x - a.x) * 1.12f, h = (b.y - a.y) + 0.55f;
        PiezaAncha("Nivel3/escalera_gris", c, w, h, -12, false);
        SpriteRenderer col = PiezaAncha("Nivel3/escalera", c, w, h, -11, false);
        col.color = new Color(1f, 1f, 1f, 0f);
        coloresA.Add(col);
    }

    // Escalón de pigmento (Reverso) para subir un borde demasiado alto para el salto de Lumo.
    void Escalon(int panel, float px0, float px1, float fila)
    {
        Camino(panel, true, px0, fila, px1, fila);
        Vector2 a = PuntoDibujo(panel, true, px0, fila), b = PuntoDibujo(panel, true, px1, fila);
        PiezaAncha(PlataformaPigmento, new Vector2((a.x + b.x) * 0.5f, a.y - 0.12f), b.x - a.x + 0.3f, 0.55f, 2, true).color = TonoPigmento;
    }

    // ================================================================== construcción
    void ConstruirNivel3()
    {
        FondoPanel(0, "esc_n3g_a_gris", "esc_n3g_a_color", "esc_n3g_r", 0.78f, 0.70f, false);
        FondoPanel(1, "esc_n3g_a_gris", "esc_n3g_a_color", "esc_n3g_r", 0.78f, 0.70f, true);
        FondoPanel(2, "esc_n3o_a_gris", "esc_n3o_a_color", "esc_n3o_r", 0.72f, 0.72f, false);

        // ---------- caminos pintados (px de la ilustración de 1493 x 640, fila desde arriba)
        // galería, Anverso: hierba → pasarela de tablas → isla → puente colgante → roca → escalera → plataforma alta →
        // puente colgante alto → roca de la derecha
        Camino(0, false, 0, 484, 200, 482, 345, 490);
        PasoMagico puenteG1 = NuevoPuenteNiebla("PuenteG1", 0, false, 345, 490, 420, 492, 500, 463);
        Camino(0, false, 500, 463, 640, 455, 700, 466, 770, 467, 810, 459, 850, 457, 900, 430, 950, 393, 1000, 360, 1040, 346, 1110, 342, 1180, 372, 1260, 370, 1335, 345, 1400, 335, 1493, 332);
        // galería, Reverso: roca del arroyo → escalera → isla del pedestal → puente → isla → plataforma → puente alto → islas
        Camino(0, true, 0, 478, 250, 478, 268, 470, 358, 425, 380, 392, 515, 392, 600, 350, 700, 345);
        Camino(0, true, 715, 425, 885, 425);
        Escalon(0, 700, 735, 388);                                                    // para poder regresar: el borde es muy alto
        PasoMagico platH1 = NuevoPuenteNiebla("PuenteH1", 0, true, 885, 425, 1000, 385, 1100, 345);
        Camino(0, true, 1100, 338, 1240, 335, 1250, 358, 1493, 356);
        // la misma galería en espejo: se recorre al revés, de la roca alta a la hierba del fondo
        Camino(1, false, Esp(1493, 332, 1400, 335, 1335, 345, 1260, 370, 1180, 372, 1110, 342, 1040, 346, 1000, 360, 950, 393, 900, 430, 850, 457, 810, 459, 770, 467));
        PasoMagico puenteG2 = NuevoPuenteNiebla("PuenteG2", 1, false, Esp(770, 467, 700, 466, 640, 455));
        Camino(1, false, Esp(640, 455, 500, 463, 420, 492, 345, 490, 200, 482, 0, 484));
        Camino(1, true, Esp(1493, 356, 1250, 358, 1240, 335, 1100, 338));
        PasoMagico platH2 = NuevoPuenteNiebla("PuenteH2", 1, true, Esp(1100, 345, 1000, 385, 885, 425));
        Camino(1, true, Esp(885, 425, 715, 425));
        Escalon(1, 1493 - 735, 1493 - 700, 388);                                      // el borde de la cascada es muy alto
        Camino(1, true, Esp(700, 345, 600, 350, 515, 392, 380, 392, 358, 425, 268, 470, 250, 478, 0, 478));
        // cueva, Anverso: suelo → escalera → plataforma del cristal → puente del Guardián → escalera → puerta rúnica
        Camino(2, false, 0, 508, 365, 508);
        Escalera(2, 365, 508, 442, 447);
        Camino(2, false, 442, 447, 700, 447);
        PasoMagico puenteGuardA = NuevoPuenteNiebla("PuenteGuardianA", 2, false, 700, 447, 850, 455, 1000, 452);
        Camino(2, false, 1000, 452, 1100, 452);
        Escalera(2, 1100, 452, 1235, 385);
        Camino(2, false, 1235, 385, 1493, 385);
        // cueva, Reverso: suelo → plataforma de los engranajes → escalera → rueda del prisma → puente del Guardián → espejo → portal
        Camino(2, true, 0, 508, 375, 508, 425, 500);                                    // sube un poco al pie del escalón: así Lumo lo alcanza
        Camino(2, true, 440, 442, 600, 442, 735, 338, 860, 320);
        PasoMagico puenteGuardR = NuevoPuenteNiebla("PuenteGuardianR", 2, true, 860, 322, 970, 336, 1080, 320);
        Camino(2, true, 1080, 318, 1260, 318);
        Camino(2, true, 1262, 380, 1493, 380);

        // huecos (solo para saber dónde no guardar el punto seguro)
        huecosA.Add(new Vector2(XD(0, 345), XD(0, 500))); huecosA.Add(new Vector2(XO(840), XO(640))); huecosA.Add(new Vector2(XD(2, 700), XD(2, 1000)));
        huecosR.Add(new Vector2(XD(0, 885), XD(0, 1100))); huecosR.Add(new Vector2(XO(1100), XO(885))); huecosR.Add(new Vector2(XD(2, 860), XD(2, 1080)));

        // ---------- puentes vivos: cada uno abre el puente del otro
        float xG1 = XD(0, 470), xH1 = XD(0, 845), xH2 = XO(1060), xG2 = XO(800);
        Interruptor anclaG1 = NuevoAnclaje(0, xG1, Arte.Ocre);          // Lumo, en la isla del pedestal
        ZonaAlzar alzaH1 = NuevaZonaAlzar("AlzarH1", xH1, false);      // Numa, al pie de la escalera
        ZonaAlzar alzaH2 = NuevaZonaAlzar("AlzarH2", xH2, false);      // Numa, en la plataforma alta
        Interruptor anclaG2 = NuevoAnclaje(1, xG2, Arte.Ocre);          // Lumo, en la plataforma de la cascada
        SiluetaAlzar(alzaH1, "Puente/nicho_silueta", xH1, SueloY(xH1, false), 2.7f);
        SiluetaAlzar(alzaH2, "Puente/nicho_silueta", xH2, SueloY(xH2, false), 2.7f);

        // ---------- eco del color, al fondo de la galería
        eco = new EcoColor(intentosEco++);
        for (int s = 0; s < 3; s++) { pedA[s] = NuevoPedestal(s, pedXA[s], false); pedR[s] = NuevoPedestal(s, pedXR[s], true); pedR[s].gemelo = pedA[s]; }
        CrearFantasmasExtra(3, 50f, Cx + 1f, new List<ISabotageable>(pedR));     // dos fantasmitas roban símbolos mientras dura el eco
        barreraA = NuevaRaiz("BarreraEcoA", Cx + 0.8f, false, "Trampas/zarzas_roca");
        barreraR = NuevaRaiz("BarreraEcoR", Cx + 0.8f, true, "Trampas/zarzas_roca");
        ecoInicio = Time.time; ecoPaso = -1;
        EventManager.Subscribe<CardSent>(AlOirTarjetaEco);

        // ---------- la cueva del Ojo
        ConstruirOjo(puenteGuardA, puenteGuardR);

        // ---------- bichos, trampas y hongos (los dos mundos tienen los suyos)
        NuevoEnemigo(TipoEnemigo.Escarabajo, 3.4f, 4.9f, 0f, true, 0.7f);                  // arroyo de Lumo, lejos de donde empieza
        NuevoEnemigo(TipoEnemigo.Polilla, XD(0, 1010), XD(0, 1105), 1.4f, false, 0.9f);   // plataforma alta de Numa
        NuevoEnemigo(TipoEnemigo.Erizo, XD(0, 1430), XD(0, 1430), 0f, false, 0.8f);
        NuevoEnemigo(TipoEnemigo.Erizo, XO(1380), XO(1380), 0f, true, 0.8f);
        NuevoEnemigo(TipoEnemigo.Escarabajo, XO(630), XO(505), 0f, false, 0.7f);          // isla de Numa en espejo
        NuevoEnemigo(TipoEnemigo.Polilla, Cx + 1.0f, Cx + 7.0f, 1.4f, true, 0.9f);        // suelo de la cueva de Lumo
        NuevoEnemigo(TipoEnemigo.Escarabajo, Cx + 1.0f, Cx + 6.4f, 0f, false, 0.7f);      // suelo de la cueva de Numa
        NuevaTinta("Objetos/charco_tinta", XO(450), 1.0f, true);
        NuevaTinta("Trampas/zarzas_roca", XD(0, 1320), 1.2f, true, 1.0f);              // la tinta solo está donde Lumo puede saltarla
        NuevaTinta("Objetos/charco_tinta", XD(2, 250), 1.0f, true);
        Goteo("GoteoR", Cx + 3.0f, true, 3f, 0f);
        Goteo("GoteoA", XD(2, 560), false, 2.6f, 1.1f);
        NuevoHongo(EstadoHongo.Gigante, 3.0f, true);
        NuevoHongo(EstadoHongo.Dorado, XD(0, 1380), true);
        NuevoHongo(EstadoHongo.Lento, XD(0, 560), false);
        NuevoHongo(EstadoHongo.Gigante, Cx + 3.5f, true);

        // ---------- sellos: Flor (Anverso, en la plataforma alta) y Mancha (Reverso, en la galería)
        NuevoSello(4, XD(0, 1060), 0.8f, false);
        NuevoSello(5, XO(560), 0.8f, true);          // antes del eco: su ayuda sirve allí

        // ---------- pistas
        NuevaPista(0, 1.0f, "Los puentes de la galería están bajo nubes de tormenta. Lumo se ancla ([Enter]) en su marca para abrir el de Numa.");
        NuevaPista(0, XD(0, 800), "Mantén [F] en la silueta: la nube se aparta del puente de Lumo mientras sostienes la forma.");
        NuevaPista(0, 50.5f, "Eco del color: quien ve los símbolos los dice con tarjetas; el otro se pone sobre ese pedestal y pulsa (Numa [F], Lumo [Enter]).");
        NuevaPista(0, Cx + 1.0f, "El Ojo parpadea. Lumo gira el prisma en su rueda ([Enter]); Numa gira sus espejos ([C]) y triplica el haz en el cristal ([F]).");

        // ---------- qué hacer ahora (arriba al centro)
        objetivoNivel = j =>
        {
            float nx = numa.transform.position.x, lx = lumo.transform.position.x - OFS;
            if (j == 0)
            {
                if (nx < XD(0, 500)) return "Pídele a Lumo que se ancle ([Enter]) en su marca: la nube dejará ver tu pasarela";
                if (lx < XD(0, 1100)) return "Mantén [F] en la silueta junto a la escalera: Lumo necesita su puente";
                if (nx < xH2 - 0.5f) return "Sube la escalera y cruza los puentes colgantes";
                if (lx < XO(885)) return "Mantén [F] en la silueta de arriba: Lumo cruza su puente";
                if (nx < XO(640)) return "Pídele a Lumo que se ancle en su marca: tu puente colgante está bajo la nube";
                if (!eco.Terminado)
                    return eco.Invertida ? "Eco, ronda 3: tú ves los símbolos. Díselos a Lumo con las tarjetas, en orden"
                        : "Eco: Lumo ve los símbolos. Ponte sobre el pedestal que te diga y pulsa [F] (" + eco.Avance + " de " + eco.Secuencia.Length + ")";
                if (!guardian.Despierto) return "Cueva: gira tus espejos con [C] y mantén [F] en el cristal para triplicar el haz";
                return "¡El Guardián despertó! Cruza su puente y sube a la puerta rúnica";
            }
            if (nx < XD(0, 500)) return "Ánclate ([Enter]) en tu marca de la isla: así se abre el puente de Numa";
            if (lx < XD(0, 1100)) return "Espera a que Numa mantenga [F]: la nube se apartará de tu puente";
            if (lx < XO(1100)) return "Salta por las islas hasta el siguiente puente";
            if (lx < XO(885)) return "Espera a que Numa mantenga [F] arriba para cruzar";
            if (nx < XO(640)) return "Ánclate ([Enter]) en tu marca junto a la cascada: Numa necesita su puente";
            if (!eco.Terminado)
                return eco.Invertida ? "Eco, ronda 3: Numa ve los símbolos. Ponte sobre el pedestal que te diga y pulsa [Enter] (" + eco.Avance + " de " + eco.Secuencia.Length + ")"
                    : "Eco: tú ves los símbolos que se encienden. Díselos a Numa con las tarjetas, en orden";
            if (!guardian.Despierto) return "Cueva: ánclate ([Enter]) en la rueda para girar el prisma hasta que el haz llegue a los espejos";
            return "¡El Guardián despertó! Cruza su puente hasta el portal";
        };

        // ---------- compañero del modo individual
        ayudanteLumo.xMeta = XD(2, 1390);
        ayudanteNuma.xMeta = XD(2, 1385);
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = XD(0, 885), fin = XD(0, 1100), sostenido = true, abierta = () => platH1.Abierto });
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = XO(1100), fin = XO(885), sostenido = true, abierta = () => platH2.Abierto });
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = Cx + 0.2f, abierta = () => barreraR.Abierto });
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = XD(2, 860), abierta = () => guardian.Despierto });
        ayudanteLumo.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = xG1, personaDesde = 0f, personaHasta = XD(0, 520), mantener = AnclarCompanero });
        ayudanteLumo.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = xG2, personaDesde = xH2 - 2f, personaHasta = XO(620), mantener = AnclarCompanero });

        ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = XD(0, 345), fin = XD(0, 500), sostenido = true, abierta = () => puenteG1.Abierto });
        ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = XO(770), fin = XO(640), sostenido = true, abierta = () => puenteG2.Abierto });
        ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = Cx + 0.2f, abierta = () => barreraA.Abierto });
        ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = XD(2, 700), abierta = () => guardian.Despierto });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = xH1, personaDesde = XD(0, 700), personaHasta = XD(0, 1120), mantener = AlzarCompanero(alzaH1) });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = xH2, personaDesde = XO(1250), personaHasta = XO(870), mantener = AlzarCompanero(alzaH2) });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion
        {
            xCompanero = xNicho, personaDesde = Cx, mantener = AlzarCompanero(prisma.nichoTriple),
            listo = () => EspejosAlineados() && prisma.Indice == 2, termina = () => guardian.Despierto
        });

        // ---------- cada cuadro
        actualizarNivel = () =>
        {
            puenteG1.Poner(anclaG1.activo);
            puenteG2.Poner(anclaG2.activo);
            platH1.Poner(alzaH1.Activo);
            platH2.Poner(alzaH2.Activo);
            ActualizarEco();
            ActualizarCueva();
        };
    }

    void Goteo(string nombre, float x, bool rev, float periodo, float fase)
    {
        float y = SueloY(x, rev);
        GameObject g = Zona(nombre, x, y + 2.5f, 0.5f, 0.6f, rev);
        GoteoTinta gt = g.AddComponent<GoteoTinta>(); gt.yTecho = y + 4.6f; gt.ySuelo = y + 0.4f; gt.periodo = periodo; gt.fase = fase;
        gt.gota = Obj("Trampas/goteo_tinta", 0f, 0f, 0.6f, 8, rev, 0.5f);
        gt.gota.transform.SetParent(g.transform, false); gt.gota.transform.localPosition = Vector3.zero;
    }

    // ---------------------------------------------------------------- la cueva del Ojo
    float xNicho, xPolea;
    PasoMagico puenteGuardianA, puenteGuardianR;
    SpriteRenderer[] ojosGuardian = new SpriteRenderer[2];

    void ConstruirOjo(PasoMagico puenteA, PasoMagico puenteR)
    {
        puenteGuardianA = puenteA; puenteGuardianR = puenteR;
        // en el dibujo del Reverso: el prisma es el cristal de la rueda, Lumo la gira desde su plataforma
        Vector2 posPrisma = PuntoDibujo(2, true, 830, 218), posOjo = PuntoDibujo(2, true, 745, 168);
        Vector2 dOjo = (posPrisma - posOjo).normalized;

        GameObject ojo = new GameObject("OjoCosmico");
        ojo.transform.SetParent(raiz);
        ojo.transform.position = new Vector3(OFS + posOjo.x, posOjo.y, 0f);
        GameObject dib = new GameObject("Dibujo");
        dib.transform.SetParent(ojo.transform, false);
        SpriteRenderer osr = dib.AddComponent<SpriteRenderer>();
        osr.sortingOrder = 6;
        OjoProyectorCosmico oc = ojo.AddComponent<OjoProyectorCosmico>();
        oc.anguloHaz = Mathf.Atan2(dOjo.y, dOjo.x) * Mathf.Rad2Deg;
        oc.dibujoOjo = osr;
        oc.ojoAbierto = Arte.Spr("Nivel3/ojo_abierto", 0.5f);
        oc.ojoCerrado = Arte.Spr("Nivel3/ojo_cerrado", 0.5f);
        Sprite o0 = oc.ojoAbierto;
        if (o0 != null) { osr.sprite = o0; float k = 1.3f / o0.bounds.size.y; dib.transform.localScale = new Vector3(k, k, 1f); }

        // prisma: Lumo cicla su ángulo (polea, en la rueda) y Numa triplica el haz (nicho, en el cristal de su pedestal)
        xPolea = XD(2, 800);
        xNicho = XD(2, 610);
        Interruptor polea = NuevoAnclaje(2, xPolea, Arte.Menta);
        ZonaAlzar nicho = NuevaZonaAlzar("NichoPrisma", xNicho, false, 2.0f);
        SpriteRenderer psr = Obj("Nivel3/prisma_engranaje", posPrisma.x, posPrisma.y, 1.1f, 6, true, 0.5f);
        CircleCollider2D pcc = psr.gameObject.AddComponent<CircleCollider2D>();
        pcc.radius = 0.4f / Mathf.Max(0.01f, psr.transform.localScale.x);
        pcc.isTrigger = true;
        prisma = psr.gameObject.AddComponent<PrismaOptico>();
        prisma.polea = polea; prisma.nichoTriple = nicho; prisma.direccionBase = -35f; prisma.indiceInicial = 0;   // solución: índice 2 (haz a 0°)

        // espejos sobre las salidas del prisma (0° y ±28°) y runas junto al portal; los ángulos de solución salen de la geometría
        float[] ang = { 28f, 0f, -28f }, dist = { 2.4f, 3.2f, 2.4f };
        Vector2[] posRuna = { PuntoDibujo(2, true, 1300, 168), PuntoDibujo(2, true, 1300, 230), PuntoDibujo(2, true, 1300, 292) };
        string[] arteRuna = { "Nivel3/runa_espiral", "Nivel3/runa_gancho", "Nivel3/runa_rombo_ojo" };
        CardSymbol[] simb = { CardSymbol.Espiral, CardSymbol.Estrella, CardSymbol.Circulo };
        float[] twinX = { XD(2, 215), XD(2, 325), XD(2, 560) };                       // los gemelos de Numa, en su camino, fuera del arco de la entrada
        ReceptorRunaOrigami[] runas = new ReceptorRunaOrigami[3];
        for (int i = 0; i < 3; i++)
        {
            runas[i] = NuevaRuna(i, arteRuna[i], posRuna[i]);
            float r = ang[i] * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(r), Mathf.Sin(r));
            Vector2 posEsp = posPrisma + dir * dist[i];
            float sol = AnguloEspejo(dir, posRuna[i] - posEsp);
            float ini = sol + 45f * (1 + (i % 3));                      // 1, 2 o 3 giros de 45° desde la solución
            espejosR[i] = NuevoEspejo(i, false, posEsp, ini, sol, simb[i]);
            float yA = SueloY(twinX[i], false);
            espejosA[i] = NuevoEspejo(i, true, new Vector2(twinX[i], yA + 1.0f), ini, sol, simb[i]);
            // nada flota: el espejo de Numa está sobre un pie de madera y el de Lumo cuelga de una cadena del techo
            Cuerda(new Vector2(twinX[i], yA), new Vector2(twinX[i], yA + 0.75f), 0.09f, false, new Color(0.38f, 0.36f, 0.34f, 1f));
            Cuerda(new Vector2(twinX[i] - 0.3f, yA + 0.03f), new Vector2(twinX[i] + 0.3f, yA + 0.03f), 0.08f, false, new Color(0.3f, 0.28f, 0.27f, 1f));
            Cuerda(posEsp + Vector2.up * 0.45f, new Vector2(posEsp.x, 7.5f), 0.04f, true, new Color(0.55f, 0.6f, 0.75f, 0.8f));
            espejosR[i].gemelo = espejosA[i]; espejosA[i].gemelo = espejosR[i];
        }

        // la luz que Numa ve: sale del cristal de su nicho, rebota en cada espejo y, bien puesto, sube a una runa
        GameObject luz = new GameObject("LuzEspejosNuma");
        luz.transform.SetParent(raiz);
        LuzEspejos le = luz.AddComponent<LuzEspejos>();
        le.fuente = new Vector3(xNicho, SueloY(xNicho, false) + 1.7f, 0f);
        le.espejos = espejosA;
        le.ojo = oc;
        le.runas = new SpriteRenderer[3];
        for (int i = 0; i < 3; i++)
        {
            le.runas[i] = Obj(arteRuna[i], twinX[i], SueloY(twinX[i], false) + 3.4f, 0.8f, 5, false, 0.5f);
            le.runas[i].color = new Color(0.55f, 0.55f, 0.58f, 0.55f);
        }
        Pieza(Arte.Brillo, "LuzNicho", le.fuente, 1.4f, new Color(1f, 0.88f, 0.5f, 0.55f), 6);

        // el Guardián es el de la ilustración: sus ojos se encienden al despertar
        GameObject gg = new GameObject("Guardian");
        gg.transform.SetParent(raiz);
        Vector2 ojoR = PuntoDibujo(2, true, 668, 182), ojoA = PuntoDibujo(2, false, 960, 290);
        gg.transform.position = new Vector3(OFS + ojoR.x, ojoR.y, 0f);
        ojosGuardian[0] = Pieza(Arte.Brillo, "OjoGuardianA", ojoA, 1.6f, new Color(0.6f, 1f, 0.95f, 0f), 7);
        ojosGuardian[1] = Pieza(Arte.Brillo, "OjoGuardianR", new Vector2(OFS + ojoR.x, ojoR.y), 1.6f, new Color(0.6f, 1f, 0.95f, 0f), 7);
        guardian = gg.AddComponent<GuardianOrigamiPuzzle>();
        guardian.runasRequeridas = runas;
        metaA = NuevaMeta("PuertaRunica", XD(2, 1385), false, 0, null, 3.2f);
        metaR = NuevaMeta("PortalVortice", XD(2, 1390), true, 1, null, 3.2f);
        guardian.puertaRunica = metaA.gameObject;
        guardian.portalVortice = metaR.gameObject;
    }

    bool EspejosAlineados()
    {
        for (int i = 0; i < 3; i++) if (espejosR[i] == null || !espejosR[i].Alineado) return false;
        return true;
    }

    // ---------------------------------------------------------------- eco del color
    void PulsarPedestal(PedestalSimbolo p)
    {
        if (eco == null || eco.Terminado || completado) return;
        if (p.rol != (eco.Invertida ? 1 : 0)) return;                    // ahora pulsa el otro
        int ronda = eco.Ronda;
        EcoColor.Resultado r = eco.Pulsar(p.simbolo);
        bool bien = r != EcoColor.Resultado.Falla;
        Destello(p.transform.position + new Vector3(0f, 1.2f, 0f), p.rol == 0 ? "destellos" : "lumo_destellos", bien ? 1.8f : 0.8f);
        if (bien) { pedA[p.simbolo].Iluminar(0.5f); pedR[p.simbolo].Iluminar(0.5f); }
        switch (r)
        {
            case EcoColor.Resultado.Avanza:
                Aviso("¡Bien! " + eco.Avance + " de " + eco.Secuencia.Length + ": sigue con el siguiente símbolo.");
                break;
            case EcoColor.Resultado.Falla:
                Aviso("Ese no era: el eco empieza otra vez (sin castigo). Escuchen el orden de nuevo.");
                LimpiarTareasEco();
                break;
            case EcoColor.Resultado.NuevaRonda:
                Aviso(eco.Invertida ? "Ronda 3: ¡al revés! Ahora Numa ve los símbolos y Lumo los pulsa." : "¡Bien! Siguiente ronda: la secuencia es más larga.");
                ecoInicio = Time.time + 1.5f; ecoPaso = -1;
                LimpiarTareasEco();
                break;
            case EcoColor.Resultado.Fin:
                Aviso("El eco se completa: el color vuelve y la barrera se abre.");
                barreraA.Poner(true); barreraR.Poner(true);
                LimpiarTareasEco();
                break;
        }
    }

    void LimpiarTareasEco()
    {
        if (ayudanteNuma != null) ayudanteNuma.tareas.Clear();
        if (ayudanteLumo != null) ayudanteLumo.tareas.Clear();
    }

    // Si el compañero (bot) es quien pulsa, escucha las tarjetas del que ve la secuencia y las repite en los pedestales.
    void AlOirTarjetaEco(CardSent c)
    {
        if (nivelActual != 3 || eco == null || eco.Terminado || !modoSolo) return;
        int pulsa = eco.Invertida ? 1 : 0, ve = 1 - pulsa;
        if (c.jugador != ve || jugadorSolo == pulsa || c.carta < 0 || c.carta > 2) return;
        AyudanteNiveles a = pulsa == 0 ? ayudanteNuma : ayudanteLumo;
        PedestalSimbolo ped = pulsa == 0 ? pedA[c.carta] : pedR[c.carta];
        if (a == null || ped == null) return;
        a.tareas.Enqueue(new AyudanteNiveles.Tarea { x = pulsa == 0 ? pedXA[c.carta] : pedXR[c.carta], alLlegar = ped.Pulsar, espera = 0.35f, puede = () => !ped.Bloqueado });
    }

    void ActualizarEco()
    {
        if (eco == null || eco.Terminado) return;
        float lx = lumo.transform.position.x - OFS, nx = numa.transform.position.x;
        bool cerca = (lx > 51f && lx < Cx + 1f) || (nx > 51f && nx < Cx + 1f);
        for (int s = 0; s < 3; s++) { pedR[s].sabotajePosible = cerca; pedA[s].sabotajePosible = false; }
        if (!cerca) { ecoInicio = Time.time + 0.5f; ecoPaso = -1; return; }

        int largo = eco.Secuencia.Length;
        float t = Time.time - ecoInicio;
        if (t < 0f) return;
        float u = Mathf.Repeat(t, largo * 0.9f + (TieneSello(5) ? 1.4f : 3.2f));
        int paso = u < largo * 0.9f ? Mathf.FloorToInt(u / 0.9f) : -1;
        if (paso != ecoPaso)
        {
            ecoPaso = paso;
            if (paso >= 0)
            {
                int simbolo = eco.Secuencia[paso];
                int ve = eco.Invertida ? 0 : 1;
                AnotarEco(eco.Ronda, paso, simbolo);
                (ve == 1 ? pedR : pedA)[simbolo].Iluminar(0.6f);
                if (modoSolo && jugadorSolo != ve) Enviar(ve, simbolo);       // el compañero que ve la secuencia la dice con tarjetas
            }
        }
    }

    // ---------------------------------------------------------------- cueva: ayuda del compañero
    void ActualizarCueva()
    {
        if (guardian == null) return;
        bool despierto = guardian.Despierto;
        puenteGuardianA.Poner(despierto);
        puenteGuardianR.Poner(despierto);
        float luz = despierto ? 0.75f + 0.25f * Mathf.Sin(Time.time * 3f) : 0f;
        foreach (SpriteRenderer o in ojosGuardian) if (o != null) { Color c = o.color; c.a = Mathf.MoveTowards(c.a, luz, Time.deltaTime * 2f); o.color = c; }
        if (!modoSolo || despierto) return;

        // Numa (bot): gira cada espejo hasta que quede alineado, uno a uno
        if (jugadorSolo == 1 && ayudanteNuma != null && lumo.transform.position.x - OFS >= Cx && !ayudanteNuma.Ocupado && Time.time > proximaCorreccion)
        {
            for (int i = 0; i < 3; i++)
            {
                if (espejosR[i].Alineado) continue;
                EspejoOptico a = espejosA[i];
                ayudanteNuma.tareas.Enqueue(new AyudanteNiveles.Tarea { x = a.transform.position.x, alLlegar = a.Rotar, espera = 0.4f });
                proximaCorreccion = Time.time + 0.6f;
                break;
            }
        }
        // Lumo (bot): cicla el prisma hasta +35° (índice 2)
        if (jugadorSolo == 0 && ayudanteLumo != null && numa.transform.position.x >= Cx - 2f && prisma.Indice != 2 && !ayudanteLumo.Ocupado && Time.time > proximaCorreccion)
        {
            float x = xPolea;
            ayudanteLumo.tareas.Enqueue(new AyudanteNiveles.Tarea { x = x, alLlegar = () => AnclarCompanero(lumo, true), espera = 0.5f });
            ayudanteLumo.tareas.Enqueue(new AyudanteNiveles.Tarea { x = x, alLlegar = () => AnclarCompanero(lumo, false), espera = 0.3f });
            proximaCorreccion = Time.time + 1.5f;
        }
    }
}
