using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Séquence d'introduction « Moscou, 1975 » : la mère réveille Vadim, il prend sa valise, traverse l'appartement,
/// descend d'un étage, monte dans la voiture ; la caméra s'éloigne de la voiture jusqu'au noir, puis la scène de la maison se charge.
/// Les références (joueur, mère, voiture...) sont renseignées par le générateur (menu Maison).
/// </summary>
public class IntroMoscou : MonoBehaviour
{
    public static IntroMoscou Instance;

    public string sceneSuivante = "Maison";
    public Transform joueur, tete, mere, voiture, lit;
    public Transform pointLit, pointDebout, pointMereChevet, pointMereCouloir, pointMereEntree;

    public bool aLaValise;
    string objectif = "";
    string locuteur = "", sousTitre = "";
    string carte = "", carte2 = "";
    float fondu = 1f;                 // 1 = noir complet
    bool fin;

    SimpleFPS fps;
    CharacterController cc;
    GUIStyle styleSous, styleObj, styleCarte, styleCarte2, styleBoutonLangue;
    static Texture2D noir;

    // Écran de départ : choix de la langue des sous-titres
    bool choixLangue;
    public bool MenuOuvert { get { return choixLangue; } }
    int selectionLangue = 1;
    static readonly string[] NOMS_LANGUES = { "English", "Français", "Русский" };

    void Awake()
    {
        Instance = this;
        Inventaire.Vider();
        ArriveeMaison.Redemarrage = false;
        PresentationPiotrov.DejaVue = false;   // nouvelle partie : Piotrov redonne les règles de la maison
    }

    IEnumerator Start()
    {
        // Si l'intro se retrouve dans une autre scène (références perdues), elle se désactive : plus d'écran noir bloqué
        if (joueur == null || tete == null || mere == null || lit == null)
        {
            fondu = 0f;
            enabled = false;
            yield break;
        }
        fps = joueur.GetComponent<SimpleFPS>();
        cc = joueur.GetComponent<CharacterController>();
        fps.enabled = false;

        // Écran de départ : choix de la langue des sous-titres (les voix restent en russe)
        selectionLangue = (int)Langue.Courante;
        choixLangue = true;
        while (choixLangue) yield return null;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Allongé dans le lit, le regard vers le plafond
        PlacerJoueur(pointLit.position, lit.eulerAngles.y);
        tete.localPosition = new Vector3(0f, 0.62f, 0f);
        tete.localRotation = Quaternion.Euler(-35f, 0f, 0f);
        mere.position = pointMereCouloir.position;

        carte = "MOSCOU";
        carte2 = "Décembre 1975";
        yield return new WaitForSeconds(2.5f);
        carte = ""; carte2 = "";
        yield return Fondu(1f, 0f, 2.5f);

        // La mère entre dans la chambre et réveille Vadim
        StartCoroutine(Aller(mere, pointMereChevet.position, 5f));
        yield return Dire("Maman", "…Vadim. Vadim, réveille-toi, mon chéri. Il est l'heure !", 4f);
        yield return Dire("Maman", "Prends ta valise et ton écharpe. Je t'attends dans la voiture.", 4.5f);

        // Vadim se lève, maman sort de l'appartement pour rejoindre la voiture
        StartCoroutine(MereSort());
        Vector3 p0 = joueur.position, p1 = pointDebout.position;
        Quaternion r0 = tete.localRotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.8f)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            PlacerJoueur(Vector3.Lerp(p0, p1, k), joueur.eulerAngles.y);
            tete.localPosition = new Vector3(0f, Mathf.Lerp(0.62f, 1.6f, k), 0f);
            tete.localRotation = Quaternion.Slerp(r0, Quaternion.identity, k);
            yield return null;
        }
        fps.enabled = true;
        objectif = "Prends ta valise (E)";
    }

    void Update()
    {
        if (choixLangue)
        {
            Cursor.lockState = CursorLockMode.None;   // le curseur reste libre pendant le choix de la langue
            Cursor.visible = true;
        }
        if (!fin && aLaValise && joueur != null)
        {
            // Une fois en bas de l'immeuble, on indique la voiture
            if (joueur.position.y < 1.0f && joueur.position.x > 12.3f)
                objectif = "Monte dans la voiture (E)";
        }
    }

    // ---------------------------------------------------------------- Appelé par Valise et VoitureDepart
    public void PrendreValise()
    {
        aLaValise = true;
        objectif = "Sors de l'appartement et descends dans la rue";
    }

    public void TenterDepart()
    {
        if (fin) return;
        if (!aLaValise)
        {
            StartCoroutine(Dire("Vadim", "Il me faut ma valise d'abord.", 2.5f));
            return;
        }
        fin = true;
        StartCoroutine(FinDeLIntro());
    }

    // ---------------------------------------------------------------- Cinématique de départ
    IEnumerator FinDeLIntro()
    {
        objectif = "";
        fps.enabled = false;
        cc.enabled = false;

        // La portière claque et le moteur monte dans les tours pendant que la caméra s'éloigne
        SonsProcedural.Jouer3D(Son.Portiere, voiture.position, 1f);
        var moteur = voiture.GetComponent<SonVoiture>();
        if (moteur != null) moteur.Partir(11f);

        tete.SetParent(null);
        Vector3 cible = voiture.position + new Vector3(0f, 0.9f, 0f);
        Vector3 depart = voiture.position + new Vector3(2.4f, 1.2f, -2.2f);
        // La caméra recule et monte AU-DESSUS DE LA RUE (x entre 17 et 20), derrière la voiture : elle ne traverse plus l'immeuble d'en face (x >= 24)
        Vector3 dir = new Vector3(0.12f, 0.5f, -0.86f).normalized;
        float duree = 11f;
        for (float t = 0f; t < duree; t += Time.deltaTime)
        {
            float k = t / duree;
            // La voiture démarre au bout d'une seconde et s'éloigne dans la rue (son avant est l'axe X local de la voiture)
            float vitesse = 4.2f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 5f, t));
            voiture.position += voiture.right * (vitesse * Time.deltaTime);
            cible = voiture.position + new Vector3(0f, 0.9f, 0f);
            tete.position = depart + dir * (k * k * 22f + k * 2f);
            tete.LookAt(cible);
            fondu = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, k));
            yield return null;
        }
        fondu = 1f;
        carte = "NOËL 1975";
        carte2 = "Chez l'oncle Piotrov";
        yield return new WaitForSeconds(4f);
        Charger();
    }

    string erreurChargement = "";

    // Charge la scène de la maison. Si elle n'est pas dans les Build Settings, on la charge directement depuis son fichier (dans l'éditeur).
    // Dès que la scène de la maison est chargée : si le joueur n'a pas le script d'arrivée (scène enregistrée avec une ancienne version), on l'ajoute
    static void QuandSceneChargee(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= QuandSceneChargee;
        var j = GameObject.Find("Joueur");
        if (j == null) return;
        var a = j.GetComponent<ArriveeMaison>();
        if (a == null) a = j.AddComponent<ArriveeMaison>();
        a.demarrerAuPortail = true;
    }

    void Charger()
    {
        SceneManager.sceneLoaded += QuandSceneChargee;
        if (Application.CanStreamedLevelBeLoaded(sceneSuivante))
        {
            SceneManager.LoadScene(sceneSuivante);
            return;
        }
#if UNITY_EDITOR
        foreach (string nom in new[] { sceneSuivante, "SampleScene" })
        {
            string chemin = "Assets/Scenes/" + nom + ".unity";
            if (System.IO.File.Exists(chemin))
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(chemin, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
        }
#endif
        erreurChargement = "La scène « " + sceneSuivante + " » est introuvable.\nEnregistre la scène de la maison (menu Maison > 1. Enregistrer…) et vérifie File > Build Profiles > Scene List.";
        Debug.LogError(erreurChargement);
    }

    // ---------------------------------------------------------------- Outils
    void PlacerJoueur(Vector3 p, float yaw)
    {
        cc.enabled = false;
        joueur.position = p;
        joueur.rotation = Quaternion.Euler(0f, yaw, 0f);
        cc.enabled = true;
    }

    // Maman quitte la chambre, traverse le couloir et sort par la porte d'entrée
    IEnumerator MereSort()
    {
        yield return Aller(mere, pointMereCouloir.position, 3.5f);
        yield return Aller(mere, pointMereEntree.position, 6f);
        mere.gameObject.SetActive(false);
    }

    IEnumerator Aller(Transform t, Vector3 cible, float duree)
    {
        Vector3 d = t.position;
        for (float x = 0f; x < 1f; x += Time.deltaTime / duree)
        {
            Vector3 p = Vector3.Lerp(d, cible, x);
            p.y = d.y + Mathf.Abs(Mathf.Sin(x * duree * 3f)) * 0.03f;
            Vector3 v = cible - t.position; v.y = 0f;
            if (v.sqrMagnitude > 0.0004f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(v), 8f * Time.deltaTime);
            t.position = p;
            yield return null;
        }
        t.position = new Vector3(cible.x, d.y, cible.z);
    }

    IEnumerator Dire(string qui, string texte, float duree)
    {
        string affiche = Langue.Sous(texte);       // sous-titre dans la langue choisie (le texte reçu est le français)
        locuteur = Langue.Nom(qui);
        sousTitre = affiche;
        float voix = Voix.Dire(qui, texte);   // la réplique est dite en russe, le sous-titre est dans la langue choisie
        if (voix + 0.6f > duree) duree = voix + 0.6f;
        yield return new WaitForSeconds(duree);
        if (sousTitre == affiche) { sousTitre = ""; locuteur = ""; }
    }

    IEnumerator Fondu(float de, float vers, float duree)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / duree)
        {
            fondu = Mathf.Lerp(de, vers, t);
            yield return null;
        }
        fondu = vers;
    }

    // ---------------------------------------------------------------- Affichage : fondu, titre, sous-titres, objectif
    void OnGUI()
    {
        if (noir == null)
        {
            noir = new Texture2D(1, 1);
            noir.SetPixel(0, 0, Color.white);
            noir.Apply();
        }
        int h = Screen.height;
        if (styleSous == null)
        {
            styleSous = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            styleObj = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft };
            styleCarte = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            styleCarte2 = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        }
        styleSous.fontSize = Mathf.RoundToInt(h * 0.032f);
        styleObj.fontSize = Mathf.RoundToInt(h * 0.026f);
        styleCarte.fontSize = Mathf.RoundToInt(h * 0.08f);
        styleCarte2.fontSize = Mathf.RoundToInt(h * 0.035f);

        if (choixLangue)
        {
            DessinerChoixLangue(h);
            return;
        }

        if (!string.IsNullOrEmpty(objectif))
        {
            styleObj.normal.textColor = new Color(1f, 0.85f, 0.45f, 1f);
            GUI.Label(new Rect(h * 0.03f, h * 0.03f, Screen.width * 0.6f, h * 0.06f), Langue.Sous("Objectif :") + " " + Langue.Sous(objectif), styleObj);
        }
        if (!string.IsNullOrEmpty(sousTitre))
        {
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(Screen.width * 0.1f, h * 0.80f, Screen.width * 0.8f, h * 0.13f), noir);
            GUI.color = Color.white;
            styleSous.normal.textColor = new Color(1f, 0.96f, 0.88f, 1f);
            GUI.Label(new Rect(Screen.width * 0.12f, h * 0.80f, Screen.width * 0.76f, h * 0.13f), locuteur + " : " + sousTitre, styleSous);
        }
        if (fondu > 0.001f)
        {
            GUI.color = new Color(0f, 0f, 0f, fondu);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, h), noir);
            GUI.color = Color.white;
        }
        if (!string.IsNullOrEmpty(carte) && fondu > 0.95f)
        {
            styleCarte.normal.textColor = new Color(0.95f, 0.9f, 0.8f, 1f);
            styleCarte2.normal.textColor = new Color(0.8f, 0.75f, 0.65f, 1f);
            GUI.Label(new Rect(0f, h * 0.35f, Screen.width, h * 0.15f), Langue.Sous(carte), styleCarte);
            GUI.Label(new Rect(0f, h * 0.50f, Screen.width, h * 0.08f), Langue.Sous(carte2), styleCarte2);
        }
        if (!string.IsNullOrEmpty(erreurChargement))
        {
            styleSous.normal.textColor = new Color(1f, 0.6f, 0.5f, 1f);
            GUI.Label(new Rect(Screen.width * 0.1f, h * 0.65f, Screen.width * 0.8f, h * 0.25f), erreurChargement, styleSous);
        }
    }

    // ---------------------------------------------------------------- Menu de début
    bool pageSucces;
    Vector2 defil;

    void NouvellePartie()
    {
        Langue.Courante = (LangueId)selectionLangue;
        choixLangue = false;
    }

    void Continuer()
    {
        if (!Sauvegarde.Preparer()) return;
        choixLangue = false;
        StopAllCoroutines();
        fin = true;
        Charger();
    }

    void DessinerChoixLangue(int h)
    {
        int w = Screen.width;
        GUI.color = new Color(0.03f, 0.04f, 0.09f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), noir);
        // la neige
        GUI.color = new Color(1f, 1f, 1f, 0.55f);
        for (int i = 0; i < 90; i++)
        {
            float v = 0.035f + (i % 7) * 0.008f;
            float x = Mathf.Repeat(i * 0.6180339f + Mathf.Sin(Time.unscaledTime * 0.6f + i) * 0.008f, 1f) * w;
            float y = Mathf.Repeat(i * 0.754877f + Time.unscaledTime * v, 1f) * h;
            float t = h * (0.002f + (i % 3) * 0.0015f);
            GUI.DrawTexture(new Rect(x, y, t, t), noir);
        }
        GUI.color = Color.white;

        styleCarte.normal.textColor = new Color(0.95f, 0.78f, 0.4f, 1f);
        GUI.Label(new Rect(0f, h * 0.05f, w, h * 0.13f), "NOËL 1975", styleCarte);

        if (styleBoutonLangue == null)
            styleBoutonLangue = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter };
        styleBoutonLangue.fontSize = Mathf.RoundToInt(h * 0.035f);
        var petit = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(h * 0.022f), wordWrap = true };

        if (pageSucces) { DessinerSucces(w, h, petit); return; }

        float bw = h * 0.6f, bh = h * 0.08f, x0 = (w - bw) / 2f, y0 = h * 0.26f, pas = h * 0.1f;
        if (GUI.Button(new Rect(x0, y0, bw, bh), Langue.T("Nouvelle partie"), styleBoutonLangue)) NouvellePartie();
        GUI.enabled = Sauvegarde.Existe;
        if (GUI.Button(new Rect(x0, y0 + pas, bw, bh), Langue.T("Continuer"), styleBoutonLangue)) Continuer();
        GUI.enabled = true;
        string compte = (Succes.Debloques + Succes.FinsDebloquees) + " / " + (Succes.Liste.Length + Succes.Fins.Length);
        if (GUI.Button(new Rect(x0, y0 + 2f * pas, bw, bh), Langue.T("Succès") + "  (" + compte + ")", styleBoutonLangue)) { pageSucces = true; defil = Vector2.zero; }
        if (GUI.Button(new Rect(x0, y0 + 3f * pas, bw, bh), Langue.T("Sous-titres") + " : " + NOMS_LANGUES[selectionLangue], styleBoutonLangue))
        {
            selectionLangue = (selectionLangue + 1) % 3;
            Langue.Courante = (LangueId)selectionLangue;
        }
        if (GUI.Button(new Rect(x0, y0 + 4f * pas, bw, bh), Langue.T("Quitter le jeu"), styleBoutonLangue))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        GUI.Label(new Rect(0f, h * 0.88f, w, h * 0.05f), "Les voix restent en russe  ·  Voices stay in Russian  ·  Голоса остаются русскими", petit);
    }

    void DessinerSucces(int w, int h, GUIStyle petit)
    {
        GUI.Label(new Rect(0f, h * 0.18f, w, h * 0.05f), Langue.T("Tu peux tous les obtenir !"), petit);
        float lw = Mathf.Min(w * 0.85f, h * 1.1f), x0 = (w - lw) / 2f, ligne = h * 0.05f;
        var gauche = new GUIStyle(petit) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(h * 0.027f), wordWrap = false };
        defil = GUI.BeginScrollView(new Rect(x0, h * 0.25f, lw, h * 0.58f), defil, new Rect(0f, 0f, lw - 20f, ligne * (Succes.Fins.Length + Succes.Liste.Length + 2)));
        float y = 0f;
        for (int g = 0; g < 2; g++)
        {
            var liste = g == 0 ? Succes.Fins : Succes.Liste;
            GUI.color = new Color(0.95f, 0.75f, 0.35f);
            GUI.Label(new Rect(0f, y, lw, ligne), Langue.T(g == 0 ? "Fins" : "Succès"), gauche);
            y += ligne;
            foreach (var d in liste)
            {
                bool ok = Succes.EstDebloque(d.id);
                GUI.color = ok ? Color.white : new Color(0.6f, 0.6f, 0.65f);
                GUI.Label(new Rect(20f, y, lw - 40f, ligne), (ok ? "★  " + Succes.Titre(d) : "☆  ???") + (ok ? "  —  " + Succes.Description(d) : ""), gauche);
                y += ligne;
            }
        }
        GUI.color = Color.white;
        GUI.EndScrollView();
        if (GUI.Button(new Rect((w - h * 0.4f) / 2f, h * 0.86f, h * 0.4f, h * 0.08f), Langue.T("Retour"), styleBoutonLangue)) pageSucces = false;
    }
}
