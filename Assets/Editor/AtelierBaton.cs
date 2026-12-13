using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Chaîne d'énigmes « clé de l'album → atelier → bâton » de « Noël 1975 » :
///  1. Album photo de Piotrov (avec la clé de l'atelier scotchée sur la dernière page) dans le tiroir du bas de la commode de la salle des outils,
///     et post-it de Stepan (numéro de téléphone) dans le tiroir du haut.
///  2. L'atelier de taxidermie (la pièce d'en face, la dernière à droite) est fermé à clé : la clé de l'album l'ouvre.
///  3. Dans l'atelier : un plan de travail avec un crochet en métal et une cale d'assemblage, un bac de manches en bois sur le côté,
///     un carnet de Piotrov accroché au mur (il a coupé le courant exprès et caché un fusible dans la maison). Les anciens meubles de la zone
///     (l'établi, ses couteaux et ses bocaux) sont retirés pour faire de la place.
///  Manche en bois + crochet + colle, assemblés sur la cale (E), donnent le « Bâton à crochet » qui décroche la trappe du grenier.
///  La colle se brise ensuite. Aucun objet ramassé ne peut être reposé (voir EmplacementObjet.RemiseEnPlace).
/// Menu : Maison > 6c. Album, atelier du bâton et carnet. À lancer dans la scène « Maison », APRÈS « Maison > 5. Finitions > Tout appliquer ».
/// Sans danger si on le relance. Après une régénération de la maison, il faut le relancer.
/// </summary>
public static class AtelierBaton
{
    const string DIR = "Assets/Maison";
    const string DIR_MAT = DIR + "/Materials";
    const float H = 2.8f;
    const float EY = H + 0.15f;                 // niveau du sol de l'étage
    const string CLE_ATELIER = "Clé de l'atelier";
    const bool VERROUILLER_ATELIER = true;

    // Plan de travail : x 0,25 -> 3,15 ; z 8,05 -> 8,85 (le mur nord est à z = 8,9) ; dessus à y = EY + 0,9
    const float BANC_X0 = 0.25f, BANC_X1 = 3.15f, BANC_Z0 = 8.05f, BANC_Z1 = 8.85f, DESSUS = EY + 0.9f;

    static readonly string[] A_RETIRER = {
        "Atelier_etabli_plateau", "Atelier_etabli_pied1", "Atelier_etabli_pied2", "Atelier_etabli_pied3", "Atelier_etabli_pied4",
        "Atelier_couteau_1", "Atelier_couteau_2", "Atelier_bocal"
    };

    [MenuItem("Maison/6c. Album, atelier du bâton et carnet", false, 82)]
    public static void Installer()
    {
        if (!Verifier()) return;
        Nettoyer();

        var groupe = new GameObject("Atelier_baton").transform;

        AlbumEtPostit();
        ConstruireAtelier(groupe);
        PorteAtelier();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Atelier du bâton installé : album + clé de l'atelier dans la commode de la salle des outils, atelier fermé à clé, " +
                  "plan de travail avec crochet et cale d'assemblage, bac de manches en bois, carnet de Piotrov au mur. Enregistre la scène (Ctrl+S), puis Play.");
    }

    // ------------------------------------------------------------------ vérifications et nettoyage
    static bool Verifier()
    {
        foreach (var n in new[] { "Etage_porte_atelier", "Outils_etabli" })
        {
            if (GameObject.Find(n) == null)
            {
                Debug.LogError("Atelier : « " + n + " » introuvable. Ouvre la scène « Maison » (générée par « Maison > Générer le rez-de-chaussée ») avant de lancer ce menu.");
                return false;
            }
        }
        return true;
    }

    static void Nettoyer()
    {
        foreach (var nom in new[] { "Atelier_baton", "Album_piotrov", "Postit_ami" })
        {
            GameObject g;
            while ((g = GameObject.Find(nom)) != null) Object.DestroyImmediate(g);
        }
        var aSupprimer = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t != null && System.Array.IndexOf(A_RETIRER, t.name) >= 0) aSupprimer.Add(t.gameObject);
        foreach (var g in aSupprimer) if (g != null) Object.DestroyImmediate(g);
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

    // Matériau de la maison s'il existe (même bois que l'établi d'origine), sinon un matériau de secours
    static Material Existant(string nom, Color secours, float lisse = 0.3f, float metal = 0f)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(DIR_MAT + "/" + nom + ".mat");
        return m != null ? m : Mat(nom + "_secours", secours, lisse, metal);
    }

    static Material BoisUse() { return Mat("M_atelier_bois_use", new Color(0.36f, 0.30f, 0.25f), 0.15f, 0f); }                 // manche : bois gris-brun usé
    static Material MetalGris() { return Mat("M_atelier_metal_gris", new Color(0.60f, 0.61f, 0.63f), 0.4f, 0.75f); }           // crochet : acier gris rayé
    static Material Creux() { return Mat("M_atelier_creux", new Color(0.03f, 0.025f, 0.02f), 0.2f, 0f); }
    static Material PlancheBac() { return Mat("M_atelier_planche_bac", new Color(0.28f, 0.2f, 0.14f), 0.1f, 0f); }

    static GameObject Cube(Transform parent, string nom, Vector3 pos, Vector3 taille, Material m, bool monde = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nom;
        go.transform.SetParent(parent, false);
        if (monde) go.transform.position = pos; else go.transform.localPosition = pos;
        go.transform.localScale = taille;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    static GameObject Cyl(Transform parent, string nom, Vector3 pos, float rayon, float hauteur, Material m, Vector3 euler, bool monde = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nom;
        go.transform.SetParent(parent, false);
        if (monde) go.transform.position = pos; else go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = new Vector3(rayon * 2f, hauteur / 2f, rayon * 2f);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    static BoxCollider Boite(GameObject go, Vector3 centre, Vector3 taille)
    {
        var bc = go.AddComponent<BoxCollider>();
        bc.center = centre;
        bc.size = taille;
        return bc;
    }

    // ------------------------------------------------------------------ 1. Album et post-it dans la commode de la salle des outils
    static void AlbumEtPostit()
    {
        // La commode (finition 5b) : on la fabrique si elle ne l'est pas encore
        if (GameObject.Find("Outils_etabli_tiroir_1") == null) Finitions.CommodeOutils();
        var tiroirHaut = GameObject.Find("Outils_etabli_tiroir_1");     // le tiroir du haut (numéroté 1)
        var tiroirBas = GameObject.Find("Outils_etabli_tiroir_0");
        if (tiroirHaut == null || tiroirBas == null)
        {
            Debug.LogWarning("Atelier : les tiroirs de la commode (« Outils_etabli_tiroir_0 / _1 ») n'existent pas. Lance « Maison > 5. Finitions > Tout appliquer » puis relance ce menu : " +
                             "sans eux, l'album et le post-it ne sont pas posés, et la clé de l'atelier est introuvable.");
            return;
        }

        // Post-it de Stepan : dans le tiroir du bas, posé au centre (avec le marteau et la boîte de clous de chaque côté)
        var postit = new GameObject("Postit_ami");
        postit.transform.SetParent(tiroirBas.transform, false);
        postit.transform.localPosition = PosDansTiroir(tiroirBas.transform, 0.0035f);
        postit.transform.localRotation = Quaternion.Euler(0f, 14f, 0f);
        var jaune = Existant("M_postit", new Color(0.9f, 0.8f, 0.3f), 0.1f, 0f);
        Cube(postit.transform, "Papier", Vector3.zero, new Vector3(0.075f, 0.004f, 0.075f), jaune, false);
        Cube(postit.transform, "Ecriture", new Vector3(0f, 0.0022f, 0f), new Vector3(0.05f, 0.0005f, 0.03f), Creux(), false);
        Boite(postit, Vector3.zero, new Vector3(0.08f, 0.02f, 0.08f));
        postit.AddComponent<Lisible>().id = "postit_ami";

        // Album : dans le tiroir du haut, au centre (outils de chaque côté)
        var album = new GameObject("Album_piotrov");
        album.transform.SetParent(tiroirHaut.transform, false);
        album.transform.localPosition = PosDansTiroir(tiroirHaut.transform, 0.02f);
        album.transform.localRotation = Quaternion.Euler(0f, -8f, 0f);
        var cuir = Mat("M_album_cuir", new Color(0.30f, 0.08f, 0.08f), 0.3f, 0f);
        var pages = Mat("M_album_pages", new Color(0.85f, 0.80f, 0.66f), 0.1f, 0f);
        var laiton = Existant("M_laiton", new Color(0.62f, 0.48f, 0.2f), 0.55f, 0.8f);
        Cube(album.transform, "Couverture_dessous", new Vector3(0f, -0.016f, 0f), new Vector3(0.24f, 0.008f, 0.17f), cuir, false);
        Cube(album.transform, "Pages", new Vector3(0f, -0.002f, 0.003f), new Vector3(0.22f, 0.022f, 0.158f), pages, false);
        Cube(album.transform, "Couverture_dessus", new Vector3(0f, 0.013f, 0f), new Vector3(0.24f, 0.008f, 0.17f), cuir, false);
        Cube(album.transform, "Dos", new Vector3(-0.118f, -0.002f, 0f), new Vector3(0.008f, 0.04f, 0.17f), cuir, false);
        Cube(album.transform, "Etiquette", new Vector3(0.02f, 0.0175f, 0f), new Vector3(0.1f, 0.001f, 0.05f), laiton, false);
        Boite(album, Vector3.zero, new Vector3(0.25f, 0.045f, 0.18f));
        album.AddComponent<AlbumPhotos>();      // la clé de l'atelier est sur la dernière page (F pour la prendre)
    }

    // Centre du tiroir (sur le plancher) en coordonnées locales du tiroir
    static Vector3 PosDansTiroir(Transform tiroir, float hauteurAuDessus)
    {
        var plancher = tiroir.Find("Plancher");
        Vector3 p = plancher != null ? plancher.localPosition : Vector3.zero;
        return new Vector3(0f, p.y + 0.005f + hauteurAuDessus, p.z);
    }

    // ------------------------------------------------------------------ 2. L'atelier : plan de travail, crochet, bac de manches, carnet
    static void ConstruireAtelier(Transform groupe)
    {
        var bois = Existant("M_porte", new Color(0.30f, 0.2f, 0.12f), 0.3f, 0f);
        var panneau = Existant("M_panneau", new Color(0.25f, 0.17f, 0.1f), 0.2f, 0f);
        var inox = Existant("M_inox", new Color(0.55f, 0.55f, 0.58f), 0.6f, 0.8f);
        var verre = Mat("M_atelier_bocal", new Color(0.30f, 0.36f, 0.26f), 0.7f, 0f);

        // Plan de travail : plateau épais, 4 pieds, tablette basse
        float cx = (BANC_X0 + BANC_X1) / 2f, cz = (BANC_Z0 + BANC_Z1) / 2f, lx = BANC_X1 - BANC_X0, lz = BANC_Z1 - BANC_Z0;
        var plateau = Cube(groupe, "Plan_de_travail_plateau", new Vector3(cx, DESSUS - 0.035f, cz), new Vector3(lx, 0.07f, lz), bois);
        Boite(plateau, Vector3.zero, Vector3.one);
        foreach (float px in new[] { BANC_X0 + 0.08f, BANC_X1 - 0.08f })
            foreach (float pz in new[] { BANC_Z0 + 0.08f, BANC_Z1 - 0.08f })
                Cube(groupe, "Plan_de_travail_pied", new Vector3(px, EY + (DESSUS - EY - 0.07f) / 2f, pz), new Vector3(0.08f, DESSUS - EY - 0.07f, 0.08f), panneau);
        var tablette = Cube(groupe, "Plan_de_travail_tablette", new Vector3(cx, EY + 0.28f, cz), new Vector3(lx - 0.2f, 0.03f, lz - 0.16f), panneau);
        Boite(tablette, Vector3.zero, Vector3.one);

        // Un peu de vie sur le plan de travail : deux couteaux et trois bocaux (comme l'ancien établi)
        Cube(groupe, "Atelier_couteau_1", new Vector3(0.7f, DESSUS + 0.006f, 8.62f), new Vector3(0.5f, 0.012f, 0.035f), inox).transform.rotation = Quaternion.Euler(0f, 12f, 0f);
        Cube(groupe, "Atelier_couteau_2", new Vector3(0.75f, DESSUS + 0.006f, 8.40f), new Vector3(0.45f, 0.012f, 0.035f), inox).transform.rotation = Quaternion.Euler(0f, -9f, 0f);
        for (int k = 0; k < 3; k++)
            Cyl(groupe, "Atelier_bocal", new Vector3(0.45f + k * 0.2f, DESSUS + 0.09f, 8.78f), 0.05f, 0.18f, verre, Vector3.zero);

        ConstruireCrochet(groupe);
        ConstruireCale(groupe);
        ConstruireBac(groupe);
        ConstruireCarnet(groupe);
    }

    // Le crochet : douille creuse + tige plate à crans + pointe en crochet, acier gris rayé, posé à plat sur le plan de travail
    static void ConstruireCrochet(Transform groupe)
    {
        var metal = MetalGris();
        var creux = Creux();
        var root = new GameObject("Crochet_atelier").transform;
        root.SetParent(groupe, false);
        root.position = new Vector3(1.45f, DESSUS + 0.016f, 8.4f);
        root.rotation = Quaternion.Euler(0f, -20f, 0f);

        Cyl(root, "Douille", Vector3.zero, 0.016f, 0.06f, metal, new Vector3(0f, 0f, 90f), false);
        Cyl(root, "Douille_creux", new Vector3(-0.0305f, 0f, 0f), 0.011f, 0.002f, creux, new Vector3(0f, 0f, 90f), false);
        Cube(root, "Tige", new Vector3(0.0725f, -0.012f, 0f), new Vector3(0.085f, 0.008f, 0.026f), metal, false);
        Cube(root, "Cran_1", new Vector3(0.06f, -0.012f, 0.020f), new Vector3(0.016f, 0.008f, 0.014f), metal, false);
        Cube(root, "Cran_2", new Vector3(0.09f, -0.012f, 0.020f), new Vector3(0.016f, 0.008f, 0.014f), metal, false);
        Cube(root, "Pointe_a", new Vector3(0.121f, -0.012f, -0.012f), new Vector3(0.012f, 0.008f, 0.05f), metal, false);
        Cube(root, "Pointe_b", new Vector3(0.103f, -0.012f, -0.0365f), new Vector3(0.03f, 0.008f, 0.012f), metal, false);
        Boite(root.gameObject, new Vector3(0.055f, -0.005f, -0.01f), new Vector3(0.16f, 0.04f, 0.09f)).isTrigger = true;

        var r = root.gameObject.AddComponent<Ramassable>();
        r.nom = AssemblageBaton.Crochet;
        r.couleur = new Color(0.72f, 0.74f, 0.78f);
    }

    // La cale d'assemblage : deux liteaux en V sur une planche, c'est là qu'on colle le crochet au manche
    static void ConstruireCale(Transform groupe)
    {
        var bois = BoisUse();
        var root = new GameObject("Cale_assemblage").transform;
        root.SetParent(groupe, false);
        root.position = new Vector3(2.3f, DESSUS, 8.4f);
        Cube(root, "Cale_base", new Vector3(0f, 0.015f, 0f), new Vector3(0.38f, 0.03f, 0.17f), bois, false);
        Cube(root, "Cale_liteau_1", new Vector3(0f, 0.0475f, -0.045f), new Vector3(0.38f, 0.035f, 0.035f), bois, false);
        Cube(root, "Cale_liteau_2", new Vector3(0f, 0.0475f, 0.045f), new Vector3(0.38f, 0.035f, 0.035f), bois, false);
        Cube(root, "Cale_tache_colle", new Vector3(0.05f, 0.0305f, 0f), new Vector3(0.08f, 0.001f, 0.05f), Mat("M_atelier_colle_seche", new Color(0.78f, 0.7f, 0.45f), 0.1f, 0f), false);
        Boite(root.gameObject, new Vector3(0f, 0.04f, 0f), new Vector3(0.4f, 0.09f, 0.2f)).isTrigger = true;
        root.gameObject.AddComponent<AssemblageBaton>();
    }

    // Le bac de bâtons : caisse en vieilles planches contre le plan de travail, cinq manches en bois qui dépassent
    static void ConstruireBac(Transform groupe)
    {
        var planche = PlancheBac();
        float bx0 = 3.22f, bx1 = 3.66f, bz0 = 8.21f, bz1 = 8.79f, h = 0.45f;
        float cx = (bx0 + bx1) / 2f, cz = (bz0 + bz1) / 2f;
        var fond = Cube(groupe, "Bac_fond", new Vector3(cx, EY + 0.015f, cz), new Vector3(bx1 - bx0, 0.03f, bz1 - bz0), planche);
        Boite(fond, Vector3.zero, Vector3.one);
        Boite(Cube(groupe, "Bac_cote_ouest", new Vector3(bx0 + 0.01f, EY + h / 2f, cz), new Vector3(0.02f, h, bz1 - bz0), planche), Vector3.zero, Vector3.one);
        Boite(Cube(groupe, "Bac_cote_est", new Vector3(bx1 - 0.01f, EY + h / 2f, cz), new Vector3(0.02f, h, bz1 - bz0), planche), Vector3.zero, Vector3.one);
        Boite(Cube(groupe, "Bac_cote_sud", new Vector3(cx, EY + h / 2f, bz0 + 0.01f), new Vector3(bx1 - bx0, h, 0.02f), planche), Vector3.zero, Vector3.one);
        Boite(Cube(groupe, "Bac_cote_nord", new Vector3(cx, EY + h / 2f, bz1 - 0.01f), new Vector3(bx1 - bx0, h, 0.02f), planche), Vector3.zero, Vector3.one);
        Cube(groupe, "Bac_tasseau_1", new Vector3(cx, EY + 0.1f, bz0 - 0.005f), new Vector3(bx1 - bx0 + 0.04f, 0.04f, 0.01f), planche);
        Cube(groupe, "Bac_tasseau_2", new Vector3(cx, EY + 0.32f, bz0 - 0.005f), new Vector3(bx1 - bx0 + 0.04f, 0.04f, 0.01f), planche);

        // 5 manches, un peu penchés (x, z, inclinaison autour de X, autour de Z)
        float[][] manches = {
            new[] { 3.33f, 8.35f, 4f, -5f }, new[] { 3.44f, 8.47f, -3f, 3f }, new[] { 3.56f, 8.37f, 5f, 6f },
            new[] { 3.35f, 8.63f, -5f, -3f }, new[] { 3.53f, 8.66f, 3f, 5f }
        };
        for (int i = 0; i < manches.Length; i++) Manche(groupe, i, manches[i]);
    }

    // Un manche de bois usé : corps épais + partie plus fine terminée par une bague métallique (là où se fixe le crochet)
    static void Manche(Transform groupe, int i, float[] m)
    {
        var bois = BoisUse();
        var metal = MetalGris();
        var root = new GameObject("Manche_bois_" + (i + 1)).transform;
        root.SetParent(groupe, false);
        root.position = new Vector3(m[0], EY + 0.03f, m[1]);
        root.rotation = Quaternion.Euler(m[2], i * 40f, m[3]);

        Cyl(root, "Corps", new Vector3(0f, 0.25f, 0f), 0.018f, 0.5f, bois, Vector3.zero, false);
        Cyl(root, "Fin", new Vector3(0f, 0.62f, 0f), 0.0125f, 0.25f, bois, Vector3.zero, false);
        Cyl(root, "Bague", new Vector3(0f, 0.765f, 0f), 0.0145f, 0.035f, metal, Vector3.zero, false);
        Boite(root.gameObject, new Vector3(0f, 0.55f, 0f), new Vector3(0.07f, 0.5f, 0.07f)).isTrigger = true;

        var r = root.gameObject.AddComponent<Ramassable>();
        r.nom = AssemblageBaton.Manche;
        r.couleur = new Color(0.50f, 0.40f, 0.31f);
    }

    // Le carnet de Piotrov, accroché par une ficelle à un clou, sur le mur nord au-dessus du plan de travail (face intérieure du mur : z = 8,9)
    static void ConstruireCarnet(Transform groupe)
    {
        var cuir = Mat("M_atelier_cuir", new Color(0.12f, 0.10f, 0.09f), 0.3f, 0f);
        var pages = Mat("M_album_pages", new Color(0.85f, 0.80f, 0.66f), 0.1f, 0f);
        var fer = MetalGris();
        float x = 1.8f, y = EY + 1.5f;

        var couv = Cube(groupe, "Carnet_atelier", new Vector3(x, y, 8.8875f), new Vector3(0.20f, 0.28f, 0.025f), cuir);
        Boite(couv, Vector3.zero, Vector3.one).isTrigger = true;
        couv.AddComponent<Lisible>().id = "carnet_atelier";
        Cube(couv.transform, "Carnet_pages", new Vector3(0.015f, 0f, 0.0f), new Vector3(0.88f, 0.94f, 1.02f), pages, false);      // tranche des pages (légèrement débordante)
        Cube(couv.transform, "Carnet_elastique", new Vector3(0.30f, 0f, -0.05f), new Vector3(0.07f, 1.01f, 1.05f), Creux(), false);
        Cyl(groupe, "Carnet_clou", new Vector3(x, y + 0.19f, 8.885f), 0.006f, 0.03f, fer, new Vector3(90f, 0f, 0f));
        Cube(groupe, "Carnet_ficelle_1", new Vector3(x - 0.04f, y + 0.165f, 8.88f), new Vector3(0.004f, 0.094f, 0.003f), Creux()).transform.rotation = Quaternion.Euler(0f, 0f, -58f);
        Cube(groupe, "Carnet_ficelle_2", new Vector3(x + 0.04f, y + 0.165f, 8.88f), new Vector3(0.004f, 0.094f, 0.003f), Creux()).transform.rotation = Quaternion.Euler(0f, 0f, 58f);
    }

    // ------------------------------------------------------------------ 3. L'atelier est fermé à clé (la clé de l'album)
    static void PorteAtelier()
    {
        var g = GameObject.Find("Etage_porte_atelier");
        var p = g != null ? g.GetComponent<Porte>() : null;
        if (p == null) { Debug.LogWarning("Atelier : « Etage_porte_atelier » n'a pas de composant Porte."); return; }
        p.cleRequise = CLE_ATELIER;
        p.messageVerrouille = "L'atelier est fermé à clé.";
        p.consommerCle = true;                      // la clé se casse dans la serrure
        if (VERROUILLER_ATELIER) p.verrouillee = true;
        EditorUtility.SetDirty(p);
    }
}
