using UnityEngine;

/// <summary>
/// Vieux poste de radio : il joue en boucle une berceuse de Noël désaccordée (générée par SonsProcedural).
/// E : allumer / éteindre. Le son s'entend dans les pièces voisines, étouffé à travers un plancher (cave, étage).
/// </summary>
public class Radio : MonoBehaviour, IInteractable
{
    public bool allumee = true;
    public float volume = 0.55f;
    public float portee = 16f;

    AudioSource src;
    AudioLowPassFilter filtre;
    Transform ecoute;

    void Start()
    {
        src = gameObject.AddComponent<AudioSource>();
        filtre = gameObject.AddComponent<AudioLowPassFilter>();
        src.clip = SonsProcedural.Get(Son.Musique);
        src.loop = true;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 1.5f;
        src.maxDistance = portee;
        src.dopplerLevel = 0f;
        src.volume = volume;
        src.mute = !allumee;
        filtre.cutoffFrequency = 22000f;
        src.Play();
    }

    void Update()
    {
        if (src == null) return;
        if (ecoute == null)
        {
            var cam = Camera.main;
            if (cam == null) return;
            ecoute = cam.transform;
        }
        // Étouffé quand le joueur est à la cave ou à l'étage
        float dy = ecoute.position.y - transform.position.y;
        bool autreNiveau = dy < -1.6f || dy > 2.0f;
        filtre.cutoffFrequency = Mathf.MoveTowards(filtre.cutoffFrequency, autreNiveau ? 500f : 22000f, 40000f * Time.unscaledDeltaTime);
        src.volume = Mathf.MoveTowards(src.volume, volume * (autreNiveau ? 0.55f : 1f), Time.unscaledDeltaTime);
    }

    public void Interagir()
    {
        allumee = !allumee;
        if (src != null) src.mute = !allumee;
        SonsProcedural.Jouer3D(Son.Clic, transform.position, 0.8f);
        Inventaire.Message(allumee ? "Radio allumée" : "Radio éteinte");
    }
}
