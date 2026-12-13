using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Les fins du jeu (police, forêt, poison), les défaites, et le menu de fin (succès, rejouer, temps de la partie).
/// S'installe tout seul dans la scène de la maison : rien à placer.
/// </summary>
public class FinDeJeu : MonoBehaviour
{
    public static FinDeJeu Instance;

    // Limites du jardin (la clôture) : au-delà, c'est la forêt
    const float JX0 = -6.4f, JX1 = 26.4f, JZ0 = -7.4f, JZ1 = 16.4f;

    GameObject joueur, voiture;
    SimpleFPS fps;
    Transform tete;
    PiotrovRoutine piotrov;
    float debut, duree, fondu, flash;
    bool entre, enCours, menu;
    string sous = "", titre = "", texte = "";
    Vector2 defil;
    static Texture2D blanc;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Brancher() { SceneManager.sceneLoaded -= Charger; SceneManager.sceneLoaded += Charger; }

    static void Charger(Scene s, LoadSceneMode m)
    {
        var j = GameObject.Find("Joueur");
        if (j == null || j.GetComponent<ArriveeMaison>() == null) return;
        new GameObject("FinDeJeu").AddComponent<FinDeJeu>();
    }

    void Awake() { Instance = this; debut = Time.time; gameObject.AddComponent<Indices>(); }

    public bool MenuFin { get { return menu; } }
    public bool Occupe { get { return enCours; } }
    public float Duree { get { return Time.time - debut; } }
    public void Reprendre(float dejaJoue, bool dejaEntre) { debut = Time.time - dejaJoue; entre = dejaEntre; }

    void Start()
    {
        joueur = GameObject.Find("Joueur");
        fps = joueur.GetComponent<SimpleFPS>();
        tete = joueur.transform.Find("Tete");
        piotrov = FindAnyObjectByType<PiotrovRoutine>();
        voiture = GameObject.Find("Voiture_arrivee");
    }

    void Update()
    {
        if (enCours || joueur == null) return;
        Vector3 p = joueur.transform.position;
        if (!entre) { entre = Interieur.Contient(p + Vector3.up * 0.9f); return; }
        if (p.y > -0.5f && (p.x < JX0 || p.x > JX1 || p.z < JZ0 || p.z > JZ1))
        {
            Commencer();
            StartCoroutine(Tuer("Je t'avais dit de ne pas sortir.", "Perdu dans la forêt", "Piotrov t'a retrouvé entre les arbres.", "fin_foret"));
        }
    }

    // ------------------------------------------------------------------ points d'entrée
    public void Vu() { if (!enCours) { Commencer(); StartCoroutine(Tuer("Je t'ai vu.", "PIOTROV T'A VU", "", null)); } }

    public void SoupeRatee() { if (!enCours) { Commencer(); StartCoroutine(Tuer("De la poudre dans ma soupe… Tu as voulu m'empoisonner !", "Perdu", "Il fallait mélanger la soupe.", null)); } }

    public void Poison() { if (!enCours) { Commencer(); StartCoroutine(MortPiotrov()); } }

    public void AppelerPolice()
    {
        if (enCours) return;
        Commencer();
        if (BoitierElectrique.CourantRetabli) StartCoroutine(Arrestation());
        else StartCoroutine(Tuer("À qui tu téléphones, Vadim ?", "Perdu", "Sans électricité, la ligne était morte.", null));
    }

    void Commencer()
    {
        enCours = true;
        duree = Time.time - debut;
        if (piotrov != null) piotrov.Figer();
        Voix.Arreter();
        if (fps != null) { fps.bloque = true; fps.enabled = false; }
    }

    IEnumerator Dire(string qui, string phrase, float attente)
    {
        sous = Langue.T(qui) + " : " + Langue.T(phrase);
        float v = Voix.Dire(qui, phrase);
        yield return new WaitForSeconds(Mathf.Max(attente, v + 0.3f));
        sous = "";
    }

    IEnumerator Noir(float temps)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / temps) { fondu = t; yield return null; }
        fondu = 1f;
    }

    void Terminer(string t, string d, string fin)
    {
        if (fin != null) Succes.Debloquer(fin);
        titre = t; texte = d; sous = "";
        menu = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // ------------------------------------------------------------------ Piotrov tue Vadim : il apparaît dans son dos
    IEnumerator Tuer(string phrase, string t, string d, string fin)
    {
        if (piotrov != null)
        {
            Transform j = joueur.transform, pi = piotrov.transform;
            Vector3 arriere = -j.forward;
            float dist = 1.8f;
            RaycastHit hit;
            if (Physics.Raycast(j.position + Vector3.up, arriere, out hit, dist + 0.35f, ~0, QueryTriggerInteraction.Ignore))
                dist = Mathf.Max(0.8f, hit.distance - 0.35f);
            pi.position = j.position + arriere * dist;
            pi.rotation = Quaternion.LookRotation(-arriere);
            Lumiere(pi.position + Vector3.up * 2f - arriere * 0.5f, new Color(1f, 0.55f, 0.35f), 1.2f, 4f);
            Quaternion de = j.rotation, vers = Quaternion.LookRotation(arriere);
            Quaternion teteDe = tete.localRotation;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.1f)
            {
                float k = Mathf.SmoothStep(0f, 1f, x);
                j.rotation = Quaternion.Slerp(de, vers, k);
                tete.localRotation = Quaternion.Slerp(teteDe, Quaternion.identity, k);
                yield return null;
            }
        }
        yield return Dire("Piotrov", phrase, 2.2f);
        CoupDeFeu();
        flash = 1f;
        for (float x = 0f; x < 0.6f; x += Time.deltaTime) { flash = 1f - x / 0.6f; yield return null; }
        flash = 0f;
        yield return Noir(0.8f);
        Terminer(t, d, fin);
    }

    // ------------------------------------------------------------------ Fin poison
    IEnumerator MortPiotrov()
    {
        var cam = Cinema(new Vector3(3.15f, 2.1f, 6.1f), new Vector3(2.1f, 0.8f, 7.4f));
        Lumiere(new Vector3(2.4f, 2.2f, 6.8f), new Color(1f, 0.8f, 0.6f), 1f, 4f);
        yield return Dire("Piotrov", "Cette soupe a un drôle de goût…", 2.5f);
        Transform pi = piotrov.transform;
        Quaternion r = pi.rotation;
        Vector3 p = pi.position;
        for (float t = 0f; t < 2f; t += Time.deltaTime)       // il tousse et chancelle
        {
            pi.rotation = r * Quaternion.Euler(10f * Mathf.Abs(Mathf.Sin(t * 9f)), 0f, 6f * Mathf.Sin(t * 5f));
            yield return null;
        }
        for (float x = 0f; x < 1f; x += Time.deltaTime / 1.1f)
        {
            pi.rotation = r * Quaternion.Euler(-88f * x * x, 0f, 0f);
            pi.position = p + Vector3.up * 0.12f * x;
            yield return null;
        }
        SonsProcedural.Jouer3D(Son.PorteFerme, p, 0.8f);
        yield return new WaitForSeconds(2f);
        yield return Noir(1.5f);
        Terminer("Le dernier repas", "Piotrov ne fera plus de mal à personne.", "fin_poison");
    }

    // ------------------------------------------------------------------ Fin de base : la police arrête Piotrov
    IEnumerator Arrestation()
    {
        yield return Dire("Vadim", "Allô, la milice ? Il y a un corps dans la cave de mon oncle !", 3.5f);
        yield return Dire("Milicien", "Reste où tu es, petit. On arrive.", 2.5f);
        yield return Noir(1f);
        var cam = Cinema(new Vector3(22.5f, 3.2f, 10.5f), new Vector3(20f, 1f, 4f));
        Lumiere(new Vector3(19f, 4f, 7f), new Color(0.7f, 0.8f, 1f), 1.5f, 18f);

        Transform auto = null;
        Light gyro = null;
        if (voiture != null)
        {
            auto = Instantiate(voiture).transform;
            auto.gameObject.SetActive(true);
            auto.SetPositionAndRotation(new Vector3(58f, 0f, 4f), Quaternion.Euler(0f, 180f, 0f));
            gyro = Lumiere(auto.position + Vector3.up * 2.1f, Color.blue, 4f, 12f);
            gyro.transform.SetParent(auto, true);
        }
        StartCoroutine(Gyrophare(gyro));
        for (float x = 0f; x < 1f; x += Time.deltaTime / 4f)
        {
            fondu = Mathf.Clamp01(1f - x * 3f);
            if (auto != null) auto.position = new Vector3(Mathf.Lerp(58f, 30f, 1f - (1f - x) * (1f - x)), 0f, 4f);
            yield return null;
        }
        fondu = 0f;

        Transform pi = piotrov != null ? piotrov.transform : null;
        var porte = GameObject.Find("Porte_entree");
        var a = Milicien(new Vector3(28.5f, 0f, 3.6f));
        var b = Milicien(new Vector3(28.5f, 0f, 4.4f));
        StartCoroutine(Marcher(a, new Vector3(16.6f, 0f, 3.5f), 3.5f));
        yield return Marcher(b, new Vector3(16.6f, 0f, 4.5f), 3.5f);
        if (porte != null) porte.GetComponent<Porte>().OuvrirPourPNJ();
        if (pi != null)
        {
            pi.SetPositionAndRotation(new Vector3(15.1f, 0.12f, 4f), Quaternion.Euler(0f, 90f, 0f));
            Menottes(piotrov.anim, false);
        }
        yield return Dire("Milicien", "Piotrov ! Les mains en l'air. Vous êtes en état d'arrestation.", 3.5f);
        yield return Dire("Piotrov", "Ce garçon… Il n'aurait jamais dû descendre à la cave.", 3f);
        Menottes(piotrov != null ? piotrov.anim : null, true);
        SonsProcedural.Jouer2D(Son.Clic, 1f);
        yield return new WaitForSeconds(0.8f);

        StartCoroutine(Marcher(a, new Vector3(29f, 0f, 3.4f), 2.2f));
        StartCoroutine(Marcher(b, new Vector3(29f, 0f, 4.6f), 2.2f));
        if (pi != null)
        {
            if (piotrov.anim != null) piotrov.anim.marche = true;
            yield return Marcher(pi, new Vector3(29.5f, 0f, 4f), 2.2f);
            pi.gameObject.SetActive(false);
        }
        a.gameObject.SetActive(false);
        b.gameObject.SetActive(false);
        SonsProcedural.Jouer2D(Son.Portiere, 1f);
        if (auto != null)
        {
            auto.rotation = Quaternion.identity;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 4f) { auto.position = new Vector3(30f + 30f * x * x, 0f, 4f); yield return null; }
        }
        yield return Noir(1.5f);
        Terminer("Justice pour Anatoli", "La milice a arrêté Piotrov. Joyeux Noël, Vadim.", "fin_police");
    }

    // Piotrov garde les mains derrière le dos : on passe après son animation de marche
    Transform brasG, brasD;
    bool menottes;
    void Menottes(PiotrAnimation anim, bool attache)
    {
        if (anim == null) return;
        brasG = anim.brasG; brasD = anim.brasD;
        menottes = attache;
        if (!attache) { if (brasG != null) brasG.localRotation = Quaternion.Euler(-170f, 0f, 0f); if (brasD != null) brasD.localRotation = Quaternion.Euler(-170f, 0f, 0f); anim.enabled = false; }
        else anim.enabled = true;
    }

    void LateUpdate()
    {
        if (!menottes) return;
        if (brasG != null) brasG.localRotation = Quaternion.Euler(28f, 0f, 12f);
        if (brasD != null) brasD.localRotation = Quaternion.Euler(28f, 0f, -12f);
    }

    IEnumerator Gyrophare(Light l)
    {
        while (l != null)
        {
            l.color = Mathf.Repeat(Time.time * 3f, 2f) < 1f ? Color.blue : Color.red;
            yield return null;
        }
    }

    IEnumerator Marcher(Transform t, Vector3 cible, float vitesse)
    {
        Vector3 h = cible - t.position; h.y = 0f;
        if (h.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(h);
        while (Vector3.Distance(t.position, cible) > 0.05f)
        {
            t.position = Vector3.MoveTowards(t.position, cible, vitesse * Time.deltaTime);
            yield return null;
        }
    }

    Transform Milicien(Vector3 pos)
    {
        var t = new GameObject("Milicien").transform;
        t.position = pos;
        Color uniforme = new Color(0.22f, 0.27f, 0.36f), peau = new Color(0.75f, 0.55f, 0.43f), noir = new Color(0.04f, 0.04f, 0.05f);
        Bloc(t, new Vector3(-0.12f, 0.42f, 0f), new Vector3(0.18f, 0.84f, 0.2f), noir);
        Bloc(t, new Vector3(0.12f, 0.42f, 0f), new Vector3(0.18f, 0.84f, 0.2f), noir);
        Bloc(t, new Vector3(0f, 1.17f, 0f), new Vector3(0.5f, 0.68f, 0.3f), uniforme);
        Bloc(t, new Vector3(-0.32f, 1.15f, 0f), new Vector3(0.13f, 0.64f, 0.16f), uniforme);
        Bloc(t, new Vector3(0.32f, 1.15f, 0f), new Vector3(0.13f, 0.64f, 0.16f), uniforme);
        Bloc(t, new Vector3(0f, 1.66f, 0f), new Vector3(0.26f, 0.28f, 0.26f), peau);
        Bloc(t, new Vector3(0f, 1.84f, 0f), new Vector3(0.32f, 0.1f, 0.32f), uniforme);
        Bloc(t, new Vector3(0f, 1.81f, 0.17f), new Vector3(0.26f, 0.03f, 0.12f), noir);
        Bloc(t, new Vector3(0f, 1.85f, 0.165f), new Vector3(0.06f, 0.05f, 0.01f), new Color(0.8f, 0.1f, 0.08f));
        return t;
    }

    // On copie un matériau de la scène (le shader est ainsi sûrement présent dans le .exe)
    Material modele;
    void Bloc(Transform parent, Vector3 pos, Vector3 taille, Color c)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = taille;
        if (modele == null && piotrov != null) { var r = piotrov.GetComponentInChildren<Renderer>(); if (r != null) modele = r.sharedMaterial; }
        var mr = go.GetComponent<MeshRenderer>();
        var m = new Material(modele != null ? modele : mr.sharedMaterial);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        mr.sharedMaterial = m;
    }

    Light Lumiere(Vector3 pos, Color c, float intensite, float portee)
    {
        var l = new GameObject("Lumiere_fin").AddComponent<Light>();
        l.transform.position = pos;
        l.type = LightType.Point;
        l.color = c; l.intensity = intensite; l.range = portee;
        return l;
    }

    Camera Cinema(Vector3 pos, Vector3 regard)
    {
        var ancienne = tete.GetComponent<Camera>();
        var cam = new GameObject("Camera_Fin").AddComponent<Camera>();
        if (ancienne != null) { cam.CopyFrom(ancienne); ancienne.enabled = false; ancienne.tag = "Untagged"; }
        cam.tag = "MainCamera";
        cam.fieldOfView = 55f;
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation(regard - pos);
        return cam;
    }

    void CoupDeFeu()
    {
        const int sr = 22050;
        var d = new float[sr];
        for (int i = 0; i < sr; i++) d[i] = (Random.value * 2f - 1f) * Mathf.Exp(-i / (sr * 0.12f));
        var clip = AudioClip.Create("coup_de_feu", sr, 1, sr, false);
        clip.SetData(d, 0);
        AudioSource.PlayClipAtPoint(clip, tete.position, 1f);
    }

    // ------------------------------------------------------------------ menu de fin
    void Rejouer()
    {
        ArriveeMaison.Redemarrage = false;
        Inventaire.Vider();
        Inventaire.Ajouter("Valise", new Color(0.45f, 0.26f, 0.14f));
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void OnGUI()
    {
        if (blanc == null) { blanc = Texture2D.whiteTexture; }
        float w = Screen.width, h = Screen.height;
        if (flash > 0f) { GUI.color = new Color(0.8f, 0.05f, 0f, flash); GUI.DrawTexture(new Rect(0, 0, w, h), blanc); }
        if (fondu > 0f || menu) { GUI.color = new Color(0f, 0f, 0f, menu ? 1f : fondu); GUI.DrawTexture(new Rect(0, 0, w, h), blanc); }
        GUI.color = Color.white;

        var s = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = Mathf.RoundToInt(h * 0.03f) };
        if (!menu)
        {
            if (sous != "") GUI.Label(new Rect(w * 0.1f, h * 0.8f, w * 0.8f, h * 0.14f), sous, s);
            return;
        }
        var grand = new GUIStyle(s) { fontSize = Mathf.RoundToInt(h * 0.065f), fontStyle = FontStyle.Bold };
        grand.normal.textColor = new Color(0.95f, 0.75f, 0.35f);
        GUI.Label(new Rect(0, h * 0.03f, w, h * 0.1f), Langue.T(titre), grand);
        if (texte != "") GUI.Label(new Rect(w * 0.1f, h * 0.13f, w * 0.8f, h * 0.07f), Langue.T(texte), s);
        int sec = Mathf.FloorToInt(duree);
        GUI.Label(new Rect(0, h * 0.2f, w, h * 0.05f), Langue.T("Temps de la partie") + " : " + (sec / 60) + " min " + (sec % 60).ToString("00") + " s", s);

        float lw = Mathf.Min(w * 0.8f, h), x0 = (w - lw) / 2f, ligne = h * 0.045f;
        var petit = new GUIStyle(s) { fontSize = Mathf.RoundToInt(h * 0.025f), alignment = TextAnchor.MiddleLeft };
        var zone = new Rect(x0, h * 0.27f, lw, h * 0.56f);
        defil = GUI.BeginScrollView(zone, defil, new Rect(0, 0, lw - 20f, ligne * (Succes.Fins.Length + Succes.Liste.Length + 2)));
        float y = 0f;
        for (int groupe = 0; groupe < 2; groupe++)
        {
            var liste = groupe == 0 ? Succes.Fins : Succes.Liste;
            GUI.color = new Color(0.95f, 0.75f, 0.35f);
            GUI.Label(new Rect(0, y, lw, ligne), Langue.T(groupe == 0 ? "Fins" : "Succès"), petit);
            y += ligne;
            foreach (var d in liste)
            {
                bool ok = Succes.EstDebloque(d.id);
                GUI.color = ok ? Color.white : new Color(0.5f, 0.5f, 0.5f);
                GUI.Label(new Rect(20f, y, lw - 40f, ligne), ok ? "★  " + Succes.Titre(d) : "☆  ???", petit);
                y += ligne;
            }
        }
        GUI.color = Color.white;
        GUI.EndScrollView();

        var bouton = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(h * 0.032f) };
        float bw = lw * 0.45f;
        if (GUI.Button(new Rect(x0, h * 0.87f, bw, h * 0.08f), Langue.T("Rejouer"), bouton)) Rejouer();
        if (GUI.Button(new Rect(x0 + lw - bw, h * 0.87f, bw, h * 0.08f), Langue.T("Quitter le jeu"), bouton))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
