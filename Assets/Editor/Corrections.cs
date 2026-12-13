using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Menu Maison > 6h : cave fermée à clé, cadres qui ne clignotent plus, planche du hall plus visible.</summary>
public static class Corrections
{
    const string DIR_MAT = "Assets/Maison/Materials";
    const string CLE = "Clé de la cave";

    [MenuItem("Maison/6h. Corrections : cave à clé, cadres, planche", false, 87)]
    public static void Installer()
    {
        if (GameObject.Find("Maison_RDC") == null) { Debug.LogError("Ouvre la scène « Maison », puis relance ce menu."); return; }
        if (!AssetDatabase.IsValidFolder("Assets/Maison")) AssetDatabase.CreateFolder("Assets", "Maison");
        if (!AssetDatabase.IsValidFolder(DIR_MAT)) AssetDatabase.CreateFolder("Assets/Maison", "Materials");
        Cave();
        Cadres();
        Planche();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Corrections appliquées. Enregistre la scène (Ctrl+S), puis Play.");
    }

    // ------------------------------------------------------------------ cave fermée, clé près des outils
    static void Cave()
    {
        var go = GameObject.Find("Porte_cave");
        if (go == null || go.GetComponent<Porte>() == null) { Debug.LogWarning("Porte_cave introuvable."); return; }
        var porte = go.GetComponent<Porte>();
        porte.verrouillee = true;
        porte.cleRequise = CLE;
        porte.messageVerrouille = "La cave est fermée à clé.";
        porte.messageDeverrouille = "Tu déverrouilles la porte.";
        EditorUtility.SetDirty(porte);

        var ancien = GameObject.Find("Cle_de_la_cave");
        if (ancien != null) Object.DestroyImmediate(ancien);

        // posée sur le meuble des outils (étage), sur un endroit dégagé : on teste une grille de places
        Physics.SyncTransforms();
        var places = new List<Vector3>();
        float surface = float.MaxValue;
        for (float x = 0.2f; x <= 0.7f; x += 0.1f)
            for (float z = 2.5f; z <= 4.3f; z += 0.1f)
            {
                RaycastHit h;
                if (Physics.Raycast(new Vector3(x, 4.8f, z), Vector3.down, out h, 1.9f, ~0, QueryTriggerInteraction.Ignore) && h.point.y > 2.9f)
                {
                    places.Add(h.point);
                    if (h.point.y < surface) surface = h.point.y;
                }
            }
        var pos = new Vector3(0.45f, 3.87f, 3.5f);
        float meilleur = -1f;
        foreach (var p in places)
        {
            if (p.y > surface + 0.01f) continue;                    // quelque chose est posé là (marteau...)
            var boite = new Bounds(p + Vector3.up * 0.05f, new Vector3(0.3f, 0.1f, 0.2f));
            float libre = 1f;
            foreach (var rd in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (rd.bounds.Intersects(boite) && rd.bounds.max.y > p.y + 0.015f) { libre = 0f; break; }
            if (libre > meilleur) { meilleur = libre; pos = p; if (libre > 0f) break; }
        }
        pos.y += 0.012f;

        var cle = new GameObject("Cle_de_la_cave").transform;
        cle.position = pos;
        var fer = Mat("M_cle_cave", new Color(0.72f, 0.55f, 0.22f), 0.5f);
        Cube(cle, new Vector3(0.02f, 0f, 0f), new Vector3(0.11f, 0.012f, 0.016f), fer);
        Cube(cle, new Vector3(0.065f, 0f, -0.02f), new Vector3(0.012f, 0.012f, 0.028f), fer);
        Cube(cle, new Vector3(0.045f, 0f, -0.016f), new Vector3(0.01f, 0.012f, 0.02f), fer);
        for (int i = 0; i < 4; i++)
            Cube(cle, new Vector3(-0.055f + (i == 0 ? 0.025f : i == 1 ? -0.025f : 0f), 0f, i == 2 ? 0.025f : i == 3 ? -0.025f : 0f),
                i < 2 ? new Vector3(0.012f, 0.012f, 0.062f) : new Vector3(0.062f, 0.012f, 0.012f), fer);
        var bc = cle.gameObject.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.22f, 0.08f, 0.12f);
        bc.center = new Vector3(0f, 0.02f, 0f);
        bc.isTrigger = true;
        var r = cle.gameObject.AddComponent<Ramassable>();
        r.nom = CLE;
        r.couleur = new Color(0.72f, 0.55f, 0.22f);
    }

    // ------------------------------------------------------------------ clignotement : plus de faces au même endroit
    static void Cadres()
    {
        int n = 0;
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string nom = mf.name;
            bool montant = nom == "Cadre_g" || nom == "Cadre_d" || nom.EndsWith("_cadre_g") || nom.EndsWith("_cadre_d");
            bool travers = nom == "Cadre_haut" || nom == "Cadre_bas" || nom.EndsWith("_cadre_h");
            bool meneau = nom == "Meneau_h";
            if (!(montant || travers || meneau) || mf.sharedMesh == null) continue;
            Vector3 t = mf.sharedMesh.bounds.size;
            if (t.x < 0.001f || t.y < 0.001f || t.z < 0.001f) continue;
            Vector3 d = Vector3.zero;
            if (montant) d = new Vector3(0.008f, 0f, 0.008f);
            else if (travers) d = new Vector3(0.006f, 0.008f, 0.006f);
            else if (t.x < t.z) d.x = -0.006f;
            else d.z = -0.006f;
            mf.transform.localScale = new Vector3(1f + d.x / t.x, 1f + d.y / t.y, 1f + d.z / t.z);
            EditorUtility.SetDirty(mf.transform);
            n++;
        }
        Debug.Log("Cadres corrigés : " + n);
    }

    // ------------------------------------------------------------------ planche du hall : disjointe, plus sombre, clouée
    static void Planche()
    {
        var pl = GameObject.Find("Enigme_planche");
        if (pl == null) { Debug.LogWarning("Planche introuvable : lance d'abord « Maison > 6. Énigmes »."); return; }
        var lame = pl.transform.Find("Planche");
        if (lame == null) return;

        var clair = lame.GetComponent<MeshRenderer>().sharedMaterial;
        string chemin = DIR_MAT + "/M_planche_visible.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null) { m = new Material(clair); AssetDatabase.CreateAsset(m, chemin); }
        if (clair != m)
        {
            Color c = clair.HasProperty("_BaseColor") ? clair.GetColor("_BaseColor") : clair.color;
            var sombre = new Color(c.r * 0.55f, c.g * 0.48f, c.b * 0.42f, 1f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", sombre);
            if (m.HasProperty("_Color")) m.SetColor("_Color", sombre);
            lame.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        var ancien = pl.transform.Find("Details");
        if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
        var d = new GameObject("Details").transform;
        d.SetParent(pl.transform, false);
        var noir = Mat("M_enigmes_fissure_noire", new Color(0.04f, 0.025f, 0.015f), 0.1f);
        var clou = Mat("M_planche_clou", new Color(0.62f, 0.62f, 0.66f), 0.6f);
        // joint noir tout autour
        for (int s = -1; s <= 1; s += 2)
        {
            Cube(d, new Vector3(0f, 0.0018f, s * 0.121f), new Vector3(1.0f, 0.0012f, 0.01f), noir);
            Cube(d, new Vector3(s * 0.495f, 0.0018f, 0f), new Vector3(0.01f, 0.0012f, 0.25f), noir);
        }
        // têtes de clous, dont un qui dépasse
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                bool sorti = x == 1 && z == -1;
                Cube(d, new Vector3(x * 0.45f, sorti ? 0.009f : 0.003f, z * 0.075f), new Vector3(0.022f, sorti ? 0.016f : 0.004f, 0.022f), clou);
            }
        // un éclat de bois soulevé
        var eclat = Cube(d, new Vector3(0.36f, 0.012f, 0.06f), new Vector3(0.2f, 0.008f, 0.035f), m);
        eclat.transform.localRotation = Quaternion.Euler(0f, 6f, 6f);
        EditorUtility.SetDirty(pl);
    }

    static Material Mat(string nom, Color c, float lisse)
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
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", lisse);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Cube(Transform parent, Vector3 pos, Vector3 taille, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = taille;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }
}
