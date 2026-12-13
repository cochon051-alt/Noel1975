using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Contrôleur première personne minimal pour tester la maison.
/// ZQSD / WASD / flèches : marcher - Souris : regarder
/// C (maintenir) : s'accroupir - E : utiliser (portes) - P ou Échap : pause / menu options (MenuOptions.cs)
/// Fonctionne avec l'ancien Input Manager et avec le nouveau Input System.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class SimpleFPS : MonoBehaviour
{
    public Transform tete;
    public float vitesse = 3.2f;
    public float vitesseAccroupi = 1.4f;
    public float sensibilite = 0.12f;
    public float distanceInteraction = 2.2f;
    public float hauteurDebout = 1.8f;
    public float hauteurAccroupi = 1.1f;

    // Renseigné par Cachette : quand le joueur est caché, il ne peut que regarder autour de lui
    [HideInInspector] public bool cache;
    [HideInInspector] public IInteractable sortieCachette;
    // Renseigné par le téléphone : interface ouverte, le joueur ne bouge plus et le curseur est libre
    [HideInInspector] public bool bloque;

    CharacterController cc;
    float pitch;
    float velY;
    bool pause;
    bool dernierBloque;

    public bool EnPause { get { return pause; } }

    // Appelé par SimpleFPS (P / Échap) et par le menu options (bouton Reprendre)
    public void DefinirPause(bool p)
    {
        pause = p;
        Time.timeScale = p ? 0f : 1f;
        AudioListener.pause = p;
        VerrouillerCurseur(!p && !bloque);
    }
    IInteractable viseeInteractif;   // objet utilisable visé par le curseur
    static Texture2D pixelBlanc;
    GUIStyle styleEtiquette;

    void Start()
    {
        distanceInteraction = Mathf.Max(distanceInteraction, 2.7f);     // portée un peu plus longue : objets au sol et au plafond
        cc = GetComponent<CharacterController>();
        VerrouillerCurseur(true);
    }

    void VerrouillerCurseur(bool verrouille)
    {
        Cursor.lockState = verrouille ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !verrouille;
    }

    void Update()
    {
        Vector2 move = Vector2.zero;
        Vector2 look = Vector2.zero;
        bool accroupi = false, utiliser = false, basculerPause = false, echap = false;

#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        var m = Mouse.current;
        if (k == null || m == null) return;
        move.x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
        move.y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
        look = m.delta.ReadValue() * sensibilite;
        accroupi = k.cKey.isPressed;
        utiliser = k.eKey.wasPressedThisFrame;
        basculerPause = k.pKey.wasPressedThisFrame;
        echap = k.escapeKey.wasPressedThisFrame;
#else
        move.x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0)
               - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
        move.y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0)
               - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
        look = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * sensibilite * 15f;
        accroupi = Input.GetKey(KeyCode.C);
        utiliser = Input.GetKeyDown(KeyCode.E);
        basculerPause = Input.GetKeyDown(KeyCode.P);
        echap = Input.GetKeyDown(KeyCode.Escape);
#endif

        // Échap ouvre le menu, sauf si une interface (téléphone, lecture, album...) vient de se fermer avec Échap
        bool bloqueAvant = dernierBloque;
        dernierBloque = bloque;
        if (echap && !pause && (bloque || bloqueAvant)) echap = false;
        if (basculerPause || echap) DefinirPause(!pause);
        if (pause) return;
        if (bloque) { viseeInteractif = null; return; }

        // Regard
        transform.Rotate(0f, look.x, 0f);
        pitch = Mathf.Clamp(pitch - look.y, -80f, 80f);
        if (tete != null) tete.localEulerAngles = new Vector3(pitch, 0f, 0f);

        // Caché (armoire...) : on regarde par les fentes, E pour sortir
        if (cache)
        {
            viseeInteractif = null;
            if (utiliser && sortieCachette != null) sortieCachette.Interagir();
            return;
        }

        // Accroupi (la caméra descend, la capsule rétrécit)
        float cible = accroupi ? hauteurAccroupi : hauteurDebout;
        float h = Mathf.Lerp(cc.height, cible, Time.deltaTime * 10f);
        cc.height = h;
        cc.center = new Vector3(0f, h * 0.5f, 0f);
        if (tete != null) tete.localPosition = new Vector3(0f, h - 0.2f, 0f);

        // Déplacement
        Vector3 dir = transform.right * move.x + transform.forward * move.y;
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        velY = cc.isGrounded ? -1f : velY - 9.81f * Time.deltaTime;
        float v = accroupi ? vitesseAccroupi : vitesse;
        cc.Move((dir * v + Vector3.up * velY) * Time.deltaTime);

        // Ce que vise le curseur, et utiliser (E)
        viseeInteractif = null;
        if (tete != null && Physics.Raycast(tete.position, tete.forward, out RaycastHit hit, distanceInteraction))
            viseeInteractif = hit.collider.GetComponentInParent<IInteractable>();
        if (viseeInteractif == null && tete != null) viseeInteractif = VisePres();
        if (utiliser && viseeInteractif != null) viseeInteractif.Interagir();
    }

    // Aide à la visée : les objets posés près du sol (cave...) se choisissent sans s'accroupir.
    // On élargit le rayon en « sphère » et on garde le premier objet utilisable, à condition que rien ne le cache.
    IInteractable VisePres()
    {
        Vector3 o = tete.position, d = tete.forward;
        var touches = Physics.SphereCastAll(o, 0.28f, d, distanceInteraction + 0.8f, ~0, QueryTriggerInteraction.Collide);
        IInteractable meilleur = null;
        float angleMin = 999f;
        foreach (var h in touches)
        {
            if (h.distance <= 0f || h.collider.transform.IsChildOf(transform)) continue;
            var it = h.collider.GetComponentInParent<IInteractable>();
            if (it == null) continue;
            Vector3 cible = h.point;
            if (Vector3.Distance(o, cible) > distanceInteraction + 0.8f) continue;
            float angle = Vector3.Angle(d, cible - o);          // on prend celui qui est le plus près du curseur
            if (angle >= angleMin) continue;
            if (Physics.Linecast(o, cible - (cible - o).normalized * 0.03f, ~0, QueryTriggerInteraction.Ignore)) continue;
            angleMin = angle; meilleur = it;
        }
        return meilleur;
    }

    // Curseur au centre de l'écran : petit point blanc, plus gros et orange quand on vise un objet utilisable
    void OnGUI()
    {
        if (bloque || pause) return;
        if (pixelBlanc == null)
        {
            pixelBlanc = new Texture2D(1, 1);
            pixelBlanc.SetPixel(0, 0, Color.white);
            pixelBlanc.Apply();
        }
        float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
        bool actif = viseeInteractif != null;
        float t = actif ? 12f : 5f;
        GUI.color = actif ? new Color(1f, 0.75f, 0.2f, 1f) : new Color(1f, 1f, 1f, 0.65f);
        GUI.DrawTexture(new Rect(cx - t * 0.5f, cy - t * 0.5f, t, t), pixelBlanc);
        GUI.color = Color.white;

        if (!actif && !cache) return;
        if (styleEtiquette == null)
        {
            styleEtiquette = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20 };
        }
        styleEtiquette.normal.textColor = new Color(1f, 0.9f, 0.7f, 1f);
        string texte = "E - utiliser";
        var etiq = viseeInteractif as IEtiquette;
        if (etiq != null) texte = etiq.Etiquette;
        GUI.Label(new Rect(cx - 150f, cy + 20f, 300f, 30f), Langue.T(cache ? "E - sortir" : texte), styleEtiquette);
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
