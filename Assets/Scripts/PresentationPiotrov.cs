using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Les règles de la maison. Après avoir posé sa valise sur son lit, Vadim doit aller voir l'oncle Piotrov, qui l'attend au salon.
/// E près de lui : petite scène (barres de cinéma, Vadim se tourne vers Piotrov, la caméra se resserre doucement) où Piotrov
/// énonce les pièces interdites et finit par « surtout pas la cave ». Le grenier n'est PAS mentionné (il est caché par la trappe).
/// Ensuite Piotrov reprend sa routine normale.
///
/// Ce script est ajouté tout seul par PiotrovRoutine (objet enfant « Piotrov_Parler », avec une capsule pour viser Piotrov) :
/// rien à placer à la main. Le texte des règles est dans la liste REGLES ci-dessous (et dans Dialogues.cs pour les voix et les traductions).
/// Après un « R : recommencer », la scène n'est pas rejouée si Vadim l'a déjà vue.
/// </summary>
public class PresentationPiotrov : MonoBehaviour, IInteractable, IEtiquette
{
    /// <summary>Vrai tant que Vadim n'a pas écouté Piotrov (Piotrov attend au salon et ne commence pas sa routine).</summary>
    public static bool Attendue;
    /// <summary>Vrai pendant la scène.</summary>
    public static bool EnCours;
    /// <summary>Vrai une fois la scène vue (remis à faux au début d'une nouvelle partie, par IntroMoscou).</summary>
    public static bool DejaVue;

    public bool autoriserPasser = true;      // Espace : passe la scène (pratique pour tester ; décocher dans le jeu final si on veut)

    // { qui, texte français (identique à Dialogues.cs), durée minimale en secondes, pause après }
    static readonly object[][] REGLES =
    {
        new object[] { "Piotrov", "Ah, Vadim. Tu as posé ta valise ? Bien. Approche, et écoute-moi attentivement.", 3.5f, 0.5f },
        new object[] { "Piotrov", "La salle des outils, la salle de chasse, l'atelier : interdit. Ce ne sont pas des endroits pour un enfant.", 4.5f, 0.7f },
        new object[] { "Piotrov", "Et tu ne sors pas de la maison. La porte reste fermée à clé : dehors, il gèle et la forêt n'est pas sûre.", 4.5f, 0.8f },
        new object[] { "Piotrov", "Si je te surprends dans l'une de ces pièces… ça se passera mal.", 3.5f, 1.4f },
        new object[] { "Piotrov", "Et surtout…", 1.6f, 1.8f },
        new object[] { "Piotrov", "Surtout pas la cave.", 2.5f, 2.8f },
        new object[] { "Vadim", "…D'accord, oncle Piotrov.", 2.2f, 0.5f }
    };

    Transform piotrov;
    GameObject joueur;
    SimpleFPS fps;
    Transform tete;
    Camera cam;

    float barres;          // 0 à 1 : barres de cinéma
    float fovCible;
    bool passer;
    string sous = "";
    GUIStyle styleSous, stylePetit;
    static Texture2D blanc;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser()
    {
        Attendue = false; EnCours = false; DejaVue = false;
    }

    /// <summary>Après un « R : recommencer », on ne rejoue pas la scène si elle a déjà été vue.</summary>
    static bool Requise()
    {
        return !(ArriveeMaison.Redemarrage && DejaVue);
    }

    /// <summary>Appelé par PiotrovRoutine au démarrage : prépare la scène (renvoie vrai si Piotrov doit attendre au salon).</summary>
    public static bool Preparer(PiotrovRoutine r)
    {
        EnCours = false;
        Attendue = Requise();
        if (!Attendue) return false;
        var go = new GameObject("Piotrov_Parler");
        go.transform.SetParent(r.transform, false);
        go.transform.localPosition = new Vector3(0f, 0.92f, 0f);
        var c = go.AddComponent<CapsuleCollider>();     // sert à viser Piotrov avec le curseur (et à ne pas le traverser)
        c.radius = 0.35f;
        c.height = 1.85f;
        go.AddComponent<PresentationPiotrov>();
        return true;
    }

    public string Etiquette { get { return "E - parler"; } }

    void Start()
    {
        piotrov = transform.parent;
        joueur = GameObject.Find("Joueur");
        if (joueur != null)
        {
            fps = joueur.GetComponent<SimpleFPS>();
            tete = joueur.transform.Find("Tete");
            if (tete != null) cam = tete.GetComponent<Camera>();
        }
    }

    public void Interagir()
    {
        if (EnCours || !Attendue) return;
        if (!DepotValise.ValiseDeposee)
        {
            Inventaire.Message("Je devrais d'abord poser ma valise sur mon lit.");
            return;
        }
        StartCoroutine(Scene());
    }

    void Update()
    {
        // avant d'avoir posé la valise, Piotrov ne se laisse pas viser (couche « Ignore Raycast » : pas de « E - parler »)
        int voulu = (EnCours || DepotValise.ValiseDeposee) ? 0 : 2;
        if (gameObject.layer != voulu) gameObject.layer = voulu;

        // barres de cinéma
        barres = Mathf.MoveTowards(barres, EnCours ? 1f : 0f, Time.deltaTime * 1.6f);

        // zoom doux
        if (EnCours && cam != null)
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovCible, 1f - Mathf.Exp(-1.6f * Time.deltaTime));

        if (EnCours && autoriserPasser && Espace()) passer = true;

        // en attendant Vadim, Piotrov le regarde quand il est près de lui
        if (Attendue && !EnCours && piotrov != null && joueur != null)
        {
            Vector3 d = joueur.transform.position - piotrov.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f && d.sqrMagnitude < 7f * 7f)
                piotrov.rotation = Quaternion.RotateTowards(piotrov.rotation, Quaternion.LookRotation(d), 90f * Time.deltaTime);
        }
    }

    // ------------------------------------------------------------------ La scène
    IEnumerator Scene()
    {
        EnCours = true;
        passer = false;
        if (fps != null) fps.bloque = true;           // Vadim ne bouge plus
        Quaternion tete0 = tete != null ? tete.localRotation : Quaternion.identity;
        float fov0 = cam != null ? cam.fieldOfView : 60f;
        fovCible = fov0 - 8f;

        // Vadim et Piotrov se font face
        Voix.vitesse = 1.1f;
        yield return Tourner(0.6f);

        for (int i = 0; i < REGLES.Length && !passer; i++)
        {
            string qui = (string)REGLES[i][0];
            string texte = (string)REGLES[i][1];
            if (i == REGLES.Length - 2) fovCible = fov0 - 15f;      // « Surtout pas la cave » : la caméra se resserre
            if (i == REGLES.Length - 1) fovCible = fov0 - 4f;       // Vadim répond : on se détend un peu
            yield return Dire(qui, texte, (float)REGLES[i][2], (float)REGLES[i][3]);
        }
        sous = "";
        Voix.Arreter();
        Voix.vitesse = 1f;

        // retour à la normale : le regard de Vadim reprend sa hauteur, le zoom se relâche
        fovCible = fov0;
        yield return RedresserTete(tete0, 0.8f);
        if (cam != null) cam.fieldOfView = fov0;

        if (fps != null) fps.bloque = false;
        DejaVue = true;
        Attendue = false;                              // Piotrov reprend sa routine
        EnCours = false;
        ArriveeMaison.Objectif("Explore la maison de l'oncle Piotrov");

        Destroy(GetComponent<CapsuleCollider>());     // plus de « E - parler » ; les barres se retirent avant la fin du script
        Destroy(gameObject, 2f);
    }

    IEnumerator Dire(string qui, string francais, float min, float pause)
    {
        sous = Langue.Nom(qui) + " : " + Langue.Sous(francais);
        float v = Voix.Dire(qui, francais);                          // voix un peu accélérée (Voix.vitesse)
        yield return Attendre(Mathf.Max(min * 0.3f, v + 0.1f));      // enchaînement rapide
        sous = "";
        yield return Attendre(pause * 0.25f);
    }

    IEnumerator Attendre(float secondes)
    {
        for (float t = 0f; t < secondes; t += Time.deltaTime)
        {
            if (passer) yield break;
            yield return null;
        }
    }

    // Vadim tourne la tête vers le visage de Piotrov, et Piotrov se tourne vers Vadim
    IEnumerator Tourner(float duree)
    {
        if (joueur == null || tete == null || piotrov == null) yield break;
        Quaternion yaw0 = joueur.transform.rotation;
        Quaternion pit0 = tete.localRotation;
        Quaternion pio0 = piotrov.rotation;

        Vector3 versPiotrov = (piotrov.position + Vector3.up * 1.6f) - tete.position;
        Vector3 plat = new Vector3(versPiotrov.x, 0f, versPiotrov.z);
        if (plat.sqrMagnitude < 0.0001f) yield break;
        Quaternion yaw1 = Quaternion.LookRotation(plat);
        float angle = -Mathf.Atan2(versPiotrov.y, plat.magnitude) * Mathf.Rad2Deg;   // positif = regarde vers le bas
        Quaternion pit1 = Quaternion.Euler(Mathf.Clamp(angle, -40f, 40f), 0f, 0f);
        Quaternion pio1 = Quaternion.LookRotation(-plat);

        for (float t = 0f; t < 1f; t += Time.deltaTime / duree)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            joueur.transform.rotation = Quaternion.Slerp(yaw0, yaw1, k);
            tete.localRotation = Quaternion.Slerp(pit0, pit1, k);
            piotrov.rotation = Quaternion.Slerp(pio0, pio1, k);
            yield return null;
        }
    }

    IEnumerator RedresserTete(Quaternion cible, float duree)
    {
        if (tete == null) yield break;
        Quaternion depart = tete.localRotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duree)
        {
            tete.localRotation = Quaternion.Slerp(depart, cible, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        tete.localRotation = cible;
    }

    static bool Espace()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && k.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }

    // ------------------------------------------------------------------ Affichage : barres de cinéma, sous-titres
    void OnGUI()
    {
        if (barres <= 0.001f) return;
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
            stylePetit = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight };
        }

        float bande = h * 0.11f * Mathf.SmoothStep(0f, 1f, barres);
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, bande), blanc);
        GUI.DrawTexture(new Rect(0f, h - bande, Screen.width, bande), blanc);
        GUI.color = Color.white;

        if (!string.IsNullOrEmpty(sous))
        {
            styleSous.fontSize = Mathf.RoundToInt(h * 0.032f);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(Screen.width * 0.1f, h * 0.74f, Screen.width * 0.8f, h * 0.13f), blanc);
            GUI.color = Color.white;
            styleSous.normal.textColor = new Color(1f, 0.96f, 0.88f, 1f);
            GUI.Label(new Rect(Screen.width * 0.12f, h * 0.74f, Screen.width * 0.76f, h * 0.13f), sous, styleSous);
        }

        if (autoriserPasser && EnCours)
        {
            stylePetit.fontSize = Mathf.RoundToInt(h * 0.022f);
            stylePetit.normal.textColor = new Color(1f, 1f, 1f, 0.45f);
            GUI.Label(new Rect(Screen.width * 0.6f, h * 0.915f, Screen.width * 0.37f, h * 0.06f), Langue.T("Espace : passer"), stylePetit);
        }
    }
}
