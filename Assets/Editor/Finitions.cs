using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Finitions visuelles de « Noël 1975 » : textures HD, meubles qui s'ouvrent, ombres + SSAO, reflets, miroirs, lightmaps.
/// Menu : Maison > 5. Finitions. À lancer APRÈS avoir généré la maison (Maison > Générer le rez-de-chaussée) et enregistré la scène « Maison ».
/// Si tu régénères la maison, il faut relancer « Tout appliquer ».
/// </summary>
public static class Finitions
{
    const string DIR = "Assets/Maison";
    const string DIR_MAT = DIR + "/Materials";
    const string DIR_HD = DIR + "/TexturesHD";

    // Dimensions de la maison (identiques à MaisonRezDeChaussee.cs)
    const float W = 14.6f, D = 9.0f, H = 2.8f;
    const float EY = H + 0.15f;

    const float EP_PORTE = 0.022f;     // épaisseur des portes de meubles

    // ======================================================================== MENUS
    [MenuItem("Maison/5. Finitions/Tout appliquer (5a à 5e)", false, 50)]
    public static void ToutAppliquer()
    {
        if (!VerifierScene()) return;
        bool ok = TexturesHD();
        Meubles();
        Ombres();
        Reflets();
        Miroirs();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Finitions appliquées" + (ok ? "" : " (sans les textures HD : voir l'erreur plus haut)") + ". Enregistre la scène (Ctrl+S), puis Play.");
    }

    [MenuItem("Maison/5. Finitions/5a. Textures HD et matériaux", false, 51)]
    public static void MenuTextures()
    {
        if (!VerifierScene()) return;
        TexturesHD();
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Maison/5. Finitions/5b. Meubles qui s'ouvrent", false, 52)]
    public static void MenuMeubles()
    {
        if (!VerifierScene()) return;
        Meubles();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    [MenuItem("Maison/5. Finitions/5c. Ombres, SSAO et réglages URP", false, 53)]
    public static void MenuOmbres()
    {
        if (!VerifierScene()) return;
        Ombres();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    [MenuItem("Maison/5. Finitions/5d. Reflets (brillance et sondes de réflexion)", false, 54)]
    public static void MenuReflets()
    {
        if (!VerifierScene()) return;
        Reflets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    [MenuItem("Maison/5. Finitions/5e. Miroirs", false, 55)]
    public static void MenuMiroirs()
    {
        if (!VerifierScene()) return;
        Miroirs();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    [MenuItem("Maison/5. Finitions/5f. Lightmaps (optionnel, long)", false, 70)]
    public static void MenuLightmaps()
    {
        if (!VerifierScene()) return;
        Lightmaps();
    }

    [MenuItem("Maison/5. Finitions/5g. Annuler les lightmaps", false, 71)]
    public static void MenuAnnulerLightmaps()
    {
        if (!VerifierScene()) return;
        AnnulerLightmaps();
    }

    static bool VerifierScene()
    {
        if (GameObject.Find("Maison_RDC") == null)
        {
            EditorUtility.DisplayDialog("Finitions", "La maison n'est pas dans la scène ouverte.\n\nOuvre la scène « Maison » (Assets/Scenes/Maison.unity), ou génère la maison avec le menu Maison > Générer le rez-de-chaussée.", "OK");
            return false;
        }
        return true;
    }

    static void Erreur(string t)
    {
        Debug.LogError("Finitions : " + t);
        EditorUtility.DisplayDialog("Finitions", t, "OK");
    }

    // ======================================================================== OUTILS MATÉRIAUX / TEXTURES
    static Material Mat(string nom)
    {
        return AssetDatabase.LoadAssetAtPath<Material>(DIR_MAT + "/" + nom + ".mat");
    }

    static Material Mt(string nom, Material secours)
    {
        var m = Mat(nom);
        return m != null ? m : secours;
    }

    static void ReglerLisse(Material m, float lisse, float metal)
    {
        if (m == null) return;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", lisse);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", lisse);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        EditorUtility.SetDirty(m);
    }

    static void ReglerImport(string chemin, bool normale, bool srgb, int taille, bool alpha)
    {
        var ti = AssetImporter.GetAtPath(chemin) as TextureImporter;
        if (ti == null) return;
        ti.textureType = normale ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.sRGBTexture = srgb;
        ti.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        ti.alphaIsTransparency = false;
        ti.mipmapEnabled = true;
        ti.wrapMode = TextureWrapMode.Repeat;
        ti.filterMode = FilterMode.Trilinear;
        ti.anisoLevel = 8;
        ti.maxTextureSize = taille;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        ti.SaveAndReimport();
    }

    static Texture2D ChargerOctets(string chemin)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        ImageConversion.LoadImage(t, File.ReadAllBytes(chemin));
        return t;
    }

    // Carte « métal + lissage » : R = métal, A = lissage (1 - rugosité). C'est le format qu'attendent URP/Lit et Standard.
    static string Empaqueter(string nom, string sortie, float metalFacteur, int taille)
    {
        string pr = DIR_HD + "/" + nom + "_rough.png";
        string pm = DIR_HD + "/" + nom + "_metal.png";
        if (!File.Exists(pr)) return null;
        var rough = ChargerOctets(pr);
        Color32[] cr = rough.GetPixels32();
        Color32[] cm = null;
        if (File.Exists(pm))
        {
            var tm = ChargerOctets(pm);
            if (tm.width == rough.width && tm.height == rough.height) cm = tm.GetPixels32();
            Object.DestroyImmediate(tm);
        }
        var px = new Color32[cr.Length];
        for (int i = 0; i < px.Length; i++)
        {
            byte metal = cm != null ? (byte)(cm[i].r * metalFacteur) : (byte)0;
            byte lisse = (byte)(255 - cr[i].r);
            px[i] = new Color32(metal, 0, 0, lisse);
        }
        var sortieTex = new Texture2D(rough.width, rough.height, TextureFormat.RGBA32, false, true);
        sortieTex.SetPixels32(px);
        sortieTex.Apply();
        string chemin = DIR_HD + "/" + nom + sortie + "_ms.png";
        File.WriteAllBytes(chemin, sortieTex.EncodeToPNG());
        Object.DestroyImmediate(rough);
        Object.DestroyImmediate(sortieTex);
        AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceUpdate);
        ReglerImport(chemin, false, false, taille, true);
        return chemin;
    }

    static Texture2D Tex(string chemin)
    {
        return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
    }

    static bool Assigner(string materiau, string tex, string suffixeMs, float bump)
    {
        var m = Mat(materiau);
        if (m == null) { Debug.LogWarning("Finitions : matériau « " + materiau + " » introuvable (la maison a-t-elle été générée ?)."); return false; }
        var albedo = Tex(DIR_HD + "/" + tex + "_albedo.png");
        var normal = Tex(DIR_HD + "/" + tex + "_normal.png");
        var ms = Tex(DIR_HD + "/" + tex + suffixeMs + "_ms.png");
        if (albedo == null || normal == null || ms == null) { Debug.LogWarning("Finitions : textures de « " + tex + " » introuvables dans " + DIR_HD); return false; }

        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", albedo);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", albedo);
        if (m.HasProperty("_BumpMap"))
        {
            m.SetTexture("_BumpMap", normal);
            m.EnableKeyword("_NORMALMAP");
        }
        if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", bump);
        if (m.HasProperty("_MetallicGlossMap"))
        {
            m.SetTexture("_MetallicGlossMap", ms);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        if (m.HasProperty("_SmoothnessTextureChannel")) m.SetFloat("_SmoothnessTextureChannel", 0f);   // lissage dans l'alpha de la carte métal
        m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f);
        if (m.HasProperty("_GlossMapScale")) m.SetFloat("_GlossMapScale", 1f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 1f);
        EditorUtility.SetDirty(m);
        return true;
    }

    // ======================================================================== 5a. TEXTURES HD
    public static bool TexturesHD()
    {
        if (!AssetDatabase.IsValidFolder(DIR_HD))
        {
            Erreur("Le dossier Assets/Maison/TexturesHD est introuvable.\n\nCopie le dossier « Maison » du zip (celui qui contient TexturesHD) dans Assets, puis relance.");
            return false;
        }
        AssetDatabase.Refresh();

        string[] noms = { "lambris_sombre", "bois_meuble", "parquet_sombre", "papier_peint", "plafond_jauni", "carrelage_cuisine", "pierre_cave_sale", "bois_chalet", "bardeaux", "brique", "metal_use" };
        foreach (var n in noms)
        {
            int taille = (n == "bois_meuble" || n == "brique" || n == "metal_use") ? 512 : 1024;
            ReglerImport(DIR_HD + "/" + n + "_albedo.png", false, true, taille, false);
            ReglerImport(DIR_HD + "/" + n + "_normal.png", true, false, taille, false);
            Empaqueter(n, "", 1f, taille);
        }
        Empaqueter("metal_use", "_peint", 0.25f, 512);          // métal peint (cuisinière, métal noir) : peu métallique
        ReglerImport(DIR_HD + "/miroir_sale.png", false, false, 512, false);
        AssetDatabase.Refresh();

        int ok = 0;
        // Murs, sols, plafonds : 1024
        if (Assigner("M_lambris", "lambris_sombre", "", 0.9f)) ok++;
        if (Assigner("M_moulure", "lambris_sombre", "", 0.9f)) ok++;
        if (Assigner("M_parquet", "parquet_sombre", "", 1f)) ok++;
        if (Assigner("M_marche", "parquet_sombre", "", 1f)) ok++;
        if (Assigner("M_papier_peint", "papier_peint", "", 0.8f)) ok++;
        if (Assigner("M_plafond", "plafond_jauni", "", 0.6f)) ok++;
        if (Assigner("M_carrelage", "carrelage_cuisine", "", 1f)) ok++;
        if (Assigner("M_pierre", "pierre_cave_sale", "", 1.3f)) ok++;
        if (Assigner("M_bois_chalet", "bois_chalet", "", 1.1f)) ok++;
        if (Assigner("M_bardeaux", "bardeaux", "", 1.1f)) ok++;
        // Petits objets : 512
        if (Assigner("M_porte", "bois_meuble", "", 0.8f)) ok++;
        if (Assigner("M_panneau_porte", "bois_meuble", "", 0.8f)) ok++;
        if (Assigner("M_brique", "brique", "", 1f)) ok++;
        if (Assigner("M_inox", "metal_use", "", 0.6f)) ok++;
        if (Assigner("M_laiton", "metal_use", "", 0.6f)) ok++;
        if (Assigner("M_metal_noir", "metal_use", "_peint", 0.6f)) ok++;
        if (Assigner("M_cuisiniere", "metal_use", "_peint", 0.6f)) ok++;

        AssetDatabase.SaveAssets();
        Debug.Log("Finitions 5a : " + ok + " matériaux mis à jour avec les textures HD (albedo, normal, brillance).");
        return ok > 0;
    }

    // ======================================================================== 5d. REFLETS
    public static void Reflets()
    {
        string[] noms = { "M_noir", "M_creme", "M_boule", "M_cadeau_rouge", "M_cadeau_vert", "M_cadeau_bleu", "M_sang", "M_cadran", "M_neige_sol" };
        float[] lisse = { 0.78f, 0.62f, 0.92f, 0.5f, 0.5f, 0.5f, 0.92f, 0.55f, 0.5f };
        float[] metal = { 0f, 0f, 0.5f, 0f, 0f, 0f, 0f, 0f, 0f };
        for (int i = 0; i < noms.Length; i++) ReglerLisse(Mat(noms[i]), lisse[i], metal[i]);
        AssetDatabase.SaveAssets();

        var ancien = GameObject.Find("Sondes_reflexion");
        if (ancien != null) Object.DestroyImmediate(ancien);
        var groupe = new GameObject("Sondes_reflexion");
        var racine = GameObject.Find("Maison_RDC");
        if (racine != null) groupe.transform.SetParent(racine.transform, true);

        // Rez-de-chaussée
        Sonde(groupe.transform, "Sonde_cuisine", new Vector3(1.75f, 1.4f, 6.1f), new Vector3(3.5f, 2.8f, 5.8f), 1);
        Sonde(groupe.transform, "Sonde_arriere_cuisine", new Vector3(1.75f, 1.4f, 1.6f), new Vector3(3.5f, 2.8f, 3.2f), 1);
        Sonde(groupe.transform, "Sonde_salle_a_manger", new Vector3(7.45f, 1.4f, 6.1f), new Vector3(7.9f, 2.8f, 5.8f), 1);
        Sonde(groupe.transform, "Sonde_salon", new Vector3(7.45f, 1.4f, 1.6f), new Vector3(7.9f, 2.8f, 3.2f), 1);
        Sonde(groupe.transform, "Sonde_hall", new Vector3(13.0f, 1.4f, 2.9f), new Vector3(3.2f, 2.8f, 5.8f), 1);
        Sonde(groupe.transform, "Sonde_cage_escalier", new Vector3(12.35f, 1.4f, 7.4f), new Vector3(4.5f, 2.8f, 3.2f), 1);
        // Étage : une grande sonde pour l'ensemble, une petite pour la salle de bain (miroir, faïence)
        Sonde(groupe.transform, "Sonde_etage", new Vector3(W / 2f, EY + 1.4f, D / 2f), new Vector3(W, 2.8f, D), 0);
        Sonde(groupe.transform, "Sonde_salle_de_bain", new Vector3(10.6f, EY + 1.4f, 7.4f), new Vector3(1.9f, 2.8f, 3.0f), 2);
        // Cave
        Sonde(groupe.transform, "Sonde_cave", new Vector3(7.5f, -1.5f, 6.1f), new Vector3(8.0f, 3.0f, 5.8f), 1);

        Debug.Log("Finitions 5d : brillance des matériaux réglée et 9 sondes de réflexion placées (elles se calculent au lancement de la scène).");
    }

    static void Sonde(Transform parent, string nom, Vector3 centre, Vector3 taille, int importance)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(parent, true);
        go.transform.position = centre;
        var p = go.AddComponent<ReflectionProbe>();
        p.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        p.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
        p.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        p.resolution = 128;
        p.size = taille;
        p.center = Vector3.zero;
        p.boxProjection = true;
        p.blendDistance = 0.6f;
        p.importance = importance;
        p.intensity = 1f;
        p.hdr = true;
        p.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.SolidColor;
        p.backgroundColor = new Color(0.03f, 0.04f, 0.06f);
        p.nearClipPlane = 0.1f;
        p.farClipPlane = 30f;
    }

    // ======================================================================== OUTILS GÉOMÉTRIE (copiés du générateur : UV à l'échelle réelle)
    static GameObject Bx(Transform parent, string n, Vector3 local, Vector3 size, Material m, bool col, bool statique = false)
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = local;
        go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size, 1f, 1f, false);
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        if (col) go.AddComponent<BoxCollider>().size = size;
        if (statique) go.isStatic = true;
        return go;
    }

    static GameObject Cy(Transform parent, string n, Vector3 local, float rayon, float hauteur, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = n;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = local;
        go.transform.localScale = new Vector3(rayon * 2f, hauteur / 2f, rayon * 2f);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    static Mesh BoxMesh(Vector3 s, float tile, float tileV, bool uvUnitaire)
    {
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var n = new List<Vector3>();
        var t = new List<int>();
        Vector3 h = s * 0.5f;
        Face(v, uv, n, t, new Vector3(h.x, 0, 0), Vector3.right, new Vector3(0, 0, s.z), new Vector3(0, s.y, 0), true, tile, uvUnitaire);
        Face(v, uv, n, t, new Vector3(-h.x, 0, 0), Vector3.left, new Vector3(0, 0, s.z), new Vector3(0, s.y, 0), false, tile, uvUnitaire);
        Face(v, uv, n, t, new Vector3(0, h.y, 0), Vector3.up, new Vector3(s.x, 0, 0), new Vector3(0, 0, s.z), true, tile, uvUnitaire);
        Face(v, uv, n, t, new Vector3(0, -h.y, 0), Vector3.down, new Vector3(s.x, 0, 0), new Vector3(0, 0, s.z), false, tile, uvUnitaire);
        Face(v, uv, n, t, new Vector3(0, 0, h.z), Vector3.forward, new Vector3(s.x, 0, 0), new Vector3(0, s.y, 0), false, tile, uvUnitaire);
        Face(v, uv, n, t, new Vector3(0, 0, -h.z), Vector3.back, new Vector3(s.x, 0, 0), new Vector3(0, s.y, 0), true, tile, uvUnitaire);
        var m = new Mesh { name = "Box" };
        m.SetVertices(v);
        m.SetNormals(n);
        m.SetUVs(0, uv);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }

    static void Face(List<Vector3> v, List<Vector2> uv, List<Vector3> n, List<int> t,
                     Vector3 c, Vector3 nrm, Vector3 u, Vector3 w, bool flip, float tile, bool uvUnitaire)
    {
        int i = v.Count;
        v.Add(c - u * 0.5f - w * 0.5f);
        v.Add(c + u * 0.5f - w * 0.5f);
        v.Add(c + u * 0.5f + w * 0.5f);
        v.Add(c - u * 0.5f + w * 0.5f);
        float su = uvUnitaire ? 1f : u.magnitude / tile;
        float sv = uvUnitaire ? 1f : w.magnitude / tile;
        uv.Add(new Vector2(0f, 0f));
        uv.Add(new Vector2(su, 0f));
        uv.Add(new Vector2(su, sv));
        uv.Add(new Vector2(0f, sv));
        for (int k = 0; k < 4; k++) n.Add(nrm);
        if (!flip) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
        else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
    }

    // ======================================================================== DÉTECTION DE LA FACE AVANT
    // La face avant est la face « large » du meuble (l'axe le moins profond), du côté qui n'est pas collé à un mur ou à un autre meuble.
    static Vector3 DetecterFace(GameObject go, Bounds b)
    {
        Vector3[] dirs;
        if (b.size.x < b.size.z * 0.85f) dirs = new[] { Vector3.right, Vector3.left };
        else if (b.size.z < b.size.x * 0.85f) dirs = new[] { Vector3.forward, Vector3.back };
        else dirs = new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };

        Vector3 meilleure = dirs[0];
        float score = -1000f;
        foreach (var d in dirs)
        {
            float s = ScoreFace(go, b, d);
            if (s > score) { score = s; meilleure = d; }
        }
        return meilleure;
    }

    static float ScoreFace(GameObject go, Bounds b, Vector3 d)
    {
        const float profondeur = 0.08f;
        Vector3 face = b.center + Vector3.Scale(d, b.extents);
        float demiH = Mathf.Min(0.3f, b.extents.y * 0.8f);
        Vector3 centre = face + d * (profondeur * 0.5f + 0.005f);
        Vector3 demi = new Vector3(
            Mathf.Abs(d.x) > 0.5f ? profondeur * 0.5f : b.extents.x * 0.8f,
            demiH,
            Mathf.Abs(d.z) > 0.5f ? profondeur * 0.5f : b.extents.z * 0.8f);
        foreach (var col in Physics.OverlapBox(centre, demi, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            if (!col.transform.IsChildOf(go.transform)) return -1f;      // mur ou meuble collé à cette face : c'est le dos

        float libre = 6f;
        Vector3 depart = face + d * (profondeur + 0.01f);
        foreach (var h in Physics.RaycastAll(depart, d, 6f, ~0, QueryTriggerInteraction.Ignore))
            if (!h.collider.transform.IsChildOf(go.transform) && h.distance < libre) libre = h.distance;
        return libre;
    }

    // ======================================================================== 5b. MEUBLES QUI S'OUVRENT
    class Param
    {
        public int portes = 2;
        public int tiroirs = 0;
        public int etageres = 1;
        public bool abattant = false;          // porte qui s'abaisse (four)
        public int cote = 0;                   // charnière d'une porte seule : -1 gauche, +1 droite, 0 = gauche
        public float e = 0.025f;               // épaisseur des panneaux
        public float margeBas = 0.01f;
        public float margeHaut = 0.01f;
        public string contenu = "";
        public bool interieurNoir = false;
        public string poigneeRepere = null;    // la charnière est du côté opposé à cet objet (poignée du frigo)
        public string[] reparenter = null;     // objets collés à la porte (poignée, post-it)
        public bool bloqueur = true;
    }

    class Cadre
    {
        public Transform root;
        public float W, H, Dp, e, zf, zb;
    }

    public static void Meubles()
    {
        Physics.SyncTransforms();
        int n = 0;
        // Cuisine
        if (Meuble("Meuble_bas_1", new Param { portes = 2, etageres = 1, contenu = "vaisselle", e = 0.03f })) n++;
        if (Meuble("Placard_haut", new Param { portes = 1, etageres = 2, contenu = "bocaux", e = 0.02f, cote = 1 })) n++;
        if (Meuble("Cuisiniere", new Param { portes = 1, abattant = true, etageres = 0, contenu = "four", interieurNoir = true, e = 0.03f, margeBas = 0.05f, margeHaut = 0.16f })) n++;
        if (Meuble("Frigo", new Param { portes = 1, etageres = 3, contenu = "frigo", e = 0.03f, margeBas = 0.04f, margeHaut = 0.03f,
                                        poigneeRepere = "Frigo_poignee", reparenter = new[] { "Frigo_poignee", "Postit_1", "Postit_2" } })) n++;
        // Étage
        if (Meuble("Armoire_chambre1", new Param { portes = 2, etageres = 0, contenu = "vetements", e = 0.03f, margeBas = 0.04f })) n++;
        if (Meuble("Commode_chambre1", new Param { portes = 0, tiroirs = 3, etageres = 0, contenu = "linge", e = 0.03f })) n++;
        if (Meuble("Chevet_chambre1", new Param { portes = 0, tiroirs = 1, etageres = 0, contenu = "chevet", e = 0.025f })) n++;
        if (Meuble("Bain_pharmacie", new Param { portes = 1, etageres = 2, contenu = "pharmacie", e = 0.01f, cote = -1, bloqueur = false })) n++;
        if (CommodeOutils()) n++;
        n += Hublots();
        AssetDatabase.SaveAssets();
        Debug.Log("Finitions 5b : " + n + " meubles / appareils s'ouvrent maintenant (E pour ouvrir et fermer).");
    }

    // Le premier meuble à droite en entrant dans la salle des outils (l'établi contre le mur ouest) devient une commode à 2 tiroirs.
    // Appelé par « 5b » et aussi par le menu Énigmes (qui y range l'album photo de Piotrov).
    public static bool CommodeOutils()
    {
        Physics.SyncTransforms();
        bool fait = Meuble("Outils_etabli", new Param { portes = 0, tiroirs = 2, etageres = 0, contenu = "outils", e = 0.03f });
        if (fait) AssetDatabase.SaveAssets();
        return fait;
    }

    static Material MatInterieur(Material mat)
    {
        string chemin = DIR_MAT + "/M_interieur_" + mat.name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m != null) return m;
        m = new Material(mat);
        m.name = "M_interieur_" + mat.name;
        Color c = mat.HasProperty("_Color") ? mat.color : Color.white;
        m.color = new Color(c.r * 0.5f, c.g * 0.5f, c.b * 0.5f, 1f);
        AssetDatabase.CreateAsset(m, chemin);
        return m;
    }

    static bool Meuble(string nom, Param p)
    {
        var go = GameObject.Find(nom);
        if (go == null) { Debug.LogWarning("Finitions : « " + nom + " » introuvable (génère la maison d'abord)."); return false; }
        if (go.transform.Find("Carcasse") != null) return false;          // déjà transformé
        var mr = go.GetComponent<MeshRenderer>();
        if (mr == null) return false;

        Material mat = mr.sharedMaterial;
        Bounds b = mr.bounds;
        Transform parent = go.transform.parent;
        int rang = go.transform.GetSiblingIndex();
        Vector3 f = DetecterFace(go, b);

        // charnière opposée à la poignée (frigo) : on a besoin de la position de la poignée avant de détruire quoi que ce soit
        Vector3? poignee = null;
        if (!string.IsNullOrEmpty(p.poigneeRepere))
        {
            var po = GameObject.Find(p.poigneeRepere);
            if (po != null) poignee = po.transform.position;
        }

        Object.DestroyImmediate(go);

        bool devantZ = Mathf.Abs(f.z) > 0.5f;
        var c = new Cadre();
        c.W = devantZ ? b.size.x : b.size.z;
        c.Dp = devantZ ? b.size.z : b.size.x;
        c.H = b.size.y;
        c.e = p.e;

        var rootGo = new GameObject(nom);
        rootGo.transform.SetParent(parent, true);
        rootGo.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
        rootGo.transform.rotation = Quaternion.LookRotation(f, Vector3.up);
        rootGo.transform.SetSiblingIndex(rang);
        c.root = rootGo.transform;

        c.zb = -c.Dp / 2f;
        c.zf = c.Dp / 2f - EP_PORTE;
        float zc = (c.zb + c.zf) / 2f;
        float Dc = c.zf - c.zb;

        Material matInt = p.interieurNoir ? Mt("M_noir", mat) : MatInterieur(mat);
        Material laiton = Mt("M_laiton", mat);

        // --- Carcasse (panneaux pleins, avec collision)
        var carc = new GameObject("Carcasse").transform;
        carc.SetParent(c.root, false);
        Bx(carc, "Fond", new Vector3(0, c.H / 2f, c.zb + c.e / 2f), new Vector3(c.W, c.H, c.e), mat, true, true);
        Bx(carc, "Cote_G", new Vector3(-c.W / 2f + c.e / 2f, c.H / 2f, zc), new Vector3(c.e, c.H, Dc), mat, true, true);
        Bx(carc, "Cote_D", new Vector3(c.W / 2f - c.e / 2f, c.H / 2f, zc), new Vector3(c.e, c.H, Dc), mat, true, true);
        Bx(carc, "Dessus", new Vector3(0, c.H - c.e / 2f, zc), new Vector3(c.W - 2f * c.e, c.e, Dc), mat, true, true);
        Bx(carc, "Dessous", new Vector3(0, c.e / 2f, zc), new Vector3(c.W - 2f * c.e, c.e, Dc), mat, true, true);

        float zi0 = c.zb + c.e;                 // fond intérieur
        float lInt = c.zf - zi0;                // profondeur intérieure
        float zInt = (zi0 + c.zf) / 2f;

        if (p.tiroirs == 0)
        {
            // doublure sombre à l'intérieur
            var dbl = new GameObject("Interieur").transform;
            dbl.SetParent(c.root, false);
            Bx(dbl, "Fond", new Vector3(0, c.H / 2f, zi0 + 0.002f), new Vector3(c.W - 2f * c.e, c.H - 2f * c.e, 0.004f), matInt, false);
            Bx(dbl, "G", new Vector3(-c.W / 2f + c.e + 0.002f, c.H / 2f, zInt), new Vector3(0.004f, c.H - 2f * c.e, lInt), matInt, false);
            Bx(dbl, "D", new Vector3(c.W / 2f - c.e - 0.002f, c.H / 2f, zInt), new Vector3(0.004f, c.H - 2f * c.e, lInt), matInt, false);
            Bx(dbl, "Haut", new Vector3(0, c.H - c.e - 0.002f, zInt), new Vector3(c.W - 2f * c.e, 0.004f, lInt), matInt, false);
            Bx(dbl, "Bas", new Vector3(0, c.e + 0.002f, zInt), new Vector3(c.W - 2f * c.e, 0.004f, lInt), matInt, false);
        }

        // --- Étagères
        var ys = new List<float>();
        for (int i = 0; i < p.etageres; i++)
        {
            float y = c.e + (c.H - 2f * c.e) * (i + 1) / (p.etageres + 1);
            ys.Add(y);
            Bx(c.root, "Etagere_" + i, new Vector3(0, y, (zi0 + c.zf - 0.03f) / 2f), new Vector3(c.W - 2f * c.e, 0.02f, lInt - 0.03f), mat, false);
        }

        // --- Portes
        float yBas = p.margeBas, yHaut = c.H - p.margeHaut, hP = yHaut - yBas, yC = (yBas + yHaut) / 2f;
        float zPorte = c.Dp / 2f - EP_PORTE / 2f;
        Transform dernierVantail = null;

        if (p.portes > 0 && p.abattant)
        {
            var piv = new GameObject(nom + "_abattant");
            piv.transform.SetParent(c.root, false);
            piv.transform.localPosition = new Vector3(0, yBas, zPorte);
            var leaf = Bx(piv.transform, "Vantail", new Vector3(0, hP / 2f, 0), new Vector3(c.W - 0.01f, hP, EP_PORTE), mat, true);
            Bx(leaf.transform, "Barre", new Vector3(0, hP / 2f - 0.07f, EP_PORTE / 2f + 0.03f), new Vector3(c.W * 0.7f, 0.02f, 0.02f), laiton, false);
            Bx(leaf.transform, "Support_G", new Vector3(-c.W * 0.3f, hP / 2f - 0.07f, EP_PORTE / 2f + 0.012f), new Vector3(0.02f, 0.02f, 0.03f), laiton, false);
            Bx(leaf.transform, "Support_D", new Vector3(c.W * 0.3f, hP / 2f - 0.07f, EP_PORTE / 2f + 0.012f), new Vector3(0.02f, 0.02f, 0.03f), laiton, false);
            var mo = piv.AddComponent<MeubleOuvrant>();
            mo.mode = MeubleOuvrant.Mode.Abattant;
            mo.angle = 88f;
            mo.duree = 0.6f;
            dernierVantail = leaf.transform;
        }
        else if (p.portes > 0)
        {
            int nb = c.W >= 0.9f ? Mathf.Max(1, p.portes) : 1;
            var pivots = new List<MeubleOuvrant>();
            float largeur = nb == 1 ? c.W - 0.008f : (c.W - 0.012f) / 2f;
            float yPoignee = hP > 1.2f ? 0f : hP / 2f - 0.1f;
            for (int i = 0; i < nb; i++)
            {
                int cote;
                if (nb == 2) cote = i == 0 ? -1 : 1;
                else if (poignee.HasValue)
                {
                    float xp = c.root.InverseTransformPoint(poignee.Value).x;
                    cote = xp > 0f ? -1 : 1;
                }
                else cote = p.cote == 0 ? -1 : p.cote;

                var piv = new GameObject(nom + "_porte_" + i);
                piv.transform.SetParent(c.root, false);
                piv.transform.localPosition = new Vector3(cote * (c.W / 2f - 0.004f), yC, zPorte);
                var leaf = Bx(piv.transform, "Vantail", new Vector3(-cote * largeur / 2f, 0, 0), new Vector3(largeur, hP, EP_PORTE), mat, true);
                Bx(leaf.transform, "Poignee", new Vector3(-cote * (largeur / 2f - 0.04f), yPoignee, EP_PORTE / 2f + 0.012f), new Vector3(0.018f, 0.14f, 0.02f), laiton, false);
                var mo = piv.AddComponent<MeubleOuvrant>();
                mo.mode = MeubleOuvrant.Mode.PorteVerticale;
                mo.angle = cote * 100f;
                pivots.Add(mo);
                dernierVantail = leaf.transform;
            }
            foreach (var mo in pivots)
            {
                var autres = new List<MeubleOuvrant>(pivots);
                autres.Remove(mo);
                mo.lies = autres.ToArray();
            }
        }

        // Objets collés à la porte (poignée, post-it du frigo) : ils suivent le vantail
        if (p.reparenter != null && dernierVantail != null)
            foreach (var nomObjet in p.reparenter)
            {
                var o = GameObject.Find(nomObjet);
                if (o != null) o.transform.SetParent(dernierVantail, true);
            }

        // --- Tiroirs
        if (p.tiroirs > 0) Tiroirs(c, p.tiroirs, mat, matInt, laiton, nom, p.contenu);
        else Remplir(p.contenu, c, ys);

        // --- Bloqueur : empêche le joueur d'entrer dans le meuble (couche « Ignore Raycast » : on peut quand même viser ce qu'il y a dedans)
        if (p.bloqueur && c.H > 0.3f)
        {
            var bl = new GameObject("Bloqueur");
            bl.transform.SetParent(c.root, false);
            bl.layer = 2;
            var bc = bl.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, c.H / 2f, zInt);
            bc.size = new Vector3(c.W - 2f * c.e, c.H - 2f * c.e, lInt);
        }
        return true;
    }

    static void Tiroirs(Cadre c, int n, Material mat, Material matInt, Material laiton, string nom, string contenu)
    {
        const float gap = 0.006f;
        float hDr = (c.H - 0.02f - (n + 1) * gap) / n;
        float zAvant = c.zf;
        float zArr = c.zb + c.e + 0.02f;
        float longueur = zAvant - zArr - 0.004f;
        float zc = (zAvant + zArr) / 2f;
        float course = Mathf.Min(0.45f, longueur - 0.08f);
        float zFacade = c.Dp / 2f - EP_PORTE / 2f;
        float hCote = hDr - 0.1f;
        float yFond = -hDr / 2f + 0.04f;

        for (int i = 0; i < n; i++)
        {
            float yc = 0.01f + gap + hDr / 2f + i * (hDr + gap);
            var piv = new GameObject(nom + "_tiroir_" + i);
            piv.transform.SetParent(c.root, false);
            piv.transform.localPosition = new Vector3(0f, yc, 0f);

            Bx(piv.transform, "Facade", new Vector3(0, 0, zFacade), new Vector3(c.W - 0.008f, hDr, EP_PORTE), mat, true);
            var bouton = Cy(piv.transform, "Poignee", new Vector3(0, 0, c.Dp / 2f + 0.012f), 0.02f, 0.024f, laiton);
            bouton.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            float lt = c.W - 2f * c.e - 0.03f;
            Bx(piv.transform, "Plancher", new Vector3(0, yFond, zc), new Vector3(lt, 0.01f, longueur), matInt, false);
            Bx(piv.transform, "Cote_G", new Vector3(-lt / 2f, yFond + hCote / 2f, zc), new Vector3(0.01f, hCote, longueur), matInt, false);
            Bx(piv.transform, "Cote_D", new Vector3(lt / 2f, yFond + hCote / 2f, zc), new Vector3(0.01f, hCote, longueur), matInt, false);
            Bx(piv.transform, "Arriere", new Vector3(0, yFond + hCote / 2f, zArr + 0.005f), new Vector3(lt, hCote, 0.01f), matInt, false);

            RemplirTiroir(contenu, piv.transform, yFond + 0.005f, lt, zc, i);

            var mo = piv.AddComponent<MeubleOuvrant>();
            mo.mode = MeubleOuvrant.Mode.Tiroir;
            mo.deplacement = new Vector3(0f, 0f, course);
            mo.duree = 0.45f;
        }
    }

    static void RemplirTiroir(string kind, Transform t, float yBase, float largeur, float zc, int index)
    {
        Material[] tissus = { Mt("M_cadran", null), Mt("M_manteau_vert", null), Mt("M_tissu_rouge", null), Mt("M_sac_toile", null) };
        if (kind == "linge")
        {
            for (int k = 0; k < 3; k++)
            {
                int nb = 2 + (index + k) % 3;
                for (int j = 0; j < nb; j++)
                    Bx(t, "Linge", new Vector3(-largeur / 3f + k * largeur / 3f, yBase + 0.02f + j * 0.04f, zc),
                       new Vector3(largeur / 3f - 0.04f, 0.036f, 0.24f), tissus[(index + k + j) % 4], false);
            }
        }
        else if (kind == "outils")
        {
            Material acier = Mt("M_inox", null), noir = Mt("M_noir", null), toile = Mt("M_sac_toile", null);
            float dx = largeur * 0.32f;
            if (index == 0)
            {
                Bx(t, "Marteau_manche", new Vector3(-dx, yBase + 0.013f, zc), new Vector3(0.03f, 0.026f, 0.3f), toile, false);
                Bx(t, "Marteau_tete", new Vector3(-dx, yBase + 0.025f, zc + 0.15f), new Vector3(0.1f, 0.04f, 0.04f), acier, false);
                Bx(t, "Boite_clous", new Vector3(dx, yBase + 0.025f, zc), new Vector3(0.14f, 0.05f, 0.1f), noir, false);
            }
            else
            {
                Bx(t, "Cle_a_molette", new Vector3(-dx, yBase + 0.008f, zc), new Vector3(0.035f, 0.016f, 0.26f), acier, false);
                Bx(t, "Bobine", new Vector3(dx, yBase + 0.03f, zc + 0.05f), new Vector3(0.12f, 0.06f, 0.12f), toile, false);
            }
        }
        else if (kind == "chevet")
        {
            Bx(t, "Livre", new Vector3(-0.07f, yBase + 0.016f, zc), new Vector3(0.18f, 0.03f, 0.13f), Mt("M_livre_2", null), false);
            Cy(t, "Bougie", new Vector3(0.1f, yBase + 0.04f, zc + 0.02f), 0.015f, 0.08f, Mt("M_creme", null));
        }
    }

    static void Remplir(string kind, Cadre c, List<float> etageres)
    {
        Material creme = Mt("M_creme", null), laiton = Mt("M_laiton", null), inox = Mt("M_inox", null), noir = Mt("M_noir", null);
        Material rouge = Mt("M_tissu_rouge", null), vert = Mt("M_manteau_vert", null), cadran = Mt("M_cadran", null), sac = Mt("M_sac_toile", null);
        Material postit = Mt("M_postit", null);
        Material[] livres = { Mt("M_livre_1", null), Mt("M_livre_2", null), Mt("M_livre_3", null), Mt("M_livre_4", null) };
        Transform r = c.root;
        float xg = -c.W / 2f + c.e;
        float zc = (c.zb + c.e + c.zf) / 2f;
        float sol = c.e;
        var niveaux = new List<float>();
        niveaux.Add(sol);
        niveaux.AddRange(etageres);

        switch (kind)
        {
            case "vaisselle":
                for (int i = 0; i < 5; i++) Cy(r, "Assiette", new Vector3(xg + c.W * 0.22f, sol + 0.008f + i * 0.017f, zc), 0.11f, 0.014f, creme);
                Cy(r, "Casserole", new Vector3(c.W * 0.18f, sol + 0.08f, zc), 0.12f, 0.16f, inox);
                foreach (float y in etageres)
                    for (int k = 0; k < 3; k++)
                        Cy(r, "Bol", new Vector3(-c.W * 0.25f + k * 0.2f, y + 0.01f + 0.035f, zc), 0.07f, 0.07f, k % 2 == 0 ? creme : cadran);
                break;

            case "bocaux":
                foreach (float y0 in niveaux)
                    for (int k = 0; k < 3; k++)
                    {
                        Cy(r, "Bocal", new Vector3((k - 1) * 0.2f, y0 + 0.01f + 0.055f, zc), 0.035f, 0.11f, livres[(k + (int)(y0 * 10f)) % 4]);
                        Cy(r, "Couvercle", new Vector3((k - 1) * 0.2f, y0 + 0.01f + 0.115f, zc), 0.037f, 0.01f, laiton);
                    }
                break;

            case "frigo":
                foreach (float y0 in niveaux)
                {
                    Cy(r, "Lait", new Vector3(-0.15f, y0 + 0.01f + 0.11f, zc), 0.045f, 0.22f, creme);
                    Cy(r, "Pot", new Vector3(0.04f, y0 + 0.01f + 0.06f, zc), 0.04f, 0.12f, livres[(int)(y0 * 7f) % 4]);
                    Bx(r, "Boite", new Vector3(0.19f, y0 + 0.01f + 0.03f, zc), new Vector3(0.14f, 0.06f, 0.1f), cadran, false);
                }
                break;

            case "vetements":
            {
                float railY = c.H - 0.22f;
                var rail = Cy(r, "Barre", new Vector3(0, railY, zc), 0.01f, c.W - 2f * c.e, laiton);
                rail.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Material[] couleurs = { vert, rouge, noir, sac, cadran, vert, noir };
                float pas = (c.W - 2f * c.e - 0.16f) / 6f;
                for (int i = 0; i < 7; i++)
                    Bx(r, "Vetement", new Vector3(xg + 0.08f + i * pas, railY - 0.44f, zc), new Vector3(0.06f, 0.84f, 0.34f), couleurs[i], false);
                Bx(r, "Boite_chaussures_1", new Vector3(-0.2f, sol + 0.06f, zc), new Vector3(0.28f, 0.12f, 0.34f), sac, false);
                Bx(r, "Boite_chaussures_2", new Vector3(0.2f, sol + 0.06f, zc), new Vector3(0.28f, 0.12f, 0.34f), cadran, false);
                break;
            }

            case "four":
                Bx(r, "Grille", new Vector3(0, c.H * 0.45f, zc), new Vector3(c.W - 2f * c.e - 0.04f, 0.008f, c.zf - c.zb - c.e - 0.05f), inox, false);
                Bx(r, "Plaque", new Vector3(0, sol + 0.02f, zc), new Vector3(c.W * 0.6f, 0.025f, 0.3f), noir, false);
                break;

            case "pharmacie":
                foreach (float y0 in niveaux)
                {
                    for (int k = 0; k < 4; k++)
                    {
                        Material m = k == 0 ? cadran : (k == 1 ? livres[0] : (k == 2 ? inox : postit));
                        Cy(r, "Flacon", new Vector3(-0.2f + k * 0.13f, y0 + 0.01f + 0.04f, zc), 0.018f, 0.08f, m);
                        Cy(r, "Bouchon", new Vector3(-0.2f + k * 0.13f, y0 + 0.01f + 0.085f, zc), 0.014f, 0.01f, noir);
                    }
                }
                break;
        }
    }

    // Hublots des machines de la buanderie : le hublot devient une porte (charnière à gauche), avec un tambour sombre derrière
    static int Hublots()
    {
        int n = 0;
        var tous = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
        var hublots = new List<Transform>();
        foreach (var t in tous)
            if (t != null && t.name == "Hublot" && (t.parent == null || t.parent.GetComponent<MeubleOuvrant>() == null)) hublots.Add(t);

        Material noir = Mt("M_noir", null);
        foreach (var t in hublots)
        {
            Vector3 pos = t.position;
            float rayon = t.lossyScale.x * 0.5f;
            Transform ancienParent = t.parent;

            // tambour sombre posé sur la face de la machine (la face avant regarde vers -Z)
            var tambour = Cy(ancienParent, "Tambour", Vector3.zero, rayon * 0.94f, 0.008f, noir);
            tambour.transform.position = pos + new Vector3(0f, 0f, 0.017f);
            tambour.transform.rotation = t.rotation;

            var piv = new GameObject("Hublot_porte");
            piv.transform.SetParent(ancienParent, true);
            piv.transform.position = pos + new Vector3(-rayon, 0f, 0f);
            piv.transform.rotation = Quaternion.identity;
            t.SetParent(piv.transform, true);
            if (t.GetComponent<Collider>() == null) t.gameObject.AddComponent<BoxCollider>();

            var mo = piv.AddComponent<MeubleOuvrant>();
            mo.mode = MeubleOuvrant.Mode.PorteVerticale;
            mo.angle = 100f;
            mo.duree = 0.55f;
            n++;
        }
        return n;
    }

    // ======================================================================== 5c. OMBRES, SSAO, URP
    public static void Ombres()
    {
        var j = GameObject.Find("Joueur");
        GameObject cible = j;
        if (cible == null)
        {
            cible = GameObject.Find("Gestion_ombres");
            if (cible == null) cible = new GameObject("Gestion_ombres");
        }
        if (cible.GetComponent<GestionOmbres>() == null) cible.AddComponent<GestionOmbres>();

        // lampes ponctuelles : l'option du générateur reste à false, c'est GestionOmbres qui donne les ombres aux plus proches
        string rapport = ReglerURP();
        Debug.Log("Finitions 5c : GestionOmbres ajouté (" + cible.name + "). La lampe de poche a déjà ses ombres.\n" + rapport);
    }

    static bool Definir(SerializedObject so, string nom, int v)
    {
        var p = so.FindProperty(nom);
        if (p == null) return false;
        if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0;
        else p.intValue = v;
        return true;
    }

    static string ReglerURP()
    {
        var asset = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
        if (asset == null) return "Pas de rendu URP détecté (rendu Built-in) : réglages URP et SSAO ignorés.";

        var so = new SerializedObject(asset);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Réglages URP (" + asset.name + ") :");
        string[] noms = { "m_MainLightShadowsSupported", "m_MainLightShadowmapResolution", "m_ShadowCascadeCount",
                          "m_AdditionalLightsRenderingMode", "m_AdditionalLightsPerObjectLimit", "m_AdditionalLightShadowsSupported",
                          "m_AdditionalLightsShadowmapResolution", "m_SoftShadowsSupported", "m_ReflectionProbeBlending", "m_ReflectionProbeBoxProjection" };
        int[] vals = { 1, 2048, 2, 2, 8, 1, 4096, 1, 1, 1 };
        for (int i = 0; i < noms.Length; i++)
            sb.AppendLine("  " + noms[i] + " : " + (Definir(so, noms[i], vals[i]) ? "ok" : "absent (à régler à la main)"));
        var dist = so.FindProperty("m_ShadowDistance");
        if (dist != null) { dist.floatValue = 40f; sb.AppendLine("  m_ShadowDistance : ok"); }
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();

        sb.AppendLine(AjouterSSAO(so));
        return sb.ToString();
    }

    // Ajoute la fonction « Screen Space Ambient Occlusion » au rendu URP (par réflexion : le script compile même sans URP)
    static string AjouterSSAO(SerializedObject asset)
    {
        try
        {
            var liste = asset.FindProperty("m_RendererDataList");
            if (liste == null || liste.arraySize == 0) return "SSAO : liste des renderers introuvable (à ajouter à la main).";
            int index = 0;
            var pi = asset.FindProperty("m_DefaultRendererIndex");
            if (pi != null && pi.intValue >= 0 && pi.intValue < liste.arraySize) index = pi.intValue;
            var rd = liste.GetArrayElementAtIndex(index).objectReferenceValue as ScriptableObject;
            if (rd == null) return "SSAO : renderer par défaut introuvable (à ajouter à la main).";

            var type = System.Type.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion, Unity.RenderPipelines.Universal.Runtime");
            if (type == null) return "SSAO : classe introuvable. À la main : sélectionne le renderer URP > Add Renderer Feature > Screen Space Ambient Occlusion.";

            var so = new SerializedObject(rd);
            var feats = so.FindProperty("m_RendererFeatures");
            var map = so.FindProperty("m_RendererFeatureMap");
            if (feats == null || map == null) return "SSAO : propriétés du renderer introuvables (à ajouter à la main).";
            for (int i = 0; i < feats.arraySize; i++)
            {
                var o = feats.GetArrayElementAtIndex(i).objectReferenceValue;
                if (o != null && o.GetType() == type) return "SSAO : déjà présent (" + rd.name + ").";
            }

            var feature = ScriptableObject.CreateInstance(type);
            feature.name = "ScreenSpaceAmbientOcclusion";
            AssetDatabase.AddObjectToAsset(feature, rd);
            string guid;
            long localId;
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out guid, out localId))
                return "SSAO : identifiant introuvable (à ajouter à la main).";

            so.Update();
            feats.arraySize++;
            feats.GetArrayElementAtIndex(feats.arraySize - 1).objectReferenceValue = feature;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(rd);
            AssetDatabase.SaveAssets();
            return "SSAO : ajouté au renderer « " + rd.name + " ».";
        }
        catch (System.Exception e)
        {
            return "SSAO : échec (" + e.Message + "). À la main : renderer URP > Add Renderer Feature > Screen Space Ambient Occlusion.";
        }
    }

    // ======================================================================== 5e. MIROIRS
    public static void Miroirs()
    {
        var shader = Shader.Find("Maison/Miroir");
        if (shader == null)
        {
            Erreur("Le shader « Maison/Miroir » est introuvable.\n\nCopie le dossier Shaders du zip (Miroir.shader) dans Assets, attends la fin de l'import, puis relance.");
            return;
        }

        string chemin = DIR_MAT + "/M_miroir.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (mat == null)
        {
            mat = new Material(shader);
            mat.name = "M_miroir";
            AssetDatabase.CreateAsset(mat, chemin);
        }
        else mat.shader = shader;
        var sale = Tex(DIR_HD + "/miroir_sale.png");
        if (sale != null) mat.SetTexture("_SaleTex", sale);
        mat.SetFloat("_Voile", 0.75f);
        EditorUtility.SetDirty(mat);

        int n = 0;
        foreach (var nom in new[] { "Miroir", "Miroir_glace" })
        {
            var go = GameObject.Find(nom);
            if (go == null) { Debug.LogWarning("Finitions : miroir « " + nom + " » introuvable."); continue; }
            var rend = go.GetComponent<MeshRenderer>();
            var mf = go.GetComponent<MeshFilter>();
            if (rend == null || mf == null) continue;

            Vector3 normale = DetecterFace(go, rend.bounds);

            // glace à UV 0..1 (la saleté couvre toute la surface)
            if (mf.sharedMesh != null && mf.sharedMesh.name == "Box")
                mf.sharedMesh = BoxMesh(mf.sharedMesh.bounds.size, 1f, 1f, true);

            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            go.layer = 4;
            go.isStatic = false;

            var mr = go.GetComponent<MiroirReflet>();
            if (mr == null) mr = go.AddComponent<MiroirReflet>();
            mr.normale = normale;
            mr.couche = 4;
            EditorUtility.SetDirty(go);
            n++;
            Debug.Log("Finitions 5e : miroir « " + nom + " » regarde vers " + normale + ".");
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Finitions 5e : " + n + " miroir(s) équipé(s). Le reflet n'est calculé que quand tu regardes un miroir de près.");
    }

    // ======================================================================== 5f / 5g. LIGHTMAPS (optionnel)
    public static void Lightmaps()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path))
        {
            Erreur("Enregistre d'abord la scène (menu Maison > 1. Enregistrer la scène ouverte comme « Maison »).");
            return;
        }
        if (!EditorUtility.DisplayDialog("Lightmaps",
            "Cette étape prépare la maison (rez-de-chaussée, cave, étage, grenier) pour l'éclairage précalculé, puis lance le calcul.\n\n" +
            "• Les lumières des pièces seront « cuites » (ombres fixes très douces, plus de calcul en jeu).\n" +
            "• Le calcul peut durer de quelques minutes à plus d'une heure selon l'ordinateur.\n" +
            "• À faire EN DERNIER : si tu régénères la maison, il faut tout refaire.\n\nContinuer ?", "Continuer", "Annuler")) return;

        Bounds zone = new Bounds(new Vector3(W / 2f, 2.5f, D / 2f), new Vector3(W + 3f, 17f, D + 3f));
        int statiques = 0;
        var vus = new HashSet<Mesh>();
        foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            var go = mr.gameObject;
            var flags = GameObjectUtility.GetStaticEditorFlags(go);
            Bounds bb = mr.bounds;
            bool dedans = zone.Contains(bb.center) && bb.size.x < 20f && bb.size.z < 20f;
            if (go.isStatic && dedans)
            {
                flags |= StaticEditorFlags.ContributeGI;
                GameObjectUtility.SetStaticEditorFlags(go, flags);
                var mf = go.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && vus.Add(mf.sharedMesh))
                {
                    var uv2 = mf.sharedMesh.uv2;
                    if (uv2 == null || uv2.Length == 0) Unwrapping.GenerateSecondaryUVSet(mf.sharedMesh);
                }
                statiques++;
            }
            else if (go.isStatic || (flags & StaticEditorFlags.ContributeGI) != 0)
            {
                flags &= ~StaticEditorFlags.ContributeGI;
                GameObjectUtility.SetStaticEditorFlags(go, flags);
            }
        }

        // lumières fixes des pièces -> cuites (Baked = 2). Celles qui vacillent (LumiereTremblante) restent en temps réel.
        int cuites = 0;
        var groupe = GameObject.Find("Lumieres");
        if (groupe != null)
            foreach (var l in groupe.GetComponentsInChildren<Light>(true))
            {
                if (l.type != LightType.Point) continue;
                if (l.GetComponentInParent<LumiereTremblante>() != null) continue;
                if (!l.enabled || !l.gameObject.activeInHierarchy) continue;
                var so = new SerializedObject(l);
                var p = so.FindProperty("m_Lightmapping");
                if (p == null) continue;
                p.intValue = 2;
                so.ApplyModifiedProperties();
                cuites++;
            }

        // sondes de lumière pour les objets mobiles (Piotrov, portes, meubles)
        var ancien = GameObject.Find("Sondes_lumiere");
        if (ancien != null) Object.DestroyImmediate(ancien);
        var gs = new GameObject("Sondes_lumiere");
        var lpg = gs.AddComponent<LightProbeGroup>();
        var pts = new List<Vector3>();
        float[] niveaux = { -1.8f, 1.0f, EY + 1.0f };
        foreach (float y in niveaux)
            for (float x = 0.8f; x <= W - 0.8f; x += 1.5f)
                for (float z = 0.8f; z <= D - 0.6f; z += 1.6f)
                    pts.Add(new Vector3(x, y, z));
        lpg.probePositions = pts.ToArray();

        // réglages de calcul
        string chemin = DIR + "/Eclairage_Maison.lighting";
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(chemin);
        if (ls == null)
        {
            ls = new LightingSettings();
            AssetDatabase.CreateAsset(ls, chemin);
        }
        ls.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
        ls.lightmapResolution = 10f;
        ls.directSampleCount = 32;
        ls.indirectSampleCount = 128;
        ls.autoGenerate = false;
        ls.compressLightmaps = true;
        EditorUtility.SetDirty(ls);
        Lightmapping.lightingSettings = ls;
        AssetDatabase.SaveAssets();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Lightmapping.BakeAsync();
        Debug.Log("Finitions 5f : " + statiques + " objets fixes et " + cuites + " lumières préparés. Calcul lancé : suis-le en bas à droite de Unity (ou Window > Rendering > Lighting).");
    }

    public static void AnnulerLightmaps()
    {
        var groupe = GameObject.Find("Lumieres");
        int n = 0;
        if (groupe != null)
            foreach (var l in groupe.GetComponentsInChildren<Light>(true))
            {
                var so = new SerializedObject(l);
                var p = so.FindProperty("m_Lightmapping");
                if (p == null || p.intValue == 4) continue;
                p.intValue = 4;           // Realtime
                so.ApplyModifiedProperties();
                n++;
            }
        Lightmapping.Clear();
        var sondes = GameObject.Find("Sondes_lumiere");
        if (sondes != null) Object.DestroyImmediate(sondes);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Finitions 5g : " + n + " lumières remises en temps réel, lightmaps effacées. Enregistre la scène.");
    }
}
