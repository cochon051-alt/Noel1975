using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Remet deux énigmes de « Noël 1975 » :
///  1. Le miroir de la salle de bain (à l'étage) : c'est la porte d'une petite armoire, vissée au mur par 4 vis. Avec le tournevis on retire
///     les vis (E sur chaque vis), puis E ouvre le miroir. Dedans : la « Clé de la salle des outils » (la salle sous le grenier).
///  2. La clé de la porte d'entrée, posée sur le banc du hall (sous la fenêtre, à gauche en entrant). Elle ouvre la porte d'entrée (qui se
///     verrouille derrière Vadim) et se casse dans la serrure.
/// La porte de la salle des outils est fermée à clé (la clé du miroir l'ouvre). Pour la laisser ouverte : VERROUILLER_SALLE_OUTILS = false.
/// Menu : Maison > 6b. Miroir de la salle de bain et clé d'entrée. À lancer dans la scène « Maison ». Sans danger si on le relance
/// (le miroir d'origine est remis en place avant de tout refaire). Après une régénération de la maison, il faut le relancer.
/// </summary>
public static class MiroirEtCleEntree
{
    const string DIR = "Assets/Maison";
    const string DIR_MAT = DIR + "/Materials";
    const float H = 2.8f;
    const float EY = H + 0.15f;                       // niveau du sol de l'étage (identique à MaisonRezDeChaussee.cs)
    const bool VERROUILLER_SALLE_OUTILS = true;

    const string CLE_OUTILS = "Clé de la salle des outils";
    const string CLE_ENTREE = "Clé de la porte d'entrée";
    static readonly Color COULEUR_LAITON = new Color(0.62f, 0.48f, 0.2f);

    // Le miroir d'origine de la salle de bain : boîte x 11,50 -> 11,54 ; y EY + 1,2 -> 1,9 ; z 7,15 -> 7,55 (le mur est à x = 11,55)
    static readonly Vector3 CENTRE_MIROIR_ORIGINE = new Vector3(11.52f, EY + 1.55f, 7.35f);

    [MenuItem("Maison/6b. Miroir de la salle de bain et clé d'entrée", false, 81)]
    public static void Installer()
    {
        if (!Verifier()) return;
        RemettreMiroirOrigine();

        var miroirGo = GameObject.Find("Miroir");
        var mir = miroirGo.transform;
        Transform parentOrigine = mir.parent;
        Vector3 positionOrigine = mir.position;

        var groupe = new GameObject("Cles_miroir_armoire").transform;

        ConstruireArmoire(groupe, mir, parentOrigine, positionOrigine);
        ConstruireCleEntree(groupe);
        RegleurPortes();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Miroir et clé d'entrée remis : miroir-armoire vissé dans la salle de bain (4 vis, clé de la salle des outils derrière), " +
                  "clé de la porte d'entrée sur le banc du hall" + (VERROUILLER_SALLE_OUTILS ? ", salle des outils fermée à clé" : "") +
                  ". Enregistre la scène (Ctrl+S), puis Play.");
    }

    // ------------------------------------------------------------------ vérifications et nettoyage
    static bool Verifier()
    {
        foreach (var n in new[] { "Miroir", "Banc", "Porte_entree", "Etage_porte_outils" })
        {
            if (GameObject.Find(n) == null)
            {
                Debug.LogError("Miroir/clé : « " + n + " » introuvable. Ouvre la scène « Maison » (générée par « Maison > Générer le rez-de-chaussée ») avant de lancer ce menu.");
                return false;
            }
        }
        // si le miroir a déjà été converti, on le replace d'abord (voir RemettreMiroirOrigine) ; sinon on vérifie qu'il est bien celui de la salle de bain
        bool dejaConverti = false;
        foreach (var ma in Object.FindObjectsByType<MiroirArmoire>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (ma != null && ma.glace != null) dejaConverti = true;
        if (!dejaConverti)
        {
            var m = GameObject.Find("Miroir").transform;
            if (Vector3.Distance(m.position, CENTRE_MIROIR_ORIGINE) > 0.4f)
            {
                Debug.LogError("Miroir/clé : l'objet « Miroir » n'est pas à l'endroit attendu (salle de bain, étage). La maison a-t-elle été modifiée ?");
                return false;
            }
        }
        return true;
    }

    // Replace le miroir d'origine à son endroit, puis supprime l'armoire et la clé de la fois précédente
    static void RemettreMiroirOrigine()
    {
        foreach (var ma in Object.FindObjectsByType<MiroirArmoire>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (ma == null) continue;
            if (ma.glace != null)
            {
                ma.glace.SetParent(ma.parentOrigine, true);
                ma.glace.position = ma.positionOrigine;
                ma.glace.rotation = Quaternion.identity;
                var col = ma.glace.GetComponent<BoxCollider>();
                if (col != null) Object.DestroyImmediate(col);
            }
        }
        foreach (var nom in new[] { "Cles_miroir_armoire", "Enigme_miroir_armoire" })
        {
            GameObject g;
            while ((g = GameObject.Find(nom)) != null) Object.DestroyImmediate(g);
        }
        // reste éventuel d'une ancienne version (pivot resté seul)
        foreach (var ma in Object.FindObjectsByType<MiroirArmoire>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (ma != null) Object.DestroyImmediate(ma.gameObject);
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

    static GameObject Cube(Transform parent, string nom, Vector3 pos, Vector3 taille, Material m, bool worldPos = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nom;
        go.transform.SetParent(parent, false);
        if (worldPos) go.transform.position = pos; else go.transform.localPosition = pos;
        go.transform.localScale = taille;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    // Cylindre dont l'axe est l'axe X du monde (têtes de vis, bouton) si axeX, sinon l'axe Y
    static GameObject Cyl(Transform parent, string nom, Vector3 pos, float rayon, float hauteur, Material m, bool axeX, bool worldPos = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nom;
        go.transform.SetParent(parent, false);
        if (worldPos) go.transform.position = pos; else go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, 0f, axeX ? 90f : 0f);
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

    // Clé posée à plat (plan XZ) : anneau en (0,0,0), tige vers +Z
    static Transform Cle(Transform parent, string nom, Vector3 worldPos, float yaw, float longueur, bool anneau)
    {
        var laiton = Mat("M_enigmes_laiton", COULEUR_LAITON, 0.55f, 0.8f);
        var sombre = Mat("M_enigmes_creux", new Color(0.03f, 0.025f, 0.02f), 0.2f, 0f);
        var c = new GameObject(nom).transform;
        c.SetParent(parent, false);
        c.position = worldPos;
        c.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (anneau)
        {
            Cyl(c, "Anneau", Vector3.zero, 0.016f, 0.005f, laiton, false);
            Cyl(c, "Anneau_trou", Vector3.zero, 0.008f, 0.0058f, sombre, false);
        }
        Cube(c, "Tige", new Vector3(0f, 0f, 0.016f + longueur / 2f), new Vector3(0.006f, 0.005f, longueur), laiton);
        Cube(c, "Panneton", new Vector3(0.008f, 0f, 0.016f + longueur - 0.008f), new Vector3(0.014f, 0.005f, 0.014f), laiton);
        Cube(c, "Dent", new Vector3(0.007f, 0f, 0.016f + longueur - 0.026f), new Vector3(0.01f, 0.005f, 0.008f), laiton);
        // zone de visée (plus large que la clé)
        Boite(c.gameObject, new Vector3(0f, 0.004f, 0.05f), new Vector3(0.05f, 0.03f, 0.12f));
        return c;
    }

    static void Ramassage(GameObject go, string nom)
    {
        var r = go.AddComponent<Ramassable>();
        r.nom = nom;
        r.couleur = COULEUR_LAITON;
    }

    // Endroit de base de la clé : on peut la reposer avec E (même principe que les autres énigmes)
    static void Emplacement(GameObject objet, string nom)
    {
        var go = new GameObject("Cles_emplacement_" + nom.Replace(' ', '_'));
        go.transform.SetParent(objet.transform.parent, false);
        go.transform.position = objet.transform.position;
        go.transform.rotation = objet.transform.rotation;
        Boite(go, new Vector3(0f, 0.004f, 0.05f), new Vector3(0.05f, 0.03f, 0.12f));
        var e = go.AddComponent<EmplacementObjet>();
        e.nomObjet = nom;
        e.objet = objet;
    }

    // ------------------------------------------------------------------ 1. Miroir-armoire de la salle de bain
    static void ConstruireArmoire(Transform groupe, Transform mir, Transform parentOrigine, Vector3 positionOrigine)
    {
        var creme = Mat("M_armoire_sdb", new Color(0.78f, 0.74f, 0.64f), 0.35f, 0f);
        var fond = Mat("M_armoire_sdb_fond", new Color(0.24f, 0.2f, 0.15f), 0.2f, 0f);
        var sombre = Mat("M_enigmes_creux", new Color(0.03f, 0.025f, 0.02f), 0.2f, 0f);
        var acier = Mat("M_enigmes_acier", new Color(0.55f, 0.55f, 0.58f), 0.5f, 0.85f);
        var laiton = Mat("M_enigmes_laiton", COULEUR_LAITON, 0.55f, 0.8f);

        // Carcasse de l'armoire contre le mur (x 11,44 -> 11,55 ; ouverture de 0,40 x 0,70 derrière le miroir)
        float x = 11.495f, z = 7.35f;
        Boite(Cube(groupe, "Armoire_dessus", new Vector3(x, EY + 1.925f, z), new Vector3(0.11f, 0.05f, 0.50f), creme, true), Vector3.zero, Vector3.one);
        Boite(Cube(groupe, "Armoire_dessous", new Vector3(x, EY + 1.175f, z), new Vector3(0.11f, 0.05f, 0.50f), creme, true), Vector3.zero, Vector3.one);
        Boite(Cube(groupe, "Armoire_cote_sud", new Vector3(x, EY + 1.55f, 7.125f), new Vector3(0.11f, 0.70f, 0.05f), creme, true), Vector3.zero, Vector3.one);
        Boite(Cube(groupe, "Armoire_cote_nord", new Vector3(x, EY + 1.55f, 7.575f), new Vector3(0.11f, 0.70f, 0.05f), creme, true), Vector3.zero, Vector3.one);
        Cube(groupe, "Armoire_fond", new Vector3(11.543f, EY + 1.55f, z), new Vector3(0.01f, 0.70f, 0.40f), fond, true);

        // Charnière (côté sud) : le miroir s'y range et pivote vers la pièce
        var pivot = new GameObject("Miroir_charniere").transform;
        pivot.SetParent(groupe, false);
        pivot.position = new Vector3(11.42f, EY + 1.55f, 7.15f);
        pivot.rotation = Quaternion.identity;

        mir.SetParent(pivot, true);
        mir.position = new Vector3(11.42f, EY + 1.55f, 7.35f);
        mir.rotation = Quaternion.identity;
        var mf = mir.GetComponent<MeshFilter>();
        Vector3 tailleMiroir = (mf != null && mf.sharedMesh != null) ? mf.sharedMesh.bounds.size : new Vector3(0.04f, 0.7f, 0.4f);
        mir.gameObject.isStatic = false;      // la glace bouge : pas de fusion statique des maillages
        if (mir.GetComponent<Collider>() == null) Boite(mir.gameObject, Vector3.zero, tailleMiroir).isTrigger = true;   // visée avec E, sans gêner le joueur quand le miroir est ouvert
        var reflet = mir.GetComponent<MiroirReflet>();
        if (reflet != null) { reflet.mobile = true; EditorUtility.SetDirty(reflet); }     // la glace bouge : plan de reflet recalculé

        // Petit bouton de porte, côté libre du miroir
        var bouton = Cyl(pivot, "Miroir_bouton", Vector3.zero, 0.012f, 0.02f, acier, true);
        bouton.transform.position = new Vector3(11.385f, EY + 1.55f, 7.51f);

        var ma = pivot.gameObject.AddComponent<MiroirArmoire>();
        ma.porte = pivot;
        ma.angle = -105f;
        ma.ouverte = false;
        ma.glace = mir;
        ma.parentOrigine = parentOrigine;
        ma.positionOrigine = positionOrigine;

        // 4 vis aux coins du miroir (E avec le tournevis)
        var vis = new VisMiroir[4];
        int k = 0;
        foreach (float dy in new[] { 1.235f, 1.865f })
            foreach (float dz in new[] { 7.185f, 7.515f })
            {
                k++;
                var vGo = new GameObject("Miroir_vis_" + k);
                vGo.transform.SetParent(pivot, false);
                vGo.transform.position = new Vector3(11.392f, EY + dy, dz);
                vGo.transform.rotation = Quaternion.identity;
                Boite(vGo, Vector3.zero, new Vector3(0.03f, 0.035f, 0.035f)).isTrigger = true;

                var tete = new GameObject("Tete");
                tete.transform.SetParent(vGo.transform, false);
                Cyl(tete.transform, "Tete_vis", Vector3.zero, 0.011f, 0.01f, acier, true);
                Cube(tete.transform, "Fente", new Vector3(-0.0052f, 0f, 0f), new Vector3(0.0015f, 0.003f, 0.018f), sombre);

                // le trou reste visible quand la vis est retirée
                var trou = Cyl(pivot, "Miroir_trou_vis_" + k, new Vector3(11.3995f, EY + dy, dz), 0.007f, 0.002f, sombre, true, true);
                trou.transform.rotation = Quaternion.Euler(0f, 0f, 90f);

                var v = vGo.AddComponent<VisMiroir>();
                v.miroir = ma;
                v.visuel = tete;
                v.enPlace = true;
                vis[k - 1] = v;
            }
        ma.vis = vis;

        // La clé de la salle des outils, posée au fond de l'armoire
        var cle = Cle(groupe, "Cle_salle_des_outils", new Vector3(11.5f, EY + 1.2f + 0.004f, 7.27f), 0f, 0.07f, true);
        Ramassage(cle.gameObject, CLE_OUTILS);
        Emplacement(cle.gameObject, CLE_OUTILS);

        EditorUtility.SetDirty(ma);
    }

    // ------------------------------------------------------------------ 2. Clé de la porte d'entrée sur le banc du hall
    static void ConstruireCleEntree(Transform groupe)
    {
        var banc = GameObject.Find("Banc");
        float dessus = 0.45f;
        var rend = banc.GetComponent<Renderer>();
        if (rend != null) dessus = rend.bounds.max.y;
        Vector3 centre = rend != null ? rend.bounds.center : new Vector3(13.0f, 0f, 0.345f);

        var cle = Cle(groupe, "Cle_porte_entree", new Vector3(centre.x + 0.05f, dessus + 0.004f, centre.z - 0.05f), 25f, 0.08f, true);
        Ramassage(cle.gameObject, CLE_ENTREE);
        Emplacement(cle.gameObject, CLE_ENTREE);
    }

    // ------------------------------------------------------------------ portes : porte d'entrée et salle des outils
    static void RegleurPortes()
    {
        var pe = GameObject.Find("Porte_entree").GetComponent<Porte>();
        if (pe != null)
        {
            pe.cleRequise = CLE_ENTREE;
            pe.messageDeverrouille = "Tu déverrouilles la porte d'entrée.";
            pe.consommerCle = true;
            EditorUtility.SetDirty(pe);
        }
        else Debug.LogWarning("Miroir/clé : « Porte_entree » n'a pas de composant Porte.");

        var po = GameObject.Find("Etage_porte_outils").GetComponent<Porte>();
        if (po != null)
        {
            po.cleRequise = CLE_OUTILS;
            po.messageVerrouille = "La salle des outils est fermée à clé.";
            po.consommerCle = true;
            if (VERROUILLER_SALLE_OUTILS) po.verrouillee = true;
            EditorUtility.SetDirty(po);
        }
        else Debug.LogWarning("Miroir/clé : « Etage_porte_outils » n'a pas de composant Porte.");
    }
}
