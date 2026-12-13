using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Génère l'intro « Moscou 1975 » : chambre de Vadim, appartement soviétique, cage d'escalier (un étage à descendre), rue enneigée et voiture de papa.
/// Menus : Maison > 1. Enregistrer la scène ouverte comme « Maison »  puis  Maison > 2. Générer l'intro Moscou 1975.
/// </summary>
public static class MoscouIntro
{
    const string DOSSIER = "Assets/Scenes";
    const float F = 3.0f;      // sol de l'appartement (un étage au-dessus de la rue)

    static Transform root;
    static Material mPapier, mParquet, mPlafond, mVert, mCreme, mBeton, mFacade, mNeige, mAsphalte, mBois, mBoisF, mTapis,
                    mRouge, mVitre, mNoir, mMetal, mBlanc, mLampe, mFenetre, mPeau, mPorte, mLaiton, mCuir, mTV, mSapin, mManteau, mCheveux;
    static Material[] mImm;   // façades d'immeubles avec fenêtres (3 teintes)

    // ====================================================================== MENUS
    [MenuItem("Maison/1. Enregistrer la scène ouverte comme « Maison »")]
    public static void EnregistrerMaison()
    {
        EnsureFolder(DOSSIER);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), DOSSIER + "/Maison.unity");
        AjouterAuBuild();
        Debug.Log("Scène enregistrée : " + DOSSIER + "/Maison.unity (ajoutée aux Build Settings).");
    }

    [MenuItem("Maison/2. Générer l'intro Moscou 1975 (nouvelle scène)")]
    public static void Generer()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureFolder(DOSSIER);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Construire();
        EditorSceneManager.SaveScene(scene, DOSSIER + "/Moscou1975.unity");
        AjouterAuBuild();
        Debug.Log("Intro Moscou 1975 générée : " + DOSSIER + "/Moscou1975.unity. Lance le jeu (Play) depuis cette scène.");
    }

    static void AjouterAuBuild()
    {
        var liste = new List<EditorBuildSettingsScene>();
        foreach (var chemin in new[] { DOSSIER + "/Moscou1975.unity", DOSSIER + "/Maison.unity" })
            if (File.Exists(chemin)) liste.Add(new EditorBuildSettingsScene(chemin, true));
        EditorBuildSettings.scenes = liste.ToArray();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // ====================================================================== CONSTRUCTION
    static void Construire()
    {
        // La caméra et la lumière par défaut de la scène sont remplacées
        foreach (var c in Object.FindObjectsByType<Camera>())
            Object.DestroyImmediate(c.gameObject);
        foreach (var l in Object.FindObjectsByType<Light>())
        {
            if (l.type != LightType.Directional) continue;
            l.color = new Color(0.8f, 0.85f, 1f);
            l.intensity = 0.9f;
            l.transform.rotation = Quaternion.Euler(35f, -60f, 0f);
            l.shadows = LightShadows.Soft;
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.34f, 0.34f, 0.4f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.6f, 0.65f, 0.72f);
        RenderSettings.fogDensity = 0.012f;

        root = new GameObject("Moscou_1975").transform;
        Materiaux();
        Batiment();
        Appartement();
        Escalier();
        FacadeBasse();
        Dehors();
        var mere = Mere();
        var voiture = Voiture3D.Build(root, new Vector3(14.9f, 0f, 5.65f), -90f, "Voiture_papa");
        voiture.AddComponent<VoitureDepart>();
        var j = Joueur();
        Intro(j, mere, voiture.transform);
        Limites();
        Zone();
    }

    // ---------------------------------------------------------------- Matériaux et textures
    static Shader Lit()
    {
        var s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("HDRP/Lit");
        if (s == null) s = Shader.Find("Standard");
        return s;
    }

    static Material Mat(Color c, float smooth = 0.15f, Texture2D tex = null, Color? emit = null)
    {
        var m = new Material(Lit());
        if (tex != null) m.mainTexture = tex;
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (emit.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value); }
        return m;
    }

    static Texture2D Tex(int size, System.Func<float, float, Color> f)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = f((x + 0.5f) / size, (y + 0.5f) / size);
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    static Material Verre()
    {
        var m = new Material(Lit());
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
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return m;
    }

    static void Materiaux()
    {
        var papier = Tex(128, (u, v) =>
        {
            bool bande = Mathf.Repeat(u * 12f, 1f) < 0.5f;
            float pt = Mathf.Repeat(u * 24f, 1f) < 0.1f && Mathf.Repeat(v * 12f, 1f) < 0.12f ? 0.9f : 1f;
            return bande ? new Color(0.80f, 0.73f, 0.55f) * pt : new Color(0.72f, 0.66f, 0.48f) * pt;
        });
        var tapis = Tex(128, (u, v) =>
        {
            float x = Mathf.Repeat(u * 6f, 1f) - 0.5f, y = Mathf.Repeat(v * 6f, 1f) - 0.5f;
            float d = Mathf.Abs(x) + Mathf.Abs(y);
            if (d < 0.2f) return new Color(0.78f, 0.38f, 0.12f);
            if (d < 0.38f) return new Color(0.5f, 0.08f, 0.08f);
            return new Color(0.18f, 0.04f, 0.05f);
        });
        var parquet = Tex(128, (u, v) =>
        {
            int row = Mathf.FloorToInt(v * 8f);
            float pv = v * 8f - row;
            float k = 0.7f + 0.5f * Mathf.Repeat(Mathf.Sin(row * 12.9898f) * 43758.5453f, 1f);
            if (pv < 0.06f) k *= 0.4f;
            return new Color(0.42f * k, 0.27f * k, 0.15f * k, 1f);
        });
        var neige = Tex(128, (u, v) => new Color(0.82f, 0.86f, 0.94f) * (0.92f + 0.08f * Mathf.PerlinNoise(u * 20f, v * 20f)));

        mPapier = Mat(Color.white, 0.05f, papier);
        mTapis = Mat(Color.white, 0.05f, tapis);
        mParquet = Mat(Color.white, 0.25f, parquet);
        mNeige = Mat(Color.white, 0.2f, neige);
        mPlafond = Mat(new Color(0.85f, 0.82f, 0.72f), 0.05f);
        mVert = Mat(new Color(0.28f, 0.42f, 0.33f), 0.1f);
        mCreme = Mat(new Color(0.85f, 0.8f, 0.65f), 0.05f);
        mBeton = Mat(new Color(0.5f, 0.5f, 0.48f), 0.05f);
        mFacade = Mat(new Color(0.62f, 0.6f, 0.55f), 0.05f);
        mAsphalte = Mat(new Color(0.18f, 0.18f, 0.2f), 0.1f);
        mBois = Mat(new Color(0.45f, 0.3f, 0.18f), 0.2f);
        mBoisF = Mat(new Color(0.25f, 0.16f, 0.1f), 0.25f);
        mRouge = Mat(new Color(0.5f, 0.1f, 0.1f), 0.1f);
        mVitre = Verre();
        mNoir = Mat(new Color(0.05f, 0.05f, 0.06f), 0.3f);
        mMetal = Mat(new Color(0.6f, 0.6f, 0.62f), 0.6f);
        mBlanc = Mat(new Color(0.9f, 0.9f, 0.88f), 0.2f);
        mLampe = Mat(new Color(1f, 0.85f, 0.55f), 0.5f, null, new Color(1.6f, 1.2f, 0.6f));
        mFenetre = Mat(new Color(1f, 0.85f, 0.5f), 0.3f, null, new Color(1.3f, 1f, 0.5f));
        mPeau = Mat(new Color(0.85f, 0.65f, 0.55f), 0.2f);
        mPorte = Mat(new Color(0.35f, 0.22f, 0.13f), 0.25f);
        mLaiton = Mat(new Color(0.75f, 0.58f, 0.25f), 0.6f);
        mCuir = Mat(new Color(0.4f, 0.22f, 0.12f), 0.3f);
        mTV = Mat(new Color(0.25f, 0.3f, 0.35f), 0.4f, null, new Color(0.08f, 0.1f, 0.12f));
        mSapin = Mat(new Color(0.04f, 0.25f, 0.1f), 0.1f);
        mManteau = Mat(new Color(0.25f, 0.3f, 0.42f), 0.1f);
        mCheveux = Mat(new Color(0.3f, 0.18f, 0.1f), 0.1f);

        // Façades d'immeubles soviétiques (panneaux de béton, fenêtres dont certaines sont éclairées)
        Color[] teintes = { new Color(0.82f, 0.80f, 0.74f), new Color(0.68f, 0.75f, 0.72f), new Color(0.80f, 0.72f, 0.62f) };
        mImm = new Material[3];
        for (int i = 0; i < 3; i++)
        {
            Texture2D alb, emi;
            FacadeTex(11 + i * 29, out alb, out emi);
            var m = Mat(teintes[i], 0.05f, alb);
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", emi);
            m.SetColor("_EmissionColor", Color.white);
            mImm[i] = m;
        }
    }

    // Texture de façade : 4 x 4 fenêtres (une répétition = 11,6 m), certaines éclairées (carte d'émission)
    static void FacadeTex(int seed, out Texture2D alb, out Texture2D emi)
    {
        const int S = 256;
        alb = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
        emi = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
        var pa = new Color[S * S];
        var pe = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
                float fu = u * 4f, fv = v * 4f;
                int cx = Mathf.FloorToInt(fu), cy = Mathf.FloorToInt(fv);
                float lu = fu - cx, lv = fv - cy;
                float h = Mathf.Repeat(Mathf.Sin((cx * 12.9898f + cy * 78.233f + seed) * 1.7f) * 43758.5453f, 1f);
                float grain = 0.88f + 0.12f * Mathf.PerlinNoise(u * 40f + seed, v * 40f);
                Color a = new Color(0.78f, 0.78f, 0.76f) * grain;
                Color e = Color.black;
                if (lv < 0.025f || lu < 0.015f) a *= 0.7f;                       // joints entre panneaux de béton
                if (lu > 0.2f && lu < 0.8f && lv > 0.28f && lv < 0.78f)           // fenêtre
                {
                    bool cadre = lu < 0.24f || lu > 0.76f || lv < 0.32f || lv > 0.74f || Mathf.Abs(lu - 0.5f) < 0.012f;
                    if (cadre) a = new Color(0.86f, 0.86f, 0.82f);
                    else if (h < 0.42f)
                    {
                        a = new Color(1f, 0.85f, 0.55f);
                        float k = 0.7f + 0.6f * Mathf.Repeat(h * 7.3f, 1f);
                        e = new Color(1.25f, 0.85f, 0.4f) * k;
                    }
                    else a = new Color(0.08f, 0.10f, 0.14f);
                }
                pa[y * S + x] = new Color(a.r, a.g, a.b, 1f);
                pe[y * S + x] = new Color(e.r, e.g, e.b, 1f);
            }
        alb.SetPixels(pa); alb.Apply();
        emi.SetPixels(pe); emi.Apply();
    }

    // ---------------------------------------------------------------- Géométrie
    static Mesh BoxMesh(Vector3 s, float tile)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var n = new List<Vector3>(); var t = new List<int>();
        Vector3 h = s * 0.5f;
        Face(v, uv, n, t, new Vector3(h.x, 0, 0), Vector3.right, new Vector3(0, 0, s.z), new Vector3(0, s.y, 0), true, tile);
        Face(v, uv, n, t, new Vector3(-h.x, 0, 0), Vector3.left, new Vector3(0, 0, s.z), new Vector3(0, s.y, 0), false, tile);
        Face(v, uv, n, t, new Vector3(0, h.y, 0), Vector3.up, new Vector3(s.x, 0, 0), new Vector3(0, 0, s.z), true, tile);
        Face(v, uv, n, t, new Vector3(0, -h.y, 0), Vector3.down, new Vector3(s.x, 0, 0), new Vector3(0, 0, s.z), false, tile);
        Face(v, uv, n, t, new Vector3(0, 0, h.z), Vector3.forward, new Vector3(s.x, 0, 0), new Vector3(0, s.y, 0), false, tile);
        Face(v, uv, n, t, new Vector3(0, 0, -h.z), Vector3.back, new Vector3(s.x, 0, 0), new Vector3(0, s.y, 0), true, tile);
        var m = new Mesh { name = "Box" };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }

    static void Face(List<Vector3> v, List<Vector2> uv, List<Vector3> n, List<int> t, Vector3 c, Vector3 nrm, Vector3 u, Vector3 w, bool flip, float tile)
    {
        int i = v.Count;
        v.Add(c - u * 0.5f - w * 0.5f); v.Add(c + u * 0.5f - w * 0.5f); v.Add(c + u * 0.5f + w * 0.5f); v.Add(c - u * 0.5f + w * 0.5f);
        float su = u.magnitude / tile, sv = w.magnitude / tile;
        uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(su, 0f)); uv.Add(new Vector2(su, sv)); uv.Add(new Vector2(0f, sv));
        for (int k = 0; k < 4; k++) n.Add(nrm);
        if (!flip) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
        else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
    }

    static GameObject B(string n, Transform p, float x0, float y0, float z0, float x1, float y1, float z1, Material m, bool col = true, float tile = 1.5f)
    {
        var go = new GameObject(n);
        go.transform.position = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
        go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(new Vector3(x1 - x0, y1 - y0, z1 - z0), tile);
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        if (col) go.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, y1 - y0, z1 - z0);
        go.transform.SetParent(p == null ? root : p, true);
        return go;
    }

    static GameObject Prim(PrimitiveType t, string n, Vector3 pos, Vector3 scale, Material m, Transform p = null)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = n;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(p == null ? root : p, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    static void Piece(Transform p, string n, bool alongX, float fc, float s0, float s1, float y0, float y1, float th, Material m)
    {
        if (alongX) B(n, p, s0, y0, fc - th / 2f, s1, y1, fc + th / 2f, m);
        else B(n, p, fc - th / 2f, y0, s0, fc + th / 2f, y1, s1, m);
    }

    static void Seg(Transform p, string n, bool alongX, float fc, float s0, float s1, float ya, float yb, float th, Material low, Material up, float ySplit)
    {
        if (ya < ySplit) Piece(p, n, alongX, fc, s0, s1, ya, Mathf.Min(yb, ySplit), th, low);
        if (yb > ySplit) Piece(p, n, alongX, fc, s0, s1, Mathf.Max(ya, ySplit), yb, th, up);
    }

    // Mur avec ouvertures {s0, s1, yBas, yHaut} ; bas et haut de couleurs différentes (peinture) si ySplit > y0
    static void Wall(string n, bool alongX, float fc, float s0, float s1, float y0, float y1, float th, Material low, Material up, float ySplit, params float[][] ops)
    {
        var list = new List<float[]>(ops);
        list.Sort((a, b) => a[0].CompareTo(b[0]));
        float cur = s0;
        foreach (var o in list)
        {
            if (o[0] > cur) Seg(root, n, alongX, fc, cur, o[0], y0, y1, th, low, up, ySplit);
            if (o[2] > y0 + 0.001f) Seg(root, n, alongX, fc, o[0], o[1], y0, o[2], th, low, up, ySplit);
            if (o[3] < y1 - 0.001f) Seg(root, n, alongX, fc, o[0], o[1], o[3], y1, th, low, up, ySplit);
            cur = o[1];
        }
        if (s1 > cur) Seg(root, n, alongX, fc, cur, s1, y0, y1, th, low, up, ySplit);
    }

    static void Vitre(bool alongX, float fc, float s0, float s1, float y0, float y1)
    {
        var g = B("Vitre", root, alongX ? s0 : fc - 0.015f, y0, alongX ? fc - 0.015f : s0, alongX ? s1 : fc + 0.015f, y1, alongX ? fc + 0.015f : s1, mVitre);
        g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Piece(root, "Cadre", alongX, fc, s0 - 0.04f, s1 + 0.04f, y0 - 0.04f, y0, 0.2f, mBlanc);
        Piece(root, "Cadre", alongX, fc, s0 - 0.04f, s1 + 0.04f, y1, y1 + 0.04f, 0.2f, mBlanc);
        Piece(root, "Cadre", alongX, fc, (s0 + s1) / 2f - 0.02f, (s0 + s1) / 2f + 0.02f, y0, y1, 0.08f, mBlanc);
    }

    static GameObject FairePorte(string n, bool alongX, float fc, float s0, float larg, float yb, float h, float sign, bool ouverte)
    {
        var pivot = new GameObject(n);
        pivot.transform.SetParent(root, false);
        pivot.transform.position = alongX ? new Vector3(s0 + 0.01f, yb, fc) : new Vector3(fc, yb, s0 + 0.01f);
        var porte = pivot.AddComponent<Porte>();
        porte.angleOuverture = 95f * sign;
        porte.ouverte = ouverte;
        float a = s0 + 0.02f, b = s0 + larg - 0.02f;
        Piece(pivot.transform, n + "_battant", alongX, fc, a, b, yb, yb + h - 0.03f, 0.05f, mPorte);
        Piece(pivot.transform, n + "_poignee", alongX, fc, b - 0.12f, b - 0.04f, yb + 1.0f, yb + 1.1f, 0.12f, mLaiton);
        return pivot;
    }

    // Hauteur du plafond au-dessus d'un point de l'appartement (NaN si le point n'est pas sous un plafond)
    static float PlafondAppart(Vector3 p)
    {
        if (p.y > F + 1.5f && p.x < 12.2f && (p.x < 9f || p.z >= 4.6f)) return F + 2.7f;
        return float.NaN;
    }

    // Lampe : l'ampoule est collée au plafond avec un petit plafonnier
    static void Lamp(string n, Vector3 p, Color c, float intensity, float range, bool abat = true)
    {
        float pl = PlafondAppart(p);
        if (abat && !float.IsNaN(pl)) p.y = pl - 0.1f;
        var go = new GameObject(n);
        go.transform.SetParent(root, false);
        go.transform.position = p;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        if (abat)
        {
            Prim(PrimitiveType.Sphere, "Ampoule", p, Vector3.one * 0.16f, mLampe, go.transform);
            if (!float.IsNaN(pl))
                Prim(PrimitiveType.Cylinder, "Plafonnier", new Vector3(p.x, pl - 0.02f, p.z), new Vector3(0.28f, 0.02f, 0.28f), mBlanc, go.transform);
        }
    }

    // Applique murale : l'ampoule est reliée au mur par un support (dir = direction du mur vers la pièce)
    static void LampMur(string n, Vector3 p, Vector3 dir, Color c, float intensity, float range)
    {
        Lamp(n, p, c, intensity, range, false);
        Prim(PrimitiveType.Sphere, n + "_ampoule", p, Vector3.one * 0.16f, mLampe);
        Vector3 a = p - dir * 0.2f, b = p;
        B(n + "_support", root, Mathf.Min(a.x, b.x) - 0.03f, Mathf.Min(a.y, b.y) - 0.03f, Mathf.Min(a.z, b.z) - 0.03f,
          Mathf.Max(a.x, b.x) + 0.03f, Mathf.Max(a.y, b.y) + 0.03f, Mathf.Max(a.z, b.z) + 0.03f, mNoir, false);
    }

    // ---------------------------------------------------------------- Bâtiment : socle, dalles, façades
    static void Batiment()
    {
        // Sol enneigé, socle du rez-de-chaussée (logement voisin), dalles et toit
        B("Sol_neige", root, -150f, -0.3f, -150f, 150f, 0f, 150f, mNeige, true, 4f);
        B("Rez_de_chaussee_voisin", root, 0f, 0f, 0f, 9f, F - 0.15f, 7f, mFacade, true, 2f);
        B("Sol_appartement", root, 0f, F - 0.15f, 0f, 9f, F, 7f, mParquet, true, 1.5f);
        B("Plafond_appartement", root, 0f, F + 2.7f, 0f, 9f, F + 2.85f, 7f, mPlafond, true, 2f);
        B("Toit", root, -0.3f, F + 2.85f, -0.3f, 12.5f, F + 3.0f, 7.3f, mBeton, true, 2f);
        B("Plafond_cage", root, 9f, F + 2.7f, 0f, 12.2f, F + 2.85f, 7f, mBeton, true, 2f);
        // Murs extérieurs de l'appartement, avec fenêtres (chambre, salon, cuisine)
        Wall("Mur_sud_appartement", true, 0f, -0.15f, 9.15f, F, F + 2.7f, 0.3f, mPapier, mPapier, 0f,
            new[] { 1.6f, 2.8f, F + 0.9f, F + 2.1f }, new[] { 4.6f, 7.0f, F + 0.9f, F + 2.1f });
        Wall("Mur_nord_appartement", true, 7f, -0.15f, 9.15f, F, F + 2.7f, 0.3f, mPapier, mPapier, 0f,
            new[] { 1.0f, 2.4f, F + 0.9f, F + 2.1f });
        Wall("Mur_ouest_appartement", false, 0f, 0f, 7f, F, F + 2.7f, 0.3f, mPapier, mPapier, 0f);
        Vitre(true, 0f, 1.6f, 2.8f, F + 0.9f, F + 2.1f);
        Vitre(true, 0f, 4.6f, 7.0f, F + 0.9f, F + 2.1f);
        Vitre(true, 7f, 1.0f, 2.4f, F + 0.9f, F + 2.1f);

        // L'immeuble de Vadim est un immeuble soviétique à 5 étages comme ceux de la rue : trois étages au-dessus de l'appartement
        B("Etages_hauts", root, -0.3f, F + 3.0f, -0.3f, 12.5f, 14.5f, 7.3f, mImm[1], true, 11.6f);
        B("Etages_hauts_toit", root, -0.55f, 14.5f, -0.55f, 12.75f, 14.85f, 7.55f, mBeton, false, 3f);
        B("Etages_hauts_neige", root, -0.5f, 14.85f, -0.5f, 12.7f, 15.0f, 7.5f, mNeige, false, 4f);
        // Auvent au-dessus de la porte de l'immeuble (le « podiezd »), avec la plaque du numéro de l'entrée
        B("Auvent_entree", root, 12.2f, 2.45f, 4.8f, 13.6f, 2.6f, 6.5f, mBeton, false, 2f);
        B("Auvent_neige", root, 12.2f, 2.6f, 4.8f, 13.6f, 2.72f, 6.5f, mNeige, false, 4f);
        B("Auvent_poteau_1", root, 13.5f, 0f, 4.85f, 13.58f, 2.45f, 4.93f, mMetal, false);
        B("Auvent_poteau_2", root, 13.5f, 0f, 6.37f, 13.58f, 2.45f, 6.45f, mMetal, false);
        B("Plaque_entree", root, 12.5f, 2.15f, 5.35f, 12.55f, 2.4f, 5.75f, mRouge, false);   // sur la façade (elle était cachée dans le mur)
        B("Banc_entree", root, 13.0f, 0.4f, 7.9f, 13.5f, 0.46f, 9.3f, mBois, true);
        B("Banc_entree_dossier", root, 13.4f, 0.46f, 7.9f, 13.45f, 0.9f, 9.3f, mBois, false);
        B("Banc_entree_pied_1", root, 13.05f, 0f, 7.95f, 13.12f, 0.4f, 8.02f, mMetal, false);
        B("Banc_entree_pied_2", root, 13.05f, 0f, 9.18f, 13.12f, 0.4f, 9.25f, mMetal, false);
        Prim(PrimitiveType.Cylinder, "Poubelle_entree", new Vector3(13.5f, 0.45f, 10.4f), new Vector3(0.55f, 0.45f, 0.55f), mMetal);
        Prim(PrimitiveType.Sphere, "Poubelle_neige", new Vector3(13.5f, 0.92f, 10.4f), new Vector3(0.55f, 0.14f, 0.55f), mNeige);
        CourInterieure();
    }

    // ---------------------------------------------------------------- Façade du bas de l'immeuble de Vadim : même motif que les étages du haut
    // Le motif (panneaux de béton, fenêtres) n'était posé que sur les 3 étages du haut ; le bas (rez-de-chaussée et étage de l'appartement)
    // était en murs peints. On le recouvre d'un placage de 30 cm avec le même matériau, avec des ouvertures pour la porte et les fenêtres.
    // Le motif est aligné sur celui du haut (cases de 2,9 m ; le bas du motif est à y = 0,2 m, un petit soubassement en béton est dessous).
    const float PL_X0 = -0.3f, PL_Z0 = -0.3f, PL_Y0 = 0.2f;

    static void Panneau(string n, bool alongX, float t0, float t1, float s0, float s1, float y0, float y1)
    {
        if (s1 - s0 < 0.01f || y1 - y0 < 0.01f) return;
        GameObject go = alongX ? B(n, root, s0, y0, t0, s1, y1, t1, mImm[1], false, 11.6f)
                               : B(n, root, t0, y0, s0, t1, y1, s1, mImm[1], false, 11.6f);
        // le motif continue d'un panneau au suivant (même origine pour toute la façade)
        var mesh = go.GetComponent<MeshFilter>().sharedMesh;
        var uv = new List<Vector2>();
        mesh.GetUVs(0, uv);
        float sRef = alongX ? PL_X0 : PL_Z0;
        Vector2 off = new Vector2((s0 - sRef) / 11.6f, (y0 - PL_Y0) / 11.6f);
        for (int i = 0; i < uv.Count; i++) uv[i] += off;
        mesh.SetUVs(0, uv);
    }

    // Placage d'une façade avec ouvertures {s0, s1, yBas, yHaut}
    static void Placage(string n, bool alongX, float t0, float t1, float s0, float s1, float y0, float y1, params float[][] ops)
    {
        var list = new List<float[]>(ops);
        list.Sort((a, b) => a[0].CompareTo(b[0]));
        float cur = s0;
        foreach (var o in list)
        {
            Panneau(n, alongX, t0, t1, cur, o[0], y0, y1);
            Panneau(n, alongX, t0, t1, o[0], o[1], y0, o[2]);
            Panneau(n, alongX, t0, t1, o[0], o[1], o[3], y1);
            cur = o[1];
        }
        Panneau(n, alongX, t0, t1, cur, s1, y0, y1);
    }

    static void FacadeBasse()
    {
        float haut = F + 3.0f;   // là où commencent les étages du haut
        // Rue (est) : porte de l'immeuble et fenêtre de la cage d'escalier
        Placage("Facade_bas_est", false, 12.2f, 12.5f, -0.3f, 7.3f, PL_Y0, haut,
            new[] { 5.13f, 6.17f, 0f, 2.17f }, new[] { 0.73f, 1.87f, 1.53f, 2.67f });
        // Sud et nord : fenêtres de l'appartement
        Placage("Facade_bas_sud", true, -0.3f, 0f, -0.3f, 12.5f, PL_Y0, haut,
            new[] { 1.53f, 2.87f, F + 0.83f, F + 2.17f }, new[] { 4.53f, 7.07f, F + 0.83f, F + 2.17f });
        Placage("Facade_bas_nord", true, 7f, 7.3f, -0.3f, 12.5f, PL_Y0, haut,
            new[] { 0.93f, 2.47f, F + 0.83f, F + 2.17f });
        // Ouest : mur plein
        Placage("Facade_bas_ouest", false, -0.3f, 0f, -0.3f, 7.3f, PL_Y0, haut);
        // Soubassement en béton (sauf devant la porte)
        B("Soubassement_est_1", root, 12.2f, 0f, -0.3f, 12.5f, PL_Y0, 5.13f, mBeton, false, 2f);
        B("Soubassement_est_2", root, 12.2f, 0f, 6.17f, 12.5f, PL_Y0, 7.3f, mBeton, false, 2f);
        B("Soubassement_sud", root, -0.3f, 0f, -0.3f, 12.5f, PL_Y0, 0f, mBeton, false, 2f);
        B("Soubassement_nord", root, -0.3f, 0f, 7f, 12.5f, PL_Y0, 7.3f, mBeton, false, 2f);
        B("Soubassement_ouest", root, -0.3f, 0f, 0f, 0f, PL_Y0, 7f, mBeton, false, 2f);
    }

    // La cour entre l'immeuble de Vadim et le suivant : balançoire, bac à sable et linge qui gèle sur la corde
    static void CourInterieure()
    {
        // Balançoire
        foreach (float x in new[] { 4.0f, 6.2f })
            foreach (float z in new[] { 9.6f, 10.4f })
                B("Balancoire_pied", root, x - 0.04f, 0f, z - 0.04f, x + 0.04f, 2.2f, z + 0.04f, mMetal, false);
        B("Balancoire_barre", root, 3.95f, 2.15f, 9.95f, 6.25f, 2.25f, 10.05f, mMetal, false);
        foreach (float x in new[] { 4.6f, 5.6f })
        {
            B("Balancoire_chaine_1", root, x - 0.2f, 0.55f, 9.99f, x - 0.19f, 2.17f, 10.01f, mMetal, false);
            B("Balancoire_chaine_2", root, x + 0.19f, 0.55f, 9.99f, x + 0.2f, 2.17f, 10.01f, mMetal, false);
            B("Balancoire_siege", root, x - 0.22f, 0.5f, 9.85f, x + 0.22f, 0.55f, 10.15f, mBois, false);
        }
        // Bac à sable sous la neige
        B("Bac_sable_bord", root, 7.6f, 0f, 9.4f, 9.6f, 0.25f, 11.4f, mBois, false);
        B("Bac_sable_neige", root, 7.7f, 0.2f, 9.5f, 9.5f, 0.28f, 11.3f, mNeige, false, 3f);
        // Corde à linge avec des draps raidis par le gel
        foreach (float z in new[] { 9.2f, 12.8f })
            B("Linge_poteau", root, 1.96f, 0f, z - 0.04f, 2.04f, 2.4f, z + 0.04f, mBoisF, false);
        B("Linge_corde", root, 1.99f, 2.3f, 9.2f, 2.01f, 2.33f, 12.8f, mNoir, false);
        foreach (float z in new[] { 9.7f, 10.8f, 11.9f })
            B("Linge_drap", root, 1.97f, 1.15f, z - 0.35f, 2.03f, 2.3f, z + 0.35f, mBlanc, false);
    }

    // ---------------------------------------------------------------- Appartement (cloisons, meubles, lumières)
    static void Appartement()
    {
        float top = F + 2.7f;
        // Couloir (z 3,5 -> 4,45) : cloisons avec les portes
        Wall("Cloison_couloir_sud", true, 3.45f, 0.1f, 9f, F, top, 0.12f, mPapier, mPapier, 0f,
            new[] { 1.4f, 2.3f, F, F + 2.1f }, new[] { 5.0f, 5.9f, F, F + 2.1f });
        Wall("Cloison_couloir_nord", true, 4.45f, 0.1f, 6.6f, F, top, 0.12f, mVert, mCreme, F + 1.4f,
            new[] { 1.2f, 2.1f, F, F + 2.1f }, new[] { 4.6f, 5.4f, F, F + 2.1f });
        Wall("Cloison_chambre_salon", false, 3.65f, 0.1f, 3.45f, F, top, 0.12f, mPapier, mPapier, 0f);
        Wall("Cloison_cuisine_bain", false, 3.8f, 4.45f, 7f, F, top, 0.12f, mPapier, mPapier, 0f);
        Wall("Cloison_bain_entree", false, 6.6f, 4.45f, 7f, F, top, 0.12f, mVert, mCreme, F + 1.4f);
        // Porte de la chambre (ouverte au début, la mère entre) et porte d'entrée de l'appartement (fermée)
        FairePorte("Porte_chambre", true, 3.45f, 1.4f, 0.9f, F, 2.1f, 1f, true);
        FairePorte("Porte_entree_appartement", false, 9f, 5.2f, 0.9f, F, 2.1f, 1f, false);

        // ---- Chambre de Vadim : lit, tapis au mur, bureau avec lampe, armoire, valise
        B("Lit_cadre", root, 0.25f, F + 0.15f, 0.6f, 1.25f, F + 0.45f, 2.6f, mBois);
        B("Lit_matelas", root, 0.28f, F + 0.45f, 0.65f, 1.22f, F + 0.58f, 2.55f, mBlanc, false);
        B("Lit_couverture", root, 0.28f, F + 0.58f, 1.4f, 1.22f, F + 0.63f, 2.55f, mRouge, false);
        B("Lit_oreiller", root, 0.35f, F + 0.58f, 0.68f, 1.15f, F + 0.7f, 1.1f, mBlanc, false);
        B("Lit_tete", root, 0.25f, F + 0.15f, 0.55f, 1.25f, F + 1.0f, 0.65f, mBois);
        B("Tapis_mural_chambre", root, 0.15f, F + 0.9f, 0.8f, 0.18f, F + 2.2f, 2.4f, mTapis, false, 2f);
        B("Tapis_sol_chambre", root, 1.5f, F, 1.0f, 3.2f, F + 0.015f, 2.8f, mTapis, false, 2f);
        B("Bureau", root, 2.0f, F + 0.72f, 0.25f, 3.4f, F + 0.77f, 0.85f, mBois);
        foreach (float x in new[] { 2.05f, 3.3f }) B("Bureau_pied", root, x, F, 0.3f, x + 0.07f, F + 0.72f, 0.8f, mBoisF);
        B("Bureau_lampe", root, 3.1f, F + 0.77f, 0.4f, 3.3f, F + 0.8f, 0.6f, mNoir, false);
        B("Bureau_lampe_pied", root, 3.19f, F + 0.8f, 0.49f, 3.21f, F + 0.95f, 0.51f, mNoir, false);
        Prim(PrimitiveType.Sphere, "Bureau_abat_jour", new Vector3(3.2f, F + 1.05f, 0.5f), Vector3.one * 0.25f, mLampe);
        B("Bureau_livres", root, 2.1f, F + 0.77f, 0.3f, 2.5f, F + 0.95f, 0.5f, mRouge, false);
        B("Bureau_radio", root, 2.6f, F + 0.77f, 0.35f, 2.95f, F + 0.95f, 0.55f, mBoisF, false);
        B("Armoire_chambre", root, 3.0f, F, 2.3f, 3.55f, F + 2.0f, 3.3f, mBoisF);
        CreerValise();
        Lamp("Lumiere_chambre", new Vector3(1.9f, F + 2.4f, 1.8f), new Color(1f, 0.82f, 0.55f), 1.0f, 6f);

        // ---- Salon : canapé-lit, « stenka » vitrée, télé, table à thé, sapin décoré, calendrier 1975
        B("Canape", root, 4.0f, F, 0.4f, 5.8f, F + 0.45f, 1.2f, mRouge);
        B("Canape_dossier", root, 4.0f, F + 0.45f, 0.4f, 5.8f, F + 0.9f, 0.55f, mRouge);
        B("Stenka", root, 8.4f, F, 0.5f, 8.85f, F + 2.1f, 3.0f, mBoisF);
        B("Stenka_vitrine", root, 8.36f, F + 0.9f, 0.6f, 8.4f, F + 1.9f, 2.9f, mVitre, false);
        B("Meuble_tele", root, 6.5f, F, 0.3f, 7.5f, F + 0.5f, 0.8f, mBois);
        B("Television", root, 6.6f, F + 0.5f, 0.35f, 7.4f, F + 1.0f, 0.75f, mNoir);
        B("Television_ecran", root, 6.65f, F + 0.55f, 0.75f, 7.35f, F + 0.95f, 0.77f, mTV, false);
        B("Table_the", root, 5.2f, F + 0.7f, 2.0f, 6.6f, F + 0.75f, 3.0f, mBois);
        B("Nappe", root, 5.15f, F + 0.7f, 1.95f, 6.65f, F + 0.76f, 3.05f, mBlanc, false);
        foreach (float x in new[] { 5.3f, 6.4f })
            foreach (float z in new[] { 2.1f, 2.8f })
                B("Table_pied", root, x, F, z, x + 0.07f, F + 0.7f, z + 0.07f, mBoisF);
        Prim(PrimitiveType.Cylinder, "Samovar", new Vector3(5.9f, F + 0.93f, 2.5f), new Vector3(0.24f, 0.17f, 0.24f), mLaiton);
        B("Tapis_sol_salon", root, 4.5f, F, 1.3f, 7.7f, F + 0.015f, 3.0f, mTapis, false, 2f);
        B("Calendrier_1975", root, 3.71f, F + 1.3f, 1.8f, 3.75f, F + 1.7f, 2.2f, mBlanc, false);
        B("Calendrier_entete", root, 3.69f, F + 1.55f, 1.8f, 3.71f, F + 1.7f, 2.2f, mRouge, false);
        Sapin(7.9f, 2.9f);
        Lamp("Lumiere_salon", new Vector3(6.2f, F + 2.4f, 1.8f), new Color(1f, 0.82f, 0.55f), 1.0f, 7f);

        // ---- Cuisine : cuisinière, frigo, table et tabourets, casserole
        B("Cuisiniere", root, 0.25f, F, 5.2f, 0.9f, F + 0.9f, 6.0f, mBlanc);
        Prim(PrimitiveType.Cylinder, "Casserole", new Vector3(0.55f, F + 1.0f, 5.5f), new Vector3(0.3f, 0.1f, 0.3f), mMetal);
        B("Frigo", root, 0.25f, F, 6.2f, 0.85f, F + 1.4f, 6.9f, mBlanc);
        B("Table_cuisine", root, 1.8f, F + 0.7f, 5.2f, 3.0f, F + 0.75f, 6.2f, mBois);
        foreach (float x in new[] { 1.9f, 2.8f })
            foreach (float z in new[] { 5.3f, 6.0f })
                B("Table_cuisine_pied", root, x, F, z, x + 0.06f, F + 0.7f, z + 0.06f, mBoisF);
        Lamp("Lumiere_cuisine", new Vector3(2.0f, F + 2.4f, 5.7f), new Color(1f, 0.85f, 0.6f), 0.9f, 6f);

        // ---- Salle d'eau et entrée
        B("Baignoire", root, 4.0f, F, 6.0f, 6.4f, F + 0.5f, 6.9f, mBlanc);
        B("Lavabo", root, 4.0f, F + 0.75f, 4.6f, 4.5f, F + 0.85f, 5.1f, mBlanc);
        Lamp("Lumiere_bain", new Vector3(5.1f, F + 2.4f, 5.7f), new Color(1f, 0.9f, 0.7f), 0.7f, 5f);
        B("Chaussures", root, 8.3f, F, 6.5f, 8.8f, F + 0.15f, 6.9f, mNoir, false);
        B("Meuble_telephone", root, 7.0f, F, 6.65f, 7.6f, F + 0.8f, 6.85f, mBois);
        B("Telephone", root, 7.15f, F + 0.8f, 6.68f, 7.45f, F + 0.9f, 6.82f, mNoir, false);
        B("Tapis_couloir", root, 0.3f, F, 3.6f, 6.5f, F + 0.015f, 4.3f, mTapis, false, 2f);
        Lamp("Lumiere_couloir", new Vector3(4.5f, F + 2.4f, 3.95f), new Color(1f, 0.85f, 0.6f), 0.8f, 6f);
        Lamp("Lumiere_entree", new Vector3(7.8f, F + 2.4f, 5.8f), new Color(1f, 0.85f, 0.6f), 0.9f, 6f);
    }

    // Valise en cuir : bas et couvercle, joint, coins métalliques, sangles, fermoirs, poignée, étiquette.
    // Toutes les pièces sont enfants du même objet « Valise » (qui porte le collider et le script) : elle disparaît entièrement quand on la prend.
    static void CreerValise()
    {
        var g = new GameObject("Valise");
        g.transform.SetParent(root, false);
        Transform t = g.transform;
        float cx = 0.62f, cz = 2.95f, y = F;
        B("Valise_bas", t, cx - 0.33f, y, cz - 0.21f, cx + 0.33f, y + 0.17f, cz + 0.21f, mCuir, false);
        B("Valise_couvercle", t, cx - 0.33f, y + 0.18f, cz - 0.21f, cx + 0.33f, y + 0.34f, cz + 0.21f, mCuir, false);
        B("Valise_joint", t, cx - 0.335f, y + 0.17f, cz - 0.215f, cx + 0.335f, y + 0.18f, cz + 0.215f, mNoir, false);
        foreach (float dx in new[] { -0.33f, 0.33f })
            foreach (float dz in new[] { -0.21f, 0.21f })
                foreach (float yy in new[] { y, y + 0.28f })
                    B("Valise_coin", t, cx + dx - 0.03f, yy, cz + dz - 0.03f, cx + dx + 0.03f, yy + 0.06f, cz + dz + 0.03f, mMetal, false);
        B("Valise_sangle_1", t, cx - 0.16f, y + 0.335f, cz - 0.215f, cx - 0.12f, y + 0.345f, cz + 0.215f, mNoir, false);
        B("Valise_sangle_2", t, cx + 0.12f, y + 0.335f, cz - 0.215f, cx + 0.16f, y + 0.345f, cz + 0.215f, mNoir, false);
        B("Valise_fermoir_1", t, cx - 0.2f, y + 0.12f, cz - 0.225f, cx - 0.14f, y + 0.24f, cz - 0.21f, mLaiton, false);
        B("Valise_fermoir_2", t, cx + 0.14f, y + 0.12f, cz - 0.225f, cx + 0.2f, y + 0.24f, cz - 0.21f, mLaiton, false);
        B("Valise_poignee_g", t, cx - 0.08f, y + 0.34f, cz - 0.02f, cx - 0.06f, y + 0.38f, cz + 0.02f, mNoir, false);
        B("Valise_poignee_d", t, cx + 0.06f, y + 0.34f, cz - 0.02f, cx + 0.08f, y + 0.38f, cz + 0.02f, mNoir, false);
        B("Valise_poignee_barre", t, cx - 0.08f, y + 0.38f, cz - 0.02f, cx + 0.08f, y + 0.41f, cz + 0.02f, mNoir, false);
        B("Valise_etiquette", t, cx + 0.2f, y + 0.345f, cz + 0.05f, cx + 0.3f, y + 0.35f, cz + 0.15f, mBlanc, false);
        var col = g.AddComponent<BoxCollider>();
        col.center = new Vector3(cx, y + 0.21f, cz);
        col.size = new Vector3(0.7f, 0.44f, 0.46f);
        g.AddComponent<Valise>();
    }

    static void Sapin(float x, float z)
    {
        Prim(PrimitiveType.Cylinder, "Yolka_tronc", new Vector3(x, F + 0.3f, z), new Vector3(0.12f, 0.3f, 0.12f), mBoisF);
        float[] rr = { 0.55f, 0.42f, 0.28f };
        float[] yy = { 0.3f, 0.85f, 1.35f };
        float[] hh = { 0.7f, 0.65f, 0.6f };
        for (int i = 0; i < 3; i++)
            Prim(PrimitiveType.Cylinder, "Yolka_etage", new Vector3(x, F + yy[i] + hh[i] * 0.5f, z), new Vector3(rr[i] * 2f, hh[i] * 0.5f, rr[i] * 2f), mSapin);
        Prim(PrimitiveType.Sphere, "Yolka_etoile", new Vector3(x, F + 2.0f, z), Vector3.one * 0.14f, mLampe);
        for (int k = 0; k < 14; k++)
        {
            float y = 0.5f + k * 0.11f, r = 0.5f - k * 0.025f, a = k * 2.4f;
            Prim(PrimitiveType.Sphere, "Yolka_boule", new Vector3(x + Mathf.Cos(a) * r, F + y, z + Mathf.Sin(a) * r), Vector3.one * 0.07f, k % 2 == 0 ? mLampe : mRouge);
        }
        Lamp("Lumiere_yolka", new Vector3(x, F + 1.2f, z), new Color(1f, 0.7f, 0.4f), 0.6f, 3.5f, false);
    }

    // ---------------------------------------------------------------- Cage d'escalier : on descend un étage (deux volées)
    static void Escalier()
    {
        float top = F + 2.7f;
        Wall("Mur_appart_cage", false, 9f, 0f, 7f, 0f, top + 0.15f, 0.3f, mFacade, mFacade, 0f,
            new[] { 5.2f, 6.1f, F, F + 2.1f });
        Wall("Mur_est_cage", false, 12.2f, 0f, 7f, 0f, top + 0.15f, 0.3f, mVert, mCreme, 1.5f,
            new[] { 5.2f, 6.1f, 0f, 2.1f }, new[] { 0.8f, 1.8f, 1.6f, 2.6f });
        Wall("Mur_sud_cage", true, 0f, 9f, 12.2f, 0f, top + 0.15f, 0.3f, mVert, mCreme, 1.5f);
        Wall("Mur_nord_cage", true, 7f, 9f, 12.2f, 0f, top + 0.15f, 0.3f, mVert, mCreme, 1.5f);
        Vitre(false, 12.2f, 0.8f, 1.8f, 1.6f, 2.6f);
        // Sol du rez-de-chaussée, palier de l'étage et palier intermédiaire
        B("Sol_cage_rdc", root, 9f, -0.1f, 0f, 12.2f, 0.02f, 7f, mBeton);
        B("Palier_etage", root, 9f, F - 0.15f, 4.6f, 12.2f, F, 7f, mBeton);
        B("Palier_intermediaire", root, 9f, 1.44f, 0f, 12.2f, 1.59f, 2.6f, mBeton);
        // Première volée (palier -> palier intermédiaire) : 8 marches vers le sud
        for (int i = 0; i < 8; i++)
        {
            float haut = F - (i + 1) * 0.176f;
            B("Marche_1_" + (i + 1), root, 9.3f, 1.45f, 4.6f - (i + 1) * 0.25f, 10.7f, haut, 4.6f - i * 0.25f, mBeton);
        }
        // Deuxième volée (palier intermédiaire -> rez-de-chaussée) : 9 marches vers le nord
        for (int i = 0; i < 9; i++)
        {
            float haut = 1.59f - (i + 1) * 0.176f;
            B("Marche_2_" + (i + 1), root, 10.9f, 0f, 2.6f + i * 0.25f, 12.1f, Mathf.Max(haut, 0.03f), 2.85f + i * 0.25f, mBeton);
        }
        // Garde-corps et séparation entre les deux volées
        B("Garde_corps_milieu", root, 10.7f, 1.5f, 2.6f, 10.85f, F + 0.9f, 4.6f, mMetal);
        B("Garde_corps_palier", root, 10.8f, F, 4.55f, 12.2f, F + 0.9f, 4.65f, mMetal);
        Lamp("Lumiere_cage_haut", new Vector3(10.6f, F + 2.2f, 5.8f), new Color(1f, 0.9f, 0.65f), 0.9f, 6f);
        LampMur("Lumiere_cage_milieu", new Vector3(10.6f, 3.2f, 0.35f), new Vector3(0f, 0f, 1f), new Color(1f, 0.9f, 0.65f), 0.8f, 6f);
        LampMur("Lumiere_cage_bas", new Vector3(11f, 2.2f, 6.65f), new Vector3(0f, 0f, -1f), new Color(1f, 0.9f, 0.65f), 0.8f, 6f);
        // Porte de l'immeuble (s'ouvre vers la rue)
        FairePorte("Porte_immeuble", false, 12.2f, 5.2f, 0.9f, 0f, 2.1f, 1f, false);
    }

    // ---------------------------------------------------------------- La rue : asphalte, immeubles éclairés, lampadaires
    static void Dehors()
    {
        B("Route", root, 14.3f, 0f, -120f, 19.3f, 0.02f, 120f, mAsphalte, false, 4f);
        B("Trottoir", root, 12.2f, 0f, -120f, 14.3f, 0.06f, 120f, mBeton, true, 2f);
        B("Trottoir_est", root, 19.3f, 0f, -120f, 21.8f, 0.06f, 120f, mBeton, true, 2f);
        // Grand immeuble en face, fenêtres éclairées
        B("Immeuble_en_face", root, 24f, 0f, -12f, 36f, 16f, 30f, mFacade, true, 3f);
        for (int etage = 0; etage < 6; etage++)
            for (int k = 0; k < 10; k++)
            {
                if ((etage * 7 + k * 3) % 4 == 0) continue;
                B("Fenetre_allumee", root, 23.95f, 1.5f + etage * 2.4f, -9f + k * 3.7f, 24f, 2.6f + etage * 2.4f, -8f + k * 3.7f, mFenetre, false);
            }
        // Lampadaires
        foreach (float z in new[] { -2f, 11f })
        {
            B("Lampadaire", root, 13.7f, 0f, z - 0.05f, 13.8f, 4.5f, z + 0.05f, mNoir, true);
            B("Lampadaire_bras", root, 13.75f, 4.45f, z - 0.03f, 14.0f, 4.5f, z + 0.03f, mNoir, false);
            Lamp("Lumiere_lampadaire", new Vector3(13.95f, 4.4f, z), new Color(1f, 0.85f, 0.55f), 1.5f, 10f);
        }
        Quartier();
    }

    // ---------------------------------------------------------------- Le quartier : immeubles, arbres, abribus, kiosque, voitures garées
    static void Immeuble(string nom, float x0, float z0, float x1, float z1, int etages, int teinte)
    {
        float h = etages * 2.9f;
        B(nom, root, x0, 0f, z0, x1, h, z1, mImm[teinte % 3], true, 11.6f);
        B(nom + "_toit", root, x0 - 0.25f, h, z0 - 0.25f, x1 + 0.25f, h + 0.35f, z1 + 0.25f, mBeton, false, 3f);
        B(nom + "_neige", root, x0 - 0.2f, h + 0.35f, z0 - 0.2f, x1 + 0.2f, h + 0.5f, z1 + 0.2f, mNeige, false, 4f);
    }

    static void Quartier()
    {
        // Côté est (en face de l'immeuble de Vadim) : la rue est bordée d'immeubles des deux côtés
        Immeuble("Immeuble_est_nord_1", 24f, -44f, 36f, -14f, 6, 1);
        Immeuble("Immeuble_est_nord_2", 24f, -80f, 36f, -46f, 5, 0);
        Immeuble("Immeuble_est_sud_1", 24f, 32f, 36f, 62f, 5, 2);
        Immeuble("Immeuble_est_sud_2", 24f, 64f, 36f, 100f, 6, 1);
        // Côté ouest (même côté que l'immeuble de Vadim), avec une cour de 6 m autour de son immeuble
        Immeuble("Immeuble_ouest_nord_1", -2f, -36f, 12.5f, -3.3f, 5, 0);   // collé à gauche de l'immeuble de Vadim (ruelle de 3 m)
        Immeuble("Immeuble_ouest_nord_2", -2f, -74f, 12.2f, -38f, 6, 2);
        Immeuble("Immeuble_ouest_sud_1", -2f, 13.4f, 12.5f, 44f, 5, 1);   // à droite : juste après la cour
        Immeuble("Immeuble_ouest_sud_2", -2f, 46f, 12.2f, 84f, 6, 0);
        // Grandes tours au loin (visibles dans la brume)
        Immeuble("Tour_est_1", 50f, -34f, 68f, -8f, 16, 2);
        Immeuble("Tour_est_2", 52f, 14f, 72f, 40f, 14, 0);
        Immeuble("Tour_est_3", 50f, 56f, 66f, 80f, 17, 1);
        Immeuble("Tour_ouest_1", -48f, -30f, -30f, -4f, 14, 1);
        Immeuble("Tour_ouest_2", -50f, 16f, -32f, 42f, 16, 2);

        // Prolongement de la rue : immeubles jusqu'au bout des deux côtés, immeubles qui ferment la rue aux deux extrémités,
        // et une deuxième rangée derrière les premiers pour qu'on ne voie plus jamais le vide sur les côtés
        Immeuble("Immeuble_ouest_nord_3", -2f, -116f, 12.2f, -76f, 5, 1);
        Immeuble("Immeuble_ouest_sud_3", -2f, 86f, 12.2f, 118f, 5, 2);
        Immeuble("Immeuble_est_nord_3", 24f, -116f, 36f, -82f, 6, 2);
        Immeuble("Immeuble_est_sud_3", 24f, 102f, 36f, 118f, 5, 0);
        Immeuble("Immeuble_fond_nord", -2f, -150f, 36f, -120f, 7, 1);
        Immeuble("Immeuble_fond_sud", -2f, 120f, 36f, 150f, 7, 2);
        float[] segZ = { -118f, -88f, -56f, -24f, 8f, 40f, 72f, 104f };
        for (int i = 0; i < segZ.Length; i++)
        {
            float z0 = segZ[i], z1 = (i + 1 < segZ.Length) ? segZ[i + 1] - 2f : 118f;
            Immeuble("Immeuble_arriere_ouest_" + i, -16f, z0, -4f, z1, 5 + (i % 3), (i + 1) % 3);
            Immeuble("Immeuble_arriere_est_" + i, 38f, z0, 48f, z1, 5 + ((i + 1) % 3), (i + 2) % 3);
        }

        // Lampadaires le long de la rue (les deux premiers sont dans la zone de jeu)
        foreach (float z in new[] { -20f, -38f, -56f, 29f, 47f, 65f })
        {
            B("Lampadaire", root, 13.7f, 0f, z - 0.05f, 13.8f, 4.5f, z + 0.05f, mNoir, true);
            B("Lampadaire_bras", root, 13.75f, 4.45f, z - 0.03f, 14.0f, 4.5f, z + 0.03f, mNoir, false);
            if (z == -20f || z == 29f)
                Lamp("Lumiere_lampadaire", new Vector3(13.95f, 4.4f, z), new Color(1f, 0.85f, 0.55f), 1.5f, 10f);
            else
                Prim(PrimitiveType.Sphere, "Lampe_lampadaire", new Vector3(13.95f, 4.4f, z), Vector3.one * 0.3f, mLampe);
        }

        // Arbres nus le long du trottoir est
        float[] zArbres = { -64f, -52f, -40f, -30f, -18f, -8f, 16f, 24f, 38f, 52f, 66f, 78f };
        for (int i = 0; i < zArbres.Length; i++)
            ArbreNu(20.6f, zArbres[i], 5.5f + (i % 3) * 0.7f, i);

        // Abribus devant l'immeuble en face
        float bx = 20.6f, bz = 20f;
        B("Abribus_fond", root, bx + 0.9f, 0.1f, bz - 1.8f, bx + 1.0f, 2.3f, bz + 1.8f, mVitre, false);
        B("Abribus_toit", root, bx - 0.6f, 2.3f, bz - 2.0f, bx + 1.2f, 2.4f, bz + 2.0f, mBlanc, false);
        B("Abribus_neige", root, bx - 0.6f, 2.4f, bz - 2.0f, bx + 1.2f, 2.5f, bz + 2.0f, mNeige, false, 4f);
        B("Abribus_poteau_1", root, bx - 0.55f, 0f, bz - 1.95f, bx - 0.47f, 2.3f, bz - 1.87f, mMetal, false);
        B("Abribus_poteau_2", root, bx - 0.55f, 0f, bz + 1.87f, bx - 0.47f, 2.3f, bz + 1.95f, mMetal, false);
        B("Abribus_banc", root, bx + 0.4f, 0.4f, bz - 1.4f, bx + 0.85f, 0.46f, bz + 1.4f, mBois, true);
        B("Abribus_panneau", root, bx - 0.3f, 2.6f, bz - 0.2f, bx - 0.25f, 3.6f, bz + 0.2f, mRouge, false);

        // Kiosque à journaux éclairé
        float kx = 20.2f, kz = -23f;
        B("Kiosque", root, kx, 0f, kz - 1.1f, kx + 1.8f, 2.3f, kz + 1.1f, mVert, true);
        B("Kiosque_vitrine", root, kx - 0.04f, 1.0f, kz - 0.8f, kx, 1.9f, kz + 0.8f, mFenetre, false);
        B("Kiosque_toit", root, kx - 0.25f, 2.3f, kz - 1.3f, kx + 2.0f, 2.45f, kz + 1.3f, mRouge, false);
        B("Kiosque_neige", root, kx - 0.2f, 2.45f, kz - 1.25f, kx + 1.95f, 2.55f, kz + 1.25f, mNeige, false, 4f);
        Lamp("Lumiere_kiosque", new Vector3(kx - 0.6f, 1.6f, kz), new Color(1f, 0.8f, 0.45f), 1.0f, 6f, false);

        // Voitures garées le long du trottoir est (sous la neige)
        VoitureGaree(18.2f, -16f, 90f, new Color(0.55f, 0.15f, 0.12f));
        VoitureGaree(18.2f, -30f, 270f, new Color(0.25f, 0.35f, 0.3f));
        VoitureGaree(18.2f, 27f, 90f, new Color(0.75f, 0.72f, 0.6f));
        VoitureGaree(18.2f, 41f, 270f, new Color(0.2f, 0.25f, 0.4f));
        VoitureGaree(18.2f, -48f, 90f, new Color(0.6f, 0.55f, 0.2f));
        VoitureGaree(18.2f, 58f, 270f, new Color(0.5f, 0.5f, 0.52f));
    }

    static void ArbreNu(float x, float z, float h, int graine)
    {
        var tronc = Prim(PrimitiveType.Cylinder, "Arbre_tronc", new Vector3(x, h / 2f, z), new Vector3(0.3f, h / 2f, 0.3f), mBoisF);
        tronc.AddComponent<CapsuleCollider>();
        for (int i = 0; i < 5; i++)
        {
            float a = (graine * 1.3f + i * 1.26f) * Mathf.Rad2Deg;
            float tilt = (35f + 8f * (i % 3)) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * Mathf.Sin(tilt), Mathf.Cos(tilt), Mathf.Sin(a * Mathf.Deg2Rad) * Mathf.Sin(tilt));
            Vector3 baseP = new Vector3(x, h * 0.62f + i * 0.45f, z);
            var br = Prim(PrimitiveType.Cylinder, "Arbre_branche", baseP + dir * 1.1f, new Vector3(0.1f, 1.1f, 0.1f), mBoisF);
            br.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
        }
        Prim(PrimitiveType.Sphere, "Arbre_neige", new Vector3(x, 0.15f, z), new Vector3(1.0f, 0.3f, 1.0f), mNeige);
    }

    static void VoitureGaree(float x, float z, float yaw, Color couleur)
    {
        var g = new GameObject("Voiture_garee").transform;
        g.SetParent(root, false);
        g.position = new Vector3(x, 0f, z);
        g.rotation = Quaternion.Euler(0f, yaw, 0f);
        var carro = Mat(couleur, 0.4f);
        PartieLocale(g, PrimitiveType.Cube, new Vector3(0f, 0.6f, 0f), new Vector3(4.1f, 0.6f, 1.7f), carro, Vector3.zero);
        PartieLocale(g, PrimitiveType.Cube, new Vector3(-0.2f, 1.1f, 0f), new Vector3(2.2f, 0.5f, 1.5f), carro, Vector3.zero);
        PartieLocale(g, PrimitiveType.Cube, new Vector3(-0.2f, 1.12f, 0f), new Vector3(2.0f, 0.38f, 1.56f), mNoir, Vector3.zero);
        PartieLocale(g, PrimitiveType.Cube, new Vector3(-0.2f, 1.38f, 0f), new Vector3(2.3f, 0.08f, 1.55f), mNeige, Vector3.zero);
        PartieLocale(g, PrimitiveType.Cube, new Vector3(1.4f, 0.93f, 0f), new Vector3(1.2f, 0.05f, 1.55f), mNeige, Vector3.zero);
        foreach (float px in new[] { 1.25f, -1.25f })
            foreach (float pz in new[] { 0.85f, -0.85f })
                PartieLocale(g, PrimitiveType.Cylinder, new Vector3(px, 0.3f, pz), new Vector3(0.6f, 0.1f, 0.6f), mNoir, new Vector3(90f, 0f, 0f));
        var col = g.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.7f, 0f);
        col.size = new Vector3(4.2f, 1.4f, 1.8f);
    }

    static void PartieLocale(Transform g, PrimitiveType t, Vector3 lp, Vector3 ls, Material m, Vector3 euler)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = "Partie";
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(g, false);
        go.transform.localPosition = lp;
        go.transform.localScale = ls;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
    }

    // ---------------------------------------------------------------- Maman (volumes simples)
    static Transform Mere()
    {
        var g = new GameObject("Maman").transform;
        g.SetParent(root, false);
        g.position = new Vector3(0f, F, 0f);
        B("Maman_jupe", g, -0.2f, 0f, -0.14f, 0.2f, 0.8f, 0.14f, mBoisF, false);
        B("Maman_gilet", g, -0.22f, 0.8f, -0.15f, 0.22f, 1.35f, 0.15f, mManteau, false);
        B("Maman_bras_g", g, -0.3f, 0.85f, -0.07f, -0.22f, 1.3f, 0.07f, mManteau, false);
        B("Maman_bras_d", g, 0.22f, 0.85f, -0.07f, 0.3f, 1.3f, 0.07f, mManteau, false);
        B("Maman_tete", g, -0.12f, 1.35f, -0.12f, 0.12f, 1.6f, 0.12f, mPeau, false);
        B("Maman_cheveux", g, -0.14f, 1.52f, -0.14f, 0.14f, 1.66f, 0.14f, mCheveux, false);
        B("Maman_chignon", g, -0.08f, 1.64f, -0.08f, 0.08f, 1.74f, 0.08f, mCheveux, false);
        return g;
    }

    // ---------------------------------------------------------------- Joueur, intro, limites, zone sans neige
    static GameObject Joueur()
    {
        var j = new GameObject("Joueur");
        j.transform.position = new Vector3(0.75f, F + 0.05f, 1.6f);
        var cc = j.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.28f; cc.center = new Vector3(0f, 0.9f, 0f); cc.stepOffset = 0.3f; cc.skinWidth = 0.03f;
        var tete = new GameObject("Tete");
        tete.transform.SetParent(j.transform, false);
        tete.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        tete.tag = "MainCamera";
        var cam = tete.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 70f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.6f, 0.65f, 0.75f);
        tete.AddComponent<AudioListener>();
        var fps = j.AddComponent<SimpleFPS>();
        fps.tete = tete.transform;
        j.AddComponent<ChuteDeNeige>();
        j.AddComponent<InventaireUI>();
        // Bruits de pas : bois dans l'appartement, béton dans l'escalier (sous le niveau F), neige dans la rue
        var pas = j.AddComponent<BruitsDePas>();
        pas.seuilDalleY = F - 0.5f;
        pas.tuileXMax = -1f;
        // Voitures qui passent de temps en temps dans la rue
        var amb = new GameObject("Ambiance_voitures");
        amb.transform.SetParent(root, false);
        amb.AddComponent<AmbianceVoitures>();
        return j;
    }

    static GameObject Pt(string n, Vector3 p)
    {
        var g = new GameObject(n);
        g.transform.SetParent(root, false);
        g.transform.position = p;
        return g;
    }

    static void Intro(GameObject j, Transform mere, Transform voiture)
    {
        var go = new GameObject("IntroMoscou");
        go.transform.SetParent(root, false);
        var intro = go.AddComponent<IntroMoscou>();
        intro.joueur = j.transform;
        intro.tete = j.transform.Find("Tete");
        intro.mere = mere;
        intro.voiture = voiture;
        intro.lit = Pt("Repere_lit", new Vector3(0.75f, F, 1.6f)).transform;
        intro.lit.rotation = Quaternion.Euler(0f, 90f, 0f);
        intro.pointLit = intro.lit;
        intro.pointDebout = Pt("Repere_debout", new Vector3(1.7f, F + 0.05f, 1.1f)).transform;
        intro.pointMereChevet = Pt("Repere_mere_chevet", new Vector3(1.7f, F, 2.1f)).transform;
        intro.pointMereCouloir = Pt("Repere_mere_couloir", new Vector3(1.85f, F, 3.95f)).transform;
        intro.pointMereEntree = Pt("Repere_mere_entree", new Vector3(8.0f, F, 5.4f)).transform;
        intro.sceneSuivante = "Maison";
    }

    static void Limites()
    {
        var lim = new GameObject("Limite_exploration");
        lim.transform.SetParent(root, false);
        Mur(lim.transform, new Vector3(11f, 5f, -5.5f), new Vector3(30f, 10f, 1f));
        Mur(lim.transform, new Vector3(11f, 5f, 13.5f), new Vector3(30f, 10f, 1f));
        Mur(lim.transform, new Vector3(24.5f, 5f, 4f), new Vector3(1f, 10f, 20f));
        Mur(lim.transform, new Vector3(-1.5f, 5f, 4f), new Vector3(1f, 10f, 20f));
        var s = lim.AddComponent<LimiteExploration>();
        s.xMin = -1f; s.xMax = 24f; s.zMin = -5f; s.zMax = 13f; s.marge = 3f;
        s.message = "Papa m'attend dans la voiture.";
    }

    static void Mur(Transform p, Vector3 c, Vector3 size)
    {
        var go = new GameObject("Mur_invisible");
        go.transform.SetParent(p, false);
        go.transform.position = c;
        go.AddComponent<BoxCollider>().size = size;
    }

    static void Zone()
    {
        var z = new GameObject("Zone_interieure_neige");
        z.transform.SetParent(root, false);
        var b = z.AddComponent<BoxCollider>();
        b.isTrigger = true;
        b.center = new Vector3(6.1f, 3f, 3.5f);
        b.size = new Vector3(12.2f, 6.3f, 7f);
    }
}
