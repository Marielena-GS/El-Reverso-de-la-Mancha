using System.Collections.Generic;
using UnityEngine;

namespace ElReverso.Red
{
    public enum ModoSala { SinElegir, Solo, Pareja }

    // Estado de la sala de espera: modo (1 o 2 jugadores), código de sala, quién es quién, chat y micrófono.
    // El micrófono es real: graba tu voz y mide su volumen (NivelVoz). Lo que falta es la conexión: la llegada del
    // compañero, sus respuestas y el envío de voz y mensajes al otro equipo se SIMULAN aquí (sección "simulación").
    // Cuando llegue la red (Lobby + Relay y voz), solo cambia el interior de esta clase; la sala ya trabaja con esta API.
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

        public static ModoSala Modo { get; private set; }
        public static string Codigo { get; private set; } = "";
        public static int MiPersonaje { get; private set; }             // 0 Numa (crea la sala), 1 Lumo (se une)
        public static bool PersonajeElegido { get; private set; }       // en 1 jugador: ya eligió a Numa o a Lumo
        public static bool CompaneroEnSala { get; private set; }        // el otro círculo ya tiene a alguien (persona o compañero mágico)
        public static float CompaneroDesde { get; private set; } = -10f; // cuándo llegó (para su animación de entrada)
        public static bool Hablando { get; private set; }
        public static float NivelVoz { get; private set; }               // 0..1: volumen real de tu voz
        public static bool HayMicrofono { get { return Microphone.devices.Length > 0; } }
        public static readonly List<Mensaje> Mensajes = new List<Mensaje>();

        public static bool EnSala { get { return Codigo.Length > 0; } }
        public static bool Conectado { get { return Modo == ModoSala.Pareja && CompaneroEnSala; } }
        public static bool Lista { get { return Modo == ModoSala.Solo ? PersonajeElegido : Conectado; } }
        public static string Yo { get { return MiPersonaje == 0 ? "Numa" : "Lumo"; } }
        public static string Companero { get { return MiPersonaje == 0 ? "Lumo" : "Numa"; } }

        // ------------------------------------------------------------------ modo
        public static void ElegirModo(ModoSala modo)
        {
            Modo = modo;
            Codigo = "";
            PersonajeElegido = false;
            CompaneroEnSala = false;
            llegadaEn = -1f;
            MiPersonaje = 0;
        }

        // 1 jugador: la persona elige su personaje y el compañero mágico ocupa el otro círculo.
        public static void JugarSolo(int personaje)
        {
            Modo = ModoSala.Solo;
            MiPersonaje = Mathf.Clamp(personaje, 0, 1);
            PersonajeElegido = true;
            Llega();
        }

        // ------------------------------------------------------------------ 2 jugadores
        public static string CrearSala()
        {
            if (EnSala) return Codigo;
            char[] c = new char[LargoCodigo];
            for (int i = 0; i < c.Length; i++) c[i] = Letras[Random.Range(0, Letras.Length)];
            Codigo = new string(c);
            MiPersonaje = 0;
            Aviso("Sala creada. Comparte el código " + Codigo + " con tu compañero: tú serás Numa.");
            ProgramarLlegada();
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
            Aviso("Te uniste a la sala " + codigo + ": serás Lumo.");
            EntrarEnSalaAjena();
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
            ProgramarRespuesta();
        }

        // Abre o cierra el micrófono del equipo. Devuelve false si no hay ninguno conectado.
        public static bool Microfono(bool abierto)
        {
            if (abierto == Hablando) return true;
            if (abierto)
            {
                if (!HayMicrofono) return false;
                dispositivo = Microphone.devices[0];
                grabacion = Microphone.Start(dispositivo, true, 1, 16000);
            }
            else
            {
                if (dispositivo != null && Microphone.IsRecording(dispositivo)) Microphone.End(dispositivo);
                grabacion = null;
                NivelVoz = 0f;
            }
            Hablando = abierto;
            return true;
        }

        // Volumen de la voz en los últimos ~60 ms (raíz cuadrática media), suavizado.
        static void MedirVoz()
        {
            if (!Hablando || grabacion == null) return;
            int pos = Microphone.GetPosition(dispositivo) - Muestras;
            if (pos < 0) return;
            grabacion.GetData(muestras, pos);
            float suma = 0f;
            for (int i = 0; i < Muestras; i++) suma += muestras[i] * muestras[i];
            float nivel = Mathf.Clamp01(Mathf.Sqrt(suma / Muestras) * 8f);
            NivelVoz = Mathf.Lerp(NivelVoz, nivel, 0.35f);
        }

        const int Muestras = 1024;
        static readonly float[] muestras = new float[Muestras];
        static AudioClip grabacion;
        static string dispositivo;

        // Se llama cada cuadro desde la sala (lleva los tiempos de la simulación).
        public static void Actualizar()
        {
            MedirVoz();
            float ahora = Time.unscaledTime;
            if (llegadaEn > 0f && ahora >= llegadaEn) { llegadaEn = -1f; Llega(); Agregar(Companero, "¡Hola! Ya estoy en mi círculo. ¿Empezamos?"); }
            if (respuestaEn > 0f && ahora >= respuestaEn) { respuestaEn = -1f; Agregar(Companero, Respuestas[(respuestas++) % Respuestas.Length]); }
        }

        static void Llega()
        {
            if (CompaneroEnSala) return;
            CompaneroEnSala = true;
            CompaneroDesde = Time.unscaledTime;
            if (Modo == ModoSala.Pareja) Aviso(Companero + " se unió a la sala.");
        }

        static void Aviso(string texto) { Agregar("", texto); }

        static void Agregar(string autor, string texto)
        {
            Mensajes.Add(new Mensaje { autor = autor, texto = texto });
            if (Mensajes.Count > MaxMensajes) Mensajes.RemoveAt(0);
        }

        // ------------------------------------------------------------------ simulación (se reemplaza por la red)
        static float llegadaEn = -1f, respuestaEn = -1f;
        static int respuestas;
        static readonly string[] Respuestas =
        {
            "¡Te leo! Yo veo el Reverso, tú el Anverso.",
            "Cuando estés lista, pulsa Enter y entramos al cuaderno.",
            "Recuerda: allá dentro solo podremos hablar con las tarjetas.",
            "¡Qué emoción! Nos vemos en el Nivel 1."
        };

        // Quien crea la sala espera unos segundos a que su compañero entre con el código.
        static void ProgramarLlegada() { if (!CompaneroEnSala) llegadaEn = Time.unscaledTime + Random.Range(3.5f, 6f); }

        // Quien se une encuentra al anfitrión ya esperando en su círculo.
        static void EntrarEnSalaAjena()
        {
            Llega();
            Agregar(Companero, "¡Hola, Lumo! Te espero en mi círculo dorado.");
        }

        static void ProgramarRespuesta() { if (Conectado && respuestaEn < 0f) respuestaEn = Time.unscaledTime + Random.Range(1.2f, 2.4f); }
    }
}
