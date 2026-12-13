using System.Collections;
using UnityEngine;

/// <summary>
/// Début du jeu dans la scène de la maison (à placer sur le joueur ; ajouté par le générateur) :
/// écran titre « Noël 1975 », puis la voiture de papa arrive par la longue route droite, filmée d'en haut par une caméra qui la suit
/// (on ne voit plus l'intérieur de la voiture), s'arrête devant la clôture ; fondu au noir, Vadim est descendu à la première personne,
/// puis la voiture fait demi-tour sur l'aire de retournement et repart vers le tunnel.
/// Objectif : entrer dans la maison, puis déposer la valise sur son lit (chambre 2, première porte à gauche en haut de l'escalier).
/// Une fois Vadim dans la maison, la porte d'entrée se referme derrière lui et reste fermée à clé.
/// </summary>
public class ArriveeMaison : MonoBehaviour
{
    public bool demarrerAuPortail = true;     // décocher pour commencer directement dans le hall (tests)
    public Vector3 sortieVoiture = new Vector3(31.4f, 0.05f, 5.9f);   // où Vadim se retrouve en descendant de la voiture
    public float orientation = -90f;          // regarde vers la maison
    public bool verrouillerPorteEntree = true; // la porte d'entrée se verrouille quand Vadim est entré (décocher pour la laisser libre)

    // Trajet de la voiture (la route est le long de l'axe x, la maison est à l'ouest)
    static readonly Vector3 DEPART = new Vector3(112f, 0f, 4.0f);   // la voiture arrive de loin : la route droite va jusqu'au tunnel (x = 190)
    static readonly Vector3 ARRET = new Vector3(31.5f, 0f, 4.0f);

    static ArriveeMaison instance;

    /// <summary>Si on le met à vrai, on repart dans le hall sans rejouer l'arrivée (test). Après « R : recommencer », il reste à faux : on rejoue l'arrivée depuis le début (Espace pour la passer).</summary>
    public static bool Redemarrage;

    float fondu = 1f;
    string sousTitre = "", carte = "NOËL 1975", carte2 = "Chez l'oncle Piotrov";
    string objectif = "";
    GUIStyle styleSous, styleObj, styleCarte, styleCarte2, styleAide;
    static Texture2D blanc;

    SimpleFPS fps;
    CharacterController cc;
    Transform tete;
    Transform voiture;
    bool dansVoiture;
    bool voitureArretee;
    bool liberee;
    bool estEntre;
    bool porteVerrouillee;
    Porte porteEntree;

    /// <summary>Change l'objectif affiché en haut à gauche (« » pour l'effacer).</summary>
    public static void Objectif(string texte)
    {
        if (instance != null) instance.objectif = texte;
    }

    // Sécurité : quoi qu'il arrive, l'écran noir est retiré et le joueur reprend la main après 75 secondes
    void Awake()
    {
        instance = this;
        Invoke("Securite", 75f);
    }

    void Securite()
    {
        fondu = 0f;
        carte = ""; carte2 = "";
        if (!liberee) Liberer(false);
    }

    // Rend la main au joueur : fin de la vue aérienne, Vadim est debout devant la voiture, face à la maison
    void Liberer(bool ouvrirPortiere)
    {
        liberee = true;
        dansVoiture = false;
        FinCameraAerienne();
        if (transform.parent != null) transform.SetParent(null);
        transform.position = sortieVoiture;
        transform.rotation = Quaternion.Euler(0f, orientation, 0f);
        if (tete != null) tete.localRotation = Quaternion.identity;
        if (cc != null) cc.enabled = true;
        if (fps != null) fps.enabled = true;
        if (ouvrirPortiere && voiture != null)
            SonsProcedural.Jouer3D(Son.Portiere, voiture.position, 1f);
    }

    IEnumerator Start()
    {
        Time.timeScale = 1f;
        fps = GetComponent<SimpleFPS>();
        cc = GetComponent<CharacterController>();
        tete = transform.Find("Tete");
        var goPorte = GameObject.Find("Porte_entree");
        if (goPorte != null)
        {
            porteEntree = goPorte.GetComponent<Porte>();
            if (porteEntree != null) porteEntree.messageVerrouille = "La porte d'entrée est fermée à clé.";
        }
        var goVoiture = GameObject.Find("Voiture_arrivee");
        if (goVoiture != null) voiture = goVoiture.transform;

        if (Redemarrage || !demarrerAuPortail || fps == null || cc == null)
        {
            // Test dans le hall : pas d'intro, la voiture reste garée devant la clôture, et on a la valise de Vadim
            fondu = 0f; carte = ""; carte2 = "";
            liberee = true;
            if (voiture != null) voiture.position = ARRET;
            if (!Inventaire.Contient("Valise") && !DepotValise.ValiseDeposee)
                Inventaire.Ajouter("Valise", new Color(0.45f, 0.26f, 0.14f));
            yield break;
        }

        fps.enabled = false;
        cc.enabled = false;

        if (voiture == null)
        {
            // Pas de voiture dans la scène (ALLEE_ET_VOITURE = false) : Vadim apparaît directement devant la clôture
            transform.position = sortieVoiture;
            transform.rotation = Quaternion.Euler(0f, orientation, 0f);
            cc.enabled = true;
            yield return new WaitForSeconds(3f);
            carte = ""; carte2 = "";
            yield return Fondu(2.5f);
            fps.enabled = true;
            liberee = true;
            objectif = "Entre dans la maison de l'oncle Piotrov";
            yield break;
        }

        // Vue aérienne : la caméra suit la voiture d'en haut pendant qu'elle arrive par la route.
        // Vadim attend déjà là où la voiture va s'arrêter ; sa caméra est remplacée par la caméra aérienne jusqu'au fondu au noir.
        voiture.position = DEPART;
        voiture.rotation = Quaternion.Euler(0f, 180f, 0f);
        transform.position = sortieVoiture;
        transform.rotation = Quaternion.Euler(0f, orientation, 0f);
        dansVoiture = false;
        ActiverCameraAerienne();

        yield return new WaitForSeconds(2f);              // carte « NOËL 1975 »
        carte = ""; carte2 = "";
        StartCoroutine(RouteArrivee(voiture));
        yield return Fondu(2f);

        yield return new WaitForSeconds(Parler("Papa", "Voilà, c'est ici. La route s'arrête devant la clôture.", 3.8f));
        yield return new WaitForSeconds(Parler("Maman", "Sois sage avec l'oncle Piotrov, mon chéri. On te rejoint dès que possible.", 4.2f));
        while (!voitureArretee) yield return null;
        yield return new WaitForSeconds(Parler("Vadim", "Merci papa. À bientôt, maman !", 2.6f));

        // Fondu au noir, puis Vadim est descendu : retour à sa vue à la première personne devant la voiture
        sousTitre = "";
        yield return FonduNoir(1.2f);
        Liberer(true);
        yield return Fondu(1.8f);
        objectif = "Entre dans la maison de l'oncle Piotrov";
        yield return new WaitForSeconds(1f);

        // La voiture fait demi-tour sur l'aire de retournement et repart
        yield return DemiTour(voiture);
    }

    // Sous-titre en français + voix en russe ; renvoie le temps à attendre
    float Parler(string qui, string francais, float duree)
    {
        sousTitre = Langue.Nom(qui) + " : " + Langue.Sous(francais);   // voix en russe, sous-titre dans la langue choisie
        float v = Voix.Dire(qui, francais);
        return Mathf.Max(duree * 0.6f, v + 0.2f);     // enchaînement plus rapide entre les répliques
    }

    // ---------------------------------------------------------------- Caméra aérienne (arrivée)
    Camera camAerienne, camJoueur;
    string tagCameraJoueur = "MainCamera";

    void ActiverCameraAerienne()
    {
        camJoueur = tete != null ? tete.GetComponent<Camera>() : null;
        var go = new GameObject("Camera_Arrivee");
        camAerienne = go.AddComponent<Camera>();
        if (camJoueur != null)
        {
            camAerienne.CopyFrom(camJoueur);
            tagCameraJoueur = camJoueur.gameObject.tag;
            camJoueur.gameObject.tag = "Untagged";     // Camera.main devient la caméra aérienne (les sons de voiture s'en servent)
            camJoueur.enabled = false;
        }
        else
        {
            camAerienne.clearFlags = CameraClearFlags.SolidColor;
            camAerienne.backgroundColor = new Color(0.03f, 0.04f, 0.06f);
        }
        go.tag = "MainCamera";
        camAerienne.fieldOfView = 55f;
        camAerienne.nearClipPlane = 0.3f;
        camAerienne.farClipPlane = 600f;
        Vector3 pos, regard;
        PoseAerienne(out pos, out regard);
        camAerienne.transform.position = pos;
        camAerienne.transform.rotation = Quaternion.LookRotation(regard - pos);
        StartCoroutine(SuivreVoiture());
    }

    // Place la caméra selon l'avancement de la voiture : au début loin et bas, à l'arrivée plus près et de plus haut
    void PoseAerienne(out Vector3 pos, out Vector3 regard)
    {
        float k = Mathf.Clamp01(Mathf.InverseLerp(DEPART.x, ARRET.x, voiture.position.x));
        float e = Mathf.SmoothStep(0f, 1f, k);
        float dist = Mathf.Lerp(32f, 15f, e);
        float elev = Mathf.Lerp(36f, 58f, e) * Mathf.Deg2Rad;
        float azim = Mathf.Lerp(15f, 62f, e) * Mathf.Deg2Rad;
        Vector3 cible = voiture.position + new Vector3(0f, 0.8f, 0f);
        Vector3 dir = new Vector3(Mathf.Cos(azim) * Mathf.Cos(elev), Mathf.Sin(elev), -Mathf.Sin(azim) * Mathf.Cos(elev));
        pos = cible + dir * dist;
        regard = cible + new Vector3(-5f * (1f - e), 0f, 0f);       // regarde un peu devant la voiture tant qu'elle roule
    }

    IEnumerator SuivreVoiture()
    {
        Vector3 vitesse = Vector3.zero;
        while (camAerienne != null && voiture != null)
        {
            Vector3 pos, regard;
            PoseAerienne(out pos, out regard);
            Transform ct = camAerienne.transform;
            ct.position = Vector3.SmoothDamp(ct.position, pos, ref vitesse, 0.3f);
            Quaternion cible = Quaternion.LookRotation(regard - ct.position);
            ct.rotation = Quaternion.Slerp(ct.rotation, cible, 1f - Mathf.Exp(-5f * Time.deltaTime));
            yield return null;
        }
    }

    void FinCameraAerienne()
    {
        if (camAerienne != null)
        {
            Destroy(camAerienne.gameObject);
            camAerienne = null;
        }
        if (camJoueur != null)
        {
            camJoueur.enabled = true;
            camJoueur.gameObject.tag = string.IsNullOrEmpty(tagCameraJoueur) ? "MainCamera" : tagCameraJoueur;
        }
    }

    IEnumerator FonduNoir(float duree)
    {
        float f0 = fondu;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duree)
        {
            fondu = Mathf.Lerp(f0, 1f, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        fondu = 1f;
    }

    IEnumerator Fondu(float duree)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / duree)
        {
            fondu = 1f - Mathf.SmoothStep(0f, 1f, t);
            yield return null;
        }
        fondu = 0f;
    }

    // La voiture arrive par la route et ralentit jusqu'à s'arrêter devant la clôture
    IEnumerator RouteArrivee(Transform v)
    {
        const float duree = 16f;
        for (float t = 0f; t < duree; t += Time.deltaTime)
        {
            float s = t / duree;
            float k = 1f - (1f - s) * (1f - s);
            float x = Mathf.Lerp(DEPART.x, ARRET.x, k);
            float rebond = 0.012f * Mathf.Sin(t * 11f) * (1f - k);
            v.position = new Vector3(x, rebond, DEPART.z);
            yield return null;
        }
        v.position = ARRET;
        voitureArretee = true;
    }

    // Demi-tour en trois temps : marche arrière en braquant, arc de cercle vers l'est, puis la voiture repart sur la route
    IEnumerator DemiTour(Transform v)
    {
        var moteur = v.GetComponent<SonVoiture>();
        const float R = 4f;
        Vector3 p0 = ARRET;
        Vector3 p1 = new Vector3(34.6f, 0f, 5.6f);
        Vector3 centre = new Vector3(p1.x + R, 0f, p1.z);

        // 1) marche arrière, l'avant tourne vers le sud (cap 180 -> 90)
        if (moteur != null) moteur.regime = 1.3f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 3.2f)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            v.position = Vector3.Lerp(p0, p1, k);
            v.rotation = Quaternion.Euler(0f, Mathf.Lerp(180f, 90f, k), 0f);
            yield return null;
        }
        v.position = p1;
        yield return new WaitForSeconds(0.35f);

        // 2) en avant, arc de cercle de 90° : le cap passe du sud (90) à l'est (0)
        if (moteur != null) moteur.regime = 1.1f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 3.4f)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            float phi = k * 90f * Mathf.Deg2Rad;
            v.position = centre + new Vector3(-Mathf.Cos(phi), 0f, -Mathf.Sin(phi)) * R;
            v.rotation = Quaternion.Euler(0f, 90f - k * 90f, 0f);
            yield return null;
        }
        Vector3 p2 = centre + new Vector3(0f, 0f, -R);

        // 3) la voiture accélère vers l'est et s'éloigne dans la forêt
        if (moteur != null) { moteur.regime = 1f; moteur.Partir(8f); }
        const float duree = 8f;
        for (float t = 0f; t < duree; t += Time.deltaTime)
        {
            float x = p2.x + 0.5f * 1.6f * t * t;
            float z = Mathf.Lerp(p2.z, 4.0f, Mathf.SmoothStep(0f, 1f, t / 3f));   // elle se recentre sur la route (la barrière est à x = 45)
            v.position = new Vector3(x, 0f, z);
            yield return null;
        }
        v.gameObject.SetActive(false);
    }

    static bool ToucheEspace()
    {
#if ENABLE_INPUT_SYSTEM
        var k = UnityEngine.InputSystem.Keyboard.current;
        return k != null && k.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }

    // Espace : passe toute l'animation d'arrivée (écran titre, vue aérienne, dialogues). La voiture est déjà arrêtée devant la clôture et repart un peu plus tard.
    void PasserIntro()
    {
        if (liberee) return;
        StopAllCoroutines();
        Voix.Arreter();
        sousTitre = ""; carte = ""; carte2 = "";
        fondu = 0f;
        if (voiture != null)
        {
            voiture.gameObject.SetActive(true);
            voiture.position = ARRET;
            voiture.rotation = Quaternion.Euler(0f, 180f, 0f);
            voitureArretee = true;
        }
        Liberer(false);
        objectif = "Entre dans la maison de l'oncle Piotrov";
        if (voiture != null) StartCoroutine(DemiTourApresSaut());
    }

    IEnumerator DemiTourApresSaut()
    {
        yield return new WaitForSeconds(1.2f);
        yield return DemiTour(voiture);
    }

    void Update()
    {
        if (!liberee && ToucheEspace()) PasserIntro();

        // Dans la voiture : léger balancement de la tête
        if (dansVoiture && tete != null)
        {
            float t = Time.time;
            tete.localRotation = Quaternion.Euler(1.2f * Mathf.Sin(t * 1.3f), 5f * Mathf.Sin(t * 0.5f), 0f);
        }
        if (!liberee) return;

        bool dedans = Interieur.Contient(transform.position + Vector3.up * 0.9f);
        if (!DepotValise.ValiseDeposee)
        {
            // tant que la valise n'est pas sur le lit, l'objectif reste affiché (et Vadim ne peut pas l'avoir perdue)
            if (dedans && !Inventaire.Contient("Valise")) Inventaire.Ajouter("Valise", new Color(0.45f, 0.26f, 0.14f));
            objectif = dedans || estEntre
                ? "Dépose ta valise sur ton lit : en haut de l'escalier, 1re porte à gauche"
                : "Entre dans la maison de l'oncle Piotrov";
        }
        if (dedans && !estEntre)
        {
            estEntre = true;
            if (Inventaire.Contient("Valise"))
                objectif = "Dépose ta valise sur ton lit : en haut de l'escalier, 1re porte à gauche";
            else if (!DepotValise.ValiseDeposee)
                objectif = "Explore la maison de l'oncle Piotrov";
        }

        // Quand Vadim est entré et s'éloigne de la porte, elle se referme derrière lui et se verrouille à clé
        if (estEntre && dedans && verrouillerPorteEntree && !porteVerrouillee && porteEntree != null)
        {
            if (Vector3.Distance(transform.position, porteEntree.transform.position) > 3.5f)
            {
                porteEntree.FermerEtVerrouiller();
                porteVerrouillee = true;
                Inventaire.Message("La porte d'entrée s'est refermée. Elle est fermée à clé.");
            }
        }
    }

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
            styleObj = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            styleCarte = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            styleCarte2 = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        }
        styleSous.fontSize = Mathf.RoundToInt(h * 0.032f);
        styleObj.fontSize = Mathf.RoundToInt(h * 0.026f);
        styleCarte.fontSize = Mathf.RoundToInt(h * 0.08f);
        styleCarte2.fontSize = Mathf.RoundToInt(h * 0.035f);

        if (!string.IsNullOrEmpty(objectif))
        {
            styleObj.normal.textColor = new Color(1f, 0.85f, 0.45f, 1f);
            GUI.Label(new Rect(h * 0.03f, h * 0.03f, Screen.width * 0.6f, h * 0.12f), Langue.Sous("Objectif :") + " " + Langue.Sous(objectif), styleObj);
        }
        if (!string.IsNullOrEmpty(sousTitre))
        {
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(Screen.width * 0.1f, h * 0.80f, Screen.width * 0.8f, h * 0.13f), blanc);
            GUI.color = Color.white;
            styleSous.normal.textColor = new Color(1f, 0.96f, 0.88f, 1f);
            GUI.Label(new Rect(Screen.width * 0.12f, h * 0.80f, Screen.width * 0.76f, h * 0.13f), sousTitre, styleSous);
        }
        if (fondu > 0.001f)
        {
            GUI.color = new Color(0f, 0f, 0f, fondu);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, h), blanc);
            GUI.color = Color.white;
        }
        if (!string.IsNullOrEmpty(carte) && fondu > 0.95f)
        {
            styleCarte.normal.textColor = new Color(0.95f, 0.9f, 0.8f, 1f);
            styleCarte2.normal.textColor = new Color(0.8f, 0.75f, 0.65f, 1f);
            GUI.Label(new Rect(0f, h * 0.35f, Screen.width, h * 0.15f), Langue.Sous(carte), styleCarte);
            GUI.Label(new Rect(0f, h * 0.50f, Screen.width, h * 0.08f), Langue.Sous(carte2), styleCarte2);
        }
        if (!liberee)
        {
            if (styleAide == null) styleAide = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerRight };
            styleAide.fontSize = Mathf.RoundToInt(h * 0.024f);
            styleAide.normal.textColor = new Color(1f, 1f, 1f, 0.55f);
            GUI.Label(new Rect(Screen.width * 0.55f, h * 0.93f, Screen.width * 0.43f, h * 0.05f), Langue.Sous("Espace : passer"), styleAide);
        }
    }
}
