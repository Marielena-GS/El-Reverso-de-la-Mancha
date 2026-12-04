using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instancia;

    private AudioSource musica;
    private AudioSource efectos;

    private void Start()
    {
        ReproducirMusica("historia");
    }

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
    }

    public void ReproducirMusica(string nombre)
    {
        AudioClip clip = Resources.Load<AudioClip>("Audio/" + nombre);

        if (clip != null)
        {
            musica.Stop();
            musica.clip = clip;
            musica.loop = true;
            musica.Play();

            Debug.Log("Reproduciendo música: " + nombre);
        }
        else
        {
            Debug.LogWarning("No se encontró el audio: " + nombre);
        }
    }

    public void ReproducirEfecto(string nombre)
    {
        AudioClip clip = Resources.Load<AudioClip>("Audio/" + nombre);

        if (clip != null)
        {
            efectos.PlayOneShot(clip);
        }
        else
        {
            Debug.LogWarning("No se encontró el audio: " + nombre);
        }
    }
}

