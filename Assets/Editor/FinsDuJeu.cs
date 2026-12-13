using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Menu Maison > 6g : mort-aux-rats sous l'évier, cuillère en bois sur la table, marmite de soupe.</summary>
public static class FinsDuJeu
{
    const string DIR_MAT = "Assets/Maison/Materials";

    [MenuItem("Maison/6g. Fins : mort-aux-rats, cuillère et soupe", false, 86)]
    public static void Installer()
    {
        if (GameObject.Find("Maison_RDC") == null) { Debug.LogError("Ouvre la scène « Maison », puis relance ce menu."); return; }
        GameObject ancien;
        while ((ancien = GameObject.Find("Fins_objets")) != null) Object.DestroyImmediate(ancien);
        if (!AssetDatabase.IsValidFolder("Assets/Maison")) AssetDatabase.CreateFolder("Assets", "Maison");
        if (!AssetDatabase.IsValidFolder(DIR_MAT)) AssetDatabase.CreateFolder("Assets/Maison", "Materials");
        var g = new GameObject("Fins_objets").transform;

        var carton = Mat("M_rat_carton", new Color(0.78f, 0.66f, 0.2f));
        var noir = Mat("M_rat_noir", new Color(0.04f, 0.03f, 0.03f));
        var rouge = Mat("M_rat_rouge", new Color(0.7f, 0.05f, 0.03f));
        var bois = Mat("M_cuillere", new Color(0.62f, 0.43f, 0.22f));
        var soupe = Mat("M_soupe", new Color(0.5f, 0.18f, 0.08f));
        var blanc = Mat("M_poudre", new Color(0.92f, 0.92f, 0.88f));

        // Paquet sous l'évier, à l'avant du meuble bas (il faut ouvrir la porte : « 5. Finitions » doit avoir été appliqué)
        float y = 0.04f;                       // sinon : posé au fond du meuble
        Bounds zoneRat = new Bounds(new Vector3(1.5f, 0.4f, 8.45f), new Vector3(0.2f, 0.8f, 0.2f));
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            var b = r.bounds;
            if (b.Intersects(zoneRat) && b.size.y < 0.08f && b.size.x > 0.3f && b.max.y < 0.7f && b.max.y > y) y = b.max.y;
        }
        var rat = Vide(g, "Mort_aux_rats", new Vector3(1.5f, y + 0.004f, 8.38f));
        Forme(PrimitiveType.Cube, rat, new Vector3(0f, 0.09f, 0f), new Vector3(0.13f, 0.18f, 0.07f), carton);
        Forme(PrimitiveType.Cube, rat, new Vector3(0f, 0.09f, -0.037f), new Vector3(0.11f, 0.07f, 0.004f), rouge);
        Forme(PrimitiveType.Sphere, rat, new Vector3(0f, 0.09f, -0.041f), new Vector3(0.06f, 0.032f, 0.004f), noir);   // le rat
        Ramasse(rat, "Mort-aux-rats", new Color(0.78f, 0.66f, 0.2f), new Vector3(0f, 0.09f, 0f), new Vector3(0.16f, 0.2f, 0.1f));

        var cuillere = Vide(g, "Cuillere_en_bois", new Vector3(5.2f, 0.812f, 5.78f));
        Forme(PrimitiveType.Cube, cuillere, new Vector3(0f, 0f, 0f), new Vector3(0.25f, 0.016f, 0.022f), bois);
        Forme(PrimitiveType.Sphere, cuillere, new Vector3(0.15f, 0.003f, 0f), new Vector3(0.09f, 0.024f, 0.06f), bois);
        Ramasse(cuillere, "Cuillère en bois", new Color(0.62f, 0.43f, 0.22f), new Vector3(0.03f, 0.02f, 0f), new Vector3(0.34f, 0.08f, 0.12f));

        var marmite = Vide(g, "Soupe_marmite", new Vector3(1.975f, 1.08f, 8.425f));
        var s = Forme(PrimitiveType.Cylinder, marmite, new Vector3(0f, 0.004f, 0f), new Vector3(0.21f, 0.003f, 0.21f), soupe);
        var p = Forme(PrimitiveType.Cylinder, marmite, new Vector3(0.015f, 0.009f, -0.01f), new Vector3(0.11f, 0.002f, 0.11f), blanc);
        s.SetActive(false);
        p.SetActive(false);
        var bc = marmite.gameObject.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.3f, 0.2f, 0.3f);
        bc.center = new Vector3(0f, -0.04f, 0f);
        bc.isTrigger = true;
        var sm = marmite.gameObject.AddComponent<SoupeMarmite>();
        sm.soupe = s;
        sm.poudre = p;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Objets des fins installés. Enregistre la scène (Ctrl+S), puis Play.");
    }

    static Material Mat(string nom, Color c)
    {
        string chemin = DIR_MAT + "/" + nom + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, chemin);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Transform Vide(Transform parent, string nom, Vector3 pos)
    {
        var t = new GameObject(nom).transform;
        t.SetParent(parent, false);
        t.position = pos;
        return t;
    }

    static GameObject Forme(PrimitiveType type, Transform parent, Vector3 pos, Vector3 taille, Material m)
    {
        var go = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = taille;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    static void Ramasse(Transform t, string nom, Color c, Vector3 centre, Vector3 taille)
    {
        var bc = t.gameObject.AddComponent<BoxCollider>();
        bc.center = centre;
        bc.size = taille;
        bc.isTrigger = true;
        var r = t.gameObject.AddComponent<Ramassable>();
        r.nom = nom;
        r.couleur = c;
    }
}
