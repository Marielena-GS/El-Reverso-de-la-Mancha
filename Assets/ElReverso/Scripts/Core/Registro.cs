using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace ElReverso.Core
{
    // Registro de desarrollo: guarda las últimas líneas en memoria (para la pantalla F9) y, aparte,
    // escribe las excepciones y errores en un archivo (registro.txt en la carpeta de datos del juego).
    public static class Registro
    {
        const int Max = 16;
        static readonly string[] lineas = new string[Max];
        static int total;
        static string ruta;
        static bool iniciado;

        public static void Escribir(string linea)
        {
            lineas[total % Max] = linea;
            total++;
        }

        // Devuelve las últimas n líneas, de la más antigua a la más reciente.
        public static string Ultimas(int n)
        {
            n = Mathf.Min(n, Mathf.Min(total, Max));
            StringBuilder sb = new StringBuilder();
            for (int i = total - n; i < total; i++) sb.AppendLine(lineas[i % Max]);
            return sb.ToString();
        }

        // Escribe en registro.txt todo error o excepción (la lectura/escritura de archivos va con try/catch).
        public static void IniciarArchivo()
        {
            if (iniciado) return;
            iniciado = true;
            try
            {
                ruta = Path.Combine(Application.persistentDataPath, "registro.txt");
                File.AppendAllText(ruta, "---- " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " inicio ----\n");
                Application.logMessageReceived += AlRegistrar;
            }
            catch (Exception) { ruta = null; }
        }

        static void AlRegistrar(string mensaje, string pila, LogType tipo)
        {
            if (tipo != LogType.Exception && tipo != LogType.Error) return;
            try { File.AppendAllText(ruta, tipo + ": " + mensaje + "\n" + pila + "\n"); }
            catch (Exception) { }
        }
    }
}
