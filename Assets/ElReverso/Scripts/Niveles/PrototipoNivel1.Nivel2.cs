using UnityEngine;
using ElReverso.Core;
using ElReverso.Gameplay;

// Nivel 2 · El camino de las manchas: se recorre la ilustración tal como está pintada. Numa camina por los caminos y
// los puentes colgantes del Anverso; Lumo salta entre las plataformas del Reverso. Los pasos que se ganan con ayuda del
// otro son puentes tapados por niebla de papel (Numa) y plataformas de pigmento (Lumo).
// Numa ve la silueta de cada marca (alta = suya, baja = de Lumo) y Lumo ve el orden 1, 2, 3. Las siluetas pintadas en la
// roca son marcas de verdad. Polillas y piojitos están en el mundo de Numa, que los ahuyenta soplando (S); Lumo descansa.
public partial class PrototipoNivel1
{
    const string PlataformaPigmento = "Trampas/plataforma_octogonal";

    // Número de la marca, visible solo para Lumo (con la letra del cuaderno).
    void NuevoTexto(string texto, float x, float y, bool rev, float tam, Color color, int orden)
    {
        GameObject g = new GameObject("Texto" + texto);
        g.transform.SetParent(raiz);
        g.transform.position = new Vector3((rev ? OFS : 0f) + x, y, 0f);
        TextMesh tm = g.AddComponent<TextMesh>();
        Font f = Estilo.Negrita;
        if (f != null) { tm.font = f; g.GetComponent<MeshRenderer>().sharedMaterial = f.material; }
        tm.text = texto;
        tm.fontSize = 64;
        tm.characterSize = tam / 64f * 4f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        g.GetComponent<MeshRenderer>().sortingOrder = orden;
    }

    // Una marca: en el Anverso su silueta (para Numa; 'pintada' = ya está dibujada en la roca y solo brilla); en el Reverso
    // su medalla con el número (para Lumo), sobre el suelo de cada mundo.
    MarcaSilueta NuevaMarca(TipoMarca tipo, int orden, float x, GrupoMarcas grupo, bool pintada = false)
    {
        bool alta = tipo == TipoMarca.Alta;
        if (!pintada && !alta) ObjSinColor("Objetos/marca_silueta_baja", x, SueloY(x, false), 1.7f, 2);
        float yR = SueloY(x, true) + 2.3f;
        SpriteRenderer disco = Obj("Objetos/medalla_orden", x, yR, 1.5f, 20, true, 0.5f);
        NuevoTexto(orden.ToString(), x, yR + 0.06f, true, 1.15f, Estilo.Oro, 21);
        // la piedra redonda pintada en el suelo se enciende con luz de menta
        Pieza(Arte.Brillo, "LuzMarca" + orden, new Vector2(OFS + x, SueloY(x, true)), 1f, new Color(0.45f, 1f, 0.82f, 0.75f), 1).transform.localScale = new Vector3(2.6f, 0.8f, 1f);
        MarcaSilueta m = disco.gameObject.AddComponent<MarcaSilueta>();
        m.tipo = tipo; m.orden = orden; m.dibujo = disco;
        if (alta)
        {
            m.zona = NuevaZonaAlzar("ZonaAlzar" + x, x, false);
            if (!pintada) SiluetaAlzar(m.zona, "Objetos/marca_silueta_alta", x, SueloY(x, false) + 0.05f, 2.9f);
        }
        else m.interruptor = NuevoAnclaje(orden % 3, x, Arte.Ocre);
        grupo.Agregar(m);
        return m;
    }

    // Centros (px de la ilustración) de las tablas que le faltan al puente roto: están recortadas del propio dibujo.
    static readonly Vector2[] TablasA = { new Vector2(700.3f, 398.8f), new Vector2(721.1f, 400.2f), new Vector2(741.9f, 400.7f), new Vector2(762.7f, 400.3f), new Vector2(783.5f, 399.0f) };
    static readonly Vector2[] TablasR = { new Vector2(693.7f, 410.3f), new Vector2(733.7f, 412.8f), new Vector2(753.2f, 414.8f) };

    // Una tabla del dibujo con su centro en (px, fila); el recorte mide 60 x 68 px de la ilustración.
    SpriteRenderer TablaPintada(int panel, bool rev, int i, float px, float fila)
    {
        Vector2 c = PuntoDibujo(panel, rev, px, fila) + new Vector2(0f, HundirPx / PxPorU);
        SpriteRenderer t = Tabla("Puente/puente_" + (rev ? "r" : "a") + i, c, 60f / PxPorU, 68f / PxPorU, rev);
        if (rev) fondosR.Add(t);                                // se aclara y oscurece junto con el fondo pintado
        return t;
    }

    // El puente roto del escenario: al resolverlo llegan volando las tablas que le faltan y encajan entre las pintadas.
    PuenteAcordeonPuzzle NuevoAcordeon(string nombre, float x0, float x1, bool rev, Interruptor anillo, ZonaAlzar nicho, float yIzq, float yDer)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(raiz);
        g.transform.position = new Vector3(rev ? OFS : 0f, 0f, 0f);
        g.SetActive(false);                                     // Awake se ejecuta al activar, con los tramos ya creados
        const float Comba = 0.15f;                              // se pisa la curva suave del puente pintado
        EdgeCollider2D paso = g.AddComponent<EdgeCollider2D>();
        Vector2[] curva = new Vector2[13];
        for (int i = 0; i < curva.Length; i++)
        {
            float u = i / 12f;
            curva[i] = new Vector2(Mathf.Lerp(x0 - 0.1f, x1 + 0.1f, u), Mathf.Lerp(yIzq, yDer, u) - Comba * 4f * u * (1f - u));
        }
        paso.points = curva;
        paso.edgeRadius = 0.04f;
        Vector2[] centros = rev ? TablasR : TablasA;
        Transform[] tramos = new Transform[centros.Length];
        for (int i = 0; i < tramos.Length; i++)
        {
            tramos[i] = TablaPintada(2, rev, i, centros[i].x, centros[i].y).transform;
            tramos[i].SetParent(g.transform, true);
        }
        PuenteAcordeonPuzzle pa = g.AddComponent<PuenteAcordeonPuzzle>();
        pa.anilloLumo = anillo; pa.nichoNuma = nicho; pa.tramos = tramos; pa.pasoPuente = paso;
        g.SetActive(true);
        return pa;
    }

    // Las mismas tablas del puente, puestas sobre una grieta pintada del suelo (el camino ya pasa por encima).
    void TablaGrieta(int panel, bool rev, float px0, float px1, float fila)
    {
        int n = Mathf.RoundToInt((px1 - px0) / 21f);
        for (int i = 0; i < n; i++) TablaPintada(panel, rev, i % (rev ? 3 : 5), Mathf.Lerp(px0, px1, (i + 0.5f) / n), fila + 6f);
    }

    void ConstruirNivel2()
    {
        FondoPanel(0, "esc_n2_a_gris", "esc_n2_a_color", "esc_n2_r", 0.78f, 0.70f, false);
        FondoPanel(1, "esc_n2t_a_gris", "esc_n2t_a_color", "esc_n2t_r", 0.78f, 0.70f, false);
        FondoPanel(2, "esc_pte_a_gris", "esc_pte_a_color", "esc_pte_r", 0.70f, 0.68f, false);

        // ---------- caminos pintados (x en píxeles de cada ilustración de 1493 x 640, fila desde arriba)
        // Anverso: caminos de piedra y puentes colgantes. Los puentes con niebla se abren con las marcas.
        Camino(0, false, 0, 462, 200, 458, 370, 462);                                                  // saliente de la cueva
        Camino(0, false, 535, 525, 700, 522, 880, 514, 905, 522, 990, 548, 1060, 522, 1125, 472, 1300, 465, 1493, 465);   // isla central, puente colgante y saliente
        Camino(1, false, 0, 465, 200, 458, 370, 462);                                                  // la otra cueva
        Camino(1, false, 535, 525, 660, 520, 760, 500, 820, 482, 1020, 478);                           // entrada del túnel
        Camino(1, false, 1135, 488, 1330, 488, 1410, 470, 1460, 468, 1493, 488);                       // túnel, tras la grieta: sale por dentro del arco
        Camino(2, false, 0, 518, 200, 518, 250, 505, 330, 470, 420, 410, 450, 400, 570, 398);          // escaleras de la cueva
        Camino(2, false, 870, 385, 960, 385);                                                          // la orilla del otro lado: se baja por detrás de la roca
        Camino(2, false, 880, 470, 880, 546, 1493, 546);                                               // el túnel de abajo, hasta la puerta (la grieta lleva una tabla)
        PasoMagico nieblaA1 = NuevoPuenteNiebla("PuenteNiebla1", 0, false, 370, 465, 450, 500, 535, 525);
        PasoMagico nieblaA2 = NuevoPuenteNiebla("PuenteNiebla2", 1, false, 370, 465, 450, 500, 535, 525);
        PasoMagico nieblaA3 = NuevoPuenteNiebla("PuenteNiebla3", 1, false, 1020, 480, 1135, 488);

        // Reverso: plataformas de piedra entre cascadas y el pasillo del túnel. Los charcos de abajo no se pisan.
        Camino(0, true, 0, 392, 150, 385, 290, 392);                                                   // plataforma del primer anillo
        Camino(0, true, 555, 438, 650, 430, 800, 436);                                                 // plataforma del anillo central
        Camino(0, true, 1140, 385, 1330, 377, 1493, 385);                                              // saliente de la derecha
        Camino(1, true, 0, 392, 150, 385, 290, 392);
        Camino(1, true, 555, 438, 650, 430, 720, 432, 900, 436, 1100, 420, 1300, 394, 1380, 372, 1440, 368, 1493, 388);   // anillo y pasillo del túnel, hasta dentro del arco
        Camino(2, true, 0, 462, 140, 462, 230, 430, 330, 410, 590, 405);
        Camino(2, true, 860, 372, 990, 372);                                                           // la orilla del otro lado
        Camino(2, true, 862, 541, 1493, 541);                                                          // la losa y el túnel de abajo, hasta el portal
        float yR0 = PuntoDibujo(0, true, 0, 408).y, yR1 = PuntoDibujo(0, true, 0, 414).y;
        PasoMagico platR1 = NuevoPuente("PlataformaR1", PuntoDibujo(0, true, 300, 0).x, PuntoDibujo(0, true, 545, 0).x, true, PlataformaPigmento, yR0);
        PasoMagico platR2 = NuevoPuente("PlataformaR2", PuntoDibujo(0, true, 815, 0).x, PuntoDibujo(0, true, 1125, 0).x, true, PlataformaPigmento, yR1);
        PasoMagico platT = NuevoPuente("PlataformaT", PuntoDibujo(1, true, 300, 0).x, PuntoDibujo(1, true, 545, 0).x, true, PlataformaPigmento, yR0);

        // huecos (solo para saber dónde no guardar el punto seguro)
        huecosA.Add(new Vector2(7.2f, 10.5f)); huecosA.Add(new Vector2(36.4f, 39.6f)); huecosA.Add(new Vector2(49.1f, 51.3f)); huecosA.Add(new Vector2(69.4f, 75.3f));
        huecosR.Add(new Vector2(5.7f, 10.8f)); huecosR.Add(new Vector2(15.6f, 22.3f)); huecosR.Add(new Vector2(34.9f, 40.0f)); huecosR.Add(new Vector2(70.0f, 75.1f));

        // ---------- zona 1: Numa alza en la silueta de la cueva → plataforma de Lumo; Lumo se ancla en su anillo →
        // se disipa la niebla del puente de Numa; otra silueta alta → segunda plataforma de Lumo
        float xS1 = PuntoDibujo(0, false, 158, 0).x, xAnillo = PuntoDibujo(0, true, 650, 0).x, xS3 = PuntoDibujo(0, false, 1205, 0).x;
        GrupoMarcas g1 = new GrupoMarcas(); g1.AlAcertar = AnotarMarca;
        MarcaSilueta m1 = NuevaMarca(TipoMarca.Alta, 1, xS1, g1, true);
        MarcaSilueta m2 = NuevaMarca(TipoMarca.Baja, 2, xAnillo, g1);
        MarcaSilueta m3 = NuevaMarca(TipoMarca.Alta, 3, xS3, g1);
        g1.AlFallar = () => Aviso("Fuera de orden: las marcas se reinician (sin castigo). Lumo ve el orden; Numa, las siluetas.");

        // ---------- zona 2, el túnel: las tres siluetas que brillan en la roca, en el orden que ve Lumo
        float xT1 = PuntoDibujo(1, false, 160, 0).x, xT2 = PuntoDibujo(1, false, 1060, 0).x, xT3 = PuntoDibujo(1, false, 930, 0).x;
        GrupoMarcas g2 = new GrupoMarcas(); g2.AlAcertar = AnotarMarca;
        MarcaSilueta t1 = NuevaMarca(TipoMarca.Alta, 1, xT1, g2, true);
        MarcaSilueta t2 = NuevaMarca(TipoMarca.Baja, 2, xT2, g2, true);
        MarcaSilueta t3 = NuevaMarca(TipoMarca.Alta, 3, xT3, g2, true);
        PasoMagico raiz = NuevaRaiz("Raiz", PuntoDibujo(1, true, 1250, 0).x, true, "Trampas/zarzas_roca");
        g2.AlFallar = g1.AlFallar;
        float xTun = PuntoDibujo(1, false, 1150, 0).x;
        GameObject tun = Zona("Tunel", xTun, 1.5f, 14f, 12f, false);
        ZonaTunel zt = tun.AddComponent<ZonaTunel>(); zt.camara = camA; zt.zoomNormal = MitadAlto; zt.zoomTunel = 3.9f; tuneles.Add(zt);
        GameObject tunR = Zona("TunelR", xTun, 1.5f, 14f, 12f, true);
        ZonaTunel ztr = tunR.AddComponent<ZonaTunel>(); ztr.camara = camR; ztr.zoomNormal = MitadAlto; ztr.zoomTunel = 3.9f; tuneles.Add(ztr);

        // ---------- Puente de los Dos Mundos: el puente roto de la cueva. Numa mantiene F en el nicho y Lumo se ancla en
        // el anillo, a la vez, junto al borde; el acordeón se despliega en los dos mundos.
        float xNicho = PuntoDibujo(2, false, 470, 0).x;
        Interruptor anillo = NuevoAnclaje(0, xNicho, Arte.Rosa);
        ZonaAlzar nicho = NuevaZonaAlzar("NichoPuente", xNicho, false, 2.0f);
        SiluetaAlzar(nicho, "Puente/nicho_silueta", xNicho, SueloY(xNicho, false), 2.7f);
        PuenteAcordeonPuzzle paA = NuevoAcordeon("AcordeonA", PuntoDibujo(2, false, 570, 0).x, PuntoDibujo(2, false, 870, 0).x, false, anillo, nicho,
            PuntoDibujo(2, false, 0, 398).y, PuntoDibujo(2, false, 0, 385).y);
        PuenteAcordeonPuzzle paR = NuevoAcordeon("AcordeonR", PuntoDibujo(2, true, 590, 0).x, PuntoDibujo(2, true, 860, 0).x, true, anillo, nicho,
            PuntoDibujo(2, true, 0, 405).y, PuntoDibujo(2, true, 0, 372).y);

        // el túnel de abajo: la cámara se acerca dentro, una tabla cruza la grieta y la puerta espera al fondo
        float xTunB = PuntoDibujo(2, false, 1240, 0).x;
        GameObject tunB = Zona("TunelBajo", xTunB, PuntoDibujo(2, false, 0, 500).y, 9f, 4f, false);
        ZonaTunel ztb = tunB.AddComponent<ZonaTunel>(); ztb.camara = camA; ztb.zoomNormal = MitadAlto; ztb.zoomTunel = 4.2f; tuneles.Add(ztb);
        GameObject tunBR = Zona("TunelBajoR", xTunB, PuntoDibujo(2, true, 0, 500).y, 9f, 4f, true);
        ZonaTunel ztbr = tunBR.AddComponent<ZonaTunel>(); ztbr.camara = camR; ztbr.zoomNormal = MitadAlto; ztbr.zoomTunel = 4.2f; tuneles.Add(ztbr);
        Hueco(2, false, 935, 985, 385);                                       // por aquí se baja al túnel
        Hueco(2, true, 960, 1010, 372);
        TablaGrieta(2, false, 1176, 1286, 546);
        TablaGrieta(2, true, 1126, 1206, 541);
        metaA = NuevaMeta("PuertaA", PuntoDibujo(2, false, 1400, 0).x, false, 0, "Objetos/arco_portal", 3.0f);
        metaR = NuevaMeta("PortalR", PuntoDibujo(2, true, 1390, 0).x, true, 1, "Objetos/arco_portal", 3.0f);

        // ---------- bichos (en el mundo de Numa; se ahuyentan soplando con S o se aplastan con un hongo GIGANTE)
        NuevoEnemigo(TipoEnemigo.Escarabajo, 11.6f, 16.6f, 0f, false, 0.7f);       // isla central
        NuevoEnemigo(TipoEnemigo.Polilla, 18.0f, 22.0f, 1.5f, false, 0.9f);        // sobre el puente colgante
        NuevoEnemigo(TipoEnemigo.Escarabajo, 30.4f, 35.2f, 0f, false, 0.7f);       // la otra cueva
        NuevoEnemigo(TipoEnemigo.Escarabajo, 45.2f, 48.6f, 0f, false, 0.7f);       // túnel
        NuevoEnemigo(TipoEnemigo.Polilla, 52.0f, 57.0f, 1.5f, false, 0.9f);
        NuevoEnemigo(TipoEnemigo.Escarabajo, 79.0f, 82.6f, 0f, false, 0.7f);       // dentro del túnel de abajo
        NuevoEnemigo(TipoEnemigo.Polilla, 81.0f, 84.0f, 1.3f, false, 0.9f);
        float xGota = PuntoDibujo(1, false, 900, 0).x;
        GameObject goteo = Zona("Goteo", xGota, SueloY(xGota, false) + 2.5f, 0.5f, 0.6f, false);
        GoteoTinta gt = goteo.AddComponent<GoteoTinta>(); gt.yTecho = SueloY(xGota, false) + 4.6f; gt.ySuelo = SueloY(xGota, false) + 0.4f; gt.periodo = 3f;
        gt.gota = Obj("Trampas/goteo_tinta", 0f, 0f, 0.6f, 8, false, 0.5f);
        gt.gota.transform.SetParent(goteo.transform, false); gt.gota.transform.localPosition = Vector3.zero;
        NuevoHongo(EstadoHongo.Gigante, 11.0f, false);
        NuevoHongo(EstadoHongo.Lento, 33.8f, false);
        NuevoHongo(EstadoHongo.Gigante, 44.6f, false);
        NuevoHongo(EstadoHongo.Dorado, 80.2f, false);

        // ---------- sellos: Gota (Anverso, en el saliente) y Espiral (Reverso, en la cueva del puente)
        NuevoSello(2, 26.8f, 0.8f, false);
        NuevoSello(3, 61.5f, 0.8f, true);

        // ---------- pistas (aparecen una sola vez)
        NuevaPista(0, 1.0f, "Las siluetas de la roca piden la habilidad del otro. Numa ve la silueta; Lumo ve el orden: ¡hablen con las tarjetas!");
        NuevaPista(0, 2.4f, "Silueta alta y fina: es de Numa. Mantén [F] para ALZAR; Lumo cruza mientras mantienes la forma.");
        NuevaPista(1, 11.0f, "Silueta baja y ancha: es de Lumo. Ancla ([Enter]) en el anillo: la niebla deja ver el puente de Numa.");
        NuevaPista(0, 10.6f, "¡Bichos! Si te tocan, tropiezas. Pulsa S para soplar y ahuyentarlos (o come un hongo GIGANTE y aplástalos).");
        NuevaPista(0, 30.0f, "Tres siluetas brillan en la roca. Actívenlas en el orden que ve Lumo: cada acierto disipa una niebla o abre una raíz.");
        NuevaPista(0, 66.0f, "Puente de los Dos Mundos: Lumo se ancla en el anillo y Numa mantiene [F] en el nicho, a la vez.");

        // ---------- qué hacer ahora (arriba al centro): cambia al cumplir cada paso
        objetivoNivel = j =>
        {
            if (j == 0)
            {
                if (!m1.Hecha) return "Mantén [F] en la silueta de la cueva: Lumo necesita pasar";
                if (!m2.Hecha) return "Pídele a Lumo que se ancle en su anillo: así se ve tu puente";
                if (!m3.Hecha) return "Cruza los puentes y mantén [F] en la silueta alta para que Lumo pase";
                if (g2.Resueltas < 3) return "Túnel: activen las siluetas que brillan en el orden que ve Lumo";
                if (!paA.Bloqueado) return "Puente roto: mantén [F] en el nicho mientras Lumo se ancla";
                return "Baja por la orilla y entra al túnel de abajo: la puerta está al fondo";
            }
            if (!m1.Hecha) return "Espera a que Numa alce la silueta ([F]): aparecerá tu plataforma";
            if (!m2.Hecha) return "Salta a la plataforma y ánclate ([Enter]) en el anillo";
            if (!m3.Hecha) return "Espera la siguiente silueta alta de Numa para saltar";
            if (g2.Resueltas < 3) return "Túnel: dile a Numa el orden 1, 2, 3 con las tarjetas";
            if (!paR.Bloqueado) return "Ánclate en el anillo rosa mientras Numa mantiene [F]";
            return "Salta a la losa de abajo y cruza el túnel hasta el portal";
        };

        // ---------- compañero del modo individual
        ayudanteLumo.xMeta = PuntoDibujo(2, true, 1390, 0).x;
        ayudanteNuma.xMeta = PuntoDibujo(2, false, 1400, 0).x;
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = 5.7f, fin = 10.8f, sostenido = true, abierta = () => platR1.Abierto });
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = 15.6f, fin = 22.3f, sostenido = true, abierta = () => platR2.Abierto });
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = 34.9f, abierta = () => platT.Abierto });
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = raiz.transform.position.x - OFS - 0.5f, abierta = () => raiz.Abierto });
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = 69.9f, abierta = () => paR.Bloqueado });
        ayudanteLumo.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = xAnillo, personaDesde = 0f, mantener = AnclarCompanero, listo = () => g1.Resueltas >= 1, termina = () => m2.Hecha });
        ayudanteLumo.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = xT2, personaDesde = 36.0f, mantener = AnclarCompanero, listo = () => g2.Resueltas >= 1, termina = () => t2.Hecha });
        ayudanteLumo.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = xNicho, personaDesde = xNicho - 2f, mantener = AnclarCompanero, termina = () => paR.Bloqueado });

        ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = 7.2f, abierta = () => nieblaA1.Abierto });
        ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = 36.4f, abierta = () => nieblaA2.Abierto });
        ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = 49.1f, abierta = () => nieblaA3.Abierto });
        ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = 69.4f, abierta = () => paA.Bloqueado });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = xS1, personaDesde = 3.6f, personaHasta = 11.2f, mantener = AlzarCompanero(m1.zona) });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = xS3, personaDesde = 14.0f, personaHasta = 22.6f, mantener = AlzarCompanero(m3.zona), listo = () => g1.Resueltas >= 2 });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = xT1, personaDesde = 30.0f, mantener = AlzarCompanero(t1.zona), termina = () => t1.Hecha });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = xT3, personaDesde = 36.0f, mantener = AlzarCompanero(t3.zona), listo = () => g2.Resueltas >= 2, termina = () => t3.Hecha });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = xNicho, personaDesde = xNicho - 2f, mantener = AlzarCompanero(nicho), termina = () => paA.Bloqueado });

        // ---------- cada cuadro
        actualizarNivel = () =>
        {
            platR1.Poner(m1.Hecha && m1.zona.Activo);
            platR2.Poner(m3.Hecha && m3.zona.Activo);
            nieblaA1.Poner(m2.Hecha);
            // el túnel: si las marcas se reinician, los dos primeros pasos siguen abiertos; si no, no se podría volver a la primera
            platT.Poner(platT.Abierto || g2.Resueltas > 0);
            nieblaA2.Poner(nieblaA2.Abierto || g2.Resueltas > 0);
            nieblaA3.Poner(g2.Resueltas > 1);
            raiz.Poner(g2.Resueltas > 2);
        };
    }
}
