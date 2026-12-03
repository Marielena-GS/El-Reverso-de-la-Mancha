using UnityEngine;

// Arranca el alfa solo al pulsar Play, sin necesidad de escena ni GameObject.
public static class Arranque
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar()
    {
        if (Object.FindFirstObjectByType<PrototipoNivel1>() == null)
            new GameObject("ElReverso").AddComponent<PrototipoNivel1>();
    }
}
