using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plus le joueur descend vers la cave, plus tout s'assombrit : la lumière ambiante tombe presque à zéro,
/// les lumières du rez-de-chaussée s'atténuent (elles traversent le plancher, car elles n'ont pas d'ombres)
/// et la lumière de la lune s'éteint. Sans lampe de poche, on n'y voit presque rien.
/// À placer sur le joueur (ajouté par le générateur de la maison).
/// </summary>
public class AmbianceCave : MonoBehaviour
{
    public float niveauHaut = -0.3f;          // au-dessus : éclairage normal
    public float niveauBas = -2.2f;           // en dessous : obscurité complète
    public float ambianceCave = 0.006f;       // lumière ambiante dans la cave
    public float attenuationLumieres = 0.97f; // part de lumière retirée aux lampes du rez-de-chaussée
    // Brouillard noir de la cave (plus il est dense, moins on voit loin) :
    // sans lampe de poche on distingue à peine les choses à 3-4 m, avec la lampe on voit à une dizaine de mètres.
    public float brumeSansLampe = 0.30f;
    public float brumeAvecLampe = 0.09f;

    class Suivie
    {
        public Light l;
        public float i0;
    }

    readonly List<Suivie> maison = new List<Suivie>();
    readonly List<Suivie> soleil = new List<Suivie>();
    Color ambiantOrig, brouillardOrig;
    float densiteOrig;
    float densiteLampe;       // densité du brouillard de la cave (change en douceur quand on allume la lampe)

    void Start()
    {
        ambiantOrig = RenderSettings.ambientLight;
        brouillardOrig = RenderSettings.fogColor;
        densiteOrig = RenderSettings.fogDensity;
        densiteLampe = brumeSansLampe;
        foreach (var l in FindObjectsByType<Light>())
        {
            if (l.transform.IsChildOf(transform)) continue;
            if (l.type == LightType.Directional)
            {
                soleil.Add(new Suivie { l = l, i0 = l.intensity });
                continue;
            }
            float y = l.transform.position.y;
            if (y > -0.2f && y < 3f) maison.Add(new Suivie { l = l, i0 = l.intensity });
        }
    }

    void Update()
    {
        float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(niveauHaut, niveauBas, transform.position.y));
        RenderSettings.ambientLight = Color.Lerp(ambiantOrig, new Color(ambianceCave, ambianceCave, ambianceCave, 1f), k);
        RenderSettings.fogColor = Color.Lerp(brouillardOrig, Color.black, k);
        RenderSettings.fog = true;
        densiteLampe = Mathf.MoveTowards(densiteLampe, LampeDePoche.EstAllumee ? brumeAvecLampe : brumeSansLampe, 0.6f * Time.deltaTime);
        RenderSettings.fogDensity = Mathf.Lerp(densiteOrig, densiteLampe, k);
        for (int i = 0; i < maison.Count; i++)
            if (maison[i].l != null) maison[i].l.intensity = maison[i].i0 * (1f - attenuationLumieres * k);
        for (int i = 0; i < soleil.Count; i++)
            if (soleil[i].l != null) soleil[i].l.intensity = soleil[i].i0 * (1f - k);
    }

    void OnDestroy()
    {
        RenderSettings.ambientLight = ambiantOrig;
        RenderSettings.fogColor = brouillardOrig;
        RenderSettings.fogDensity = densiteOrig;
    }
}
