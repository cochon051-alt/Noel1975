using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu Maison > 6f : corde, graffiti, code + cadenas sur la porte interdite, statue « poupée russe » et corps sous la bâche.
/// À lancer dans la scène « Maison ». Sans danger si on le relance ; à relancer après une régénération de la maison.
/// </summary>
public static class CaveSecrets
{
    const string CODE = "1411";                 // 14 novembre : le jour de la disparition (graffiti ET clavier)
    const string DIR = "Assets/Maison";
    const string DIR_MAT = DIR + "/Materials";

    [MenuItem("Maison/6f. Cave : corde, code, cadenas, statue et corps", false, 85)]
    public static void Installer()
    {
        var porteGO = GameObject.Find("Porte_interdite");
        var tonneaux = GameObject.Find("Tonneaux");
        var fauteuil = GameObject.Find("Fauteuil_a_bascule");
        var armoire = GameObject.Find("Secret_etagere");
        if (porteGO == null || tonneaux == null || fauteuil == null || armoire == null ||
            porteGO.GetComponent<Porte>() == null || tonneaux.GetComponent<Deplacable>() == null)
        {
            Debug.LogError("Cave : objets de la cave introuvables. Ouvre la scène « Maison », puis relance ce menu.");
            return;
        }
        float cy = fauteuil.transform.position.y;     // sol de la cave

        // Nettoyage d'une installation précédente
        GameObject ancien;
        while ((ancien = GameObject.Find("Cave_secrets")) != null) Object.DestroyImmediate(ancien);
        foreach (var n in new[] { "Porte_interdite_secrets", "Corde_nouee" })
            foreach (var parent in new[] { porteGO.transform, tonneaux.transform })
            {
                var t = parent.Find(n);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }
        // Les bois de cerf laissent la place à la corde ; l'ancien faux cadenas disparaît
        var bois = GameObject.Find("Bois_de_cerf");
        if (bois != null) bois.SetActive(false);
        var vieux = porteGO.transform.Find("Cadenas");
        if (vieux != null) vieux.gameObject.SetActive(false);

        var groupe = new GameObject("Cave_secrets").transform;
        Corde(groupe, tonneaux, cy);
        Graffiti(groupe, armoire);
        VerrouillerPorte(porteGO, cy);
        Statue(groupe, cy);
        PieceInterdite(groupe, cy);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Cave installée. Enregistre la scène (Ctrl+S), puis Play.");
    }

    // ------------------------------------------------------------------ corde
    static void Corde(Transform groupe, GameObject tonneaux, float cy)
    {
        var chanvre = Mat("M_corde", new Color(0.62f, 0.49f, 0.28f), 0.05f, 0f);
        // une caisse en bois lève la corde à hauteur de main
        var bois = Mat("M_caisse_cave", new Color(0.36f, 0.25f, 0.14f), 0.1f, 0f);
        var caisse = Vide(groupe, "Caisse_corde", new Vector3(4.8f, cy, 8.45f));
        Cube(caisse, new Vector3(0f, 0.2f, 0f), new Vector3(0.5f, 0.4f, 0.5f), bois, true).AddComponent<BoxCollider>();
        Cube(caisse, new Vector3(0f, 0.41f, 0f), new Vector3(0.54f, 0.03f, 0.54f), bois, true);
        var corde = Vide(groupe, "Corde", new Vector3(4.8f, cy + 0.425f, 8.45f));
        for (int i = 0; i < 5; i++)
            Anneau(corde, new Vector3((i % 2) * 0.015f, 0.025f + i * 0.032f, 0f), 0.21f - (i % 3) * 0.012f, 0.018f, chanvre);
        Cyl(corde, new Vector3(0.28f, 0.02f, -0.12f), 0.018f, 0.22f, chanvre, Quaternion.Euler(90f, 50f, 0f));
        Zone(corde.gameObject, new Vector3(0f, 0.12f, 0f), new Vector3(0.6f, 0.28f, 0.6f));
        var r = corde.gameObject.AddComponent<Ramassable>();
        r.nom = "Corde";
        r.couleur = new Color(0.76f, 0.62f, 0.38f);

        var nouee = Vide(tonneaux.transform, "Corde_nouee", tonneaux.transform.position);
        foreach (Transform t in tonneaux.transform)
        {
            if (t.name != "Tonneau") continue;
            var a = Vide(nouee, "Tour", t.position);
            Anneau(a, new Vector3(0f, 0.12f, 0f), 0.345f, 0.016f, chanvre);
            Anneau(a, new Vector3(0f, 0.155f, 0f), 0.345f, 0.016f, chanvre);
        }
        nouee.gameObject.SetActive(false);
        var d = tonneaux.GetComponent<Deplacable>();
        d.objetRequis = "Corde";
        d.attache = nouee.gameObject;
        EditorUtility.SetDirty(d);
    }

    // ------------------------------------------------------------------ graffiti sur l'armoire de la pièce sous la trappe
    // Chaque chiffre : des traits dans une grille de 1 de large sur 2 de haut (x1,y1,x2,y2, ...)
    static readonly float[][] CHIFFRES =
    {
        new float[] { 0,0,1,0, 1,0,1,2, 1,2,0,2, 0,2,0,0 },
        new float[] { 0.1f,1.4f,0.6f,2, 0.6f,2,0.6f,0 },
        new float[] { 0,1.6f,0.3f,2, 0.3f,2,1,1.7f, 1,1.7f,0,0, 0,0,1,0 },
        new float[] { 0,2,1,2, 1,2,0.4f,1.1f, 0.4f,1.1f,1,0.6f, 1,0.6f,0,0 },
        new float[] { 0.75f,0,0.75f,2, 0.75f,2,0,0.7f, 0,0.7f,1,0.7f },
        new float[] { 1,2,0,2, 0,2,0,1.1f, 0,1.1f,1,0.9f, 1,0.9f,1,0.2f, 1,0.2f,0,0 },
        new float[] { 1,2,0,1, 0,1,0,0, 0,0,1,0, 1,0,1,1, 1,1,0,1 },
        new float[] { 0,2,1,2, 1,2,0.3f,0 },
        new float[] { 0,0,1,0, 1,0,1,2, 1,2,0,2, 0,2,0,0, 0,1,1,1 },
        new float[] { 1,1,0,1, 0,1,0,2, 0,2,1,2, 1,2,1,1, 1,1,0.2f,0 },
    };

    static void Graffiti(Transform groupe, GameObject armoire)
    {
        var peinture = Mat("M_graffiti", new Color(0.86f, 0.84f, 0.76f), 0.1f, 0f);
        var g = Vide(groupe, "Graffiti_code", Vector3.zero);
        var b = armoire.GetComponent<Renderer>().bounds;
        float x = b.min.x - 0.004f;                       // face tournée vers la pièce (ouest)
        const float l = 0.15f, pas = 0.22f;
        float gauche = b.center.z + (pas * 3f + l) / 2f;  // vu de face, on lit vers les z décroissants
        for (int c = 0; c < CODE.Length; c++)
        {
            float[] s = CHIFFRES[CODE[c] - '0'];
            float penche = (c % 2 == 0 ? 0.02f : -0.025f);
            float bas = b.min.y + 0.82f + penche;
            for (int i = 0; i < s.Length; i += 4)
            {
                var p = new Vector3(x, bas + s[i + 1] * l, gauche - c * pas - s[i] * l);
                var q = new Vector3(x, bas + s[i + 3] * l, gauche - c * pas - s[i + 2] * l);
                var trait = Cube(g, p, Vector3.one, peinture);
                trait.transform.position = (p + q) / 2f;
                trait.transform.rotation = Quaternion.LookRotation(q - p, Vector3.right);
                trait.transform.localScale = new Vector3(0.026f, 0.004f, (q - p).magnitude + 0.016f);
            }
            // coulure de peinture
            Cube(g, new Vector3(x, bas - 0.04f - c * 0.008f, gauche - c * pas - 0.6f * l), new Vector3(0.004f, 0.08f + c * 0.016f, 0.008f), peinture);
        }
    }

    // ------------------------------------------------------------------ porte interdite : clavier + cadenas
    static void VerrouillerPorte(GameObject porteGO, float cy)
    {
        var porte = porteGO.GetComponent<Porte>();
        porte.verrouillee = true;
        porte.cleRequise = "";
        porte.messageVerrouille = "Il faut le code et la clé du cadenas.";
        var verrou = porteGO.GetComponent<VerrouDouble>();
        if (verrou == null) verrou = porteGO.AddComponent<VerrouDouble>();
        verrou.porte = porte;
        verrou.codeOk = verrou.cadenasOk = false;
        EditorUtility.SetDirty(porte);
        EditorUtility.SetDirty(verrou);

        var metal = Mat("M_code_boitier", new Color(0.18f, 0.18f, 0.2f), 0.4f, 0.7f);
        var touche = Mat("M_code_touche", new Color(0.8f, 0.76f, 0.62f), 0.3f, 0f);
        var laiton = Mat("M_cadenas_laiton", new Color(0.75f, 0.57f, 0.2f), 0.55f, 0.85f);
        var noir = Mat("M_cadenas_trou", new Color(0.03f, 0.03f, 0.03f), 0.1f, 0f);
        var rouge = Mat("M_code_voyant", new Color(0.8f, 0.08f, 0.05f), 0.5f, 0f);

        var g = Vide(porteGO.transform, "Porte_interdite_secrets", porteGO.transform.position);

        var clavier = Vide(g, "Clavier_code", new Vector3(11.635f, cy + 1.18f, 4.93f));
        Cube(clavier, Vector3.zero, new Vector3(0.05f, 0.2f, 0.13f), metal, true);
        Cube(clavier, new Vector3(-0.027f, 0.075f, 0f), new Vector3(0.006f, 0.022f, 0.08f), rouge, true);
        for (int i = 0; i < 12; i++)
            Cube(clavier, new Vector3(-0.027f, 0.035f - (i / 3) * 0.037f, 0.034f - (i % 3) * 0.034f), new Vector3(0.008f, 0.026f, 0.024f), touche, true);
        Zone(clavier.gameObject, new Vector3(-0.02f, 0f, 0f), new Vector3(0.08f, 0.22f, 0.16f));
        var cc = clavier.gameObject.AddComponent<ClavierCode>();
        cc.code = CODE;
        cc.verrou = verrou;

        var cad = Vide(g, "Cadenas_porte", new Vector3(11.60f, cy + 0.94f, 4.64f));
        Cube(cad, Vector3.zero, new Vector3(0.05f, 0.11f, 0.13f), laiton, true);
        Cube(cad, new Vector3(0f, 0.085f, 0.04f), new Vector3(0.022f, 0.07f, 0.022f), metal, true);
        Cube(cad, new Vector3(0f, 0.085f, -0.04f), new Vector3(0.022f, 0.07f, 0.022f), metal, true);
        Cube(cad, new Vector3(0f, 0.125f, 0f), new Vector3(0.022f, 0.022f, 0.102f), metal, true);
        Cube(cad, new Vector3(-0.027f, -0.01f, 0f), new Vector3(0.006f, 0.035f, 0.016f), noir, true);
        Zone(cad.gameObject, new Vector3(-0.02f, 0.03f, 0f), new Vector3(0.09f, 0.2f, 0.16f));
        cad.gameObject.AddComponent<CadenasPorte>().verrou = verrou;
    }

    // ------------------------------------------------------------------ statue « poupée russe » (cave, entre l'établi et la chaudière)
    static void Statue(Transform groupe, float cy)
    {
        var platre = Mat("M_statue_platre", new Color(0.66f, 0.64f, 0.58f), 0.15f, 0f);
        var ombre = Mat("M_statue_ombre", new Color(0.2f, 0.19f, 0.17f), 0.1f, 0f);
        var pierre = Mat("M_statue_socle", new Color(0.27f, 0.26f, 0.25f), 0.1f, 0f);
        var laiton = Mat("M_cadenas_laiton", new Color(0.75f, 0.57f, 0.2f), 0.55f, 0.85f);

        var st = Vide(groupe, "Statue", new Vector3(9.57f, cy, 8.0f));   // avant = -Z (vers la pièce)
        Cube(st, new Vector3(0f, 0.45f, 0f), new Vector3(0.3f, 0.9f, 0.3f), pierre, true).AddComponent<BoxCollider>();
        Cube(st, new Vector3(0f, 0.92f, 0f), new Vector3(0.4f, 0.04f, 0.36f), pierre, true);
        Cube(st, new Vector3(0f, 1.01f, 0f), new Vector3(0.34f, 0.14f, 0.18f), platre, true);
        Cube(st, new Vector3(0f, 1.11f, 0f), new Vector3(0.1f, 0.06f, 0.1f), platre, true);

        float[] d = { 0.28f, 0.20f, 0.13f };
        var tetes = new Transform[3];
        var depots = new Vector3[3];
        float[] xs = { -0.28f, 0.26f, 0.02f };
        for (int i = 0; i < 3; i++)
        {
            var t = Vide(st, "Tete_" + (i + 1), Vector3.zero);
            t.localPosition = new Vector3(0f, 1.14f + d[i] / 2f, 0f);
            Boule(t, Vector3.zero, Vector3.one * d[i], platre);
            Cube(t, new Vector3(0f, -d[i] * 0.04f, -d[i] * 0.5f), new Vector3(d[i] * 0.1f, d[i] * 0.2f, d[i] * 0.1f), platre, true);
            for (int c = -1; c <= 1; c += 2)
                Boule(t, new Vector3(c * d[i] * 0.17f, d[i] * 0.1f, -d[i] * 0.45f), Vector3.one * d[i] * 0.09f, ombre);
            Cube(t, new Vector3(0f, -d[i] * 0.22f, -d[i] * 0.44f), new Vector3(d[i] * 0.26f, d[i] * 0.035f, d[i] * 0.04f), ombre, true);
            tetes[i] = t;
            depots[i] = new Vector3(xs[i], d[i] / 2f, -0.34f - (i == 2 ? 0.14f : 0f));   // posées au sol devant le socle
        }

        var cle = Vide(st, "Cle_du_cadenas", Vector3.zero);
        cle.localPosition = new Vector3(0f, 1.17f, 0f);
        Cube(st, new Vector3(0f, 1.152f, 0f), new Vector3(0.012f, 0.026f, 0.012f), pierre, true);
        Anneau(cle, new Vector3(-0.025f, 0f, 0f), 0.016f, 0.005f, laiton);
        Cube(cle, new Vector3(0.015f, 0f, 0f), new Vector3(0.055f, 0.01f, 0.01f), laiton, true);
        Cube(cle, new Vector3(0.035f, 0f, -0.012f), new Vector3(0.008f, 0.008f, 0.018f), laiton, true);
        var zoneCle = Zone(cle.gameObject, new Vector3(0f, 0.02f, 0f), new Vector3(0.12f, 0.08f, 0.1f));
        var r = cle.gameObject.AddComponent<Ramassable>();
        r.nom = "Clé du cadenas";
        r.couleur = new Color(0.75f, 0.57f, 0.2f);

        var zone = Zone(st.gameObject, new Vector3(0f, 1.28f, 0f), new Vector3(0.32f, 0.3f, 0.32f));
        var p = st.gameObject.AddComponent<TetePoupee>();
        p.tetes = tetes;
        p.depots = depots;
        p.cle = zoneCle;
    }

    // ------------------------------------------------------------------ pièce interdite : le corps et les affaires du géomètre
    static void PieceInterdite(Transform groupe, float cy)
    {
        var bache = Mat("M_bache", new Color(0.17f, 0.23f, 0.2f), 0.4f, 0f);
        var sang = Mat("M_bache_sang", new Color(0.2f, 0.02f, 0.02f), 0.8f, 0f);
        var cuir = Mat("M_botte", new Color(0.09f, 0.06f, 0.04f), 0.3f, 0f);
        var bois = Mat("M_geo_bois", new Color(0.42f, 0.28f, 0.14f), 0.2f, 0f);
        var blanc = Mat("M_geo_blanc", new Color(0.8f, 0.78f, 0.72f), 0.2f, 0f);
        var rouge = Mat("M_geo_rouge", new Color(0.6f, 0.07f, 0.05f), 0.2f, 0f);
        var laiton = Mat("M_cadenas_laiton", new Color(0.75f, 0.57f, 0.2f), 0.55f, 0.85f);
        var fourrure = Mat("M_chapka", new Color(0.2f, 0.14f, 0.09f), 0.05f, 0f);
        var noir = Mat("M_cadenas_trou", new Color(0.03f, 0.03f, 0.03f), 0.1f, 0f);
        var g = Vide(groupe, "Piece_interdite_decor", Vector3.zero);

        // La bâche épouse la forme d'un corps couché le long du mur sud (tête vers l'est)
        var corps = Vide(g, "Corps_sous_bache", new Vector3(13.15f, cy + 0.008f, 3.8f));
        var go = new GameObject("Bache");
        go.transform.SetParent(corps, false);
        var mesh = MeshBache();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = bache;
        Zone(corps.gameObject, new Vector3(0f, 0.17f, 0f), new Vector3(1.9f, 0.34f, 0.75f));
        corps.gameObject.AddComponent<BacheCorps>();
        for (int c = -1; c <= 1; c += 2)       // les bottes dépassent
        {
            Cube(corps, new Vector3(-0.98f, 0.07f, c * 0.09f), new Vector3(0.12f, 0.13f, 0.11f), cuir, true);
            Cube(corps, new Vector3(-1.03f, 0.13f, c * 0.09f), new Vector3(0.07f, 0.1f, 0.12f), cuir, true);
        }
        Boule(g, new Vector3(13.75f, cy + 0.006f, 4.1f), new Vector3(0.5f, 0.005f, 0.32f), sang);
        Boule(g, new Vector3(13.45f, cy + 0.006f, 4.22f), new Vector3(0.18f, 0.005f, 0.14f), sang);

        // Ses affaires : jalon rouge et blanc, trépied de géomètre, chapka, lunettes
        var jalon = Vide(g, "Jalon", new Vector3(14.4f, cy, 3.55f));
        jalon.localRotation = Quaternion.Euler(0f, 0f, 8f);
        for (int i = 0; i < 6; i++)
            Cyl(jalon, new Vector3(0f, 0.12f + i * 0.24f, 0f), 0.018f, 0.24f, i % 2 == 0 ? rouge : blanc, Quaternion.identity);
        var sommet = new Vector3(14.2f, cy + 0.85f, 5.55f);
        for (int i = 0; i < 3; i++)
        {
            var pied = new Vector3(sommet.x + Mathf.Cos(i * 2.094f) * 0.25f, cy, sommet.z + Mathf.Sin(i * 2.094f) * 0.25f);
            var m = Cyl(g, Vector3.zero, 0.018f, (sommet - pied).magnitude, bois, Quaternion.FromToRotation(Vector3.up, sommet - pied));
            m.transform.position = (sommet + pied) / 2f;
        }
        Cube(g, sommet + new Vector3(0f, 0.06f, 0f), new Vector3(0.14f, 0.12f, 0.1f), laiton, true);
        Cyl(g, sommet + new Vector3(0f, 0.15f, 0f), 0.028f, 0.2f, noir, Quaternion.Euler(0f, 0f, 90f));
        Boule(g, new Vector3(12.05f, cy + 0.05f, 3.62f), new Vector3(0.24f, 0.1f, 0.22f), fourrure);
        Anneau(g, new Vector3(12.1f, cy + 0.015f, 4.28f), 0.03f, 0.004f, laiton);
        Anneau(g, new Vector3(12.17f, cy + 0.015f, 4.3f), 0.03f, 0.004f, laiton);

        // Pelle, sac de chaux : Piotrov comptait le faire disparaître
        Cyl(g, new Vector3(12.0f, cy + 0.62f, 5.72f), 0.02f, 1.2f, bois, Quaternion.Euler(10f, 0f, 0f));
        Cube(g, new Vector3(12.0f, cy + 0.1f, 5.62f), new Vector3(0.2f, 0.24f, 0.03f), noir, true);
        Boule(g, new Vector3(12.5f, cy + 0.16f, 5.6f), new Vector3(0.45f, 0.34f, 0.36f), blanc);

        // Corde coupée au pied de la chaise
        var chanvre = Mat("M_corde", new Color(0.62f, 0.49f, 0.28f), 0.05f, 0f);
        Anneau(g, new Vector3(13.22f, cy + 0.015f, 4.62f), 0.2f, 0.012f, chanvre);

        // Mur d'indices (est) : fils rouges entre les photos
        for (int i = 0; i < 4; i++)
        {
            var p = new Vector3(14.37f, cy + 1.18f + (i % 2) * 0.45f, 4.15f + (i % 3) * 0.55f);
            var q = new Vector3(14.37f, cy + 1.18f + ((i + 1) % 2) * 0.45f, 4.15f + ((i + 2) % 3) * 0.55f);
            var fil = Cube(g, Vector3.zero, Vector3.one, rouge);
            fil.transform.position = (p + q) / 2f;
            fil.transform.rotation = Quaternion.LookRotation(q - p);
            fil.transform.localScale = new Vector3(0.006f, 0.006f, (q - p).magnitude);
        }
    }

    static Mesh MeshBache()
    {
        const int nx = 48, nz = 20;
        const float lx = 1.9f, lz = 0.76f;
        var v = new List<Vector3>();
        var tri = new List<int>();
        // bosses : centre x, centre z, demi-longueur, demi-largeur, hauteur
        float[][] bosses =
        {
            new[] { 0.70f, 0f, 0.17f, 0.15f, 0.24f },     // tête
            new[] { 0.28f, 0f, 0.42f, 0.28f, 0.30f },     // torse
            new[] { -0.35f, 0.09f, 0.52f, 0.13f, 0.18f }, // jambes
            new[] { -0.35f, -0.09f, 0.52f, 0.13f, 0.18f },
        };
        for (int i = 0; i <= nx; i++)
            for (int j = 0; j <= nz; j++)
            {
                float x = -lx / 2f + lx * i / nx, z = -lz / 2f + lz * j / nz;
                float y = 0f;
                foreach (var b in bosses)
                {
                    float dx = (x - b[0]) / (b[2] * 1.15f), dz = (z - b[1]) / (b[3] * 1.25f);
                    float r = 1f - dx * dx - dz * dz;
                    if (r > 0f) y = Mathf.Max(y, b[4] * Mathf.Sqrt(r));
                }
                bool bord = i == 0 || j == 0 || i == nx || j == nz;
                if (!bord) y += Mathf.PerlinNoise(x * 9f + 3f, z * 9f + 7f) * 0.025f;
                v.Add(new Vector3(x, y, z));
            }
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                int a = i * (nz + 1) + j, b = a + nz + 1;
                tri.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
            }
        string chemin = DIR + "/BacheCorps.asset";
        if (!AssetDatabase.IsValidFolder(DIR)) AssetDatabase.CreateFolder("Assets", "Maison");
        AssetDatabase.DeleteAsset(chemin);
        var m = new Mesh { name = "BacheCorps" };
        m.SetVertices(v);
        m.SetTriangles(tri, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, chemin);
        return m;
    }

    // ------------------------------------------------------------------ outils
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
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Transform Vide(Transform parent, string nom, Vector3 position)
    {
        var t = new GameObject(nom).transform;
        t.SetParent(parent, false);
        t.position = position;
        return t;
    }

    static GameObject Forme(PrimitiveType type, Transform parent, Material m)
    {
        var go = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    // local = vrai : position relative au parent ; sinon position dans le monde (le parent doit être à l'origine)
    static GameObject Cube(Transform parent, Vector3 pos, Vector3 taille, Material m, bool local = false)
    {
        var go = Forme(PrimitiveType.Cube, parent, m);
        if (local) go.transform.localPosition = pos; else go.transform.position = pos;
        go.transform.localScale = taille;
        return go;
    }

    static GameObject Boule(Transform parent, Vector3 localPos, Vector3 taille, Material m)
    {
        var go = Forme(PrimitiveType.Sphere, parent, m);
        go.transform.localPosition = localPos;
        go.transform.localScale = taille;
        return go;
    }

    static GameObject Cyl(Transform parent, Vector3 localPos, float rayon, float longueur, Material m, Quaternion rotation)
    {
        var go = Forme(PrimitiveType.Cylinder, parent, m);
        go.transform.localPosition = localPos;
        go.transform.localRotation = rotation;
        go.transform.localScale = new Vector3(rayon * 2f, longueur / 2f, rayon * 2f);
        return go;
    }

    // Anneau à plat fait de petits cylindres
    static void Anneau(Transform parent, Vector3 centre, float rayon, float epaisseur, Material m)
    {
        const int n = 16;
        for (int i = 0; i < n; i++)
        {
            float a = (i + 0.5f) * Mathf.PI * 2f / n;
            var tangente = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
            Cyl(parent, centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rayon, epaisseur,
                rayon * Mathf.PI * 2f / n * 1.15f, m, Quaternion.FromToRotation(Vector3.up, tangente));
        }
    }

    static BoxCollider Zone(GameObject go, Vector3 centre, Vector3 taille)
    {
        var bc = go.AddComponent<BoxCollider>();
        bc.center = centre;
        bc.size = taille;
        bc.isTrigger = true;
        return bc;
    }
}
