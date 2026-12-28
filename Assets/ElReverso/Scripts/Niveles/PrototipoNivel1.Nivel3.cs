using System;
using System.Collections.Generic;
using UnityEngine;
using ElReverso.Core;
using ElReverso.Gameplay;

// Nivel 3 · El eco del color + el Ojo y el Guardián (largo: galería del eco y cueva del Ojo).
// Parte A (x 0..58): puentes vivos (Lumo se ancla / Numa mantiene F), eco del color con tres rondas.
// Parte B (x 58..87): el Ojo lanza un haz; Lumo gira el prisma, Numa gira los espejos (C) y triplica el haz (F).
// Tres runas cargadas a la vez despiertan al Guardián, que fija el puente y abre las salidas.
public partial class PrototipoNivel1
{
    const float Cx = 58.3f;                                   // inicio de la cueva (x local)
    static readonly float[] pedXA = { 35f, 30f, 32.5f };       // x del pedestal de cada símbolo en el Anverso
    static readonly float[] pedXR = { 30f, 32.5f, 35f };       // y en el Reverso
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
        SpriteRenderer sr = Obj("Objetos/pedestal_" + n[simbolo], x, 0f, 1.1f, 3, rev);
        GameObject g = Zona("Pedestal" + n[simbolo] + (rev ? "R" : "A"), x, 0.6f, 1.6f, 1.4f, rev);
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
        else { bc.size = new Vector2(0.9f / g.transform.localScale.x, 0.16f / g.transform.localScale.y); }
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

    // ================================================================== construcción
    void ConstruirNivel3()
    {
        FondoPanel(0, "esc_n3g_a_gris", "esc_n3g_a_color", "esc_n3g_r", 0.78f, 0.70f, false);
        FondoPanel(1, "esc_n3g_a_gris", "esc_n3g_a_color", "esc_n3g_r", 0.78f, 0.70f, true);
        FondoPanel(2, "esc_n3o_a_gris", "esc_n3o_a_color", "esc_n3o_r", 0.72f, 0.72f, false);

        // ---------- huecos
        huecosA.Add(new Vector2(8.0f, 11.6f)); huecosA.Add(new Vector2(44.0f, 47.6f)); huecosA.Add(new Vector2(Cx + 23.0f, Cx + 26.2f));
        huecosR.Add(new Vector2(20.0f, 23.6f)); huecosR.Add(new Vector2(50.0f, 53.6f)); huecosR.Add(new Vector2(Cx + 23.0f, Cx + 26.2f));

        // ---------- parte A: puentes vivos entre mundos
        Interruptor anclaG1 = NuevoAnclaje(0, 5.5f, Arte.Ocre);
        Interruptor anclaG2 = NuevoAnclaje(1, 41.5f, Arte.Ocre);
        ZonaAlzar alzaH1 = NuevaZonaAlzar("AlzarH1", 17.5f, false);
        ZonaAlzar alzaH2 = NuevaZonaAlzar("AlzarH2", 48.8f, false);
        Obj("Puente/nicho_silueta", 17.5f, 0f, 2.7f, 2, false);
        Obj("Puente/nicho_silueta", 48.8f, 0f, 2.7f, 2, false);
        PasoMagico puenteG1 = NuevoPuente("PuenteG1", 8.0f, 11.6f, false, PuenteCristal);
        PasoMagico puenteG2 = NuevoPuente("PuenteG2", 44.0f, 47.6f, false, PuenteCristal);
        PasoMagico platH1 = NuevoPuente("PlataformaH1", 20.0f, 23.6f, true, PlataformaPigmento);
        PasoMagico platH2 = NuevoPuente("PlataformaH2", 50.0f, 53.6f, true, PlataformaPigmento);

        // ---------- eco del color
        eco = new EcoColor(intentosEco++);
        for (int s = 0; s < 3; s++) { pedA[s] = NuevoPedestal(s, pedXA[s], false); pedR[s] = NuevoPedestal(s, pedXR[s], true); }
        barreraA = NuevaRaiz("BarreraEcoA", 42.0f, false, "Trampas/zarzas_roca");
        barreraR = NuevaRaiz("BarreraEcoR", 43.0f, true, "Trampas/zarzas_roca");
        ecoInicio = Time.time; ecoPaso = -1;
        EventManager.Subscribe<CardSent>(AlOirTarjetaEco);

        // ---------- parte B: la cueva del Ojo
        ConstruirOjo();

        // ---------- enemigos, trampas y hongos
        NuevoEnemigo(TipoEnemigo.Escarabajo, "Enemigos/escarabajo_idle", 12.0f, 18.0f, 0f, true, 0.7f);
        NuevoEnemigo(TipoEnemigo.Polilla, "Enemigos/polilla_vuela", 26.0f, 34.0f, 1.6f, false, 0.9f);
        NuevoEnemigo(TipoEnemigo.Erizo, "Enemigos/erizo_electrico", 38.5f, 38.5f, 0f, false, 0.8f);
        NuevoEnemigo(TipoEnemigo.Escarabajo, "Enemigos/escarabajo_idle", 54.0f, 57.0f, 0f, false, 0.7f);
        NuevoEnemigo(TipoEnemigo.Polilla, "Enemigos/polilla_vuela", Cx + 3.0f, Cx + 10.0f, 1.7f, true, 0.9f);
        NuevoEnemigo(TipoEnemigo.Erizo, "Enemigos/erizo_electrico", 27.5f, 27.5f, 0f, true, 0.8f);
        NuevaTinta("Objetos/charco_tinta", 46.5f, 1.0f, true);
        NuevaTinta("Trampas/zarzas_roca", 40.0f, 1.2f, false, 1.2f);
        NuevaTinta("Objetos/charco_tinta", Cx + 13.0f, 1.0f, true);
        GameObject goteoR = Zona("GoteoR", Cx + 18.0f, 4f, 0.5f, 0.6f, true);
        GoteoTinta gtr = goteoR.AddComponent<GoteoTinta>(); gtr.yTecho = 5f; gtr.ySuelo = 0.4f; gtr.periodo = 3f;
        gtr.gota = Obj("Trampas/goteo_tinta", 0f, 0f, 0.6f, 8, true, 0.5f); gtr.gota.transform.SetParent(goteoR.transform, false); gtr.gota.transform.localPosition = Vector3.zero;
        GameObject goteoA = Zona("GoteoA", Cx + 14.0f, 4f, 0.5f, 0.6f, false);
        GoteoTinta gta = goteoA.AddComponent<GoteoTinta>(); gta.yTecho = 5f; gta.ySuelo = 0.4f; gta.periodo = 2.6f; gta.fase = 1.1f;
        gta.gota = Obj("Trampas/goteo_tinta", 0f, 0f, 0.6f, 8, false, 0.5f); gta.gota.transform.SetParent(goteoA.transform, false); gta.gota.transform.localPosition = Vector3.zero;
        NuevoHongo(EstadoHongo.Gigante, 10.0f, true);
        NuevoHongo(EstadoHongo.Dorado, 36.5f, true);
        NuevoHongo(EstadoHongo.Lento, 56.0f, false);
        NuevoHongo(EstadoHongo.Gigante, Cx + 4.0f, true);

        // ---------- sellos: Flor (Anverso) y Mancha (Reverso)
        NuevoSello(4, 36.5f, 0.8f, false);
        NuevoSello(5, Cx + 16.0f, 0.8f, true);

        // ---------- pistas
        NuevaPista(0, 1.5f, "El Ojo y el Guardián nos esperan al fondo. Aquí empieza el eco del color: Lumo ancla (Enter) para tender el puente de Numa.");
        NuevaPista(0, 15.0f, "Mantén F junto a la silueta: Numa alza una plataforma para que Lumo cruce el hueco de su mundo.");
        NuevaPista(0, 28.0f, "Eco del color: quien ve los símbolos los dice con tarjetas; el otro los pulsa en orden (Numa con F, Lumo con Enter).");
        NuevaPista(0, Cx + 1.0f, "El Ojo parpadea. Lumo gira el prisma con la polea; Numa gira los espejos con C y triplica el haz con F.");

        // ---------- fantasmitas: acechan los pedestales y los espejos del Reverso
        List<ISabotageable> objetivos = new List<ISabotageable>();
        for (int s = 0; s < 3; s++) { objetivos.Add(pedR[s]); objetivos.Add(espejosR[s]); }
        CrearFantasmasExtra(3, 26f, 80f, objetivos);

        // ---------- compañero del modo individual
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = 20.0f, abierta = () => platH1.Abierto });
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = 43.0f, abierta = () => barreraR.Abierto });
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = 50.0f, abierta = () => platH2.Abierto });
        ayudanteLumo.compuertas.Add(new AyudanteNiveles.Compuerta { x = Cx + 23.0f, abierta = () => guardian.Despierto });
        ayudanteLumo.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = 5.5f, personaDesde = 5.0f, personaHasta = 12.2f, mantener = AnclarCompanero });
        ayudanteLumo.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = 41.5f, personaDesde = 40.0f, personaHasta = 48.2f, mantener = AnclarCompanero, listo = () => eco.Terminado });

        ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = 8.0f, abierta = () => puenteG1.Abierto });
        ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = 42.0f, abierta = () => barreraA.Abierto });
        ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = 44.0f, abierta = () => puenteG2.Abierto });
        ayudanteNuma.compuertas.Add(new AyudanteNiveles.Compuerta { x = Cx + 23.0f, abierta = () => guardian.Despierto });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = 17.5f, personaDesde = 15.0f, personaHasta = 24.4f, mantener = AlzarCompanero(alzaH1) });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion { xCompanero = 48.8f, personaDesde = 47.0f, personaHasta = 54.4f, mantener = AlzarCompanero(alzaH2) });
        ayudanteNuma.estaciones.Add(new AyudanteNiveles.Estacion
        {
            xCompanero = Cx + 8.0f, personaDesde = Cx, personaHasta = 200f, mantener = AlzarCompanero(prisma.nichoTriple),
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
            float ecoP = eco.Terminado ? 0.5f : (eco.Ronda + (eco.Avance > 0 ? 0.5f : 0f)) / 6f;
            progresoColor = ecoP + (guardian != null ? guardian.CargaTotal * 0.3f + (guardian.Despierto ? 0.2f : 0f) : 0f);
        };
    }

    // ---------------------------------------------------------------- la cueva del Ojo
    void ConstruirOjo()
    {
        Vector2 posOjo = new Vector2(Cx + 5.5f, 4.6f), posPrisma = new Vector2(Cx + 11.5f, 2.4f);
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
        if (o0 != null) { osr.sprite = o0; float k = 1.6f / o0.bounds.size.y; dib.transform.localScale = new Vector3(k, k, 1f); }

        // prisma: Lumo cicla su ángulo (polea) y Numa triplica el haz (nicho)
        Interruptor polea = NuevoAnclaje(2, Cx + 7.5f, Arte.Menta);
        ZonaAlzar nicho = NuevaZonaAlzar("NichoPrisma", Cx + 8.0f, false, 2.0f);
        Obj("Puente/nicho_silueta", Cx + 8.0f, 0f, 2.7f, 2, false);
        SpriteRenderer psr = Obj("Nivel3/prisma_engranaje", posPrisma.x, posPrisma.y, 1.3f, 6, true, 0.5f);
        CircleCollider2D pcc = psr.gameObject.AddComponent<CircleCollider2D>();
        pcc.radius = 0.4f / Mathf.Max(0.01f, psr.transform.localScale.x);
        prisma = psr.gameObject.AddComponent<PrismaOptico>();
        prisma.polea = polea; prisma.nichoTriple = nicho; prisma.direccionBase = 0f; prisma.indiceInicial = 0;

        // runas (objetivo) y espejos: los ángulos de solución salen de la geometría del haz con el prisma en +35° y el haz triple
        Vector2[] posEsp = { new Vector2(Cx + 12.77f, 4.9f), new Vector2(Cx + 14.37f, 4.41f), new Vector2(Cx + 16.46f, 3.01f) };
        float[] ang = { 35f + 28f, 35f, 35f - 28f };                       // salidas del prisma (centro +35°, ±28°)
        Vector2[] posRuna = { new Vector2(Cx + 22.0f, 5.6f), new Vector2(Cx + 22.0f, 4.1f), new Vector2(Cx + 22.0f, 2.3f) };
        string[] arteRuna = { "Nivel3/runa_espiral", "Nivel3/runa_gancho", "Nivel3/runa_rombo_ojo" };
        CardSymbol[] simb = { CardSymbol.Espiral, CardSymbol.Estrella, CardSymbol.Circulo };
        float[] twinX = { Cx + 13.0f, Cx + 16.5f, Cx + 20.0f };
        ReceptorRunaOrigami[] runas = new ReceptorRunaOrigami[3];
        for (int i = 0; i < 3; i++)
        {
            runas[i] = NuevaRuna(i, arteRuna[i], posRuna[i]);
            float r = ang[i] * Mathf.Deg2Rad;
            float sol = AnguloEspejo(new Vector2(Mathf.Cos(r), Mathf.Sin(r)), posRuna[i] - posEsp[i]);
            float ini = sol + 45f * (1 + (i % 3));                      // 1, 2 o 3 giros de 45° desde la solución
            espejosR[i] = NuevoEspejo(i, false, posEsp[i], ini, sol, simb[i]);
            espejosA[i] = NuevoEspejo(i, true, new Vector2(twinX[i], 1.0f), ini, sol, simb[i]);
            espejosR[i].gemelo = espejosA[i]; espejosA[i].gemelo = espejosR[i];
        }

        // Guardián y salidas (aparecen al despertar)
        SpriteRenderer gsr = Obj("Nivel3/guardian_dormido", Cx + 19.2f, 0f, 3.4f, 4, true);
        guardian = gsr.gameObject.AddComponent<GuardianOrigamiPuzzle>();
        guardian.runasRequeridas = runas;
        guardian.dibujo = gsr;
        guardian.dormido = Arte.Spr("Nivel3/guardian_dormido");
        guardian.despierto = Arte.Spr("Nivel3/guardian_despierto");
        PuenteAcordeonPuzzle paA = NuevoAcordeon("AcordeonA", Cx + 23.0f, Cx + 26.2f, false, null, null);
        PuenteAcordeonPuzzle paR = NuevoAcordeon("AcordeonR", Cx + 23.0f, Cx + 26.2f, true, null, null);
        guardian.puente = paR;
        guardianPuenteA = paA;
        metaA = NuevaMeta("PuertaRunica", Cx + 27.7f, false, 0, "Objetos/arco_portal", 3.2f);
        metaR = NuevaMeta("PortalVortice", Cx + 27.7f, true, 1, "Objetos/arco_portal", 3.2f);
        guardian.puertaRunica = metaA.gameObject;
        guardian.portalVortice = metaR.gameObject;
    }

    PuenteAcordeonPuzzle guardianPuenteA;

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
        switch (r)
        {
            case EcoColor.Resultado.Falla:
                Aviso("El eco se rompe: empiecen la secuencia otra vez (sin castigo).");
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
        a.tareas.Enqueue(new AyudanteNiveles.Tarea { x = pulsa == 0 ? pedXA[c.carta] : pedXR[c.carta], alLlegar = ped.Pulsar, espera = 0.35f });
    }

    void ActualizarEco()
    {
        if (eco == null || eco.Terminado) return;
        float lx = lumo.transform.position.x - OFS, nx = numa.transform.position.x;
        bool cerca = (lx > 27f && lx < 41f) || (nx > 27f && nx < 41f);
        for (int s = 0; s < 3; s++) { pedR[s].sabotajePosible = cerca; pedA[s].sabotajePosible = false; }
        if (!cerca) { ecoInicio = Time.time + 0.5f; ecoPaso = -1; return; }

        int largo = eco.Secuencia.Length;
        float t = Time.time - ecoInicio;
        if (t < 0f) return;
        float u = Mathf.Repeat(t, largo * 0.9f + 3.2f);
        int paso = u < largo * 0.9f ? Mathf.FloorToInt(u / 0.9f) : -1;
        if (paso != ecoPaso)
        {
            ecoPaso = paso;
            if (paso >= 0)
            {
                int simbolo = eco.Secuencia[paso];
                int ve = eco.Invertida ? 0 : 1;
                (ve == 1 ? pedR : pedA)[simbolo].Iluminar(0.6f);
                if (modoSolo && jugadorSolo != ve) Enviar(ve, simbolo);       // el compañero que ve la secuencia la dice con tarjetas
            }
        }
    }

    // ---------------------------------------------------------------- cueva: ayuda del compañero
    void ActualizarCueva()
    {
        if (guardian != null && guardian.Despierto && guardianPuenteA != null && !guardianPuenteA.Bloqueado) guardianPuenteA.Bloquear();
        if (!modoSolo || guardian == null || guardian.Despierto) return;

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
            float x = Cx + 7.5f;
            ayudanteLumo.tareas.Enqueue(new AyudanteNiveles.Tarea { x = x, alLlegar = () => AnclarCompanero(lumo, true), espera = 0.5f });
            ayudanteLumo.tareas.Enqueue(new AyudanteNiveles.Tarea { x = x, alLlegar = () => AnclarCompanero(lumo, false), espera = 0.3f });
            proximaCorreccion = Time.time + 1.5f;
        }
    }
}
