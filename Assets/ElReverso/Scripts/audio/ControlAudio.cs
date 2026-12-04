using UnityEngine;

public class ControlAudio : MonoBehaviour
{
    public AudioSource audioHistoria;
    public AudioSource audioJuego;

    void Start()
    {
        audioHistoria.Play();
    }

    public void IniciarMusicaJuego()
    {
        audioHistoria.Stop();
        audioJuego.Play();
    }
}