// Assets/Editor/PiotrModele.cs
// Menu : Maison > 3. Générer Piotr (prefab)
// Crée Assets/Prefabs/Piotr.prefab : l'oncle Piotr, chasseur, ~1,85 m, pivot aux pieds.
// Aucun asset externe : tout est fait de primitives, comme le reste du projet.
#if UNITY_EDITOR   // outil d'éditeur : exclu du jeu construit (sinon le .exe ne se compile pas)
using System.IO;
using UnityEditor;
using UnityEngine;

public static class PiotrModele
{
    const string DOSSIER_PREFAB = "Assets/Prefabs";
    const string DOSSIER_MAT = "Assets/Materials/Piotr";

    [MenuItem("Maison/3. Générer Piotr (prefab)")]
    public static void Generer()
    {
        Directory.CreateDirectory(Application.dataPath + "/Prefabs");
        Directory.CreateDirectory(Application.dataPath + "/Materials/Piotr");
        AssetDatabase.Refresh();

        // Matériaux
        Material peau    = Mat("Peau",     new Color(0.80f, 0.60f, 0.50f), 0.15f);
        Material manteau = Mat("Manteau",  new Color(0.25f, 0.30f, 0.18f), 0.05f); // laine vert sombre
        Material pantalon= Mat("Pantalon", new Color(0.20f, 0.17f, 0.13f), 0.05f);
        Material valenki = Mat("Valenki",  new Color(0.30f, 0.28f, 0.27f), 0.02f); // bottes de feutre
        Material cuir    = Mat("Cuir",     new Color(0.28f, 0.16f, 0.08f), 0.30f);
        Material fourrure= Mat("Fourrure", new Color(0.35f, 0.27f, 0.20f), 0.02f); // chapka
        Material barbe   = Mat("Barbe",    new Color(0.62f, 0.60f, 0.57f), 0.02f); // poivre et sel
        Material gant    = Mat("Gants",    new Color(0.10f, 0.08f, 0.07f), 0.10f);
        Material metal   = Mat("Metal",    new Color(0.12f, 0.12f, 0.13f), 0.60f);
        Material bois    = Mat("Bois",     new Color(0.38f, 0.22f, 0.10f), 0.35f);
        Material oeil    = Mat("Oeil",     new Color(0.05f, 0.04f, 0.04f), 0.50f);
        Material toile   = Mat("Toile",    new Color(0.36f, 0.33f, 0.22f), 0.02f); // sac

        GameObject racine = new GameObject("Piotr");

        // ---------- Jambes (pivot à la hanche, y = 0.92) ----------
        Transform jambeG = Pivot(racine.transform, "JambeG", new Vector3(-0.11f, 0.92f, 0));
        Transform jambeD = Pivot(racine.transform, "JambeD", new Vector3(0.11f, 0.92f, 0));
        foreach (Transform j in new[] { jambeG, jambeD })
        {
            Cube(j, "Cuisse", new Vector3(0, -0.22f, 0), new Vector3(0.18f, 0.46f, 0.21f), pantalon);
            Cube(j, "Mollet", new Vector3(0, -0.62f, 0.01f), new Vector3(0.19f, 0.36f, 0.22f), valenki);
            Cube(j, "Pied",   new Vector3(0, -0.87f, 0.05f), new Vector3(0.19f, 0.10f, 0.32f), valenki);
        }

        // ---------- Torse ----------
        Transform torse = Cube(racine.transform, "Torse", new Vector3(0, 1.25f, 0), new Vector3(0.48f, 0.60f, 0.29f), manteau);
        Cube(racine.transform, "BasManteau", new Vector3(0, 0.99f, 0), new Vector3(0.50f, 0.26f, 0.31f), manteau);
        Cube(racine.transform, "Ceinture",   new Vector3(0, 1.03f, 0), new Vector3(0.51f, 0.07f, 0.32f), cuir);
        Cube(racine.transform, "Boucle",     new Vector3(0, 1.03f, 0.165f), new Vector3(0.07f, 0.06f, 0.01f), metal);
        Cube(racine.transform, "Col",        new Vector3(0, 1.56f, 0), new Vector3(0.30f, 0.06f, 0.22f), fourrure);
        // couteau de chasse à la ceinture
        Cube(racine.transform, "EtuiCouteau", new Vector3(0.22f, 0.94f, 0.10f), new Vector3(0.05f, 0.20f, 0.03f), cuir);
        Cube(racine.transform, "MancheCouteau", new Vector3(0.22f, 1.07f, 0.10f), new Vector3(0.04f, 0.07f, 0.035f), bois);
        // cartouchière
        Cube(racine.transform, "Cartouchiere", new Vector3(-0.20f, 1.12f, 0.155f), new Vector3(0.16f, 0.07f, 0.03f), cuir);

        // ---------- Tête (pivot au cou, y = 1.62) ----------
        Transform tete = Pivot(racine.transform, "Tete", new Vector3(0, 1.62f, 0));
        Cyl(tete, "Cou", new Vector3(0, -0.01f, 0), new Vector3(0.12f, 0.04f, 0.12f), peau);
        Sph(tete, "Crane", new Vector3(0, 0.14f, 0), new Vector3(0.23f, 0.27f, 0.25f), peau);
        Cube(tete, "Barbe", new Vector3(0, 0.05f, 0.08f), new Vector3(0.20f, 0.14f, 0.11f), barbe);
        Cube(tete, "Moustache", new Vector3(0, 0.11f, 0.13f), new Vector3(0.14f, 0.03f, 0.04f), barbe);
        Cube(tete, "Nez", new Vector3(0, 0.14f, 0.135f), new Vector3(0.04f, 0.06f, 0.05f), peau);
        foreach (float s in new[] { -1f, 1f })
        {
            Sph(tete, "Oeil", new Vector3(0.05f * s, 0.18f, 0.115f), new Vector3(0.03f, 0.03f, 0.03f), oeil);
            Cube(tete, "Sourcil", new Vector3(0.05f * s, 0.205f, 0.12f), new Vector3(0.07f, 0.018f, 0.025f), barbe);
            // oreillettes de la chapka
            Cube(tete, "Oreillette", new Vector3(0.13f * s, 0.15f, 0), new Vector3(0.05f, 0.17f, 0.20f), fourrure);
        }
        Cyl(tete, "Chapka", new Vector3(0, 0.27f, 0), new Vector3(0.30f, 0.06f, 0.30f), fourrure);
        Cube(tete, "FrontChapka", new Vector3(0, 0.24f, 0.10f), new Vector3(0.24f, 0.05f, 0.08f), fourrure);

        // ---------- Bras (pivot à l'épaule, y = 1.50) ----------
        Transform brasG = null, brasD = null;
        foreach (float s in new[] { -1f, 1f })
        {
            Transform epaule = Pivot(racine.transform, s < 0 ? "BrasG" : "BrasD", new Vector3(0.31f * s, 1.50f, 0));
            Cube(epaule, "Bras", new Vector3(0, -0.16f, 0), new Vector3(0.14f, 0.34f, 0.15f), manteau);
            Transform coude = Pivot(epaule, "Avantbras", new Vector3(0, -0.32f, 0));
            Cube(coude, "Manche", new Vector3(0, -0.14f, 0), new Vector3(0.13f, 0.28f, 0.14f), manteau);
            Cube(coude, "Gant", new Vector3(0, -0.33f, 0), new Vector3(0.12f, 0.12f, 0.13f), gant);
            if (s < 0) brasG = epaule; else brasD = epaule;
        }

        // ---------- Sac à dos + carabine en bandoulière ----------
        Cube(racine.transform, "SacADos", new Vector3(0, 1.30f, -0.22f), new Vector3(0.34f, 0.42f, 0.16f), toile);
        Cube(racine.transform, "PocheSac", new Vector3(0, 1.20f, -0.31f), new Vector3(0.26f, 0.16f, 0.04f), cuir);
        Transform carabine = Pivot(racine.transform, "Carabine", new Vector3(0.10f, 1.25f, -0.33f));
        carabine.localRotation = Quaternion.Euler(0, 0, 12f);
        Cyl(carabine, "Canon", new Vector3(0, 0.30f, 0), new Vector3(0.035f, 0.38f, 0.035f), metal);
        Cube(carabine, "Fut", new Vector3(0, -0.20f, 0), new Vector3(0.06f, 0.36f, 0.09f), bois);
        Cube(carabine, "Crosse", new Vector3(0, -0.42f, 0.015f), new Vector3(0.07f, 0.10f, 0.12f), bois);

        // ---------- Script d'animation (voir PiotrAnimation.cs) ----------
        PiotrAnimation anim = racine.AddComponent<PiotrAnimation>();
        anim.brasG = brasG; anim.brasD = brasD;
        anim.jambeG = jambeG; anim.jambeD = jambeD;
        anim.torse = torse; anim.tete = tete;

        string chemin = DOSSIER_PREFAB + "/Piotr.prefab";
        PrefabUtility.SaveAsPrefabAsset(racine, chemin);
        Object.DestroyImmediate(racine);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Object prefab = AssetDatabase.LoadAssetAtPath<Object>(chemin);
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("Piotr généré : " + chemin + " (glisse-le dans une scène pour le voir).");
    }

    // ---------- Aides ----------
    static Material Mat(string nom, Color c, float lisse)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("HDRP/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh) { name = "Piotr_" + nom };
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", lisse);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", lisse);
        string chemin = DOSSIER_MAT + "/Piotr_" + nom + ".mat";
        AssetDatabase.DeleteAsset(chemin);
        AssetDatabase.CreateAsset(m, chemin);
        return m;
    }

    static Transform Pivot(Transform parent, string nom, Vector3 pos)
    {
        GameObject g = new GameObject(nom);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        return g.transform;
    }

    static Transform Forme(PrimitiveType type, Transform parent, string nom, Vector3 pos, Vector3 echelle, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = nom;
        Object.DestroyImmediate(g.GetComponent<Collider>()); // collider à ajouter plus tard sur la racine
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = echelle;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g.transform;
    }

    static Transform Cube(Transform p, string n, Vector3 pos, Vector3 e, Material m) { return Forme(PrimitiveType.Cube, p, n, pos, e, m); }
    static Transform Sph(Transform p, string n, Vector3 pos, Vector3 e, Material m) { return Forme(PrimitiveType.Sphere, p, n, pos, e, m); }
    static Transform Cyl(Transform p, string n, Vector3 pos, Vector3 e, Material m) { return Forme(PrimitiveType.Cylinder, p, n, pos, e, m); }
}
#endif
