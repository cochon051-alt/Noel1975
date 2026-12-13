using UnityEngine;

/// <summary>
/// Petite voiture soviétique (genre Volga) faite de volumes simples : carrosserie, vitres, roues, phares allumés, neige sur le toit.
/// Axes locaux : +X = avant, +Y = haut. Utilisée dans l'intro Moscou et à l'arrivée devant la maison.
/// </summary>
public static class Voiture3D
{
    static Shader Lit()
    {
        var s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("HDRP/Lit");
        if (s == null) s = Shader.Find("Standard");
        return s;
    }

    static Material Mat(string n, Color c, float smooth, float metal, Color? emit)
    {
        var m = new Material(Lit()) { name = n };
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (emit.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value); }
        return m;
    }

    static GameObject Part(Transform g, PrimitiveType t, string n, Vector3 lp, Vector3 ls, Material m, Vector3 euler)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = n;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(g, false);
        go.transform.localPosition = lp;
        go.transform.localScale = ls;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    public static GameObject Build(Transform parent, Vector3 pos, float yRot, string name)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0f, yRot, 0f);

        var carro = Mat("Voiture_carrosserie", new Color(0.30f, 0.50f, 0.62f), 0.6f, 0.3f, null);
        var vitre = Mat("Voiture_vitre", new Color(0.05f, 0.07f, 0.09f), 0.9f, 0f, null);
        var chrome = Mat("Voiture_chrome", new Color(0.7f, 0.7f, 0.72f), 0.8f, 0.8f, null);
        var pneu = Mat("Voiture_pneu", new Color(0.05f, 0.05f, 0.05f), 0.2f, 0f, null);
        var phare = Mat("Voiture_phare", new Color(1f, 0.95f, 0.7f), 0.5f, 0f, new Color(2.2f, 2f, 1.2f));
        var feu = Mat("Voiture_feu", new Color(0.7f, 0.05f, 0.05f), 0.5f, 0f, new Color(1.5f, 0.1f, 0.1f));
        var neige = Mat("Voiture_neige", new Color(0.92f, 0.95f, 1f), 0.3f, 0f, null);
        var interieur = Mat("Voiture_interieur", new Color(0.25f, 0.2f, 0.15f), 0.2f, 0f, null);
        var peau = Mat("Voiture_peau", new Color(0.8f, 0.6f, 0.5f), 0.2f, 0f, null);
        var manteau = Mat("Voiture_manteau", new Color(0.2f, 0.18f, 0.16f), 0.1f, 0f, null);
        var fourrure = Mat("Voiture_fourrure", new Color(0.25f, 0.2f, 0.15f), 0.05f, 0f, null);

        // Carrosserie et habitacle
        Part(g.transform, PrimitiveType.Cube, "Caisse", new Vector3(0f, 0.62f, 0f), new Vector3(4.6f, 0.55f, 1.8f), carro, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Habitacle", new Vector3(-0.2f, 1.15f, 0f), new Vector3(2.5f, 0.55f, 1.6f), carro, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Toit", new Vector3(-0.2f, 1.45f, 0f), new Vector3(2.55f, 0.06f, 1.65f), carro, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Neige_toit", new Vector3(-0.2f, 1.5f, 0f), new Vector3(2.4f, 0.05f, 1.5f), neige, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Neige_capot", new Vector3(1.55f, 0.93f, 0f), new Vector3(1.2f, 0.04f, 1.5f), neige, Vector3.zero);

        // Vitres
        Part(g.transform, PrimitiveType.Cube, "Vitre_g", new Vector3(-0.2f, 1.15f, 0.81f), new Vector3(2.2f, 0.4f, 0.03f), vitre, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Vitre_d", new Vector3(-0.2f, 1.15f, -0.81f), new Vector3(2.2f, 0.4f, 0.03f), vitre, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Pare_brise", new Vector3(1.05f, 1.15f, 0f), new Vector3(0.04f, 0.4f, 1.4f), vitre, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Lunette", new Vector3(-1.46f, 1.15f, 0f), new Vector3(0.04f, 0.4f, 1.4f), vitre, Vector3.zero);

        // Roues, pare-chocs, phares, feux
        foreach (float x in new[] { 1.45f, -1.45f })
            foreach (float z in new[] { 0.92f, -0.92f })
                Part(g.transform, PrimitiveType.Cylinder, "Roue", new Vector3(x, 0.32f, z), new Vector3(0.64f, 0.11f, 0.64f), pneu, new Vector3(90f, 0f, 0f));
        Part(g.transform, PrimitiveType.Cube, "Pare_choc_av", new Vector3(2.35f, 0.4f, 0f), new Vector3(0.1f, 0.12f, 1.9f), chrome, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Pare_choc_ar", new Vector3(-2.35f, 0.4f, 0f), new Vector3(0.1f, 0.12f, 1.9f), chrome, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Calandre", new Vector3(2.31f, 0.65f, 0f), new Vector3(0.04f, 0.2f, 0.7f), chrome, Vector3.zero);
        foreach (float z in new[] { 0.6f, -0.6f })
        {
            Part(g.transform, PrimitiveType.Sphere, "Phare", new Vector3(2.3f, 0.72f, z), new Vector3(0.22f, 0.22f, 0.22f), phare, Vector3.zero);
            Part(g.transform, PrimitiveType.Cube, "Feu_ar", new Vector3(-2.31f, 0.72f, z), new Vector3(0.04f, 0.14f, 0.3f), feu, Vector3.zero);
            var l = new GameObject("Lumiere_phare");
            l.transform.SetParent(g.transform, false);
            l.transform.localPosition = new Vector3(2.4f, 0.72f, z);
            l.transform.localRotation = Quaternion.Euler(8f, 90f, 0f);
            var li = l.AddComponent<Light>();
            li.type = LightType.Spot;
            li.color = new Color(1f, 0.92f, 0.7f);
            li.intensity = 3f;
            li.range = 14f;
            li.spotAngle = 45f;
        }

        // Sièges et conducteur (papa, au volant : conduite à gauche, donc côté +Z)
        Part(g.transform, PrimitiveType.Cube, "Siege_conducteur", new Vector3(0.1f, 0.78f, 0.4f), new Vector3(0.5f, 0.3f, 0.5f), interieur, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Siege_passager", new Vector3(0.1f, 0.78f, -0.4f), new Vector3(0.5f, 0.3f, 0.5f), interieur, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Volant", new Vector3(0.65f, 1.0f, 0.4f), new Vector3(0.05f, 0.3f, 0.3f), chrome, new Vector3(0f, 0f, 20f));
        Part(g.transform, PrimitiveType.Cube, "Papa_torse", new Vector3(0.1f, 1.05f, 0.4f), new Vector3(0.3f, 0.5f, 0.42f), manteau, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Papa_tete", new Vector3(0.1f, 1.4f, 0.4f), new Vector3(0.22f, 0.24f, 0.22f), peau, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Papa_chapka", new Vector3(0.1f, 1.57f, 0.4f), new Vector3(0.3f, 0.14f, 0.3f), fourrure, Vector3.zero);

        // Maman attend sur le siège passager (écharpe rouge)
        var palto = Mat("Voiture_maman_manteau", new Color(0.25f, 0.3f, 0.42f), 0.1f, 0f, null);
        var cheveux = Mat("Voiture_maman_cheveux", new Color(0.3f, 0.18f, 0.1f), 0.1f, 0f, null);
        var echarpe = Mat("Voiture_maman_echarpe", new Color(0.65f, 0.1f, 0.1f), 0.1f, 0f, null);
        Part(g.transform, PrimitiveType.Cube, "Maman_torse", new Vector3(0.1f, 1.05f, -0.4f), new Vector3(0.3f, 0.5f, 0.42f), palto, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Maman_echarpe", new Vector3(0.1f, 1.3f, -0.4f), new Vector3(0.32f, 0.08f, 0.44f), echarpe, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Maman_tete", new Vector3(0.1f, 1.42f, -0.4f), new Vector3(0.22f, 0.24f, 0.22f), peau, Vector3.zero);
        Part(g.transform, PrimitiveType.Cube, "Maman_cheveux", new Vector3(0.08f, 1.54f, -0.4f), new Vector3(0.26f, 0.12f, 0.26f), cheveux, Vector3.zero);

        var col = g.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.75f, 0f);
        col.size = new Vector3(4.8f, 1.5f, 1.9f);
        g.AddComponent<SonVoiture>();   // bruit du moteur (ralenti ; il monte dans les tours quand la voiture part)
        return g;
    }
}
