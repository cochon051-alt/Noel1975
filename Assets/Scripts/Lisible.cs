using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Journal, note ou lettre à lire : E pour lire, E / Échap / clic pour refermer.
/// L'identifiant renvoie à un texte de Journaux.cs. Pose ce script sur un objet avec un collider.
/// </summary>
public class Lisible : MonoBehaviour, IInteractable
{
    public static int nbLus;                 // nombre de textes différents déjà lus (à utiliser dans l'histoire)
    static readonly System.Collections.Generic.HashSet<string> dejaLus = new System.Collections.Generic.HashSet<string>();

    public string id = "journal_salon";

    bool ouvert;
    bool demandeFermer;
    float ouvertA;
    SimpleFPS fps;
    Journaux.Texte texte;
    GUIStyle sEntete, sTitre, sCorps, sAide;
    int hTaille = -1, tailleCorps;           // taille de police du corps, ajustée pour que tout le texte tienne sur la page
    static Texture2D blanc;

    public void Interagir()
    {
        if (ouvert) return;
        texte = Journaux.Localiser(Journaux.Trouver(id));   // dans la langue choisie
        if (texte == null) { Inventaire.Message("Je n'arrive pas à lire ça."); return; }
        var j = GameObject.Find("Joueur");
        if (j != null) fps = j.GetComponent<SimpleFPS>();
        if (fps != null) fps.bloque = true;
        ouvert = true;
        hTaille = -1;
        demandeFermer = false;
        ouvertA = Time.unscaledTime;
        SonsProcedural.Jouer2D(Son.Ramasse, 0.6f);
        if (dejaLus.Add(id)) nbLus++;
    }

    void Fermer()
    {
        ouvert = false;
        if (fps != null) fps.bloque = false;
    }

    void Update()
    {
        if (!ouvert || Time.unscaledTime - ouvertA < 0.4f) return;
        bool fermer;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        var m = Mouse.current;
        fermer = (k != null && (k.eKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame))
              || (m != null && m.leftButton.wasPressedThisFrame);
#else
        fermer = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
#endif
        // On ne ferme qu'en fin d'image (LateUpdate) : sinon le même appui sur E était vu aussi par SimpleFPS,
        // qui rouvrait aussitôt le texte, et seul le clic de souris arrivait à fermer.
        if (fermer) demandeFermer = true;
    }

    void LateUpdate()
    {
        if (demandeFermer)
        {
            demandeFermer = false;
            if (ouvert) Fermer();
        }
    }

    void OnDisable()
    {
        if (ouvert) Fermer();
    }

    void OnGUI()
    {
        if (!ouvert || texte == null) return;
        if (blanc == null)
        {
            blanc = new Texture2D(1, 1);
            blanc.SetPixel(0, 0, Color.white);
            blanc.Apply();
        }
        int h = Screen.height, w = Screen.width;
        if (sEntete == null)
        {
            sEntete = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            sTitre = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold };
            sCorps = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            sAide = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        }
        sEntete.fontSize = Mathf.RoundToInt(h * 0.022f);
        sTitre.fontSize = Mathf.RoundToInt(h * 0.04f);
        sCorps.fontSize = Mathf.RoundToInt(h * 0.027f);
        sAide.fontSize = Mathf.RoundToInt(h * 0.022f);

        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), blanc);

        float pw = Mathf.Min(w * 0.7f, h * 1.1f), ph = h * 0.82f;
        float px = (w - pw) / 2f, py = (h - ph) / 2f;
        GUI.color = new Color(0.86f, 0.8f, 0.66f, 1f);        // papier jauni
        GUI.DrawTexture(new Rect(px, py, pw, ph), blanc);
        GUI.color = Color.white;

        Color encre = new Color(0.12f, 0.1f, 0.08f, 1f);
        sEntete.normal.textColor = new Color(0.3f, 0.25f, 0.2f, 1f);
        sTitre.normal.textColor = encre;
        sCorps.normal.textColor = encre;
        sAide.normal.textColor = new Color(0.9f, 0.9f, 0.85f, 1f);
        GUI.Label(new Rect(px + pw * 0.05f, py + ph * 0.03f, pw * 0.9f, ph * 0.07f), texte.entete, sEntete);
        GUI.Label(new Rect(px + pw * 0.05f, py + ph * 0.11f, pw * 0.9f, ph * 0.14f), texte.titre, sTitre);
        // Si le texte est trop long pour la page (carnet de maman avec ses 4 règles, par exemple), on réduit la police jusqu'à ce que tout tienne
        if (hTaille != h)
        {
            int taille = sCorps.fontSize;
            var contenu = new GUIContent(texte.corps);
            while (taille > 12 && sCorps.CalcHeight(contenu, pw * 0.86f) > ph * 0.66f) { taille--; sCorps.fontSize = taille; }
            tailleCorps = taille;
            hTaille = h;
        }
        sCorps.fontSize = tailleCorps;
        GUI.Label(new Rect(px + pw * 0.07f, py + ph * 0.28f, pw * 0.86f, ph * 0.66f), texte.corps, sCorps);
        GUI.Label(new Rect(0f, py + ph + h * 0.005f, w, h * 0.05f), Langue.T("E : refermer"), sAide);
    }
}
