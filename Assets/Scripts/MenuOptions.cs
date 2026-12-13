using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu pause / options, qui s'installe tout seul au lancement du jeu (rien à placer dans la scène).
/// Ouverture : P ou Échap (géré par SimpleFPS : le jeu est en pause, le curseur est libre).
/// Contenu : Reprendre, qualité graphique (comme F10), langue des sous-titres, volume, sensibilité de la souris,
/// liste des touches, liste des succès (Succes.cs), quitter le jeu.
/// Affiche aussi l'encadré « Succès débloqué » en haut de l'écran, et surveille ce qui n'a pas de point d'accroche (le courant rétabli).
/// </summary>
public class MenuOptions : MonoBehaviour
{
    enum Ecran { Principal, Touches, Succes }

    const string CLE_VOLUME = "volume_general", CLE_SENSI = "sensibilite_souris";

    static MenuOptions instance;
    SimpleFPS fps;
    Ecran ecran = Ecran.Principal;
    bool confirmeQuitter;
    float volume = 1f, sensi = 1f, sensiBase;
    float prochaineRecherche, prochaineVerif;
    Vector2 defilement;
    bool ongletFins;
    string infoSauvegarde = "";

    // encadré « Succès débloqué »
    readonly Queue<Succes.Def> file = new Queue<Succes.Def>();
    Succes.Def courant;
    float courantDebut;

    GUIStyle sTitre, sBouton, sLabel, sPetit, sToastTitre, sToastTexte;
    Texture2D blanc, fondBouton, fondSurvol;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Demarrer()
    {
        if (instance != null) return;
        var go = new GameObject("MenuOptions");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MenuOptions>();
    }

    public static void Annoncer(Succes.Def d)
    {
        if (instance != null) instance.file.Enqueue(d);
    }

    void Awake()
    {
        volume = PlayerPrefs.GetFloat(CLE_VOLUME, 1f);
        sensi = PlayerPrefs.GetFloat(CLE_SENSI, 1f);
        AudioListener.volume = volume;
        SceneManager.sceneLoaded += SceneChargee;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= SceneChargee;
    }

    void SceneChargee(Scene s, LoadSceneMode m)
    {
        fps = null;
        sensiBase = 0f;
        ecran = Ecran.Principal;
        confirmeQuitter = false;
    }

    void Update()
    {
        if (fps == null && Time.unscaledTime >= prochaineRecherche)
        {
            prochaineRecherche = Time.unscaledTime + 0.5f;
            var j = GameObject.Find("Joueur");
            fps = j != null ? j.GetComponent<SimpleFPS>() : null;
            if (fps != null)
            {
                if (sensiBase <= 0f) sensiBase = fps.sensibilite;
                fps.sensibilite = sensiBase * sensi;
            }
        }

        if (Time.unscaledTime >= prochaineVerif)
        {
            prochaineVerif = Time.unscaledTime + 0.5f;
            if (BoitierElectrique.CourantRetabli) Succes.Debloquer("courant");
        }

        if (courant == null && file.Count > 0)
        {
            courant = file.Dequeue();
            courantDebut = Time.unscaledTime;
            SonsProcedural.Jouer2D(Son.Ramasse, 0.8f);
        }
        else if (courant != null && Time.unscaledTime - courantDebut > 4.5f)
        {
            courant = null;
        }

        if (fps == null || !fps.EnPause) { ecran = Ecran.Principal; confirmeQuitter = false; }
    }

    // ------------------------------------------------------------------ dessin
    void Styles(int h)
    {
        if (blanc == null)
        {
            blanc = new Texture2D(1, 1);
            blanc.SetPixel(0, 0, Color.white);
            blanc.Apply();
            fondBouton = new Texture2D(1, 1);
            fondBouton.SetPixel(0, 0, new Color(0.2f, 0.16f, 0.13f, 1f));
            fondBouton.Apply();
            fondSurvol = new Texture2D(1, 1);
            fondSurvol.SetPixel(0, 0, new Color(0.36f, 0.27f, 0.17f, 1f));
            fondSurvol.Apply();
        }
        if (sTitre == null)
        {
            sTitre = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            sBouton = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter };
            sBouton.normal.background = fondBouton;
            sBouton.hover.background = fondSurvol;
            sBouton.active.background = fondSurvol;
            sBouton.normal.textColor = new Color(0.95f, 0.9f, 0.78f, 1f);
            sBouton.hover.textColor = Color.white;
            sBouton.active.textColor = Color.white;
            sLabel = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, wordWrap = true };
            sPetit = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            sToastTitre = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            sToastTexte = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, wordWrap = true };
        }
        sTitre.fontSize = Mathf.RoundToInt(h * 0.05f);
        sBouton.fontSize = Mathf.RoundToInt(h * 0.028f);
        sLabel.fontSize = Mathf.RoundToInt(h * 0.026f);
        sPetit.fontSize = Mathf.RoundToInt(h * 0.022f);
        sToastTitre.fontSize = Mathf.RoundToInt(h * 0.03f);
        sToastTexte.fontSize = Mathf.RoundToInt(h * 0.022f);
        sTitre.normal.textColor = new Color(0.95f, 0.8f, 0.45f, 1f);
        sLabel.normal.textColor = new Color(0.95f, 0.9f, 0.78f, 1f);
        sPetit.normal.textColor = new Color(0.7f, 0.66f, 0.6f, 1f);
        sToastTitre.normal.textColor = new Color(1f, 0.85f, 0.45f, 1f);
        sToastTexte.normal.textColor = new Color(0.92f, 0.9f, 0.85f, 1f);
    }

    void Rc(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, blanc);
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        GUI.depth = -100;
        int w = Screen.width, h = Screen.height;
        Styles(h);

        // --- encadré « Succès débloqué »
        if (courant != null)
        {
            float t = Time.unscaledTime - courantDebut;
            float a = Mathf.Clamp01(Mathf.Min(t / 0.3f, (4.5f - t) / 0.4f));
            float bw = Mathf.Min(w * 0.5f, h * 0.9f), bh = h * 0.1f;
            var r = new Rect((w - bw) / 2f, h * 0.03f, bw, bh);
            Rc(r, new Color(0.08f, 0.06f, 0.05f, 0.92f * a));
            Rc(new Rect(r.x, r.y, bh * 0.12f, bh), new Color(0.95f, 0.75f, 0.3f, a));
            var c0 = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(r.x + bh * 0.3f, r.y + bh * 0.04f, bw - bh * 0.4f, bh * 0.4f), Langue.T(Succes.EstUneFin(courant) ? "Fin débloquée" : "Succès débloqué") + " : " + Succes.Titre(courant), sToastTitre);
            GUI.Label(new Rect(r.x + bh * 0.3f, r.y + bh * 0.46f, bw - bh * 0.4f, bh * 0.5f), Succes.Description(courant), sToastTexte);
            GUI.color = c0;
        }

        if (fps == null || !fps.EnPause) { infoSauvegarde = ""; return; }

        // --- fond et panneau
        Rc(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.72f));
        float pw = Mathf.Min(w * 0.92f, h * 1.05f), ph = h * 0.88f;
        var p = new Rect((w - pw) / 2f, (h - ph) / 2f, pw, ph);
        Rc(p, new Color(0.09f, 0.075f, 0.07f, 0.97f));
        Rc(new Rect(p.x, p.y, p.width, 3f), new Color(0.75f, 0.55f, 0.25f, 1f));
        Rc(new Rect(p.x, p.yMax - 3f, p.width, 3f), new Color(0.75f, 0.55f, 0.25f, 1f));

        if (ecran == Ecran.Principal) Principal(p);
        else if (ecran == Ecran.Touches) Touches(p);
        else Liste(p);
    }

    void Principal(Rect p)
    {
        float mx = p.width * 0.1f, bw = p.width - 2f * mx, bh = p.height * 0.058f, gap = p.height * 0.009f;
        float y = p.y + p.height * 0.03f;
        GUI.Label(new Rect(p.x, y, p.width, p.height * 0.09f), Langue.T("Pause"), sTitre);
        y += p.height * 0.11f;

        if (Bouton(new Rect(p.x + mx, y, bw, bh), Langue.T("Reprendre"))) fps.DefinirPause(false);
        y += bh + gap;

        if (FinDeJeu.Instance != null)
        {
            if (Bouton(new Rect(p.x + mx, y, bw, bh), Langue.T("Indices") + "   (H)"))
            {
                fps.DefinirPause(false);
                Indices.Ouvrir();
            }
            y += bh + gap;
            if (Bouton(new Rect(p.x + mx, y, bw, bh), Langue.T(infoSauvegarde == "" ? "Sauvegarder la partie" : infoSauvegarde)))
                Sauvegarde.Sauver(out infoSauvegarde);
            y += bh + gap;
        }

        string q = Langue.T(QualiteJeu.Actuel == QualiteJeu.Niveau.Basse ? "Qualité graphique : Basse" : QualiteJeu.Actuel == QualiteJeu.Niveau.Moyenne ? "Qualité graphique : Moyenne" : "Qualité graphique : Élevée");
        if (Bouton(new Rect(p.x + mx, y, bw, bh), q + "   (F10)")) QualiteJeu.Suivant();
        y += bh + gap;

        var l = Langue.Courante;
        string nomLangue = l == LangueId.Francais ? "Français" : l == LangueId.Anglais ? "English" : "Русский";
        if (Bouton(new Rect(p.x + mx, y, bw, bh), Langue.T("Sous-titres") + " : " + nomLangue))
            Langue.Courante = l == LangueId.Francais ? LangueId.Anglais : l == LangueId.Anglais ? LangueId.Russe : LangueId.Francais;
        y += bh + gap;

        GUI.Label(new Rect(p.x + mx, y, bw * 0.4f, bh), Langue.T("Volume"), sLabel);
        float v = GUI.HorizontalSlider(new Rect(p.x + mx + bw * 0.42f, y + bh * 0.4f, bw * 0.58f, bh * 0.3f), volume, 0f, 1f);
        if (!Mathf.Approximately(v, volume)) { volume = v; AudioListener.volume = v; PlayerPrefs.SetFloat(CLE_VOLUME, v); }
        y += bh + gap;

        GUI.Label(new Rect(p.x + mx, y, bw * 0.4f, bh), Langue.T("Sensibilité de la souris"), sLabel);
        float s = GUI.HorizontalSlider(new Rect(p.x + mx + bw * 0.42f, y + bh * 0.4f, bw * 0.58f, bh * 0.3f), sensi, 0.4f, 2f);
        if (!Mathf.Approximately(s, sensi))
        {
            sensi = s;
            PlayerPrefs.SetFloat(CLE_SENSI, s);
            if (fps != null && sensiBase > 0f) fps.sensibilite = sensiBase * sensi;
        }
        y += bh + gap;

        if (Bouton(new Rect(p.x + mx, y, bw, bh), Langue.T("Touches"))) ecran = Ecran.Touches;
        y += bh + gap;

        if (Bouton(new Rect(p.x + mx, y, bw, bh), Langue.T("Succès") + "  (" + Succes.Debloques + " / " + Succes.Liste.Length + ")")) ecran = Ecran.Succes;
        y += bh + gap;

        string quit = confirmeQuitter ? Langue.T("Confirmer : quitter le jeu ?") : Langue.T("Quitter le jeu");
        if (Bouton(new Rect(p.x + mx, y, bw, bh), quit))
        {
            if (!confirmeQuitter) confirmeQuitter = true;
            else
            {
                PlayerPrefs.Save();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }
        y += bh + gap;

        GUI.Label(new Rect(p.x, p.yMax - p.height * 0.06f, p.width, p.height * 0.05f), Langue.T("P ou Échap : reprendre"), sPetit);
    }

    void Touches(Rect p)
    {
        float mx = p.width * 0.1f, bw = p.width - 2f * mx;
        GUI.Label(new Rect(p.x, p.y + p.height * 0.03f, p.width, p.height * 0.09f), Langue.T("Touches"), sTitre);
        string[] lignes =
        {
            "Z Q S D / flèches : marcher",
            "Souris : regarder",
            "C (maintenir) : s'accroupir",
            "E : utiliser, ramasser, ouvrir",
            "P ou Échap : pause et options",
            "F10 : changer la qualité graphique",
            "Album photo : A / D pour tourner les pages, F pour prendre la clé"
        };
        float y = p.y + p.height * 0.15f, lh = p.height * 0.085f;
        foreach (var t in lignes)
        {
            GUI.Label(new Rect(p.x + mx, y, bw, lh), Langue.T(t), sLabel);
            y += lh;
        }
        if (Bouton(new Rect(p.x + mx, p.yMax - p.height * 0.13f, bw, p.height * 0.08f), Langue.T("Retour"))) ecran = Ecran.Principal;
    }

    void Liste(Rect p)
    {
        float mx = p.width * 0.08f, bw = p.width - 2f * mx;
        // deux onglets : Succès et Fins
        float ow = bw * 0.48f, oy = p.y + p.height * 0.04f, oh = p.height * 0.075f;
        string ts = Langue.T("Succès") + "  (" + Succes.Debloques + " / " + Succes.Liste.Length + ")";
        string tf = Langue.T("Fins") + "  (" + Succes.FinsDebloquees + " / " + Succes.Fins.Length + ")";
        if (Bouton(new Rect(p.x + mx, oy, ow, oh), ongletFins ? ts : "▶ " + ts)) ongletFins = false;
        if (Bouton(new Rect(p.x + mx + bw - ow, oy, ow, oh), ongletFins ? "▶ " + tf : tf)) ongletFins = true;
        var liste = ongletFins ? Succes.Fins : Succes.Liste;
        float rowH = p.height * 0.085f;
        var zone = new Rect(p.x + mx, p.y + p.height * 0.14f, bw, p.height * 0.68f);
        var contenu = new Rect(0f, 0f, bw - 20f, rowH * liste.Length);
        defilement = GUI.BeginScrollView(zone, defilement, contenu);
        float y = 0f;
        foreach (var d in liste)
        {
            bool ok = Succes.EstDebloque(d.id);
            Rc(new Rect(0f, y + rowH * 0.1f, rowH * 0.7f, rowH * 0.7f), ok ? new Color(0.9f, 0.7f, 0.25f, 1f) : new Color(0.25f, 0.23f, 0.22f, 1f));
            sLabel.normal.textColor = ok ? new Color(1f, 0.9f, 0.6f, 1f) : new Color(0.55f, 0.52f, 0.5f, 1f);
            GUI.Label(new Rect(rowH * 0.9f, y, bw - rowH * 1.2f, rowH * 0.45f), ok ? Succes.Titre(d) : "???", sLabel);
            GUI.Label(new Rect(rowH * 0.9f, y + rowH * 0.42f, bw - rowH * 1.2f, rowH * 0.5f), ok ? Succes.Description(d) : "???", sPetit);
            y += rowH;
        }
        sLabel.normal.textColor = new Color(0.95f, 0.9f, 0.78f, 1f);
        GUI.EndScrollView();
        if (Bouton(new Rect(p.x + mx, p.yMax - p.height * 0.13f, bw, p.height * 0.08f), Langue.T("Retour"))) ecran = Ecran.Principal;
    }

    bool Bouton(Rect r, string texte)
    {
        return GUI.Button(r, texte, sBouton);
    }
}
