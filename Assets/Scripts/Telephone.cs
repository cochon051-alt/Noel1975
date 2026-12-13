using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Téléphone mural des années 1970 (à gauche de la porte de la cave).
/// E : décrocher. On compose avec la souris (clic sur le cadran) ou au clavier (0-9), Entrée pour appeler,
/// Retour arrière pour effacer, Échap (ou E) pour raccrocher.
/// Numéros de l'URSS de 1975 : 01 pompiers, 02 milice (police), 03 secours (ambulance), plus le numéro de maman.
/// Le texte de chaque conversation se modifie dans Construire().
/// </summary>
public class Telephone : MonoBehaviour, IInteractable
{
    public string numeroMaman = "2473105";   // chiffres seulement (affiché 247-31-05)
    public bool mamanDecroche = false;       // false : personne ne répond (les parents sont encore sur la route)
    public string numeroAmi = "3185042";     // l'ami de Piotrov (Stepan) : numéro sur le post-it du tiroir de la commode (affiché 318-50-42)
    public bool reseauDisponible = false;    // vrai : les appels passent toujours. Sinon le réseau revient quand les 2 fusibles sont dans le boîtier électrique
    bool Reseau { get { return reseauDisponible || BoitierElectrique.Complet; } }

    class Ligne
    {
        public string qui, texte;
        public Ligne(string q, string t) { qui = q; texte = t; }
    }

    class Contact
    {
        public string chiffres;
        public int sonneries = 2;
        public bool decroche = true;     // quelqu'un décroche (sinon : pensées de Vadim)
        public bool coupure;             // la ligne se coupe dans les parasites à la fin
        public bool occupe;              // tonalité occupé pendant la réplique
        public Ligne[] lignes;
    }

    enum Etat { Compose, Appel }

    readonly List<Contact> contacts = new List<Contact>();
    bool ouvert, sonne;
    Etat etat;
    string numero = "";
    float dernierChiffre, ouvertDepuis;
    string locuteur = "", texte = "", statut = "";
    SimpleFPS fps;
    AudioSource ton, bruit, cloche;
    Coroutine routine;

    static Texture2D dBlanc, dBeige, dClair, dActif;
    GUIStyle sTrou, sTitre, sNote, sStatut, sBouton, sSous, sAide;

    // ------------------------------------------------------------------ Mise en place
    void Awake()
    {
        ton = gameObject.AddComponent<AudioSource>();
        ton.spatialBlend = 0f; ton.playOnAwake = false; ton.loop = true; ton.volume = 0.5f;
        bruit = gameObject.AddComponent<AudioSource>();
        bruit.spatialBlend = 0f; bruit.playOnAwake = false;
        cloche = gameObject.AddComponent<AudioSource>();
        cloche.spatialBlend = 1f; cloche.rolloffMode = AudioRolloffMode.Linear;
        cloche.minDistance = 2f; cloche.maxDistance = 30f; cloche.loop = true; cloche.playOnAwake = false;
        Construire();
    }

    // Les numéros et ce qu'on y entend : à modifier librement
    void Construire()
    {
        contacts.Clear();
        contacts.Add(new Contact
        {
            chiffres = "01", sonneries = 2,
            lignes = new[]
            {
                new Ligne("Pompiers", "Pompiers, j'écoute. Où est le feu ?"),
                new Ligne("Vadim", "Euh… non, rien. Pardon, je me suis trompé de numéro."),
                new Ligne("Pompiers", "Alors libère la ligne, petit. Elle est réservée aux urgences.")
            }
        });
        contacts.Add(new Contact
        {
            chiffres = "02", sonneries = 3, coupure = true,
            lignes = new[]
            {
                new Ligne("Milice", "Milice du district, j'écoute."),
                new Ligne("Vadim", "Bonsoir… Je suis chez mon oncle, dans la forêt. Je voudrais…"),
                new Ligne("Milice", "Je vous entends très mal… la neige a abîmé la ligne… rappelez demain matin…")
            }
        });
        contacts.Add(new Contact
        {
            chiffres = "03", sonneries = 2,
            lignes = new[]
            {
                new Ligne("Secours", "Secours, quelle est votre urgence ?"),
                new Ligne("Vadim", "Je ne sais pas encore… Est-ce que vous pouvez venir jusqu'à la forêt ?"),
                new Ligne("Secours", "Avec cette neige, aucune voiture ne monte là-haut avant demain. Restez au chaud et ne sortez pas.")
            }
        });
        contacts.Add(new Contact
        {
            chiffres = numeroAmi, sonneries = 3,
            lignes = new[]
            {
                new Ligne("Stepan", "Allô ? Qui est à l'appareil ?"),
                new Ligne("Vadim", "Bonsoir… Je suis Vadim, le neveu de Piotrov."),
                new Ligne("Stepan", "Le neveu ? Il ne m'a jamais parlé de toi. Fais attention, petit : il n'aime pas qu'on fouille chez lui.")
            }
        });
        if (mamanDecroche)
        {
            contacts.Add(new Contact
            {
                chiffres = numeroMaman, sonneries = 3,
                lignes = new[]
                {
                    new Ligne("Maman", "Allô ? Vadim ? Mon chéri, c'est toi ? Tu es bien arrivé ?"),
                    new Ligne("Vadim", "Oui maman… L'oncle Piotrov est un peu bizarre, tu sais."),
                    new Ligne("Maman", "Ne dis pas de bêtises. Sois gentil avec lui. Je te laisse, je t'embrasse. À demain.")
                }
            });
        }
        else
        {
            contacts.Add(new Contact
            {
                chiffres = numeroMaman, sonneries = 5, decroche = false,
                lignes = new[] { new Ligne("Vadim", "Personne ne répond… Ils ne sont sûrement pas encore rentrés à Moscou.") }
            });
        }
    }

    Contact Trouver(string n)
    {
        for (int i = 0; i < contacts.Count; i++)
            if (contacts[i].chiffres == n) return contacts[i];
        return null;
    }

    Contact Inconnu()
    {
        return new Contact
        {
            chiffres = "?", sonneries = 0, decroche = false, occupe = true,
            lignes = new[] { new Ligne("Vadim", "Ça sonne occupé… Je me suis peut-être trompé de numéro.") }
        };
    }

    // ------------------------------------------------------------------ Utilisation
    public void Interagir()
    {
        if (ouvert) return;
        var j = GameObject.Find("Joueur");
        if (j == null) return;
        fps = j.GetComponent<SimpleFPS>();
        if (fps == null) return;

        ouvert = true;
        ouvertDepuis = Time.unscaledTime;
        fps.bloque = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        numero = "";
        texte = ""; locuteur = ""; statut = "";
        bruit.PlayOneShot(SonsProcedural.Get(Son.TelDecroche), 0.8f);

        if (sonne)
        {
            sonne = false;
            cloche.Stop();
            etat = Etat.Appel;
            routine = StartCoroutine(AppelEntrant());
        }
        else
        {
            etat = Etat.Compose;
            DemarrerTonalite();
        }
    }

    /// <summary>Fait sonner le téléphone (à appeler depuis un événement du jeu). E pour décrocher.</summary>
    public void Sonner()
    {
        if (ouvert || sonne) return;
        sonne = true;
        cloche.clip = SonsProcedural.Get(Son.TelSonnerie);
        cloche.Play();
    }

    [ContextMenu("Faire sonner (test)")]
    void FaireSonnerTest() { Sonner(); }

    void Fermer()
    {
        if (!ouvert) return;
        if (routine != null) { StopCoroutine(routine); routine = null; }
        Voix.Arreter();
        ton.Stop();
        bruit.Stop();
        ouvert = false;
        if (fps != null) fps.bloque = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SonsProcedural.Jouer2D(Son.TelRaccroche, 0.8f);
    }

    void DemarrerTonalite()
    {
        ton.clip = SonsProcedural.Get(Son.TelTonalite);
        ton.loop = true;
        ton.volume = 0.5f;
        ton.Play();
    }

    void Chiffre(int c)
    {
        if (!ouvert || etat != Etat.Compose || numero.Length >= 8) return;
        ton.Stop();
        numero += c.ToString();
        dernierChiffre = Time.unscaledTime;
        bruit.PlayOneShot(SonsProcedural.Cadran(c), 0.9f);
    }

    void Efface()
    {
        if (!ouvert || etat != Etat.Compose || numero.Length == 0) return;
        numero = numero.Substring(0, numero.Length - 1);
        dernierChiffre = Time.unscaledTime;
        if (numero.Length == 0) DemarrerTonalite();
    }

    void Appeler()
    {
        if (!ouvert || etat != Etat.Compose || numero.Length == 0) return;
        ton.Stop();
        if (numero == "02" && BacheCorps.Decouvert && FinDeJeu.Instance != null)   // la fin : on appelle la milice
        {
            Fermer();
            FinDeJeu.Instance.AppelerPolice();
            return;
        }
        if (!Reseau)
        {
            etat = Etat.Appel;
            routine = StartCoroutine(PasDeReseau());
            return;
        }
        var c = Trouver(numero);
        if (c == null) c = Inconnu();
        etat = Etat.Appel;
        routine = StartCoroutine(Conversation(c));
    }

    // Comme sur un vrai téléphone : l'appel part tout seul quelques secondes après le dernier chiffre
    void Update()
    {
        if (!ouvert || etat != Etat.Compose || numero.Length == 0) return;
        float attente = Time.unscaledTime - dernierChiffre;
        bool exact = Trouver(numero) != null;
        bool complet = numero.Length >= 7;
        if ((exact && attente > 1.2f) || (complet && attente > 1.0f) || attente > 4.5f) Appeler();
    }

    // ------------------------------------------------------------------ Conversations
    IEnumerator Conversation(Contact c)
    {
        if (c.chiffres == numeroAmi) Succes.Debloquer("stepan");    // dès que l'appel part, même si on raccroche
        if (c.occupe)
        {
            ton.clip = SonsProcedural.Get(Son.TelOccupe);
            ton.loop = true; ton.volume = 0.5f; ton.Play();
        }
        else if (c.sonneries > 0)
        {
            statut = "Ça sonne…";
            ton.clip = SonsProcedural.Get(Son.TelAttente);
            ton.loop = true; ton.volume = 0.6f; ton.Play();
            yield return new WaitForSecondsRealtime(c.sonneries * 3f);
            ton.Stop();
        }
        statut = "";

        if (c.decroche)
        {
            bruit.PlayOneShot(SonsProcedural.Get(Son.TelDecroche), 0.6f);
            yield return new WaitForSecondsRealtime(0.5f);
        }
        foreach (var l in c.lignes)
        {
            locuteur = Langue.Nom(l.qui);      // sous-titre dans la langue choisie (voix : toujours en russe)
            texte = Langue.Sous(l.texte);
            float voix = Voix.Dire(l.qui, l.texte, null, l.qui != "Vadim");   // en russe ; l'interlocuteur est filtré comme dans un combiné
            yield return new WaitForSecondsRealtime(Mathf.Max(1.8f + l.texte.Length * 0.045f, voix + 0.6f));
        }
        locuteur = ""; texte = "";

        if (c.coupure)
        {
            bruit.PlayOneShot(SonsProcedural.Get(Son.Parasites), 0.9f);
            statut = "…";
            yield return new WaitForSecondsRealtime(1.4f);
        }
        if (c.decroche)
        {
            bruit.PlayOneShot(SonsProcedural.Get(Son.TelRaccroche), 0.7f);
            statut = "On a raccroché.";
        }
        ton.Stop();
        yield return new WaitForSecondsRealtime(1.3f);
        Recomposer();
    }

    // Aucun appel ne passe tant que les fusibles ne sont pas dans le boîtier électrique : une voix enregistrée demande de réparer l'Internet
    IEnumerator PasDeReseau()
    {
        bruit.PlayOneShot(SonsProcedural.Get(Son.Parasites), 0.7f);
        statut = "…";
        yield return new WaitForSecondsRealtime(1.2f);
        statut = "";
        locuteur = Langue.Nom("Opératrice");
        texte = Langue.Sous("Veuillez réparer l'Internet.");
        float voix = Voix.Dire("Opératrice", "Veuillez réparer l'Internet.", null, true);
        yield return new WaitForSecondsRealtime(Mathf.Max(2.4f, voix + 0.8f));
        locuteur = ""; texte = "";
        Recomposer();
    }

    // Appel entrant (quand le téléphone sonne tout seul). À remplacer par la vraie scène plus tard.
    IEnumerator AppelEntrant()
    {
        locuteur = Langue.Nom("Vadim"); texte = Langue.Sous("Allô ?");
        float voixAllo = Voix.Dire("Vadim", "Allô ?");
        yield return new WaitForSecondsRealtime(Mathf.Max(2.2f, voixAllo + 0.6f));
        locuteur = ""; texte = Langue.Sous("… On entend quelqu'un respirer, tout près du combiné.");
        yield return new WaitForSecondsRealtime(3.6f);
        texte = "";
        bruit.PlayOneShot(SonsProcedural.Get(Son.Parasites), 0.8f);
        yield return new WaitForSecondsRealtime(1.2f);
        bruit.PlayOneShot(SonsProcedural.Get(Son.TelRaccroche), 0.8f);
        statut = "On a raccroché.";
        yield return new WaitForSecondsRealtime(1.3f);
        Recomposer();
    }

    void Recomposer()
    {
        routine = null;
        numero = "";
        texte = ""; locuteur = ""; statut = "";
        etat = Etat.Compose;
        DemarrerTonalite();
    }

    // ------------------------------------------------------------------ Affichage
    static string Formater(string n)
    {
        if (n.Length <= 3) return n;
        if (n.Length <= 5) return n.Substring(0, 3) + "-" + n.Substring(3);
        return n.Substring(0, 3) + "-" + n.Substring(3, 2) + "-" + n.Substring(5);
    }

    static Texture2D Disque(Color c)
    {
        int n = 96;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        float r = n * 0.5f - 1f;
        float m = (n - 1) * 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x - m, dy = y - m;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                t.SetPixel(x, y, new Color(c.r, c.g, c.b, Mathf.Clamp01(r - d + 0.5f)));
            }
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        t.Apply();
        return t;
    }

    void PreparerStyles()
    {
        if (dBlanc == null)
        {
            dBlanc = Disque(Color.white);
            dBeige = Disque(new Color(0.86f, 0.80f, 0.66f));
            dClair = Disque(new Color(1f, 0.93f, 0.65f));
            dActif = Disque(new Color(0.70f, 0.60f, 0.40f));
        }
        if (sTrou != null) return;
        sTrou = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        sTrou.border = new RectOffset(0, 0, 0, 0);
        sTrou.padding = new RectOffset(0, 0, 0, 0);
        sTrou.margin = new RectOffset(0, 0, 0, 0);
        sTrou.normal.background = dBeige; sTrou.onNormal.background = dBeige;
        sTrou.hover.background = dClair; sTrou.onHover.background = dClair;
        sTrou.active.background = dActif; sTrou.onActive.background = dActif;
        sTrou.focused.background = dBeige; sTrou.onFocused.background = dBeige;
        Color noir = new Color(0.08f, 0.06f, 0.05f);
        sTrou.normal.textColor = noir; sTrou.onNormal.textColor = noir;
        sTrou.hover.textColor = noir; sTrou.onHover.textColor = noir;
        sTrou.active.textColor = noir; sTrou.onActive.textColor = noir;
        sTrou.focused.textColor = noir; sTrou.onFocused.textColor = noir;

        sTitre = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
        sTitre.normal.textColor = new Color(1f, 0.92f, 0.7f);
        sNote = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true };
        sNote.normal.textColor = new Color(0.16f, 0.10f, 0.05f);
        sStatut = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
        sStatut.normal.textColor = new Color(0.8f, 0.8f, 0.75f);
        sBouton = new GUIStyle(GUI.skin.button);
        sSous = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
        sSous.normal.textColor = new Color(1f, 0.96f, 0.88f);
        sAide = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        sAide.normal.textColor = new Color(0.7f, 0.7f, 0.65f);
    }

    void TraiterTouche(KeyCode k)
    {
        if (k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9) Chiffre(k - KeyCode.Alpha0);
        else if (k >= KeyCode.Keypad0 && k <= KeyCode.Keypad9) Chiffre(k - KeyCode.Keypad0);
        else if (k == KeyCode.Backspace) Efface();
        else if (k == KeyCode.Return || k == KeyCode.KeypadEnter) Appeler();
        else if (k == KeyCode.Escape) Fermer();
        else if (k == KeyCode.E && Time.unscaledTime - ouvertDepuis > 0.4f) Fermer();
    }

    void OnGUI()
    {
        if (!ouvert) return;
        var e = Event.current;
        if (e.type == EventType.KeyDown && e.keyCode != KeyCode.None)
        {
            TraiterTouche(e.keyCode);
            e.Use();
            if (!ouvert) return;
        }

        PreparerStyles();
        float w = Screen.width, h = Screen.height;

        // Fond sombre
        GUI.color = new Color(0f, 0f, 0f, 0.78f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;

        // Cadran : disque noir, trous (les chiffres) et centre en laiton
        float R = h * 0.30f;
        Vector2 c = new Vector2(w * 0.34f, h * 0.46f);
        GUI.color = new Color(0.07f, 0.06f, 0.06f, 1f);
        GUI.DrawTexture(new Rect(c.x - R, c.y - R, 2f * R, 2f * R), dBlanc);
        GUI.color = Color.white;
        float rr = R * 0.74f, rh = R * 0.14f;
        sTrou.fontSize = Mathf.RoundToInt(rh * 1.0f);
        for (int n = 1; n <= 10; n++)
        {
            int chiffre = n % 10;
            float ang = (60f - (n - 1) * 30f) * Mathf.Deg2Rad;
            Vector2 p = new Vector2(c.x + Mathf.Sin(ang) * rr, c.y - Mathf.Cos(ang) * rr);
            if (GUI.Button(new Rect(p.x - rh, p.y - rh, 2f * rh, 2f * rh), chiffre.ToString(), sTrou)) Chiffre(chiffre);
        }
        GUI.color = new Color(0.78f, 0.66f, 0.35f, 1f);
        GUI.DrawTexture(new Rect(c.x - R * 0.2f, c.y - R * 0.2f, R * 0.4f, R * 0.4f), dBlanc);
        GUI.color = Color.white;

        // Petit papier avec les numéros utiles
        float cx = w * 0.62f, cy = h * 0.14f, cw = w * 0.32f, ch = h * 0.34f;
        GUI.color = new Color(0.93f, 0.88f, 0.62f, 1f);
        GUI.DrawTexture(new Rect(cx, cy, cw, ch), Texture2D.whiteTexture);
        GUI.color = Color.white;
        sNote.fontSize = Mathf.RoundToInt(h * 0.03f);
        GUI.Label(new Rect(cx + cw * 0.06f, cy + ch * 0.05f, cw * 0.88f, ch * 0.9f),
            Langue.T("Numéros utiles") + "\n\n01 — " + Langue.T("Pompiers") + "\n02 — " + Langue.T("Milice (police)") + "\n03 — " + Langue.T("Secours (ambulance)")
            + "\n\n" + Langue.T("Maman :") + " " + Formater(numeroMaman), sNote);

        // Numéro composé et état de la ligne
        string affiche = numero.Length > 0 ? Formater(numero) : (etat == Etat.Compose ? Langue.T("Tonalité… composez un numéro") : "");
        sTitre.fontSize = Mathf.RoundToInt(h * (numero.Length > 0 ? 0.06f : 0.035f));
        GUI.Label(new Rect(cx, h * 0.52f, cw, h * 0.09f), affiche, sTitre);
        sStatut.fontSize = Mathf.RoundToInt(h * 0.03f);
        GUI.Label(new Rect(cx, h * 0.61f, cw, h * 0.05f), Langue.T(statut), sStatut);

        // Boutons
        float bw = w * 0.1f, bh = h * 0.06f;
        sBouton.fontSize = Mathf.RoundToInt(h * 0.026f);
        if (GUI.Button(new Rect(cx, h * 0.69f, bw, bh), Langue.T("Effacer"), sBouton)) Efface();
        if (GUI.Button(new Rect(cx + bw + 10f, h * 0.69f, bw, bh), Langue.T("Appeler"), sBouton)) Appeler();
        if (GUI.Button(new Rect(cx + 2f * (bw + 10f), h * 0.69f, bw, bh), Langue.T("Raccrocher"), sBouton)) Fermer();

        // Ce que disent les voix (sous-titres)
        if (!string.IsNullOrEmpty(texte))
        {
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(w * 0.1f, h * 0.80f, w * 0.8f, h * 0.13f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            sSous.fontSize = Mathf.RoundToInt(h * 0.032f);
            GUI.Label(new Rect(w * 0.12f, h * 0.80f, w * 0.76f, h * 0.13f), locuteur != "" ? locuteur + " : " + texte : texte, sSous);
        }

        sAide.fontSize = Mathf.RoundToInt(h * 0.022f);
        GUI.Label(new Rect(0f, h * 0.94f, w, h * 0.04f),
            Langue.T("Clique sur le cadran ou tape les chiffres  ·  Retour arrière : effacer  ·  Entrée : appeler  ·  Échap : raccrocher"), sAide);
    }
}
