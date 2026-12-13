using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Génère le rez-de-chaussée d'une maison à l'ambiance sombre (lambris bruns, papier peint beige-vert,
/// parquet, carrelage crème), d'après le plan fourni. Menu : Maison > Générer le rez-de-chaussée.
/// Axes : X = largeur (ouest -> est), Z = profondeur (sud -> nord, le haut du plan est au nord), Y = hauteur.
/// Toutes les dimensions sont en mètres et modifiables ci-dessous (le plan n'est pas à l'échelle).
/// </summary>
public static partial class MaisonRezDeChaussee
{
    // ------------------------------------------------------------------ Dimensions
    const float W = 14.6f;     // largeur totale
    const float D = 9.0f;      // profondeur totale
    const float H = 2.8f;      // hauteur sous plafond
    const float T = 0.2f;      // épaisseur des murs
    const float LAMBRIS = 1.0f;
    const float XK = 3.5f;     // limite cuisine / arrière-cuisine | salle à manger / salon
    const float ZB = 3.2f;     // limite cuisine / arrière-cuisine ; salon / salle à manger
    const float XH = 11.4f;    // limite hall + cage d'escalier | reste de la maison
    const float ZS = 5.8f;     // limite hall | cage d'escalier
    const float XS = 10.1f;    // mur ouest de la cage d'escalier (agrandie vers l'ouest)
    const float EY = H + 0.15f; // niveau du sol de l'étage (dalle + parquet)
    const float AY = EY + H + 0.15f; // sol du grenier
    const float PORTE_L = 0.95f;
    const float PORTE_H = 2.1f;
    const float CAVE_PROF = 3.0f;

    // Jardin clôturé et limite d'exploration de la forêt
    const float GX0 = -6f, GX1 = 26f, GZ0 = -7f, GZ1 = 16f;      // clôture du jardin
    const float LX0 = -50f, LX1 = 62f, LZ0 = -48f, LZ1 = 56f;    // murs invisibles de la forêt autour de la maison (le couloir de la route jusqu'au tunnel est dans MaisonMontagnes.cs)
    const float ALLEE_Z = 4.0f;                                   // axe de l'allée devant la porte d'entrée

    const string DIR = "Assets/Maison";
    // Ombres des lampes : très coûteuses (6 cartes d'ombre par lampe). Mettre à true sur un PC puissant, après avoir agrandi l'atlas d'ombres du rendu URP.
    const bool OMBRES_PONCTUELLES = false;
    // Lumières de la cave : ÉTEINTES. Il faut la lampe de poche (posée sur une malle du grenier) pour y descendre.
    // Mettre true pour les rallumer (ampoule qui tremble, chaudière, escalier).
    const bool CAVE_LUMIERES_ALLUMEES = false;
    // Allée de gravier devant la maison, barrière dans la forêt et voiture de papa qui repart à l'arrivée.
    // Activés : la voiture de papa arrive sur l'allée, puis repart. Mettre false pour les enlever.
    const bool ALLEE_ET_VOITURE = true;
    // Route : 6 m de large (z 1 -> 7), du portail du jardin jusqu'à la barrière dans la forêt, avec une aire de retournement devant le portail
    // pour que la voiture de papa puisse faire demi-tour après avoir déposé Vadim.
    const float ROUTE_Z0 = 1.0f, ROUTE_Z1 = 7.0f;
    const float AIRE_X0 = 26.6f, AIRE_X1 = 41.0f, AIRE_Z0 = -1.5f, AIRE_Z1 = 9.0f;
    // POUR L'INSTANT toutes les portes sont déverrouillées (y compris la porte interdite de la cave) pour pouvoir tout visiter.
    // Remettre false quand les énigmes (clé, code) seront programmées.
    const bool PORTES_DEVERROUILLEES = true;

    // ------------------------------------------------------------------ Matériaux
    static Material matLambris, matPapier, matSol, matCarrelage, matPlafond, matMoulure, matPorte,
                    matPanneau, matMarche, matLaiton, matPierre, matVitre, matLampe;
    static Material matBrique, matCorne, matFourrure, matTissuRouge, matNoir, matMetalNoir, matInox, matCreme,
                    matCuisiniere, matSapin, matBoule, matCadeauR, matCadeauV, matCadeauB, matLumR, matLumJ, matLumB,
                    matBraise, matCadran, matPostit, matVeste, matManteau, matSac;
    static Material matRoute;
    static Material matHerbe, matGravier, matEcorce, matPinForet, matBuisson, matSang, matChalet, matBardeau, matNeige, matNeigeBlanche, matLune;
    static Material[] livres;
    static Mesh foliageMesh;

    // ------------------------------------------------------------------ Groupes
    static float FY;           // décalage vertical des meubles (0 au rez-de-chaussée, EY à l'étage)
    static float YB;           // décalage vertical appliqué aux murs (0 au rez-de-chaussée, EY à l'étage)
    static Transform root, wallsG, decorG, floorsG, stairsG, doorsG, lightsG, windowsG, cellarG, furnG, outG;

    struct Op
    {
        public float s0, s1, y0, y1;
        public bool fenetre;
        public static Op F(float s0, float s1) { return new Op { s0 = s0, s1 = s1, y0 = 0.9f, y1 = 2.0f, fenetre = true }; }
        public static Op P(float s0, float s1) { return new Op { s0 = s0, s1 = s1, y0 = 0f, y1 = PORTE_H, fenetre = false }; }
    }

    // ================================================================== POINT D'ENTRÉE
    [MenuItem("Maison/Générer le rez-de-chaussée")]
    public static void Build()
    {
        var old = GameObject.Find("Maison_RDC");
        if (old != null) Object.DestroyImmediate(old);

        // Si le monde de Moscou (« Moscou_1975 ») s'est retrouvé dans cette scène, on le retire : son sol, sa rue, sa voiture,
        // son immeuble et ses murs invisibles (message « Papa m'attend dans la voiture. ») se mélangent à la maison.
        // Le monde de Moscou a sa propre scène : Moscou1975.
        GameObject moscou;
        while ((moscou = GameObject.Find("Moscou_1975")) != null) Object.DestroyImmediate(moscou);

        EnsureFolder(DIR);
        EnsureFolder(DIR + "/Textures");
        EnsureFolder(DIR + "/Materials");
        CreateMaterials();

        root = new GameObject("Maison_RDC").transform;
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Générer la maison");
        wallsG = Group("Murs");
        decorG = Group("Moulures_et_cadres");
        floorsG = Group("Sols_et_plafonds");
        stairsG = Group("Escaliers");
        doorsG = Group("Portes");
        lightsG = Group("Lumieres");
        windowsG = Group("Fenetres");
        cellarG = Group("Cave");
        furnG = Group("Meubles");

        BuildWalls();
        BuildDoors();
        BuildFloorsAndCeilings();
        BuildStairs();
        BuildCave();
        BuildUpstairs();
        BuildRoof();
        BuildAttic();
        BuildFurniture();
        BuildOutdoors();
        BuildLights();
        CreatePlayer();

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.10f, 0.09f, 0.09f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.03f, 0.04f, 0.06f);
        RenderSettings.fogDensity = 0.010f;   // moins dense qu'avant : on doit voir les montagnes au loin (0.03 = brouillard épais)
        MoonLight();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeGameObject = root.gameObject;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Maison générée : lance le jeu (Play) pour la visiter.");
    }

    // ================================================================== MURS
    static void BuildWalls()
    {
        // --- Murs extérieurs (inw = côté intérieur de la maison)
        Mur("Mur_sud", true, 0f, -T / 2, W + T / 2, +1,
            Op.F(0.9f, 2.3f), Op.F(5.0f, 6.6f), Op.F(8.0f, 9.6f), Op.F(12.4f, 13.6f));
        Mur("Mur_nord", true, D, -T / 2, W + T / 2, -1,
            Op.F(0.9f, 2.4f), Op.F(4.4f, 5.8f), Op.F(8.4f, 9.8f));
        Mur("Mur_ouest", false, 0f, 0f, D, +1,
            Op.F(0.9f, 2.3f), Op.F(5.2f, 6.8f));
        Mur("Mur_est", false, W, 0f, D, -1,
            Op.P(3.5f, 3.5f + PORTE_L), Op.F(6.2f, 7.0f));

        // --- Murs intérieurs (d'après le plan)
        // arrière-cuisine | salon (+ amorce de mur vers la salle à manger)
        Mur("Mur_arriere_cuisine_salon", false, XK, 0f, 3.9f, 0);
        // amorce de mur cuisine | salle à manger, côté nord (le reste est ouvert)
        Mur("Mur_cuisine_salle_nord", false, XK, 8.5f, D, 0);
        // cuisine | arrière-cuisine, puis salon | salle à manger (avec porte vers l'arrière-cuisine)
        Mur("Mur_cuisine_arriere", true, ZB, 0f, 6.3f, 0, Op.P(1.4f, 1.4f + PORTE_L));
        // salon | salle à manger, côté est (grande ouverture entre 6,3 et 9,5)
        Mur("Mur_salon_salle_est", true, ZB, 9.5f, XH, 0);
        // hall | salon
        Mur("Mur_hall_ouest_bas", false, XH, 0f, 4.6f, 0, Op.P(3.4f, 4.4f));
        // hall | salle à manger (ouverture 4,1 -> 5,3), puis mur de la cage d'escalier (avec la porte de la cave)
        // cage d'escalier agrandie : mur ouest avec la porte de la cave, et mur de séparation entre l'escalier de la cave et celui de l'étage
        Mur("Mur_cage_ouest", false, XS, 4.6f, 7.4f, 0, Op.P(5.0f, 5.0f + PORTE_L));
        Mur("Mur_cage_separation", true, 7.3f, XS, W, 0);
        // hall | cage d'escalier
        Mur("Mur_cage_hall", true, 4.6f, XS, W, 0);
    }

    static void Mur(string name, bool alongX, float fc, float a, float b, int inw, params Op[] ops)
    {
        var list = new List<Op>(ops);
        list.Sort((p, q) => p.s0.CompareTo(q.s0));
        float cur = a;
        foreach (var o in list)
        {
            if (o.s0 > cur) Span(name, alongX, fc, cur, o.s0, 0f, H, true, inw);
            if (o.y0 > 0.001f) Span(name, alongX, fc, o.s0, o.s1, 0f, o.y0, false, inw);
            if (o.y1 < H - 0.001f) Span(name, alongX, fc, o.s0, o.s1, o.y1, H, false, inw);
            if (o.fenetre) Vitre(alongX, fc, o.s0, o.s1, o.y0, o.y1);
            if (o.fenetre && inw != 0) Volets(alongX, fc, o.s0, o.s1, o.y0, o.y1, inw);
            cur = o.s1;
        }
        if (b > cur) Span(name, alongX, fc, cur, b, 0f, H, true, inw);
    }

    // Un tronçon de mur, coupé à la hauteur du lambris (bois en bas, papier peint en haut)
    static void Span(string name, bool alongX, float fc, float s0, float s1, float y0, float y1, bool trims, int inw)
    {
        if (y0 < LAMBRIS)
            WBox(wallsG, name, alongX, fc, s0, s1, y0, Mathf.Min(y1, LAMBRIS), T, matLambris, 1.5f, true, 0f);
        if (y1 > LAMBRIS)
            WBox(wallsG, name, alongX, fc, s0, s1, Mathf.Max(y0, LAMBRIS), y1, T, matPapier, 1.5f, true, 0f);
        // Bardage en vieux bois de chalet sur la face extérieure des murs extérieurs
        if (inw != 0)
            WBox(decorG, "Bardage_chalet", alongX, fc, s0, s1, y0, y1, 0.08f, matChalet, 1.5f, false, -inw * (T / 2f + 0.04f));
        if (!trims) return;

        float th, off;
        if (inw == 0) { th = T + 0.06f; off = 0f; }          // mur intérieur : moulures des deux côtés
        else { th = 0.06f; off = inw * (T / 2f + 0.02f); }   // mur extérieur : moulures côté intérieur seulement
        // Chaque mur a un léger décalage de hauteur : aux jonctions, les moulures ne se superposent plus dans le même plan (scintillement)
        float e = ((Mathf.Abs(name.GetHashCode()) % 9) + 1) * 0.0008f + (alongX ? 0f : 0.0005f);
        WBox(decorG, "Plinthe", alongX, fc, s0, s1, 0f, 0.14f + e, th, matMoulure, 1f, false, off);
        WBox(decorG, "Cimaise", alongX, fc, s0, s1, LAMBRIS - 0.03f - e, LAMBRIS + 0.03f + e, th, matMoulure, 1f, false, off);
        WBox(decorG, "Corniche", alongX, fc, s0, s1, H - 0.1f - e, H, th, matMoulure, 1f, false, off);
    }

    static void Vitre(bool alongX, float fc, float s0, float s1, float y0, float y1)
    {
        float t = T + 0.04f;
        float sm = (s0 + s1) / 2f, ym = (y0 + y1) / 2f;
        var verre = WBox(windowsG, "Vitre", alongX, fc, s0, s1, y0, y1, 0.03f, matVitre, 1f, true, 0f);
        verre.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        WBox(windowsG, "Meneau_v", alongX, fc, sm - 0.02f, sm + 0.02f, y0, y1, 0.08f, matMoulure, 1f, false, 0f);
        WBox(windowsG, "Meneau_h", alongX, fc, s0, s1, ym - 0.02f, ym + 0.02f, 0.08f, matMoulure, 1f, false, 0f);
        WBox(windowsG, "Cadre_bas", alongX, fc, s0 - 0.05f, s1 + 0.05f, y0 - 0.05f, y0, t, matMoulure, 1f, false, 0f);
        WBox(windowsG, "Cadre_haut", alongX, fc, s0 - 0.05f, s1 + 0.05f, y1, y1 + 0.05f, t, matMoulure, 1f, false, 0f);
        WBox(windowsG, "Cadre_g", alongX, fc, s0 - 0.05f, s0, y0, y1, t, matMoulure, 1f, false, 0f);
        WBox(windowsG, "Cadre_d", alongX, fc, s1, s1 + 0.05f, y0, y1, t, matMoulure, 1f, false, 0f);
    }

    // ================================================================== PORTES
    static void BuildDoors()
    {
        // Porte d'entrée (mur est, s'ouvre vers l'intérieur) et porte cuisine -> arrière-cuisine
        CreerPorte("Porte_entree", false, W, 3.5f, -1f);
        CreerPorte("Porte_arriere_cuisine", true, ZB, 1.4f, -1f);
        // Porte de la cave : dans le mur de la cage d'escalier, côté salle à manger (s'ouvre vers la salle à manger)
        CreerPorte("Porte_cave", false, XS, 5.0f, -1f);
    }

    static void CreerPorte(string name, bool alongX, float fc, float s0, float sign)
    {
        float s1 = s0 + PORTE_L;
        float t = T + 0.06f;
        WBox(decorG, name + "_cadre_g", alongX, fc, s0 - 0.07f, s0, 0f, PORTE_H, t, matMoulure, 1f, false, 0f);
        WBox(decorG, name + "_cadre_d", alongX, fc, s1, s1 + 0.07f, 0f, PORTE_H, t, matMoulure, 1f, false, 0f);
        WBox(decorG, name + "_cadre_h", alongX, fc, s0 - 0.07f, s1 + 0.07f, PORTE_H, PORTE_H + 0.07f, t, matMoulure, 1f, false, 0f);

        var pivot = new GameObject(name);
        pivot.transform.position = alongX ? new Vector3(s0 + 0.01f, YB, fc) : new Vector3(fc, YB, s0 + 0.01f);
        pivot.transform.SetParent(doorsG, true);
        var porte = pivot.AddComponent<Porte>();
        porte.angleOuverture = 95f * sign;

        float a = s0 + 0.02f, b = s1 - 0.02f;
        WBox(pivot.transform, name + "_battant", alongX, fc, a, b, 0f, PORTE_H - 0.03f, 0.05f, matPorte, 1f, true, 0f);
        WBox(pivot.transform, name + "_panneau_bas", alongX, fc, a + 0.12f, b - 0.12f, 0.15f, 0.95f, 0.07f, matPanneau, 1f, false, 0f);
        WBox(pivot.transform, name + "_panneau_haut", alongX, fc, a + 0.12f, b - 0.12f, 1.1f, 1.95f, 0.07f, matPanneau, 1f, false, 0f);
        WBox(pivot.transform, name + "_poignee", alongX, fc, b - 0.11f, b - 0.04f, 0.98f, 1.08f, 0.12f, matLaiton, 1f, false, 0f);

        foreach (var tr in pivot.GetComponentsInChildren<Transform>())
            tr.gameObject.isStatic = false;
    }

    // ================================================================== SOLS ET PLAFONDS
    static void BuildFloorsAndCeilings()
    {
        // Carrelage : cuisine + arrière-cuisine
        Slab(floorsG, "Sol_cuisine", 0f, 0f, XK, D, -0.1f, 0f, matCarrelage);
        // Parquet : salle à manger + salon
        Slab(floorsG, "Sol_salle_salon", XK, 0f, XH, D, -0.1f, 0f, matSol);
        // Hall d'entrée
        Slab(floorsG, "Sol_hall", XH, 0f, W, 4.6f, -0.1f, 0f, matSol);
        // Cage d'escalier (x XH -> W ; z 4,6 -> D) : sol plein, sauf la trémie de l'escalier de la cave (x 11,72 -> 14,1 ; z 6,0 -> 7,2)
        FloorHoles(floorsG, "Sol_cage", XH, 4.6f, W, D, new[] { new[] { 11.72f, 6.0f, 14.1f, 7.2f } }, -0.1f, 0f, matSol);

        // Dalle / plafond du rez-de-chaussée, trouée au-dessus de l'escalier de l'étage (x 11,8 -> W ; z 7,4 -> D)
        FloorHoles(floorsG, "Plafond", 0f, 0f, W, D, new[] { new[] { 11.8f, 7.4f, W, D } }, H, H + 0.1f, matPlafond);
    }

    // ================================================================== ESCALIERS
    static void BuildStairs()
    {
        // --- Escalier vers l'étage : le long du mur nord de la cage, on monte vers l'est (16 marches)
        const int nbEtage = 16;
        float rise = H / nbEtage;
        const float run = 0.18f;
        float x0 = XH + T / 2f;                 // face intérieure du mur ouest de la cage
        const float zMin = 7.5f, zMax = 8.9f;   // largeur de l'escalier
        float zc = (zMin + zMax) / 2f;
        for (int i = 0; i < nbEtage; i++)
        {
            float top = (i + 1) * rise;
            Box("Marche_etage_" + (i + 1), stairsG, new Vector3(x0 + i * run + run / 2f, top / 2f, zc),
                new Vector3(run, top, zMax - zMin), matMarche, 1f, true);
        }
        // Palier en haut
        Slab(floorsG, "Palier_etage", x0 + nbEtage * run, 7.4f, W, D, H - 0.1f, H, matSol);
    }

    // ================================================================== ÉTAGE (pleine largeur du toit, d'après la maquette + pièces en plus)
    static Transform upG, atticG;

    static GameObject UB(string n, float x0, float y0, float z0, float x1, float y1, float z1, Material m, bool col = true)
    {
        return Box(n, upG, new Vector3((x0 + x1) / 2f, EY + (y0 + y1) / 2f, (z0 + z1) / 2f),
                   new Vector3(x1 - x0, y1 - y0, z1 - z0), m, 1f, col);
    }

    static void BuildUpstairs()
    {
        upG = Group("Etage");

        // Sol en parquet posé sur la dalle (toute l'emprise de la maison), avec la trémie de l'escalier
        float[][] trou = { new[] { 11.8f, 7.4f, W + 0.1f, D + 0.1f } };
        FloorHoles(floorsG, "Etage_sol", -0.1f, -0.1f, W + 0.1f, D + 0.1f, trou, H + 0.1f, EY, matSol);
        FloorHoles(upG, "Etage_plafond", -0.1f, -0.1f, W + 0.1f, D + 0.1f, new[] { new[] { 2.4f, 3.65f, 3.3f, 4.5f } }, EY + H, EY + H + 0.1f, matPlafond);

        YB = EY;   // les murs et les portes ci-dessous sont construits à partir du niveau de l'étage

        // Murs extérieurs (même tracé que le rez-de-chaussée)
        Mur("Etage_mur_sud", true, 0f, -T / 2, W + T / 2, +1, Op.F(0.9f, 2.3f), Op.F(5.0f, 6.6f), Op.F(8.0f, 9.6f), Op.F(12.4f, 13.6f));
        Mur("Etage_mur_nord", true, D, -T / 2, W + T / 2, -1, Op.F(1.2f, 2.4f), Op.F(7.6f, 8.6f), Op.F(10.2f, 11.4f));
        Mur("Etage_mur_ouest", false, 0f, 0f, D, +1, Op.F(1.0f, 2.0f), Op.F(7.2f, 8.2f));
        Mur("Etage_mur_est", false, W, 0f, D, -1, Op.F(0.8f, 1.8f), Op.F(3.2f, 4.2f), Op.F(5.2f, 6.2f));

        // Galerie de chasse au sud, plus courte (x 4,1 -> 14,5) ; porte depuis le palier
        Mur("Etage_galerie_mur", true, 2.2f, 4.0f, W, 0, Op.P(12.5f, 12.5f + PORTE_L));
        Mur("Etage_galerie_ouest", false, 4.0f, 0f, 2.2f, 0);
        // Salle des outils au fond du couloir (x 0 -> 4, z 0 -> 4,7)
        Mur("Etage_outils_est", false, 4.0f, 2.2f, 4.65f, 0);
        // Couloir décalé vers le sud (z 4,8 -> 5,7) : les pièces du nord (à droite en venant de l'escalier) gagnent 1 m
        Mur("Etage_cloison_couloir_sud", true, 4.7f, 0f, 12.2f, 0, Op.P(1.0f, 1.0f + PORTE_L), Op.P(5.6f, 5.6f + PORTE_L), Op.P(9.6f, 9.6f + PORTE_L));
        Mur("Etage_cloison_couloir_nord", true, 5.8f, 0f, 11.65f, 0,
            Op.P(1.0f, 1.0f + PORTE_L), Op.P(5.2f, 5.2f + PORTE_L), Op.P(8.0f, 8.0f + PORTE_L), Op.P(10.5f, 10.5f + PORTE_L));
        Mur("Etage_cloison_ouest_nord", false, 4.0f, 5.85f, D, 0);
        Mur("Etage_cloison_chambres", false, 8.0f, 2.2f, 4.65f, 0);
        Mur("Etage_cloison_est_sud", false, 12.2f, 2.2f, 4.65f, 0);
        Mur("Etage_cloison_est_nord", false, 11.65f, 5.85f, D, 0);
        Mur("Etage_cloison_chasse", false, 7.2f, 5.85f, D, 0);
        Mur("Etage_cloison_bain", false, 9.6f, 5.85f, D, 0);

        // Portes (E pour ouvrir / fermer) : vers le sud elles s'ouvrent dans la pièce (sign +1), vers le nord aussi (sign -1)
        CreerPorte("Etage_porte_galerie", true, 2.2f, 12.5f, +1f);
        CreerPorte("Etage_porte_outils", true, 4.7f, 1.0f, +1f);
        CreerPorte("Etage_porte_chambre1", true, 4.7f, 5.6f, +1f);
        CreerPorte("Etage_porte_chambre2", true, 4.7f, 9.6f, +1f);
        CreerPorte("Etage_porte_atelier", true, 5.8f, 1.0f, -1f);
        CreerPorte("Etage_porte_chasse", true, 5.8f, 5.2f, -1f);
        CreerPorte("Etage_porte_buanderie", true, 5.8f, 8.0f, -1f);
        CreerPorte("Etage_porte_bain", true, 5.8f, 10.5f, -1f);

        // Rambarde autour de la trémie ; le côté sud reste ouvert près du haut de l'escalier pour arriver sur le palier
        WBox(upG, "Rambarde_tremie_ouest", false, 11.8f, 7.4f, D - 0.1f, 0f, 0.95f, 0.06f, matMoulure, 1f, true, 0f);
        WBox(upG, "Rambarde_tremie_sud", true, 7.4f, 11.8f, 13.6f, 0f, 0.95f, 0.06f, matMoulure, 1f, true, 0f);

        YB = 0f;
        FY = EY;   // les tables et chaises de l'étage sont posées sur le sol de l'étage

        // --- Couloir et palier : tapis rouge, tableaux, horloge
        UB("Couloir_tapis", 0.2f, 0f, 4.8f, 12.1f, 0.012f, 5.7f, matTissuRouge, false);
        UB("Tableau_1", 6.8f, 1.2f, 4.8f, 7.4f, 1.7f, 4.85f, matPanneau, false);
        UB("Tableau_1_toile", 6.85f, 1.25f, 4.85f, 7.35f, 1.65f, 4.87f, matPinForet, false);
        UB("Tableau_2", 10.8f, 1.2f, 4.8f, 11.3f, 1.6f, 4.85f, matPanneau, false);
        UB("Tableau_2_toile", 10.85f, 1.25f, 4.85f, 11.25f, 1.55f, 4.87f, matCadran, false);
        UB("Tableau_3", 2.8f, 1.2f, 4.8f, 3.3f, 1.6f, 4.85f, matPanneau, false);
        UB("Tableau_3_toile", 2.85f, 1.25f, 4.85f, 3.25f, 1.55f, 4.87f, matSang, false);
        UB("Palier_horloge", 13.9f, 0f, 2.3f, 14.4f, 2.0f, 2.65f, matPanneau);
        UB("Palier_horloge_cadran", 14.0f, 1.5f, 2.65f, 14.3f, 1.8f, 2.67f, matCadran, false);
        UB("Palier_banc", 12.5f, 0f, 6.9f, 13.5f, 0.45f, 7.3f, matPorte);

        // --- Salle des outils (remplace la chambre du fond) : établi, panneau d'outils et carabines sur le mur est, billot et hache, accès au grenier
        UB("Outils_etabli", 0.1f, 0f, 2.4f, 0.75f, 0.9f, 4.4f, matPorte);
        UB("Outils_etau", 0.2f, 0.9f, 3.9f, 0.45f, 1.05f, 4.2f, matMetalNoir, false);
        UB("Outils_boite_rouge", 0.2f, 0.9f, 2.6f, 0.6f, 1.05f, 3.1f, matCadeauR, false);
        Marteau(new Vector3(0.45f, EY + 0.92f, 3.5f), 90f, 90f);
        UB("Outils_panneau", 3.86f, 1.1f, 0.3f, 3.9f, 2.1f, 1.7f, matPanneau, false);
        Marteau(new Vector3(3.82f, EY + 1.7f, 0.6f), 90f, 0f);
        Marteau(new Vector3(3.82f, EY + 1.7f, 0.95f), 90f, 0f);
        Hache(new Vector3(3.82f, EY + 1.55f, 1.3f), 0f, 90f);
        Hache(new Vector3(3.82f, EY + 1.55f, 1.55f), 0f, 90f);
        Fusil(new Vector3(3.85f, EY + 1.5f, 3.0f), 90f);
        Fusil(new Vector3(3.85f, EY + 1.75f, 3.0f), 90f);
        var billot = Prim(PrimitiveType.Cylinder, "Billot", new Vector3(2.0f, EY + 0.2f, 1.4f), new Vector3(0.55f, 0.2f, 0.55f), matEcorce, upG);
        billot.isStatic = true;
        Hache(new Vector3(2.0f, EY + 0.75f, 1.4f), 20f, 0f);
        UB("Outils_coffre", 3.0f, 0f, 1.9f, 3.8f, 0.5f, 2.5f, matCadeauR);
        UB("Outils_etagere", 2.9f, 0f, 0.15f, 3.85f, 1.8f, 0.65f, matPanneau);
        for (int k = 0; k < 4; k++)
            UB("Outils_bidon", 2.95f + k * 0.22f, 0.3f + (k % 2) * 0.7f, 0.2f, 3.13f + k * 0.22f, 0.6f + (k % 2) * 0.7f, 0.55f, livres[k % 4], false);
        UB("Outils_scie", 0.15f, 1.3f, 2.5f, 0.2f, 1.6f, 3.4f, matInox, false);

        // Accès au grenier : trappe ouverte au plafond (x 2,4 -> 3,3 ; z 3,65 -> 4,5) et échelle de meunier
        UB("Echelle_grenier_montant_g", 2.5f, 0f, 3.85f, 2.55f, 3.2f, 3.9f, matPorte, false);
        UB("Echelle_grenier_montant_d", 3.15f, 0f, 3.85f, 3.2f, 3.2f, 3.9f, matPorte, false);
        for (int k = 0; k < 10; k++)
            UB("Echelle_grenier_barreau", 2.55f, 0.25f + k * 0.3f, 3.84f, 3.15f, 0.29f + k * 0.3f, 3.9f, matPorte, false);
        var battant = UB("Trappe_grenier_battant", 2.36f, H - 0.9f, 3.65f, 2.4f, H, 4.5f, matPorte, false);
        UB("Trappe_grenier_anneau", 2.34f, H - 0.5f, 3.95f, 2.37f, H - 0.4f, 4.1f, matLaiton, false);
        var accesGrenier = new GameObject("Echelle_grenier");
        accesGrenier.transform.SetParent(upG, false);
        accesGrenier.transform.position = new Vector3(2.85f, EY + 1.6f, 3.88f);
        accesGrenier.AddComponent<BoxCollider>().size = new Vector3(0.9f, 3.2f, 0.3f);
        var echG = accesGrenier.AddComponent<Echelle>();
        echG.haut = new Vector3(2.85f, AY + 0.05f, 5.0f);
        echG.bas = new Vector3(2.85f, EY + 0.05f, 3.2f);
        var bordGrenier = new GameObject("Echelle_grenier_haut");
        bordGrenier.transform.SetParent(upG, false);
        bordGrenier.transform.position = new Vector3(2.85f, AY + 0.6f, 4.07f);
        bordGrenier.AddComponent<BoxCollider>().size = new Vector3(1.1f, 1.2f, 1.1f);
        var echH = bordGrenier.AddComponent<Echelle>();
        echH.haut = echG.haut;
        echH.bas = echG.bas;

        // --- Chambre 1 : lit double contre le mur est, armoire et commode le long du mur sud, passage dégagé
        UB("Lit1_cadre", 6.5f, 0.15f, 2.3f, 7.9f, 0.4f, 4.1f, matPanneau);
        UB("Lit1_matelas", 6.55f, 0.4f, 2.35f, 7.85f, 0.55f, 4.05f, matCadran, false);
        UB("Lit1_couverture", 6.55f, 0.55f, 2.9f, 7.85f, 0.6f, 4.05f, matTissuRouge, false);
        UB("Lit1_oreiller_1", 6.6f, 0.55f, 2.4f, 7.1f, 0.68f, 2.75f, matCadran, false);
        UB("Lit1_oreiller_2", 7.2f, 0.55f, 2.4f, 7.8f, 0.68f, 2.75f, matCadran, false);
        UB("Lit1_tete", 6.5f, 0.15f, 2.3f, 7.9f, 1.0f, 2.45f, matPanneau);
        UB("Armoire_chambre1", 4.1f, 0f, 2.3f, 4.6f, 2.0f, 3.3f, matPanneau);
        UB("Commode_chambre1", 4.9f, 0f, 2.3f, 5.7f, 0.9f, 2.8f, matPanneau);
        UB("Chevet_chambre1", 6.0f, 0f, 2.3f, 6.4f, 0.5f, 2.7f, matPorte);
        UB("Tapis_chambre1", 4.7f, 0f, 3.2f, 6.9f, 0.01f, 4.4f, matTissuRouge, false);

        // --- Chambre 2 : lit simple, bureau avec une vraie chaise, étagère de livres, tapis
        UB("Lit2_cadre", 8.1f, 0.15f, 2.4f, 9.0f, 0.4f, 4.2f, matPanneau);
        UB("Lit2_matelas", 8.12f, 0.4f, 2.42f, 8.98f, 0.52f, 4.18f, matCadran, false);
        UB("Lit2_couverture", 8.12f, 0.52f, 2.9f, 8.98f, 0.57f, 4.18f, matManteau, false);
        UB("Lit2_oreiller", 8.15f, 0.52f, 2.45f, 8.95f, 0.62f, 2.8f, matCadran, false);
        Table("Bureau_chambre2", 10.4f, 2.4f, 11.9f, 2.9f, 0.75f, matPorte, matPanneau);
        Chaise(11.1f, 3.4f, 0f, -1f);
        UB("Etagere_chambre2", 11.6f, 0f, 3.3f, 12.1f, 1.8f, 4.5f, matPanneau);
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 6; c++)
                UB("Livre_chambre2", 11.55f, 0.3f + r * 0.5f, 3.35f + c * 0.18f, 11.6f, 0.3f + r * 0.5f + 0.25f, 3.43f + c * 0.18f, livres[(r + c) % 4], false);
        UB("Tapis_chambre2", 8.8f, 0f, 3.3f, 11.0f, 0.01f, 4.4f, matManteau, false);

        // --- Chambre de Vadim = chambre 2 (1re porte à gauche en haut de l'escalier) : on y dépose la valise (E sur le lit)
        {
            const float vx = 8.55f, vz = 3.55f;
            float vy = EY + 0.57f;   // dessus de la couverture
            var valise = new GameObject("Valise_sur_lit");
            valise.transform.SetParent(upG, false);
            Box("Valise_bas", valise.transform, new Vector3(vx, vy + 0.085f, vz), new Vector3(0.66f, 0.17f, 0.42f), matPorte, 1f, true);
            // Charnière à l'arrière : le couvercle, les sangles, les fermoirs et la poignée tournent avec (voir ValiseOuvrable)
            var charniere = new GameObject("Valise_charniere");
            charniere.transform.SetParent(valise.transform, false);
            charniere.transform.position = new Vector3(vx, vy + 0.17f, vz + 0.21f);
            Box("Valise_couvercle", charniere.transform, new Vector3(vx, vy + 0.255f, vz), new Vector3(0.66f, 0.16f, 0.42f), matPanneau, 1f, true);
            Box("Valise_sangle_1", charniere.transform, new Vector3(vx - 0.14f, vy + 0.26f, vz), new Vector3(0.04f, 0.17f, 0.435f), matNoir, 1f, false);
            Box("Valise_sangle_2", charniere.transform, new Vector3(vx + 0.14f, vy + 0.26f, vz), new Vector3(0.04f, 0.17f, 0.435f), matNoir, 1f, false);
            Box("Valise_fermoir_1", charniere.transform, new Vector3(vx - 0.2f, vy + 0.17f, vz - 0.215f), new Vector3(0.06f, 0.1f, 0.02f), matLaiton, 1f, false);
            Box("Valise_fermoir_2", charniere.transform, new Vector3(vx + 0.2f, vy + 0.17f, vz - 0.215f), new Vector3(0.06f, 0.1f, 0.02f), matLaiton, 1f, false);
            Box("Valise_poignee", charniere.transform, new Vector3(vx, vy + 0.36f, vz), new Vector3(0.16f, 0.03f, 0.04f), matNoir, 1f, false);

            // Contenu (visible seulement valise ouverte) : doublure, pull plié et le carnet de maman (E pour le lire)
            var contenuValise = new List<GameObject>();
            contenuValise.Add(Box("Valise_doublure", valise.transform, new Vector3(vx, vy + 0.18f, vz), new Vector3(0.6f, 0.02f, 0.36f), matManteau, 1f, false));
            contenuValise.Add(Box("Valise_pull", valise.transform, new Vector3(vx - 0.13f, vy + 0.225f, vz + 0.02f), new Vector3(0.28f, 0.07f, 0.26f), matSac, 1f, false));
            contenuValise.Add(Box("Valise_chaussettes", valise.transform, new Vector3(vx - 0.13f, vy + 0.275f, vz - 0.02f), new Vector3(0.14f, 0.03f, 0.1f), matCadran, 1f, false));
            var carnet = Box("Carnet_maman", valise.transform, new Vector3(vx + 0.14f, vy + 0.205f, vz - 0.02f), new Vector3(0.15f, 0.03f, 0.2f), matCadeauB, 1f, true);
            carnet.transform.rotation = Quaternion.Euler(0f, 12f, 0f);
            carnet.AddComponent<Lisible>().id = "carnet_maman";
            contenuValise.Add(carnet);
            var carnetPages = Box("Carnet_pages", carnet.transform, new Vector3(vx + 0.14f, vy + 0.205f, vz - 0.02f), new Vector3(0.14f, 0.024f, 0.19f), matCreme, 1f, false);
            carnetPages.transform.rotation = carnet.transform.rotation;
            contenuValise.Add(carnetPages);
            var carnetBande = Box("Carnet_elastique", carnet.transform, new Vector3(vx + 0.16f, vy + 0.222f, vz - 0.02f), new Vector3(0.012f, 0.004f, 0.2f), matNoir, 1f, false);
            carnetBande.transform.rotation = carnet.transform.rotation;
            contenuValise.Add(carnetBande);
            foreach (var tr in valise.GetComponentsInChildren<Transform>(true)) tr.gameObject.isStatic = false;   // ça bouge : pas de fusion statique
            foreach (var o in contenuValise) o.SetActive(false);
            var ouvrable = valise.AddComponent<ValiseOuvrable>();
            ouvrable.couvercle = charniere.transform;
            ouvrable.contenu = contenuValise.ToArray();
            valise.SetActive(false);   // elle apparaît quand on la dépose

            var lit = new GameObject("Lit_de_Vadim");
            lit.transform.SetParent(upG, false);
            lit.transform.position = new Vector3(8.55f, EY + 0.55f, 3.3f);
            var zoneLit = lit.AddComponent<BoxCollider>();
            zoneLit.isTrigger = true;
            zoneLit.size = new Vector3(1.0f, 0.5f, 1.9f);
            var depot = lit.AddComponent<DepotValise>();
            depot.valise = valise;
        }

        // --- Salle de bain (plus profonde : z 5,9 -> 8,9)
        UB("Bain_sol", 9.7f, 0f, 5.95f, 11.5f, 0.012f, 8.9f, matCarrelage, false);
        UB("Baignoire", 9.75f, 0f, 8.2f, 11.4f, 0.55f, 8.9f, matCreme);
        UB("Baignoire_eau", 9.82f, 0.5f, 8.27f, 11.33f, 0.56f, 8.84f, matInox, false);
        UB("Lavabo_pied", 11.2f, 0f, 7.25f, 11.3f, 0.75f, 7.45f, matCreme);
        UB("Lavabo", 11.05f, 0.75f, 7.1f, 11.5f, 0.85f, 7.6f, matCreme);
        UB("Miroir", 11.5f, 1.2f, 7.15f, 11.54f, 1.9f, 7.55f, matInox, false);
        UB("WC_base", 9.8f, 0f, 6.1f, 10.2f, 0.4f, 6.5f, matCreme);
        UB("WC_reservoir", 9.8f, 0.4f, 6.1f, 10.2f, 0.8f, 6.2f, matCreme);
        UB("Bain_tapis", 10.2f, 0.01f, 7.0f, 11.0f, 0.02f, 7.8f, matCadeauB, false);
        UB("Bain_pharmacie", 9.75f, 1.3f, 6.9f, 9.85f, 1.9f, 7.5f, matInox, false);

        // --- Buanderie (plus profonde) : machine à laver, sèche-linge, panier, étendoir, table à repasser
        UB("Machine_a_laver", 7.4f, 0f, 8.3f, 8.1f, 0.9f, 8.9f, matCreme);
        UB("Seche_linge", 8.2f, 0f, 8.3f, 8.9f, 0.9f, 8.9f, matInox);
        foreach (float hx in new[] { 7.75f, 8.55f })
        {
            var hub = Prim(PrimitiveType.Cylinder, "Hublot", new Vector3(hx, EY + 0.5f, 8.28f), new Vector3(0.4f, 0.02f, 0.4f), matMetalNoir, upG);
            hub.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }
        UB("Panier_linge", 9.0f, 0f, 6.9f, 9.45f, 0.5f, 7.3f, matSac);
        UB("Etendoir_pied_g", 7.35f, 0f, 6.2f, 7.45f, 0.85f, 6.3f, matMetalNoir, false);
        UB("Etendoir_pied_d", 7.35f, 0f, 7.3f, 7.45f, 0.85f, 7.4f, matMetalNoir, false);
        UB("Etendoir_barre", 7.37f, 0.8f, 6.2f, 7.43f, 0.83f, 7.4f, matMetalNoir, false);

        // --- Pièce de chasse : trophées, peau, fauteuil, bureau avec la carte, bottes, vestes
        foreach (float tz in new[] { 6.6f, 7.4f, 8.2f })
            Trophee("Trophee_etage", new Vector3(4.1f, EY + 1.85f, tz), 90f);
        UB("Peau_de_bete", 4.8f, 0f, 6.5f, 6.2f, 0.01f, 7.7f, matFourrure, false);
        UB("Fauteuil_chasse_assise", 5.2f, 0f, 7.0f, 5.9f, 0.45f, 7.6f, matTissuRouge);
        UB("Fauteuil_chasse_dossier", 5.2f, 0.45f, 7.0f, 5.3f, 1.1f, 7.6f, matTissuRouge);
        Table("Bureau_chasseur", 5.6f, 8.3f, 7.1f, 8.9f, 0.75f, matPorte, matPanneau);
        UB("Carte_bureau", 5.7f, 0.75f, 8.4f, 6.5f, 0.76f, 8.8f, matCadran, false);
        UB("Carte_bureau_epingle", 6.3f, 0.76f, 8.6f, 6.35f, 0.8f, 8.65f, matBoule, false);
        UB("Carte_murale", 5.0f, 1.1f, 8.88f, 6.0f, 1.8f, 8.9f, matCadran, false);
        UB("Carte_murale_epingle", 5.4f, 1.4f, 8.86f, 5.45f, 1.45f, 8.88f, matBoule, false);
        UB("Botte_chasse_1", 6.5f, 0f, 6.0f, 6.7f, 0.35f, 6.3f, matNoir, false);
        UB("Botte_chasse_2", 6.75f, 0f, 6.0f, 6.95f, 0.35f, 6.3f, matNoir, false);
        UB("Veste_chasse_1", 6.95f, 1.0f, 6.4f, 7.08f, 1.9f, 7.0f, matManteau, false);
        UB("Veste_chasse_2", 6.95f, 1.0f, 7.2f, 7.08f, 1.8f, 7.7f, matSac, false);

        // --- Atelier de taxidermie : établi, outils, animaux en cours d'empaillage, peau tendue
        Table("Atelier_etabli", 0.3f, 8.1f, 2.6f, 8.85f, 0.9f, matPorte, matPanneau);
        UB("Atelier_couteau_1", 0.5f, 0.9f, 8.4f, 1.0f, 0.92f, 8.45f, matInox, false);
        UB("Atelier_couteau_2", 0.5f, 0.9f, 8.6f, 1.1f, 0.92f, 8.65f, matInox, false);
        for (int k = 0; k < 4; k++)
            UB("Atelier_bocal", 1.5f + k * 0.25f, 0.9f, 8.4f, 1.62f + k * 0.25f, 1.1f, 8.52f, livres[k % 4], false);
        UB("Atelier_etagere", 0.1f, 0f, 6.3f, 0.5f, 2.0f, 7.4f, matPanneau);
        for (int r = 0; r < 4; r++)
            for (int c = 0; c < 3; c++)
                UB("Atelier_yeux_verre", 0.5f, 0.35f + r * 0.45f, 6.4f + c * 0.25f, 0.56f, 0.45f + r * 0.45f, 6.5f + c * 0.25f, matLumJ, false);
        UB("Table_taxidermie", 1.8f, 0f, 6.8f, 2.8f, 0.8f, 7.4f, matPorte);
        UB("Renard_corps", 1.9f, 0.8f, 6.9f, 2.5f, 0.95f, 7.2f, matBrique, false);
        UB("Renard_tete", 2.5f, 0.82f, 6.95f, 2.7f, 0.98f, 7.15f, matBrique, false);
        UB("Support_tete_cerf", 3.2f, 0f, 7.0f, 3.3f, 1.0f, 7.1f, matPanneau);
        UB("Tete_cerf_sans_bois", 3.05f, 1.0f, 6.9f, 3.45f, 1.3f, 7.2f, matFourrure, false);
        UB("Cadre_peau", 3.7f, 0.2f, 7.0f, 3.8f, 1.9f, 8.4f, matPanneau, false);
        UB("Peau_tendue", 3.72f, 0.3f, 7.1f, 3.78f, 1.8f, 8.3f, matFourrure, false);
        UB("Atelier_sang", 2.0f, 0f, 6.7f, 3.0f, 0.006f, 7.5f, matSang, false);

        // --- Galerie de chasse (x 4,1 -> 14,5 ; 2 m de profondeur) : trophées, carabines, vitrines, console des cartes, mannequin
        UB("Galerie_tapis", 4.5f, 0f, 0.8f, 14.0f, 0.012f, 1.7f, matTissuRouge, false);
        foreach (float tx in new[] { 5.2f, 7.2f, 9.2f, 11.2f })
            Trophee("Trophee_galerie", new Vector3(tx, EY + 1.85f, 2.1f), 180f);
        UB("Galerie_panneau_carabines", 4.1f, 1.3f, 0.25f, 4.14f, 2.3f, 1.95f, matPanneau, false);
        Fusil(new Vector3(4.18f, EY + 1.5f, 1.25f), 90f);
        Fusil(new Vector3(4.18f, EY + 1.8f, 1.25f), 90f);
        Fusil(new Vector3(4.18f, EY + 2.1f, 1.25f), 90f);
        float[] vxs = { 6.65f, 9.8f };
        float[] vws = { 1.3f, 2.4f };
        for (int vi = 0; vi < 2; vi++)
        {
            float vx = vxs[vi], vx1 = vxs[vi] + vws[vi];
            UB("Vitrine", vx, 0f, 0.15f, vx1, 1.8f, 0.65f, matPanneau);
            UB("Vitrine_vitre", vx + 0.1f, 0.4f, 0.65f, vx1 - 0.1f, 1.7f, 0.67f, matVitre, false);
            UB("Vitrine_objet_1", vx + 0.3f, 0.9f, 0.25f, vx + 0.6f, 1.2f, 0.55f, matCorne, false);
            UB("Vitrine_objet_2", vx + 0.8f, 0.9f, 0.25f, vx + 1.1f, 1.1f, 0.55f, matMetalNoir, false);
        }
        Table("Galerie_console", 5.0f, 1.5f, 8.2f, 2.0f, 0.8f, matPorte, matPanneau);
        UB("Galerie_carte", 5.2f, 0.8f, 1.55f, 6.7f, 0.81f, 1.95f, matCadran, false);
        UB("Galerie_carte_epingle_1", 5.7f, 0.81f, 1.7f, 5.75f, 0.85f, 1.75f, matBoule, false);
        UB("Galerie_carte_epingle_2", 6.2f, 0.81f, 1.75f, 6.25f, 0.85f, 1.8f, matBoule, false);
        UB("Mannequin_socle", 13.7f, 0f, 1.4f, 14.1f, 0.05f, 1.8f, matPanneau);
        UB("Mannequin_corps", 13.8f, 0.9f, 1.5f, 14.0f, 1.5f, 1.7f, matManteau, false);
        UB("Mannequin_veste", 13.78f, 1.2f, 1.48f, 14.02f, 1.4f, 1.72f, matVeste, false);
        UB("Mannequin_jambes", 13.84f, 0.05f, 1.54f, 13.96f, 0.9f, 1.66f, matManteau, false);
        UB("Mannequin_tete", 13.83f, 1.5f, 1.53f, 13.97f, 1.7f, 1.67f, matCadran, false);
        UB("Mannequin_chapeau", 13.78f, 1.7f, 1.48f, 14.02f, 1.76f, 1.72f, matManteau, false);

        // --- Lumières
        Lampe("Etage_lumiere_couloir", new Vector3(8f, EY + 2.4f, 5.25f), 0.8f, 6f, false, true);
        Lampe("Etage_lumiere_couloir_ouest", new Vector3(2.5f, EY + 2.4f, 5.25f), 0.8f, 6f, false, false);
        Lampe("Etage_lumiere_chambre1", new Vector3(5.9f, EY + 2.4f, 3.5f), 0.8f, 6f, false, false);
        Lampe("Etage_lumiere_chambre2", new Vector3(10f, EY + 2.4f, 3.5f), 0.8f, 6f, false, false);
        Lampe("Etage_lumiere_outils", new Vector3(2f, EY + 2.4f, 2.3f), 0.9f, 6f, false, false);
        Lampe("Etage_lumiere_bain", new Vector3(10.6f, EY + 2.4f, 7.3f), 0.8f, 5f, false, false);
        Lampe("Etage_lumiere_buanderie", new Vector3(8.4f, EY + 2.4f, 7.3f), 0.8f, 5f, false, false);
        Lampe("Etage_lumiere_chasse", new Vector3(5.6f, EY + 2.4f, 7.3f), 0.8f, 6f, false, false);
        Lampe("Etage_lumiere_atelier", new Vector3(2f, EY + 2.4f, 7.3f), 0.8f, 5f, false, false);
        Lampe("Etage_lumiere_palier", new Vector3(13.4f, EY + 2.4f, 5.5f), 0.8f, 6f, false, true);
        Lampe("Etage_lumiere_palier_sud", new Vector3(13.4f, EY + 2.4f, 3.2f), 0.8f, 6f, false, false);
        foreach (float gx in new[] { 6f, 9.5f, 12.5f })
            Lampe("Etage_lumiere_galerie", new Vector3(gx, EY + 2.4f, 1.1f), 0.8f, 6f, false, false);
        FY = 0f;
    }

    // Marteau accroché ou posé : manche en bois, tête en métal (yRot autour de Y, zRot = inclinaison dans le plan)
    static void Marteau(Vector3 p, float yRot, float zRot)
    {
        var g = new GameObject("Marteau");
        g.transform.SetParent(upG, false);
        g.transform.position = p;
        g.transform.rotation = Quaternion.Euler(0f, yRot, zRot);
        var t = g.transform;
        Bar(t, new Vector3(0f, -0.17f, 0f), new Vector3(0f, 0.17f, 0f), 0.03f, matPorte);
        Bar(t, new Vector3(-0.07f, 0.17f, 0f), new Vector3(0.07f, 0.17f, 0f), 0.055f, matMetalNoir);
    }

    // Hache : long manche en bois et lame en acier
    static void Hache(Vector3 p, float zRot, float yRot = 0f)
    {
        var g = new GameObject("Hache");
        g.transform.SetParent(upG, false);
        g.transform.position = p;
        g.transform.rotation = Quaternion.Euler(0f, yRot, zRot);
        var t = g.transform;
        Bar(t, new Vector3(0f, -0.4f, 0f), new Vector3(0f, 0.4f, 0f), 0.035f, matPorte);
        LB(t, "Lame", new Vector3(0.1f, 0.3f, 0f), new Vector3(0.18f, 0.2f, 0.03f), matInox);
    }

    // ================================================================== GRENIER (souvenirs de Noël et de l'enfant)
    static GameObject AB(string n, float x0, float y0, float z0, float x1, float y1, float z1, Material m, bool col = true)
    {
        return Box(n, atticG, new Vector3((x0 + x1) / 2f, AY + (y0 + y1) / 2f, (z0 + z1) / 2f),
                   new Vector3(x1 - x0, y1 - y0, z1 - z0), m, 1f, col);
    }

    static void FenetreRonde(Transform parent, float x, float ridge)
    {
        var d = Prim(PrimitiveType.Cylinder, "Fenetre_ronde_lune", new Vector3(x, 7.2f, 4.5f), new Vector3(0.9f, 0.03f, 0.9f), matLune, parent);
        d.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        Box("Croisillon_v", parent, new Vector3(x, 7.2f, 4.5f), new Vector3(0.06f, 0.92f, 0.05f), matEcorce, 1f, false);
        Box("Croisillon_h", parent, new Vector3(x, 7.2f, 4.5f), new Vector3(0.06f, 0.05f, 0.92f), matEcorce, 1f, false);
        var sp = new GameObject("Lumiere_lune");
        sp.transform.SetParent(parent, false);
        sp.transform.position = new Vector3(x < 1f ? 0.2f : W - 0.2f, 7.2f, 4.5f);
        sp.transform.rotation = Quaternion.Euler(18f, x < 1f ? 90f : -90f, 0f);
        var l = sp.AddComponent<Light>();
        l.type = LightType.Spot;
        l.color = new Color(0.55f, 0.65f, 1f);
        l.intensity = 3f;
        l.range = 14f;
        l.spotAngle = 40f;
        l.shadows = LightShadows.Soft;
    }

    static void BuildAttic()
    {
        atticG = Group("Grenier");
        float yb = EY + H + 0.1f;

        // Plancher du grenier (percé par la trappe de la salle des outils)
        FloorHoles(atticG, "Grenier_sol", 0.1f, 0.1f, W - 0.1f, D - 0.1f, new[] { new[] { 2.4f, 3.65f, 3.3f, 4.5f } }, yb, AY, matSol);

        // Le grenier est rangé : un couloir libre au milieu (z de 3,75 à 5,25) du trou de l'échelle jusqu'au repaire du chasseur ;
        // malles, cartons, jouets, coffre, crèche, table et paillasse sont poussés sur les côtés (sud : z < 3,65 ; nord : z > 5,35).
        // Malles et cartons de Noël
        AB("Malle_1", 1.0f, 0f, 3.1f, 1.9f, 0.5f, 3.6f, matPanneau);
        AB("Malle_1_couvercle", 1.0f, 0.5f, 3.1f, 1.9f, 0.58f, 3.6f, matPorte);
        AB("Malle_1_sangle", 1.2f, 0f, 3.08f, 1.27f, 0.58f, 3.62f, matLaiton, false);
        AB("Malle_2", 1.2f, 0f, 5.4f, 2.1f, 0.5f, 5.9f, matPanneau);
        AB("Malle_2_couvercle", 1.2f, 0.5f, 5.4f, 2.1f, 0.58f, 5.9f, matPorte);

        // Lampe de poche posée sur la malle : E pour la ramasser, puis F pour l'allumer. Elle sert à explorer la cave (sans lumière).
        var lampe = new GameObject("Lampe_de_poche");
        lampe.transform.SetParent(atticG, false);
        lampe.transform.position = new Vector3(1.68f, AY + 0.63f, 5.65f);
        Box("Lampe_corps", lampe.transform, new Vector3(1.55f, AY + 0.62f, 5.65f), new Vector3(0.34f, 0.07f, 0.07f), matMetalNoir, 1f, false);
        Box("Lampe_tete", lampe.transform, new Vector3(1.76f, AY + 0.62f, 5.65f), new Vector3(0.1f, 0.12f, 0.12f), matInox, 1f, false);
        Box("Lampe_verre", lampe.transform, new Vector3(1.815f, AY + 0.62f, 5.65f), new Vector3(0.012f, 0.1f, 0.1f), matLampe, 1f, false);
        Box("Lampe_bouton", lampe.transform, new Vector3(1.55f, AY + 0.66f, 5.65f), new Vector3(0.05f, 0.02f, 0.03f), matBraise, 1f, false);
        foreach (var tr in lampe.GetComponentsInChildren<Transform>()) tr.gameObject.isStatic = false;
        var colLampe = lampe.AddComponent<BoxCollider>();
        colLampe.size = new Vector3(0.6f, 0.2f, 0.25f);
        var ramLampe = lampe.AddComponent<Ramassable>();
        ramLampe.nom = "Lampe de poche";
        ramLampe.couleur = new Color(0.72f, 0.72f, 0.68f);
        ramLampe.indice = "F : allumer / éteindre";
        AB("Cartons_noel_1", 4.0f, 0f, 2.9f, 4.9f, 0.5f, 3.6f, matSac);
        AB("Cartons_noel_2", 4.05f, 0.5f, 2.95f, 4.85f, 0.95f, 3.55f, matSac);
        AB("Cartons_noel_etoile", 4.3f, 0.6f, 3.58f, 4.6f, 0.8f, 3.6f, matLumJ, false);
        AB("Cartons_noel_3", 4.0f, 0f, 5.4f, 4.8f, 0.45f, 5.9f, matSac);
        AB("Cartons_noel_ruban", 4.0f, 0.2f, 5.88f, 4.8f, 0.26f, 5.9f, matCadeauR, false);

        // Cheval à bascule et berceau qui se balancent seuls
        var cheval = new GameObject("Cheval_a_bascule_grenier");
        cheval.transform.SetParent(atticG, false);
        cheval.transform.position = new Vector3(6.0f, AY, 3.0f);
        var b1 = cheval.AddComponent<Balancement>();
        b1.axe = Vector3.right; b1.amplitude = 9f; b1.vitesse = 1.4f;
        Box("Cheval_corps", cheval.transform, new Vector3(6.0f, AY + 0.45f, 3.0f), new Vector3(0.3f, 0.25f, 0.7f), matPanneau, 1f, false);
        Box("Cheval_tete", cheval.transform, new Vector3(6.0f, AY + 0.75f, 3.3f), new Vector3(0.2f, 0.35f, 0.2f), matPanneau, 1f, false);
        Box("Cheval_patin_g", cheval.transform, new Vector3(5.85f, AY + 0.05f, 3.0f), new Vector3(0.04f, 0.06f, 0.95f), matPanneau, 1f, false);
        Box("Cheval_patin_d", cheval.transform, new Vector3(6.15f, AY + 0.05f, 3.0f), new Vector3(0.04f, 0.06f, 0.95f), matPanneau, 1f, false);
        foreach (var tr in cheval.GetComponentsInChildren<Transform>()) tr.gameObject.isStatic = false;
        var berceau = new GameObject("Berceau");
        berceau.transform.SetParent(atticG, false);
        berceau.transform.position = new Vector3(8.8f, AY, 6.0f);
        var b2 = berceau.AddComponent<Balancement>();
        b2.axe = Vector3.forward; b2.amplitude = 8f; b2.vitesse = 1.0f;
        Box("Berceau_fond", berceau.transform, new Vector3(8.8f, AY + 0.3f, 6.0f), new Vector3(0.6f, 0.08f, 1.0f), matPanneau, 1f, false);
        Box("Berceau_cote_g", berceau.transform, new Vector3(8.52f, AY + 0.45f, 6.0f), new Vector3(0.05f, 0.35f, 1.0f), matPanneau, 1f, false);
        Box("Berceau_cote_d", berceau.transform, new Vector3(9.08f, AY + 0.45f, 6.0f), new Vector3(0.05f, 0.35f, 1.0f), matPanneau, 1f, false);
        Box("Berceau_tete", berceau.transform, new Vector3(8.8f, AY + 0.5f, 6.48f), new Vector3(0.6f, 0.45f, 0.05f), matPanneau, 1f, false);
        Box("Berceau_drap", berceau.transform, new Vector3(8.8f, AY + 0.36f, 5.95f), new Vector3(0.5f, 0.05f, 0.85f), matCadran, 1f, false);
        Box("Berceau_patin_g", berceau.transform, new Vector3(8.6f, AY + 0.05f, 6.0f), new Vector3(0.05f, 0.06f, 1.1f), matPanneau, 1f, false);
        Box("Berceau_patin_d", berceau.transform, new Vector3(9.0f, AY + 0.05f, 6.0f), new Vector3(0.05f, 0.06f, 1.1f), matPanneau, 1f, false);
        foreach (var tr in berceau.GetComponentsInChildren<Transform>()) tr.gameObject.isStatic = false;

        // Mannequin de couturière, coffre de chasseur cadenassé avec un journal
        AB("Mannequin_socle", 9.6f, 0f, 3.0f, 10.0f, 0.05f, 3.4f, matPanneau);
        AB("Mannequin_pied", 9.78f, 0.05f, 3.18f, 9.82f, 0.9f, 3.22f, matMetalNoir, false);
        AB("Mannequin_buste", 9.68f, 0.9f, 3.08f, 9.92f, 1.5f, 3.32f, matCreme, false);
        AB("Coffre_chasseur", 7.2f, 0f, 3.0f, 8.4f, 0.55f, 3.5f, matMetalNoir);
        AB("Coffre_chasseur_cadenas", 7.75f, 0.35f, 2.96f, 7.85f, 0.5f, 3.0f, matLaiton, false);
        // Feuille manuscrite posée sur le coffre du chasseur : la « note du crime » (E pour lire)
        AB("Note_grenier", 7.45f, 0.55f, 3.05f, 7.85f, 0.6f, 3.45f, matCreme, true).AddComponent<Lisible>().id = "note_grenier";

        // Crèche de Noël
        AB("Creche_base", 9.0f, 0f, 2.9f, 9.8f, 0.05f, 3.5f, matPorte);
        AB("Creche_poteau_1", 9.05f, 0.05f, 2.95f, 9.1f, 0.55f, 3.0f, matPorte, false);
        AB("Creche_poteau_2", 9.7f, 0.05f, 2.95f, 9.75f, 0.55f, 3.0f, matPorte, false);
        AB("Creche_toit", 8.95f, 0.55f, 2.9f, 9.85f, 0.6f, 3.4f, matChalet, false);
        AB("Creche_marie", 9.25f, 0.05f, 3.15f, 9.35f, 0.3f, 3.25f, matCadeauB, false);
        AB("Creche_joseph", 9.42f, 0.05f, 3.15f, 9.52f, 0.32f, 3.25f, matManteau, false);
        AB("Creche_enfant", 9.35f, 0.05f, 3.28f, 9.45f, 0.1f, 3.4f, matCadran, false);
        Prim(PrimitiveType.Sphere, "Creche_etoile", new Vector3(9.4f, AY + 0.72f, 3.0f), Vector3.one * 0.1f, matLampe, atticG);

        // ===== REPAIRE du chasseur (extrémité est du grenier) =====
        // Paillasse et couverture, radio et lanterne
        AB("Repaire_paillasse", 10.4f, 0f, 5.5f, 11.8f, 0.3f, 6.1f, matSac);
        AB("Repaire_couverture", 10.5f, 0.3f, 5.55f, 11.5f, 0.36f, 6.05f, matManteau, false);
        AB("Repaire_oreiller", 11.4f, 0.3f, 5.6f, 11.75f, 0.42f, 6.0f, matSac, false);
        AB("Repaire_radio", 10.45f, 0.3f, 6.15f, 10.8f, 0.5f, 6.3f, matCuisiniere, false);
        // Table de travail sinistre : couteaux, bocaux, crâne, bougies
        AB("Repaire_table", 10.3f, 0.8f, 3.0f, 11.7f, 0.86f, 3.6f, matPorte);
        foreach (float tx in new[] { 10.35f, 11.6f })
            foreach (float tz in new[] { 3.05f, 3.5f })
                AB("Repaire_table_pied", tx, 0f, tz, tx + 0.07f, 0.8f, tz + 0.07f, matPanneau);
        AB("Repaire_couteau_1", 10.5f, 0.86f, 3.1f, 11.0f, 0.88f, 3.15f, matInox, false);
        AB("Repaire_couteau_2", 10.5f, 0.86f, 3.25f, 10.95f, 0.88f, 3.3f, matInox, false);
        AB("Repaire_bocal", 10.5f, 0.86f, 3.4f, 10.62f, 1.05f, 3.52f, livres[2], false);
        AB("Repaire_crane", 11.2f, 0.86f, 3.2f, 11.4f, 1.02f, 3.42f, matCadran, false);
        AB("Repaire_crane_bois_g", 11.2f, 1.02f, 3.18f, 11.25f, 1.25f, 3.22f, matCorne, false);
        AB("Repaire_crane_bois_d", 11.35f, 1.02f, 3.18f, 11.4f, 1.25f, 3.22f, matCorne, false);
        foreach (float cx in new[] { 10.8f, 11.0f })
        {
            Cyl("Bougie", new Vector3(cx, AY + 0.86f, 3.4f), 0.02f, 0.1f, matCreme, atticG);
            Prim(PrimitiveType.Sphere, "Flamme", new Vector3(cx, AY + 0.99f, 3.4f), Vector3.one * 0.035f, matLampe, atticG);
        }
        // Trône en bois de cerf, peau d'ours et cercle de bougies
        AB("Repaire_peau", 11.5f, 0f, 4.1f, 12.3f, 0.02f, 5.2f, matFourrure, false);
        AB("Trone_assise", 12.3f, 0f, 4.4f, 12.9f, 0.45f, 5.0f, matFourrure);
        AB("Trone_dossier", 12.8f, 0.45f, 4.4f, 12.9f, 1.7f, 5.0f, matPanneau);
        Bar(atticG, new Vector3(12.3f, AY + 0.8f, 4.4f), new Vector3(12.0f, AY + 1.5f, 4.2f), 0.05f, matCorne);
        Bar(atticG, new Vector3(12.3f, AY + 0.8f, 5.0f), new Vector3(12.0f, AY + 1.5f, 5.2f), 0.05f, matCorne);
        Bar(atticG, new Vector3(12.85f, AY + 1.7f, 4.5f), new Vector3(12.6f, AY + 2.3f, 4.2f), 0.05f, matCorne);
        Bar(atticG, new Vector3(12.85f, AY + 1.7f, 4.9f), new Vector3(12.6f, AY + 2.3f, 5.2f), 0.05f, matCorne);
        Bar(atticG, new Vector3(12.7f, AY + 2.1f, 4.35f), new Vector3(12.4f, AY + 2.3f, 4.2f), 0.035f, matCorne);
        Bar(atticG, new Vector3(12.7f, AY + 2.1f, 5.05f), new Vector3(12.4f, AY + 2.3f, 5.2f), 0.035f, matCorne);
        for (int k = 0; k < 8; k++)
        {
            float ang = k * Mathf.PI / 4f;
            Vector3 cp = new Vector3(11.9f + Mathf.Cos(ang) * 0.55f, AY, 4.65f + Mathf.Sin(ang) * 0.55f);
            Cyl("Bougie_cercle", cp, 0.025f, 0.12f, matCreme, atticG);
            Prim(PrimitiveType.Sphere, "Flamme_cercle", cp + new Vector3(0f, 0.14f, 0f), Vector3.one * 0.04f, matLampe, atticG);
        }
        // Peaux suspendues aux chevrons, côté sud (le couloir du milieu reste libre)
        foreach (float px in new[] { 11.0f, 13.5f })
            AB("Peau_suspendue", px - 0.25f, 0.7f, 3.3f, px + 0.25f, 1.5f, 3.35f, matFourrure, false);
        // Mur d'enquête sur le pignon est : photos reliées par des fils rouges
        AB("Repaire_tableau", 14.42f, 0.7f, 3.1f, 14.5f, 2.0f, 4.7f, matPanneau, false);
        Vector3 prev = Vector3.zero;
        for (int i = 0; i < 12; i++)
        {
            float pz = 3.85f + (i % 4) * 0.4f, py = 0.9f + (i / 4) * 0.38f;
            AB("Repaire_photo", 14.36f, py, pz, 14.42f, py + 0.3f, pz + 0.3f, matCadran, false);
            Vector3 pc = new Vector3(14.34f, AY + py + 0.15f, pz + 0.15f);
            if (i > 0) Bar(atticG, prev, pc, 0.012f, matCadeauR);
            prev = pc;
        }
        // Miroir sur pied tourné vers la paillasse
        AB("Miroir_cadre", 13.6f, 0f, 2.9f, 13.75f, 1.9f, 3.5f, matPanneau);
        AB("Miroir_glace", 13.58f, 0.2f, 2.95f, 13.6f, 1.8f, 3.45f, matInox, false);
        // Lueurs : bougies et lanterne rouge
        LumiereSimple("Repaire_lueur_bougies", new Vector3(11.9f, AY + 0.7f, 4.65f), new Color(1f, 0.5f, 0.2f), 1.0f, 4.5f);
        LumiereSimple("Repaire_lanterne_rouge", new Vector3(11.2f, AY + 1.6f, 5.0f), new Color(1f, 0.1f, 0.1f), 0.6f, 4f);

        // Guirlande lumineuse accrochée sous le faîtage
        Box("Guirlande_fil", atticG, new Vector3(7.3f, 7.9f, 4.5f), new Vector3(12.5f, 0.02f, 0.02f), matNoir, 1f, false);
        Material[] leds = { matLumR, matLumJ, matLumB };
        for (int k = 0; k < 22; k++)
            Prim(PrimitiveType.Sphere, "Guirlande_led", new Vector3(1.3f + k * 0.58f, 7.88f - 0.08f * Mathf.Sin(k * 1.2f), 4.5f + 0.1f * Mathf.Sin(k * 2.1f)),
                 Vector3.one * 0.07f, leds[k % 3], atticG);

        // Volume intérieur de la maison : les flocons qui y entrent sont supprimés (voir ChuteDeNeige)
        var zone = new GameObject("Zone_interieure_neige");
        zone.transform.SetParent(root, false);
        var zb1 = zone.AddComponent<BoxCollider>();
        zb1.isTrigger = true;
        zb1.center = new Vector3(W / 2f, 0.1f, D / 2f);
        zb1.size = new Vector3(W - 0.2f, 11.5f, D - 0.2f);
        var zb2 = zone.AddComponent<BoxCollider>();
        zb2.isTrigger = true;
        zb2.center = new Vector3(W / 2f, 6.4f, D / 2f);
        zb2.size = new Vector3(W - 0.2f, 1.15f, 2.6f);

        // Lumières : une ampoule qui tremble, lueur des cartons de Noël
        Lampe("Grenier_ampoule", new Vector3(7.3f, 7.4f, 4.5f), 1.0f, 9f, false, true).AddComponent<LumiereTremblante>();
        LumiereSimple("Grenier_lueur_noel", new Vector3(4.4f, AY + 1.2f, 4.5f), new Color(1f, 0.55f, 0.3f), 0.6f, 4f);
        LumiereSimple("Grenier_lueur_creche", new Vector3(9.4f, AY + 0.9f, 3.3f), new Color(1f, 0.8f, 0.4f), 0.6f, 4f);
    }

    // ================================================================== TOIT DE CHALET + DÉTAILS EXTÉRIEURS
    static void BuildRoof()
    {
        var roofG = Group("Toit");
        float yb = EY + H + 0.1f;                       // dessus de la dalle du plafond de l'étage
        float angle = 28f;                              // pente du toit (degrés)
        float tanA = Mathf.Tan(angle * Mathf.Deg2Rad), cosA = Mathf.Cos(angle * Mathf.Deg2Rad);
        float ridge = yb + (D / 2f) * tanA;
        const float over = 0.8f;                        // débord du toit
        float ls = (D / 2f + over) / cosA;
        float yMid = (yb - over * tanA + ridge) / 2f;
        float lenX = W + 2f * over;

        var sud = Box("Toit_sud", roofG, new Vector3(W / 2f, yMid, (D / 2f - over) / 2f), new Vector3(lenX, 0.15f, ls), matBardeau, 1f, true);
        sud.transform.rotation = Quaternion.Euler(-angle, 0f, 0f);
        var nord = Box("Toit_nord", roofG, new Vector3(W / 2f, yMid, (D / 2f + D + over) / 2f), new Vector3(lenX, 0.15f, ls), matBardeau, 1f, true);
        nord.transform.rotation = Quaternion.Euler(angle, 0f, 0f);
        // Neige sur les deux pans, le faîtage et la cheminée (le bord des bardeaux reste visible)
        float sinA = Mathf.Sin(angle * Mathf.Deg2Rad);
        var nSud = Box("Neige_toit_sud", roofG, new Vector3(W / 2f, yMid, (D / 2f - over) / 2f) + new Vector3(0f, cosA, -sinA) * 0.11f + new Vector3(0f, sinA, cosA) * 0.1f,
                       new Vector3(lenX - 0.2f, 0.12f, ls - 0.25f), matNeigeBlanche, 1f, false);
        nSud.transform.rotation = Quaternion.Euler(-angle, 0f, 0f);
        var nNord = Box("Neige_toit_nord", roofG, new Vector3(W / 2f, yMid, (D / 2f + D + over) / 2f) + new Vector3(0f, cosA, sinA) * 0.11f + new Vector3(0f, sinA, -cosA) * 0.1f,
                        new Vector3(lenX - 0.2f, 0.12f, ls - 0.25f), matNeigeBlanche, 1f, false);
        nNord.transform.rotation = Quaternion.Euler(angle, 0f, 0f);
        Box("Neige_faitage", roofG, new Vector3(W / 2f, ridge + 0.14f, D / 2f), new Vector3(lenX - 0.2f, 0.1f, 0.5f), matNeigeBlanche, 1f, false);
        Box("Neige_cheminee", roofG, new Vector3(6.8f, 7.33f, 9.45f), new Vector3(1.6f, 0.08f, 0.85f), matNeigeBlanche, 1f, false);
        FenetreRonde(roofG, -0.14f, ridge);
        FenetreRonde(roofG, W + 0.14f, ridge);
        Box("Toit_faitage", roofG, new Vector3(W / 2f, ridge + 0.05f, D / 2f), new Vector3(lenX, 0.12f, 0.36f), matEcorce, 1f, false);
        // Planches de rive sur les bords du toit
        Box("Rive_sud", roofG, new Vector3(W / 2f, yb - over * tanA - 0.05f, -over), new Vector3(lenX, 0.14f, 0.05f), matEcorce, 1f, false);
        Box("Rive_nord", roofG, new Vector3(W / 2f, yb - over * tanA - 0.05f, D + over), new Vector3(lenX, 0.14f, 0.05f), matEcorce, 1f, false);

        // Pignons en bois (triangles à chaque bout de la maison)
        GableTri("Pignon_ouest", roofG, -0.13f, -0.05f, D + 0.05f, yb - 0.1f, ridge);
        GableTri("Pignon_est", roofG, W + 0.13f, -0.05f, D + 0.05f, yb - 0.1f, ridge);

        // Bandeau entre le rez-de-chaussée et l'étage, poteaux d'angle en gros bois
        WBox(decorG, "Bandeau_sud", true, 0f, -0.15f, W + 0.15f, H, H + 0.15f, T + 0.14f, matChalet, 1.5f, false, 0f);
        WBox(decorG, "Bandeau_nord", true, D, -0.15f, W + 0.15f, H, H + 0.15f, T + 0.14f, matChalet, 1.5f, false, 0f);
        WBox(decorG, "Bandeau_ouest", false, 0f, -0.15f, D + 0.15f, H, H + 0.15f, T + 0.14f, matChalet, 1.5f, false, 0f);
        WBox(decorG, "Bandeau_est", false, W, -0.15f, D + 0.15f, H, H + 0.15f, T + 0.14f, matChalet, 1.5f, false, 0f);
        foreach (float cx in new[] { 0f, W })
            foreach (float cz in new[] { 0f, D })
                Box("Poteau_angle", decorG, new Vector3(cx, yb / 2f, cz), new Vector3(0.36f, yb, 0.36f), matEcorce, 1f, false);

        // Cheminée extérieure en pierre sur le mur nord, entre les fenêtres, qui traverse le débord du toit
        Box("Cheminee_exterieure", roofG, new Vector3(6.8f, 3.6f, 9.45f), new Vector3(1.4f, 7.2f, 0.7f), matPierre, 2f, false);
        Box("Cheminee_chapeau", roofG, new Vector3(6.8f, 7.25f, 9.45f), new Vector3(1.7f, 0.12f, 0.95f), matPierre, 2f, false);
        // Fumée qui sort de la cheminée (script FumeeCheminee : fabrique ses particules au lancement)
        var fumee = new GameObject("Fumee_cheminee");
        fumee.transform.SetParent(roofG, false);
        fumee.transform.position = new Vector3(6.8f, 7.4f, 9.45f);
        fumee.AddComponent<FumeeCheminee>();
    }

    // Triangle de pignon visible des deux côtés
    static GameObject GableTri(string n, Transform parent, float x, float zA, float zB, float y0, float yT)
    {
        float zm = (zA + zB) / 2f;
        var v = new[]
        {
            new Vector3(x, y0, zA), new Vector3(x, y0, zB), new Vector3(x, yT, zm),
            new Vector3(x, y0, zA), new Vector3(x, y0, zB), new Vector3(x, yT, zm)
        };
        var uv = new[]
        {
            new Vector2(zA / 1.5f, y0 / 1.5f), new Vector2(zB / 1.5f, y0 / 1.5f), new Vector2(zm / 1.5f, yT / 1.5f),
            new Vector2(zA / 1.5f, y0 / 1.5f), new Vector2(zB / 1.5f, y0 / 1.5f), new Vector2(zm / 1.5f, yT / 1.5f)
        };
        var mesh = new Mesh { name = "Pignon" };
        mesh.vertices = v;
        mesh.uv = uv;
        mesh.triangles = new[] { 0, 1, 2, 3, 5, 4 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var go = new GameObject(n);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = matChalet;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        go.isStatic = true;
        return go;
    }

    // Volets en bois de chaque côté d'une fenêtre extérieure
    static void Volets(bool alongX, float fc, float s0, float s1, float y0, float y1, int inw)
    {
        float off = -inw * (T / 2f + 0.1f);
        WBox(decorG, "Volet", alongX, fc, s0 - 0.42f, s0 - 0.02f, y0, y1, 0.05f, matManteau, 1f, false, off);
        WBox(decorG, "Volet", alongX, fc, s1 + 0.02f, s1 + 0.42f, y0, y1, 0.05f, matManteau, 1f, false, off);
    }

    // ================================================================== CAVE (sous la salle à manger) + PIÈCE SECRÈTE
    const float CY = -CAVE_PROF;   // sol de la cave
    const float SY = CY - 2.3f;    // sol de la pièce secrète

    static GameObject CB(string n, float x0, float y0, float z0, float x1, float y1, float z1, Material m, bool col = true)
    {
        return Box(n, cellarG, new Vector3((x0 + x1) / 2f, CY + (y0 + y1) / 2f, (z0 + z1) / 2f),
                   new Vector3(x1 - x0, y1 - y0, z1 - z0), m, 1f, col);
    }

    static GameObject SB(string n, float x0, float y0, float z0, float x1, float y1, float z1, Material m, bool col = true)
    {
        return Box(n, cellarG, new Vector3((x0 + x1) / 2f, SY + (y0 + y1) / 2f, (z0 + z1) / 2f),
                   new Vector3(x1 - x0, y1 - y0, z1 - z0), m, 1f, col);
    }

    // Dalle avec des trous rectangulaires {x0, z0, x1, z1}
    static void FloorHoles(Transform parent, string n, float x0, float z0, float x1, float z1, float[][] holes, float y0, float y1, Material m)
    {
        var rects = new List<float[]> { new[] { x0, z0, x1, z1 } };
        foreach (var h in holes)
        {
            var next = new List<float[]>();
            foreach (var r in rects)
            {
                if (h[2] <= r[0] || h[0] >= r[2] || h[3] <= r[1] || h[1] >= r[3]) { next.Add(r); continue; }
                float hx0 = Mathf.Max(h[0], r[0]), hx1 = Mathf.Min(h[2], r[2]);
                float hz0 = Mathf.Max(h[1], r[1]), hz1 = Mathf.Min(h[3], r[3]);
                if (hx0 > r[0]) next.Add(new[] { r[0], r[1], hx0, r[3] });
                if (hx1 < r[2]) next.Add(new[] { hx1, r[1], r[2], r[3] });
                if (hz0 > r[1]) next.Add(new[] { hx0, r[1], hx1, hz0 });
                if (hz1 < r[3]) next.Add(new[] { hx0, hz1, hx1, r[3] });
            }
            rects = next;
        }
        int i = 0;
        foreach (var r in rects) Slab(parent, n + "_" + (i++), r[0], r[1], r[2], r[3], y0, y1, m);
    }

    static void BuildCave()
    {
        // Trous dans le sol de la cave : la trappe cachée (sous les tonneaux) et la grille d'aération (sous la table)
        float[][] trous = { new[] { 4.6f, 3.6f, 5.5f, 4.5f }, new[] { 6.6f, 5.6f, 7.3f, 5.9f } };
        FloorHoles(cellarG, "Cave_sol", 3.85f, 3.3f, 14.7f, 9.15f, trous, CY - 0.1f, CY, matPierre);

        // --- Murs en pierre
        WBox(cellarG, "Cave_mur_sud", true, 3.35f, 3.85f, 14.7f, CY, 0f, T, matPierre, 2f, true, 0f);
        WBox(cellarG, "Cave_mur_nord", true, 9.1f, 3.85f, 14.7f, CY, 0f, T, matPierre, 2f, true, 0f);
        WBox(cellarG, "Cave_mur_ouest", false, 3.95f, 3.35f, 9.1f, CY, 0f, T, matPierre, 2f, true, 0f);
        WBox(cellarG, "Cave_mur_est", false, 14.6f, 3.35f, 9.1f, CY, 0f, T, matPierre, 2f, true, 0f);
        // Cloison entre la cave et la pièce interdite (ouverture de la porte z 4,2 -> 5,1) ; l'escalier débouche entre z 6,0 et 6,95
        WBox(cellarG, "Cave_cloison_sud", false, 11.7f, 3.4f, 4.2f, CY, 0f, T, matPierre, 2f, true, 0f);
        WBox(cellarG, "Cave_cloison_linteau", false, 11.7f, 4.2f, 5.1f, CY + 2.0f, 0f, T, matPierre, 2f, true, 0f);
        WBox(cellarG, "Cave_cloison_centre", false, 11.7f, 5.1f, 5.9f, CY, 0f, T, matPierre, 2f, true, 0f);
        WBox(cellarG, "Cave_cloison_nord", false, 11.7f, 7.3f, 9.1f, CY, 0f, T, matPierre, 2f, true, 0f);
        // Murs de la cage d'escalier de la cave
        WBox(cellarG, "Cave_escalier_mur_sud", true, 5.9f, 11.7f, 14.7f, CY, 0f, T, matPierre, 2f, true, 0f);
        WBox(cellarG, "Cave_escalier_mur_nord", true, 7.3f, 11.7f, 14.1f, CY, 0f, T, matPierre, 2f, true, 0f);
        Slab(cellarG, "Cave_plein_est", 14.1f, 6.0f, 14.6f, 7.2f, CY, -0.1f, matPierre);

        // --- Escalier : on l'aborde par le côté nord, près du mur est, et on descend vers l'ouest, directement dans la cave
        int nb = Mathf.RoundToInt(CAVE_PROF / 0.2f) - 1;
        for (int i = 0; i < nb; i++)
        {
            float xHi = 14.1f - i * 0.17f;
            float h = CAVE_PROF - 0.2f - i * 0.2f;
            Box("Marche_cave_" + (i + 1), cellarG, new Vector3(xHi - 0.085f, CY + h / 2f, 6.6f),
                new Vector3(0.17f, h, 1.2f), matMarche, 1f, true);
        }
        // Murets au niveau du rez-de-chaussée pour ne pas tomber dans la descente
        WBox(cellarG, "Muret_sud", true, 5.95f, 11.77f, 13.3f, 0f, 1.0f, 0.1f, matLambris, 1.5f, true, 0f);
        WBox(cellarG, "Muret_ouest", false, 11.75f, 6.0f, 7.2f, 0f, 1.0f, 0.1f, matLambris, 1.5f, true, 0f);

        // --- Table de dépeçage en inox, taches de sang et traînée jusqu'à la porte interdite
        CB("Table_depecage", 6.4f, 0.85f, 5.55f, 8.4f, 0.9f, 6.45f, matInox);
        foreach (float x in new[] { 6.45f, 8.3f })
            foreach (float z in new[] { 5.6f, 6.35f })
                CB("Table_depecage_pied", x, 0f, z, x + 0.07f, 0.85f, z + 0.07f, matInox);
        CB("Sang_table", 6.5f, 0.9f, 5.7f, 7.3f, 0.92f, 6.2f, matSang, false);
        CB("Sang_sol_1", 6.2f, 0f, 5.3f, 8.6f, 0.006f, 6.7f, matSang, false);
        CB("Sang_sol_2", 8.6f, 0f, 5.9f, 9.4f, 0.006f, 6.3f, matSang, false);
        for (int i = 0; i < 9; i++)
            CB("Sang_trainee", 9.6f + i * 0.28f, 0f, 4.7f + Mathf.Sin(i) * 0.25f, 9.8f + i * 0.28f, 0.006f, 4.95f + Mathf.Sin(i) * 0.25f, matSang, false);
        // Grille d'aération au sol, sous la table : de la pièce secrète on voit la cave
        for (int k = 0; k < 7; k++)
            Box("Grille_barreau", cellarG, new Vector3(6.63f + k * 0.1f, CY - 0.02f, 5.75f), new Vector3(0.05f, 0.04f, 0.3f), matMetalNoir, 1f, true);

        // --- Rail à gibier : carcasse de cerf qui se balance, faisans, jambons
        CB("Rail_gibier", 5f, 2.2f, 6f, 10f, 2.25f, 6.05f, matMetalNoir, false);
        var car = new GameObject("Carcasse_cerf");
        car.transform.SetParent(cellarG, false);
        car.transform.position = new Vector3(9.6f, CY + 2.2f, 6f);
        var bal = car.AddComponent<Balancement>();
        bal.axe = Vector3.forward; bal.amplitude = 4f; bal.vitesse = 1.3f;
        Box("Carcasse_crochet", car.transform, new Vector3(9.6f, CY + 2.05f, 6f), new Vector3(0.04f, 0.3f, 0.04f), matMetalNoir, 1f, false);
        Box("Carcasse_torse", car.transform, new Vector3(9.6f, CY + 1.45f, 6.02f), new Vector3(0.36f, 0.9f, 0.45f), matSang, 1f, false);
        Box("Carcasse_patte_g", car.transform, new Vector3(9.47f, CY + 0.7f, 5.9f), new Vector3(0.1f, 0.6f, 0.1f), matTissuRouge, 1f, false);
        Box("Carcasse_patte_d", car.transform, new Vector3(9.73f, CY + 0.7f, 5.9f), new Vector3(0.1f, 0.6f, 0.1f), matTissuRouge, 1f, false);
        foreach (var tr in car.GetComponentsInChildren<Transform>()) tr.gameObject.isStatic = false;
        foreach (float x in new[] { 5.5f, 6.1f, 6.7f })
        {
            CB("Faisan", x - 0.05f, 1.7f, 5.92f, x + 0.05f, 2.2f, 6.12f, matFourrure, false);
            CB("Faisan_tete", x - 0.02f, 1.55f, 5.96f, x + 0.02f, 1.7f, 6.04f, matPinForet, false);
        }
        foreach (float x in new[] { 8.7f, 9.05f })
            CB("Jambon", x - 0.07f, 1.6f, 5.93f, x + 0.07f, 2.2f, 6.1f, matBrique, false);

        // --- Établi + panneau de pièges / chaudière
        CB("Etabli", 6.2f, 0f, 8.25f, 9.2f, 0.88f, 8.9f, matPanneau);
        CB("Etabli_plateau", 6.2f, 0.88f, 8.2f, 9.2f, 0.93f, 8.9f, matPorte);
        CB("Panneau_outils", 6.3f, 1.2f, 8.86f, 9.1f, 2.0f, 8.9f, matPanneau, false);
        for (int i = 0; i < 8; i++)
            CB("Piege", 6.4f + i * 0.34f, 1.35f + (i % 2) * 0.3f, 8.8f, 6.58f + i * 0.34f, 1.45f + (i % 2) * 0.3f, 8.86f, matInox, false);
        Cyl("Chaudiere", new Vector3(10.4f, CY, 8.3f), 0.4f, 1.5f, matCuisiniere, cellarG);
        CB("Chaudiere_braise", 10.25f, 0.3f, 7.88f, 10.55f, 0.5f, 7.92f, matBraise, false);
        CB("Tuyau", 10.4f, 2.15f, 3.4f, 10.5f, 2.3f, 8.9f, matMetalNoir, false);

        // --- Casier à bouteilles (mur ouest)
        CB("Casier_bouteilles", 4.05f, 0f, 4.2f, 4.45f, 2f, 7.4f, matPanneau);
        for (int r = 0; r < 5; r++)
            for (int c = 0; c < 10; c++)
            {
                var b = Prim(PrimitiveType.Cylinder, "Bouteille", new Vector3(4.5f, CY + 0.3f + r * 0.35f, 4.35f + c * 0.3f),
                             new Vector3(0.08f, 0.16f, 0.08f), (c % 4 != 0) ? matSapin : matPanneau, cellarG);
                b.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            }

        // --- Armoire à fusils (code), congélateur taché, cartons de Noël et père Noël qui regarde
        CB("Armoire_fusils", 6f, 0f, 3.5f, 7.2f, 2f, 4f, matManteau);
        CB("Armoire_fusils_clavier", 6.95f, 1.2f, 3.46f, 7.05f, 1.3f, 3.5f, matBraise, false);
        CB("Congelateur", 7.6f, 0f, 3.5f, 9.2f, 0.85f, 4.3f, matCreme);
        CB("Congelateur_sang", 8.2f, 0.2f, 4.3f, 8.4f, 0.85f, 4.32f, matSang, false);
        CB("Cartons_noel_1", 9.5f, 0f, 3.5f, 10.4f, 0.5f, 4.3f, matSac);
        CB("Cartons_noel_2", 9.55f, 0.5f, 3.55f, 10.35f, 0.95f, 4.25f, matSac);
        CB("Cartons_noel_etoile", 9.8f, 0.6f, 4.26f, 10.1f, 0.8f, 4.28f, matLumJ, false);
        CB("Pere_noel_corps", 9.8f, 0.95f, 3.8f, 9.98f, 1.2f, 3.98f, matCadeauR, false);
        CB("Pere_noel_tete", 9.82f, 1.2f, 3.82f, 9.96f, 1.34f, 3.96f, matCadran, false);
        CB("Pere_noel_bonnet", 9.82f, 1.34f, 3.82f, 9.96f, 1.44f, 3.96f, matCadeauR, false);
        CB("Pere_noel_oeil_1", 9.84f, 1.27f, 3.96f, 9.88f, 1.3f, 3.98f, matNoir, false);
        CB("Pere_noel_oeil_2", 9.9f, 1.27f, 3.96f, 9.94f, 1.3f, 3.98f, matNoir, false);

        // --- Marques de comptage griffées dans le mur, tonneaux, fauteuil à bascule, mur de briques suspect, bois de cerf
        for (int g = 0; g < 3; g++)
        {
            for (int k = 0; k < 4; k++)
                CB("Marque", 4.3f + g * 0.45f + k * 0.07f, 1.05f, 3.45f, 4.32f + g * 0.45f + k * 0.07f, 1.55f, 3.47f, matCadran, false);
            CB("Marque_barre", 4.25f + g * 0.45f, 1.2f, 3.45f, 4.65f + g * 0.45f, 1.24f, 3.47f, matCadran, false);
        }
        var rc = new GameObject("Fauteuil_a_bascule");
        rc.transform.SetParent(cellarG, false);
        rc.transform.position = new Vector3(5.55f, CY, 7.65f);
        var bal2 = rc.AddComponent<Balancement>();
        bal2.axe = Vector3.right; bal2.amplitude = 6f; bal2.vitesse = 1.1f;
        Box("Fauteuil_assise", rc.transform, new Vector3(5.55f, CY + 0.42f, 7.65f), new Vector3(0.6f, 0.05f, 0.6f), matPanneau, 1f, false);
        Box("Fauteuil_dossier", rc.transform, new Vector3(5.55f, CY + 0.78f, 7.37f), new Vector3(0.6f, 0.65f, 0.05f), matPanneau, 1f, false);
        Box("Fauteuil_patin_g", rc.transform, new Vector3(5.24f, CY + 0.2f, 7.65f), new Vector3(0.05f, 0.4f, 0.65f), matPanneau, 1f, false);
        Box("Fauteuil_patin_d", rc.transform, new Vector3(5.86f, CY + 0.2f, 7.65f), new Vector3(0.05f, 0.4f, 0.65f), matPanneau, 1f, false);
        foreach (var tr in rc.GetComponentsInChildren<Transform>()) tr.gameObject.isStatic = false;
        CB("Mur_briques_suspect", 4.2f, 0f, 8.92f, 5.4f, 2f, 9.0f, matBrique, false);
        CB("Brique_branlante", 4.7f, 1.1f, 8.88f, 4.9f, 1.2f, 8.92f, matBrique, false);
        var pile = new GameObject("Bois_de_cerf");
        pile.transform.SetParent(cellarG, false);
        pile.transform.position = new Vector3(4.5f, CY, 8.1f);
        for (int i = 0; i < 7; i++)
        {
            Vector3 a = new Vector3(Mathf.Sin(i * 1.7f) * 0.2f, 0.05f + i * 0.04f, Mathf.Cos(i * 2.3f) * 0.2f);
            Vector3 b = a + new Vector3(Mathf.Cos(i * 1.3f) * 0.5f, 0.15f + 0.1f * (i % 3), Mathf.Sin(i * 0.9f) * 0.5f);
            Bar(pile.transform, a, b, 0.04f, matCorne);
        }

        // --- Note punaisée (indice) près du pied de l'escalier
        CB("Note_indice", 11.6f, 1.3f, 5.45f, 11.64f, 1.6f, 5.85f, matPostit, false);

        // --- Armoire à lattes : cachette n°1 (E pour entrer, E pour sortir, on regarde par les fentes)
        CB("Armoire_gauche", 10.6f, 0f, 3.5f, 10.65f, 2.1f, 4.2f, matPanneau);
        CB("Armoire_droite", 11.55f, 0f, 3.5f, 11.6f, 2.1f, 4.2f, matPanneau);
        CB("Armoire_fond", 10.6f, 0f, 3.5f, 11.6f, 2.1f, 3.55f, matPanneau);
        CB("Armoire_toit", 10.6f, 2.05f, 3.5f, 11.6f, 2.1f, 4.2f, matPanneau);
        for (int k = 0; k < 8; k++)
            CB("Armoire_latte", 10.66f + k * 0.115f, 0.1f, 4.16f, 10.66f + k * 0.115f + 0.07f, 2.0f, 4.2f, matPorte, false);
        var cach = new GameObject("Armoire_cachette");
        cach.transform.SetParent(cellarG, false);
        cach.transform.position = new Vector3(11.1f, CY + 1.0f, 4.18f);
        cach.AddComponent<BoxCollider>().size = new Vector3(0.95f, 2.0f, 0.1f);
        var inte = new GameObject("Armoire_interieur");
        inte.transform.SetParent(cach.transform, false);
        inte.transform.position = new Vector3(11.1f, CY, 3.85f);
        var sort = new GameObject("Armoire_sortie");
        sort.transform.SetParent(cach.transform, false);
        sort.transform.position = new Vector3(11.1f, CY, 4.9f);
        var cacheScript = cach.AddComponent<Cachette>();
        cacheScript.interieur = inte.transform;
        cacheScript.sortie = sort.transform;

        // --- Pièce interdite (porte chaînée) : chaise, tableau d'indices, lueur rouge
        CreerPorteInterdite();
        CB("Lueur_sous_porte", 11.62f, 0f, 4.2f, 11.78f, 0.02f, 5.1f, matBraise, false);
        CB("Chaise_assise", 13.0f, 0.42f, 4.4f, 13.45f, 0.46f, 4.85f, matPorte);
        CB("Chaise_dossier", 13.4f, 0.46f, 4.4f, 13.45f, 1.0f, 4.85f, matPorte);
        foreach (float x in new[] { 13.0f, 13.38f })
            foreach (float z in new[] { 4.4f, 4.78f })
                CB("Chaise_pied", x, 0f, z, x + 0.07f, 0.42f, z + 0.07f, matPanneau);
        CB("Tableau_indices", 14.44f, 0.8f, 3.8f, 14.5f, 1.9f, 5.6f, matPanneau, false);
        for (int i = 0; i < 6; i++)
            CB("Photo", 14.38f, 1.0f + (i / 3) * 0.45f, 3.95f + (i % 3) * 0.55f, 14.44f, 1.35f + (i / 3) * 0.45f, 4.35f + (i % 3) * 0.55f, matCadran, false);
        LumiereSimple("Lumiere_piece_interdite", new Vector3(13f, CY + 1.9f, 4.7f), new Color(1f, 0.1f, 0.1f), 1.0f, 4f);
        var lueurInterdite = LumiereSimple("Lueur_porte_interdite", new Vector3(11.4f, CY + 0.15f, 4.65f), new Color(1f, 0.1f, 0.1f), 0.9f, 4f);
        if (!CAVE_LUMIERES_ALLUMEES) Eteindre(lueurInterdite);

        // --- Tonneaux qui cachent la trappe (E pour les pousser) et trappe cachée
        var trapPivot = new GameObject("Trappe_cachee");
        trapPivot.transform.SetParent(cellarG, false);
        trapPivot.transform.position = new Vector3(4.6f, CY, 4.05f);
        var trappe = trapPivot.AddComponent<Trappe>();
        Box("Trappe_battant", trapPivot.transform, new Vector3(5.05f, CY - 0.03f, 4.05f), new Vector3(0.9f, 0.06f, 0.9f), matPorte, 1f, true);
        Box("Trappe_anneau", trapPivot.transform, new Vector3(5.05f, CY + 0.012f, 4.05f), new Vector3(0.14f, 0.03f, 0.14f), matLaiton, 1f, false);
        foreach (var tr in trapPivot.GetComponentsInChildren<Transform>()) tr.gameObject.isStatic = false;
        var tonneaux = new GameObject("Tonneaux");
        tonneaux.transform.SetParent(cellarG, false);
        var dep = tonneaux.AddComponent<Deplacable>();
        dep.trappe = trappe;
        dep.decalage = new Vector3(0f, 0f, 2.0f);
        foreach (float x in new[] { 4.7f, 5.4f })
        {
            var t = GameObject.CreatePrimitive(PrimitiveType.Cylinder);   // garde son collider
            t.name = "Tonneau";
            t.transform.SetParent(tonneaux.transform, false);
            t.transform.position = new Vector3(x, CY + 0.43f, 3.9f);
            t.transform.localScale = new Vector3(0.66f, 0.43f, 0.66f);
            t.GetComponent<MeshRenderer>().sharedMaterial = matPanneau;
        }

        // --- Pièce secrète sous la cave : lit de camp, lanterne, radio, conserves, carte du territoire de chasse
        Slab(cellarG, "Secret_sol", 3.85f, 3.3f, 8.2f, 6.2f, SY - 0.1f, SY, matPierre);
        WBox(cellarG, "Secret_mur_sud", true, 3.35f, 3.85f, 8.2f, SY, CY, T, matPierre, 2f, true, 0f);
        WBox(cellarG, "Secret_mur_nord", true, 6.1f, 3.85f, 8.2f, SY, CY, T, matPierre, 2f, true, 0f);
        WBox(cellarG, "Secret_mur_ouest", false, 3.95f, 3.35f, 6.1f, SY, CY, T, matPierre, 2f, true, 0f);
        WBox(cellarG, "Secret_mur_est", false, 8.1f, 3.35f, 6.1f, SY, CY, T, matPierre, 2f, true, 0f);
        SB("Lit_camp", 6.6f, 0f, 3.6f, 8.0f, 0.35f, 4.4f, matPanneau);
        SB("Lit_couverture", 6.6f, 0.35f, 3.6f, 7.5f, 0.45f, 4.4f, matTissuRouge, false);
        SB("Secret_table", 4.2f, 0.75f, 5.3f, 5.2f, 0.8f, 5.9f, matPorte);
        foreach (float x in new[] { 4.25f, 5.1f })
            foreach (float z in new[] { 5.35f, 5.8f })
                SB("Secret_table_pied", x, 0f, z, x + 0.07f, 0.75f, z + 0.07f, matPanneau);
        SB("Secret_etagere", 7.7f, 0f, 4.8f, 8.0f, 1.4f, 5.9f, matPanneau);
        for (int k = 0; k < 4; k++)
            SB("Conserve", 7.72f, 0.35f + k * 0.2f, 4.9f + (k % 2) * 0.4f, 7.95f, 0.5f + k * 0.2f, 5.1f + (k % 2) * 0.4f, matInox, false);
        SB("Radio", 7.72f, 0.75f, 5.3f, 7.95f, 0.95f, 5.7f, matCuisiniere, false);
        SB("Carte_territoire", 5.8f, 1.0f, 5.95f, 7.0f, 1.6f, 6.0f, matCadran, false);
        SB("Carte_epingle", 6.3f, 1.3f, 5.93f, 6.35f, 1.35f, 5.95f, matBoule, false);
        SB("Secret_photo", 4.3f, 1.1f, 5.97f, 4.7f, 1.5f, 6.0f, matSac, false);
        Prim(PrimitiveType.Sphere, "Lanterne", new Vector3(4.7f, SY + 0.95f, 5.6f), Vector3.one * 0.14f, CAVE_LUMIERES_ALLUMEES ? matLampe : matNoir, cellarG);
        var lumSecrete = LumiereSimple("Lumiere_piece_secrete", new Vector3(4.7f, SY + 1.1f, 5.6f), new Color(1f, 0.7f, 0.4f), 0.9f, 5f);
        if (!CAVE_LUMIERES_ALLUMEES) Eteindre(lumSecrete);
        // Échelle : E pour monter / descendre
        SB("Echelle_montant_g", 4.75f, 0f, 3.65f, 4.8f, 2.3f, 3.7f, matPorte, false);
        SB("Echelle_montant_d", 5.3f, 0f, 3.65f, 5.35f, 2.3f, 3.7f, matPorte, false);
        for (int k = 0; k < 7; k++)
            SB("Echelle_barreau", 4.78f, 0.1f + k * 0.3f, 3.64f, 5.32f, 0.13f + k * 0.3f, 3.7f, matPorte, false);
        var ech = new GameObject("Echelle");
        ech.transform.SetParent(cellarG, false);
        ech.transform.position = new Vector3(5.05f, SY + 1.3f, 3.72f);
        ech.AddComponent<BoxCollider>().size = new Vector3(0.75f, 2.6f, 0.2f);
        var echScript = ech.AddComponent<Echelle>();
        echScript.haut = new Vector3(5.05f, CY + 0.05f, 4.95f);
        echScript.bas = new Vector3(5.05f, SY + 0.05f, 4.3f);

        // --- Lumières : ampoule qui tremble, ampoule morte, lueur de la chaudière, escalier sombre
        var caveAmpA = Lampe("Cave_ampoule_principale", new Vector3(9f, CY + 2.1f, 6.2f), 1.0f, 10f, false, true);
        var caveAmpB = Lampe("Cave_ampoule_2", new Vector3(5.4f, CY + 2.0f, 6.8f), 0.7f, 8f, false, true);
        Prim(PrimitiveType.Sphere, "Ampoule_morte", new Vector3(6.5f, CY + 2.1f, 4.5f), Vector3.one * 0.14f, matNoir, cellarG);
        var caveLueurChaudiere = LumiereSimple("Lueur_chaudiere", new Vector3(10.4f, CY + 0.6f, 7.6f), new Color(1f, 0.48f, 0.12f), 0.8f, 4f);
        var caveLumEscalier = LumiereSimple("Lumiere_escalier_cave", new Vector3(13.2f, CY + 1.6f, 6.6f), new Color(1f, 0.75f, 0.45f), 0.4f, 4f);
        // Lumières de la cave éteintes (voir CAVE_LUMIERES_ALLUMEES) : sans la lampe de poche on n'y voit presque rien
        if (CAVE_LUMIERES_ALLUMEES) caveAmpA.AddComponent<LumiereTremblante>();
        else { Eteindre(caveAmpA); Eteindre(caveAmpB); Eteindre(caveLueurChaudiere); Eteindre(caveLumEscalier); }
    }

    // Porte de la pièce interdite : planches sombres, chaînes, cadenas, main sanglante. Verrouillée.
    static void CreerPorteInterdite()
    {
        const float fc = 11.7f, s0 = 4.2f;
        var pivot = new GameObject("Porte_interdite");
        pivot.transform.SetParent(doorsG, false);
        pivot.transform.position = new Vector3(fc, CY, s0 + 0.01f);
        var porte = pivot.AddComponent<Porte>();
        porte.angleOuverture = 95f;
        porte.verrouillee = !PORTES_DEVERROUILLEES;
        float a = s0 + 0.02f, b = s0 + 0.88f;
        WBox(pivot.transform, "Porte_interdite_battant", false, fc, a, b, CY, CY + 1.98f, 0.08f, matPanneau, 1f, true, 0f);
        WBox(pivot.transform, "Chaine_1", false, fc, a, b, CY + 1.0f, CY + 1.06f, 0.12f, matInox, 1f, false, 0f);
        WBox(pivot.transform, "Chaine_2", false, fc, a, b, CY + 1.3f, CY + 1.36f, 0.12f, matInox, 1f, false, 0f);
        WBox(pivot.transform, "Cadenas", false, fc, 4.6f, 4.72f, CY + 0.9f, CY + 1.02f, 0.14f, matLaiton, 1f, false, 0f);
        WBox(pivot.transform, "Main_sanglante", false, fc, 4.45f, 4.7f, CY + 1.45f, CY + 1.7f, 0.02f, matSang, 1f, false, -0.045f);
        foreach (var tr in pivot.GetComponentsInChildren<Transform>()) tr.gameObject.isStatic = false;
    }

    // ================================================================== LUMIÈRES
    static void BuildLights()
    {
        Lustre("Lustre_salle_a_manger", new Vector3(6.6f, 2.3f, 6.1f));
        Lampe("Suspension_cuisine", new Vector3(1.7f, 2.3f, 6.0f), 1.0f, 6f, true, true);
        Lampe("Plafonnier_arriere_cuisine", new Vector3(1.7f, 2.45f, 1.6f), 0.8f, 5f, false, true);
        Lampe("Plafonnier_salon", new Vector3(7.4f, 2.4f, 1.6f), 1.0f, 6f, true, true);
        Lampe("Plafonnier_hall", new Vector3(13.0f, 2.4f, 2.8f), 0.9f, 5f, false, true);
        Lampe("Plafonnier_cage", new Vector3(13.2f, 2.4f, 5.4f), 0.9f, 5f, false, true);
        Lampe("Lumiere_escalier_etage", new Vector3(11.0f, 2.4f, 8.5f), 0.8f, 5f, false, true);
        Lampe("Plafonnier_cage_porte", new Vector3(11.0f, 2.4f, 5.4f), 0.8f, 5f, false, true);

        // Appliques murales (comme sur les captures)
        Applique("Applique_salle_a_manger", new Vector3(6.1f, 1.75f, D - 0.1f - 0.05f));
        Applique("Applique_cuisine", new Vector3(0.1f + 0.05f, 1.75f, 7.6f));
        Applique("Applique_salon", new Vector3(5.8f, 1.75f, 0.1f + 0.05f));
    }

    // Hauteur du plafond (dessous de la dalle) au-dessus d'une lampe, selon l'étage
    static float PlafondAu(float y)
    {
        if (y < 0f) return -0.1f;                 // cave
        if (y < H) return H;                      // rez-de-chaussée
        if (y < EY + H) return EY + H;            // étage
        return 8.1f;                              // grenier : sous le faîtage
    }

    // auPlafond : l'ampoule est collée au plafond avec un plafonnier, ou suspendue par un fil (cordon) qui monte jusqu'au plafond.
    // Mettre auPlafond à false pour une lampe murale ou extérieure.
    static GameObject Lampe(string name, Vector3 p, float intensity, float range, bool cordon, bool ombres, bool auPlafond = true)
    {
        float plafond = PlafondAu(p.y);
        if (auPlafond && !cordon) p.y = plafond - 0.1f;
        var go = new GameObject(name);
        go.transform.SetParent(lightsG, false);
        go.transform.position = p;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.82f, 0.55f);
        l.intensity = intensity;
        l.range = range;
        l.shadows = (ombres && OMBRES_PONCTUELLES) ? LightShadows.Soft : LightShadows.None;

        var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bulb.name = "Ampoule";
        Object.DestroyImmediate(bulb.GetComponent<Collider>());
        bulb.transform.SetParent(go.transform, false);
        bulb.transform.localScale = Vector3.one * 0.14f;
        bulb.GetComponent<MeshRenderer>().sharedMaterial = matLampe;

        if (auPlafond && cordon && plafond - p.y > 0.05f)
        {
            float len = plafond - p.y;
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            c.name = "Cordon";
            Object.DestroyImmediate(c.GetComponent<Collider>());
            c.transform.SetParent(go.transform, false);
            c.transform.position = new Vector3(p.x, p.y + len / 2f, p.z);
            c.transform.localScale = new Vector3(0.025f, len / 2f, 0.025f);
            c.GetComponent<MeshRenderer>().sharedMaterial = matLaiton;
        }
        if (auPlafond && !cordon)
        {
            var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            d.name = "Plafonnier";
            Object.DestroyImmediate(d.GetComponent<Collider>());
            d.transform.SetParent(go.transform, false);
            d.transform.position = new Vector3(p.x, plafond - 0.02f, p.z);
            d.transform.localScale = new Vector3(0.3f, 0.02f, 0.3f);
            d.GetComponent<MeshRenderer>().sharedMaterial = matLaiton;
        }
        return go;
    }

    static void Lustre(string name, Vector3 p)
    {
        Lampe(name, p, 1.6f, 8f, true, true);
        var go = GameObject.Find(name);
        // Couronne en laiton + 3 bougies (sphères émissives)
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Couronne";
        Object.DestroyImmediate(ring.GetComponent<Collider>());
        ring.transform.SetParent(go.transform, false);
        ring.transform.position = p + new Vector3(0f, -0.08f, 0f);
        ring.transform.localScale = new Vector3(0.9f, 0.012f, 0.9f);
        ring.GetComponent<MeshRenderer>().sharedMaterial = matLaiton;
        for (int i = 0; i < 3; i++)
        {
            float ang = i * Mathf.PI * 2f / 3f;
            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            b.name = "Bougie_" + (i + 1);
            Object.DestroyImmediate(b.GetComponent<Collider>());
            b.transform.SetParent(go.transform, false);
            b.transform.position = p + new Vector3(Mathf.Cos(ang) * 0.42f, -0.02f, Mathf.Sin(ang) * 0.42f);
            b.transform.localScale = Vector3.one * 0.1f;
            b.GetComponent<MeshRenderer>().sharedMaterial = matLampe;
        }
    }

    static void Applique(string name, Vector3 p)
    {
        Lampe(name, p, 0.7f, 4.5f, false, true, false);
        var go = GameObject.Find(name);
        var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plate.name = "Platine";
        Object.DestroyImmediate(plate.GetComponent<Collider>());
        plate.transform.SetParent(go.transform, false);
        plate.transform.position = p + new Vector3(0f, -0.08f, 0f);
        plate.transform.localScale = new Vector3(0.12f, 0.22f, 0.12f);
        plate.GetComponent<MeshRenderer>().sharedMaterial = matLaiton;
    }

    // ================================================================== MEUBLES
    static void BuildFurniture()
    {
        Cuisine();
        ArriereCuisine();
        SalleAManger();
        Salon();
        Hall();
        TelephoneMural();
    }

    // Téléphone mural des années 1970 accroché à gauche de la porte de la cave (face ouest du mur de la cage d'escalier,
    // côté salle à manger). E : décrocher et composer un numéro (voir le script Telephone).
    static void TelephoneMural()
    {
        const float xm = 10.0f;     // face ouest du mur (x = 10,1, épaisseur 0,2)
        const float zc = 6.48f;     // centre du téléphone (la porte de la cave occupe z de 5,0 à 5,95)
        var corps = M("Telephone_mural", xm - 0.10f, 1.34f, zc - 0.15f, xm, 1.72f, zc + 0.15f, matNoir);

        // Cadran : disque crème, dix trous noirs et centre en laiton
        var disque = Prim(PrimitiveType.Cylinder, "Telephone_cadran", new Vector3(xm - 0.105f, 1.50f, zc), new Vector3(0.19f, 0.008f, 0.19f), matCadran, furnG);
        disque.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        for (int i = 0; i < 10; i++)
        {
            float a = (60f - i * 30f) * Mathf.Deg2Rad;
            var trou = Prim(PrimitiveType.Cylinder, "Telephone_trou_" + i,
                new Vector3(xm - 0.112f, 1.50f + Mathf.Cos(a) * 0.065f, zc - Mathf.Sin(a) * 0.065f),
                new Vector3(0.024f, 0.003f, 0.024f), matNoir, furnG);
            trou.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        }
        var centre = Prim(PrimitiveType.Cylinder, "Telephone_cadran_centre", new Vector3(xm - 0.112f, 1.50f, zc), new Vector3(0.05f, 0.005f, 0.05f), matLaiton, furnG);
        centre.transform.rotation = Quaternion.Euler(0f, 0f, 90f);

        // Combiné posé sur le dessus, avec son cordon en spirale
        M("Telephone_combine", xm - 0.08f, 1.72f, zc - 0.17f, xm - 0.02f, 1.77f, zc + 0.17f, matNoir, false);
        M("Telephone_ecouteur", xm - 0.10f, 1.72f, zc - 0.20f, xm, 1.82f, zc - 0.12f, matNoir, false);
        M("Telephone_micro", xm - 0.10f, 1.72f, zc + 0.12f, xm, 1.82f, zc + 0.20f, matNoir, false);
        for (int k = 0; k < 10; k++)
            Prim(PrimitiveType.Sphere, "Telephone_cordon_" + k,
                new Vector3(xm - 0.065f + 0.012f * Mathf.Sin(k * 1.4f), 1.72f - k * 0.035f, zc + 0.19f + 0.012f * Mathf.Cos(k * 1.4f)),
                Vector3.one * 0.028f, matNoir, furnG);

        // Petit papier avec les numéros, épinglé à côté
        M("Telephone_note", xm - 0.01f, 1.62f, zc + 0.22f, xm, 1.80f, zc + 0.40f, matPostit, false);
        for (int k = 0; k < 4; k++)
            M("Telephone_note_ligne_" + k, xm - 0.014f, 1.76f - k * 0.035f, zc + 0.24f, xm - 0.01f, 1.77f - k * 0.035f, zc + 0.37f, matNoir, false);

        corps.AddComponent<Telephone>();
    }

    static void Cuisine()
    {
        // Plan de travail nord : meuble bas + évier, cuisinière, meuble bas, frigo rétro
        M("Meuble_bas_1", 0.1f, 0f, 8.25f, 1.8f, 0.88f, 8.9f, matPorte);
        M("Plan_travail_1", 0.1f, 0.88f, 8.2f, 1.8f, 0.92f, 8.9f, matCarrelage);
        M("Evier", 0.9f, 0.92f, 8.3f, 1.7f, 0.95f, 8.85f, matInox, false);
        M("Robinet", 1.28f, 0.95f, 8.8f, 1.32f, 1.2f, 8.84f, matInox, false);
        M("Robinet_bec", 1.28f, 1.17f, 8.6f, 1.32f, 1.2f, 8.84f, matInox, false);
        M("Cuisiniere", 1.8f, 0f, 8.2f, 2.5f, 0.92f, 8.9f, matCuisiniere);
        float[] fx = { 1.9f, 2.25f };
        float[] fz = { 8.35f, 8.65f };
        foreach (float x in fx)
            foreach (float z in fz)
                M("Feu", x, 0.92f, z, x + 0.15f, 0.94f, z + 0.15f, matNoir, false);
        Cyl("Marmite", new Vector3(1.975f, 0.94f, 8.425f), 0.12f, 0.14f, matLaiton);
        Cyl("Poele", new Vector3(2.325f, 0.94f, 8.725f), 0.13f, 0.03f, matNoir);
        M("Meuble_bas_2", 2.5f, 0f, 8.25f, 2.7f, 0.88f, 8.9f, matPorte);
        M("Plan_travail_2", 2.5f, 0.88f, 8.2f, 2.7f, 0.92f, 8.9f, matCarrelage);
        M("Frigo", 2.7f, 0f, 8.1f, 3.38f, 1.75f, 8.88f, matCreme);
        M("Frigo_poignee", 3.25f, 1.0f, 8.06f, 3.29f, 1.4f, 8.1f, matInox, false);
        M("Postit_1", 2.9f, 1.3f, 8.095f, 3.0f, 1.4f, 8.1f, matPostit, false);
        M("Postit_2", 3.1f, 1.1f, 8.095f, 3.2f, 1.2f, 8.1f, matPostit, false);
        M("Placard_haut", 0.1f, 1.5f, 8.55f, 0.88f, 2.3f, 8.9f, matPorte);

        // Table de cuisine et chaises
        Table("Table_cuisine", 0.9f, 5.3f, 1.9f, 6.1f, 0.75f, matPorte, matPanneau);
        // Journal du 28 novembre (recherches suspendues) : E pour lire
        M("Journal_cuisine", 1.2f, 0.75f, 5.55f, 1.6f, 0.77f, 5.85f, matCreme).AddComponent<Lisible>().id = "journal_cuisine";
        Chaise(1.4f, 4.85f, 0f, 1f);
        Chaise(1.4f, 6.55f, 0f, -1f);
        Chaise(2.35f, 5.7f, -1f, 0f);

        // Radio sur la table (E : allumer / éteindre). Elle joue une berceuse de Noël désaccordée, générée par le script Radio.
        var radio = M("Radio_cuisine", 1.05f, 0.75f, 5.52f, 1.30f, 1.0f, 5.9f, matPanneau);
        M("Radio_grille", 1.30f, 0.78f, 5.55f, 1.31f, 0.97f, 5.72f, matNoir, false);
        M("Radio_cadran", 1.30f, 0.88f, 5.76f, 1.31f, 0.96f, 5.87f, matCadran, false);
        M("Radio_aiguille", 1.31f, 0.885f, 5.80f, 1.315f, 0.955f, 5.805f, matBraise, false);
        M("Radio_bouton_1", 1.30f, 0.79f, 5.77f, 1.34f, 0.85f, 5.81f, matLaiton, false);
        M("Radio_bouton_2", 1.30f, 0.79f, 5.83f, 1.34f, 0.85f, 5.87f, matLaiton, false);
        M("Radio_antenne", 1.07f, 1.0f, 5.60f, 1.085f, 1.42f, 5.615f, matInox, false);
        radio.AddComponent<Radio>();
        LumiereSimple("Radio_lueur", new Vector3(1.4f, 0.95f, 5.82f), new Color(1f, 0.7f, 0.3f), 0.35f, 1.6f);
    }

    static void ArriereCuisine()
    {
        // Étagères le long du mur est
        for (int lvl = 0; lvl < 4; lvl++)
        {
            float y = 0.3f + lvl * 0.5f;
            M("Etagere_" + lvl, 3.0f, y, 0.3f, 3.4f, y + 0.04f, 2.9f, matPorte);
            for (int k = 0; k < 5; k++)
                M("Bocal", 3.05f, y + 0.04f, 0.4f + k * 0.5f, 3.2f, y + 0.04f + 0.14f + 0.08f * Hash(lvl * 7f + k), 0.55f + k * 0.5f,
                  livres[(lvl + k) % 4], false);
        }
        M("Etagere_montant_s", 3.0f, 0f, 0.3f, 3.4f, 1.84f, 0.35f, matPanneau);
        M("Etagere_montant_n", 3.0f, 0f, 2.85f, 3.4f, 1.84f, 2.9f, matPanneau);

        // Établi sur le mur ouest, avec un sac de toile
        Table("Etabli", 0.1f, 0.4f, 0.7f, 2.8f, 0.9f, matPorte, matPanneau);
        M("Sac_toile", 0.2f, 0.9f, 0.5f, 0.6f, 1.1f, 0.9f, matSac, false);
        Cyl("Tonneau", new Vector3(2.6f, 0f, 2.6f), 0.3f, 0.8f, matPanneau);
    }

    static void SalleAManger()
    {
        // Tapis et longue table
        M("Tapis_salle", 4.2f, 0f, 4.6f, 8.8f, 0.012f, 7.6f, matTissuRouge, false);
        Table("Table_salle", 5.0f, 5.55f, 8.2f, 6.65f, 0.8f, matPorte, matPanneau);
        float[] cx = { 5.7f, 6.6f, 7.5f };
        foreach (float x in cx)
        {
            Chaise(x, 5.1f, 0f, 1f);
            Chaise(x, 7.1f, 0f, -1f);
        }
        Chaise(4.6f, 6.1f, 1f, 0f);
        // Bougies sur la table
        float[,] bg = { { 5.4f, 6.1f }, { 5.9f, 5.9f }, { 6.6f, 6.2f }, { 7.4f, 6.0f }, { 7.8f, 6.2f } };
        for (int i = 0; i < 5; i++)
        {
            var pos = new Vector3(bg[i, 0], 0.8f, bg[i, 1]);
            Cyl("Bougie", pos, 0.02f, 0.12f, matCreme);
            Prim(PrimitiveType.Sphere, "Flamme", pos + new Vector3(0f, 0.14f, 0f), Vector3.one * 0.03f, matLampe);
        }

        // Cheminée en briques entre les deux fenêtres du mur nord
        M("Cheminee_briques", 6.4f, 0f, 8.5f, 8.4f, H, 8.9f, matBrique);
        M("Foyer", 6.9f, 0f, 8.47f, 7.9f, 0.85f, 8.5f, matNoir, false);
        M("Braise", 7.0f, 0.04f, 8.46f, 7.8f, 0.2f, 8.47f, matBraise, false);
        M("Foyer_cadre_h", 6.8f, 0.85f, 8.45f, 8.0f, 0.95f, 8.5f, matPierre, false);
        M("Foyer_cadre_g", 6.8f, 0f, 8.45f, 6.9f, 0.95f, 8.5f, matPierre, false);
        M("Foyer_cadre_d", 7.9f, 0f, 8.45f, 8.0f, 0.95f, 8.5f, matPierre, false);
        M("Atre", 6.3f, 0f, 8.0f, 8.5f, 0.03f, 8.5f, matPierre, false);
        M("Manteau_cheminee", 6.3f, 1.2f, 8.35f, 8.4f, 1.27f, 8.9f, matPorte);
        M("Livre_cheminee_1", 6.5f, 1.27f, 8.6f, 6.75f, 1.5f, 8.7f, livres[0], false);
        M("Livre_cheminee_2", 6.75f, 1.27f, 8.6f, 6.95f, 1.45f, 8.7f, livres[2], false);
        Cyl("Bouteille", new Vector3(7.9f, 1.27f, 8.6f), 0.04f, 0.3f, matSapin);
        LumiereSimple("Lumiere_feu", new Vector3(7.4f, 0.4f, 8.3f), new Color(1f, 0.45f, 0.15f), 1.3f, 5f);
        // Trophée de cerf au-dessus de la cheminée
        Trophee("Trophee_cerf_cheminee", new Vector3(7.4f, 1.85f, 8.5f), 180f);

        // Vitrine contre le mur du salon
        M("Vitrine", 4.0f, 0f, 3.3f, 5.6f, 1.9f, 3.8f, matPanneau);
        M("Vitrine_vitre", 4.1f, 0.5f, 3.8f, 5.5f, 1.8f, 3.82f, matVitre, false);

        // Horloge comtoise
        M("Horloge_corps", 3.72f, 0f, 8.45f, 4.22f, 2.1f, 8.88f, matPanneau);
        M("Horloge_cadran", 3.82f, 1.55f, 8.42f, 4.12f, 1.85f, 8.45f, matCadran, false);
        M("Horloge_balancier", 3.85f, 0.45f, 8.42f, 4.09f, 1.3f, 8.45f, matVitre, false);
        M("Horloge_aiguille_1", 3.965f, 1.7f, 8.41f, 3.975f, 1.82f, 8.42f, matNoir, false);
        M("Horloge_aiguille_2", 3.965f, 1.7f, 8.41f, 4.05f, 1.71f, 8.42f, matNoir, false);
    }

    static void Salon()
    {
        // Canapé contre le mur ouest, tourné vers l'est
        M("Canape_assise", 3.7f, 0f, 0.5f, 4.6f, 0.45f, 2.7f, matTissuRouge);
        M("Canape_dossier", 3.7f, 0.45f, 0.5f, 3.95f, 0.95f, 2.7f, matTissuRouge);
        M("Canape_accoudoir_s", 3.7f, 0.45f, 0.5f, 4.6f, 0.65f, 0.7f, matTissuRouge);
        M("Canape_accoudoir_n", 3.7f, 0.45f, 2.5f, 4.6f, 0.65f, 2.7f, matTissuRouge);
        // Trophée au-dessus du canapé
        Trophee("Trophee_cerf_salon", new Vector3(3.6f, 1.85f, 1.6f), 90f);

        // Peau de bête (avec la tête) et table basse
        Prim(PrimitiveType.Cylinder, "Peau_de_bete", new Vector3(5.7f, 0.01f, 1.6f), new Vector3(2.4f, 0.01f, 1.7f), matFourrure);
        Prim(PrimitiveType.Sphere, "Peau_tete", new Vector3(4.55f, 0.04f, 1.6f), new Vector3(0.38f, 0.12f, 0.3f), matFourrure);
        Table("Table_basse", 5.15f, 1.35f, 6.05f, 1.85f, 0.45f, matPorte, matPanneau);
        // Journal du 14 novembre (disparition d'un géomètre) : E pour lire
        M("Journal_salon", 5.4f, 0.45f, 1.5f, 5.8f, 0.47f, 1.8f, matCreme).AddComponent<Lisible>().id = "journal_salon";

        // Fauteuil face au canapé
        M("Fauteuil_assise", 7.0f, 0f, 1.2f, 7.8f, 0.45f, 2.0f, matTissuRouge);
        M("Fauteuil_dossier", 7.55f, 0.45f, 1.2f, 7.8f, 1.0f, 2.0f, matTissuRouge);
        M("Fauteuil_accoudoir_s", 7.0f, 0.45f, 1.2f, 7.55f, 0.65f, 1.3f, matTissuRouge);
        M("Fauteuil_accoudoir_n", 7.0f, 0.45f, 1.9f, 7.55f, 0.65f, 2.0f, matTissuRouge);

        // Bibliothèque contre le mur nord du salon
        M("Bibliotheque", 9.7f, 0f, 2.75f, 11.2f, 2.1f, 3.1f, matPanneau);
        for (int r = 0; r < 4; r++)
            for (int c = 0; c < 20; c++)
            {
                float hh = 0.22f + 0.12f * Hash(r * 30f + c);
                float x = 9.75f + c * 0.07f;
                M("Livre", x, 0.25f + r * 0.45f, 2.7f, x + 0.06f, 0.25f + r * 0.45f + hh, 2.75f,
                  livres[(int)(Hash(r * 17f + c * 3.1f) * 4f) % 4], false);
            }

        Sapin(10.1f, 1.3f);
    }

    static void Hall()
    {
        // Paillasson, banc, bottes (le mur nord du hall est maintenant à z = 4,6)
        M("Paillasson", 13.7f, 0f, 3.55f, 14.4f, 0.012f, 4.4f, matTissuRouge, false);
        // Le banc est contre le mur sud (sous la fenêtre) pour laisser le passage libre entre la porte d'entrée et le salon
        M("Banc", 12.3f, 0f, 0.12f, 13.7f, 0.45f, 0.57f, matPorte);
        // Bottes rangées à gauche de la porte en entrant (le long du mur est, côté sud), hors du passage
        M("Range_chaussures", 14.0f, 0f, 2.2f, 14.5f, 0.06f, 3.2f, matPanneau);
        M("Botte_1", 14.1f, 0.06f, 2.3f, 14.22f, 0.42f, 2.55f, matNoir, false);
        M("Botte_1_pointe", 14.1f, 0.06f, 2.15f, 14.22f, 0.18f, 2.3f, matNoir, false);
        M("Botte_2", 14.3f, 0.06f, 2.3f, 14.42f, 0.42f, 2.55f, matNoir, false);
        M("Botte_2_pointe", 14.3f, 0.06f, 2.15f, 14.42f, 0.18f, 2.3f, matNoir, false);
        M("Botte_3", 14.1f, 0.06f, 2.8f, 14.22f, 0.42f, 3.05f, matManteau, false);
        M("Botte_3_pointe", 14.1f, 0.06f, 2.65f, 14.22f, 0.18f, 2.8f, matManteau, false);
        M("Botte_4", 14.3f, 0.06f, 2.8f, 14.42f, 0.42f, 3.05f, matManteau, false);
        M("Botte_4_pointe", 14.3f, 0.06f, 2.65f, 14.42f, 0.18f, 2.8f, matManteau, false);

        // Porte-manteaux avec la tenue de chasse (manteau vert et veste orange fluo), sur le mur est, côté sud, hors du passage
        M("Planche_manteaux", 14.42f, 1.5f, 0.35f, 14.5f, 1.62f, 1.75f, matPanneau);
        M("Manteau_chasse", 14.3f, 0.6f, 0.45f, 14.42f, 1.5f, 0.9f, matManteau, false);
        M("Veste_orange", 14.3f, 0.7f, 1.1f, 14.42f, 1.4f, 1.55f, matVeste, false);

        // Panneau mural avec deux carabines (accessoires de décor)
        M("Panneau_carabines", 11.5f, 1.4f, 1.15f, 11.54f, 2.05f, 2.95f, matPanneau);
        Fusil(new Vector3(11.58f, 1.55f, 2.2f), 90f);
        Fusil(new Vector3(11.58f, 1.85f, 2.2f), 90f);
    }

    // ---------------------------------------------------------------- Accessoires
    static void Table(string n, float x0, float z0, float x1, float z1, float h, Material top, Material leg)
    {
        M(n + "_plateau", x0, h - 0.06f, z0, x1, h, z1, top);
        float l = 0.07f, i = 0.06f;
        M(n + "_pied1", x0 + i, 0f, z0 + i, x0 + i + l, h - 0.06f, z0 + i + l, leg);
        M(n + "_pied2", x1 - i - l, 0f, z0 + i, x1 - i, h - 0.06f, z0 + i + l, leg);
        M(n + "_pied3", x0 + i, 0f, z1 - i - l, x0 + i + l, h - 0.06f, z1 - i, leg);
        M(n + "_pied4", x1 - i - l, 0f, z1 - i - l, x1 - i, h - 0.06f, z1 - i, leg);
    }

    // (dx, dz) : direction vers laquelle regarde la chaise
    static void Chaise(float x, float z, float dx, float dz)
    {
        float s = 0.22f, l = 0.04f;
        M("Chaise_assise", x - s, 0.42f, z - s, x + s, 0.46f, z + s, matPorte);
        M("Chaise_pied", x - s, 0f, z - s, x - s + l, 0.42f, z - s + l, matPanneau);
        M("Chaise_pied", x + s - l, 0f, z - s, x + s, 0.42f, z - s + l, matPanneau);
        M("Chaise_pied", x - s, 0f, z + s - l, x - s + l, 0.42f, z + s, matPanneau);
        M("Chaise_pied", x + s - l, 0f, z + s - l, x + s, 0.42f, z + s, matPanneau);
        float bx = x - dx * (s - 0.02f), bz = z - dz * (s - 0.02f);
        if (Mathf.Abs(dx) > 0.5f) M("Chaise_dossier", bx - 0.02f, 0.46f, bz - s, bx + 0.02f, 0.95f, bz + s, matPanneau);
        else M("Chaise_dossier", bx - s, 0.46f, bz - 0.02f, bx + s, 0.95f, bz + 0.02f, matPanneau);
    }

    // Trophée : écusson en bois, tête de cerf et ramure. Le +Z local sort du mur.
    static void Trophee(string name, Vector3 pos, float yRot)
    {
        var g = new GameObject(name);
        g.transform.SetParent(furnG, false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
        var t = g.transform;
        LB(t, "Ecusson", new Vector3(0f, 0f, 0.02f), new Vector3(0.42f, 0.56f, 0.04f), matPanneau);
        LB(t, "Cou", new Vector3(0f, -0.02f, 0.14f), new Vector3(0.2f, 0.3f, 0.2f), matFourrure);
        LB(t, "Tete", new Vector3(0f, 0.05f, 0.3f), new Vector3(0.17f, 0.22f, 0.26f), matFourrure);
        LB(t, "Museau", new Vector3(0f, -0.02f, 0.46f), new Vector3(0.09f, 0.1f, 0.14f), matFourrure);
        LB(t, "Truffe", new Vector3(0f, -0.02f, 0.54f), new Vector3(0.05f, 0.05f, 0.03f), matNoir);
        foreach (float sd in new[] { -1f, 1f })
        {
            LB(t, "Oreille", new Vector3(sd * 0.12f, 0.18f, 0.25f), new Vector3(0.05f, 0.14f, 0.09f), matFourrure);
            LB(t, "Oeil", new Vector3(sd * 0.09f, 0.1f, 0.42f), new Vector3(0.025f, 0.025f, 0.025f), matNoir);
            Vector3 p0 = new Vector3(sd * 0.07f, 0.14f, 0.2f);
            Vector3 p1 = new Vector3(sd * 0.16f, 0.36f, 0.18f);
            Vector3 p2 = new Vector3(sd * 0.15f, 0.6f, 0.1f);
            Vector3 p3 = new Vector3(sd * 0.06f, 0.8f, 0.14f);
            Bar(t, p0, p1, 0.03f, matCorne);
            Bar(t, p1, p2, 0.03f, matCorne);
            Bar(t, p2, p3, 0.03f, matCorne);
            Bar(t, p1, new Vector3(sd * 0.14f, 0.5f, 0.42f), 0.022f, matCorne);
            Bar(t, p2, new Vector3(sd * 0.1f, 0.78f, 0.36f), 0.022f, matCorne);
            Bar(t, p1, new Vector3(sd * 0.24f, 0.5f, 0.15f), 0.022f, matCorne);
        }
    }

    // Carabine de décor, couchée le long de l'axe X local
    static void Fusil(Vector3 pos, float yRot)
    {
        var g = new GameObject("Carabine");
        g.transform.SetParent(furnG, false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
        var t = g.transform;
        Bar(t, new Vector3(-0.6f, 0f, 0f), new Vector3(0.25f, 0f, 0f), 0.022f, matMetalNoir);
        Bar(t, new Vector3(0.2f, 0f, 0f), new Vector3(0.5f, 0f, 0f), 0.045f, matMetalNoir);
        Bar(t, new Vector3(0.45f, 0f, 0f), new Vector3(0.95f, -0.06f, 0f), 0.055f, matPorte);
        Bar(t, new Vector3(-0.05f, 0.04f, 0f), new Vector3(0.3f, 0.04f, 0f), 0.03f, matMetalNoir);
    }

    // Sapin de Noël : tronc, quatre étages, étoile, guirlande lumineuse, boules, cadeaux et lumière chaude
    static void Sapin(float tx, float tz)
    {
        M("Sapin_pied", tx - 0.22f, 0f, tz - 0.22f, tx + 0.22f, 0.2f, tz + 0.22f, matTissuRouge, false);
        Cyl("Sapin_tronc", new Vector3(tx, 0.2f, tz), 0.05f, 0.6f, matPanneau);
        float[] rr = { 0.85f, 0.7f, 0.5f, 0.3f };
        float[] hh = { 0.9f, 0.8f, 0.75f, 0.7f };
        float[] yy = { 0.25f, 0.8f, 1.3f, 1.75f };
        for (int i = 0; i < 4; i++)
            Cone("Sapin_etage_" + (i + 1), new Vector3(tx, yy[i], tz), rr[i], hh[i], matSapin);
        Prim(PrimitiveType.Sphere, "Sapin_etoile", new Vector3(tx, 2.5f, tz), Vector3.one * 0.14f, matLampe);

        Material[] leds = { matLumR, matLumJ, matLumB };
        for (int k = 0; k < 36; k++)
        {
            float y = 0.45f + k / 35f * 1.85f;
            float r = Mathf.Max(0.12f, 0.8f * (1f - (y - 0.25f) / 2.3f));
            float ang = k * 2.4f;
            Prim(PrimitiveType.Sphere, "Guirlande", new Vector3(tx + Mathf.Cos(ang) * r, y, tz + Mathf.Sin(ang) * r),
                 Vector3.one * 0.05f, leds[k % 3]);
        }
        Material[] boules = { matBoule, matLaiton };
        for (int k = 0; k < 12; k++)
        {
            float y = 0.5f + (k + 0.5f) / 12f * 1.6f;
            float r = Mathf.Max(0.1f, 0.7f * (1f - (y - 0.25f) / 2.3f));
            float ang = k * 1.9f + 0.7f;
            Prim(PrimitiveType.Sphere, "Boule", new Vector3(tx + Mathf.Cos(ang) * r, y, tz + Mathf.Sin(ang) * r),
                 Vector3.one * 0.1f, boules[k % 2]);
        }

        Cadeau(tx + 1.0f, tz + 0.2f, 0.35f, 0.25f, matCadeauR);
        Cadeau(tx + 0.6f, tz - 0.8f, 0.3f, 0.3f, matCadeauV);
        Cadeau(tx - 0.9f, tz - 0.5f, 0.4f, 0.2f, matCadeauB);
        Cadeau(tx - 0.3f, tz + 1.0f, 0.3f, 0.22f, matCadeauR);
        LumiereSimple("Lumiere_sapin", new Vector3(tx, 1.4f, tz), new Color(1f, 0.8f, 0.5f), 1.0f, 4.5f);
    }

    static void Cadeau(float x, float z, float l, float h, Material m)
    {
        M("Cadeau", x - l / 2f, 0f, z - l / 2f, x + l / 2f, h, z + l / 2f, m, false);
        M("Cadeau_ruban_1", x - 0.02f, 0f, z - l / 2f - 0.003f, x + 0.02f, h + 0.003f, z + l / 2f + 0.003f, matLaiton, false);
        M("Cadeau_ruban_2", x - l / 2f - 0.003f, 0f, z - 0.02f, x + l / 2f + 0.003f, h + 0.003f, z + 0.02f, matLaiton, false);
    }

    static GameObject LumiereSimple(string n, Vector3 p, Color c, float intensity, float range)
    {
        var go = new GameObject(n);
        go.transform.SetParent(lightsG, false);
        go.transform.position = p;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return go;
    }

    // Éteint une lumière (elle reste dans la scène, désactivée, pour pouvoir la rallumer plus tard) ; l'ampoule devient noire
    static void Eteindre(GameObject go)
    {
        foreach (var l in go.GetComponentsInChildren<Light>()) l.enabled = false;
        var ampoule = go.transform.Find("Ampoule");
        if (ampoule != null)
        {
            var mr = ampoule.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = matNoir;
        }
    }

    // Boîte définie par ses deux coins (coordonnées du monde)
    static GameObject M(string n, float x0, float y0, float z0, float x1, float y1, float z1, Material m, bool col = true)
    {
        y0 += FY; y1 += FY;
        return Box(n, furnG, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f),
                   new Vector3(x1 - x0, y1 - y0, z1 - z0), m, 1f, col);
    }

    // Boîte posée en repère local d'un parent (sans collision)
    static GameObject LB(Transform parent, string n, Vector3 local, Vector3 size, Material m)
    {
        var go = Box(n, parent, parent.TransformPoint(local), size, m, 1f, false);
        go.transform.rotation = parent.rotation;
        return go;
    }

    // Barre de section carrée entre deux points locaux
    static GameObject Bar(Transform parent, Vector3 a, Vector3 b, float th, Material m)
    {
        Vector3 wa = parent.TransformPoint(a), wb = parent.TransformPoint(b);
        var go = Box("Barre", parent, (wa + wb) / 2f, new Vector3(th, th, (wb - wa).magnitude), m, 1f, false);
        go.transform.rotation = Quaternion.LookRotation(wb - wa);
        return go;
    }

    static GameObject Prim(PrimitiveType t, string n, Vector3 pos, Vector3 scale, Material m, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = n;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent != null ? parent : furnG, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        go.isStatic = true;
        return go;
    }

    // Cylindre posé par sa base
    static GameObject Cyl(string n, Vector3 basePos, float radius, float height, Material m, Transform parent = null)
    {
        return Prim(PrimitiveType.Cylinder, n, basePos + new Vector3(0f, height / 2f, 0f),
                    new Vector3(radius * 2f, height / 2f, radius * 2f), m, parent);
    }

    static GameObject Cone(string n, Vector3 basePos, float r, float h, Material m)
    {
        var go = new GameObject(n);
        go.transform.SetParent(furnG, false);
        go.transform.position = basePos;
        go.AddComponent<MeshFilter>().sharedMesh = ConeMesh(r, h, 14);
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    static Mesh ConeMesh(float r, float h, int seg)
    {
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var uv = new List<Vector2>();
        var t = new List<int>();
        for (int i = 0; i < seg; i++)
        {
            float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
            Vector3 b0 = new Vector3(Mathf.Cos(a0) * r, 0f, Mathf.Sin(a0) * r);
            Vector3 b1 = new Vector3(Mathf.Cos(a1) * r, 0f, Mathf.Sin(a1) * r);
            Vector3 ap = new Vector3(0f, h, 0f);
            Vector3 nm = Vector3.Cross(ap - b0, b1 - b0).normalized;
            int k = v.Count;
            v.Add(b0); v.Add(b1); v.Add(ap);
            n.Add(nm); n.Add(nm); n.Add(nm);
            uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f)); uv.Add(new Vector2(0.5f, 1f));
            t.Add(k); t.Add(k + 2); t.Add(k + 1);
        }
        var m = new Mesh { name = "Cone" };
        m.SetVertices(v);
        m.SetNormals(n);
        m.SetUVs(0, uv);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }

    // ================================================================== EXTÉRIEUR : JARDIN + FORÊT + LIMITE
    static void BuildOutdoors()
    {
        outG = Group("Exterieur");

        // --- Sol herbeux tout autour de la maison (4 dalles : la maison et sa cave restent libres)
        // La forêt jouable + une bande boisée interdite autour ; au-delà, les montagnes (MaisonMontagnes.cs) montent jusqu'à l'horizon
        const float e = MARGE_ZONE + 2f;
        Ground("Sol_ouest", LX0 - e, LZ0 - e, -0.1f, LZ1 + e);
        Ground("Sol_est", W + 0.1f, LZ0 - e, LX1, LZ1 + e);
        Ground("Sol_sud", -0.1f, LZ0 - e, W + 0.1f, -0.1f);
        Ground("Sol_nord", -0.1f, D + 0.1f, W + 0.1f, LZ1 + e);
        Ground("Sol_couloir", LX1, CZ0 - e, TUNNEL_X, CZ1 + e);   // le long de la route, jusqu'au pied de la falaise du tunnel

        // --- Allée de gravier depuis la porte d'entrée jusqu'à la barrière dans la forêt
        if (ALLEE_ET_VOITURE)
        {
            // Une seule route, droite et de la même largeur (6 m) du perron de la maison jusqu'au tunnel dans la montagne
            Box("Chemin_jardin", outG, new Vector3((W + 0.1f + GX1) / 2f, 0.015f, (ROUTE_Z0 + ROUTE_Z1) / 2f), new Vector3(GX1 - (W + 0.1f), 0.03f, ROUTE_Z1 - ROUTE_Z0), matRoute, 6f, false);
            // Route de neige tassée : du portail jusqu'au fond du tunnel (c'est sur son début que la voiture de papa dépose Vadim)
            float routeFin = TUNNEL_X + TUNNEL_LONG;
            Box("Route", outG, new Vector3((GX1 + routeFin) / 2f, 0.015f, (ROUTE_Z0 + ROUTE_Z1) / 2f), new Vector3(routeFin - GX1, 0.03f, ROUTE_Z1 - ROUTE_Z0), matRoute, 6f, false);
            // Aire de retournement devant le portail (demi-tour de la voiture)
            Box("Aire_retournement_sud", outG, new Vector3((AIRE_X0 + AIRE_X1) / 2f, 0.014f, (AIRE_Z0 + ROUTE_Z0) / 2f), new Vector3(AIRE_X1 - AIRE_X0, 0.028f, ROUTE_Z0 - AIRE_Z0), matRoute, 6f, false);
            Box("Aire_retournement_nord", outG, new Vector3((AIRE_X0 + AIRE_X1) / 2f, 0.014f, (ROUTE_Z1 + AIRE_Z1) / 2f), new Vector3(AIRE_X1 - AIRE_X0, 0.028f, AIRE_Z1 - ROUTE_Z1), matRoute, 6f, false);
            // Deux lanternes sur poteau pour éclairer la route et l'aire de retournement
            Box("Poteau_route_1", outG, new Vector3(33f, 1.5f, 9.4f), new Vector3(0.12f, 3.0f, 0.12f), matNoir, 1f, true);
            Lampe("Lanterne_route_1", new Vector3(33f, 3.0f, 9.1f), 1.2f, 11f, false, false, false);
            Box("Poteau_route_2", outG, new Vector3(43f, 1.5f, 7.6f), new Vector3(0.12f, 3.0f, 0.12f), matNoir, 1f, true);
            Lampe("Lanterne_route_2", new Vector3(43f, 3.0f, 7.3f), 1.2f, 11f, false, false, false);
        }
        Box("Perron", outG, new Vector3(W + 0.5f, 0.06f, 3.98f), new Vector3(0.8f, 0.12f, 1.6f), matPierre, 1f, true);
        Lampe("Lanterne_porte", new Vector3(W + 0.35f, 2.3f, 3.05f), 1.0f, 8f, false, false, false);

        // --- Clôture en bois avec portail ouvert sur l'allée
        FenceLine(true, GZ0, GX0, GX1);
        FenceLine(true, GZ1, GX0, GX1);
        FenceLine(false, GX0, GZ0, GZ1);
        FenceLine(false, GX1, GZ0, 3.1f);
        FenceLine(false, GX1, 4.9f, GZ1);
        Box("Portail_poteau_1", outG, new Vector3(GX1, 1.0f, 3.1f), new Vector3(0.2f, 2.0f, 0.2f), matPorte, 1f, true);
        Box("Portail_poteau_2", outG, new Vector3(GX1, 1.0f, 4.9f), new Vector3(0.2f, 2.0f, 0.2f), matPorte, 1f, true);
        Lampe("Lanterne_portail", new Vector3(GX1 - 0.25f, 1.9f, 3.1f), 1.0f, 7f, false, false, false);

        // --- Buissons dans le jardin
        var rng = new System.Random(2024);
        int bushes = 0, tries = 0;
        while (bushes < 16 && tries < 400)
        {
            tries++;
            float x = Mathf.Lerp(GX0 + 1f, GX1 - 1f, (float)rng.NextDouble());
            float z = Mathf.Lerp(GZ0 + 1f, GZ1 - 1f, (float)rng.NextDouble());
            bool pres = x > -2.5f && x < W + 2.5f && z > -2.5f && z < D + 2.5f;
            bool allee = x > W && Mathf.Abs(z - ALLEE_Z) < 3.6f;   // la route fait 6 m de large
            bool bucher = x > 15.5f && x < 21.5f && z > 9.5f && z < 13f;
            if (pres || allee || bucher) continue;
            float sc = 0.8f + 0.7f * (float)rng.NextDouble();
            Prim(PrimitiveType.Sphere, "Buisson", new Vector3(x, 0.35f * sc, z), new Vector3(1.2f * sc, 0.8f * sc, 1.2f * sc), matBuisson, outG);
            bushes++;
        }

        Bucher(17.0f, 10.6f);
        if (ALLEE_ET_VOITURE)
        {
            Barriere(45f, ALLEE_Z);
            Voiture3D.Build(outG, new Vector3(50.5f, 0f, ALLEE_Z), 180f, "Voiture_arrivee");   // la voiture de papa : elle arrive par la route, s'arrête devant la clôture, dépose Vadim, fait demi-tour et repart (script ArriveeMaison)
        }
        Mirador(MIRADOR_X, MIRADOR_Z);
        // Petit chemin de gravier de la route jusqu'au mirador de chasse (la cabane du chasseur), à travers la forêt
        float cm0 = AIRE_Z1 - 0.2f, cm1 = MIRADOR_Z - 0.85f;
        Box("Chemin_mirador", outG, new Vector3(MIRADOR_X, 0.016f, (cm0 + cm1) / 2f), new Vector3(1.6f, 0.03f, cm1 - cm0), matGravier, 1.5f, false);
        BuildMontagnes();       // montagnes autour de la zone, falaise et tunnel au bout de la route (MaisonMontagnes.cs)
        BuildForestZone(rng);
        BuildLimitZone();
    }

    static void Ground(string n, float x0, float z0, float x1, float z1)
    {
        Box(n, outG, new Vector3((x0 + x1) / 2f, -0.15f, (z0 + z1) / 2f), new Vector3(x1 - x0, 0.3f, z1 - z0), matNeige, 4f, true);
    }

    static void FenceLine(bool alongX, float fc, float a, float b)
    {
        float len = b - a;
        int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.6f));
        float step = len / n;
        for (int i = 0; i <= n; i++)
        {
            float s = a + i * step;
            Vector3 c = alongX ? new Vector3(s, 0.55f, fc) : new Vector3(fc, 0.55f, s);
            Box("Poteau_cloture", outG, c, new Vector3(0.12f, 1.1f, 0.12f), matPorte, 1f, true);
        }
        float[] ys = { 0.35f, 0.75f };
        foreach (float y in ys)
        {
            Vector3 c = alongX ? new Vector3((a + b) / 2f, y, fc) : new Vector3(fc, y, (a + b) / 2f);
            Vector3 sz = alongX ? new Vector3(len, 0.08f, 0.05f) : new Vector3(0.05f, 0.08f, len);
            Box("Lisse_cloture", outG, c, sz, matPorte, 1f, true);
        }
        Vector3 cs = alongX ? new Vector3((a + b) / 2f, 0.85f, fc) : new Vector3(fc, 0.85f, (a + b) / 2f);
        Vector3 ss = alongX ? new Vector3(len, 0.06f, 0.1f) : new Vector3(0.1f, 0.06f, len);
        Box("Neige_cloture", outG, cs, ss, matNeigeBlanche, 1f, false);
    }

    // Abri à bois de chauffage (décor de chasseur)
    static void Bucher(float x, float z)
    {
        float[] px = { x - 0.1f, x + 3.1f };
        float[] pz = { z - 0.2f, z + 1.2f };
        foreach (float xx in px)
            foreach (float zz in pz)
                Box("Bucher_poteau", outG, new Vector3(xx, 0.95f, zz), new Vector3(0.12f, 1.9f, 0.12f), matPorte, 1f, true);
        var toit = Box("Bucher_toit", outG, new Vector3(x + 1.5f, 1.95f, z + 0.5f), new Vector3(3.6f, 0.08f, 1.8f), matPanneau, 1f, false);
        toit.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
        var neigeBucher = Box("Neige_bucher", outG, new Vector3(x + 1.5f, 2.02f, z + 0.5f), new Vector3(3.5f, 0.08f, 1.7f), matNeigeBlanche, 1f, false);
        neigeBucher.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
        Box("Bucher_pile_collision", outG, new Vector3(x + 1.5f, 0.6f, z + 0.5f), new Vector3(2.9f, 1.2f, 0.7f), matEcorce, 1f, true);
        for (int row = 0; row < 4; row++)
            for (int k = 0; k < 10; k++)
            {
                float lx = x + 0.15f + k * 0.3f + (row % 2) * 0.1f;
                var lg = Prim(PrimitiveType.Cylinder, "Buche", new Vector3(lx, 0.15f + row * 0.3f, z + 0.5f),
                              new Vector3(0.28f, 0.45f, 0.28f), matEcorce, outG);
                lg.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }
    }

    // Barrière en bois au bout de l'allée : la forêt est interdite au-delà
    // Entrée de la forêt : deux poteaux et un panneau, mais la route reste libre
    static void Barriere(float x, float z)
    {
        Box("Portique_poteau", outG, new Vector3(x, 0.9f, z - 1.4f), new Vector3(0.18f, 1.8f, 0.18f), matPorte, 1f, true);
        Box("Portique_poteau", outG, new Vector3(x, 0.9f, z + 1.4f), new Vector3(0.18f, 1.8f, 0.18f), matPorte, 1f, true);
        Box("Portique_panneau", outG, new Vector3(x - 0.1f, 1.6f, z - 1.4f), new Vector3(0.04f, 0.4f, 0.6f), matPanneau, 1f, false);
        Box("Neige_portique", outG, new Vector3(x, 1.83f, z - 1.4f), new Vector3(0.24f, 0.06f, 0.24f), matNeigeBlanche, 1f, false);
        Box("Neige_portique", outG, new Vector3(x, 1.83f, z + 1.4f), new Vector3(0.24f, 0.06f, 0.24f), matNeigeBlanche, 1f, false);
    }

    // Mirador de chasse (affût surélevé) à l'orée de la forêt
    static void Mirador(float x, float z)
    {
        float[] o = { -0.55f, 0.55f };
        foreach (float ox in o)
            foreach (float oz in o)
                Box("Mirador_pied", outG, new Vector3(x + ox, 1.5f, z + oz), new Vector3(0.14f, 3.0f, 0.14f), matEcorce, 1f, true);
        Box("Mirador_plancher", outG, new Vector3(x, 3.04f, z), new Vector3(1.5f, 0.08f, 1.5f), matPorte, 1f, false);
        Box("Mirador_paroi_ouest", outG, new Vector3(x - 0.72f, 3.5f, z), new Vector3(0.05f, 0.9f, 1.5f), matPorte, 1f, false);
        Box("Mirador_paroi_est", outG, new Vector3(x + 0.72f, 3.5f, z), new Vector3(0.05f, 0.9f, 1.5f), matPorte, 1f, false);
        Box("Mirador_paroi_nord", outG, new Vector3(x, 3.5f, z + 0.72f), new Vector3(1.5f, 0.9f, 0.05f), matPorte, 1f, false);
        foreach (float ox in o)
            foreach (float oz in o)
                Box("Mirador_poteau_toit", outG, new Vector3(x + ox * 1.25f, 3.75f, z + oz * 1.25f), new Vector3(0.08f, 1.45f, 0.08f), matEcorce, 1f, false);
        Box("Mirador_toit", outG, new Vector3(x, 4.5f, z), new Vector3(1.9f, 0.08f, 1.9f), matPanneau, 1f, false);
        Box("Neige_mirador", outG, new Vector3(x, 4.58f, z), new Vector3(1.8f, 0.07f, 1.8f), matNeigeBlanche, 1f, false);
        Box("Mirador_echelle_g", outG, new Vector3(x - 0.25f, 1.5f, z - 0.85f), new Vector3(0.05f, 3.0f, 0.05f), matPorte, 1f, false);
        Box("Mirador_echelle_d", outG, new Vector3(x + 0.25f, 1.5f, z - 0.85f), new Vector3(0.05f, 3.0f, 0.05f), matPorte, 1f, false);
        for (int i = 0; i < 10; i++)
            Box("Mirador_barreau", outG, new Vector3(x, 0.3f + i * 0.3f, z - 0.85f), new Vector3(0.5f, 0.04f, 0.04f), matPorte, 1f, false);
    }

    // ---------------------------------------------------------------- Forêt de sapins : voir BuildForestZone dans MaisonMontagnes.cs

    // Trois cônes empilés, un seul maillage partagé par tous les sapins
    static Mesh FoliageMesh()
    {
        if (foliageMesh != null) return foliageMesh;
        float[] r = { 1.5f, 1.15f, 0.75f };
        float[] h = { 2.4f, 2.2f, 2.0f };
        float[] y = { 1.2f, 2.6f, 3.9f };
        var ci = new CombineInstance[6];
        for (int i = 0; i < 3; i++)
        {
            ci[i].mesh = ConeMesh(r[i], h[i], 9);
            ci[i].transform = Matrix4x4.Translate(new Vector3(0f, y[i], 0f));
            // calotte de neige sur la partie haute de chaque étage
            ci[3 + i].mesh = ConeMesh(r[i] * 0.62f, h[i] * 0.55f, 9);
            ci[3 + i].transform = Matrix4x4.Translate(new Vector3(0f, y[i] + h[i] * 0.45f, 0f));
        }
        var m = new Mesh { name = "Feuillage" };
        m.CombineMeshes(ci, false, true);
        foliageMesh = m;
        return m;
    }

    // ---------------------------------------------------------------- Limite d'exploration : voir BuildLimitZone dans MaisonMontagnes.cs

    static void MurInvisible(Transform parent, string n, Vector3 c, Vector3 size)
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent, false);
        go.transform.position = c;
        go.AddComponent<BoxCollider>().size = size;
    }

    // Lumière de lune : la lumière directionnelle de la scène devient faible et bleutée
    static void MoonLight()
    {
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type != LightType.Directional) continue;
            l.color = new Color(0.55f, 0.65f, 1f);
            l.intensity = 0.25f;
            l.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            l.shadows = LightShadows.Soft;
        }
    }

    // ================================================================== JOUEUR
    static void CreatePlayer()
    {
        var old = GameObject.Find("Joueur");
        if (old != null) Object.DestroyImmediate(old);

        var j = new GameObject("Joueur");
        j.transform.position = new Vector3(13.0f, 0.05f, 1.6f);   // dans le hall d'entrée, face au nord
        var cc = j.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.28f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.3f;
        cc.skinWidth = 0.03f;

        var tete = new GameObject("Tete");
        tete.transform.SetParent(j.transform, false);
        tete.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        tete.tag = "MainCamera";
        var cam = tete.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 70f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.04f, 0.06f);
        tete.AddComponent<AudioListener>();

        j.AddComponent<ChuteDeNeige>();
        j.AddComponent<InventaireUI>();
        j.AddComponent<ArriveeMaison>();   // début du jeu : arrivée au portail (décocher "Demarrer Au Portail" pour commencer dans le hall)
        var fps = j.AddComponent<SimpleFPS>();
        fps.tete = tete.transform;
        j.AddComponent<LampeDePoche>();   // F : allumer / éteindre (une fois la lampe ramassée au grenier)
        j.AddComponent<AmbianceCave>();   // la cave devient noire quand on descend
        var pas = j.AddComponent<BruitsDePas>();
        pas.seuilDalleY = -0.5f;          // cave : pierre
        pas.tuileXMax = XK;               // cuisine et arrière-cuisine : carrelage

        // Désactive les autres caméras de la scène (ex. "Main Camera" par défaut)
        foreach (var c in Camera.allCameras)
            if (c != cam) c.gameObject.SetActive(false);
    }

    // ================================================================== TEXTURES + MATÉRIAUX (procéduraux, style des captures)
    static void CreateMaterials()
    {
        // Parquet sombre
        var sol = MakeTexture("sol_parquet", 256, (u, v) =>
        {
            int row = Mathf.FloorToInt(v * 8f);
            float pv = v * 8f - row;
            float x = u * 2f + Hash(row + 1f);
            int seg = ((Mathf.FloorToInt(x) % 2) + 2) % 2;
            float fx = x - Mathf.Floor(x);
            float tone = 0.7f + 0.6f * Hash(row * 3f + seg * 7f + 5f);
            float grain = TNoise(u, v, 4f, 60f, row * 1.7f);
            float k = tone * (0.75f + 0.5f * grain);
            if (pv < 0.05f || pv > 0.97f || fx < 0.012f) k *= 0.35f;
            return new Color(0.26f * k, 0.15f * k, 0.085f * k, 1f);
        });

        // Lambris brun foncé (lames verticales)
        var lamb = MakeTexture("lambris_bois", 256, (u, v) =>
        {
            float bw = 1f / 6f;
            int b = Mathf.FloorToInt(u / bw);
            float bu = u / bw - b;
            float tone = 0.7f + 0.6f * Hash(b * 2.3f + 1f);
            float grain = TNoise(u, v, 30f, 3f, b * 1.3f);
            float k = tone * (0.7f + 0.6f * grain);
            if (bu < 0.04f || bu > 0.97f) k *= 0.3f;
            return new Color(0.22f * k, 0.12f * k, 0.07f * k, 1f);
        });

        // Papier peint beige-vert, tâché
        var pap = MakeTexture("papier_peint", 256, (u, v) =>
        {
            float stripe = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 8f));
            float k = 0.95f + 0.05f * stripe;
            float stain = TNoise(u, v, 3f, 3f, 11f);
            float fine = TNoise(u, v, 40f, 40f, 4f);
            k *= 0.78f + 0.3f * stain;
            k *= 0.95f + 0.1f * fine;
            return new Color(0.62f * k, 0.61f * k, 0.48f * k, 1f);
        });

        // Plafond jauni
        var plaf = MakeTexture("plafond_jauni", 256, (u, v) =>
        {
            float stain = TNoise(u, v, 4f, 4f, 21f);
            float fine = TNoise(u, v, 50f, 50f, 9f);
            float k = (0.68f + 0.4f * stain) * (0.95f + 0.08f * fine);
            return new Color(0.62f * k, 0.57f * k, 0.45f * k, 1f);
        });

        // Carrelage crème (cuisine)
        var car = MakeTexture("carrelage_creme", 256, (u, v) =>
        {
            float tu = u * 4f, tv = v * 4f;
            int ix = Mathf.FloorToInt(tu), iy = Mathf.FloorToInt(tv);
            float fu = tu - ix, fv = tv - iy;
            float tone = 0.85f + 0.2f * Hash(ix * 5f + iy * 11f + 3f);
            float dirt = TNoise(u, v, 5f, 5f, 7f);
            float k = tone * (0.75f + 0.35f * dirt);
            if (fu < 0.04f || fv < 0.04f) k *= 0.45f;
            return new Color(0.80f * k, 0.75f * k, 0.60f * k, 1f);
        });

        // Pierre de la cave
        var pierre = MakeTexture("pierre_cave", 256, (u, v) =>
        {
            int row = Mathf.FloorToInt(v * 4f);
            float fv = v * 4f - row;
            float x = u * 3f + (row % 2) * 0.5f;
            int col = Mathf.FloorToInt(x);
            float fx = x - Mathf.Floor(x);
            float tone = 0.7f + 0.5f * Hash(row * 4f + ((col % 3) + 3) % 3);
            float n = TNoise(u, v, 10f, 10f, 2f);
            float k = tone * (0.7f + 0.5f * n);
            if (fx < 0.03f || fv < 0.05f) k *= 0.4f;
            return new Color(0.36f * k, 0.33f * k, 0.29f * k, 1f);
        });

        matLambris = MakeMat("M_lambris", lamb, Color.white, 0.25f, 0f, null);
        matPapier = MakeMat("M_papier_peint", pap, Color.white, 0.05f, 0f, null);
        matSol = MakeMat("M_parquet", sol, Color.white, 0.3f, 0f, null);
        matCarrelage = MakeMat("M_carrelage", car, Color.white, 0.45f, 0f, null);
        matPlafond = MakeMat("M_plafond", plaf, Color.white, 0.05f, 0f, null);
        matMoulure = MakeMat("M_moulure", lamb, new Color(1f, 0.8f, 0.65f), 0.3f, 0f, null);
        matPorte = MakeMat("M_porte", lamb, new Color(1f, 0.85f, 0.7f), 0.3f, 0f, null);
        matPanneau = MakeMat("M_panneau_porte", lamb, new Color(0.8f, 0.65f, 0.5f), 0.3f, 0f, null);
        matMarche = MakeMat("M_marche", sol, new Color(1f, 0.9f, 0.8f), 0.3f, 0f, null);
        matPierre = MakeMat("M_pierre", pierre, Color.white, 0.1f, 0f, null);
        matLaiton = MakeMat("M_laiton", null, new Color(0.75f, 0.58f, 0.25f), 0.6f, 0.8f, null);
        matVitre = MakeGlass("M_vitre");
        matLampe = MakeMat("M_lampe", null, new Color(1f, 0.85f, 0.55f), 0.5f, 0f, new Color(1.6f, 1.2f, 0.6f));

        // Briques de la cheminée
        var brique = MakeTexture("brique_cheminee", 256, (u, v) =>
        {
            int row = Mathf.FloorToInt(v * 8f);
            float fv = v * 8f - row;
            float x = u * 4f + (row % 2) * 0.5f;
            int col = Mathf.FloorToInt(x);
            float fx = x - Mathf.Floor(x);
            float tone = 0.65f + 0.6f * Hash(row * 5f + (((col % 4) + 4) % 4) * 1.7f);
            float n = TNoise(u, v, 12f, 12f, 5f);
            float k = tone * (0.75f + 0.4f * n);
            if (fx < 0.06f || fv < 0.1f) return new Color(0.3f, 0.27f, 0.23f, 1f);
            return new Color(0.42f * k, 0.16f * k, 0.1f * k, 1f);
        });
        matBrique = MakeMat("M_brique", brique, Color.white, 0.1f, 0f, null);
        matCorne = MakeMat("M_corne", null, new Color(0.78f, 0.7f, 0.55f), 0.3f, 0f, null);
        matFourrure = MakeMat("M_fourrure", null, new Color(0.33f, 0.2f, 0.11f), 0.05f, 0f, null);
        matTissuRouge = MakeMat("M_tissu_rouge", null, new Color(0.38f, 0.07f, 0.07f), 0.1f, 0f, null);
        matNoir = MakeMat("M_noir", null, new Color(0.04f, 0.04f, 0.045f), 0.3f, 0f, null);
        matMetalNoir = MakeMat("M_metal_noir", null, new Color(0.07f, 0.07f, 0.08f), 0.6f, 0.7f, null);
        matInox = MakeMat("M_inox", null, new Color(0.55f, 0.55f, 0.58f), 0.6f, 0.8f, null);
        matCreme = MakeMat("M_creme", null, new Color(0.8f, 0.74f, 0.56f), 0.45f, 0f, null);
        matCuisiniere = MakeMat("M_cuisiniere", null, new Color(0.28f, 0.28f, 0.3f), 0.4f, 0.3f, null);
        matSapin = MakeMat("M_sapin", null, new Color(0.04f, 0.22f, 0.08f), 0.1f, 0f, null);
        matBoule = MakeMat("M_boule", null, new Color(0.7f, 0.05f, 0.05f), 0.8f, 0.3f, null);
        matCadeauR = MakeMat("M_cadeau_rouge", null, new Color(0.6f, 0.05f, 0.07f), 0.3f, 0f, null);
        matCadeauV = MakeMat("M_cadeau_vert", null, new Color(0.05f, 0.35f, 0.15f), 0.3f, 0f, null);
        matCadeauB = MakeMat("M_cadeau_bleu", null, new Color(0.1f, 0.2f, 0.55f), 0.3f, 0f, null);
        matLumR = MakeMat("M_led_rouge", null, new Color(0.8f, 0.1f, 0.05f), 0.5f, 0f, new Color(1.8f, 0.2f, 0.1f));
        matLumJ = MakeMat("M_led_jaune", null, new Color(0.9f, 0.7f, 0.2f), 0.5f, 0f, new Color(1.8f, 1.3f, 0.4f));
        matLumB = MakeMat("M_led_bleu", null, new Color(0.2f, 0.4f, 0.9f), 0.5f, 0f, new Color(0.3f, 0.6f, 2f));
        matBraise = MakeMat("M_braise", null, new Color(0.9f, 0.25f, 0.05f), 0.2f, 0f, new Color(2.2f, 0.7f, 0.2f));
        matCadran = MakeMat("M_cadran", null, new Color(0.75f, 0.7f, 0.55f), 0.3f, 0f, null);
        matPostit = MakeMat("M_postit", null, new Color(0.9f, 0.8f, 0.3f), 0.1f, 0f, null);
        matVeste = MakeMat("M_veste_orange", null, new Color(0.9f, 0.38f, 0.05f), 0.1f, 0f, null);
        matManteau = MakeMat("M_manteau_vert", null, new Color(0.14f, 0.2f, 0.1f), 0.1f, 0f, null);
        matSac = MakeMat("M_sac_toile", null, new Color(0.3f, 0.26f, 0.15f), 0.05f, 0f, null);
        var herbe = MakeTexture("herbe_nuit", 256, (u, v) =>
        {
            float n1 = TNoise(u, v, 6f, 6f, 3f), n2 = TNoise(u, v, 40f, 40f, 8f);
            float k = (0.6f + 0.7f * n1) * (0.85f + 0.3f * n2);
            return new Color(0.10f * k, 0.19f * k, 0.07f * k, 1f);
        });
        var gravier = MakeTexture("gravier", 256, (u, v) =>
        {
            float n = TNoise(u, v, 60f, 60f, 1f);
            float k = 0.6f + 0.9f * n;
            return new Color(0.36f * k, 0.32f * k, 0.27f * k, 1f);
        });
        var ecorce = MakeTexture("ecorce", 256, (u, v) =>
        {
            float n = TNoise(u, v, 30f, 3f, 5f);
            float k = 0.6f + 0.8f * n;
            return new Color(0.16f * k, 0.10f * k, 0.07f * k, 1f);
        });
        matHerbe = MakeMat("M_herbe", herbe, Color.white, 0.05f, 0f, null);
        matGravier = MakeMat("M_gravier", gravier, Color.white, 0.05f, 0f, null);
        // Route de neige tassée avec deux ornières (traces de pneus) : une répétition = 6 m = la largeur de la route
        var routeTex = MakeTexture("route_neige_tassee", 256, (u, v) =>
        {
            float n = TNoise(u, v, 30f, 30f, 2f);
            float k = 0.55f + 0.5f * n;
            float orn = Mathf.Exp(-Mathf.Pow((v - 0.35f) / 0.06f, 2f)) + Mathf.Exp(-Mathf.Pow((v - 0.65f) / 0.06f, 2f));
            k *= 1f - 0.4f * orn;
            return new Color(0.46f * k, 0.46f * k, 0.50f * k, 1f);
        });
        matRoute = MakeMat("M_route", routeTex, Color.white, 0.1f, 0f, null);
        matEcorce = MakeMat("M_ecorce", ecorce, Color.white, 0.05f, 0f, null);
        matPinForet = MakeMat("M_pin_foret", null, new Color(0.03f, 0.15f, 0.06f), 0.05f, 0f, null);
        var chalet = MakeTexture("bois_chalet", 256, (u, v) =>
        {
            int row = Mathf.FloorToInt(v * 10f);
            float pv = v * 10f - row;
            float tone = 0.6f + 0.7f * Hash(row * 3.7f + 1f);
            float grey = Hash(row * 7.1f + 3f);
            float grain = TNoise(u, v, 3f, 60f, row * 0.9f);
            float k = tone * (0.7f + 0.5f * grain);
            Color c = Color.Lerp(new Color(0.30f, 0.20f, 0.12f), new Color(0.42f, 0.38f, 0.33f), grey * 0.7f) * k;
            if (pv < 0.06f) c *= 0.3f;
            if (Mathf.Repeat(u * 3f + Hash(row) * 3f, 1f) < 0.012f) c *= 0.4f;
            c.a = 1f;
            return c;
        });
        var bard = MakeTexture("bardeaux", 256, (u, v) =>
        {
            int row = Mathf.FloorToInt(v * 8f);
            float pv = v * 8f - row;
            float x = u * 6f + (row % 2) * 0.5f;
            float fx = x - Mathf.Floor(x);
            int col = Mathf.FloorToInt(x);
            float tone = 0.55f + 0.7f * Hash(row * 5f + (((col % 6) + 6) % 6) * 1.3f);
            float n = TNoise(u, v, 10f, 10f, 6f);
            Color c = new Color(0.22f, 0.15f, 0.11f) * (tone * (0.7f + 0.5f * n));
            if (fx < 0.04f || pv < 0.1f) c *= 0.35f;
            c.a = 1f;
            return c;
        });
        var neige = MakeTexture("neige", 256, (u, v) =>
        {
            float n1 = TNoise(u, v, 5f, 5f, 12f), n2 = TNoise(u, v, 60f, 60f, 3f);
            float k = (0.88f + 0.12f * n1) * (0.96f + 0.08f * n2);
            return new Color(0.80f * k, 0.85f * k, 0.95f * k, 1f);
        });
        matNeige = MakeMat("M_neige_sol", neige, Color.white, 0.25f, 0f, null);
        matNeigeBlanche = MakeMat("M_neige", null, new Color(0.9f, 0.94f, 1f), 0.3f, 0f, null);
        matLune = MakeMat("M_lune", null, new Color(0.5f, 0.6f, 0.9f), 0.5f, 0f, new Color(0.5f, 0.7f, 1.5f));
        matChalet = MakeMat("M_bois_chalet", chalet, Color.white, 0.05f, 0f, null);
        matBardeau = MakeMat("M_bardeaux", bard, Color.white, 0.05f, 0f, null);
        matSang = MakeMat("M_sang", null, new Color(0.23f, 0.02f, 0.02f), 0.5f, 0f, null);
        matBuisson = MakeMat("M_buisson", null, new Color(0.05f, 0.2f, 0.07f), 0.05f, 0f, null);
        livres = new Material[]
        {
            MakeMat("M_livre_1", null, new Color(0.4f, 0.1f, 0.08f), 0.2f, 0f, null),
            MakeMat("M_livre_2", null, new Color(0.1f, 0.2f, 0.3f), 0.2f, 0f, null),
            MakeMat("M_livre_3", null, new Color(0.25f, 0.3f, 0.1f), 0.2f, 0f, null),
            MakeMat("M_livre_4", null, new Color(0.5f, 0.4f, 0.2f), 0.2f, 0f, null)
        };
    }

    static float Hash(float n)
    {
        return Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.5453f, 1f);
    }

    // Bruit de Perlin qui se répète (la texture est sans raccord visible)
    static float TNoise(float u, float v, float fu, float fv, float seed)
    {
        float a = Mathf.PerlinNoise(u * fu + seed, v * fv + seed);
        float b = Mathf.PerlinNoise((u - 1f) * fu + seed, v * fv + seed);
        float c = Mathf.PerlinNoise(u * fu + seed, (v - 1f) * fv + seed);
        float d = Mathf.PerlinNoise((u - 1f) * fu + seed, (v - 1f) * fv + seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
    }

    static Texture2D MakeTexture(string name, int size, System.Func<float, float, Color> f)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = f((x + 0.5f) / size, (y + 0.5f) / size);
        t.SetPixels(px);
        t.Apply();
        string path = DIR + "/Textures/" + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // Verre transparent (URP, HDRP ou Standard)
    static Material MakeGlass(string name)
    {
        var m = new Material(FindLit());
        m.name = name;
        m.color = new Color(0.6f, 0.72f, 0.85f, 0.14f);
        if (m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetShaderPassEnabled("ShadowCaster", false);
        }
        else if (m.HasProperty("_Mode"))
        {
            m.SetFloat("_Mode", 3f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_ALPHABLEND_ON");
        }
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.95f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.95f);
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        string path = DIR + "/Materials/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Shader FindLit()
    {
        var s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("HDRP/Lit");
        if (s == null) s = Shader.Find("Standard");
        return s;
    }

    static Material MakeMat(string name, Texture2D tex, Color tint, float smooth, float metal, Color? emission)
    {
        var m = new Material(FindLit());
        m.name = name;
        if (tex != null) m.mainTexture = tex;
        m.color = tint;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        string path = DIR + "/Materials/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // ================================================================== OUTILS GÉOMÉTRIQUES
    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static Transform Group(string n)
    {
        var g = new GameObject(n);
        g.transform.SetParent(root, false);
        return g.transform;
    }

    // Dalle horizontale (sol / plafond), coordonnées du plan
    static void Slab(Transform p, string n, float x0, float z0, float x1, float z1, float y0, float y1, Material m)
    {
        Box(n, p, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f),
            new Vector3(x1 - x0, y1 - y0, z1 - z0), m, 2f, true);
    }

    // Boîte alignée sur un mur : s0..s1 le long du mur (X si alongX sinon Z), fc = position fixe de l'axe perpendiculaire
    static GameObject WBox(Transform p, string n, bool alongX, float fc, float s0, float s1, float y0, float y1,
                           float th, Material m, float tile, bool col, float off)
    {
        y0 += YB; y1 += YB;
        float len = s1 - s0, h = y1 - y0;
        Vector3 c, s;
        if (alongX) { c = new Vector3((s0 + s1) / 2f, (y0 + y1) / 2f, fc + off); s = new Vector3(len, h, th); }
        else { c = new Vector3(fc + off, (y0 + y1) / 2f, (s0 + s1) / 2f); s = new Vector3(th, h, len); }
        return Box(n, p, c, s, m, tile, col);
    }

    static GameObject Box(string name, Transform parent, Vector3 c, Vector3 s, Material m, float tile, bool col)
    {
        var go = new GameObject(name);
        go.transform.position = c;
        go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(s, tile);
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        if (col) go.AddComponent<BoxCollider>().size = s;
        go.transform.SetParent(parent, true);
        go.isStatic = true;
        return go;
    }

    // Cube dont les UV suivent les dimensions réelles (tile = mètres par répétition de texture)
    static Mesh BoxMesh(Vector3 s, float tile)
    {
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var n = new List<Vector3>();
        var t = new List<int>();
        Vector3 h = s * 0.5f;
        Face(v, uv, n, t, new Vector3(h.x, 0, 0), Vector3.right, new Vector3(0, 0, s.z), new Vector3(0, s.y, 0), true, tile);
        Face(v, uv, n, t, new Vector3(-h.x, 0, 0), Vector3.left, new Vector3(0, 0, s.z), new Vector3(0, s.y, 0), false, tile);
        Face(v, uv, n, t, new Vector3(0, h.y, 0), Vector3.up, new Vector3(s.x, 0, 0), new Vector3(0, 0, s.z), true, tile);
        Face(v, uv, n, t, new Vector3(0, -h.y, 0), Vector3.down, new Vector3(s.x, 0, 0), new Vector3(0, 0, s.z), false, tile);
        Face(v, uv, n, t, new Vector3(0, 0, h.z), Vector3.forward, new Vector3(s.x, 0, 0), new Vector3(0, s.y, 0), false, tile);
        Face(v, uv, n, t, new Vector3(0, 0, -h.z), Vector3.back, new Vector3(s.x, 0, 0), new Vector3(0, s.y, 0), true, tile);
        var m = new Mesh { name = "Box" };
        m.SetVertices(v);
        m.SetNormals(n);
        m.SetUVs(0, uv);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }

    static void Face(List<Vector3> v, List<Vector2> uv, List<Vector3> n, List<int> t,
                     Vector3 c, Vector3 nrm, Vector3 u, Vector3 w, bool flip, float tile)
    {
        int i = v.Count;
        v.Add(c - u * 0.5f - w * 0.5f);
        v.Add(c + u * 0.5f - w * 0.5f);
        v.Add(c + u * 0.5f + w * 0.5f);
        v.Add(c - u * 0.5f + w * 0.5f);
        float su = u.magnitude / tile, sv = w.magnitude / tile;
        uv.Add(new Vector2(0f, 0f));
        uv.Add(new Vector2(su, 0f));
        uv.Add(new Vector2(su, sv));
        uv.Add(new Vector2(0f, sv));
        for (int k = 0; k < 4; k++) n.Add(nrm);
        if (!flip) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
        else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
    }
}
