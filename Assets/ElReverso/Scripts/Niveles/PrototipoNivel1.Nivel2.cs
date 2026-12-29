using UnityEngine;
using ElReverso.Core;
using ElReverso.Gameplay;

// Nivel 2 · El camino de las manchas (largo: exterior, túnel y Puente de los Dos Mundos; 6 zonas).
// Numa ve la silueta de cada marca (alta = suya, baja = de Lumo); Lumo ve el orden 1, 2, 3.
// Aquí Numa ya puede caerse (sin castigo) y lleva la tarea pesada: polillas y piojitos están en su mundo.
// Lumo descansa: sin enemigos ni fantasmitas, solo hace su parte de las marcas (y sigue siendo el único que salta).
public partial class PrototipoNivel1
{
    const string PuenteCristal = "Puente/puente_cristal", PlataformaPigmento = "Trampas/plataforma_octogonal";

    // Número de la marca, visible solo para Lumo.
    void NuevoTexto(string texto, float x, float y, bool rev, float tam, Color color, int orden)
    {
        GameObject g = new GameObject("Texto" + texto);
        g.transform.SetParent(raiz);
        g.transform.position = new Vector3((rev ? OFS : 0f) + x, y, 0f);
        TextMesh tm = g.AddComponent<TextMesh>();
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f != null) { tm.font = f; g.GetComponent<MeshRenderer>().sharedMaterial = f.material; }
        tm.text = texto;
        tm.fontSize = 64;
        tm.characterSize = tam / 64f * 4f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        g.GetComponent<MeshRenderer>().sortingOrder = orden;
    }

    // Una marca: en el Anverso su silueta (para Numa); en el Reverso su disco con el número (para Lumo).
    MarcaSilueta NuevaMarca(TipoMarca tipo, int orden, float x, GrupoMarcas grupo)
    {
        bool alta = tipo == TipoMarca.Alta;
        Obj(alta ? "Objetos/marca_silueta_alta" : "Objetos/marca_silueta_baja", x, alta ? 0.05f : 0f, alta ? 2.9f : 1.7f, 2, false);
        SpriteRenderer disco = Pieza(Arte.Circulo, "Marca" + orden, new Vector2(OFS + x, 2.1f), 1.1f, new Color(0.62f, 0.88f, 0.80f, 0.9f), 3);
        NuevoTexto(orden.ToString(), x, 2.1f, true, 0.9f, Arte.Indigo, 4);
        MarcaSilueta m = disco.gameObject.AddComponent<MarcaSilueta>();
        m.tipo = tipo; m.orden = orden; m.dibujo = disco;
        if (alta) m.zona = NuevaZonaAlzar("ZonaAlzar" + x, x, false);
        else m.interruptor = NuevoAnclaje(orden % 3, x, Arte.Ocre);
        grupo.Agregar(m);
        return m;
    }

    PuenteAcordeonPuzzle NuevoAcordeon(string nombre, float x0, float x1, bool rev, Interruptor anillo, ZonaAlzar nicho)
    {
        float ox = rev ? OFS : 0f;
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(raiz);
        g.transform.position = new Vector3(ox + (x0 + x1) * 0.5f, 0f, 0f);
        g.SetActive(false);                                     // Awake se ejecuta al activar, con los tramos ya creados
        BoxCollider2D bc = g.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(x1 - x0 + 0.2f, 0.3f);
        bc.offset = new Vector2(0f, -0.15f);
        int n = 5;
        Transform[] tramos = new Transform[n];
        float w = (x1 - x0) / n;
        for (int i = 0; i < n; i++)
        {
            SpriteRenderer sr = PiezaAncha("Puente/puente_plegado", new Vector2(x0 + w * (i + 0.5f), -0.1f), w + 0.12f, 0.8f, 2, rev);
            sr.transform.SetParent(g.transform, true);
            tramos[i] = sr.transform;
        }
        PuenteAcordeonPuzzle pa = g.AddComponent<PuenteAcordeonPuzzle>();
        pa.anilloLumo = anillo; pa.nichoNuma = nicho; pa.tramos = tramos; pa.pasoPuente = bc;
        g.SetActive(true);
        return pa;
    }

    void ConstruirNivel2()
    {
        FondoPanel(0, "esc_n2_a_gris", "esc_n2_a_color", "esc_n2_r", 0.78f, 0.70f, false);
        FondoPanel(1, "esc_n2t_a_gris", "esc_n2t_a_color", "esc_n2t_r", 0.78f, 0.70f, false);
        FondoPanel(2, "esc_pte_a_gris", "esc_pte_a_color", "esc_pte_r", 0.70f, 0.68f, false);

        // ---------- huecos (Numa cae en los suyos; Lumo no puede saltar los suyos: miden 3,6 u y salta 2,3)
        huecosA.Add(new Vector2(17.5f, 21.0f));                                  // zona 1
        huecosA.Add(new Vector2(44.0f, 47.6f)); huecosA.Add(new Vector2(49.6f, 53.2f)); huecosA.Add(new Vector2(55.2f, 58.8f));   // túnel
        huecosA.Add(new Vector2(67.0f, 73.0f));                                  // Puente de los Dos Mundos
        huecosR.Add(new Vector2(8.0f, 11.6f)); huecosR.Add(new Vector2(26.0f, 29.6f)); huecosR.Add(new Vector2(67.0f, 73.0f));

        // ---------- zonas 1 y 2 (exterior): ALZAR de Numa deja pasar a Lumo; el ancla de Lumo hace el puente de Numa
        GrupoMarcas g1 = new GrupoMarcas();
        MarcaSilueta m1 = NuevaMarca(TipoMarca.Alta, 1, 5.0f, g1);
        MarcaSilueta m2 = NuevaMarca(TipoMarca.Baja, 2, 15.5f, g1);
        MarcaSilueta m3 = NuevaMarca(TipoMarca.Alta, 3, 24.5f, g1);
        PasoMagico platR1 = NuevoPuente("PlataformaR1", 8.0f, 11.6f, true, PlataformaPigmento);
        PasoMagico platR2 = NuevoPuente("PlataformaR2", 26.0f, 29.6f, true, PlataformaPigmento);
        PasoMagico puenteA1 = NuevoPuente("PuenteA1", 17.5f, 21.0f, false, PuenteCristal);
        g1.AlCambiar = null;
        g1.AlFallar = () => Aviso("Fuera de orden: las marcas se reinician (sin castigo). Lumo ve el orden; Numa, las siluetas.");

        // ---------- zona 3 y 4 (túnel): tres marcas en orden; cada acierto abre un puente (Numa) y una raíz (Lumo)
        GrupoMarcas g2 = new GrupoMarcas();
        MarcaSilueta t2 = NuevaMarca(TipoMarca.Baja, 2, 33.0f, g2);
        MarcaSilueta t3 = NuevaMarca(TipoMarca.Alta, 3, 36.5f, g2);
        MarcaSilueta t1 = NuevaMarca(TipoMarca.Alta, 1, 40.0f, g2);
        PasoMagico[] raices = { NuevaRaiz("Raiz1", 46.0f, true, "Trampas/zarzas_roca"), NuevaRaiz("Raiz2", 51.4f, true, "Trampas/zarzas_roca"), NuevaRaiz("Raiz3", 57.0f, true, "Trampas/zarzas_roca") };
        PasoMagico[] puentesB = { NuevoPuente("PuenteB1", 44.0f, 47.6f, false, PuenteCristal), NuevoPuente("PuenteB2", 49.6f, 53.2f, false, PuenteCristal), NuevoPuente("PuenteB3", 55.2f, 58.8f, false, PuenteCristal) };
        g2.AlFallar = g1.AlFallar;
        g2.AlCambiar = n => { for (int i = 0; i < 3; i++) { raices[i].Poner(n > i); puentesB[i].Poner(n > i); } };
        GameObject tun = Zona("Tunel", 43.7f, 1.5f, 29.1f, 12f, false);
        ZonaTunel zt = tun.AddComponent<ZonaTunel>(); zt.camara = camA; zt.zoomNormal = MitadAlto; zt.zoomTunel = 3.7f; tuneles.Add(zt);
        GameObject tunR = Zona("TunelR", 43.7f, 1.5f, 29.1f, 12f, true);
        ZonaTunel ztr = tunR.AddComponent<ZonaTunel>(); ztr.camara = camR; ztr.zoomNormal = MitadAlto; ztr.zoomTunel = 3.7f; tuneles.Add(ztr);

        // ---------- zonas 5 y 6: Puente de los Dos Mundos (Lumo en el anillo + Numa en el nicho, a la vez)
        Interruptor anillo = NuevoAnclaje(0, 64.5f, Arte.Rosa);
        ZonaAlzar nicho = NuevaZonaAlzar("NichoPuente", 64.5f, false, 2.0f);
        Obj("Puente/nicho_silueta", 64.5f, 0f, 2.7f, 2, false);
        Obj("Puente/contrapeso", 62.3f, 0f, 1.4f, 2, true);
        Obj("Puente/grua_poleas", 66.0f, 0f, 3.6f, 2, true);
        PuenteAcordeonPuzzle paA = NuevoAcordeon("AcordeonA", 67.0f, 73.0f, false, anillo, nicho);
        PuenteAcordeonPuzzle paR = NuevoAcordeon("AcordeonR", 67.0f, 73.0f, true, anillo, nicho);

        metaA = NuevaMeta("PuertaA", 85.0f, false, 0, "Objetos/arco_portal", 3.2f);
        metaR = NuevaMeta("PortalR", 85.0f, true, 1, "Objetos/arco_portal", 3.2f);

        // ---------- enemigos, trampas y hongos: en este nivel la tarea pesada es de Numa (polillas y piojitos en su
        // mundo); Lumo descansa y solo hace su parte de las marcas. Los hongos Gigante dejan a Numa aplastarlos.
        NuevoEnemigo(TipoEnemigo.Escarabajo, 26.0f, 30.0f, 0f, false, 0.7f);
        NuevoEnemigo(TipoEnemigo.Polilla, 30.5f, 34.5f, 1.6f, false, 0.9f);
        NuevoEnemigo(TipoEnemigo.Escarabajo, 60.5f, 63.0f, 0f, false, 0.7f);
        NuevoEnemigo(TipoEnemigo.Polilla, 75.0f, 82.0f, 1.7f, false, 0.9f);
        NuevoEnemigo(TipoEnemigo.Escarabajo, 76.0f, 83.0f, 0f, false, 0.7f);
        GameObject goteo = Zona("Goteo", 40.5f, 4f, 0.5f, 0.6f, false);
        GoteoTinta gt = goteo.AddComponent<GoteoTinta>(); gt.yTecho = 5f; gt.ySuelo = 0.4f; gt.periodo = 3f;
        gt.gota = Obj("Trampas/goteo_tinta", 0f, 0f, 0.6f, 8, false, 0.5f);
        gt.gota.transform.SetParent(goteo.transform, false); gt.gota.transform.localPosition = Vector3.zero;
        NuevoHongo(EstadoHongo.Gigante, 21.6f, false);
        NuevoHongo(EstadoHongo.Lento, 38.5f, false);
        NuevoHongo(EstadoHongo.Gigante, 59.4f, false);
        NuevoHongo(EstadoHongo.Dorado, 74.0f, false);

        // ---------- sellos: Gota (Anverso, en un rincón) y Espiral (Reverso, tras una raíz lateral)
        NuevoSello(2, 3.0f, 0.8f, false);
        NuevoSello(3, 62.0f, 0.8f, true);

        // ---------- pistas (aparecen una sola vez)
        NuevaPista(0, 1.5f, "Las marcas piden la habilidad del otro. Numa ve la silueta; Lumo ve el orden: ¡hablen con las tarjetas!");
        NuevaPista(0, 3.8f, "Silueta alta y fina: es de Numa. Mantén F para ALZAR; Lumo cruza mientras mantienes la forma.");
        NuevaPista(1, 13.5f, "Silueta baja y ancha: es de Lumo. Ancla (Enter) en su marca: queda una pincelada permanente.");
        NuevaPista(0, 22.0f, "¡Polillas y piojitos en tu camino! Si te tocan, tropiezas. Come un hongo GIGANTE y aplástalos.");
        NuevaPista(0, 31.0f, "Tres marcas en orden (Lumo ve 1, 2, 3). Si se equivocan, se reinician sin castigo. ¡Cuidado con los huecos!");
        NuevaPista(0, 62.0f, "Puente de los Dos Mundos: Lumo se ancla en el anillo y Numa mantiene F en el nicho, a la vez.");

        // ---------- compañero del modo individual
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = 8.0f, abierta = () => platR1.Abierto });
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = 26.0f, abierta = () => platR2.Abierto });
        for (int i = 0; i < 3; i++) { PasoMagico r = raices[i]; ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = 46.0f + 5.5f * i, abierta = () => r.Abierto }); }
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = 67.0f, abierta = () => paR.Bloqueado });
        ayudanteLumo.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = 15.5f, personaDesde = 14.0f, personaHasta = 21.8f, mantener = AnclarCompanero, listo = () => g1.Resueltas >= 1, termina = () => m2.Hecha });
        ayudanteLumo.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = 33.0f, personaDesde = 30.0f, personaHasta = 200f, mantener = AnclarCompanero, listo = () => g2.Resueltas >= 1, termina = () => t2.Hecha });
        ayudanteLumo.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = 64.5f, personaDesde = 62.0f, personaHasta = 200f, mantener = AnclarCompanero, termina = () => paR.Bloqueado });

        ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = 17.5f, abierta = () => puenteA1.Abierto });
        for (int i = 0; i < 3; i++) { PasoMagico p = puentesB[i]; ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = 44.0f + 5.6f * i, abierta = () => p.Abierto }); }
        ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = 67.0f, abierta = () => paA.Bloqueado });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = 5.0f, personaDesde = 6.0f, personaHasta = 12.4f, mantener = AlzarCompanero(m1.zona) });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = 24.5f, personaDesde = 25.0f, personaHasta = 30.5f, mantener = AlzarCompanero(m3.zona) });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = 40.0f, personaDesde = 32.0f, personaHasta = 200f, mantener = AlzarCompanero(t1.zona), termina = () => t1.Hecha });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = 36.5f, personaDesde = 32.0f, personaHasta = 200f, mantener = AlzarCompanero(t3.zona), listo = () => g2.Resueltas >= 2, termina = () => t3.Hecha });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = 64.5f, personaDesde = 62.0f, personaHasta = 200f, mantener = AlzarCompanero(nicho), termina = () => paA.Bloqueado });

        // ---------- qué hacer ahora (arriba al centro): cambia al cumplir cada paso
        objetivoNivel = j =>
        {
            if (j == 0)
            {
                if (!m1.Hecha) return "Mantén F en la silueta alta: Lumo necesita pasar";
                if (!m2.Hecha) return "Pídele a Lumo que se ancle en su marca: así aparece tu puente";
                if (!m3.Hecha) return "Otra silueta alta: mantén F para que Lumo cruce";
                if (g2.Resueltas < 3) return "Túnel: activen las tres marcas en el orden que ve Lumo";
                if (!paA.Bloqueado) return "Puente de los Dos Mundos: mantén F en el nicho mientras Lumo se ancla";
                return "Llega a la puerta brillante del final";
            }
            if (!m1.Hecha) return "Espera a que Numa alce la silueta (F) para cruzar";
            if (!m2.Hecha) return "Ánclate (Enter) en tu marca: Numa necesita su puente";
            if (!m3.Hecha) return "Espera la siguiente silueta alta de Numa";
            if (g2.Resueltas < 3) return "Túnel: dile a Numa el orden 1, 2, 3 con las tarjetas";
            if (!paR.Bloqueado) return "Ánclate en el anillo rosa mientras Numa mantiene F";
            return "Llega al portal brillante del final";
        };

        // ---------- cada cuadro
        actualizarNivel = () =>
        {
            platR1.Poner(m1.Hecha && m1.zona.Activo);
            platR2.Poner(m3.Hecha && m3.zona.Activo);
            puenteA1.Poner(m2.Hecha);
            progresoColor = (g1.Resueltas + g2.Resueltas) / 6f * 0.7f + (paA.Bloqueado ? 0.3f : 0f);
        };
    }
}
