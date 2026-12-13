using UnityEngine;

/// <summary>
/// Chute de neige autour du joueur (à placer sur le joueur, ajouté automatiquement par le générateur).
/// Les flocons s'arrêtent au toit : il ne neige pas dans la maison.
/// Le nombre de flocons suit la qualité graphique (QualiteJeu, touche F10 ou menu options) :
///  Élevée : comme avant (500 flocons/s, rayon 16 m, collisions) ;
///  Moyenne : 40 % des flocons, rayon 13 m ; Basse : 12 % des flocons, rayon 9 m, sans collision avec le décor
///  (les flocons plus gros compensent un peu le manque de densité).
/// </summary>
public class ChuteDeNeige : MonoBehaviour
{
    public float hauteur = 11f;
    public float rayon = 16f;
    public float densite = 500f;

    // réglages par qualité : { part des flocons, rayon, taille des flocons, nombre maximum de particules }
    static readonly float[] PART = { 1f, 0.4f, 0.12f };
    static readonly float[] RAYON = { 1f, 0.8f, 0.55f };      // multiplicateur du rayon
    static readonly float[] TAILLE = { 1f, 1.2f, 1.6f };
    static readonly int[] MAX_PART = { 6000, 2500, 700 };

    ParticleSystem ps;
    int niveauApplique = -1;

    void Start()
    {
        var go = new GameObject("Flocons");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, hauteur, 0f);
        go.transform.localRotation = Quaternion.identity;

        ps = go.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.loop = true;
        main.startLifetime = 7f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
        main.startColor = new Color(1f, 1f, 1f, 0.9f);
        main.maxParticles = 6000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var em = ps.emission;
        em.rateOverTime = densite;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(rayon * 2f, 1f, rayon * 2f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        vel.y = new ParticleSystem.MinMaxCurve(-2.1f, -1.9f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);

        var col = ps.collision;
        col.enabled = true;
        col.type = ParticleSystemCollisionType.World;
        col.mode = ParticleSystemCollisionMode.Collision3D;
        col.quality = ParticleSystemCollisionQuality.Low;
        col.dampen = 1f;
        col.lifetimeLoss = 1f;

        var rend = go.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        rend.material = new Material(sh);
        rend.material.color = Color.white;

        // Tout flocon qui entre dans le volume de la maison est supprimé (il ne neige pas à l'intérieur)
        var trig = ps.trigger;
        trig.enabled = true;
        trig.inside = ParticleSystemOverlapAction.Kill;
        trig.outside = ParticleSystemOverlapAction.Ignore;
        trig.enter = ParticleSystemOverlapAction.Ignore;
        trig.exit = ParticleSystemOverlapAction.Ignore;
        var zone = GameObject.Find("Zone_interieure_neige");
        if (zone != null)
            foreach (var c in zone.GetComponents<Collider>())
                trig.AddCollider(c);

        ps.Play();
        AppliquerQualite();
    }

    void Update()
    {
        // le niveau peut changer à tout moment (F10, menu options)
        if ((int)QualiteJeu.Actuel != niveauApplique) AppliquerQualite();
    }

    void AppliquerQualite()
    {
        if (ps == null) return;
        int n = Mathf.Clamp((int)QualiteJeu.Actuel, 0, 2);
        niveauApplique = n;

        var main = ps.main;
        main.maxParticles = MAX_PART[n];
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f * TAILLE[n], 0.09f * TAILLE[n]);

        var em = ps.emission;
        em.rateOverTime = densite * PART[n];

        var shape = ps.shape;
        shape.scale = new Vector3(rayon * RAYON[n] * 2f, 1f, rayon * RAYON[n] * 2f);

        // la collision avec le décor est le plus gros coût des flocons : coupée en Basse
        // (le sol est opaque, les flocons passent dessous sans qu'on les voie ; la maison reste protégée par la zone qui les supprime)
        var col = ps.collision;
        col.enabled = n < 2;

        // les flocons déjà en l'air : on ne garde que ceux qui rentrent dans le nouveau maximum
        // (ils disparaissent d'eux-mêmes, aucun trou visible)
    }
}
