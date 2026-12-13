using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Sauvegarde de la partie (menu pause > Sauvegarder, menu de début > Continuer).
/// À l'ouverture de la maison on note l'état de départ ; la sauvegarde garde ce qui a changé, l'état des énigmes,
/// l'inventaire et la position du joueur. Piotrov, lui, reprend sa routine depuis le début.
/// </summary>
public static class Sauvegarde
{
    [Serializable] public class Etat { public int i, parent; public bool actif, col, rend, lum; public Vector3 p, s; public Quaternion r; }
    [Serializable] public class Champ { public int i; public string type, nom, valeur; }
    [Serializable] public class Donnees
    {
        public int nombre, empreinte, selection;
        public string[] noms; public Color[] couleurs;
        public bool courant, corps, valise, planche, scie, trappe, regles, entre, porteEntreeVerrouillee, liberee;
        public Vector3 position; public float orientation, duree;
        public List<Etat> etats = new List<Etat>();
        public List<Champ> champs = new List<Champ>();
    }

    static readonly HashSet<string> TYPES = new HashSet<string>
    {
        "Porte", "Deplacable", "PlancheMobile", "Trappe", "TrappeGrenier", "Echelle", "MeubleOuvrant", "MiroirArmoire", "VisMiroir",
        "VisBoitier", "BoitierElectrique", "EmplacementFusible", "EmplacementObjet", "EmplacementRadio", "BoiteAOutils", "ScieDansBoite",
        "TeteDeCerf", "TeteAuSol", "Radio", "CadranFusible", "ValiseOuvrable", "Valise", "Ramassable", "VerrouDouble", "CadenasPorte",
        "TetePoupee", "SoupeMarmite"
    };

    static string Fichier { get { return Path.Combine(Application.persistentDataPath, "sauvegarde.json"); } }
    public static bool Existe { get { return File.Exists(Fichier); } }

    static readonly List<Transform> objets = new List<Transform>();
    static readonly List<Etat> depart = new List<Etat>();
    static int empreinte;
    static Donnees enAttente;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Brancher() { SceneManager.sceneLoaded -= SceneChargee; SceneManager.sceneLoaded += SceneChargee; }

    static void SceneChargee(Scene scene, LoadSceneMode mode)
    {
        var j = GameObject.Find("Joueur");
        if (j == null || GameObject.Find("Maison_RDC") == null) return;
        objets.Clear(); depart.Clear(); empreinte = 17;
        foreach (var r in scene.GetRootGameObjects()) Parcourir(r.transform);
        for (int i = 0; i < objets.Count; i++) depart.Add(Lire(i, new Dictionary<Transform, int>()));
        var index = Index();
        for (int i = 0; i < objets.Count; i++) depart[i].parent = Parent(objets[i], index);
        if (enAttente != null) new GameObject("Sauvegarde_chargement").AddComponent<Chargement>();
    }

    static void Parcourir(Transform t)
    {
        if (t.name == "Joueur" || t.name == "Voiture_arrivee" || t.name == "FinDeJeu" || t.name == "Sauvegarde_chargement"
            || t.GetComponent<PiotrovRoutine>() != null) return;
        objets.Add(t);
        foreach (char c in t.name) empreinte = unchecked(empreinte * 31 + c);
        foreach (Transform e in t) Parcourir(e);
    }

    static Dictionary<Transform, int> Index()
    {
        var d = new Dictionary<Transform, int>();
        for (int i = 0; i < objets.Count; i++) if (objets[i] != null) d[objets[i]] = i;
        return d;
    }

    static int Parent(Transform t, Dictionary<Transform, int> index)
    {
        int p;
        return t.parent != null && index.TryGetValue(t.parent, out p) ? p : -1;
    }

    static Etat Lire(int i, Dictionary<Transform, int> index)
    {
        var t = objets[i];
        var c = t.GetComponent<Collider>(); var r = t.GetComponent<Renderer>(); var l = t.GetComponent<Light>();
        return new Etat
        {
            i = i, parent = Parent(t, index), actif = t.gameObject.activeSelf,
            col = c != null && c.enabled, rend = r != null && r.enabled, lum = l != null && l.enabled,
            p = t.localPosition, r = t.localRotation, s = t.localScale
        };
    }

    // ------------------------------------------------------------------ écrire
    public static bool Sauver(out string message)
    {
        message = "Impossible de sauvegarder maintenant.";
        var j = GameObject.Find("Joueur");
        if (j == null || objets.Count == 0 || FinDeJeu.Instance == null) return false;
        var cc = j.GetComponent<CharacterController>();
        if (cc == null || !cc.enabled) return false;      // caché, dans la voiture ou en cinématique

        var d = new Donnees
        {
            nombre = objets.Count, empreinte = empreinte, selection = Inventaire.selection,
            noms = (string[])Inventaire.noms.Clone(), couleurs = (Color[])Inventaire.couleurs.Clone(),
            courant = BoitierElectrique.CourantRetabli, corps = BacheCorps.Decouvert, valise = DepotValise.ValiseDeposee,
            planche = PlancheMobile.PlancheEnPlace, scie = ScieDansBoite.ScieEnPlace, trappe = TrappeGrenier.TrappeFermee, regles = PresentationPiotrov.DejaVue,
            position = j.transform.position, orientation = j.transform.eulerAngles.y, duree = FinDeJeu.Instance.Duree
        };
        var a = j.GetComponent<ArriveeMaison>();
        d.entre = LireBool(a, "estEntre");
        d.porteEntreeVerrouillee = LireBool(a, "porteVerrouillee");
        d.liberee = LireBool(a, "liberee");

        var index = Index();
        for (int i = 0; i < objets.Count; i++)
        {
            var t = objets[i];
            if (t == null) continue;
            var e = Lire(i, index);
            var o = depart[i];
            if (e.actif != o.actif || e.col != o.col || e.rend != o.rend || e.lum != o.lum || e.parent != o.parent
                || (e.p - o.p).sqrMagnitude > 1e-8f || (e.s - o.s).sqrMagnitude > 1e-8f || Quaternion.Angle(e.r, o.r) > 0.05f)
                d.etats.Add(e);
            foreach (var m in t.GetComponents<MonoBehaviour>())
            {
                if (m == null || !TYPES.Contains(m.GetType().Name)) continue;
                foreach (var f in Champs(m))
                    d.champs.Add(new Champ { i = i, type = m.GetType().Name, nom = f.Name, valeur = Ecrire(f.GetValue(m)) });
            }
        }
        try { File.WriteAllText(Fichier, JsonUtility.ToJson(d)); }
        catch (Exception ex) { Debug.LogError("Sauvegarde impossible : " + ex.Message); return false; }
        message = "Partie sauvegardée.";
        return true;
    }

    static bool LireBool(object o, string nom)
    {
        if (o == null) return false;
        var f = o.GetType().GetField(nom, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        return f != null && (bool)f.GetValue(o);
    }

    static IEnumerable<FieldInfo> Champs(MonoBehaviour m)
    {
        foreach (var f in m.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        {
            var t = f.FieldType;
            if (t == typeof(bool) || t == typeof(int) || t == typeof(float) || t == typeof(string) || t == typeof(Vector3) || t.IsEnum)
                yield return f;
        }
    }

    static string Ecrire(object v)
    {
        var c = CultureInfo.InvariantCulture;
        if (v == null) return "";
        if (v is Vector3) { var p = (Vector3)v; return p.x.ToString("R", c) + "|" + p.y.ToString("R", c) + "|" + p.z.ToString("R", c); }
        if (v is Enum) return Convert.ToInt32(v).ToString(c);
        if (v is float) return ((float)v).ToString("R", c);
        return Convert.ToString(v, c);
    }

    static object Convertir(string s, Type t)
    {
        var c = CultureInfo.InvariantCulture;
        if (t == typeof(string)) return s;
        if (t == typeof(bool)) return bool.Parse(s);
        if (t == typeof(int)) return int.Parse(s, c);
        if (t == typeof(float)) return float.Parse(s, c);
        if (t.IsEnum) return Enum.ToObject(t, int.Parse(s, c));
        var m = s.Split('|');
        return new Vector3(float.Parse(m[0], c), float.Parse(m[1], c), float.Parse(m[2], c));
    }

    // ------------------------------------------------------------------ relire
    /// <summary>Prépare la reprise : il reste à charger la scène de la maison.</summary>
    public static bool Preparer()
    {
        try { enAttente = JsonUtility.FromJson<Donnees>(File.ReadAllText(Fichier)); }
        catch (Exception ex) { Debug.LogWarning("Sauvegarde illisible : " + ex.Message); enAttente = null; }
        if (enAttente == null) return false;
        Inventaire.Vider();
        ArriveeMaison.Redemarrage = true;
        PresentationPiotrov.DejaVue = enAttente.regles;     // sinon Piotrov redonne les règles
        Time.timeScale = 1f;
        return true;
    }

    class Chargement : MonoBehaviour
    {
        IEnumerator Start()
        {
            yield return null;      // laisser tous les Start() de la maison se terminer
            yield return null;
            var d = enAttente;
            enAttente = null;
            if (d != null) Appliquer(d);
            Destroy(gameObject);
        }
    }

    static void Appliquer(Donnees d)
    {
        var j = GameObject.Find("Joueur");
        if (d.nombre != objets.Count || d.empreinte != empreinte)
        {
            Inventaire.Message("La sauvegarde ne correspond plus à la maison.");
            return;
        }
        for (int i = 0; i < Inventaire.Taille; i++) { Inventaire.noms[i] = string.IsNullOrEmpty(d.noms[i]) ? null : d.noms[i]; Inventaire.couleurs[i] = d.couleurs[i]; }
        Inventaire.selection = d.selection;
        BoitierElectrique.CourantRetabli = d.courant;
        BacheCorps.Decouvert = d.corps;
        DepotValise.ValiseDeposee = d.valise;
        PlancheMobile.PlancheEnPlace = d.planche;
        ScieDansBoite.ScieEnPlace = d.scie;
        TrappeGrenier.TrappeFermee = d.trappe;

        var touches = new HashSet<MonoBehaviour>();
        foreach (var ch in d.champs)
        {
            if (ch.i >= objets.Count || objets[ch.i] == null) continue;
            var m = objets[ch.i].GetComponent(ch.type) as MonoBehaviour;
            if (m == null) continue;
            var f = m.GetType().GetField(ch.nom, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f == null) continue;
            f.SetValue(m, Convertir(ch.valeur, f.FieldType));
            touches.Add(m);
        }
        foreach (var m in touches)
        {
            if (!m.gameObject.activeInHierarchy) continue;
            foreach (var nom in new[] { "Appliquer", "Poser", "Afficher" })
            {
                var f = m.GetType().GetMethod(nom, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                if (f != null) f.Invoke(m, null);
            }
            var radio = m as Radio;
            if (radio != null) { var src = radio.GetComponent<AudioSource>(); if (src != null) src.mute = !radio.allumee; }
        }
        foreach (var e in d.etats)
        {
            if (e.i >= objets.Count || objets[e.i] == null) continue;
            var t = objets[e.i];
            if (e.parent >= 0 && objets[e.parent] != null && t.parent != objets[e.parent]) t.SetParent(objets[e.parent], false);
            t.localPosition = e.p; t.localRotation = e.r; t.localScale = e.s;
            var c = t.GetComponent<Collider>(); if (c != null) c.enabled = e.col;
            var r = t.GetComponent<Renderer>(); if (r != null) r.enabled = e.rend;
            var l = t.GetComponent<Light>(); if (l != null) l.enabled = e.lum;
            t.gameObject.SetActive(e.actif);
        }

        var a = j.GetComponent<ArriveeMaison>();
        Fixer(a, "estEntre", d.entre);
        Fixer(a, "porteVerrouillee", d.porteEntreeVerrouillee);
        Fixer(a, "liberee", d.liberee);
        var cc = j.GetComponent<CharacterController>();
        cc.enabled = false;
        j.transform.SetPositionAndRotation(d.position, Quaternion.Euler(0f, d.orientation, 0f));
        cc.enabled = true;
        if (FinDeJeu.Instance != null) FinDeJeu.Instance.Reprendre(d.duree, d.entre);
        Inventaire.Message("Partie chargée.");
    }

    static void Fixer(object o, string nom, bool v)
    {
        if (o == null) return;
        var f = o.GetType().GetField(nom, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (f != null) f.SetValue(o, v);
    }
}
