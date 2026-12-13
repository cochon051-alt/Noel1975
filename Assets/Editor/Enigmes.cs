using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Première chaîne d'énigmes de « Noël 1975 » : trousseau de clés (table de nuit de Piotrov) → boîte à outils de l'arrière-cuisine (scie)
/// → planche cassée du hall (clé de la galerie) → galerie de chasse (colle, têtes de cerf à scier : journal intime de Piotrov, tournevis).
/// Menu : Maison > 6. Énigmes. À lancer dans la scène « Maison », APRÈS « Maison > 5. Finitions > Tout appliquer »
/// (c'est la finition 5b qui crée le tiroir de la table de nuit). Sans danger si on le relance : tout est refait.
/// Après une régénération de la maison, il faut le relancer.
/// Il referme aussi la trappe du grenier (camouflée dans le plafond de la salle des outils, l'échelle est rangée).
/// </summary>
public static class Enigmes
{
    const string DIR = "Assets/Maison";
    const string DIR_MAT = DIR + "/Materials";

    // Dimensions de la maison (identiques à MaisonRezDeChaussee.cs)
    const float H = 2.8f;
    const float EY = H + 0.15f;

    // Têtes de cerf de la galerie, comptées depuis la porte (0 = la plus proche de la porte, au bout est ; 3 = tout au fond)
    const int TETE_JOURNAL = 1;     // 2e tête : le bout du journal intime de Piotrov
    const int TETE_TOURNEVIS = 3;   // dernière tête : le tournevis

    [MenuItem("Maison/6. Énigmes (clés, boîte à outils, planche, galerie)", false, 80)]
    public static void Installer()
    {
        if (!VerifierScene()) return;
        Nettoyer();
        var groupe = new GameObject("Enigmes").transform;

        Trousseau(groupe);
        ConstruireBoite(groupe);
        ConstruirePlanche(groupe);
        ConstruireGalerie(groupe);
        CacherTrappeGrenier(groupe);
        ConstruireBoitier(groupe);
        ConstruireHauteTension(groupe);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Énigmes installées : trousseau dans la table de nuit de Piotrov, boîte à outils sur l'établi de l'arrière-cuisine, " +
                  "planche cassée dans le hall, galerie de chasse fermée à clé (colle + têtes de cerf). Enregistre la scène (Ctrl+S), puis Play.");
    }

    // ------------------------------------------------------------------ Vérifications et nettoyage
    static bool VerifierScene()
    {
        foreach (var n in new[] { "Etabli_plateau", "Etage_porte_galerie" })
        {
            if (GameObject.Find(n) == null)
            {
                Debug.LogError("Énigmes : « " + n + " » introuvable. Ouvre la scène « Maison » (générée par « Maison > Générer le rez-de-chaussée ») avant de lancer ce menu.");
                return false;
            }
        }
        if (Trophees().Count < 4)
        {
            Debug.LogError("Énigmes : il faut les 4 trophées « Trophee_galerie » de la galerie de chasse. Ouvre la scène « Maison ».");
            return false;
        }
        return true;
    }

    static readonly string[] ELEMENTS_ECHELLE = { "Echelle_grenier_montant_g", "Echelle_grenier_montant_d", "Echelle_grenier_barreau", "Echelle_grenier" };

    // Les 4 trophées de la galerie, du bord de la porte (est) jusqu'au fond (ouest)
    static List<Transform> Trophees()
    {
        var l = new List<Transform>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t != null && t.name == "Trophee_galerie") l.Add(t);
        l.Sort((a, b) => b.position.x.CompareTo(a.position.x));
        return l;
    }

    static void Nettoyer()
    {
        // 1. Têtes de cerf déjà équipées : on remet les morceaux de la tête sur le trophée
        foreach (var tr in Trophees())
        {
            var td = tr.GetComponent<TeteDeCerf>();
            if (td == null) continue;
            var w = tr.Find("Tete_cerf");
            if (w != null)
            {
                var enfants = new List<Transform>();
                foreach (Transform c in w) enfants.Add(c);
                foreach (var c in enfants)
                {
                    if (c.name.StartsWith("Enigme_")) Object.DestroyImmediate(c.gameObject);   // papier, tournevis
                    else c.SetParent(tr, true);
                }
                Object.DestroyImmediate(w.gameObject);
            }
            var bc = tr.GetComponent<BoxCollider>();
            Object.DestroyImmediate(td);
            if (bc != null) Object.DestroyImmediate(bc);
        }
        // 2. Trappe et échelle d'origine du grenier : on les remet comme à la génération (la trappe cachée les reprend ensuite en charge)
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t != null && (t.name == "Trappe_grenier_battant" || t.name == "Trappe_grenier_anneau" || System.Array.IndexOf(ELEMENTS_ECHELLE, t.name) >= 0))
                t.gameObject.SetActive(true);
        // 3. Tous les objets des énigmes
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t != null && (t.name.StartsWith("Enigme_") || t.name == "Enigmes"))
                Object.DestroyImmediate(t.gameObject);
    }

    // ------------------------------------------------------------------ Matériaux et formes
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

    static Material Laiton() { return Mat("M_enigmes_laiton", new Color(0.62f, 0.48f, 0.2f), 0.55f, 0.8f); }
    static Material Acier() { return Mat("M_enigmes_acier", new Color(0.55f, 0.55f, 0.58f), 0.5f, 0.85f); }
    static Material Sombre() { return Mat("M_enigmes_creux", new Color(0.03f, 0.025f, 0.02f), 0.2f, 0f); }
    static Material BoisFonce() { return Mat("M_enigmes_manche", new Color(0.35f, 0.2f, 0.1f), 0.3f, 0f); }

    static GameObject Cube(Transform parent, string nom, Vector3 pos, Vector3 taille, Material m, Vector3 euler = default(Vector3))
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nom;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = taille;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    // Cylindre (axe Y par défaut)
    static GameObject Cyl(Transform parent, string nom, Vector3 pos, float rayon, float hauteur, Material m, Vector3 euler = default(Vector3))
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nom;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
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

    // Clé posée à plat (plan XZ) : l'anneau en (0,0,0), la tige vers +Z
    static Transform Cle(Transform parent, string nom, Vector3 pos, float yaw, float longueur, bool anneau)
    {
        var laiton = Laiton();
        var c = new GameObject(nom).transform;
        c.SetParent(parent, false);
        c.localPosition = pos;
        c.localRotation = Quaternion.Euler(0f, yaw, 0f);
        if (anneau)
        {
            Cyl(c, "Anneau", Vector3.zero, 0.016f, 0.005f, laiton);
            Cyl(c, "Anneau_trou", Vector3.zero, 0.008f, 0.0058f, Sombre());
        }
        Cube(c, "Tige", new Vector3(0f, 0f, 0.016f + longueur / 2f), new Vector3(0.006f, 0.005f, longueur), laiton);
        Cube(c, "Panneton", new Vector3(0.008f, 0f, 0.016f + longueur - 0.008f), new Vector3(0.014f, 0.005f, 0.014f), laiton);
        Cube(c, "Dent", new Vector3(0.007f, 0f, 0.016f + longueur - 0.026f), new Vector3(0.01f, 0.005f, 0.008f), laiton);
        return c;
    }

    // Endroit de base d'un objet ramassable : même parent et même position que l'objet ; E y repose l'objet (voir EmplacementObjet)
    static EmplacementObjet Emplacement(GameObject objet, string nom, Vector3 centre, Vector3 taille)
    {
        var go = new GameObject("Enigme_emplacement_" + nom.Replace(' ', '_'));
        go.transform.SetParent(objet.transform.parent, false);
        go.transform.localPosition = objet.transform.localPosition;
        go.transform.localRotation = objet.transform.localRotation;
        Boite(go, centre, taille);
        var e = go.AddComponent<EmplacementObjet>();
        e.nomObjet = nom;
        e.objet = objet;
        return e;
    }

    static void Ramassage(GameObject go, string nom, Color couleur)
    {
        var r = go.AddComponent<Ramassable>();
        r.nom = nom;
        r.couleur = couleur;
    }

    // ------------------------------------------------------------------ 1. Trousseau dans la table de nuit de Piotrov (chambre 1)
    static void Trousseau(Transform groupe)
    {
        var tiroir = GameObject.Find("Chevet_chambre1_tiroir_0");
        var g = new GameObject("Enigme_trousseau");
        if (tiroir != null)
        {
            // dans le tiroir de la table de nuit, posé sur le livre
            g.transform.SetParent(tiroir.transform, false);
            var plancher = tiroir.transform.Find("Plancher");
            Vector3 p = plancher != null ? plancher.localPosition : Vector3.zero;
            bool livre = tiroir.transform.Find("Livre") != null;
            g.transform.localPosition = new Vector3(-0.07f, p.y + (livre ? 0.039f : 0.01f), p.z);
        }
        else
        {
            // finition 5b pas encore faite (le chevet est encore un bloc plein) : le trousseau est posé dessus
            g.transform.SetParent(groupe, false);
            g.transform.position = new Vector3(6.2f, EY + 0.5f + 0.005f, 2.5f);
            Debug.LogWarning("Énigmes : le tiroir « Chevet_chambre1_tiroir_0 » n'existe pas encore. Le trousseau est posé SUR la table de nuit. " +
                             "Lance « Maison > 5. Finitions > Tout appliquer » puis relance ce menu pour qu'il soit dans le tiroir.");
        }
        Cle(g.transform, "Cle_a", Vector3.zero, -55f, 0.045f, true);
        Cle(g.transform, "Cle_b", Vector3.zero, 15f, 0.05f, false);
        Cle(g.transform, "Cle_c", Vector3.zero, 80f, 0.04f, false);
        Boite(g, new Vector3(0f, 0.01f, 0.025f), new Vector3(0.12f, 0.03f, 0.12f));
        Ramassage(g, "Trousseau de clés", new Color(0.62f, 0.48f, 0.2f));
        Emplacement(g, "Trousseau de clés", new Vector3(0f, 0.01f, 0.025f), new Vector3(0.12f, 0.03f, 0.12f));   // pour le reposer dans le tiroir
    }

    // ------------------------------------------------------------------ 2. Boîte à outils sur l'établi de l'arrière-cuisine
    static void ConstruireBoite(Transform groupe)
    {
        var rouge = Mat("M_enigmes_boite_rouge", new Color(0.55f, 0.09f, 0.07f), 0.45f, 0.5f);
        var sombre = Sombre();
        var laiton = Laiton();
        var acier = Acier();
        var bois = BoisFonce();

        // sur le plateau de l'établi (x 0,1 -> 0,7 ; z 0,4 -> 2,8 ; dessus à y = 0,9), côté mur ouest
        var racine = new GameObject("Enigme_boite_a_outils");
        racine.transform.SetParent(groupe, false);
        racine.transform.position = new Vector3(0.40f, 0.90f, 1.70f);
        var r = racine.transform;

        // caisse : fond et quatre parois (creuse : on voit la scie dedans)
        Cube(r, "Fond", new Vector3(0f, 0.008f, 0f), new Vector3(0.22f, 0.016f, 0.5f), sombre);
        Cube(r, "Paroi_ouest", new Vector3(-0.1f, 0.06f, 0f), new Vector3(0.02f, 0.12f, 0.5f), rouge);
        Cube(r, "Paroi_est", new Vector3(0.1f, 0.06f, 0f), new Vector3(0.02f, 0.12f, 0.5f), rouge);
        Cube(r, "Paroi_sud", new Vector3(0f, 0.06f, -0.24f), new Vector3(0.22f, 0.12f, 0.02f), rouge);
        Cube(r, "Paroi_nord", new Vector3(0f, 0.06f, 0.24f), new Vector3(0.22f, 0.12f, 0.02f), rouge);
        Cube(r, "Fermoir", new Vector3(0.112f, 0.105f, 0f), new Vector3(0.008f, 0.03f, 0.05f), laiton);

        // collisions des parois (toujours actives)
        var parois = new GameObject("Parois");
        parois.transform.SetParent(r, false);
        Boite(parois, new Vector3(0f, 0.008f, 0f), new Vector3(0.22f, 0.016f, 0.5f));
        Boite(parois, new Vector3(-0.1f, 0.06f, 0f), new Vector3(0.02f, 0.12f, 0.5f));
        Boite(parois, new Vector3(0.1f, 0.06f, 0f), new Vector3(0.02f, 0.12f, 0.5f));
        Boite(parois, new Vector3(0f, 0.06f, -0.24f), new Vector3(0.22f, 0.12f, 0.02f));
        Boite(parois, new Vector3(0f, 0.06f, 0.24f), new Vector3(0.22f, 0.12f, 0.02f));

        // couvercle : charnière côté mur (ouest), il se relève vers le mur
        var charniere = new GameObject("Couvercle").transform;
        charniere.SetParent(r, false);
        charniere.localPosition = new Vector3(-0.11f, 0.12f, 0f);
        Cube(charniere, "Couvercle_plaque", new Vector3(0.11f, 0.0125f, 0f), new Vector3(0.22f, 0.025f, 0.5f), rouge);
        Cube(charniere, "Poignee", new Vector3(0.11f, 0.03f, 0f), new Vector3(0.03f, 0.012f, 0.18f), sombre);
        var colCouvercle = new GameObject("Couvercle_collider");
        colCouvercle.transform.SetParent(charniere, false);
        colCouvercle.transform.localPosition = new Vector3(0.11f, 0.0125f, 0f);
        var bcCouvercle = Boite(colCouvercle, Vector3.zero, new Vector3(0.22f, 0.025f, 0.5f));

        // la scie, posée au fond de la caisse
        var scieGO = new GameObject("Scie_dans_boite");
        scieGO.transform.SetParent(r, false);
        scieGO.transform.localPosition = new Vector3(0f, 0.016f, 0f);
        var visuel = new GameObject("Scie_visuel").transform;
        visuel.SetParent(scieGO.transform, false);
        Cube(visuel, "Lame", new Vector3(0f, 0.004f, -0.06f), new Vector3(0.07f, 0.003f, 0.3f), acier);
        Cube(visuel, "Dents", new Vector3(0.036f, 0.004f, -0.06f), new Vector3(0.006f, 0.004f, 0.3f), sombre);
        Cube(visuel, "Manche", new Vector3(0f, 0.016f, 0.15f), new Vector3(0.05f, 0.03f, 0.1f), bois);
        Cube(visuel, "Manche_trou", new Vector3(0f, 0.016f, 0.15f), new Vector3(0.02f, 0.032f, 0.04f), sombre);
        Boite(scieGO, new Vector3(0f, 0.012f, -0.005f), new Vector3(0.09f, 0.04f, 0.44f));

        var boite = racine.AddComponent<BoiteAOutils>();
        var scie = scieGO.AddComponent<ScieDansBoite>();
        scie.boite = boite;
        scie.visuel = visuel.gameObject;
        scie.couleur = new Color(0.62f, 0.62f, 0.66f);
        boite.couvercle = charniere;
        boite.collidersFerme = new Collider[] { bcCouvercle };
        boite.scie = scie;
        boite.verrouillee = true;
        boite.ouverte = false;
        boite.cleRequise = "Trousseau de clés";
    }

    // ------------------------------------------------------------------ 3. Planche cassée du hall, avec la clé de la galerie dessous
    // La planche est discrète : même matériau que le parquet du hall, motif aligné sur celui du sol, à fleur du sol (6 mm),
    // sans lambourdes ni liseré sombre, dessus à 1 mm du sol. Seul indice : une fissure très fine en travers.
    const float SOL_HALL_X0 = 11.4f;   // origine du motif du parquet du hall (dalle « Sol_hall », 2 m par répétition de texture)

    // Applique le matériau du parquet et un motif aligné sur le sol (UV calculés à partir des positions réelles dans le monde)
    static void ParquetMonde(GameObject go, Material parquet)
    {
        MaterielMonde(go, parquet, SOL_HALL_X0, 0f, 2f);
    }

    // Applique un matériau avec des UV calculés sur la position réelle dans le monde (le motif se raccorde avec le sol ou le plafond voisin)
    static void MaterielMonde(GameObject go, Material mat, float x0, float z0, float tile)
    {
        var parquet = mat;
        go.GetComponent<MeshRenderer>().sharedMaterial = parquet;
        var mf = go.GetComponent<MeshFilter>();
        var mesh = Object.Instantiate(mf.sharedMesh);
        var v = mesh.vertices;
        var uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 w = go.transform.TransformPoint(v[i]);
            uv[i] = new Vector2((w.x - x0) / tile, (w.z - z0) / tile);
        }
        mesh.uv = uv;
        mf.sharedMesh = mesh;
    }

    static void ConstruirePlanche(Transform groupe)
    {
        var sombre = Sombre();
        var parquet = AssetDatabase.LoadAssetAtPath<Material>(DIR_MAT + "/M_parquet.mat");
        if (parquet == null)
        {
            Debug.LogWarning("Énigmes : matériau « M_parquet » introuvable (la maison a-t-elle été générée ?). La planche prend une couleur de bois par défaut.");
            parquet = Mat("M_enigmes_planche", new Color(0.30f, 0.18f, 0.09f), 0.25f, 0f);
        }

        // Le parquet du hall est fait de lames de 25 cm de large et 1 m de long, posées dans le sens est-ouest (axe X), en rangées de 25 cm.
        // La planche est EXACTEMENT une de ces lames : rangée z = 1,75 -> 2,0 (à gauche de l'entrée, loin des murs), x = 12,071 -> 13,071
        // (les extrémités tombent sur les raccords du parquet). Elle est donc identique à ses voisines ; seules des fissures dans le sens des lames la trahissent.
        var zone = new GameObject("Enigme_planche_zone").transform;
        zone.SetParent(groupe, false);
        zone.position = new Vector3(12.571f, 0f, 1.875f);

        // le creux sous la planche : exactement sa taille, donc invisible tant qu'elle est en place
        Cube(zone, "Creux", new Vector3(0f, 0.00035f, 0f), new Vector3(0.994f, 0.0007f, 0.244f), sombre);

        // la clé de la galerie, posée dans le creux (cachée tant que la planche est en place)
        var cle = Cle(zone, "Enigme_cle_galerie", new Vector3(-0.1f, 0.0075f, 0f), 75f, 0.09f, true);
        Boite(cle.gameObject, new Vector3(0f, 0.004f, 0.05f), new Vector3(0.05f, 0.03f, 0.12f));
        Ramassage(cle.gameObject, "Clé de la galerie", new Color(0.62f, 0.48f, 0.2f));
        var empCle = Emplacement(cle.gameObject, "Clé de la galerie", new Vector3(0f, 0.004f, 0.05f), new Vector3(0.05f, 0.03f, 0.12f));

        // la planche : à fleur du sol (dessus à 1 mm), motif du parquet aligné sur le sol
        var pl = new GameObject("Enigme_planche");
        pl.transform.SetParent(zone, false);
        pl.transform.localPosition = Vector3.zero;
        var t = pl.transform;
        ParquetMonde(Cube(t, "Planche", Vector3.zero, new Vector3(1.0f, 0.002f, 0.25f), parquet), parquet);
        // fissures dans le sens des lames (axe X), de longueurs et de positions différentes
        var fiss = Mat("M_enigmes_fissure_noire", new Color(0.04f, 0.025f, 0.015f), 0.1f, 0f);
        Cube(t, "Fissure_1", new Vector3(-0.1f, 0.0012f, -0.055f), new Vector3(0.55f, 0.0005f, 0.005f), fiss, new Vector3(0f, 0.8f, 0f));
        Cube(t, "Fissure_2", new Vector3(0.12f, 0.0012f, 0.04f), new Vector3(0.78f, 0.0005f, 0.006f), fiss, new Vector3(0f, -0.6f, 0f));
        Cube(t, "Fissure_3", new Vector3(-0.28f, 0.0012f, 0.085f), new Vector3(0.3f, 0.0005f, 0.004f), fiss);
        Cube(t, "Fissure_4", new Vector3(0.3f, 0.0012f, -0.08f), new Vector3(0.25f, 0.0005f, 0.004f), fiss, new Vector3(0f, 1.2f, 0f));
        Boite(pl, Vector3.zero, new Vector3(1.0f, 0.03f, 0.25f));
        var pm = pl.AddComponent<PlancheMobile>();
        pm.decalage = new Vector3(0f, 0f, 0.4f);        // elle glisse sur la rangée voisine
        pm.cacheSous = cle.gameObject;
        empCle.planche = pm;                 // on ne peut reposer la clé que planche soulevée
    }

    // ------------------------------------------------------------------ 5. Trappe du grenier cachée
    // Dans la génération d'origine, la trappe pend ouverte au plafond de la salle des outils et l'échelle est dépliée. Ici on cache la trappe
    // d'origine, on pose un panneau en matériau de plafond qui ferme le trou (à fleur du plafond, aucun anneau) et on range l'échelle.
    static void CacherTrappeGrenier(Transform groupe)
    {
        var echelle = new List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t == null) continue;
            if (t.name == "Trappe_grenier_battant" || t.name == "Trappe_grenier_anneau") { t.gameObject.SetActive(false); continue; }
            if (System.Array.IndexOf(ELEMENTS_ECHELLE, t.name) >= 0) echelle.Add(t.gameObject);
        }
        if (echelle.Count == 0)
        {
            Debug.LogWarning("Énigmes : l'échelle du grenier (« Echelle_grenier… ») est introuvable : trappe non cachée.");
            return;
        }
        var plafond = AssetDatabase.LoadAssetAtPath<Material>(DIR_MAT + "/M_plafond.mat");
        if (plafond == null) plafond = Mat("M_enigmes_plafond", new Color(0.85f, 0.82f, 0.72f), 0.05f, 0f);

        // le trou est x 2,4 -> 3,3 ; z 3,65 -> 4,5 dans le plafond de la salle des outils (dessous à y = EY + H) ; charnière sur son bord ouest
        var racine = new GameObject("Enigme_trappe_grenier");
        racine.transform.SetParent(groupe, false);
        racine.transform.position = new Vector3(2.4f, EY + H, 4.075f);
        var battant = new GameObject("Battant").transform;
        battant.SetParent(racine.transform, false);
        var panneau = Cube(battant, "Panneau", new Vector3(0.45f, 0.024f, 0f), new Vector3(0.9f, 0.05f, 0.85f), plafond);
        MaterielMonde(panneau, plafond, 0f, 0f, 2f);

        var zone = new GameObject("Zone");
        zone.transform.SetParent(racine.transform, false);
        zone.transform.position = new Vector3(2.85f, EY + H - 0.02f, 4.075f);
        var bc = Boite(zone, Vector3.zero, new Vector3(0.9f, 0.12f, 0.85f));
        bc.isTrigger = true;

        // l'accroche : un crochet sous le bout du panneau, qui passe dans un œillet fixé au plafond ; on le décroche avec un bâton
        var fer = Acier();
        Cube(battant, "Crochet_plaque", new Vector3(0.83f, -0.003f, 0f), new Vector3(0.035f, 0.004f, 0.035f), fer);
        Cube(battant, "Crochet_tige", new Vector3(0.83f, -0.02f, 0f), new Vector3(0.006f, 0.034f, 0.006f), fer);
        Cube(battant, "Crochet_barre", new Vector3(0.92f, -0.036f, 0f), new Vector3(0.18f, 0.006f, 0.006f), fer);
        Cube(racine.transform, "Oeillet_plaque", new Vector3(0.99f, -0.002f, 0f), new Vector3(0.05f, 0.004f, 0.06f), fer);
        Cube(racine.transform, "Oeillet_bas", new Vector3(0.99f, -0.048f, 0f), new Vector3(0.006f, 0.006f, 0.05f), fer);
        Cube(racine.transform, "Oeillet_g", new Vector3(0.99f, -0.025f, -0.022f), new Vector3(0.006f, 0.05f, 0.006f), fer);
        Cube(racine.transform, "Oeillet_d", new Vector3(0.99f, -0.025f, 0.022f), new Vector3(0.006f, 0.05f, 0.006f), fer);

        var tg = racine.AddComponent<TrappeGrenier>();
        tg.battant = battant;
        tg.echelle = echelle.ToArray();
        tg.ouverte = false;
        tg.verrouillee = true;
        tg.cleRequise = "Bâton";
    }

    // ------------------------------------------------------------------ 6. Boîtier électrique sur le mur extérieur, derrière la maison
    // Mur ouest (x = 0, épaisseur 20 cm : face extérieure à x = -0,1), entre les deux fenêtres (z 2,3 -> 5,2). Repère local : +Z = vers l'extérieur.
    static void ConstruireBoitier(Transform groupe)
    {
        var gris = Mat("M_enigmes_boitier", new Color(0.42f, 0.46f, 0.47f), 0.45f, 0.6f);
        var jaune = Mat("M_enigmes_jaune", new Color(0.9f, 0.74f, 0.08f), 0.3f, 0f);
        var sombre = Sombre();
        var acier = Acier();
        var laiton = Laiton();
        var ceramique = Mat("M_enigmes_ceramique", new Color(0.93f, 0.9f, 0.8f), 0.5f, 0f);
        var rouge = Mat("M_enigmes_fil_rouge", new Color(0.65f, 0.08f, 0.06f), 0.3f, 0f);

        var racine = new GameObject("Enigme_boitier_electrique");
        racine.transform.SetParent(groupe, false);
        racine.transform.position = new Vector3(-0.1f, 1.1f, 3.75f);
        racine.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
        var r = racine.transform;

        // caisse : fond, côtés, dessus, dessous (creuse)
        Cube(r, "Fond", new Vector3(0f, 0.25f, 0.01f), new Vector3(0.36f, 0.5f, 0.02f), gris);
        Cube(r, "Cote_g", new Vector3(-0.17f, 0.25f, 0.07f), new Vector3(0.02f, 0.5f, 0.14f), gris);
        Cube(r, "Cote_d", new Vector3(0.17f, 0.25f, 0.07f), new Vector3(0.02f, 0.5f, 0.14f), gris);
        Cube(r, "Dessus", new Vector3(0f, 0.49f, 0.07f), new Vector3(0.36f, 0.02f, 0.14f), gris);
        Cube(r, "Dessous", new Vector3(0f, 0.01f, 0.07f), new Vector3(0.36f, 0.02f, 0.14f), gris);
        Cube(r, "Plaque_fond", new Vector3(0f, 0.25f, 0.024f), new Vector3(0.3f, 0.44f, 0.008f), sombre);

        var parois = new GameObject("Parois");
        parois.transform.SetParent(r, false);
        Boite(parois, new Vector3(0f, 0.25f, 0.01f), new Vector3(0.36f, 0.5f, 0.02f));
        Boite(parois, new Vector3(-0.17f, 0.25f, 0.07f), new Vector3(0.02f, 0.5f, 0.14f));
        Boite(parois, new Vector3(0.17f, 0.25f, 0.07f), new Vector3(0.02f, 0.5f, 0.14f));
        Boite(parois, new Vector3(0f, 0.49f, 0.07f), new Vector3(0.36f, 0.02f, 0.14f));
        Boite(parois, new Vector3(0f, 0.01f, 0.07f), new Vector3(0.36f, 0.02f, 0.14f));

        // dedans : deux porte-fusibles, bornier, fils, interrupteur
        var emplacements = new List<EmplacementFusible>();
        float[] xf = { -0.065f, 0.065f };
        for (int i = 0; i < 2; i++)
        {
            Cube(r, "Porte_fusible_" + (i + 1), new Vector3(xf[i], 0.29f, 0.04f), new Vector3(0.07f, 0.14f, 0.032f), sombre);
            Cube(r, "Pince_haut_" + (i + 1), new Vector3(xf[i], 0.35f, 0.062f), new Vector3(0.05f, 0.014f, 0.012f), laiton);
            Cube(r, "Pince_bas_" + (i + 1), new Vector3(xf[i], 0.23f, 0.062f), new Vector3(0.05f, 0.014f, 0.012f), laiton);
            var slot = new GameObject("Enigme_fusible_" + (i + 1));
            slot.transform.SetParent(r, false);
            slot.transform.localPosition = new Vector3(xf[i], 0.29f, 0.06f);
            Boite(slot, Vector3.zero, new Vector3(0.08f, 0.16f, 0.07f));
            var fus = new GameObject("Fusible");
            fus.transform.SetParent(slot.transform, false);
            Cyl(fus.transform, "Corps", Vector3.zero, 0.011f, 0.1f, ceramique);
            Cyl(fus.transform, "Capuchon_haut", new Vector3(0f, 0.05f, 0f), 0.0125f, 0.014f, laiton);
            Cyl(fus.transform, "Capuchon_bas", new Vector3(0f, -0.05f, 0f), 0.0125f, 0.014f, laiton);
            var ef = slot.AddComponent<EmplacementFusible>();
            ef.fusibleVisuel = fus;
            ef.rempli = false;
            emplacements.Add(ef);
        }
        Cube(r, "Bornier", new Vector3(0f, 0.1f, 0.04f), new Vector3(0.26f, 0.03f, 0.03f), sombre);
        for (int i = 0; i < 5; i++) Cube(r, "Borne", new Vector3(-0.1f + i * 0.05f, 0.1f, 0.058f), new Vector3(0.012f, 0.012f, 0.008f), laiton);
        Cube(r, "Fil_rouge_1", new Vector3(xf[0], 0.17f, 0.05f), new Vector3(0.006f, 0.1f, 0.006f), rouge);
        Cube(r, "Fil_noir_1", new Vector3(xf[0] + 0.02f, 0.17f, 0.05f), new Vector3(0.006f, 0.1f, 0.006f), sombre);
        Cube(r, "Fil_rouge_2", new Vector3(xf[1], 0.17f, 0.05f), new Vector3(0.006f, 0.1f, 0.006f), rouge);
        Cube(r, "Fil_noir_2", new Vector3(xf[1] - 0.02f, 0.17f, 0.05f), new Vector3(0.006f, 0.1f, 0.006f), sombre);
        Cube(r, "Interrupteur_socle", new Vector3(0f, 0.42f, 0.04f), new Vector3(0.07f, 0.07f, 0.03f), sombre);
        Cube(r, "Interrupteur_levier", new Vector3(0f, 0.445f, 0.062f), new Vector3(0.014f, 0.05f, 0.014f), rouge);

        // porte : charnière à gauche, s'ouvre vers l'extérieur ; maintenue par 4 vis
        var charniere = new GameObject("Porte").transform;
        charniere.SetParent(r, false);
        charniere.localPosition = new Vector3(-0.18f, 0.25f, 0.14f);
        var vantail = Cube(charniere, "Vantail", new Vector3(0.18f, 0f, 0.01f), new Vector3(0.36f, 0.5f, 0.02f), gris);
        Boite(vantail, Vector3.zero, Vector3.one);          // la collision suit la taille du cube (échelle locale)
        Cube(charniere, "Panneau_danger", new Vector3(0.18f, 0.1f, 0.0215f), new Vector3(0.1f, 0.1f, 0.003f), jaune);
        Cube(charniere, "Eclair_1", new Vector3(0.185f, 0.115f, 0.0235f), new Vector3(0.012f, 0.05f, 0.002f), sombre, new Vector3(0f, 0f, -20f));
        Cube(charniere, "Eclair_2", new Vector3(0.175f, 0.085f, 0.0235f), new Vector3(0.012f, 0.05f, 0.002f), sombre, new Vector3(0f, 0f, -20f));
        Cube(charniere, "Poignee", new Vector3(0.31f, 0f, 0.03f), new Vector3(0.02f, 0.08f, 0.012f), acier);

        var vis = new List<VisBoitier>();
        float[] vx = { 0.04f, 0.32f };
        float[] vy = { 0.21f, -0.21f };
        int n = 0;
        foreach (float x in vx)
            foreach (float y in vy)
            {
                n++;
                Cyl(charniere, "Trou_vis_" + n, new Vector3(x, y, 0.0205f), 0.009f, 0.002f, sombre, new Vector3(90f, 0f, 0f));
                var v = new GameObject("Vis_" + n);
                v.transform.SetParent(charniere, false);
                v.transform.localPosition = new Vector3(x, y, 0.02f);
                Boite(v, new Vector3(0f, 0f, 0.008f), new Vector3(0.04f, 0.04f, 0.03f));
                var visuel = new GameObject("Visuel").transform;
                visuel.SetParent(v.transform, false);
                Cyl(visuel, "Tete", new Vector3(0f, 0f, 0.004f), 0.011f, 0.008f, acier, new Vector3(90f, 0f, 0f));
                Cube(visuel, "Fente", new Vector3(0f, 0f, 0.0085f), new Vector3(0.016f, 0.003f, 0.002f), sombre);
                Cube(visuel, "Fente_croix", new Vector3(0f, 0f, 0.0085f), new Vector3(0.003f, 0.016f, 0.002f), sombre);
                var vb = v.AddComponent<VisBoitier>();
                vb.visuel = visuel.gameObject;
                vb.enPlace = true;
                vis.Add(vb);
            }

        var bo = racine.AddComponent<BoitierElectrique>();
        bo.porte = charniere;
        bo.vis = vis.ToArray();
        bo.fusibles = emplacements.ToArray();
        bo.ouverte = false;
        foreach (var vb in vis) vb.boitier = bo;
    }

    // ------------------------------------------------------------------ 7. Ligne haute tension dans la forêt (pour la suite de l'histoire)
    // Une seule ligne : pylônes en treillis alignés nord-sud à l'ouest de la maison (x = -26), trois câbles (bras d'un seul côté) plus le câble de garde.
    // Aux deux bouts, les câbles continuent tout droit et sortent de la carte (jusqu'à 400 m, dans la brume).
    const float HT_X = -26f;
    static readonly float[] HT_Z = { -42f, -6f, 30f, 66f };

    static void Barre(Transform parent, string nom, Vector3 a, Vector3 b, float epaisseur, Material m)
    {
        Vector3 d = b - a;
        float l = d.magnitude;
        if (l < 0.001f) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nom;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = (a + b) * 0.5f;
        go.transform.localRotation = Quaternion.LookRotation(d.normalized, Mathf.Abs(Vector3.Dot(d.normalized, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up);
        go.transform.localScale = new Vector3(epaisseur, epaisseur, l);
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = m;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.isStatic = true;
    }

    static void ConstruireHauteTension(Transform groupe)
    {
        var acier = Mat("M_enigmes_pylone", new Color(0.36f, 0.4f, 0.42f), 0.35f, 0.6f);
        var cableM = Mat("M_enigmes_cable", new Color(0.05f, 0.05f, 0.06f), 0.3f, 0.2f);
        var isolant = Mat("M_enigmes_isolateur", new Color(0.72f, 0.78f, 0.7f), 0.6f, 0f);

        var racine = new GameObject("Enigme_ligne_haute_tension").transform;
        racine.SetParent(groupe, false);

        // on enlève les arbres au pied des pylônes
        var foret = GameObject.Find("Foret");
        if (foret != null)
        {
            var aEnlever = new List<GameObject>();
            foreach (Transform arbre in foret.transform)
                foreach (float z in HT_Z)
                {
                    float dx = arbre.position.x - HT_X, dz = arbre.position.z - z;
                    if (dx * dx + dz * dz < 4.5f * 4.5f) { aEnlever.Add(arbre.gameObject); break; }
                }
            foreach (var a in aEnlever) Object.DestroyImmediate(a);
        }

        // niveaux des bras et attaches des câbles (x = écart latéral, y = hauteur du câble) : bras d'un seul côté (+x)
        float[] bras = { 15f, 18.5f, 22f };
        float[] demi = { 4.6f, 3.9f, 3.2f };
        var attaches = new List<Vector3>();
        for (int i = 0; i < 3; i++) attaches.Add(new Vector3(demi[i], bras[i] - 1.7f, 0f));
        attaches.Add(new Vector3(0f, 25f, 0f));   // câble de garde au sommet

        foreach (float z in HT_Z)
        {
            var p = new GameObject("Enigme_pylone").transform;
            p.SetParent(racine, false);
            p.position = new Vector3(HT_X, 0f, z);
            Pylone(p, acier, isolant, bras, demi);
        }

        // câbles entre pylônes (courbe de chaînette approchée), puis qui continuent hors de la carte aux deux bouts
        float[] bornes = new float[HT_Z.Length + 2];
        bornes[0] = HT_Z[0] - 400f;
        for (int i = 0; i < HT_Z.Length; i++) bornes[i + 1] = HT_Z[i];
        bornes[bornes.Length - 1] = HT_Z[HT_Z.Length - 1] + 400f;
        for (int sp = 0; sp < bornes.Length - 1; sp++)
        {
            bool horsCarte = (sp == 0 || sp == bornes.Length - 2);
            foreach (var at in attaches)
            {
                float fleche = horsCarte ? 6f : (at.y > 24f ? 1.6f : 3.2f);
                Vector3 pa = new Vector3(HT_X + at.x, at.y, bornes[sp]);
                Vector3 pb = new Vector3(HT_X + at.x, at.y, bornes[sp + 1]);
                int nSeg = horsCarte ? 8 : 10;
                Vector3 prec = pa;
                for (int k = 1; k <= nSeg; k++)
                {
                    float u = k / (float)nSeg;
                    Vector3 pt = Vector3.Lerp(pa, pb, u);
                    pt.y -= 4f * fleche * u * (1f - u);
                    Barre(racine, "Cable", prec, pt, 0.06f, cableM);
                    prec = pt;
                }
            }
        }
    }

    static void Pylone(Transform p, Material acier, Material isolant, float[] bras, float[] demi)
    {
        const float HAUT = 25f, BASE = 2.3f, TOP = 0.45f, HM = 22f;   // hauteur du treillis (jusqu'à 22 m), demi-largeur au pied et en haut
        System.Func<float, float> dem = y => Mathf.Lerp(BASE, TOP, Mathf.Clamp01(y / HM));
        float[] niveaux = { 0f, 5.5f, 11f, 16.5f, 22f };

        // montants
        for (int i = 0; i < 4; i++)
        {
            float sx = (i % 2 == 0) ? -1f : 1f, sz = (i < 2) ? -1f : 1f;
            Barre(p, "Montant", new Vector3(sx * BASE, 0f, sz * BASE), new Vector3(sx * TOP, HM, sz * TOP), 0.28f, acier);
            // pied : socle de béton avec collision
            var pied = new GameObject("Pied");
            pied.transform.SetParent(p, false);
            pied.transform.localPosition = new Vector3(sx * BASE, 1.5f, sz * BASE);
            var bc = pied.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.5f, 3f, 0.5f);
        }
        // cadres horizontaux et croisillons
        for (int n = 0; n < niveaux.Length; n++)
        {
            float y = niveaux[n], d = dem(y);
            Barre(p, "Cadre", new Vector3(-d, y, -d), new Vector3(d, y, -d), 0.14f, acier);
            Barre(p, "Cadre", new Vector3(d, y, -d), new Vector3(d, y, d), 0.14f, acier);
            Barre(p, "Cadre", new Vector3(d, y, d), new Vector3(-d, y, d), 0.14f, acier);
            Barre(p, "Cadre", new Vector3(-d, y, d), new Vector3(-d, y, -d), 0.14f, acier);
            if (n == niveaux.Length - 1) break;
            float y2 = niveaux[n + 1], d2 = dem(y2);
            // une diagonale par face, en alternant le sens
            bool a = (n % 2 == 0);
            Barre(p, "Croisillon", new Vector3(a ? -d : d, y, -d), new Vector3(a ? d2 : -d2, y2, -d2), 0.1f, acier);
            Barre(p, "Croisillon", new Vector3(a ? d : -d, y, d), new Vector3(a ? -d2 : d2, y2, d2), 0.1f, acier);
            Barre(p, "Croisillon", new Vector3(-d, y, a ? -d : d), new Vector3(-d2, y2, a ? d2 : -d2), 0.1f, acier);
            Barre(p, "Croisillon", new Vector3(d, y, a ? d : -d), new Vector3(d2, y2, a ? -d2 : d2), 0.1f, acier);
        }
        // mât de tête
        Barre(p, "Mat", new Vector3(0f, HM, 0f), new Vector3(0f, HAUT, 0f), 0.3f, acier);
        // bras et isolateurs : d'un seul côté (+x)
        for (int i = 0; i < 3; i++)
        {
            Barre(p, "Bras", new Vector3(0f, bras[i], 0f), new Vector3(demi[i], bras[i], 0f), 0.22f, acier);
            Barre(p, "Bras_hauban", new Vector3(demi[i], bras[i], 0f), new Vector3(0f, bras[i] + 1.6f, 0f), 0.1f, acier);
            var iso = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(iso.GetComponent<Collider>());
            iso.name = "Isolateur";
            iso.transform.SetParent(p, false);
            iso.transform.localPosition = new Vector3(demi[i], bras[i] - 0.85f, 0f);
            iso.transform.localScale = new Vector3(0.28f, 0.85f, 0.28f);
            iso.GetComponent<MeshRenderer>().sharedMaterial = isolant;
            iso.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            iso.isStatic = true;
        }
    }

    // ------------------------------------------------------------------ 4. Galerie de chasse : porte à clé, colle, têtes de cerf
    static void ConstruireGalerie(Transform groupe)
    {
        // La porte de la galerie est fermée à clé (la clé 2, sous la planche, la déverrouille)
        var pg = GameObject.Find("Etage_porte_galerie");
        var porte = pg != null ? pg.GetComponent<Porte>() : null;
        if (porte != null)
        {
            porte.verrouillee = true;
            porte.cleRequise = "Clé de la galerie";
            porte.messageVerrouille = "La galerie est fermée à clé.";
            porte.consommerCle = false;      // on garde la clé pour pouvoir la reposer sous la planche
            EditorUtility.SetDirty(porte);
        }
        else Debug.LogWarning("Énigmes : la porte « Etage_porte_galerie » n'a pas de composant Porte.");

        // Pot de colle sur la table de la galerie (dessus à y = EY + 0,8)
        var creme = Mat("M_enigmes_colle", new Color(0.93f, 0.88f, 0.7f), 0.4f, 0f);
        var orange = Mat("M_enigmes_orange", new Color(0.85f, 0.42f, 0.1f), 0.4f, 0f);
        var colle = new GameObject("Enigme_colle");
        colle.transform.SetParent(groupe, false);
        colle.transform.position = new Vector3(7.6f, EY + 0.8f, 1.75f);
        Cyl(colle.transform, "Pot", new Vector3(0f, 0.045f, 0f), 0.035f, 0.09f, creme);
        Cyl(colle.transform, "Bouchon", new Vector3(0f, 0.1025f, 0f), 0.0375f, 0.025f, orange);
        Cube(colle.transform, "Etiquette", new Vector3(0f, 0.045f, 0.0355f), new Vector3(0.045f, 0.045f, 0.004f), BoisFonce());
        Boite(colle, new Vector3(0f, 0.055f, 0f), new Vector3(0.09f, 0.12f, 0.09f));
        Ramassage(colle, "Colle", new Color(0.93f, 0.88f, 0.6f));
        Emplacement(colle, "Colle", new Vector3(0f, 0.055f, 0f), new Vector3(0.09f, 0.12f, 0.09f));   // pour la reposer sur la table

        // Têtes de cerf : sciables, avec un contenu pour la 2e (journal) et la dernière (tournevis)
        var trophees = Trophees();
        for (int i = 0; i < trophees.Count && i < 4; i++) EquiperTete(trophees[i], i);
    }

    static void EquiperTete(Transform tr, int index)
    {
        // 1. La tête (tout sauf l'écusson) devient un objet à part, « Tete_cerf »
        var w = new GameObject("Tete_cerf").transform;
        w.SetParent(tr, false);
        w.localPosition = Vector3.zero;
        w.localRotation = Quaternion.identity;
        var morceaux = new List<Transform>();
        foreach (Transform c in tr) if (c != w && c.name != "Ecusson") morceaux.Add(c);
        foreach (var c in morceaux) c.SetParent(w, true);
        foreach (var x in w.GetComponentsInChildren<Transform>(true)) x.gameObject.isStatic = false;

        // 2. Pose de la tête sciée : couchée sur le tapis devant le trophée, de côté, un peu de travers
        float cote = (index % 2 == 0) ? 1f : -1f;
        Quaternion rotSol = Quaternion.Euler(0f, 12f * cote, 0f) * tr.rotation * Quaternion.Euler(0f, 0f, 90f);
        Vector3 posSol = new Vector3(tr.position.x, EY + 0.25f, 1.3f);

        var bcTete = Boite(w.gameObject, new Vector3(0f, 0.05f, 0.28f), new Vector3(0.3f, 0.35f, 0.6f));
        bcTete.isTrigger = true;
        var td = tr.gameObject.AddComponent<TeteDeCerf>();
        var zone = tr.gameObject.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.center = new Vector3(0f, 0.2f, 0.28f);
        zone.size = new Vector3(0.5f, 1.0f, 0.6f);
        var sol = w.gameObject.AddComponent<TeteAuSol>();
        sol.tete = td;
        td.tete = w;
        td.posSol = posSol;
        td.eulerSol = rotSol.eulerAngles;

        // 3. Contenu : posé par terre à côté de la tête sciée (on place la tête en pose « sciée » le temps de le fabriquer)
        if (index != TETE_JOURNAL && index != TETE_TOURNEVIS) return;
        Vector3 posMur = w.position;
        Quaternion rotMur = w.rotation;
        w.SetPositionAndRotation(posSol, rotSol);

        Vector3 pc = new Vector3(tr.position.x - 0.4f, EY + 0.02f, 1.15f);
        if (index == TETE_JOURNAL)
        {
            var papierM = Mat("M_enigmes_papier", new Color(0.82f, 0.76f, 0.6f), 0.1f, 0f);
            var bord = Mat("M_enigmes_papier_bord", new Color(0.5f, 0.42f, 0.3f), 0.1f, 0f);
            var p = new GameObject("Enigme_papier");
            p.transform.position = pc;
            p.transform.rotation = Quaternion.Euler(0f, 25f, 0f);
            Cube(p.transform, "Feuille", Vector3.zero, new Vector3(0.2f, 0.003f, 0.14f), papierM);
            Cube(p.transform, "Bord_dechire", new Vector3(0f, 0.0001f, 0.07f), new Vector3(0.2f, 0.0032f, 0.012f), bord);
            Boite(p, new Vector3(0f, 0.01f, 0f), new Vector3(0.22f, 0.04f, 0.16f));
            p.AddComponent<Lisible>().id = "journal_piotrov";
            p.transform.SetParent(w, true);
            td.contenu = p;
        }
        else
        {
            var t = new GameObject("Enigme_tournevis");
            t.transform.position = pc;
            t.transform.rotation = Quaternion.Euler(0f, -35f, 0f);
            Cube(t.transform, "Manche", new Vector3(0f, 0.013f, -0.045f), new Vector3(0.026f, 0.026f, 0.09f), Mat("M_enigmes_orange", new Color(0.85f, 0.42f, 0.1f), 0.4f, 0f));
            Cyl(t.transform, "Tige", new Vector3(0f, 0.013f, 0.05f), 0.004f, 0.1f, Acier(), new Vector3(90f, 0f, 0f));
            Cube(t.transform, "Pointe", new Vector3(0f, 0.013f, 0.1f), new Vector3(0.002f, 0.009f, 0.012f), Acier());
            Boite(t, new Vector3(0f, 0.015f, 0.02f), new Vector3(0.05f, 0.05f, 0.22f));
            Ramassage(t, "Tournevis", new Color(0.85f, 0.42f, 0.1f));
            t.transform.SetParent(w, true);
            td.contenu = t;
            Emplacement(t, "Tournevis", new Vector3(0f, 0.015f, 0.02f), new Vector3(0.05f, 0.05f, 0.22f)).tete = td;   // pour le reposer près de la tête sciée
        }

        w.SetPositionAndRotation(posMur, rotMur);
    }
}
