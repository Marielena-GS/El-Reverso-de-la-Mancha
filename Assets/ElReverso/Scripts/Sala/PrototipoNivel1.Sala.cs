using UnityEngine;
using ElReverso.Red;

// Sala de espera en red: Numa espera en el círculo dorado y Lumo en el azul. Arriba al centro están los botones de la
// sala (código, unirse, crear, invitar); arriba a la derecha, el micrófono y el chat. El estado vive en SalaRed.
public partial class PrototipoNivel1
{
    const string FondoSala = "Sala/sala_fondo";
    // centro de cada círculo mágico del dibujo (fracción de la pantalla): ahí se paran los personajes
    static readonly Vector2 CirculoNuma = new Vector2(0.250f, 0.775f), CirculoLumo = new Vector2(0.740f, 0.775f);
    const float AltoPersonajeSala = 0.25f;           // alto de Numa y Lumo, en fracción de la pantalla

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
        bool hablar = micFijo || (!EscribiendoEnSala && Entrada.HablarMantiene());
        if (hablar != SalaRed.Hablando)
        {
            SalaRed.Microfono(hablar);
            if (hablar && !avisoVoz) { avisoVoz = true; Aviso("Micrófono listo: tu voz viajará cuando la sala se conecte en red."); }
        }
        if (EscribiendoEnSala) return true;           // Enter, Esc y las letras se leen en OnGUI
        if (pasoSala != 2 && Entrada.Chat()) AlternarChat();
        return false;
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
        if (SalaRed.Unirse(codigoEscrito)) { tCodigo = Time.unscaledTime; AudioManager.Efecto("recogerSello"); Aviso("Te unirás como Lumo cuando haya conexión."); }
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
    // Numa y Lumo de pie en sus círculos, flotando apenas; quien habla suelta ondas de voz.
    void PersonajesSala(Rect img, float s)
    {
        float T = Time.unscaledTime, mov = reducirMov ? 0f : 1f;
        string[] nombres = { "Personajes/numa_idle", "Personajes/lumo_idle" };
        Vector2[] pies = { CirculoNuma, CirculoLumo };
        for (int k = 0; k < 2; k++)
        {
            Texture2D t = Arte.Tex(nombres[k]);
            if (t == null) continue;
            float h = img.height * AltoPersonajeSala, w = h * t.width / t.height;
            float bote = Mathf.Sin(T * 2.1f + k * 1.7f) * 4f * s * mov;
            Vector2 p = new Vector2(img.x + img.width * pies[k].x, img.y + img.height * pies[k].y);
            Rect r = new Rect(p.x - w / 2f, p.y - h + bote, w, h);
            GUI.DrawTexture(r, t, ScaleMode.ScaleToFit, true);

            bool yo = SalaRed.EnSala && SalaRed.MiPersonaje == k;
            if (yo && SalaRed.Hablando) OndasVoz(new Vector2(r.xMax + 4f * s, r.y + h * 0.3f), s, T);

            string etiqueta = k == 0 ? "Numa" : "Lumo";
            if (SalaRed.EnSala) etiqueta += yo ? " · tú" : " · esperando" + new string('.', 1 + (int)(T * 2f) % 3);
            TextoMagico(new Rect(p.x - 140f * s, p.y + 10f * s, 280f * s, 30f * s), etiqueta, 19f * s, true, 1f);
        }
    }

    void OndasVoz(Vector2 c, float s, float T)
    {
        for (int i = 0; i < 3; i++)
        {
            float f = Mathf.Repeat(T * 1.2f + i / 3f, 1f);
            float d = (14f + 40f * f) * s;
            Estilo.Redondeado(new Rect(c.x - d / 2f, c.y - d / 2f, d, d), new Color(0.5f, 0.95f, 0.9f, 0.7f * (1f - f)), d / 2f, 2f * s);
        }
    }

    // Todo lo de la sala en red que va encima de la ilustración (menos los personajes).
    void InterfazSalaRed(Rect img, float s, float a)
    {
        EscrituraSala();
        Event ev = Event.current;
        if (ev.type == EventType.MouseDown && ev.button == 0) campo = Campo.Ninguno;   // un clic fuera suelta el campo

        IconosSala(img, s);
        if (pasoSala == 3) BotonesSala(img, s, a);
        if (chatAbierto) Chat(img, s);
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

        // comenzar (abajo, entre los dos círculos)
        Rect btn = new Rect(img.center.x - 190f * s, img.yMax - 92f * s + sube, 380f * s, 62f * s);
        Estilo.Panel(btn, s, a);
        Estilo.AtajosCentrados(btn, 34f * s, s, true, new[] { "Enter", "¡Comenzar la aventura!" }, 0, a);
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
