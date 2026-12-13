using UnityEngine;

/// <summary>
/// Ambiance de la rue à Moscou : de temps en temps une voiture passe (de gauche à droite ou l'inverse).
/// Le bruit est étouffé quand le joueur est dans l'immeuble. Créé par le générateur de l'intro.
/// </summary>
public class AmbianceVoitures : MonoBehaviour
{
    public float premierPassage = 9f;
    public float intervalleMin = 14f;
    public float intervalleMax = 30f;

    AudioSource src;
    AudioLowPassFilter filtre;
    Transform ecoute;
    float prochain, debut, sens;
    bool enCours;

    void Start()
    {
        src = gameObject.AddComponent<AudioSource>();
        filtre = gameObject.AddComponent<AudioLowPassFilter>();
        src.clip = SonsProcedural.Get(Son.PassageVoiture);
        src.spatialBlend = 0f;
        src.playOnAwake = false;
        filtre.cutoffFrequency = 12000f;
        prochain = Time.time + premierPassage;
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        if (ecoute == null)
        {
            var cam = Camera.main;
            if (cam != null) ecoute = cam.transform;
        }

        if (!enCours && Time.time >= prochain)
        {
            enCours = true;
            debut = Time.time;
            sens = Random.value < 0.5f ? -1f : 1f;
            src.Play();
        }
        if (enCours)
        {
            float k = (Time.time - debut) / src.clip.length;
            if (k >= 1f)
            {
                enCours = false;
                prochain = Time.time + Random.Range(intervalleMin, intervalleMax);
            }
            else
            {
                src.panStereo = Mathf.Lerp(-0.85f * sens, 0.85f * sens, k);
            }
        }

        bool dedans = ecoute != null && Interieur.Contient(ecoute.position);
        filtre.cutoffFrequency = Mathf.MoveTowards(filtre.cutoffFrequency, dedans ? 650f : 12000f, 30000f * Time.unscaledDeltaTime);
        src.volume = dedans ? 0.35f : 0.8f;
    }
}
