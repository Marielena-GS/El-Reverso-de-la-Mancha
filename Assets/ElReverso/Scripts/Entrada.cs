using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using T = UnityEngine.InputSystem.Key;
#else
using T = UnityEngine.KeyCode;
#endif

// Lectura de teclado que funciona con el Input System nuevo y con el antiguo.
public static class Entrada
{
#if ENABLE_INPUT_SYSTEM
    static readonly T[] Digitos = { T.Digit1, T.Digit2, T.Digit3, T.Digit4, T.Digit5, T.Digit6, T.Digit7 };
    static readonly T Intro = T.Enter;
    static readonly T[] Ajustes = { T.Digit8, T.Digit9, T.Digit0 };
    static bool Mantiene(T k) { return Keyboard.current != null && Keyboard.current[k].isPressed; }
    static bool Pulsa(T k) { return Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame; }
#else
    static readonly T[] Digitos = { T.Alpha1, T.Alpha2, T.Alpha3, T.Alpha4, T.Alpha5, T.Alpha6, T.Alpha7 };
    static readonly T Intro = T.Return;
    static readonly T[] Ajustes = { T.Alpha8, T.Alpha9, T.Alpha0 };
    static bool Mantiene(T k) { return Input.GetKey(k); }
    static bool Pulsa(T k) { return Input.GetKeyDown(k); }
#endif
    // Tarjetas de Lumo (jugador 1): Z X C V B N M
    static readonly T[] LetrasLumo = { T.Z, T.X, T.C, T.V, T.B, T.N, T.M };

    // Jugador 0 = Numa (WASD). Jugador 1 = Lumo (flechas).
    public static Vector2 Mover(int jugador)
    {
        Vector2 v = Vector2.zero;
        if (jugador == 0)
        {
            if (Mantiene(T.A)) v.x -= 1f;
            if (Mantiene(T.D)) v.x += 1f;
            if (Mantiene(T.W)) v.y += 1f;
            if (Mantiene(T.S)) v.y -= 1f;
        }
        else
        {
            if (Mantiene(T.LeftArrow)) v.x -= 1f;
            if (Mantiene(T.RightArrow)) v.x += 1f;
            if (Mantiene(T.UpArrow)) v.y += 1f;
            if (Mantiene(T.DownArrow)) v.y -= 1f;
        }
        return Vector2.ClampMagnitude(v, 1f);
    }

    // Acción de Lumo (anclarse / soltarse): tecla Enter.
    public static bool AccionLumo() { return Pulsa(Intro) || Pulsa(T.E); }

    // Tarjetas 0..6 = círculo, estrella, espiral, espera, avanza, listo, no entiendo.
    public static bool Carta(int jugador, out int indice)
    {
        T[] teclas = (jugador == 0) ? Digitos : LetrasLumo;
        for (int i = 0; i < teclas.Length; i++)
        {
            if (Pulsa(teclas[i])) { indice = i; return true; }
        }
        indice = -1;
        return false;
    }

    // Anillo de tarjetas: se mantiene Q (Numa) o L (Lumo), se gira con A/D o con las flechas
    // izquierda/derecha, y al soltar se envía la tarjeta marcada.
    public static bool AnilloMantiene(int jugador) { return jugador == 0 ? Mantiene(T.Q) : Mantiene(T.L); }

    public static int Girar(int jugador)
    {
        if (jugador == 0) { if (Pulsa(T.A)) return -1; if (Pulsa(T.D)) return 1; }
        else { if (Pulsa(T.LeftArrow)) return -1; if (Pulsa(T.RightArrow)) return 1; }
        return 0;
    }

    // Salto: Numa W o Espacio, Lumo flecha arriba.
    public static bool Salto(int jugador) { return jugador == 0 ? (Pulsa(T.W) || Pulsa(T.Space)) : Pulsa(T.UpArrow); }

    // Mantener la tecla de salto: al soltarla mientras se sube, el salto se corta (salto variable).
    public static bool SaltoMantiene(int jugador) { return jugador == 0 ? (Mantiene(T.W) || Mantiene(T.Space)) : Mantiene(T.UpArrow); }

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
    public static bool Detalle() { return Pulsa(T.D); }
    public static bool Fantasmitas() { return Pulsa(T.F); }     // en las vistas de los niveles 2 y 3: ver a los fantasmitas
    public static bool Derecha() { return Pulsa(T.RightArrow); }      // páginas del tutorial
    public static bool Izquierda() { return Pulsa(T.LeftArrow); }

    // Ajustes de accesibilidad: 8 movimiento suave, 9 alto contraste, 0 sin peligros (junto a los atajos 1-7).
    public static bool ReducirMovimiento() { return Pulsa(Ajustes[0]); }

    public static bool Diario() { return Pulsa(T.G) || Pulsa(T.K); }
    public static bool AltoContraste() { return Pulsa(Ajustes[1]); }
    public static bool ReducirPeligros() { return Pulsa(Ajustes[2]); }  // sin charcos ni fantasmitas
    public static bool ForzarFantasmita() { return Pulsa(T.F7); }      // demostración: el fantasmita ataca ya
    public static bool PantallaEventos() { return Pulsa(T.F9); }       // registro de eventos y estados
    public static bool NuevaPartida() { return Pulsa(T.Delete); }

    public static bool AlternarSolo() { return Pulsa(T.Tab); }
    public static bool Reiniciar() { return Pulsa(T.R); }
}
