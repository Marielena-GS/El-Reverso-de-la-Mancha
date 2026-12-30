using UnityEngine;
using ElReverso.Red;

// Sala de espera. Numa se para en el círculo dorado (Anverso) y Lumo en el turquesa (Reverso).
// Paso 3, después de la bienvenida y la ayuda:
//   ¿1 o 2 jugadores?  ─ 1 jugador: eliges tu personaje y el compañero mágico aparece en el otro círculo.
//                      └ 2 jugadores: eliges personaje y creas una sala (el otro le queda a tu compañero), o te unes
//                        con un código y recibes el que está libre. El otro llega "por red" (por ahora lo simula
//                        SalaRed). Arriba a la derecha, micrófono y chat.
// Tab vuelve a elegir el modo. El estado vive en SalaRed; aquí se dibuja y se leen las teclas.
public partial class PrototipoNivel1
{
    const string FondoSala = "Sala/sala_fondo";
    // centro de cada círculo mágico del dibujo (fracción de la pantalla): ahí se paran los personajes
    static readonly Vector2 CirculoNuma = new Vector2(0.285f, 0.820f), CirculoLumo = new Vector2(0.715f, 0.815f);
    const float AltoPersonajeSala = 0.2f;            // alto de Numa y Lumo, en fracción de la pantalla
    static readonly string[] NombreSala = { "Numa", "Lumo" };

    enum EstadoSala { Modo, Personaje, Solo, Pareja }
    EstadoSala EstadoActualSala
    {
        get
        {
            if (SalaRed.Modo == ModoSala.SinElegir) return EstadoSala.Modo;
            if (!SalaRed.PersonajeElegido) return EstadoSala.Personaje;
            return SalaRed.Modo == ModoSala.Pareja ? EstadoSala.Pareja : EstadoSala.Solo;
        }
    }
    // En pareja, hasta crear la sala o unirse a una se puede cambiar de personaje (clic en su círculo o ← →).
    static bool PuedeCambiarPersonaje { get { return SalaRed.Modo == ModoSala.Pareja && SalaRed.PersonajeElegido && !SalaRed.EnSala; } }
    int eleccionSala;                                 // resaltado: modo (0 = 1 jugador, 1 = 2) o personaje (0 Numa, 1 Lumo)
    int clicSala = -1;                                // opción pulsada con el ratón (se lee en Update)
    float tEstadoSala, tGiroSala = -10f, tRevelaSala = -10f;   // tRevela: cuando las siluetas se vuelven personajes
    readonly float[] tLlegaSala = { -10f, -10f };     // cuándo entró caminando cada personaje
    Vector2 ratonSala;

    // zonas de escritura de cada pieza, en fracción de su imagen
    static readonly Rect CampoCodigoSala = new Rect(0.344f, 0.241f, 0.472f, 0.518f);
    static readonly Rect BotonCopiar = new Rect(0.842f, 0.342f, 0.074f, 0.317f);
    static readonly Rect CampoUnirse = new Rect(0.480f, 0.253f, 0.467f, 0.434f);
    static readonly Rect ChatMensajes = new Rect(0.129f, 0.287f, 0.731f, 0.483f);
    static readonly Rect ChatEscribir = new Rect(0.206f, 0.836f, 0.574f, 0.061f);
    static readonly Rect ChatMicro = new Rect(0.113f, 0.828f, 0.062f, 0.077f);
    static readonly Rect ChatEnviar = new Rect(0.802f, 0.812f, 0.102f, 0.103f);

    enum Campo { Ninguno, Codigo, Mensaje }
    Campo campo;
    string codigoEscrito = "", mensajeEscrito = "";
    bool chatAbierto, micFijo, avisoVoz;
    int scrollChat;                                   // mensajes ocultos por abajo (rueda del ratón)
    float tChat, tCodigo = -10f, tCopiado = -10f;
    GUIStyle estChat, estCodigo;

    bool EscribiendoEnSala { get { return fase == Fase.Sala && campo != Campo.Ninguno; } }

    // ---- lógica (Update). Devuelve true si el teclado está ocupado escribiendo.
    bool ActualizarSalaRed()
    {
        SalaRed.Actualizar();
        bool pareja = SalaRed.Modo == ModoSala.Pareja;
        bool hablar = pareja && (micFijo || (!EscribiendoEnSala && Entrada.HablarMantiene()));
        if (hablar != SalaRed.Hablando)
        {
            if (!SalaRed.Microfono(hablar)) { micFijo = false; if (!avisoVoz) { avisoVoz = true; Aviso("No se encontró ningún micrófono conectado."); } }
            else if (hablar && !avisoVoz) { avisoVoz = true; Aviso("Micrófono abierto: las ondas siguen tu voz. Viajará a tu compañero cuando haya red."); }
        }
        if (EscribiendoEnSala) return true;           // Enter, Esc y las letras se leen en OnGUI
        if (pareja && pasoSala == 3 && Entrada.Chat()) AlternarChat();
        return false;
    }

    // Paso 3: elegir modo y personaje. Devuelve true si la tecla se usó aquí (Enter solo comienza con la sala lista).
    bool ActualizarEleccionSala()
    {
        int clic = clicSala;
        clicSala = -1;
        if (clic == 2 && SalaRed.Lista) { EmpezarNivel1(); return true; }
        if (SalaRed.Modo != ModoSala.SinElegir && Entrada.AlternarSolo()) { VolverAElegirModo(); return true; }
        EstadoSala e = EstadoActualSala;
        if (e == EstadoSala.Modo || e == EstadoSala.Personaje)
        {
            int g = Entrada.Girar(0) + Entrada.Girar(1);
            if (g != 0 && eleccionSala != (g < 0 ? 0 : 1)) { eleccionSala = g < 0 ? 0 : 1; tGiroSala = Time.unscaledTime; AudioManager.Efecto("mensaje"); }
            if (clic >= 0) eleccionSala = clic;
            if (clic >= 0 || Entrada.Avanzar()) ConfirmarEleccionSala(e);
            return true;
        }
        if (PuedeCambiarPersonaje)
        {
            int g = Entrada.Girar(0) + Entrada.Girar(1), k = clic == 0 || clic == 1 ? clic : g != 0 ? (g < 0 ? 0 : 1) : SalaRed.MiPersonaje;
            if (k != SalaRed.MiPersonaje) { TomarPersonaje(k); return true; }
        }
        if (SalaRed.Lista) return false;
        if (Entrada.Avanzar()) Aviso(SalaRed.EnSala ? "Esperando a " + SalaRed.Companero + "…" : "Crea una sala o escribe el código de tu compañero.");
        return true;
    }

    void ConfirmarEleccionSala(EstadoSala e)
    {
        tEstadoSala = Time.unscaledTime;
        if (e == EstadoSala.Modo)
        {
            SalaRed.ElegirModo(eleccionSala == 0 ? ModoSala.Solo : ModoSala.Pareja);
            tRevelaSala = Time.unscaledTime;
            AudioManager.Efecto("mensaje");
            eleccionSala = 0;
            return;
        }
        if (SalaRed.Modo == ModoSala.Pareja) { TomarPersonaje(eleccionSala); return; }
        SalaRed.JugarSolo(eleccionSala);
        tLlegaSala[eleccionSala] = Time.unscaledTime;
        AudioManager.Efecto("recogerSello");
    }

    // 2 jugadores: este personaje es mío; el otro le queda al compañero.
    void TomarPersonaje(int k)
    {
        SalaRed.ElegirPersonaje(k);
        tLlegaSala[k] = Time.unscaledTime;
        AudioManager.Efecto("recogerSello");
        Aviso("Tú serás " + SalaRed.Yo + "; " + SalaRed.Companero + " le queda a tu compañero.");
    }

    void VolverAElegirModo()
    {
        SalirDeSalaRed();
        SalaRed.ElegirModo(ModoSala.SinElegir);
        eleccionSala = 0;
        tEstadoSala = Time.unscaledTime;
        AudioManager.Efecto("mensaje");
    }

    void AlternarChat()
    {
        chatAbierto = !chatAbierto;
        tChat = Time.unscaledTime;
        scrollChat = 0;
        if (!chatAbierto && campo == Campo.Mensaje) campo = Campo.Ninguno;
        AudioManager.Efecto("mensaje");
    }

    void SalirDeSalaRed() { campo = Campo.Ninguno; chatAbierto = false; micFijo = false; SalaRed.Microfono(false); }

    // ---- teclado de los campos de texto (OnGUI)
    void EscrituraSala()
    {
        Event ev = Event.current;
        if (campo == Campo.Ninguno || ev.type != EventType.KeyDown) return;
        if (ev.keyCode == KeyCode.Escape) { campo = Campo.Ninguno; ev.Use(); return; }
        if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter) { Confirmar(); ev.Use(); return; }
        string t = campo == Campo.Codigo ? codigoEscrito : mensajeEscrito;
        if (ev.keyCode == KeyCode.Backspace) { if (t.Length > 0) t = t.Substring(0, t.Length - 1); }
        else if (ev.character != '\0' && !char.IsControl(ev.character)) t += ev.character;
        else return;
        if (campo == Campo.Codigo) codigoEscrito = SalaRed.Normalizar(t);
        else mensajeEscrito = t.Length > SalaRed.LargoMensaje ? t.Substring(0, SalaRed.LargoMensaje) : t;
        ev.Use();
    }

    void Confirmar()
    {
        if (campo == Campo.Codigo) Unirse();
        else if (campo == Campo.Mensaje && mensajeEscrito.Trim().Length > 0)
        {
            SalaRed.Enviar(mensajeEscrito);
            mensajeEscrito = "";
            scrollChat = 0;
            AudioManager.Efecto("mensaje");
        }
    }

    void Unirse()
    {
        campo = Campo.Ninguno;
        if (SalaRed.Unirse(codigoEscrito)) { tCodigo = tLlegaSala[SalaRed.MiPersonaje] = Time.unscaledTime; AudioManager.Efecto("recogerSello"); Aviso("¡Entraste a la sala! " + SalaRed.Companero + " te espera: tú serás " + SalaRed.Yo + "."); }
        else Aviso("El código tiene " + SalaRed.LargoCodigo + " letras o números.");
    }

    void CrearSala()
    {
        bool nueva = !SalaRed.EnSala;
        SalaRed.CrearSala();
        if (nueva) { tCodigo = Time.unscaledTime; AudioManager.Efecto("recogerSello"); }
        Aviso("Código de sala: " + SalaRed.Codigo);
    }

    void Copiar(string texto, string aviso)
    {
        GUIUtility.systemCopyBuffer = texto;
        tCopiado = Time.unscaledTime;
        AudioManager.Efecto("mensaje");
        Aviso(aviso);
    }

    // ---- dibujo
    bool PresenteEnSala(int k)
    {
        if (SalaRed.Modo == ModoSala.Solo) return SalaRed.PersonajeElegido;
        if (SalaRed.Modo != ModoSala.Pareja) return false;
        return k == SalaRed.MiPersonaje ? SalaRed.PersonajeElegido : SalaRed.CompaneroEnSala;
    }

    // Numa y Lumo en sus círculos. Antes de elegir el modo solo se adivinan: una silueta de tinta con destellos que
    // titilan; al elegirlo, la silueta se llena de color con un brillo. Quien juega entra caminando; el compañero (persona
    // o mágico) aparece en un remolino de luz. Al elegir personaje, el resaltado crece y celebra. Quien habla suelta ondas de voz.
    void PersonajesSala(Rect img, float s)
    {
        float T = Time.unscaledTime, mov = reducirMov ? 0.2f : 1f;
        EstadoSala est = EstadoActualSala;
        Event ev = Event.current;
        float silueta = pasoSala < 3 || est == EstadoSala.Modo ? 1f : 1f - Estilo.Suave((T - tRevelaSala) / 0.8f);
        for (int k = 0; k < 2; k++)
        {
            Vector2 pie = k == 0 ? CirculoNuma : CirculoLumo;
            Vector2 p = new Vector2(img.x + img.width * pie.x, img.y + img.height * pie.y);
            Color acento = k == 0 ? Estilo.Oro : Arte.Menta;
            bool presente = PresenteEnSala(k);
            bool yo = presente && k == SalaRed.MiPersonaje;
            bool eligiendo = est == EstadoSala.Personaje;
            bool resaltado = eligiendo && eleccionSala == k;
            float h = img.height * AltoPersonajeSala;
            Rect zona = new Rect(p.x - h * 0.45f, p.y - h, h * 0.9f, h * 1.1f);
            bool encima = zona.Contains(ev.mousePosition);
            if (eligiendo && encima && ev.type == EventType.Repaint && ev.mousePosition != ratonSala && eleccionSala != k) { eleccionSala = k; tGiroSala = T; }
            if ((eligiendo || PuedeCambiarPersonaje) && encima && ev.type == EventType.MouseDown && ev.button == 0) { clicSala = k; ev.Use(); }

            // el círculo respira: más luz si alguien está en él o si se está eligiendo
            float luz = presente ? 0.55f : resaltado ? 0.75f : eligiendo ? 0.3f : 0.18f;
            float late = 0.8f + 0.2f * Mathf.Sin(T * 2.4f + k * 2f);
            GUI.color = new Color(acento.r, acento.g, acento.b, luz * late * 0.6f);
            GUI.DrawTexture(new Rect(p.x - img.width * 0.13f, p.y - img.height * 0.075f, img.width * 0.26f, img.height * 0.15f), Arte.BrilloSuave, ScaleMode.StretchToFill, true);

            // entrada: caminando (quien juega) o en un remolino (el compañero)
            float desde = yo ? tLlegaSala[k] : SalaRed.CompaneroDesde + (SalaRed.Modo == ModoSala.Solo ? 0.7f : 0f);
            float u = presente ? (T - desde) : 99f;
            float alfa = 1f, escala = 1f, dx = 0f, salto = 0f;
            string pose = k == 0 ? "Personajes/numa_idle" : "Personajes/lumo_idle";
            bool mira = k == 1;                                   // Lumo mira hacia el centro
            if (!presente)
            {
                if (resaltado) pose = k == 0 ? "Personajes/numa_celebra" : "Personajes/lumo_celebra";
            }
            else if (yo && u < 0.9f)
            {
                float e = Estilo.Suave(u / 0.9f);
                dx = (1f - e) * (k == 0 ? -0.17f : 0.17f) * img.width;
                salto = Mathf.Abs(Mathf.Sin(u / 0.9f * Mathf.PI * 3f)) * 16f * s * (1f - e);
                pose = k == 0 ? "Personajes/numa_corre" : "Personajes/lumo_salta";
            }
            else if (!yo && u < 1.1f)
            {
                float e = Estilo.Suave(Mathf.Max(0f, u) / 1.1f);
                alfa = e; escala = 0.55f + 0.45f * e;
                RemolinoSala(p, h, Mathf.Max(0f, u) / 1.1f, acento, s, T);
            }
            else
            {
                float vida = T - desde;
                bool fiesta = vida < 2.6f || encima || Mathf.Repeat(T + k * 4f, 9f) < 1.2f;
                if (fiesta) pose = k == 0 ? "Personajes/numa_celebra" : (vida < 2.6f ? "Personajes/lumo_celebra" : "Personajes/lumo_flota");
            }

            Texture2D t = Arte.Tex(pose);
            if (t == null) continue;
            float hh = h * escala * (resaltado ? 1.06f : 1f), w = hh * t.width / t.height;
            float bote = Mathf.Sin(T * 2.1f + k * 1.7f) * 4f * s * mov;
            Rect r = new Rect(p.x + dx - w / 2f, p.y - hh + bote - salto, w, hh);
            if (silueta > 0f)                                    // algo hay ahí: un resplandor que late
            {
                GUI.color = new Color(acento.r, acento.g, acento.b, 0.4f * silueta * (0.7f + 0.3f * Mathf.Sin(T * 2.5f + k)));
                GUI.DrawTexture(new Rect(r.center.x - r.width, r.center.y - r.height * 0.8f, r.width * 2f, r.height * 1.6f), Arte.BrilloSuave, ScaleMode.StretchToFill, true);
            }
            GUI.color = Color.Lerp(new Color(1f, 1f, 1f, alfa), new Color(0.1f, 0.09f, 0.22f, 0.92f * alfa), silueta);
            if (mira) GUI.DrawTextureWithTexCoords(r, t, new Rect(1f, 0f, -1f, 1f), true);
            else GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
            if (silueta > 0f) DestellosSilueta(r, s, T, silueta, k);
            if (resaltado || (silueta > 0f && silueta < 1f)) ChispasAlrededor(r, s, T, resaltado ? 1f : silueta);

            if (yo && SalaRed.Hablando) OndasVoz(new Vector2(k == 0 ? r.xMax + 4f * s : r.x - 4f * s, r.y + hh * 0.3f), s, T);

            // nombre y estado
            string etiqueta = silueta > 0.5f ? "· · ·" : NombreSala[k];
            if (yo) etiqueta += " · tú";
            else if (presente) etiqueta += SalaRed.Modo == ModoSala.Solo ? " · compañero mágico" : " · conectado";
            else if (PuedeCambiarPersonaje) etiqueta += " · para tu compañero";
            else if (SalaRed.Modo == ModoSala.Pareja && SalaRed.EnSala) etiqueta += " · esperando" + new string('.', 1 + (int)(T * 2f) % 3);
            float ae = presente || eligiendo || PuedeCambiarPersonaje || SalaRed.EnSala ? 1f : 0.6f;
            TituloMagico(new Rect(p.x - 180f * s, r.y - 40f * s, 360f * s, 32f * s), etiqueta, 21f * s, true, ae, TextAnchor.MiddleCenter);   // encima del personaje
        }
        if (ev.type == EventType.Repaint) ratonSala = ev.mousePosition;
    }

    // Remolino de luz con el que aparece el compañero: un anillo que se abre a sus pies y chispas que suben girando.
    void RemolinoSala(Vector2 pie, float alto, float u, Color c, float s, float T)
    {
        Texture2D chispa = Arte.Tex(c == Estilo.Oro ? "destellos" : "lumo_destellos");
        float anillo = Estilo.Suave(u);
        float rw = (60f + 220f * anillo) * s, rh = rw * 0.32f;
        Estilo.Redondeado(new Rect(pie.x - rw / 2f, pie.y - rh / 2f, rw, rh), new Color(c.r, c.g, c.b, 0.9f * (1f - u)), rh / 2f, 3f * s);
        GUI.color = new Color(c.r, c.g, c.b, 0.6f * (1f - u * 0.6f));
        GUI.DrawTexture(new Rect(pie.x - alto * 0.5f, pie.y - alto * 1.1f, alto, alto * 1.2f), Arte.BrilloSuave, ScaleMode.StretchToFill, true);
        if (chispa == null) { GUI.color = Color.white; return; }
        for (int i = 0; i < 10; i++)
        {
            float f = Mathf.Repeat(u * 1.4f + i / 10f, 1f);
            float ang = T * 5f + i * 0.63f;
            Vector2 q = pie + new Vector2(Mathf.Cos(ang) * alto * 0.35f * (1f - f * 0.5f), -alto * 1.1f * f);
            float tam = (12f + 14f * (1f - f)) * s;
            GUI.color = new Color(1f, 1f, 1f, (1f - f) * (1f - u * 0.5f));
            GUI.DrawTexture(new Rect(q.x - tam / 2f, q.y - tam / 2f, tam, tam), chispa, ScaleMode.ScaleToFit, true);
        }
        GUI.color = Color.white;
    }

    // Destellos que titilan sobre la silueta, como si algo mágico estuviera a punto de aparecer.
    void DestellosSilueta(Rect r, float s, float T, float a, int k)
    {
        Texture2D chispa = Arte.Tex(k == 0 ? "destellos" : "lumo_destellos");
        if (chispa == null) return;
        for (int i = 0; i < 4; i++)
        {
            float vida = Mathf.Repeat(T * 0.7f + i * 0.25f + k * 0.13f, 1f);
            int ciclo = Mathf.FloorToInt(T * 0.7f + i * 0.25f + k * 0.13f);
            float hx = Mathf.Repeat(Mathf.Sin(ciclo * 12.9898f + i * 78.233f) * 43758.55f, 1f);
            float hy = Mathf.Repeat(Mathf.Sin(ciclo * 39.346f + i * 11.135f) * 24634.63f, 1f);
            Vector2 c = new Vector2(r.x + r.width * (0.2f + 0.6f * hx), r.y + r.height * (0.15f + 0.65f * hy));
            float tam = (14f + 18f * Mathf.Sin(vida * Mathf.PI)) * s;
            GUI.color = new Color(1f, 1f, 1f, a * Mathf.Sin(vida * Mathf.PI));
            GUI.DrawTexture(new Rect(c.x - tam / 2f, c.y - tam / 2f, tam, tam), chispa, ScaleMode.ScaleToFit, true);
        }
        GUI.color = Color.white;
    }

    void ChispasAlrededor(Rect r, float s, float T, float a)
    {
        Texture2D chispa = Arte.Tex("destellos");
        if (chispa == null) return;
        float mov = reducirMov ? 0.15f : 1f;
        for (int i = 0; i < 6; i++)
        {
            float ang = T * 0.9f * mov + i * Mathf.PI / 3f;
            Vector2 c = r.center + new Vector2(Mathf.Cos(ang) * r.width * 0.62f, Mathf.Sin(ang) * r.height * 0.5f);
            float tam = (16f + 8f * Mathf.Sin(T * 5f + i)) * s;
            GUI.color = new Color(1f, 1f, 1f, 0.9f * a);
            GUI.DrawTexture(new Rect(c.x - tam / 2f, c.y - tam / 2f, tam, tam), chispa, ScaleMode.ScaleToFit, true);
        }
        GUI.color = Color.white;
    }

    // La sala viva: faroles que laten, hojas de papel que el viento lleva por el cielo del Anverso, fantasmitas que
    // pasean por el Reverso, luciérnagas junto a los hongos y chispas que viajan por la cinta de luz entre los círculos.
    void AmbienteSala(Rect img, float s)
    {
        float T = Time.unscaledTime, mov = reducirMov ? 0.15f : 1f;
        float W = img.width, H = img.height;
        Vector2 P(float fx, float fy) { return new Vector2(img.x + W * fx, img.y + H * fy); }

        // faroles del Anverso (los del dibujo): resplandor cálido que late
        Vector2[] faroles = { new Vector2(0.040f, 0.720f), new Vector2(0.083f, 0.685f), new Vector2(0.035f, 0.460f), new Vector2(0.070f, 0.475f),
                              new Vector2(0.100f, 0.475f), new Vector2(0.133f, 0.470f), new Vector2(0.170f, 0.455f) };
        for (int i = 0; i < faroles.Length; i++)
        {
            float d = (i < 2 ? 130f : 60f) * s * (0.92f + 0.08f * Mathf.Sin(T * 3.1f + i * 1.9f));
            Vector2 c = P(faroles[i].x, faroles[i].y);
            GUI.color = new Color(1f, 0.78f, 0.35f, 0.32f + 0.12f * Mathf.Sin(T * 2.3f + i));
            GUI.DrawTexture(new Rect(c.x - d / 2f, c.y - d / 2f, d, d), Arte.BrilloSuave, ScaleMode.StretchToFill, true);
        }

        // hojas de papel que vuelan con el viento (a ráfagas) por el cielo claro
        for (int i = 0; i < 4; i++)
        {
            Texture2D hoja = Arte.Tex("Narrativa/hoja_" + (1 + i % 3));
            if (hoja == null) break;
            float vel = (0.018f + 0.006f * i) * mov;
            float fx = Mathf.Repeat(i * 0.29f + T * vel + 0.02f * Mathf.Sin(T * 0.9f + i), 0.5f) - 0.04f;
            float fy = 0.10f + 0.06f * i + 0.025f * Mathf.Sin(T * 1.3f * mov + i * 2f);
            float tam = (34f + 8f * (i % 2)) * s, giro = Mathf.Sin(T * 1.7f * mov + i) * 35f;
            float canto = 0.35f + 0.65f * Mathf.Abs(Mathf.Cos(T * 2.2f * mov + i));      // aletea: de frente y de canto
            float borde = Mathf.Clamp01(Mathf.Min(fx + 0.04f, 0.46f - fx) / 0.05f);    // aparece y se va suave
            Vector2 c = P(fx, fy);
            Matrix4x4 m = GUI.matrix;
            GUIUtility.RotateAroundPivot(giro, c);
            GUI.color = new Color(1f, 1f, 1f, 0.85f * borde);
            GUI.DrawTexture(new Rect(c.x - tam * canto / 2f, c.y - tam / 2f, tam * canto, tam), hoja, ScaleMode.StretchToFill, true);
            GUI.matrix = m;
        }

        // fantasmitas que cruzan el cielo del Reverso sin parar: entran por un lado, flotan y se desvanecen al otro
        Texture2D fan = Arte.Tex("Enemigos/fantasma_vuela");
        if (fan != null)
            for (int i = 0; i < 3; i++)
            {
                float u = Mathf.Repeat(T * (0.022f + 0.006f * i) * mov + i * 0.37f, 1f);    // 0 → 1, en bucle
                float fx = Mathf.Lerp(0.54f, 1.02f, u), fy = 0.2f + 0.09f * i + 0.025f * Mathf.Sin(T * 1.4f + i * 2f);
                float borde = Mathf.Clamp01(Mathf.Min(u, 1f - u) / 0.12f);
                float hf = (46f + 8f * i) * s, wf = hf * fan.width / fan.height;
                Vector2 c = P(fx, fy);
                GUI.color = new Color(1f, 1f, 1f, 0.9f * borde);
                GUI.DrawTexture(new Rect(c.x - wf / 2f, c.y - hf / 2f, wf, hf), fan, ScaleMode.StretchToFill, true);
            }

        // luciérnagas turquesa junto a los hongos y la cascada
        for (int i = 0; i < 22; i++)
        {
            float fx = 0.56f + 0.42f * Mathf.Repeat(i * 0.618f, 1f) + 0.015f * Mathf.Sin(T * 0.8f * mov + i * 1.3f);
            float fy = 0.38f + 0.58f * Mathf.Repeat(i * 0.377f, 1f) + 0.02f * Mathf.Cos(T * 0.7f * mov + i * 2.1f);
            float brillo = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(T * 1.9f + i * 2.7f)), 3f);
            float d = (10f + 16f * brillo) * s;
            Vector2 c = P(fx, fy);
            GUI.color = new Color(0.55f, 1f, 0.92f, 0.15f + 0.75f * brillo);
            GUI.DrawTexture(new Rect(c.x - d / 2f, c.y - d / 2f, d, d), Arte.BrilloSuave, ScaleMode.StretchToFill, true);
        }

        // chispas que viajan por la cinta de luz de un círculo al otro (doradas en el Anverso, turquesa en el Reverso)
        for (int i = 0; i < 16; i++)
        {
            float u = Mathf.Repeat(T * 0.11f * mov + i / 16f, 1f);
            if (i % 2 == 1) u = 1f - u;
            float fx = Mathf.Lerp(CirculoNuma.x + 0.09f, CirculoLumo.x - 0.09f, u);
            float fy = 0.80f - 0.05f * Mathf.Sin(u * Mathf.PI) + 0.018f * Mathf.Sin(u * Mathf.PI * 4f + i);
            Color c = Color.Lerp(Estilo.Oro, Arte.Menta, u);
            float d = (12f + 6f * Mathf.Sin(T * 4f + i)) * s;
            Vector2 q = P(fx, fy);
            GUI.color = new Color(c.r, c.g, c.b, 0.75f * Mathf.Sin(u * Mathf.PI));
            GUI.DrawTexture(new Rect(q.x - d / 2f, q.y - d / 2f, d, d), Arte.BrilloSuave, ScaleMode.StretchToFill, true);
        }
        GUI.color = Color.white;
    }

    void OndasVoz(Vector2 c, float s, float T)
    {
        for (int i = 0; i < 3; i++)
        {
            float f = Mathf.Repeat(T * 1.2f + i / 3f, 1f);
            float d = (14f + (20f + 50f * SalaRed.NivelVoz) * f) * s;
            Estilo.Redondeado(new Rect(c.x - d / 2f, c.y - d / 2f, d, d), new Color(0.5f, 0.95f, 0.9f, 0.7f * (1f - f)), d / 2f, 2f * s);
        }
    }

    // Todo lo de la sala en red que va encima de la ilustración (menos los personajes).
    void InterfazSalaRed(Rect img, float s, float a)
    {
        EscrituraSala();
        Event ev = Event.current;
        if (ev.type == EventType.MouseDown && ev.button == 0) campo = Campo.Ninguno;   // un clic fuera suelta el campo

        bool pareja = SalaRed.Modo == ModoSala.Pareja;
        if (pareja) IconosSala(img, s);
        if (pasoSala == 3)
        {
            switch (EstadoActualSala)
            {
                case EstadoSala.Modo: PanelModoSala(img, s); break;
                case EstadoSala.Personaje: CartelSala(img, s, "¿Con quién quieres jugar?", pareja ? "Elige a Numa o a Lumo: el otro le queda a tu compañero" : "Pasa por su círculo y haz clic · la magia guiará al otro"); break;
                case EstadoSala.Pareja: BotonesSala(img, s, a); break;
            }
            PieSala(img, s, a);
        }
        if (pareja && chatAbierto) Chat(img, s);
    }

    // ¿1 jugador o 2 jugadores? Un pergamino arriba al centro con las dos opciones.
    void PanelModoSala(Rect img, float s)
    {
        float T = Time.unscaledTime, a = Estilo.Suave((T - tEstadoSala) / 0.4f);
        Event ev = Event.current;
        float w = Mathf.Min(img.width * 0.46f, 560f * s), h = 236f * s;
        Rect r = new Rect(img.center.x - w / 2f, img.y + 18f * s - (1f - a) * 20f * s, w, h);
        Estilo.Pergamino(r, s, a);
        estTituloSala.fontSize = Mathf.RoundToInt(30f * s);
        Txt(new Rect(r.x, r.y + 14f * s, r.width, 40f * s), "¿Cómo quieren jugar?", estTituloSala, a);
        string[] titulos = { "1 jugador", "2 jugadores" };
        string[][] retratos = { new[] { "Personajes/numa_celebra" }, new[] { "Personajes/numa_celebra", "Personajes/lumo_celebra" } };
        float cw = (r.width - 3f * 22f * s) / 2f, ch = h - 74f * s;
        for (int k = 0; k < 2; k++)
        {
            Rect c = new Rect(r.x + 22f * s + k * (cw + 22f * s), r.y + 60f * s, cw, ch);
            bool encima = c.Contains(ev.mousePosition);
            if (encima && ev.type == EventType.Repaint && ev.mousePosition != ratonSala && eleccionSala != k) { eleccionSala = k; tGiroSala = T; }
            bool elegido = eleccionSala == k;
            float salto = elegido ? 1f + 0.05f * Mathf.Clamp01(1f - (T - tGiroSala) / 0.25f) : 1f;
            Rect d = new Rect(c.center.x - c.width * salto / 2f, c.center.y - c.height * salto / 2f, c.width * salto, c.height * salto);
            Color acento = k == 0 ? Estilo.Oro : Arte.Menta;
            Estilo.Redondeado(d, new Color(1f, 1f, 1f, (elegido ? 0.5f : 0.22f) * a), 14f * s);
            if (elegido) Estilo.Redondeado(d, new Color(acento.r, acento.g, acento.b, (0.75f + 0.25f * Mathf.Sin(T * 4f)) * a), 14f * s, 3f * s);
            float hr = d.height * 0.62f, wr = d.width / retratos[k].Length;
            for (int i = 0; i < retratos[k].Length; i++)
            {
                Texture2D t = Arte.Tex(retratos[k][i]);
                if (t == null) continue;
                float brinco = elegido && !reducirMov ? Mathf.Abs(Mathf.Sin(T * 3f + i)) * 5f * s : 0f;
                GUI.color = new Color(1f, 1f, 1f, a * (elegido ? 1f : 0.7f));
                GUI.DrawTexture(new Rect(d.x + i * wr, d.y + 8f * s - brinco, wr, hr), t, ScaleMode.ScaleToFit, true);
            }
            GUI.color = Color.white;
            TextoMagico(new Rect(d.x, d.yMax - 46f * s, d.width, 36f * s), titulos[k], 22f * s, false, a);
            if (elegido) ChispasAlrededor(d, s * 0.8f, T, a);
            if (ev.type == EventType.MouseDown && ev.button == 0 && encima) { clicSala = k; ev.Use(); }
        }
        if (ev.type == EventType.Repaint) ratonSala = ev.mousePosition;
    }

    // Cartel pequeño arriba al centro: título y una línea suave.
    void CartelSala(Rect img, float s, string titulo, string linea)
    {
        float a = Estilo.Suave((Time.unscaledTime - tEstadoSala) / 0.4f);
        float w = Mathf.Min(img.width * 0.46f, 560f * s), h = 104f * s;
        Rect r = new Rect(img.center.x - w / 2f, img.y + 18f * s - (1f - a) * 20f * s, w, h);
        Estilo.Pergamino(r, s, a);
        estTituloSala.fontSize = Mathf.RoundToInt(30f * s);
        Txt(new Rect(r.x, r.y + 14f * s, r.width, 40f * s), titulo, estTituloSala, a);
        estTextoSalaCentro.fontSize = Mathf.RoundToInt(17f * s);
        Txt(new Rect(r.x + 16f * s, r.y + 58f * s, r.width - 32f * s, 30f * s), linea, estTextoSalaCentro, a);
    }

    // Abajo, entre los dos círculos: ¡Comenzar! cuando la sala está lista; y Tab para volver a elegir el modo.
    void PieSala(Rect img, float s, float a)
    {
        float y = img.yMax - 112f * s;                              // el botón queda por encima de la línea de Tab
        if (SalaRed.Lista)
        {
            float late = reducirMov ? 1f : 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 4f);
            Rect btn = new Rect(img.center.x - 190f * s * late, y + 23f * s - 29f * s * late, 380f * s * late, 58f * s * late);
            Estilo.Panel(btn, s, a);
            Estilo.AtajosCentrados(btn, 32f * s, s, true, new[] { "Enter", "¡Comenzar la aventura!" }, 0, a);
            if (Clic(btn)) clicSala = 2;
        }
        else if (SalaRed.Modo != ModoSala.SinElegir && SalaRed.EnSala)
            TextoMagico(new Rect(img.center.x - 240f * s, y + 4f * s, 480f * s, 30f * s), "Esperando a " + SalaRed.Companero + "…", 20f * s, true, 0.85f);
        if (SalaRed.Modo != ModoSala.SinElegir)
            Estilo.AtajosCentrados(new Rect(img.center.x - 200f * s, img.yMax - 14f * s - 24f * s, 400f * s, 24f * s), 22f * s, s, true, PuedeCambiarPersonaje ? new[] { "←|→", "cambiar de personaje", "Tab", "cambiar modo" } : new[] { "Tab", "cambiar modo" }, -1, 0.85f * a);
    }

    // Arriba a la derecha: el micrófono (clic: dejarlo abierto · V: mantener para hablar) y el chat (clic o T).
    void IconosSala(Rect img, float s)
    {
        float tam = 66f * s, T = Time.unscaledTime;
        Rect chat = new Rect(img.xMax - tam - 22f * s, img.y + 14f * s, tam, tam);
        Rect mic = new Rect(chat.x - tam - 20f * s, chat.y, tam, tam);
        if (IconoSala("Sala/icono_microfono", mic, SalaRed.Hablando, s)) micFijo = !micFijo;
        if (IconoSala("Sala/icono_mensajes", chat, chatAbierto, s)) AlternarChat();
        if (SalaRed.Hablando) OndasVoz(mic.center, s * 1.4f, T);
        float kt = 24f * s;
        Estilo.Tecla(new Rect(mic.center.x - Estilo.AnchoTecla("V", kt) / 2f, mic.yMax + 2f * s, Estilo.AnchoTecla("V", kt), kt), "V", s, SalaRed.Hablando);
        Estilo.Tecla(new Rect(chat.center.x - Estilo.AnchoTecla("T", kt) / 2f, chat.yMax + 2f * s, Estilo.AnchoTecla("T", kt), kt), "T", s, chatAbierto);
    }

    bool IconoSala(string arte, Rect r, bool activo, float s)
    {
        Texture2D t = Arte.Tex(arte);
        Event ev = Event.current;
        bool encima = r.Contains(ev.mousePosition);
        float k = activo ? 1.08f + 0.04f * Mathf.Sin(Time.unscaledTime * 5f) : (encima ? 1.08f : 1f);
        Rect d = new Rect(r.center.x - r.width * k / 2f, r.center.y - r.height * k / 2f, r.width * k, r.height * k);
        if (t != null)
        {
            GUI.color = activo || encima ? Color.white : new Color(0.9f, 0.9f, 0.95f, 0.92f);
            GUI.DrawTexture(d, t, ScaleMode.ScaleToFit, true);
            GUI.color = Color.white;
        }
        if (ev.type == EventType.MouseDown && ev.button == 0 && encima) { ev.Use(); return true; }
        return false;
    }

    // Arriba al centro: código de sala (con copiar), ingresar código + Unirse, y Crear sala / Invitar amigo.
    void BotonesSala(Rect img, float s, float a)
    {
        float T = Time.unscaledTime;
        float sube = (1f - a) * 20f * s;
        float cx = img.center.x, y = img.y + 14f * s - sube;
        GUI.color = new Color(1f, 1f, 1f, a);

        // código de sala
        Rect panel = Pieza("Sala/panel_codigo_sala", cx, y, 108f * s);
        Rect campoC = Dentro(panel, CampoCodigoSala);
        if (SalaRed.EnSala)
        {
            float brillo = Mathf.Clamp01(1f - (T - tCodigo) / 1.2f);
            Codigo(campoC, SalaRed.Codigo, 34f * s, 1f, brillo, s);
        }
        else Codigo(campoC, "· · · · · ·", 26f * s, 0.35f, 0f, s);
        Rect copiar = Dentro(panel, BotonCopiar);
        bool encimaCopiar = copiar.Contains(Event.current.mousePosition) && SalaRed.EnSala;
        if (encimaCopiar || T - tCopiado < 0.6f) Estilo.Redondeado(copiar, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.6f), 8f * s, 2.5f * s);
        if (Clic(copiar) && SalaRed.EnSala) Copiar(SalaRed.Codigo, "Código copiado: pégalo donde quieras.");
        y = panel.yMax + 8f * s;

        // ingresar código + Unirse
        Texture2D tc = Arte.Tex("Sala/campo_ingresar_codigo"), tu = Arte.Tex("Sala/boton_unirse");
        float h = 58f * s;
        float wc = tc != null ? h * tc.width / tc.height : 300f * s, wu = tu != null ? h * 1.06f * tu.width / tu.height : 110f * s;
        float x0 = cx - (wc + wu - 6f * s) / 2f;
        Rect campoR = new Rect(x0, y, wc, h);
        if (tc != null) GUI.DrawTexture(campoR, tc, ScaleMode.StretchToFill, true);
        Rect zona = Dentro(campoR, CampoUnirse);
        bool activo = campo == Campo.Codigo;
        if (activo) Estilo.Redondeado(zona, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.55f + 0.25f * Mathf.Sin(T * 6f)), 6f * s, 2f * s);
        string mostrar = codigoEscrito + (activo && Mathf.Repeat(T, 1f) < 0.55f ? "|" : "");
        if (codigoEscrito.Length == 0 && !activo) Codigo(zona, "clic para escribir", 15f * s, 0.45f, 0f, s, true);
        else Codigo(zona, mostrar, 26f * s, 1f, 0f, s);
        if (Clic(campoR)) campo = Campo.Codigo;
        Rect unirse = new Rect(campoR.xMax - 6f * s, y - h * 0.03f, wu, h * 1.06f);
        if (BotonImagen("Sala/boton_unirse", unirse, a, codigoEscrito.Length == SalaRed.LargoCodigo)) Unirse();
        y = campoR.yMax + 10f * s;

        // crear sala e invitar amigo
        Texture2D tcr = Arte.Tex("Sala/boton_crear_sala"), tin = Arte.Tex("Sala/boton_invitar_amigo");
        float hb = 50f * s;
        float wcr = tcr != null ? hb * tcr.width / tcr.height : 140f * s, win = tin != null ? hb * tin.width / tin.height : 150f * s;
        float xb = cx - (wcr + win + 24f * s) / 2f;
        if (BotonImagen("Sala/boton_crear_sala", new Rect(xb, y, wcr, hb), a, !SalaRed.EnSala)) CrearSala();
        if (BotonImagen("Sala/boton_invitar_amigo", new Rect(xb + wcr + 24f * s, y, win, hb), a, false))
            Copiar(SalaRed.Invitacion(), "Invitación copiada con el código " + SalaRed.Codigo + ": envíasela a tu amigo.");
        GUI.color = Color.white;
    }

    // Pieza de la sala centrada en cx, con su alto y el ancho que le da su imagen.
    Rect Pieza(string arte, float cx, float y, float alto)
    {
        Texture2D t = Arte.Tex(arte);
        float w = t != null ? alto * t.width / t.height : alto * 4f;
        Rect r = new Rect(cx - w / 2f, y, w, alto);
        if (t != null) GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true);
        return r;
    }

    static Rect Dentro(Rect r, Rect f) { return new Rect(r.x + r.width * f.x, r.y + r.height * f.y, r.width * f.width, r.height * f.height); }

    static bool Clic(Rect r)
    {
        Event ev = Event.current;
        if (ev.type == EventType.MouseDown && ev.button == 0 && r.Contains(ev.mousePosition)) { ev.Use(); return true; }
        return false;
    }

    // Botón dibujado: crece y brilla al pasar el ratón; "llama" lo hace latir para pedir atención.
    bool BotonImagen(string arte, Rect r, float a, bool llama)
    {
        Texture2D t = Arte.Tex(arte);
        Event ev = Event.current;
        bool encima = r.Contains(ev.mousePosition);
        float k = encima ? 1.06f : (llama && !reducirMov ? 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 4f) : 1f);
        Rect d = new Rect(r.center.x - r.width * k / 2f, r.center.y - r.height * k / 2f, r.width * k, r.height * k);
        if (t != null)
        {
            GUI.color = new Color(1f, 1f, 1f, a * (encima ? 1f : 0.93f));
            GUI.DrawTexture(d, t, ScaleMode.StretchToFill, true);
            GUI.color = new Color(1f, 1f, 1f, a);
        }
        return Clic(r);
    }

    // Texto centrado en un campo de papel: tinta oscura, con destello dorado cuando aparece un código nuevo.
    void Codigo(Rect r, string texto, float tam, float alfa, float brillo, float s, bool cursiva = false)
    {
        if (estCodigo == null) estCodigo = new GUIStyle(estCentro) { wordWrap = false, clipping = TextClipping.Clip };
        estCodigo.fontSize = Mathf.RoundToInt(tam);
        estCodigo.fontStyle = cursiva ? FontStyle.Italic : FontStyle.Bold;
        if (brillo > 0f) Estilo.Redondeado(r, new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.45f * brillo), 8f * s);
        Color c = Color.Lerp(Estilo.Tinta, Estilo.Oro, brillo);
        c.a = alfa * GUI.color.a;
        estCodigo.normal.textColor = c;
        GUI.Label(r, texto, estCodigo);
    }

    // El chat: pergamino con los mensajes, campo para escribir, micrófono y avión de papel para enviar.
    void Chat(Rect img, float s)
    {
        Texture2D t = Arte.Tex("Sala/panel_chat");
        if (t == null) return;
        float a = Estilo.Suave((Time.unscaledTime - tChat) / 0.3f);
        float w = Mathf.Min(img.width * 0.27f, 390f * s), h = w * t.height / t.width;
        Rect r = new Rect(img.xMax - w - 14f * s, img.y + 118f * s + (1f - a) * 16f * s, w, h);
        GUI.color = new Color(1f, 1f, 1f, a);
        GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true);

        if (estChat == null) estChat = new GUIStyle(estTextoSala) { wordWrap = true, richText = true, alignment = TextAnchor.UpperLeft };
        estChat.fontSize = Mathf.RoundToInt(14f * s);
        estChat.normal.textColor = new Color(Estilo.Tinta.r, Estilo.Tinta.g, Estilo.Tinta.b, a);

        // mensajes, del más nuevo (abajo) hacia arriba; la rueda del ratón sube
        Rect zona = Dentro(r, ChatMensajes);
        Event ev = Event.current;
        if (ev.type == EventType.ScrollWheel && r.Contains(ev.mousePosition))
        {
            scrollChat = Mathf.Clamp(scrollChat + (ev.delta.y < 0f ? 1 : -1), 0, Mathf.Max(0, SalaRed.Mensajes.Count - 1));
            ev.Use();
        }
        float yb = zona.yMax - 4f * s;
        if (SalaRed.Mensajes.Count == 0)
            TextoMagico(new Rect(zona.x, zona.center.y - 30f * s, zona.width, 60f * s), "Aún no hay mensajes. Escribe abajo y envíalo con Enter.", 15f * s, false, 0.7f * a);
        for (int i = SalaRed.Mensajes.Count - 1 - scrollChat; i >= 0; i--)
        {
            SalaRed.Mensaje m = SalaRed.Mensajes[i];
            string html = m.autor.Length == 0 ? "<i>" + m.texto + "</i>"
                : "<b><color=#" + (m.autor == "Numa" ? "9A6A12" : "1C7F78") + ">" + m.autor + ":</color></b> " + m.texto;
            float hm = estChat.CalcHeight(new GUIContent(html), zona.width - 12f * s);
            if (yb - hm < zona.y) break;
            yb -= hm;
            GUI.Label(new Rect(zona.x + 6f * s, yb, zona.width - 12f * s, hm), html, estChat);
            yb -= 4f * s;
        }

        // campo para escribir
        Rect esc = Dentro(r, ChatEscribir);
        bool activo = campo == Campo.Mensaje;
        if (activo) Estilo.Redondeado(new Rect(esc.x - 3f * s, esc.y - 3f * s, esc.width + 6f * s, esc.height + 6f * s),
            new Color(Estilo.Oro.r, Estilo.Oro.g, Estilo.Oro.b, 0.6f * a), 6f * s, 2f * s);
        string texto = mensajeEscrito.Length == 0 && !activo ? "<i>Escribe un mensaje…</i>" : mensajeEscrito + (activo && Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f ? "|" : "");
        Color previo = estChat.normal.textColor;
        if (mensajeEscrito.Length == 0 && !activo) estChat.normal.textColor = new Color(Estilo.Tinta.r, Estilo.Tinta.g, Estilo.Tinta.b, 0.5f * a);
        float ht = estChat.CalcHeight(new GUIContent("A"), 1000f);
        GUIStyle una = new GUIStyle(estChat) { wordWrap = false, clipping = TextClipping.Clip, alignment = TextAnchor.MiddleRight };
        if (estChat.CalcSize(new GUIContent(texto)).x < esc.width - 10f * s) una.alignment = TextAnchor.MiddleLeft;
        GUI.Label(new Rect(esc.x + 6f * s, esc.center.y - ht / 2f, esc.width - 12f * s, ht), texto, una);
        estChat.normal.textColor = previo;
        if (Clic(esc)) campo = Campo.Mensaje;

        // micrófono del chat y avión de papel
        Rect micro = Dentro(r, ChatMicro);
        if (SalaRed.Hablando) Estilo.Redondeado(micro, new Color(0.5f, 0.95f, 0.9f, 0.5f * a), 6f * s, 2f * s);
        if (Clic(micro)) micFijo = !micFijo;
        Rect env = Dentro(r, ChatEnviar);
        if (env.Contains(ev.mousePosition)) Estilo.Redondeado(env, new Color(0.5f, 0.95f, 0.9f, 0.35f * a), 10f * s);
        if (Clic(env)) { campo = Campo.Mensaje; Confirmar(); }
        GUI.color = Color.white;
    }
}
