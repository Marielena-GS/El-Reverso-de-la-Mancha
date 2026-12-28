using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElReverso.Red
{
    // Estado de la sala de espera en red: código de sala, quién es quién, mensajes del chat y micrófono.
    // Todavía no hay conexión: todo vive en este equipo. Cuando llegue la red (Lobby + Relay y voz), solo cambia
    // el interior de estos métodos; la interfaz de la sala ya trabaja con esta API.
    public static class SalaRed
    {
        public struct Mensaje
        {
            public string autor;     // "Numa", "Lumo" o vacío para los avisos de la sala
            public string texto;
        }

        public const int LargoCodigo = 6;
        public const int LargoMensaje = 120;
        const int MaxMensajes = 60;
        const string Letras = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";   // sin O/0 ni I/1, que se confunden

        public static string Codigo { get; private set; } = "";
        public static bool EnSala { get { return Codigo.Length > 0; } }
        public static bool Conectado { get { return false; } }         // el compañero aún no puede llegar por red
        public static int MiPersonaje { get; private set; }             // 0 Numa (quien crea la sala), 1 Lumo (quien se une)
        public static bool Hablando { get; private set; }
        public static readonly List<Mensaje> Mensajes = new List<Mensaje>();

        public static string Yo { get { return MiPersonaje == 0 ? "Numa" : "Lumo"; } }

        public static string CrearSala()
        {
            if (EnSala) return Codigo;
            char[] c = new char[LargoCodigo];
            for (int i = 0; i < c.Length; i++) c[i] = Letras[UnityEngine.Random.Range(0, Letras.Length)];
            Codigo = new string(c);
            MiPersonaje = 0;
            Aviso("Sala creada. Comparte el código " + Codigo + " con tu compañero: tú serás Numa.");
            return Codigo;
        }

        // Deja solo letras y números válidos, en mayúsculas y con el largo de un código.
        public static string Normalizar(string texto)
        {
            var sb = new System.Text.StringBuilder(LargoCodigo);
            foreach (char ch in (texto ?? "").ToUpperInvariant())
                if (Letras.IndexOf(ch) >= 0 && sb.Length < LargoCodigo) sb.Append(ch);
            return sb.ToString();
        }

        public static bool Unirse(string codigo)
        {
            codigo = Normalizar(codigo);
            if (codigo.Length != LargoCodigo) return false;
            Codigo = codigo;
            MiPersonaje = 1;
            Aviso("Código " + codigo + " guardado: entrarás como Lumo cuando la sala se conecte en red.");
            return true;
        }

        public static string Invitacion()
        {
            return "¡Ven a jugar El Reverso de la Mancha conmigo! Código de sala: " + CrearSala();
        }

        public static void Enviar(string texto)
        {
            texto = (texto ?? "").Trim();
            if (texto.Length == 0) return;
            if (texto.Length > LargoMensaje) texto = texto.Substring(0, LargoMensaje);
            Agregar(Yo, texto);
        }

        public static void Microfono(bool abierto) { Hablando = abierto; }

        static void Aviso(string texto) { Agregar("", texto); }

        static void Agregar(string autor, string texto)
        {
            Mensajes.Add(new Mensaje { autor = autor, texto = texto });
            if (Mensajes.Count > MaxMensajes) Mensajes.RemoveAt(0);
        }
    }
}
