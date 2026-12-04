using System.Collections.Generic;
using UnityEngine;

// Música y efectos del juego. Los sonidos están en Resources/Audio.
// PrototipoNivel1 lo crea al arrancar (el juego se arma por código, no hay que ponerlo en la escena).
public class AudioManager : MonoBehaviour
{
    public static AudioManager instancia;

    private AudioSource musica;
    private AudioSource efectos;
    private string musicaActual = "";
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    [Range(0f, 1f)] public float volumenMusica = 0.45f;
    [Range(0f, 1f)] public float volumenEfectos = 0.9f;

    // Crea el AudioManager si aún no existe.
    public static AudioManager Asegurar()
    {
        if (instancia == null) new GameObject("Audio").AddComponent<AudioManager>();
        return instancia;
    }

    // Atajos seguros: no hacen nada si el audio no existe.
    public static void Efecto(string nombre) { if (instancia != null) instancia.ReproducirEfecto(nombre); }
    public static void Musica(string nombre) { if (instancia != null) instancia.ReproducirMusica(nombre); }

    private void Awake()
    {
        if (instancia == null)
        {
            instancia = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        AudioSource[] fuentes = GetComponents<AudioSource>();

        if (fuentes.Length < 2)
        {
            musica = gameObject.AddComponent<AudioSource>();
            efectos = gameObject.AddComponent<AudioSource>();
        }
        else
        {
            musica = fuentes[0];
            efectos = fuentes[1];
        }

        musica.loop = true;
        musica.playOnAwake = false;
        efectos.playOnAwake = false;
        musica.volume = volumenMusica;
        efectos.volume = volumenEfectos;
    }

    AudioClip Clip(string nombre)
    {
        AudioClip clip;
        if (!clips.TryGetValue(nombre, out clip))
        {
            clip = Resources.Load<AudioClip>("Audio/" + nombre);
            clips[nombre] = clip;
            if (clip == null) Debug.LogWarning("No se encontró el audio: " + nombre);
        }
        return clip;
    }

    // Cambia la música de fondo. Si ya está sonando la misma, no la reinicia.
    public void ReproducirMusica(string nombre)
    {
        if (nombre == musicaActual && musica.isPlaying) return;
        AudioClip clip = Clip(nombre);
        if (clip == null) return;
        musicaActual = nombre;
        musica.Stop();
        musica.clip = clip;
        musica.loop = true;
        musica.volume = volumenMusica;
        musica.Play();
    }

    public void ReproducirEfecto(string nombre)
    {
        AudioClip clip = Clip(nombre);
        if (clip != null) efectos.PlayOneShot(clip, volumenEfectos);
    }
}
