using System;
using System.Collections.Generic;
using UnityEngine;
using ElReverso.Gameplay;

// Ayudas de los sellos (GDD 3.6.2): cada sello da una comodidad desde que se recoge, sin cambiar lo que hay que resolver.
//   Hoja: el siguiente paso, escrito en el diario · Estrella: el protocolo de las tarjetas · Gota: atlas de siluetas
//   Espiral: la cola guarda 5 tarjetas (MaxCola) · Flor: cuaderno de secuencias · Mancha: el eco se repite sin pausa larga
public partial class PrototipoNivel1
{
    static readonly string[] TituloAyuda = { "Pista de ruta", "Protocolo", "Siluetas", "Historial", "Secuencias", "Eco gratuito" };
    static readonly int[] CartasProtocolo = { (int)CardSymbol.Estrella, (int)CardSymbol.Listo, (int)CardSymbol.Espera, (int)CardSymbol.Avanza };
    static readonly string[] PasosProtocolo = { "Pedir", "Confirmar", "Esperar", "Avisar" };

    readonly List<int> ecoAnotado = new List<int>();          // símbolos del eco vistos en la ronda actual
    int ecoAnotadoRonda = -1;
    readonly int[] atlasMarcas = new int[2];                  // siluetas encontradas: altas (Numa) y bajas (Lumo)
    GUIStyle estAyuda, estAyudaTit, estAyudaPie;

    bool TieneSello(int id) { return sellos[id] || (id < 2 ? recogido[id] : sellosExtra[id]); }

    void VaciarAyudas()
    {
        ecoAnotado.Clear(); ecoAnotadoRonda = -1;
        Array.Clear(atlasMarcas, 0, atlasMarcas.Length);
    }

    // ---------------------------------------------------------------- Hoja: qué toca hacer ahora
    string PistaRuta()
    {
        if (nivelActual > 1) return ObjetivoActual(modoSolo ? jugadorSolo : 0);
        if (!puertaDibujadaVista) return "Numa pide el símbolo de su hueco y Lumo se ancla en él.";
        if (!PuenteCirculoHecho) return "Lumo se ancla en el círculo hasta reparar el puente.";
        return "Numa envía Avanza y cada uno va a su puerta.";
    }

    // ---------------------------------------------------------------- Flor y Gota: lo que se va anotando
    void AnotarEco(int ronda, int paso, int simbolo)
    {
        if (ronda != ecoAnotadoRonda) { ecoAnotadoRonda = ronda; ecoAnotado.Clear(); }
        if (paso == ecoAnotado.Count) ecoAnotado.Add(simbolo);
    }

    void AnotarMarca(MarcaSilueta m) { atlasMarcas[m.tipo == TipoMarca.Alta ? 0 : 1]++; }

    // ---------------------------------------------------------------- el diario enseña las ayudas ganadas
    void DibujarAyudasDiario(float s, bool[] vistos)
    {
        int n = Diario.Coleccion(vistos);
        if (n == 0) return;
        if (estAyuda == null)
        {
            estAyuda = new GUIStyle(estPag) { alignment = TextAnchor.MiddleCenter, wordWrap = true, clipping = TextClipping.Overflow };
            estAyudaPie = new GUIStyle(estAyuda) { wordWrap = false };
            estAyudaTit = new GUIStyle(estPagTit) { alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow };
        }
        float alto = 118f * s, hueco = 12f * s, y = Screen.height - alto - 14f * s;
        float ancho = Mathf.Min(300f * s, (Screen.width - 40f * s - hueco * (n - 1)) / n);
        float letra = s * Mathf.Clamp(ancho / (250f * s), 0.7f, 1f);           // con muchos sellos, letra un poco más pequeña
        estAyuda.fontSize = Mathf.RoundToInt(16f * letra); estAyudaTit.fontSize = Mathf.RoundToInt(19f * letra);
        estAyudaPie.fontSize = Mathf.RoundToInt(13.5f * letra);
        float x = (Screen.width - ancho * n - hueco * (n - 1)) * 0.5f;
        for (int i = 0; i < vistos.Length; i++)
        {
            if (!vistos[i]) continue;
            Rect r = new Rect(x, y, ancho, alto);
            x += ancho + hueco;
            Estilo.Pergamino(r, s);
            GUI.DrawTexture(new Rect(r.x + 16f * s, r.y + 10f * s, 34f * s, 34f * s), Arte.Tex("sello_" + i), ScaleMode.ScaleToFit, true);
            GUI.Label(new Rect(r.x + 56f * s, r.y + 10f * s, r.width - 66f * s, 34f * s), TituloAyuda[i], estAyudaTit);
            ContenidoAyuda(i, new Rect(r.x + 16f * s, r.y + 46f * s, r.width - 32f * s, 62f * s), s);
        }
    }

    void ContenidoAyuda(int i, Rect r, float s)
    {
        if (i == 0) GUI.Label(r, PistaRuta(), estAyuda);
        else if (i == 1)
        {
            int activo = Mathf.FloorToInt(Time.unscaledTime / 1.1f) % 4;       // se enciende un paso tras otro
            float w = r.width / 4f;
            for (int k = 0; k < 4; k++)
                Carta(CartasProtocolo[k], new Rect(r.x + w * k, r.y, w, r.height), PasosProtocolo[k], k == activo ? 1f : 0.5f, s);
        }
        else if (i == 2)
        {
            if (atlasMarcas[0] + atlasMarcas[1] == 0) { GUI.Label(r, "Aquí se guardarán las siluetas que activen.", estAyuda); return; }
            GUI.Label(r, "Altas (" + atlasMarcas[0] + "): Numa se alza\nBajas (" + atlasMarcas[1] + "): Lumo se ancla", estAyuda);
        }
        else if (i == 3) GUI.Label(r, "Se guardan las últimas 5 tarjetas recibidas.", estAyuda);
        else if (i == 4)
        {
            if (ecoAnotado.Count == 0) { GUI.Label(r, "Aquí se anotarán los símbolos del eco.", estAyuda); return; }
            float w = Mathf.Min(r.width / ecoAnotado.Count, 70f * s), x0 = r.center.x - w * ecoAnotado.Count * 0.5f;
            for (int k = 0; k < ecoAnotado.Count; k++) Carta(ecoAnotado[k], new Rect(x0 + w * k, r.y, w, r.height), (k + 1).ToString(), 1f, s);
        }
        else GUI.Label(r, "El eco se repite enseguida, las veces que haga falta.", estAyuda);
    }

    void Carta(int id, Rect r, string pie, float alfa, float s)
    {
        GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, r.height - 20f * s), Arte.Tex("carta_" + id), ScaleMode.ScaleToFit, true);
        GUI.Label(new Rect(r.x, r.yMax - 20f * s, r.width, 20f * s), pie, estAyudaPie);
        GUI.color = Color.white;
    }
}
