using System.Collections;
using UnityEngine;

/// <summary>
/// Moteur de la voiture de papa : ronronne au ralenti, étouffé quand le joueur est dans le bâtiment.
/// Partir(duree) : le moteur monte dans les tours puis s'éloigne et se tait. Ajouté automatiquement par Voiture3D.
/// </summary>
public class SonVoiture : MonoBehaviour
{
    public float volumeBase = 0.45f;
    public float regime = 1f;   // multiplicateur de hauteur du moteur (ex. 1,3 en marche arrière)

    AudioSource src;
    AudioLowPassFilter filtre;
    Transform ecoute;
    float facteur = 1f;       // 1 = plein volume, descend à 0 quand la voiture s'en va
    float hauteur = 1f;

    void Awake()
    {
        src = gameObject.AddComponent<AudioSource>();
        filtre = gameObject.AddComponent<AudioLowPassFilter>();
        src.clip = SonsProcedural.Get(Son.MoteurVoiture);
        src.loop = true;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 3f;
        src.maxDistance = 45f;
        src.dopplerLevel = 0.3f;
        src.volume = volumeBase;
        filtre.cutoffFrequency = 12000f;
        src.Play();
    }

    void Update()
    {
        if (ecoute == null)
        {
            var cam = Camera.main;
            if (cam != null) ecoute = cam.transform;
        }
        bool dedans = ecoute != null && Interieur.Contient(ecoute.position);
        filtre.cutoffFrequency = Mathf.MoveTowards(filtre.cutoffFrequency, dedans ? 700f : 12000f, 30000f * Time.unscaledDeltaTime);
        src.volume = volumeBase * facteur * (dedans ? 0.6f : 1f);
        src.pitch = hauteur * regime;
    }

    public void Partir(float duree)
    {
        StartCoroutine(Depart(duree));
    }

    IEnumerator Depart(float duree)
    {
        for (float t = 0f; t < duree; t += Time.deltaTime)
        {
            float k = t / duree;
            hauteur = 1f + 0.9f * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, k * 2f));
            facteur = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, k));
            yield return null;
        }
        facteur = 0f;
    }
}
