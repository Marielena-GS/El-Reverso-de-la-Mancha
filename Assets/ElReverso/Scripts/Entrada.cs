using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using T = UnityEngine.InputSystem.Key;
#else
using T = UnityEngine.KeyCode;
#endif

// Lectura de teclado que funciona con el Input System nuevo y con el antiguo.
// Las teclas de juego de Numa y de Lumo se pueden cambiar (Opciones de la pausa): se guardan en PlayerPrefs y todas
// las pistas del juego las leen con Nombre(), así siempre muestran la tecla que de verdad se usa.
public static class Entrada
{
    public enum Accion { Izquierda, Derecha, Saltar, Tarjetas, Alzar, Soplar, Espejo, Anclar, Diario }
    public static readonly string[] NombreAccion = { "caminar a la izquierda", "caminar a la derecha", "saltar", "anillo de tarjetas",
                                                     "alzar (mantener)", "soplar a los bichos", "girar el espejo", "anclarse / soplar", "diario" };
    static readonly KeyCode[][] Defecto = {
        new[] { KeyCode.A, KeyCode.D, KeyCode.None, KeyCode.Q, KeyCode.F, KeyCode.S, KeyCode.C, KeyCode.None, KeyCode.G },
        new[] { KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.UpArrow, KeyCode.L, KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.Return, KeyCode.K } };
    // teclas que el juego ya usa para otras cosas: no se pueden asignar
    static readonly KeyCode[] Reservadas = { KeyCode.Escape, KeyCode.Tab, KeyCode.R, KeyCode.H, KeyCode.Delete, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Alpha0, KeyCode.F7, KeyCode.F9 };
    static KeyCode[][] teclas;

    static KeyCode[][] Teclas
    {
        get
        {
            if (teclas != null) return teclas;
            teclas = new KeyCode[2][];
            for (int j = 0; j < 2; j++)
            {
                teclas[j] = (KeyCode[])Defecto[j].Clone();
                for (int a = 0; a < teclas[j].Length; a++)
                    if (Defecto[j][a] != KeyCode.None) teclas[j][a] = (KeyCode)PlayerPrefs.GetInt("tecla_" + j + "_" + a, (int)Defecto[j][a]);
            }
            return teclas;
        }
    }

    public static bool Usa(int jugador, Accion a) { return Defecto[jugador][(int)a] != KeyCode.None; }
    public static KeyCode Tecla(int jugador, Accion a) { return Teclas[jugador][(int)a]; }
    public static bool Reservada(KeyCode k) { return System.Array.IndexOf(Reservadas, k) >= 0; }

    // Cambia una tecla. Si ese personaje ya la usaba en otra acción, las dos se intercambian.
    public static void Cambiar(int jugador, Accion a, KeyCode k)
    {
        KeyCode[] t = Teclas[jugador];
        int previa = System.Array.IndexOf(t, k);
        if (previa >= 0 && previa != (int)a) { t[previa] = t[(int)a]; PlayerPrefs.SetInt("tecla_" + jugador + "_" + previa, (int)t[previa]); }
        t[(int)a] = k;
        PlayerPrefs.SetInt("tecla_" + jugador + "_" + (int)a, (int)k);
        PlayerPrefs.Save();
        convertidas.Clear();
    }

    public static void Restablecer()
    {
        for (int j = 0; j < 2; j++)
            for (int a = 0; a < Defecto[j].Length; a++) PlayerPrefs.DeleteKey("tecla_" + j + "_" + a);
        PlayerPrefs.Save();
        teclas = null;
        convertidas.Clear();
    }

    // Cómo se ve la tecla en las pistas: ← → ↑ ↓, Enter, Espacio, números y letras.
    public static string Nombre(int jugador, Accion a) { return NombreTecla(Tecla(jugador, a)); }
    public static string NombreTecla(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.LeftArrow: return "←";
            case KeyCode.RightArrow: return "→";
            case KeyCode.UpArrow: return "↑";
            case KeyCode.DownArrow: return "↓";
            case KeyCode.Return: case KeyCode.KeypadEnter: return "Enter";
            case KeyCode.Space: return "Espacio";
            case KeyCode.LeftShift: case KeyCode.RightShift: return "Shift";
            case KeyCode.LeftControl: case KeyCode.RightControl: return "Ctrl";
        }
        string n = k.ToString();
        if (n.StartsWith("Alpha")) return n.Substring(5);
        if (n.StartsWith("Keypad")) return "Num " + n.Substring(6);
        return n;
    }
    // Textos con marcas de tecla: [A|D] [Q] [F] [S] [C] [G] (Numa) y [←|→] [↑] [L] [Enter] [K] (Lumo), y [A / D] o
    // [← / →] para "elige con…". Se cambian por la tecla que cada uno usa de verdad.
    public static string ConTeclas(string t)
    {
        if (string.IsNullOrEmpty(t) || t.IndexOf('[') < 0) return t;
        return t.Replace("[A|D]", Caminar(0)).Replace("[A / D]", Nombre(0, Accion.Izquierda) + " / " + Nombre(0, Accion.Derecha))
                .Replace("[←|→]", Caminar(1)).Replace("[← / →]", Nombre(1, Accion.Izquierda) + " / " + Nombre(1, Accion.Derecha))
                .Replace("[Q]", Nombre(0, Accion.Tarjetas)).Replace("[F]", Nombre(0, Accion.Alzar)).Replace("[S]", Nombre(0, Accion.Soplar))
                .Replace("[C]", Nombre(0, Accion.Espejo)).Replace("[G]", Nombre(0, Accion.Diario))
                .Replace("[↑]", Nombre(1, Accion.Saltar)).Replace("[L]", Nombre(1, Accion.Tarjetas)).Replace("[Enter]", Nombre(1, Accion.Anclar))
                .Replace("[K]", Nombre(1, Accion.Diario));
    }

    // "A|D" para caminar (como en las pistas de siempre)
    public static string Caminar(int jugador) { return Nombre(jugador, Accion.Izquierda) + "|" + Nombre(jugador, Accion.Derecha); }

    static readonly System.Collections.Generic.Dictionary<KeyCode, T> convertidas = new System.Collections.Generic.Dictionary<KeyCode, T>();
#if ENABLE_INPUT_SYSTEM
    static T Convertir(KeyCode k)
    {
        T t;
        if (convertidas.TryGetValue(k, out t)) return t;
        string n = k.ToString();
        if (k == KeyCode.Return) n = "Enter";
        else if (n.StartsWith("Alpha")) n = "Digit" + n.Substring(5);
        else if (k == KeyCode.KeypadEnter) n = "NumpadEnter";
        else if (n.StartsWith("Keypad")) n = "Numpad" + n.Substring(6);
        else if (n.StartsWith("Left") && n.EndsWith("Control")) n = "LeftCtrl";
        else if (n.StartsWith("Right") && n.EndsWith("Control")) n = "RightCtrl";
        if (!System.Enum.TryParse(n, out t)) t = T.None;
        convertidas[k] = t;
        return t;
    }
    static bool MantieneA(int j, Accion a) { T t = Convertir(Tecla(j, a)); return t != T.None && Mantiene(t); }
    static bool PulsaA(int j, Accion a) { T t = Convertir(Tecla(j, a)); return t != T.None && Pulsa(t); }
#else
    static bool MantieneA(int j, Accion a) { KeyCode k = Tecla(j, a); return k != KeyCode.None && Input.GetKey(k); }
    static bool PulsaA(int j, Accion a) { KeyCode k = Tecla(j, a); return k != KeyCode.None && Input.GetKeyDown(k); }
#endif

#if ENABLE_INPUT_SYSTEM
    static readonly T Intro = T.Enter;
    static readonly T[] Ajustes = { T.Digit8, T.Digit9, T.Digit0 };
    static bool Mantiene(T k) { return Keyboard.current != null && Keyboard.current[k].isPressed; }
    static bool Pulsa(T k) { return Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame; }
#else
    static readonly T Intro = T.Return;
    static readonly T[] Ajustes = { T.Alpha8, T.Alpha9, T.Alpha0 };
    static bool Mantiene(T k) { return Input.GetKey(k); }
    static bool Pulsa(T k) { return Input.GetKeyDown(k); }
#endif
    // Sala de espera en red: T abre o cierra el chat · V (mantener) para hablar
    public static bool Chat() { return Pulsa(T.T); }
    public static bool HablarMantiene() { return Mantiene(T.V); }

    // Numa en los niveles 2 y 3: F (mantener) = ALZAR · C = girar el espejo 45° (R ya es "reiniciar nivel")
    public static bool AlzarMantiene() { return MantieneA(0, Accion.Alzar); }
    public static bool AlzarPulsa() { return PulsaA(0, Accion.Alzar); }
    public static bool GirarEspejoPulsa() { return PulsaA(0, Accion.Espejo); }
    public static bool SoplarNuma() { return PulsaA(0, Accion.Soplar); }    // S: Numa sopla y ahuyenta a los bichos

    // Jugador 0 = Numa (WASD). Jugador 1 = Lumo (flechas).
    public static Vector2 Mover(int jugador)
    {
        Vector2 v = Vector2.zero;
        if (MantieneA(jugador, Accion.Izquierda)) v.x -= 1f;
        if (MantieneA(jugador, Accion.Derecha)) v.x += 1f;
        if (jugador == 1)
        {
            if (MantieneA(1, Accion.Saltar)) v.y += 1f;
            if (Mantiene(T.DownArrow)) v.y -= 1f;
        }
        return Vector2.ClampMagnitude(v, 1f);
    }

    // Acción de Lumo (anclarse / soltarse): tecla Enter (también E).
    public static bool AccionLumo() { return PulsaA(1, Accion.Anclar) || (Tecla(1, Accion.Anclar) == KeyCode.Return && Pulsa(T.E)); }

    // Anillo de tarjetas: se mantiene Q (Numa) o L (Lumo), se gira con A/D o con las flechas
    // izquierda/derecha, y al soltar se envía la tarjeta marcada.
    public static bool AnilloMantiene(int jugador) { return MantieneA(jugador, Accion.Tarjetas); }

    public static int Girar(int jugador)
    {
        if (PulsaA(jugador, Accion.Izquierda)) return -1;
        if (PulsaA(jugador, Accion.Derecha)) return 1;
        return 0;
    }

    // Salto: Numa W o Espacio, Lumo flecha arriba.
    public static bool Salto(int jugador) { return jugador == 0 ? (Pulsa(T.W) || Pulsa(T.Space)) : PulsaA(1, Accion.Saltar); }

    // Mantener la tecla de salto: al soltarla mientras se sube, el salto se corta (salto variable).
    public static bool SaltoMantiene(int jugador) { return jugador == 0 ? (Mantiene(T.W) || Mantiene(T.Space)) : MantieneA(1, Accion.Saltar); }

    // Vista: U pantalla dividida, I solo el mundo de Numa, O solo el mundo de Lumo (0 = sin cambio).
    public static int Vista()
    {
        if (Pulsa(T.U)) return 1;
        if (Pulsa(T.I)) return 2;
        if (Pulsa(T.O)) return 3;
        return 0;
    }

    // Navegación de pantallas (intro, sala, transiciones)
#if ENABLE_INPUT_SYSTEM
    public static bool Alguna() { return Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame; }
    public static bool Clic() { return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame; }
#else
    public static bool Alguna() { return Input.anyKeyDown; }
    public static bool Clic() { return Input.GetMouseButtonDown(0); }
#endif
    public static bool Avanzar() { return Pulsa(Intro) || Pulsa(T.Space); }
    public static bool Ayuda() { return Pulsa(T.H); }
    public static bool Menu() { return Pulsa(T.Escape); }               // en cada nivel: volver a la sala de espera
    public static bool Derecha() { return Pulsa(T.RightArrow); }
    public static bool Arriba() { return Pulsa(T.UpArrow) || Pulsa(T.W); }       // menús
    public static bool Abajo() { return Pulsa(T.DownArrow) || Pulsa(T.S); }      // páginas del tutorial
    public static bool Izquierda() { return Pulsa(T.LeftArrow); }

    // Ajustes de accesibilidad: 8 movimiento suave, 9 alto contraste, 0 sin peligros.
    public static bool ReducirMovimiento() { return Pulsa(Ajustes[0]); }

    public static bool Diario() { return DiarioDe(0) || DiarioDe(1); }
    public static bool DiarioDe(int jugador) { return PulsaA(jugador, Accion.Diario); }
    public static bool AltoContraste() { return Pulsa(Ajustes[1]); }
    public static bool ReducirPeligros() { return Pulsa(Ajustes[2]); }  // sin charcos ni fantasmitas
    public static bool ForzarFantasmita() { return Pulsa(T.F7); }      // demostración: el fantasmita ataca ya
    public static bool PantallaEventos() { return Pulsa(T.F9); }       // registro de eventos y estados
    public static bool NuevaPartida() { return Pulsa(T.Delete); }

    public static bool AlternarSolo() { return Pulsa(T.Tab); }
    public static bool Reiniciar() { return Pulsa(T.R); }
}
