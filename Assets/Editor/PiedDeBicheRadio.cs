using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Pour la suite de l'histoire (courant, borne électrique) :
///  1. Buanderie (la salle de la machine à laver) : du linge qui sèche sur l'étendoir, et un pied de biche accroché à la barre au milieu des habits.
///     Le pied de biche ouvre la borne électrique (il arrache les vis du boîtier derrière la maison) ; le tournevis ne sert plus qu'au miroir.
///  2. Pièce de chasse (la salle des trophées) : une radio ancienne sur le bureau du chasseur.
///  3. À côté de la borne électrique (derrière la maison) : une petite étagère. Quand les 2 fusibles sont en place, on y pose la radio :
///     elle capte la centrale électrique et le courant revient.
/// Menu : Maison > 6e. Pied de biche et radio. À lancer dans la scène « Maison », APRÈS « Maison > 6. Énigmes » (la borne doit exister).
/// Sans danger si on le relance. Après une régénération de la maison, il faut le relancer.
/// </summary>
public static class PiedDeBicheRadio
{
    const string DIR = "Assets/Maison";
    const string DIR_MAT = DIR + "/Materials";
    const float H = 2.8f;
    const float EY = H + 0.15f;                 // niveau du sol de l'étage

    // Étendoir de la buanderie : barre à x 7,37 -> 7,43, y EY + 0,8 -> 0,83, z 6,2 -> 7,4 (contre la cloison à x = 7,3)
    const float BARRE_X = 7.40f, BARRE_Y = EY + 0.815f;
    // Bureau du chasseur : x 5,6 -> 7,1 ; z 8,3 -> 8,9 ; dessus à EY + 0,75
    static readonly Vector3 POS_RADIO = new Vector3(6.8f, EY + 0.75f, 8.58f);

    [MenuItem("Maison/6e. Pied de biche et radio", false, 84)]
    public static void Installer()
    {
        // Il faut une maison dans la scène ouverte ; l'étendoir et le bureau servent de repères (tout est posé aux coordonnées prévues)
        if (GameObject.Find("Maison_RDC") == null && GameObject.Find("Etage") == null)
        {
            Debug.LogError("Pied de biche / radio : aucune maison dans la scène ouverte (« " + EditorSceneManager.GetActiveScene().name + " »). " +
                           "Ouvre la scène « Maison » (Project > Assets > Scenes > Maison), puis relance ce menu.");
            return;
        }
        foreach (var n in new[] { "Etendoir_barre", "Bureau_chasseur" })
            if (GameObject.Find(n) == null)
                Debug.LogWarning("Pied de biche / radio : « " + n + " » introuvable dans la scène « " + EditorSceneManager.GetActiveScene().name + " » : le linge, le pied de biche " +
                                 "ou la radio sont posés à l'endroit prévu (buanderie : x 7,4 ; z 6,2 à 7,4 / bureau du chasseur : x 5,6 à 7,1 ; z 8,3 à 8,9). Vérifie dans la vue Scène.");
        GameObject ancien;
        while ((ancien = GameObject.Find("Pied_de_biche_radio")) != null) Object.DestroyImmediate(ancien);

        var groupe = new GameObject("Pied_de_biche_radio").transform;
        ConstruireLinge(groupe);
        ConstruireRadioBureau(groupe);
        bool etagere = ConstruireEtagere(groupe);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Linge et pied de biche dans la buanderie, radio sur le bureau de la pièce de chasse" +
                  (etagere ? ", étagère de la radio à côté de la borne électrique" : "") + ". Enregistre la scène (Ctrl+S), puis Play.");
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

    static GameObject Cube(Transform parent, string nom, Vector3 localPos, Vector3 taille, Material m, Vector3 euler = default(Vector3))
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nom;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = taille;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    // Cylindre : l'axe est Y local, puis tourné de « euler »
    static GameObject Cyl(Transform parent, string nom, Vector3 localPos, float rayon, float longueur, Material m, Vector3 euler)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nom;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = new Vector3(rayon * 2f, longueur / 2f, rayon * 2f);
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

    // ------------------------------------------------------------------ 1. Buanderie : linge qui sèche + pied de biche
    static void ConstruireLinge(Transform groupe)
    {
        // Habits jetés sur la barre de l'étendoir : un côté de chaque côté de la barre (un peu plus long devant)
        Habit(groupe, "Chemise", 6.48f, 0.30f, 0.52f, new Color(0.55f, 0.68f, 0.82f));
        Habit(groupe, "Pantalon", 6.80f, 0.24f, 0.60f, new Color(0.35f, 0.28f, 0.2f));
        Habit(groupe, "Serviette", 7.22f, 0.26f, 0.46f, new Color(0.72f, 0.2f, 0.18f));
        // (entre le pantalon et la serviette, à z = 6,98 : place du pied de biche)
        ChaussettesEtDrap(groupe);

        ConstruirePiedDeBiche(groupe);
    }

    // Un vêtement drapé sur la barre (deux pans qui pendent de chaque côté, reliés au-dessus)
    static void Habit(Transform groupe, string nom, float z, float largeur, float hauteur, Color c)
    {
        var m = Mat("M_linge_" + nom.ToLower(), c, 0.05f, 0f);
        float x = BARRE_X;
        Cube(groupe, "Linge_" + nom + "_dessus", new Vector3(x, BARRE_Y + 0.012f, z), new Vector3(0.09f, 0.02f, largeur), m);
        Cube(groupe, "Linge_" + nom + "_avant", new Vector3(x + 0.04f, BARRE_Y - hauteur / 2f, z), new Vector3(0.018f, hauteur, largeur * 0.95f), m);
        Cube(groupe, "Linge_" + nom + "_arriere", new Vector3(x - 0.04f, BARRE_Y - hauteur * 0.4f, z), new Vector3(0.018f, hauteur * 0.8f, largeur * 0.95f), m);
    }

    static void ChaussettesEtDrap(Transform groupe)
    {
        // Deux chaussettes pincées sur la barre, près du bout, et un drap plié sur le haut de la machine
        var gris = Mat("M_linge_chaussettes", new Color(0.55f, 0.55f, 0.5f), 0.05f, 0f);
        for (int k = 0; k < 2; k++)
        {
            float z = 6.21f + k * 0.055f;
            Cube(groupe, "Linge_chaussette_" + (k + 1), new Vector3(BARRE_X + 0.015f, BARRE_Y - 0.09f, z), new Vector3(0.02f, 0.18f, 0.055f), gris);
        }
        var drap = Mat("M_linge_drap", new Color(0.85f, 0.83f, 0.76f), 0.05f, 0f);
        Cube(groupe, "Linge_drap_plie", new Vector3(7.75f, EY + 0.93f, 8.6f), new Vector3(0.5f, 0.06f, 0.4f), drap);
    }

    // Le pied de biche : barre en acier sombre, bec courbé qui s'accroche sur la barre de l'étendoir, pointe plate en bas
    static void ConstruirePiedDeBiche(Transform groupe)
    {
        var fer = Mat("M_pdb_acier", new Color(0.14f, 0.14f, 0.16f), 0.45f, 0.8f);
        var nu = Mat("M_pdb_nu", new Color(0.55f, 0.56f, 0.6f), 0.5f, 0.85f);
        var root = new GameObject("Pied_de_biche").transform;
        root.SetParent(groupe, false);
        root.position = new Vector3(BARRE_X + 0.058f, BARRE_Y, 6.98f);       // le bec passe par-dessus la barre, le corps pend devant
        root.rotation = Quaternion.Euler(0f, 0f, 0f);

        // Le corps pend le long de l'axe -Y ; le bec fait le tour de la barre (de +x vers -x au-dessus)
        Cyl(root, "Barre", new Vector3(0f, -0.30f, 0f), 0.011f, 0.60f, fer, Vector3.zero);
        Cube(root, "Bec_montant", new Vector3(0f, 0.012f, 0f), new Vector3(0.022f, 0.05f, 0.026f), fer);
        Cube(root, "Bec_dessus", new Vector3(-0.054f, 0.032f, 0f), new Vector3(0.132f, 0.022f, 0.026f), fer);
        Cube(root, "Bec_crochet", new Vector3(-0.109f, 0.0f, 0f), new Vector3(0.022f, 0.06f, 0.026f), fer);
        Cube(root, "Pointe_plate", new Vector3(0.0f, -0.615f, 0f), new Vector3(0.03f, 0.04f, 0.012f), nu, new Vector3(0f, 0f, 12f));
        Cube(root, "Bec_pointe", new Vector3(-0.109f, -0.032f, 0f), new Vector3(0.016f, 0.012f, 0.014f), nu);

        Boite(root.gameObject, new Vector3(-0.02f, -0.28f, 0f), new Vector3(0.12f, 0.66f, 0.08f)).isTrigger = true;
        var r = root.gameObject.AddComponent<Ramassable>();
        r.nom = "Pied de biche";
        r.couleur = new Color(0.3f, 0.31f, 0.35f);
    }

    // ------------------------------------------------------------------ 2. La radio : un poste ancien en noyer, avec antenne télescopique
    // Modèle : l'avant est le côté +Z local. Utilisé sur le bureau (ramassable) et sur l'étagère de la borne (cachée jusqu'à la pose).
    static void ModeleRadio(Transform root)
    {
        var noyer = Mat("M_radio_noyer", new Color(0.25f, 0.16f, 0.1f), 0.35f, 0f);
        var toile = Mat("M_radio_haut_parleur", new Color(0.55f, 0.47f, 0.34f), 0.1f, 0f);
        var creme = Mat("M_radio_cadran", new Color(0.82f, 0.74f, 0.55f), 0.3f, 0f);
        var sombre = Mat("M_radio_sombre", new Color(0.04f, 0.035f, 0.03f), 0.2f, 0f);
        var laiton = Mat("M_radio_laiton", new Color(0.65f, 0.5f, 0.2f), 0.55f, 0.8f);
        var acier = Mat("M_radio_acier", new Color(0.65f, 0.66f, 0.7f), 0.5f, 0.85f);
        var rouge = Mat("M_radio_aiguille", new Color(0.7f, 0.1f, 0.08f), 0.3f, 0f);

        Cube(root, "Radio_caisse", new Vector3(0f, 0.09f, 0f), new Vector3(0.30f, 0.18f, 0.12f), noyer);
        Cube(root, "Radio_pied_g", new Vector3(-0.12f, 0.005f, 0f), new Vector3(0.04f, 0.01f, 0.1f), sombre);
        Cube(root, "Radio_pied_d", new Vector3(0.12f, 0.005f, 0f), new Vector3(0.04f, 0.01f, 0.1f), sombre);
        Cube(root, "Radio_haut_parleur", new Vector3(-0.07f, 0.09f, 0.0605f), new Vector3(0.12f, 0.13f, 0.003f), toile);
        for (int i = 0; i < 5; i++)
            Cube(root, "Radio_grille", new Vector3(-0.07f, 0.04f + i * 0.026f, 0.0625f), new Vector3(0.11f, 0.004f, 0.002f), sombre);
        Cube(root, "Radio_cadran", new Vector3(0.075f, 0.125f, 0.0605f), new Vector3(0.1f, 0.05f, 0.003f), creme);
        Cube(root, "Radio_aiguille", new Vector3(0.062f, 0.125f, 0.0625f), new Vector3(0.003f, 0.042f, 0.002f), rouge);
        Cyl(root, "Radio_bouton_1", new Vector3(0.055f, 0.055f, 0.066f), 0.014f, 0.012f, laiton, new Vector3(90f, 0f, 0f));
        Cyl(root, "Radio_bouton_2", new Vector3(0.105f, 0.055f, 0.066f), 0.014f, 0.012f, laiton, new Vector3(90f, 0f, 0f));
        // antenne télescopique, penchée vers l'arrière, avec une petite boule au bout
        Cyl(root, "Radio_antenne", new Vector3(0.12f, 0.32f, -0.07f), 0.003f, 0.30f, acier, new Vector3(-18f, 0f, 0f));
        Cyl(root, "Radio_antenne_pied", new Vector3(0.12f, 0.19f, -0.04f), 0.006f, 0.02f, acier, new Vector3(-18f, 0f, 0f));
        var bout = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(bout.GetComponent<Collider>());
        bout.name = "Radio_antenne_bout";
        bout.transform.SetParent(root, false);
        bout.transform.localPosition = new Vector3(0.12f, 0.47f, -0.116f);
        bout.transform.localScale = Vector3.one * 0.012f;
        bout.GetComponent<MeshRenderer>().sharedMaterial = acier;
    }

    static void ConstruireRadioBureau(Transform groupe)
    {
        var root = new GameObject("Radio_chasseur").transform;
        root.SetParent(groupe, false);
        root.position = POS_RADIO;
        root.rotation = Quaternion.Euler(0f, 180f - 8f, 0f);        // l'avant (+Z local) regarde vers la pièce (-z), un peu de travers
        ModeleRadio(root);
        Boite(root.gameObject, new Vector3(0f, 0.11f, -0.02f), new Vector3(0.33f, 0.24f, 0.2f)).isTrigger = true;
        var r = root.gameObject.AddComponent<Ramassable>();
        r.nom = "Radio";
        r.couleur = new Color(0.38f, 0.24f, 0.14f);
    }

    // ------------------------------------------------------------------ 3. L'étagère à côté de la borne électrique
    static bool ConstruireEtagere(Transform groupe)
    {
        var borne = GameObject.Find("Enigme_boitier_electrique");
        if (borne == null)
        {
            Debug.LogWarning("Pied de biche / radio : la borne électrique (« Enigme_boitier_electrique ») est introuvable. Lance d'abord « Maison > 6. Énigmes », puis relance ce menu : " +
                             "sans elle, l'étagère de la radio n'est pas posée.");
            return false;
        }
        var bois = Mat("M_radio_etagere", new Color(0.3f, 0.21f, 0.13f), 0.15f, 0f);
        var fer = Mat("M_pdb_acier", new Color(0.14f, 0.14f, 0.16f), 0.45f, 0.8f);

        // Repère de la borne : +X local = le long du mur (vers +z), +Y = haut, +Z = vers l'extérieur (le mur est en z local = 0)
        var repere = new GameObject("Etagere_radio").transform;
        repere.SetParent(groupe, false);
        repere.position = borne.transform.position;
        repere.rotation = borne.transform.rotation;

        // Planche scellée au mur, à droite du boîtier (la radio se pose à hauteur du boîtier)
        var planche = Cube(repere, "Etagere_planche", new Vector3(0.52f, 0.14f, 0.11f), new Vector3(0.32f, 0.025f, 0.22f), bois);
        Boite(planche, Vector3.zero, Vector3.one);
        Cube(repere, "Etagere_equerre_1", new Vector3(0.42f, 0.085f, 0.03f), new Vector3(0.02f, 0.10f, 0.04f), fer);
        Cube(repere, "Etagere_equerre_2", new Vector3(0.62f, 0.085f, 0.03f), new Vector3(0.02f, 0.10f, 0.04f), fer);
        Cube(repere, "Etagere_entretoise_1", new Vector3(0.42f, 0.085f, 0.085f), new Vector3(0.02f, 0.02f, 0.11f), fer, new Vector3(-35f, 0f, 0f));
        Cube(repere, "Etagere_entretoise_2", new Vector3(0.62f, 0.085f, 0.085f), new Vector3(0.02f, 0.02f, 0.11f), fer, new Vector3(-35f, 0f, 0f));

        // La radio posée (cachée tant qu'on ne l'a pas posée), de face vers l'extérieur (+Z local)
        var radio = new GameObject("Radio_posee").transform;
        radio.SetParent(repere, false);
        radio.localPosition = new Vector3(0.52f, 0.1525f, 0.11f);
        radio.localRotation = Quaternion.identity;
        ModeleRadio(radio);

        // Zone de visée (E : poser la radio)
        var zone = new GameObject("Etagere_radio_zone");
        zone.transform.SetParent(repere, false);
        zone.transform.localPosition = new Vector3(0.52f, 0.28f, 0.11f);
        Boite(zone, Vector3.zero, new Vector3(0.36f, 0.3f, 0.26f)).isTrigger = true;
        var e = zone.AddComponent<EmplacementRadio>();
        e.radioVisuel = radio.gameObject;
        e.posee = false;
        EditorUtility.SetDirty(e);
        return true;
    }
}
