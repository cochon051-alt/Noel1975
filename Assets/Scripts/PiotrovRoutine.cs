using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Routine de l'oncle Piotrov. Il enchaîne des activités dans un ORDRE ALÉATOIRE (sac mélangé : toutes les activités passent
/// avant de recommencer, jamais deux fois de suite la même). Il se déplace de point en point (« Piotrov_Points ») en ouvrant
/// les portes, puis reste un moment à l'activité. Les pièces normales sont sans danger ; dans une pièce interdite,
/// s'il voit Vadim, la partie est perdue (R pour recommencer).
/// Placé par le menu Maison > 4. Placer Piotrov dans la maison (sur l'objet « Piotrov »).
/// </summary>
public class PiotrovRoutine : MonoBehaviour
{
    [Header("Déplacement")]
    public float vitesse = 1.35f;

    [Header("Détection (pièces interdites seulement)")]
    public bool detectionActive = true;
    public float porteeDebout = 8f;
    public float porteeAccroupi = 3.5f;
    public float angleVue = 75f;          // demi-angle du champ de vision (degrés)
    public float delaiRepere = 0.8f;      // temps à être vu avant d'être repéré

    [Header("Règle n°4 du carnet : tout remettre en place")]
    public bool remarqueDesordre = true;   // Piotrov remarque une porte laissée ouverte (et le désordre des énigmes)
    public float porteeDesordre = 7f;      // à quelle distance il remarque un désordre
    public float delaiDesordre = 1.2f;     // temps pendant lequel il doit le voir avant de réagir
    public float dureeMefiance = 45f;      // temps pendant lequel il se méfie ensuite (il peut te repérer dans n'importe quelle pièce)
    public float porteeMefiance = 4f;      // portée de sa vue pendant la méfiance, hors pièces interdites

    [Header("Références (renseignées par le menu)")]
    public PiotrAnimation anim;
    public Transform points;              // groupe « Piotrov_Points »
    public Transform zones;               // groupe « Zones_interdites »

    [Header("Debug")]
    public bool routineActive = true;
    public string activiteCourante = "";

    // ------------------------------------------------------------------ Graphe des déplacements (noms des points)
    static readonly string[] LIENS =
    {
        // dehors et entrée
        "PERRON-JARDIN", "JARDIN-PORTAIL", "PORTAIL-DEH_ROUTE", "DEH_ROUTE-DEH_FAR", "PERRON-SEUIL", "SEUIL-HALL", "HALL-HALL_O",
        // sentiers de chasse dans la forêt (points FOR_n créés par PiotrovPlacement, mêmes coordonnées que SENTIERS dans MaisonMontagnes.cs)
        "DEH_ROUTE-FOR_0",
        "FOR_0-FOR_1", "FOR_1-FOR_2", "FOR_2-FOR_3", "FOR_3-FOR_4", "FOR_4-FOR_5", "FOR_5-FOR_6", "FOR_6-FOR_7", "FOR_7-FOR_8", "FOR_8-FOR_9",
        "FOR_9-FOR_10", "FOR_10-FOR_11", "FOR_11-FOR_12", "FOR_12-FOR_13", "FOR_13-FOR_14", "FOR_14-FOR_0",
        "FOR_0-FOR_15", "FOR_15-FOR_16", "FOR_16-FOR_17", "FOR_17-FOR_18", "FOR_18-FOR_19", "FOR_19-FOR_20", "FOR_20-FOR_21", "FOR_21-FOR_22", "FOR_22-FOR_14",
        // rez-de-chaussée
        "HALL_O-SAM_E", "SAM_E-SAM_NE", "SAM_NE-SAM_N", "SAM_N-SAM_W", "SAM_N-SAL_O", "SAL_O-SAL_M", "SAL_M-FAUT",
        "SAM_NE-SAM_SE", "SAM_SE-FEU", "SAM_W-K_A", "K_A-K_B", "K_B-CUIS",
        // escalier de l'étage
        "SAM_SE-ST0", "ST0-ST1", "ST1-UP0",
        // cave
        "SAM_E-CAV_P", "CAV_P-CAV_I", "CAV_I-CAV_E", "CAV_E-CAV_T", "CAV_T-CAV_D1", "CAV_D1-CAV_D2", "CAV_D2-CAVE_B",
        "CAVE_B-DI_C", "DI_C-DI_IN", "DI_IN-PIECE",
        // étage
        "UP0-UP1", "UP1-PAL", "PAL-COR_12", "COR_12-INS_BAIN", "INS_BAIN-INS_CH2", "INS_CH2-INS_BUAN", "INS_BUAN-COR_6", "COR_6-COR_1",
        "COR_6-CH1_P", "CH1_P-CH1_I", "CH1_I-CH1",
        "COR_1-OUT_I", "OUT_I-LAD_B", "LAD_B-LAD_T", "LAD_T-ATT_A", "ATT_A-ATT_B", "ATT_B-REP"
    };

    // Portes ouvertes automatiquement quand il approche de ces points
    static readonly string[,] PORTES =
    {
        { "SEUIL", "Porte_entree" },
        { "CAV_P", "Porte_cave" }, { "CAV_I", "Porte_cave" },
        { "DI_C", "Porte_interdite" }, { "DI_IN", "Porte_interdite" },
        { "CH1_P", "Etage_porte_chambre1" }, { "CH1_I", "Etage_porte_chambre1" },
        { "COR_1", "Etage_porte_outils" }, { "OUT_I", "Etage_porte_outils" }
    };

    // ------------------------------------------------------------------ Activités (l'ordre est tiré au hasard)
    class Etape
    {
        public string noeud, regard, porte;
        public bool balayage;               // regarde autour de lui en balayant du regard (dans la forêt)
        public float duree;
        public Son? son;
        public float intervalleSon;
    }

    class Activite
    {
        public string nom;
        public Etape[] etapes;
        public System.Func<Etape[]> generateur;   // si renseigné : les étapes sont tirées au sort à chaque fois (voir EtapesChasse)
    }

    static Etape E(string noeud, float duree, string regard = null, string porte = null, Son? son = null, float intervalle = 6f)
    {
        return new Etape { noeud = noeud, duree = duree, regard = regard, porte = porte, son = son, intervalleSon = intervalle };
    }

    // Pour changer la durée d'une activité, le lieu ou le son : modifier cette liste. Pour en ajouter une : ajouter une ligne.
    const string SOUPE = "Cuisine (la soupe)";
    bool cuisine;          // il remue la marmite
    float battement;       // dernier instant où sa routine a avancé (sécurité contre un Piotrov figé)

    static Activite[] Activites()
    {
        return new[]
        {
            new Activite { nom = SOUPE, etapes = new[] { E("CUIS", 32f, "LOOK_CUIS", null, Son.Raclement, 2.5f) } },
            new Activite { nom = "Salon (feu puis fauteuil)", etapes = new[] { E("FEU", 10f, "LOOK_FEU", null, Son.Raclement, 5f), E("FAUT", 28f, "LOOK_FAUT") } },
            new Activite { nom = "Chasse (dans toute la forêt)", generateur = EtapesChasse },
            new Activite { nom = "Cave (pièce du fond)", etapes = new[] { E("PIECE", 45f, "LOOK_PIECE", null, Son.Raclement, 7f) } },
            new Activite { nom = "Grenier (son repaire)", etapes = new[] { E("REP", 30f, "LOOK_REP", null, Son.PasBois, 5f) } },
            new Activite { nom = "Sa chambre", etapes = new[] { E("CH1", 25f, "LOOK_CH1") } },
            new Activite { nom = "Inspection de l'étage", etapes = new[]
            {
                E("INS_BAIN", 4f, "LOOK_BAIN", "Etage_porte_bain"),
                E("INS_CH2", 4f, "LOOK_CH2", "Etage_porte_chambre2"),
                E("INS_BUAN", 4f, "LOOK_BUAN", "Etage_porte_buanderie")
            } }
        };
    }

    // La chasse : il longe la route, puis se promène de sentier en sentier dans la forêt (boucle autour de la maison, parfois un détour vers l'est),
    // s'arrête 4 à 7 fois en regardant autour de lui, puis rentre. Le parcours change à chaque fois.
    static Etape[] EtapesChasse()
    {
        var l = new List<Etape>();
        bool sens = Random.value < 0.5f;
        int debut = Random.Range(1, 14);
        int nb = Random.Range(4, 8);
        int pas = Random.Range(2, 4);
        int i = debut;
        for (int k = 0; k < nb; k++)
        {
            int idx = 1 + ((i - 1) % 13 + 13) % 13;          // FOR_1 à FOR_13 : la boucle autour de la maison
            var e = E("FOR_" + idx, Random.Range(4f, 9f));
            e.balayage = true;
            l.Add(e);
            i += sens ? pas : -pas;
        }
        if (Random.value < 0.4f)                              // détour par la forêt le long de la route, vers le tunnel
        {
            int j = Random.Range(15, 22);
            int fin = Mathf.Min(j + Random.Range(1, 4), 22);
            for (int n = j; n <= fin; n++)
            {
                var e = E("FOR_" + n, Random.Range(4f, 8f));
                e.balayage = true;
                l.Add(e);
            }
        }
        return l.ToArray();
    }

    static readonly string[] REPLIQUES =
    {
        "Alors, Vadim… tu t'habitues à la maison ?",
        "Ne traîne pas trop dans les couloirs, la nuit tombe vite ici.",
        "Il y a des pièces où un garçon n'a rien à faire. Tu comprends ?",
        "Mange quelque chose, tu es tout pâle.",
        "Ici, on n'entend rien d'autre que la neige. Tu t'y feras."
    };

    // ------------------------------------------------------------------ État
    readonly Dictionary<string, Vector3> pos = new Dictionary<string, Vector3>();
    readonly Dictionary<string, List<string>> voisins = new Dictionary<string, List<string>>();
    readonly Dictionary<string, string> portesNoeud = new Dictionary<string, string>();
    readonly Dictionary<string, Porte> cachePortes = new Dictionary<string, Porte>();
    readonly List<Porte> ouvertes = new List<Porte>();

    string courant = "CUIS";
    AudioSource src;
    Light lanterne;
    float pasCumul;

    GameObject joueur;
    SimpleFPS fps;
    CharacterController cc;
    Transform teteJ;
    ZoneInterdite[] listeZones = new ZoneInterdite[0];

    // Règle n°4 : désordres qu'il peut remarquer (portes ouvertes, planche soulevée, tête sciée, boîte à outils ouverte)
    class Desordre
    {
        public Transform racine;
        public Porte porte;
        public System.Func<Vector3> point;
        public System.Func<bool> actif;
    }
    readonly List<Desordre> desordres = new List<Desordre>();
    readonly HashSet<int> signales = new HashSet<int>();   // désordres déjà remarqués, tant qu'ils ne sont pas rangés
    bool enRoutine;
    bool occupe;                                           // il réagit à un désordre : la routine est en pause
    float mefianceFin;
    float vuDesordre;
    float occupeDepuis;

    float vu;
    bool perdu;
    float tempsPerdu;
    string sousTitre = "";
    float sousTitreFin;
    float prochaineReplique;
    int indexReplique;
    GUIStyle styleSous, styleGrand, stylePetit;
    static Texture2D blanc;

    // ------------------------------------------------------------------ Démarrage
    void Awake()
    {
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 2f;
        src.maxDistance = 20f;

        var go = new GameObject("Lanterne_Piotrov");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0.25f, 1.2f, 0.35f);
        lanterne = go.AddComponent<Light>();
        lanterne.type = LightType.Point;
        lanterne.color = new Color(1f, 0.75f, 0.4f);
        lanterne.intensity = 1.6f;
        lanterne.range = 7f;
        lanterne.shadows = LightShadows.None;
        lanterne.enabled = false;   // allumée seulement à la cave et au grenier
    }

    void Start()
    {
        if (points == null)
        {
            var g = GameObject.Find("Piotrov_Points");
            if (g != null) points = g.transform;
        }
        if (zones == null)
        {
            var g = GameObject.Find("Zones_interdites");
            if (g != null) zones = g.transform;
        }
        if (anim == null) anim = GetComponent<PiotrAnimation>();
        Construire();
        ChercherDesordres();

        joueur = GameObject.Find("Joueur");
        if (joueur != null)
        {
            fps = joueur.GetComponent<SimpleFPS>();
            cc = joueur.GetComponent<CharacterController>();
            teteJ = joueur.transform.Find("Tete");
        }
        indexReplique = Random.Range(0, REPLIQUES.Length);

        // Au début de la partie, Piotrov attend Vadim au salon pour lui donner les règles de la maison (voir PresentationPiotrov)
        bool presentation = PresentationPiotrov.Preparer(this);
        if (presentation && pos.ContainsKey("SAL_M")) { transform.position = pos["SAL_M"]; courant = "SAL_M"; }
        else if (pos.ContainsKey("CUIS")) { transform.position = pos["CUIS"]; courant = "CUIS"; }
        if (routineActive) StartCoroutine(Boucle());
    }

    void Construire()
    {
        pos.Clear();
        voisins.Clear();
        portesNoeud.Clear();
        if (points != null)
            foreach (Transform t in points) pos[t.name] = t.position;
        else
            Debug.LogWarning("PiotrovRoutine : groupe « Piotrov_Points » introuvable (menu Maison > 4. Placer Piotrov dans la maison).");

        foreach (var lien in LIENS)
        {
            var ab = lien.Split('-');
            if (ab.Length != 2 || !pos.ContainsKey(ab[0]) || !pos.ContainsKey(ab[1]))
            {
                Debug.LogWarning("PiotrovRoutine : point manquant pour le lien " + lien);
                continue;
            }
            Lier(ab[0], ab[1]);
            Lier(ab[1], ab[0]);
        }
        for (int i = 0; i < PORTES.GetLength(0); i++) portesNoeud[PORTES[i, 0]] = PORTES[i, 1];

        if (zones != null) listeZones = zones.GetComponentsInChildren<ZoneInterdite>();
    }

    void Lier(string a, string b)
    {
        List<string> l;
        if (!voisins.TryGetValue(a, out l)) { l = new List<string>(); voisins[a] = l; }
        if (!l.Contains(b)) l.Add(b);
    }

    // ------------------------------------------------------------------ Boucle de la routine (ordre aléatoire)
    IEnumerator Boucle()
    {
        // Piotrov attend que Vadim soit entré dans la maison
        if (joueur != null)
            while (!Interieur.Contient(joueur.transform.position + Vector3.up * 0.9f)) { battement = Time.time; yield return null; }
        yield return new WaitForSeconds(Random.Range(3f, 5f));
        if (PresentationPiotrov.Attendue)
        {
            // il reste au salon jusqu'à ce que Vadim soit venu lui parler, puis il reprend sa routine
            while (PresentationPiotrov.Attendue) { battement = Time.time; yield return null; }
            yield return new WaitForSeconds(0.8f);
        }
        enRoutine = true;

        var activites = Activites();
        var sac = new List<int>();
        int derniere = -1;
        bool premiere = true;
        while (true)
        {
            if (sac.Count == 0)
            {
                for (int i = 0; i < activites.Length; i++) sac.Add(i);
                for (int i = sac.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    int tmp = sac[i]; sac[i] = sac[j]; sac[j] = tmp;
                }
                // on tire en partant de la fin : jamais deux fois de suite la même activité
                if (sac.Count > 1 && sac[sac.Count - 1] == derniere)
                {
                    int tmp = sac[sac.Count - 1]; sac[sac.Count - 1] = sac[0]; sac[0] = tmp;
                }
            }
            if (premiere)     // juste après les règles, il part préparer la soupe : on le voit tout de suite s'en aller
            {
                premiere = false;
                if (sac.Remove(0)) sac.Add(0);
            }
            int idx = sac[sac.Count - 1];
            sac.RemoveAt(sac.Count - 1);
            derniere = idx;
            activiteCourante = activites[idx].nom;

            var etapes = activites[idx].generateur != null ? activites[idx].generateur() : activites[idx].etapes;
            bool soupe = activites[idx].nom == SOUPE;
            bool repasDu = !soupe && SoupeMarmite.Pleine;    // il mange après l'activité suivante
            foreach (var e in etapes)
            {
                yield return Aller(e.noeud);
                cuisine = SoupeMarmite.PiotrovDevant = soupe;
                yield return Attendre(e);
                cuisine = SoupeMarmite.PiotrovDevant = false;
            }
            if (soupe)
            {
                SoupeMarmite.Remplir();
                DirePiotrov("La soupe mijote. Je reviendrai la manger.");
            }
            else if (repasDu) yield return Repas();
        }
    }

    IEnumerator Repas()
    {
        activiteCourante = "Repas (la soupe)";
        yield return Aller("CUIS");
        for (float t = 0f; t < 3f; t += Time.deltaTime)
        {
            battement = Time.time;
            Face(transform.position + Vector3.forward);
            yield return null;
        }
        if (!SoupeMarmite.Poison)
        {
            SoupeMarmite.Vider();
            DirePiotrov("Elle est bonne, cette soupe.");
            yield return new WaitForSeconds(4f);
        }
        else if (FinDeJeu.Instance != null)
        {
            if (SoupeMarmite.Melangee) FinDeJeu.Instance.Poison();
            else FinDeJeu.Instance.SoupeRatee();
            yield return null;
        }
    }

    // Une fin commence : Piotrov arrête sa routine, la fin le prend en main
    public void Figer()
    {
        StopAllCoroutines();
        cuisine = occupe = false;
        sousTitre = "";
        vu = 0f;
        if (anim != null) anim.marche = false;
        enabled = false;
    }

    // Il remue la soupe (après l'animation habituelle)
    void LateUpdate()
    {
        if (!cuisine || anim == null || anim.brasD == null) return;
        float t = Time.time * 4f;
        anim.brasD.localRotation = Quaternion.Euler(-62f + 7f * Mathf.Sin(t), 0f, 9f * Mathf.Cos(t));
    }

    IEnumerator Attendre(Etape e)
    {
        if (anim != null) anim.marche = false;
        src.pitch = 1f;
        if (!string.IsNullOrEmpty(e.porte))
        {
            var p = TrouverPorte(e.porte);
            if (p != null) OuvrirPorte(p);
        }
        float duree = e.duree * Random.Range(0.8f, 1.2f);
        float yawDepart = transform.eulerAngles.y;
        bool aRegard = !string.IsNullOrEmpty(e.regard) && pos.ContainsKey(e.regard);
        Vector3 regard = aRegard ? pos[e.regard] : Vector3.zero;
        float prochainSon = Time.time + Random.Range(2f, Mathf.Max(2.1f, e.intervalleSon));
        for (float t = 0f; t < duree; t += Time.deltaTime)
        {
            battement = Time.time;
            if (occupe) { yield return null; continue; }
            if (e.balayage)
                transform.rotation = Quaternion.Euler(0f, yawDepart + 70f * Mathf.Sin(t * 0.7f), 0f);   // regarde à gauche, à droite
            if (aRegard)
            {
                Vector3 h = regard - transform.position;
                h.y = 0f;
                if (h.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(h), 120f * Time.deltaTime);
            }
            if (e.son.HasValue && Time.time >= prochainSon)
            {
                src.PlayOneShot(SonsProcedural.Get(e.son.Value), 0.6f);
                prochainSon = Time.time + e.intervalleSon * Random.Range(0.7f, 1.3f);
            }
            yield return null;
        }
    }

    // ------------------------------------------------------------------ Déplacement de point en point
    IEnumerator Aller(string cible)
    {
        battement = Time.time;
        var chemin = Chemin(courant, cible);
        if (chemin == null && pos.ContainsKey(cible))
        {
            Debug.LogWarning("PiotrovRoutine : pas de chemin de « " + courant + " » à « " + cible + " » (relancer Maison > 4).");
            transform.position = pos[cible];
            courant = cible;
        }
        if (chemin == null || chemin.Count < 2) yield break;
        if (anim != null) anim.marche = true;

        for (int i = 1; i < chemin.Count; i++)
        {
            string n = chemin[i];
            Vector3 b = pos[n];
            string nomPorte;
            Porte porte = null;
            if (portesNoeud.TryGetValue(n, out nomPorte)) porte = TrouverPorte(nomPorte);

            while (true)
            {
                battement = Time.time;
                if (occupe)
                {
                    if (anim != null) anim.marche = false;
                    while (occupe) yield return null;
                    if (anim != null) anim.marche = true;
                }
                Vector3 a = transform.position;
                Vector3 d = b - a;
                float reste = d.magnitude;
                if (porte != null && reste < 1.7f) OuvrirPorte(porte);
                if (reste < 0.05f) break;

                float horiz = new Vector2(d.x, d.z).magnitude;
                float v = vitesse;
                if (Mathf.Abs(d.y) > 0.5f * Mathf.Max(0.01f, horiz)) v *= 0.75f;   // escalier, échelle : plus lent
                float pas = v * Time.deltaTime;
                transform.position = Vector3.MoveTowards(a, b, pas);

                Vector3 h = new Vector3(d.x, 0f, d.z);
                if (h.sqrMagnitude > 0.0004f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(h), 360f * Time.deltaTime);
                Pas(pas);
                yield return null;
            }
            courant = n;
            FermerDerriere(chemin, i);
        }
        if (anim != null) anim.marche = false;
    }

    List<string> Chemin(string a, string b)
    {
        if (!pos.ContainsKey(a) || !pos.ContainsKey(b)) return null;
        var dist = new Dictionary<string, float>();
        var prev = new Dictionary<string, string>();
        var ouvert = new List<string>();
        foreach (var k in pos.Keys) { dist[k] = float.MaxValue; ouvert.Add(k); }
        dist[a] = 0f;
        while (ouvert.Count > 0)
        {
            string u = null;
            float meilleur = float.MaxValue;
            foreach (var k in ouvert)
                if (dist[k] < meilleur) { meilleur = dist[k]; u = k; }
            if (u == null) break;
            ouvert.Remove(u);
            if (u == b) break;
            List<string> vs;
            if (!voisins.TryGetValue(u, out vs)) continue;
            foreach (var v in vs)
            {
                float d = dist[u] + Vector3.Distance(pos[u], pos[v]);
                if (d < dist[v]) { dist[v] = d; prev[v] = u; }
            }
        }
        if (dist[b] == float.MaxValue) return null;
        var chemin = new List<string>();
        string c = b;
        chemin.Add(c);
        while (c != a) { c = prev[c]; chemin.Add(c); }
        chemin.Reverse();
        return chemin;
    }

    // ------------------------------------------------------------------ Portes
    Porte TrouverPorte(string nom)
    {
        Porte p;
        if (!cachePortes.TryGetValue(nom, out p) || p == null)
        {
            var g = GameObject.Find(nom);
            p = g != null ? g.GetComponent<Porte>() : null;
            cachePortes[nom] = p;
        }
        return p;
    }

    void OuvrirPorte(Porte p)
    {
        if (p.ouverte) return;
        p.OuvrirPourPNJ();
        if (!ouvertes.Contains(p)) ouvertes.Add(p);
    }

    // Les portes qu'il a ouvertes se referment derrière lui (la porte d'entrée se reverrouille à clé)
    void FermerDerriere(List<string> chemin, int i)
    {
        for (int k = ouvertes.Count - 1; k >= 0; k--)
        {
            var p = ouvertes[k];
            if (p == null) { ouvertes.RemoveAt(k); continue; }
            bool encoreUtile = false;
            for (int m = i + 1; m <= i + 2 && m < chemin.Count; m++)
            {
                string nom;
                if (portesNoeud.TryGetValue(chemin[m], out nom) && TrouverPorte(nom) == p) encoreUtile = true;
            }
            if (encoreUtile) continue;
            if (Vector3.Distance(transform.position, p.transform.position) < 1.8f) continue;
            if (p.name == "Porte_entree") p.FermerEtVerrouiller();
            else p.FermerPourPNJ();
            ouvertes.RemoveAt(k);
        }
    }

    // ------------------------------------------------------------------ Bruits de pas
    void Pas(float distance)
    {
        pasCumul += distance;
        if (pasCumul < 0.85f) return;
        pasCumul = 0f;
        src.pitch = Random.Range(0.92f, 1.08f);
        src.PlayOneShot(SonsProcedural.Get(TypeSol(), Random.Range(0, 4)), 0.7f);
    }

    Son TypeSol()
    {
        Vector3 p = transform.position;
        if (p.y < -0.5f) return Son.PasDalle;
        if (!Interieur.Contient(p + Vector3.up * 0.9f)) return Son.PasNeige;
        if (p.x < 3.5f && p.y < 1f) return Son.PasTuile;
        return Son.PasBois;
    }

    // ------------------------------------------------------------------ Détection, répliques, fin de partie
    void Update()
    {
        // Lanterne allumée à la cave et au grenier
        float y = transform.position.y;
        if (lanterne != null)
        {
            // allumée à la cave, au grenier et dehors dans la forêt (on la voit bouger entre les arbres)
            bool foret = transform.position.x < -8f || transform.position.x > 28f || transform.position.z < -9f || transform.position.z > 18f;
            lanterne.enabled = y < -0.5f || y > 5f || foret;
        }

        if (perdu)
        {
            if (teteJ != null)
            {
                Vector3 h = teteJ.position - transform.position;
                h.y = 0f;
                if (h.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(h), 240f * Time.deltaTime);
            }
            if (Time.time - tempsPerdu > 1.5f && ToucheR()) Recommencer();
            return;
        }
        if (joueur == null || teteJ == null) return;

        Detection();
        Repliques();
        if (occupe && Time.time - occupeDepuis > 25f) occupe = false;    // sécurité : jamais bloqué plus de 25 s
        Desordres();
        Relancer();
    }

    // Si sa routine s'est interrompue (erreur dans la console), elle repart au lieu de le laisser planté là
    void Relancer()
    {
        if (!routineActive || !enRoutine || occupe || Time.time - battement < 12f) return;
        Debug.LogWarning("PiotrovRoutine : routine relancée (activité « " + activiteCourante + " »).");
        battement = Time.time;
        cuisine = SoupeMarmite.PiotrovDevant = false;
        StopAllCoroutines();
        StartCoroutine(Boucle());
    }

    bool DansZoneInterdite(Vector3 p)
    {
        for (int i = 0; i < listeZones.Length; i++)
            if (listeZones[i] != null && listeZones[i].Contient(p)) return true;
        return false;
    }

    bool Accroupi()
    {
        return cc != null && cc.height < 1.45f;
    }

    // Piotrov voit-il ce point ? (portée, champ de vision, aucun mur ni porte fermée entre les deux)
    bool Voit(Vector3 cible, float portee)
    {
        Vector3 oeil = transform.position + Vector3.up * 1.62f;
        Vector3 d = cible - oeil;
        float dist = d.magnitude;
        if (dist > portee) return false;
        Vector3 h = new Vector3(d.x, 0f, d.z);
        if (dist > 1.5f && h.sqrMagnitude > 0.0001f && Vector3.Angle(transform.forward, h) > angleVue) return false;
        RaycastHit hit;
        if (Physics.Raycast(oeil, d.normalized, out hit, dist + 0.4f, ~0, QueryTriggerInteraction.Ignore))
            return hit.collider.GetComponentInParent<SimpleFPS>() != null;
        return false;
    }

    void Detection()
    {
        if (!detectionActive) { vu = 0f; return; }
        Vector3 cible = teteJ.position;
        bool interdite = DansZoneInterdite(cible);
        bool mefiant = Time.time < mefianceFin;     // il a remarqué un désordre : il surveille toute la maison
        bool danger = (interdite || mefiant) && !(fps != null && fps.cache);
        float portee = Accroupi() ? porteeAccroupi : porteeDebout;
        if (mefiant && !interdite) portee = Mathf.Min(portee, porteeMefiance);
        bool visible = danger && Voit(cible, portee);
        vu = visible ? vu + Time.deltaTime : Mathf.Max(0f, vu - Time.deltaTime * 2f);
        if (vu >= delaiRepere) Perdre();
    }

    void Repliques()
    {
        if (PresentationPiotrov.Attendue || occupe) return;   // pas de réplique au hasard avant les règles de la maison, ni pendant une réaction
        if (Time.time < prochaineReplique) return;
        Vector3 cible = teteJ.position;
        if (Vector3.Distance(transform.position, cible) > 3.2f) return;
        if (DansZoneInterdite(cible)) return;
        if (!Voit(cible, 3.5f)) return;
        string phrase = REPLIQUES[indexReplique % REPLIQUES.Length];
        sousTitre = Langue.Nom("Piotrov") + " : " + Langue.Sous(phrase);   // sous-titre dans la langue choisie
        Voix.Dire("Piotrov", phrase, transform.position + Vector3.up * 1.6f);   // dite en russe, sous-titrée en français
        indexReplique++;
        sousTitreFin = Time.time + 4.5f;
        prochaineReplique = Time.time + 30f;
    }

    // ------------------------------------------------------------------ Règle n°4 : « Remets toujours tout bien en place »
    void ChercherDesordres()
    {
        desordres.Clear();
        signales.Clear();
        foreach (var p0 in FindObjectsByType<Porte>())
        {
            var p = p0;
            if (p == null || p.name == "Porte_entree") continue;
            desordres.Add(new Desordre
            {
                racine = p.transform,
                porte = p,
                point = () => PointPorte(p),
                actif = () => p.ouverte && !ouvertes.Contains(p)    // une porte qu'il a ouverte lui-même n'est pas un désordre
            });
        }
        foreach (var pl0 in FindObjectsByType<PlancheMobile>())
        {
            var pl = pl0;
            desordres.Add(new Desordre { racine = pl.transform, point = () => pl.transform.position, actif = () => pl.deplacee });
        }
        foreach (var t0 in FindObjectsByType<TeteDeCerf>())
        {
            var td = t0;
            desordres.Add(new Desordre
            {
                racine = td.transform,
                point = () => td.tete != null ? td.tete.position : td.transform.position,
                actif = () => td.Sciee
            });
        }
        foreach (var e0 in FindObjectsByType<BoitierElectrique>())
        {
            var be = e0;
            desordres.Add(new Desordre { racine = be.transform, point = () => be.transform.position + Vector3.up * 0.25f, actif = () => be.ouverte });
        }
        foreach (var g0 in FindObjectsByType<TrappeGrenier>())
        {
            var tg = g0;
            desordres.Add(new Desordre { racine = tg.transform, point = () => tg.transform.position + new Vector3(0.45f, 0f, 0f), actif = () => tg.ouverte });
        }
        foreach (var b0 in FindObjectsByType<BoiteAOutils>())
        {
            var bo = b0;
            desordres.Add(new Desordre { racine = bo.transform, point = () => bo.transform.position + Vector3.up * 0.1f, actif = () => bo.ouverte });
        }
    }

    static Vector3 PointPorte(Porte p)
    {
        var c = p.GetComponentInChildren<Collider>();
        return c != null ? c.bounds.center : p.transform.position + Vector3.up;
    }

    bool VoitObjet(Desordre d)
    {
        Vector3 oeil = transform.position + Vector3.up * 1.62f;
        Vector3 v = d.point() - oeil;
        float dist = v.magnitude;
        if (dist > porteeDesordre || dist < 0.01f) return false;
        Vector3 h = new Vector3(v.x, 0f, v.z);
        if (dist > 1.5f && h.sqrMagnitude > 0.0001f && Vector3.Angle(transform.forward, h) > angleVue) return false;
        RaycastHit hit;
        if (Physics.Raycast(oeil, v.normalized, out hit, dist + 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return hit.collider.transform.IsChildOf(d.racine) || hit.distance >= dist - 0.4f;
        return true;
    }

    void Desordres()
    {
        if (!remarqueDesordre || !enRoutine || occupe || PresentationPiotrov.Attendue) return;
        Desordre vuD = null;
        int idx = -1;
        for (int i = 0; i < desordres.Count; i++)
        {
            var d = desordres[i];
            bool actif = d.racine != null && d.actif();
            if (!actif) { signales.Remove(i); continue; }      // rangé : il pourra le remarquer de nouveau plus tard
            if (signales.Contains(i)) continue;
            if (VoitObjet(d)) { vuD = d; idx = i; break; }
        }
        if (vuD == null) { vuDesordre = Mathf.Max(0f, vuDesordre - Time.deltaTime); return; }
        vuDesordre += Time.deltaTime;
        if (vuDesordre < delaiDesordre) return;
        vuDesordre = 0f;
        signales.Add(idx);
        StartCoroutine(Remarque(vuD));
    }

    float DirePiotrov(string phrase)
    {
        sousTitre = Langue.Nom("Piotrov") + " : " + Langue.Sous(phrase);
        sousTitreFin = Time.time + 4.5f;
        return Voix.Dire("Piotrov", phrase, transform.position + Vector3.up * 1.6f);
    }

    void Face(Vector3 cible)
    {
        Vector3 h = cible - transform.position;
        h.y = 0f;
        if (h.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(h), 240f * Time.deltaTime);
    }

    // Il remarque un désordre : il s'arrête, le dit à voix haute, va fermer la porte (si c'en est une), puis se méfie un moment
    IEnumerator Remarque(Desordre d)
    {
        occupe = true;
        occupeDepuis = Time.time;
        try
        {
        if (anim != null) anim.marche = false;
        bool estPorte = d.porte != null;

        float duree = DirePiotrov(estPorte ? "Cette porte était fermée… Qui l'a laissée ouverte ?" : "Quelqu'un a touché à mes affaires.");
        float attente = Mathf.Max(1.6f, duree) + 0.1f;
        for (float t = 0f; t < attente; t += Time.deltaTime)
        {
            Face(d.point());
            yield return null;
        }

        if (estPorte)
        {
            Vector3 b = d.point();
            if (anim != null) anim.marche = true;
            float garde = Time.time + 8f;
            while (Time.time < garde)
            {
                Vector3 a = transform.position;
                Vector3 cible = new Vector3(b.x, a.y, b.z);
                if (Vector3.Distance(a, cible) < 1.3f) break;
                float pas = vitesse * 1.2f * Time.deltaTime;
                transform.position = Vector3.MoveTowards(a, cible, pas);
                Face(b);
                Pas(pas);
                yield return null;
            }
            if (anim != null) anim.marche = false;
            if (d.porte != null && d.porte.ouverte) d.porte.FermerPourPNJ();
            yield return new WaitForSeconds(0.3f);
        }

        float duree2 = DirePiotrov("Je n'aime pas qu'on touche à mes affaires. Je vais garder un œil sur toi.");
        mefianceFin = Time.time + dureeMefiance;
        yield return new WaitForSeconds(Mathf.Max(1.6f, duree2) + 0.1f);
        }
        finally
        {
            occupe = false;      // quoi qu'il arrive, Piotrov reprend sa routine
        }
    }

    void Perdre()
    {
        if (FinDeJeu.Instance != null) { FinDeJeu.Instance.Vu(); return; }
        perdu = true;
        tempsPerdu = Time.time;
        StopAllCoroutines();
        if (anim != null) anim.marche = false;
        if (fps != null) fps.enabled = false;
        sousTitre = "";
    }

    void Recommencer()
    {
        // On repart du tout début de la scène : la voiture arrive de nouveau devant la maison et Vadim a sa valise en main.
        // Toutes les animations peuvent être passées avec Espace (voir ArriveeMaison et PresentationPiotrov).
        ArriveeMaison.Redemarrage = false;
        Inventaire.Vider();
        Inventaire.Ajouter("Valise", new Color(0.45f, 0.26f, 0.14f));
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    static bool ToucheR()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && k.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }

    // ------------------------------------------------------------------ Affichage
    void OnGUI()
    {
        if (blanc == null)
        {
            blanc = new Texture2D(1, 1);
            blanc.SetPixel(0, 0, Color.white);
            blanc.Apply();
        }
        int h = Screen.height;
        if (styleSous == null)
        {
            styleSous = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            styleGrand = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            stylePetit = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        }

        // Vignette rouge : il commence à te voir
        if (!perdu && vu > 0.01f)
        {
            GUI.color = new Color(0.6f, 0f, 0f, Mathf.Clamp01(vu / delaiRepere) * 0.5f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, h), blanc);
            GUI.color = Color.white;
        }

        if (!perdu && !string.IsNullOrEmpty(sousTitre) && Time.time < sousTitreFin)
        {
            styleSous.fontSize = Mathf.RoundToInt(h * 0.032f);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(Screen.width * 0.1f, h * 0.80f, Screen.width * 0.8f, h * 0.13f), blanc);
            GUI.color = Color.white;
            styleSous.normal.textColor = new Color(1f, 0.96f, 0.88f, 1f);
            GUI.Label(new Rect(Screen.width * 0.12f, h * 0.80f, Screen.width * 0.76f, h * 0.13f), sousTitre, styleSous);
        }

        if (perdu)
        {
            float a = Mathf.Clamp01((Time.time - tempsPerdu) / 1.2f);
            GUI.color = new Color(0f, 0f, 0f, a);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, h), blanc);
            GUI.color = Color.white;
            if (a > 0.9f)
            {
                styleGrand.fontSize = Mathf.RoundToInt(h * 0.07f);
                stylePetit.fontSize = Mathf.RoundToInt(h * 0.03f);
                styleGrand.normal.textColor = new Color(0.8f, 0.1f, 0.1f, 1f);
                stylePetit.normal.textColor = new Color(0.85f, 0.8f, 0.7f, 1f);
                GUI.Label(new Rect(0f, h * 0.35f, Screen.width, h * 0.15f), Langue.T("PIOTROV T'A VU"), styleGrand);
                GUI.Label(new Rect(0f, h * 0.52f, Screen.width, h * 0.08f), Langue.T("R : recommencer"), stylePetit);
            }
        }
    }

    // Dans l'éditeur : points (sphères) et liens (lignes) du réseau de déplacements, quand Piotrov est sélectionné
    void OnDrawGizmosSelected()
    {
        if (points == null) return;
        Gizmos.color = Color.yellow;
        foreach (Transform t in points) Gizmos.DrawWireSphere(t.position, 0.12f);
        Gizmos.color = new Color(1f, 0.8f, 0f, 0.8f);
        foreach (var lien in LIENS)
        {
            var ab = lien.Split('-');
            if (ab.Length != 2) continue;
            var a = points.Find(ab[0]);
            var b = points.Find(ab[1]);
            if (a != null && b != null) Gizmos.DrawLine(a.position, b.position);
        }
    }
}
