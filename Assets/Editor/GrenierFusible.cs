using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Au grenier :
///  - un cadran en verre (comme un compteur ancien, avec une vitre bombée) posé sur la première malle, avec un fusible en porcelaine derrière le verre ;
///  - un coupe-verre posé sur la deuxième malle (près de la lampe de poche) : il sera caché plus tard dans l'histoire.
/// Le coupe-verre découpe le verre du cadran (le verre se range dans l'inventaire), on prend le fusible, puis on peut remettre le verre
/// avec le message « Attention, c'est fragile. » (voir CadranFusible.cs).
/// Menu : Maison > 6d. Fusible, cadran en verre et coupe-verre (grenier). À lancer dans la scène « Maison ». Sans danger si on le relance.
/// </summary>
public static class GrenierFusible
{
    const string DIR = "Assets/Maison";
    const string DIR_MAT = DIR + "/Materials";
    const float H = 2.8f;
    const float EY = H + 0.15f;
    const float AY = EY + H + 0.15f;        // sol du grenier (identique à MaisonRezDeChaussee.cs)

    // Position du cadran : sur le couvercle de la malle 1 (x 1,0 -> 1,9 ; z 3,1 -> 3,6 ; dessus à AY + 0,58), tourné vers le couloir (+z)
    static readonly Vector3 POS_CADRAN = new Vector3(1.45f, AY + 0.76f, 3.40f);
    // Position du coupe-verre : sur le couvercle de la malle 2 (x 1,2 -> 2,1 ; z 5,4 -> 5,9), à côté de la lampe de poche
    static readonly Vector3 POS_COUPE_VERRE = new Vector3(1.32f, AY + 0.585f, 5.47f);

    [MenuItem("Maison/6d. Fusible, cadran en verre et coupe-verre (grenier)", false, 83)]
    public static void Installer()
    {
        // Il faut une maison dans la scène ouverte ; les malles servent seulement de repère (le cadran et le coupe-verre sont posés aux coordonnées prévues)
        if (GameObject.Find("Maison_RDC") == null && GameObject.Find("Grenier") == null && GameObject.Find("Etage") == null)
        {
            Debug.LogError("Grenier : aucune maison dans la scène ouverte (« " + EditorSceneManager.GetActiveScene().name + " »). " +
                           "Ouvre la scène « Maison » (Project > Assets > Scenes > Maison), puis relance ce menu.");
            return;
        }
        foreach (var n in new[] { "Malle_1_couvercle", "Malle_2_couvercle" })
            if (GameObject.Find(n) == null)
                Debug.LogWarning("Grenier : « " + n + " » introuvable dans la scène « " + EditorSceneManager.GetActiveScene().name + " » : le cadran / le coupe-verre sont posés " +
                                 "à l'endroit prévu (x 1,0 à 2,1 ; z 3,1 à 5,9 ; au-dessus du sol du grenier). Vérifie leur position dans la vue Scène.");
        GameObject ancien;
        while ((ancien = GameObject.Find("Grenier_fusible")) != null) Object.DestroyImmediate(ancien);

        var groupe = new GameObject("Grenier_fusible").transform;
        ConstruireCadran(groupe);
        ConstruireCoupeVerre(groupe);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Grenier : cadran en verre avec fusible sur la malle 1, coupe-verre sur la malle 2 (près de la lampe de poche). Enregistre la scène (Ctrl+S), puis Play.");
    }

    // ------------------------------------------------------------------ matériaux et formes
    static Material Mat(string nom, Color c, float lisse, float metal)
    {
        if (!AssetDatabase.IsValidFolder(DIR_MAT))
        {
            if (!AssetDatabase.IsValidFolder(DIR)) AssetDatabase.CreateFolder("Assets", "Maison");
            AssetDatabase.CreateFolder(DIR, "Materials");
        }
        string chemin = DIR_MAT + "/" + nom + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, chemin);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", lisse);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", lisse);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Verre : transparent, très lisse (rendu URP « Transparent »)
    static Material Verre()
    {
        var m = Mat("M_grenier_verre", new Color(0.72f, 0.87f, 0.92f, 0.16f), 0.95f, 0f);
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);                 // 1 = transparent
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
        if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Cube(Transform parent, string nom, Vector3 localPos, Vector3 taille, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nom;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = taille;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    // Cylindre dont l'axe est celui du monde Z (sens du regard du cadran) si axeZ, sinon Y ; localPos dans le repère du parent
    static GameObject Cyl(Transform parent, string nom, Vector3 localPos, float rayon, float epaisseur, Material m, Vector3 euler)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nom;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = new Vector3(rayon * 2f, epaisseur / 2f, rayon * 2f);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    // ------------------------------------------------------------------ cadran en verre avec fusible
    static void ConstruireCadran(Transform groupe)
    {
        var laiton = Mat("M_grenier_laiton", new Color(0.62f, 0.48f, 0.2f), 0.55f, 0.8f);
        var bois = Mat("M_grenier_bois_support", new Color(0.26f, 0.19f, 0.13f), 0.15f, 0f);
        var fond = Mat("M_grenier_cadran_fond", new Color(0.82f, 0.77f, 0.62f), 0.2f, 0f);
        var noir = Mat("M_grenier_cadran_noir", new Color(0.04f, 0.035f, 0.03f), 0.2f, 0f);
        var rouge = Mat("M_grenier_aiguille", new Color(0.65f, 0.1f, 0.08f), 0.3f, 0f);
        var porcelaine = Mat("M_grenier_fusible", new Color(0.93f, 0.9f, 0.8f), 0.45f, 0f);

        // Petit support de bois sur le couvercle de la malle (le cadran est incliné vers l'arrière)
        Cube(groupe, "Cadran_socle", new Vector3(POS_CADRAN.x, AY + 0.595f, POS_CADRAN.z - 0.01f), new Vector3(0.30f, 0.03f, 0.16f), bois);
        Cube(groupe, "Cadran_cale", new Vector3(POS_CADRAN.x, AY + 0.68f, POS_CADRAN.z - 0.085f), new Vector3(0.16f, 0.18f, 0.05f), bois);

        // Le cadran : un pivot incliné de 20° (le dessus penche vers l'arrière), dont le « devant » est +Z
        var pivot = new GameObject("Cadran_fusible").transform;
        pivot.SetParent(groupe, false);
        pivot.position = POS_CADRAN;
        pivot.rotation = Quaternion.Euler(-20f, 0f, 0f);
        var axeZ = new Vector3(90f, 0f, 0f);       // un cylindre (axe Y) tourné pour que son axe soit Z

        Cyl(pivot, "Cadran_boitier", new Vector3(0f, 0f, 0.0f), 0.15f, 0.05f, laiton, axeZ);               // boîtier en laiton
        Cyl(pivot, "Cadran_fond", new Vector3(0f, 0f, 0.0265f), 0.125f, 0.004f, fond, axeZ);                // fond crème
        // Graduations (9 traits autour du demi-cercle du haut) et aiguille au repos
        for (int i = 0; i < 9; i++)
        {
            float a = Mathf.Deg2Rad * (200f - i * 20f);
            Vector3 p = new Vector3(Mathf.Cos(a) * 0.098f, Mathf.Sin(a) * 0.098f, 0.0295f);
            var t = Cube(pivot, "Cadran_graduation", p, new Vector3(0.005f, 0.022f, 0.002f), noir);
            t.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Rad2Deg * a - 90f);
        }
        var aig = Cube(pivot, "Cadran_aiguille", new Vector3(-0.02f, 0.03f, 0.0305f), new Vector3(0.005f, 0.07f, 0.002f), rouge);
        aig.transform.localRotation = Quaternion.Euler(0f, 0f, 35f);

        // Le fusible : une cartouche de porcelaine à embouts de laiton, tenue par deux pinces, derrière le verre
        var fusible = new GameObject("Cadran_fusible_cartouche").transform;
        fusible.SetParent(pivot, false);
        fusible.localPosition = new Vector3(0f, -0.045f, 0.036f);
        Cyl(fusible, "Fusible_corps", Vector3.zero, 0.011f, 0.05f, porcelaine, new Vector3(0f, 0f, 90f));
        Cyl(fusible, "Fusible_embout_g", new Vector3(-0.028f, 0f, 0f), 0.0125f, 0.012f, laiton, new Vector3(0f, 0f, 90f));
        Cyl(fusible, "Fusible_embout_d", new Vector3(0.028f, 0f, 0f), 0.0125f, 0.012f, laiton, new Vector3(0f, 0f, 90f));
        Cube(fusible, "Fusible_pince_g", new Vector3(-0.034f, 0f, -0.006f), new Vector3(0.006f, 0.03f, 0.012f), laiton);
        Cube(fusible, "Fusible_pince_d", new Vector3(0.034f, 0f, -0.006f), new Vector3(0.006f, 0.03f, 0.012f), laiton);

        // Le verre : un disque très fin, légèrement bombé (un second disque plus petit devant), devant le fond
        var vitre = new GameObject("Cadran_verre").transform;
        vitre.SetParent(pivot, false);
        vitre.localPosition = Vector3.zero;
        var verre = Verre();
        var v1 = Cyl(vitre, "Verre_disque", new Vector3(0f, 0f, 0.041f), 0.128f, 0.004f, verre, axeZ);
        var v2 = Cyl(vitre, "Verre_bombe", new Vector3(0f, 0f, 0.046f), 0.1f, 0.004f, verre, axeZ);
        v1.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        v2.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // Cerclage de laiton : un anneau de 24 petits blocs autour du verre
        for (int i = 0; i < 24; i++)
        {
            float a = Mathf.Deg2Rad * (i * 15f);
            var c = Cube(pivot, "Verre_cerclage", new Vector3(Mathf.Cos(a) * 0.14f, Mathf.Sin(a) * 0.14f, 0.036f), new Vector3(0.04f, 0.014f, 0.024f), laiton);
            c.transform.localRotation = Quaternion.Euler(0f, 0f, i * 15f + 90f);
        }

        // Interaction
        var bc = pivot.gameObject.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0f, 0.02f);
        bc.size = new Vector3(0.3f, 0.3f, 0.08f);
        var cad = pivot.gameObject.AddComponent<CadranFusible>();
        cad.vitre = vitre.gameObject;
        cad.fusibleVisuel = fusible.gameObject;
        cad.vitreEnPlace = true;
        cad.fusiblePresent = true;
        EditorUtility.SetDirty(cad);
    }

    // ------------------------------------------------------------------ coupe-verre
    static void ConstruireCoupeVerre(Transform groupe)
    {
        var acier = Mat("M_grenier_acier", new Color(0.62f, 0.63f, 0.66f), 0.5f, 0.85f);
        var acierSombre = Mat("M_grenier_acier_sombre", new Color(0.3f, 0.31f, 0.33f), 0.4f, 0.85f);

        // Posé à plat sur la malle, le manche dans le sens de la profondeur (z) : manche en acier, boule au bout, tête avec la petite molette
        var root = new GameObject("Coupe_verre").transform;
        root.SetParent(groupe, false);
        root.position = POS_COUPE_VERRE + new Vector3(0f, 0.0085f, 0f);
        root.rotation = Quaternion.Euler(0f, 18f, 0f);

        Cyl(root, "Manche", Vector3.zero, 0.0075f, 0.14f, acier, new Vector3(90f, 0f, 0f));
        var boule = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(boule.GetComponent<Collider>());
        boule.name = "Boule";
        boule.transform.SetParent(root, false);
        boule.transform.localPosition = new Vector3(0f, 0f, -0.075f);
        boule.transform.localScale = Vector3.one * 0.022f;
        boule.GetComponent<MeshRenderer>().sharedMaterial = acierSombre;
        Cube(root, "Tete", new Vector3(0f, 0f, 0.083f), new Vector3(0.012f, 0.012f, 0.026f), acierSombre);
        Cyl(root, "Molette", new Vector3(0f, -0.0065f, 0.092f), 0.0065f, 0.002f, acier, new Vector3(0f, 0f, 90f));

        var bc = root.gameObject.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0f, 0.005f);
        bc.size = new Vector3(0.06f, 0.04f, 0.2f);
        bc.isTrigger = true;
        var r = root.gameObject.AddComponent<Ramassable>();
        r.nom = CadranFusible.Cutter;
        r.couleur = new Color(0.62f, 0.63f, 0.66f);
    }
}
