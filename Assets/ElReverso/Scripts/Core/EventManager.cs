using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElReverso.Core
{
    // Event Manager (GDD 7.20): comunicación desacoplada. Quien emite no conoce a quien escucha.
    // Los eventos son struct de solo lectura (no generan basura). Los suscriptores se registran en
    // OnEnable y se retiran en OnDisable. La publicación es síncrona, dentro del mismo cuadro.
    public static class EventManager
    {
        static readonly Dictionary<Type, Delegate> tabla = new Dictionary<Type, Delegate>();

        // Anillo con las últimas publicaciones (tipo y hora), para la pantalla de desarrollo (F9).
        const int Max = 14;
        static readonly Type[] tipos = new Type[Max];
        static readonly float[] horas = new float[Max];
        static int total;

        public static void Subscribe<T>(Action<T> manejador) where T : struct
        {
            Type t = typeof(T);
            Delegate d;
            if (tabla.TryGetValue(t, out d)) tabla[t] = Delegate.Combine(d, manejador);
            else tabla[t] = manejador;
        }

        public static void Unsubscribe<T>(Action<T> manejador) where T : struct
        {
            Type t = typeof(T);
            Delegate d;
            if (!tabla.TryGetValue(t, out d)) return;
            d = Delegate.Remove(d, manejador);
            if (d == null) tabla.Remove(t); else tabla[t] = d;
        }

        public static void Publish<T>(T evento) where T : struct
        {
            Type t = typeof(T);
            tipos[total % Max] = t;
            horas[total % Max] = Time.time;
            total++;
            Delegate d;
            if (tabla.TryGetValue(t, out d))
            {
                Action<T> a = d as Action<T>;
                if (a != null) a(evento);
            }
        }

        // Se llama al cambiar de escena o al empezar de nuevo.
        public static void Clear() { tabla.Clear(); }

        public static int TiposConSuscriptores { get { return tabla.Count; } }
        public static int TotalPublicados { get { return total; } }

        public static string UltimosEventos(int n)
        {
            n = Mathf.Min(n, Mathf.Min(total, Max));
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = total - n; i < total; i++)
                sb.Append('[').Append(horas[i % Max].ToString("F1")).Append("s] ").AppendLine(tipos[i % Max].Name);
            return sb.ToString();
        }
    }
}
