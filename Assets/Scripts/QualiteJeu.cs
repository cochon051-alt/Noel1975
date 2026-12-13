using System.Collections;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Qualité graphique pour les PC peu puissants. S'installe tout seul au lancement du jeu (aucun objet à placer dans la scène).
/// F10 change de niveau : Élevée (comme avant) > Moyenne > Basse. Le choix est mémorisé. Au tout premier lancement, un PC jugé faible démarre en Basse.
///
///  Élevée  : rien ne change.
///  Moyenne : arbres visibles jusqu'à 120 m (45 m quand on est dans la maison), 55 % des arbres de décor au-delà de 20 m, ombres dures et plus courtes,
///            1 seule lumière de la maison avec ombres, 5 lumières par objet, rendu à 90 %, ombres douces coupées.
///  Basse   : arbres visibles jusqu'à 60 m (28 m dans la maison), 15 % des arbres de décor au-delà de 12 m, plus aucune ombre en temps réel,
///            3 lumières par objet au plus, SSAO coupé, relief des matériaux (normal maps) coupé, textures en demi-résolution,
///            rendu à 75 %, pas d'anticrénelage, reflet des miroirs plus court, caméra jusqu'à 140 m.
///  Tout ce qui est à moins de PROCHE_MOYENNE / PROCHE_BASSE (20 / 12 m) reste en place. Au-delà, les arbres sont éclaircis, même ceux qui ont une collision
///  (on ne peut de toute façon pas les toucher d'aussi loin : ils réapparaissent dès qu'on s'approche).
///  Les réglages du rendu URP et du SSAO sont remis comme avant à la fermeture du jeu.
///  Pour régler plus finement : voir les constantes ci-dessous (distances, pourcentages).
/// </summary>
public class QualiteJeu : MonoBehaviour
{
    public enum Niveau { Elevee = 0, Moyenne = 1, Basse = 2 }

    // --- réglages
    const string CLE = "qualite_jeu";
    const float PROCHE_MOYENNE = 20f, PROCHE_BASSE = 12f;       // en dessous, rien n'est retiré
    const float RAYON_MOYENNE = 120f, RAYON_BASSE = 60f;        // au-delà : arbres et buissons non dessinés (dehors)
    const float RAYON_MOYENNE_DEDANS = 45f, RAYON_BASSE_DEDANS = 28f;   // idem quand le joueur est dans la maison (on ne voit la forêt que par les fenêtres)
    const int POURCENT_MOYENNE = 55, POURCENT_BASSE = 15;       // part des arbres de décor gardés entre la zone proche et le rayon
    const float CAMERA_MOYENNE = 380f, CAMERA_BASSE = 140f;     // distance de vue de la caméra du joueur (le brouillard cache déjà le reste)
    const int LIMITE_TEXTURES_BASSE = 1;                        // 1 = textures en demi-résolution en Basse (0 pour ne pas y toucher)
    const bool COUPER_RELIEF_BASSE = true;                      // en Basse : plus de normal maps (relief des murs, sols, meubles)
    const bool COUPER_SSAO_BASSE = true;                        // en Basse : plus d'occlusion ambiante (SSAO)

    public static Niveau Actuel { get; private set; }
    static QualiteJeu instance;
    static bool indiceMontre;

    class Deco
    {
        public Renderer r;
        public float x, z;
        public bool collider;
        public int pct;
        public ShadowCastingMode ombre0;
        public bool visible = true;
    }

    readonly List<Deco> decor = new List<Deco>();
    readonly Dictionary<Light, LightShadows> lumieres = new Dictionary<Light, LightShadows>();
    readonly Dictionary<Camera, float> cameras = new Dictionary<Camera, float>();
    readonly Dictionary<MiroirReflet, float> miroirs = new Dictionary<MiroirReflet, float>();
    readonly Dictionary<GestionOmbres, KeyValuePair<int, LightShadows>> budgets = new Dictionary<GestionOmbres, KeyValuePair<int, LightShadows>>();
    Transform groupeLumieres;
    Collider[] zoneInterieure;

    // rendu URP (par réflexion : le script compile même sans URP) : valeurs d'origine à remettre
    object urp;
    readonly Dictionary<string, object> urp0 = new Dictionary<string, object>();
    static readonly string[] NOMS_URP = { "renderScale", "msaaSampleCount", "supportsSoftShadows", "maxAdditionalLightsCount",
        "supportsMainLightShadows", "supportsAdditionalLightShadows", "additionalLightsShadowmapResolution",
        "mainLightShadowmapResolution", "shadowDistance", "shadowCascadeCount" };
    readonly List<KeyValuePair<object, bool>> ssao = new List<KeyValuePair<object, bool>>();
    readonly List<Material> sansRelief = new List<Material>();
    readonly List<Material> bufferMat = new List<Material>();
    int mip0;

    // réglages d'origine du projet
    ShadowQuality shadows0;
    float shadowDistance0;
    int pixelLights0, aa0;

    float messageFin;
    string message = "";
    GUIStyle style;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Demarrer()
    {
        if (instance != null) return;
        var go = new GameObject("QualiteJeu");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<QualiteJeu>();
    }

    void Awake()
    {
        shadows0 = QualitySettings.shadows;
        shadowDistance0 = QualitySettings.shadowDistance;
        pixelLights0 = QualitySettings.pixelLightCount;
        aa0 = QualitySettings.antiAliasing;
        mip0 = QualitySettings.globalTextureMipmapLimit;
        urp = GraphicsSettings.currentRenderPipeline;
        if (urp != null)
            foreach (var nom in NOMS_URP)
            {
                object v;
                if (LireURP(nom, out v)) urp0[nom] = v;
            }

        // premier lancement : un PC faible démarre en Basse, les autres gardent la qualité d'origine
        bool faible = SystemInfo.graphicsMemorySize < 2000 || SystemInfo.processorCount <= 4 || SystemInfo.systemMemorySize < 6000;
        int defaut = faible ? (int)Niveau.Basse : (int)Niveau.Elevee;
        Actuel = (Niveau)Mathf.Clamp(PlayerPrefs.GetInt(CLE, defaut), 0, 2);

        SceneManager.sceneLoaded += SceneChargee;
        Relancer();
        if (!indiceMontre)
        {
            indiceMontre = true;
            Annoncer(Langue.T("F10 : changer la qualité graphique") + "  (" + NomNiveau() + ")", 6f);
        }
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= SceneChargee;
        ToutRemettre();
    }

    void OnApplicationQuit()
    {
        ToutRemettre();
    }

    // Remet les réglages d'origine (important dans l'éditeur, où les réglages du rendu restent modifiés après l'arrêt du jeu)
    void ToutRemettre()
    {
        RemettreRelief();
        foreach (var kv in urp0) EcrireURP(kv.Key, kv.Value);
        foreach (var kv in ssao) ActiverFeature(kv.Key, kv.Value);
        QualitySettings.shadows = shadows0;
        QualitySettings.shadowDistance = shadowDistance0;
        QualitySettings.pixelLightCount = pixelLights0;
        QualitySettings.antiAliasing = aa0;
        QualitySettings.globalTextureMipmapLimit = mip0;
    }

    // ------------------------------------------------------------------ outils réflexion (rendu URP)
    bool LireURP(string nom, out object v)
    {
        v = null;
        try
        {
            var p = urp.GetType().GetProperty(nom, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p == null || !p.CanRead) return false;
            v = p.GetValue(urp, null);
            return v != null;
        }
        catch { return false; }
    }

    void EcrireURP(string nom, object v)
    {
        if (urp == null || v == null) return;
        try
        {
            var p = urp.GetType().GetProperty(nom, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p == null || !p.CanWrite) return;
            p.SetValue(urp, v, null);
        }
        catch { }
    }

    // Valeur voulue selon le niveau (Élevée = valeur d'origine). Une propriété absente de ce rendu est ignorée.
    void Poser(string nom, object basse, object moyenne)
    {
        object orig;
        if (!urp0.TryGetValue(nom, out orig)) return;
        var n = Actuel;
        EcrireURP(nom, n == Niveau.Basse ? basse : n == Niveau.Moyenne ? moyenne : orig);
    }

    void AppliquerURP()
    {
        if (urp == null) return;
        object o;
        int aaOrig = urp0.TryGetValue("msaaSampleCount", out o) ? (int)o : 1;
        float distOrig = urp0.TryGetValue("shadowDistance", out o) ? (float)o : 40f;
        Poser("renderScale", 0.75f, 0.9f);
        Poser("msaaSampleCount", 1, Mathf.Min(aaOrig, 2));
        Poser("supportsSoftShadows", false, false);
        Poser("maxAdditionalLightsCount", 3, 5);
        Poser("supportsMainLightShadows", false, true);
        Poser("supportsAdditionalLightShadows", false, true);
        Poser("additionalLightsShadowmapResolution", 1024, 2048);
        Poser("mainLightShadowmapResolution", 1024, 1024);
        Poser("shadowDistance", 20f, Mathf.Min(distOrig, 35f));
        Poser("shadowCascadeCount", 1, 1);
    }

    void ActiverFeature(object feature, bool actif)
    {
        try { feature.GetType().GetMethod("SetActive", BindingFlags.Public | BindingFlags.Instance).Invoke(feature, new object[] { actif }); }
        catch { }
    }

    void CollecterSSAO()
    {
        if (ssao.Count > 0 || urp == null) return;
        try
        {
            var champ = urp.GetType().GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            var liste = champ != null ? champ.GetValue(urp) as System.Array : null;
            if (liste == null) return;
            foreach (var rd in liste)
            {
                if (rd == null) continue;
                var pf = rd.GetType().GetProperty("rendererFeatures", BindingFlags.Public | BindingFlags.Instance);
                var feats = pf != null ? pf.GetValue(rd, null) as System.Collections.IEnumerable : null;
                if (feats == null) continue;
                foreach (var f in feats)
                {
                    if (f == null || !f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion")) continue;
                    var pa = f.GetType().GetProperty("isActive", BindingFlags.Public | BindingFlags.Instance);
                    bool actif = pa == null || (bool)pa.GetValue(f, null);
                    ssao.Add(new KeyValuePair<object, bool>(f, actif));
                }
            }
        }
        catch { }
    }

    void AppliquerSSAO()
    {
        CollecterSSAO();
        bool couper = COUPER_SSAO_BASSE && Actuel == Niveau.Basse;
        foreach (var kv in ssao) ActiverFeature(kv.Key, couper ? false : kv.Value);
    }

    // Relief des matériaux (normal maps) : coupé en Basse, remis ensuite
    void AppliquerRelief()
    {
        if (!(COUPER_RELIEF_BASSE && Actuel == Niveau.Basse)) { RemettreRelief(); return; }
        if (sansRelief.Count > 0) return;
        var vus = new HashSet<Material>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r == null || r is ParticleSystemRenderer) continue;
            r.GetSharedMaterials(bufferMat);
            foreach (var m in bufferMat)
            {
                if (m == null || !vus.Add(m)) continue;
                if (m.IsKeywordEnabled("_NORMALMAP")) { m.DisableKeyword("_NORMALMAP"); sansRelief.Add(m); }
            }
        }
    }

    void RemettreRelief()
    {
        foreach (var m in sansRelief) if (m != null) m.EnableKeyword("_NORMALMAP");
        sansRelief.Clear();
    }

    bool JoueurDansMaison(Vector3 p)
    {
        if (zoneInterieure == null)
        {
            var z = GameObject.Find("Zone_interieure_neige");
            zoneInterieure = z != null ? z.GetComponents<Collider>() : new Collider[0];
        }
        foreach (var c in zoneInterieure) if (c != null && c.bounds.Contains(p)) return true;
        return false;
    }

    void SceneChargee(Scene s, LoadSceneMode mode)
    {
        Relancer();
    }

    void Relancer()
    {
        StopAllCoroutines();
        StartCoroutine(Boucle());
    }

    string NomNiveau()
    {
        string cle = Actuel == Niveau.Basse ? "Qualité graphique : Basse" : Actuel == Niveau.Moyenne ? "Qualité graphique : Moyenne" : "Qualité graphique : Élevée";
        return Langue.T(cle);
    }

    void Annoncer(string texte, float duree)
    {
        message = texte;
        messageFin = Time.unscaledTime + duree;
    }

    // ------------------------------------------------------------------ boucle : on attend une image que la scène soit prête, puis on surveille
    IEnumerator Boucle()
    {
        yield return null;
        Collecter();
        Appliquer();
        float prochainLourd = Time.unscaledTime + 2f;
        var attente = new WaitForSecondsRealtime(0.3f);
        while (true)
        {
            yield return attente;
            MajDecor();
            if (Time.unscaledTime >= prochainLourd)
            {
                prochainLourd = Time.unscaledTime + 2f;
                AppliquerLumieresEtCameras();       // attrape aussi les lumières et caméras créées plus tard
            }
        }
    }

    void Collecter()
    {
        RemettreRelief();
        zoneInterieure = null;
        decor.Clear();
        lumieres.Clear();
        cameras.Clear();
        miroirs.Clear();
        budgets.Clear();

        var foret = GameObject.Find("Foret");
        if (foret != null)
        {
            foreach (var r in foret.GetComponentsInChildren<MeshRenderer>(true))
            {
                Vector3 p = r.transform.position;
                long h = (long)Mathf.FloorToInt(p.x * 3.1f) * 73856093L ^ (long)Mathf.FloorToInt(p.z * 3.1f) * 19349663L;
                bool col = r.GetComponent<Collider>() != null;
                if (!col && r.name == "Feuillage" && r.transform.parent != null)
                {
                    // le feuillage d'un sapin suit son tronc : si le tronc a une collision, le feuillage ne disparaît pas non plus
                    int i = r.transform.GetSiblingIndex();
                    if (i > 0)
                    {
                        var prec = r.transform.parent.GetChild(i - 1);
                        if (prec.name == "Tronc" && prec.GetComponent<Collider>() != null) col = true;
                    }
                }
                decor.Add(new Deco { r = r, x = p.x, z = p.z, collider = col, pct = (int)(System.Math.Abs(h) % 100L), ombre0 = r.shadowCastingMode });
            }
        }
        var g = GameObject.Find("Lumieres");
        groupeLumieres = g != null ? g.transform : null;
        foreach (var m in Object.FindObjectsByType<MiroirReflet>(FindObjectsSortMode.None)) miroirs[m] = m.farClip;
        foreach (var o in Object.FindObjectsByType<GestionOmbres>(FindObjectsSortMode.None)) budgets[o] = new KeyValuePair<int, LightShadows>(o.maxLumieresAvecOmbres, o.qualite);
    }

    // ------------------------------------------------------------------ application d'un niveau
    void Appliquer()
    {
        var n = Actuel;
        if (n == Niveau.Basse)
        {
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.pixelLightCount = Mathf.Min(pixelLights0, 2);
            QualitySettings.antiAliasing = 0;
        }
        else if (n == Niveau.Moyenne)
        {
            QualitySettings.shadows = shadows0 == ShadowQuality.Disable ? ShadowQuality.Disable : ShadowQuality.HardOnly;
            QualitySettings.shadowDistance = Mathf.Min(shadowDistance0, 35f);
            QualitySettings.pixelLightCount = Mathf.Min(pixelLights0, 3);
            QualitySettings.antiAliasing = Mathf.Min(aa0, 2);
        }
        else
        {
            QualitySettings.shadows = shadows0;
            QualitySettings.shadowDistance = shadowDistance0;
            QualitySettings.pixelLightCount = pixelLights0;
            QualitySettings.antiAliasing = aa0;
        }

        // ombre des arbres et buissons : supprimée en Moyenne pour tout ce qui n'est pas un arbre « solide » (buissons, souches, décor)
        foreach (var d in decor)
        {
            if (d.r == null) continue;
            d.r.shadowCastingMode = (n == Niveau.Moyenne && !d.collider) ? ShadowCastingMode.Off : d.ombre0;
        }

        // les lumières de la maison choisies par GestionOmbres : 3 / 1 / 0 avec ombres
        foreach (var kv in budgets)
        {
            var o = kv.Key;
            if (o == null) continue;
            o.maxLumieresAvecOmbres = n == Niveau.Basse ? 0 : n == Niveau.Moyenne ? Mathf.Min(kv.Value.Key, 1) : kv.Value.Key;
            o.qualite = n == Niveau.Moyenne ? LightShadows.Hard : kv.Value.Value;
        }

        QualitySettings.globalTextureMipmapLimit = n == Niveau.Basse ? LIMITE_TEXTURES_BASSE : mip0;
        AppliquerURP();
        AppliquerSSAO();
        AppliquerRelief();
        AppliquerLumieresEtCameras();
        MajDecor();
    }

    void AppliquerLumieresEtCameras()
    {
        var n = Actuel;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l == null) continue;
            if (groupeLumieres != null && l.transform.IsChildOf(groupeLumieres)) continue;     // celles-là sont gérées par GestionOmbres
            LightShadows o;
            if (!lumieres.TryGetValue(l, out o)) { o = l.shadows; lumieres[l] = o; }
            if (n == Niveau.Basse) l.shadows = LightShadows.None;
            else if (n == Niveau.Moyenne && l.type == LightType.Directional && o != LightShadows.None) l.shadows = LightShadows.Hard;
            else l.shadows = o;
        }

        foreach (var c in Camera.allCameras)
        {
            if (c == null) continue;
            float o;
            if (!cameras.TryGetValue(c, out o))
            {
                if (c.farClipPlane < 900f) continue;     // on ne touche que la caméra du joueur (distance par défaut), pas la caméra aérienne ni le reflet
                o = c.farClipPlane;
                cameras[c] = o;
            }
            c.farClipPlane = n == Niveau.Basse ? Mathf.Min(o, CAMERA_BASSE) : n == Niveau.Moyenne ? Mathf.Min(o, CAMERA_MOYENNE) : o;
        }

        foreach (var kv in miroirs)
        {
            if (kv.Key == null) continue;
            kv.Key.farClip = n == Niveau.Basse ? Mathf.Min(kv.Value, 12f) : kv.Value;
        }
    }

    // Distance d'affichage des arbres et buissons (appelé 3 fois par seconde)
    void MajDecor()
    {
        if (decor.Count == 0) return;
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 c = cam.transform.position;
        var n = Actuel;
        bool dedans = n != Niveau.Elevee && JoueurDansMaison(c);
        float rayon = n == Niveau.Basse ? (dedans ? RAYON_BASSE_DEDANS : RAYON_BASSE)
                    : n == Niveau.Moyenne ? (dedans ? RAYON_MOYENNE_DEDANS : RAYON_MOYENNE) : float.PositiveInfinity;
        float r2 = rayon * rayon;
        int seuil = n == Niveau.Basse ? POURCENT_BASSE : n == Niveau.Moyenne ? POURCENT_MOYENNE : 101;
        float proche = n == Niveau.Basse ? PROCHE_BASSE : PROCHE_MOYENNE;
        float p2 = proche * proche;
        foreach (var d in decor)
        {
            if (d.r == null) continue;
            float dx = d.x - c.x, dz = d.z - c.z;
            float s = dx * dx + dz * dz;
            bool vis = s <= r2 && (s <= p2 || d.pct < seuil || (d.collider && n == Niveau.Elevee));
            if (vis != d.visible)
            {
                d.visible = vis;
                d.r.enabled = vis;
            }
        }
    }

    // ------------------------------------------------------------------ F10 et message à l'écran
    void Update()
    {
        bool touche;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        touche = k != null && k.f10Key.wasPressedThisFrame;
#else
        touche = Input.GetKeyDown(KeyCode.F10);
#endif
        if (touche) Changer();
    }

    void Changer()
    {
        Actuel = (Niveau)(((int)Actuel + 1) % 3);
        PlayerPrefs.SetInt(CLE, (int)Actuel);
        PlayerPrefs.Save();
        Appliquer();
        Annoncer(NomNiveau(), 3.5f);
    }

    // Appelé par le menu pause (bouton « Qualité graphique »)
    public static void Suivant()
    {
        if (instance != null) instance.Changer();
    }

    void OnGUI()
    {
        if (Time.unscaledTime > messageFin || message == "") return;
        if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerLeft };
        style.fontSize = Mathf.Max(12, Mathf.RoundToInt(Screen.height * 0.024f));
        var r = new Rect(Screen.width * 0.015f, Screen.height * 0.9f, Screen.width * 0.7f, Screen.height * 0.08f);
        style.normal.textColor = new Color(0f, 0f, 0f, 0.9f);
        GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), message, style);
        style.normal.textColor = new Color(1f, 0.95f, 0.8f, 1f);
        GUI.Label(r, message, style);
    }
}
