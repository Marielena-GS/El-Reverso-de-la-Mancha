using System;
using System.IO;
using UnityEngine;

namespace ElReverso.Core
{
    // Datos que se guardan (GDD 7.22). JSON legible con JsonUtility, sin datos personales.
    [Serializable]
    public class SaveData
    {
        public const int VersionActual = 2;

        public int version = VersionActual;
        public int nivelMaximo;                 // último nivel completado (0 a 3)
        public bool[] sellos = new bool[6];     // sellos pegados en el Diario de Recuerdos
        public bool reducirMovimiento;
        public bool altoContraste;
        public bool reducirPeligros;
        public bool tutorialNuma, tutorialLumo;   // ya se completó el tutorial guiado de cada personaje
        public float tiempoJugado;              // segundos (estadística de playtest)
        public int tropiezos;                   // veces que alguien cayó en un charco o al vacío
        public int fantasmitasAhuyentados;
        public string fecha = "";
    }

    // Guardado y carga con escritura segura: primero un archivo temporal, luego File.Replace,
    // que conserva la copia anterior como save.bak. Si save.json está dañado se lee save.bak.
    // Se suscribe a los eventos del juego y guarda sola (el resto del código no la conoce).
    public static class SaveSystem
    {
        public static SaveData Datos = new SaveData();
        static bool suscrito;
        static float inicioSesion;

        static string Carpeta { get { return Application.persistentDataPath; } }
        public static string Ruta { get { return Path.Combine(Carpeta, "save.json"); } }
        static string RutaTmp { get { return Path.Combine(Carpeta, "save.tmp"); } }
        static string RutaBak { get { return Path.Combine(Carpeta, "save.bak"); } }

        public static void Iniciar()
        {
            if (!suscrito)
            {
                suscrito = true;
                EventManager.Subscribe<LevelCompleted>(AlCompletarNivel);
                EventManager.Subscribe<StickerPasted>(AlPegarSello);
                EventManager.Subscribe<SettingsChanged>(AlCambiarAjuste);
                EventManager.Subscribe<PlayerRespawned>(AlTropezar);
                EventManager.Subscribe<GhostRepelled>(AlAhuyentar);
            }
            inicioSesion = Time.realtimeSinceStartup;
            bool habia = Cargar();
            EventManager.Publish(new GameLoaded(Datos.version, habia));
        }

        public static void Detener()
        {
            if (!suscrito) return;
            suscrito = false;
            EventManager.Unsubscribe<LevelCompleted>(AlCompletarNivel);
            EventManager.Unsubscribe<StickerPasted>(AlPegarSello);
            EventManager.Unsubscribe<SettingsChanged>(AlCambiarAjuste);
            EventManager.Unsubscribe<PlayerRespawned>(AlTropezar);
            EventManager.Unsubscribe<GhostRepelled>(AlAhuyentar);
        }

        // ---------------------------------------------------------------- escribir
        public static bool Guardar()
        {
            try
            {
                Datos.version = SaveData.VersionActual;
                Datos.tiempoJugado += Time.realtimeSinceStartup - inicioSesion;
                inicioSesion = Time.realtimeSinceStartup;
                Datos.fecha = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                Directory.CreateDirectory(Carpeta);
                File.WriteAllText(RutaTmp, JsonUtility.ToJson(Datos, true));
                if (File.Exists(Ruta)) File.Replace(RutaTmp, Ruta, RutaBak);
                else File.Move(RutaTmp, Ruta);
                EventManager.Publish(new GameSaved(Datos.version));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("No se pudo guardar la partida: " + e.Message);
                return false;
            }
        }

        // ---------------------------------------------------------------- leer
        // Devuelve true si había una partida válida (en save.json o en save.bak).
        public static bool Cargar()
        {
            SaveData d = Leer(Ruta);
            if (d == null) d = Leer(RutaBak);
            if (d == null) { Datos = new SaveData(); return false; }
            Datos = Migrar(d);
            return true;
        }

        static SaveData Leer(string ruta)
        {
            try
            {
                if (!File.Exists(ruta)) return null;
                SaveData d = JsonUtility.FromJson<SaveData>(File.ReadAllText(ruta));
                if (d == null || d.sellos == null) return null;
                return d;
            }
            catch (Exception) { return null; }
        }

        // Versionado: un archivo de una versión anterior se completa sin perder sellos ni ajustes.
        static SaveData Migrar(SaveData d)
        {
            if (d.sellos.Length != 6)
            {
                bool[] n = new bool[6];
                Array.Copy(d.sellos, n, Math.Min(d.sellos.Length, 6));
                d.sellos = n;
            }
            if (d.version < 2) { d.reducirPeligros = false; d.fantasmitasAhuyentados = 0; }
            d.version = SaveData.VersionActual;
            return d;
        }

        public static void NuevaPartida()
        {
            Datos = new SaveData();
            Guardar();
        }

        // ---------------------------------------------------------------- eventos
        static void AlCompletarNivel(LevelCompleted e) { Datos.nivelMaximo = Mathf.Max(Datos.nivelMaximo, e.nivel); Guardar(); }
        static void AlPegarSello(StickerPasted e) { if (e.id >= 0 && e.id < 6) Datos.sellos[e.id] = true; Guardar(); }
        static void AlTropezar(PlayerRespawned e) { Datos.tropiezos++; }
        static void AlAhuyentar(GhostRepelled e) { Datos.fantasmitasAhuyentados++; }
        static void AlCambiarAjuste(SettingsChanged e)
        {
            if (e.clave == 0) Datos.reducirMovimiento = e.valor;
            else if (e.clave == 1) Datos.altoContraste = e.valor;
            else if (e.clave == 2) Datos.reducirPeligros = e.valor;
            Guardar();
        }
    }
}
