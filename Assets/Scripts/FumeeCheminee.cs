using UnityEngine;

/// <summary>
/// Fumée qui sort de la cheminée (toit). Le système de particules est fabriqué au démarrage : rien à importer.
/// Placé par le générateur sur l'objet « Fumee_cheminee », au sommet de la cheminée en pierre.
/// </summary>
public class FumeeCheminee : MonoBehaviour
{
    public float intensite = 1f;      // 0,5 = fumée légère, 2 = grosse fumée
    public Vector3 vent = new Vector3(0.35f, 0f, -0.15f);   // la fumée penche un peu avec le vent

    void Start()
    {
        var ps = gameObject.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(0.78f, 0.78f, 0.8f, 0.55f);
        main.maxParticles = 150;

        var em = ps.emission;
        em.rateOverTime = 7f * intensite;

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 8f;
        sh.radius = 0.15f;
        sh.rotation = new Vector3(-90f, 0f, 0f);    // le cône pointe vers le haut

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(vent.x * 0.4f, vent.x * 1.4f);
        vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.z = new ParticleSystem.MinMaxCurve(vent.z * 0.4f, vent.z * 1.4f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 0.25f;
        noise.scrollSpeed = 0.2f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.4f), new Keyframe(0.5f, 1.4f), new Keyframe(1f, 2.6f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(new Color(0.55f, 0.55f, 0.58f), 0f), new GradientColorKey(new Color(0.85f, 0.85f, 0.88f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.12f), new GradientAlphaKey(0.3f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;

        var rend = ps.GetComponent<ParticleSystemRenderer>();
        Shader sh2 = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh2 == null) sh2 = Shader.Find("Particles/Standard Unlit");
        if (sh2 == null) sh2 = Shader.Find("Sprites/Default");
        var mat = new Material(sh2);
        mat.mainTexture = RondDoux();
        // Rendu transparent pour le shader URP (ignoré par les autres shaders)
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;
        rend.material = mat;
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
        ps.Play();
    }

    // Petit nuage rond aux bords flous
    static Texture2D RondDoux()
    {
        const int S = 64;
        var t = new Texture2D(S, S, TextureFormat.RGBA32, true);
        t.wrapMode = TextureWrapMode.Clamp;
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                a *= 0.75f + 0.25f * Mathf.PerlinNoise(x * 0.15f, y * 0.15f);
                px[y * S + x] = new Color(1f, 1f, 1f, a);
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }
}
