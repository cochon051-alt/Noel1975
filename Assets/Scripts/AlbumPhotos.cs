using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// L'album photo de Piotrov (dans un tiroir de la commode de la salle des outils) : E pour l'ouvrir, comme un livre.
/// Une double page par photo : à gauche un petit texte écrit par Piotrov (Journaux.cs, « album_1 » à « album_5 »), à droite la photo
/// (fabriquée par PhotosAncienne.cs). Sur la dernière page, la clé de l'atelier de taxidermie est scotchée à côté de la photo.
/// Touches : D / flèche droite / clic gauche = page suivante ; A, Q / flèche gauche / clic droit = page précédente ;
/// F ou Entrée = prendre la clé ; E ou Échap = refermer. Prendre la clé ne change rien pour Piotrov : il ne remarque jamais qu'elle a disparu.
/// </summary>
public class AlbumPhotos : MonoBehaviour, IInteractable, IEtiquette
{
    public const int NbPages = 5;
    public bool texteAGauche = true;                       // faux : la photo à gauche et le texte à droite
    public string nomCle = "Clé de l'atelier";

    bool ouvert, demandeFermer, cleReprise;
    float ouvertA, infoFin;
    int page, cachePage = -1, cacheH = -1, tailleCorps;
    string info = "";
    SimpleFPS fps;
    readonly Journaux.Texte[] textes = new Journaux.Texte[NbPages];
    static readonly Texture2D[] photos = new Texture2D[NbPages];
    static readonly float[] inclinaisons = { -1.6f, 1.4f, -1.2f, 1.8f, -1.0f };
    static Texture2D blanc;
    GUIStyle sDate, sTitre, sCorps, sAide, sPetit;

    public string Etiquette { get { return "E - feuilleter l'album"; } }

    public void Interagir()
    {
        if (ouvert) return;
        for (int i = 0; i < NbPages; i++) textes[i] = Journaux.Localiser(Journaux.Trouver("album_" + (i + 1)));
        var j = GameObject.Find("Joueur");
        fps = j != null ? j.GetComponent<SimpleFPS>() : null;
        if (fps != null) fps.bloque = true;
        ouvert = true;
        page = 0;
        cachePage = -1;
        info = "";
        demandeFermer = false;
        ouvertA = Time.unscaledTime;
        SonsProcedural.Jouer2D(Son.Ramasse, 0.6f);
    }

    void Fermer()
    {
        ouvert = false;
        if (fps != null) fps.bloque = false;
    }

    void TournerPage(int sens)
    {
        int n = Mathf.Clamp(page + sens, 0, NbPages - 1);
        if (n == page) return;
        page = n;
        cachePage = -1;
        if (page == NbPages - 1) Succes.Debloquer("album");
        SonsProcedural.Jouer2D(Son.Ramasse, 0.35f);
    }

    void PrendreCle()
    {
        if (cleReprise) return;
        if (Inventaire.Ajouter(nomCle, new Color(0.62f, 0.48f, 0.2f)))
        {
            cleReprise = true;
            SonsProcedural.Jouer2D(Son.Ramasse, 0.8f);
            info = Langue.T("Ramassé :") + " " + Langue.T(nomCle);
            infoFin = Time.unscaledTime + 3f;
        }
        else
        {
            info = Langue.T("Inventaire plein");
            infoFin = Time.unscaledTime + 2.5f;
        }
    }

    void Update()
    {
        if (!ouvert || Time.unscaledTime - ouvertA < 0.4f) return;
        bool fermer, suivant, precedent, cle;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        var m = Mouse.current;
        fermer = k != null && (k.eKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame);
        suivant = (k != null && (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame)) || (m != null && m.leftButton.wasPressedThisFrame);
        precedent = (k != null && (k.aKey.wasPressedThisFrame || k.qKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame)) || (m != null && m.rightButton.wasPressedThisFrame);
        cle = k != null && (k.fKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
#else
        fermer = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape);
        suivant = Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetMouseButtonDown(0);
        precedent = Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetMouseButtonDown(1);
        cle = Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Return);
#endif
        if (suivant) TournerPage(1);
        if (precedent) TournerPage(-1);
        if (cle && page == NbPages - 1) PrendreCle();
        // On ne ferme qu'en fin d'image (LateUpdate) : sinon le même appui sur E était vu aussi par SimpleFPS, qui rouvrait aussitôt l'album.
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

    static void Rc(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, blanc);
        GUI.color = Color.white;
    }

    // La clé scotchée sur la page (dessinée avec des rectangles, comme l'icône de l'inventaire)
    void DessinerCle(float kx, float ky, float u, Color papier)
    {
        Color laiton = new Color(0.72f, 0.56f, 0.22f, 1f);
        if (!cleReprise)
        {
            Rc(new Rect(kx - 14f * u, ky - 5f * u, 10f * u, 10f * u), laiton);        // anneau
            Rc(new Rect(kx - 11f * u, ky - 2f * u, 4f * u, 4f * u), papier);
            Rc(new Rect(kx - 4f * u, ky - 1.2f * u, 20f * u, 2.4f * u), laiton);      // tige
            Rc(new Rect(kx + 10f * u, ky + 1.2f * u, 2f * u, 4f * u), laiton);        // dents
            Rc(new Rect(kx + 14f * u, ky + 1.2f * u, 2f * u, 3f * u), laiton);
        }
        else
        {
            Rc(new Rect(kx - 15f * u, ky - 6f * u, 32f * u, 12f * u), new Color(papier.r * 1.05f, papier.g * 1.05f, papier.b * 1.05f, 1f));   // place restée plus claire
        }
        Color scotch = new Color(0.92f, 0.87f, 0.55f, 0.5f);
        var m = GUI.matrix;
        GUIUtility.RotateAroundPivot(-8f, new Vector2(kx, ky));
        Rc(new Rect(kx - 17f * u, ky - 4f * u, 7f * u, 8f * u), scotch);
        Rc(new Rect(kx + 8f * u, ky - 4f * u, 7f * u, 8f * u), scotch);
        GUI.matrix = m;
    }

    void OnGUI()
    {
        if (!ouvert) return;
        if (blanc == null)
        {
            blanc = new Texture2D(1, 1);
            blanc.SetPixel(0, 0, Color.white);
            blanc.Apply();
        }
        if (photos[page] == null) photos[page] = PhotosAncienne.Creer(page);
        var t = textes[page];

        int h = Screen.height, w = Screen.width;
        if (sDate == null)
        {
            sDate = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true, fontStyle = FontStyle.Italic };
            sTitre = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true, fontStyle = FontStyle.Bold };
            sCorps = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            sAide = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            sPetit = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        }
        sDate.fontSize = Mathf.RoundToInt(h * 0.03f);
        sTitre.fontSize = Mathf.RoundToInt(h * 0.042f);
        sAide.fontSize = Mathf.RoundToInt(h * 0.022f);
        sPetit.fontSize = Mathf.RoundToInt(h * 0.022f);

        Rc(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.78f));

        // le livre : couverture, deux pages, reliure
        float bw = Mathf.Min(w * 0.92f, h * 1.6f), bh = h * 0.84f;
        float bx = (w - bw) / 2f, by = (h - bh) / 2f - h * 0.02f;
        Rc(new Rect(bx, by, bw, bh), new Color(0.25f, 0.11f, 0.08f, 1f));
        float mr = bw * 0.018f;
        float demi = (bw - 2f * mr) / 2f;
        var gauche = new Rect(bx + mr, by + mr, demi - 1f, bh - 2f * mr);
        var droite = new Rect(bx + mr + demi + 1f, by + mr, demi - 1f, bh - 2f * mr);
        Color papier = new Color(0.84f, 0.78f, 0.64f, 1f);
        Rc(gauche, papier);
        Rc(droite, new Color(0.82f, 0.76f, 0.62f, 1f));
        Rc(new Rect(bx + bw / 2f - bw * 0.012f, by + mr, bw * 0.024f, bh - 2f * mr), new Color(0f, 0f, 0f, 0.22f));   // pli central

        Rect pageTexte = texteAGauche ? gauche : droite;
        Rect pagePhoto = texteAGauche ? droite : gauche;

        // --- le texte de Piotrov (écrit au stylo)
        Color encre = new Color(0.1f, 0.1f, 0.2f, 1f);
        sDate.normal.textColor = new Color(0.3f, 0.25f, 0.2f, 1f);
        sTitre.normal.textColor = encre;
        sCorps.normal.textColor = encre;
        float mx = pageTexte.width * 0.1f;
        if (t != null)
        {
            GUI.Label(new Rect(pageTexte.x + mx, pageTexte.y + pageTexte.height * 0.06f, pageTexte.width - 2f * mx, pageTexte.height * 0.08f), t.entete, sDate);
            GUI.Label(new Rect(pageTexte.x + mx, pageTexte.y + pageTexte.height * 0.15f, pageTexte.width - 2f * mx, pageTexte.height * 0.12f), t.titre, sTitre);
            if (cachePage != page || cacheH != h)
            {
                int taille = Mathf.RoundToInt(h * 0.03f);
                var contenu = new GUIContent(t.corps);
                sCorps.fontSize = taille;
                while (taille > 12 && sCorps.CalcHeight(contenu, pageTexte.width - 2f * mx) > pageTexte.height * 0.58f) { taille--; sCorps.fontSize = taille; }
                tailleCorps = taille;
                cachePage = page;
                cacheH = h;
            }
            sCorps.fontSize = tailleCorps;
            GUI.Label(new Rect(pageTexte.x + mx, pageTexte.y + pageTexte.height * 0.3f, pageTexte.width - 2f * mx, pageTexte.height * 0.62f), t.corps, sCorps);
        }

        // --- la photo (collée de travers, avec ses coins et un bout de scotch)
        float pw = pagePhoto.width * 0.78f, ph = pw * 0.75f;
        if (ph > pagePhoto.height * 0.56f) { ph = pagePhoto.height * 0.56f; pw = ph / 0.75f; }
        float cx = pagePhoto.center.x, cy = pagePhoto.y + pagePhoto.height * 0.36f;
        float bord = pw * 0.045f;
        var matrice = GUI.matrix;
        GUIUtility.RotateAroundPivot(inclinaisons[page], new Vector2(cx, cy));
        var cadre = new Rect(cx - pw / 2f - bord, cy - ph / 2f - bord, pw + 2f * bord, ph + 2f * bord);
        Rc(new Rect(cadre.x + 4f, cadre.y + 5f, cadre.width, cadre.height), new Color(0.1f, 0.08f, 0.06f, 0.35f));   // ombre
        Rc(cadre, new Color(0.93f, 0.9f, 0.82f, 1f));
        GUI.DrawTexture(new Rect(cx - pw / 2f, cy - ph / 2f, pw, ph), photos[page], ScaleMode.StretchToFill, false);
        float cs = pw * 0.07f;
        Color coin = new Color(0.12f, 0.1f, 0.1f, 1f);
        Rc(new Rect(cadre.x, cadre.y, cs, cs), coin);
        Rc(new Rect(cadre.xMax - cs, cadre.y, cs, cs), coin);
        Rc(new Rect(cadre.x, cadre.yMax - cs, cs, cs), coin);
        Rc(new Rect(cadre.xMax - cs, cadre.yMax - cs, cs, cs), coin);
        GUI.matrix = matrice;

        // --- dernière page : la clé scotchée sous la photo
        if (page == NbPages - 1)
        {
            float u = pw * 0.012f;
            float ky = cy + ph / 2f + bord * 2f + pagePhoto.height * 0.08f;
            DessinerCle(cx, ky, u, papier);
            if (!cleReprise)
            {
                sPetit.normal.textColor = new Color(0.25f, 0.1f, 0.05f, 1f);
                GUI.Label(new Rect(pagePhoto.x, ky + 7f * u, pagePhoto.width, h * 0.04f), Langue.T("F : prendre la clé"), sPetit);
            }
        }
        sPetit.normal.textColor = new Color(0.3f, 0.25f, 0.2f, 1f);
        GUI.Label(new Rect(pagePhoto.x, pagePhoto.yMax - h * 0.05f, pagePhoto.width, h * 0.04f), (page + 1) + " / " + NbPages, sPetit);

        if (Time.unscaledTime < infoFin && info != "")
        {
            sAide.normal.textColor = new Color(1f, 0.95f, 0.7f, 1f);
            GUI.Label(new Rect(0f, by + bh - h * 0.005f - h * 0.07f, w, h * 0.04f), info, sAide);
        }
        sAide.normal.textColor = new Color(0.9f, 0.9f, 0.85f, 1f);
        GUI.Label(new Rect(0f, by + bh + h * 0.005f, w, h * 0.05f), Langue.T("A / D ou flèches : tourner les pages   |   E : refermer"), sAide);
    }
}
