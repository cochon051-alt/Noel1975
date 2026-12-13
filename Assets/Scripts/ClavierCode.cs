using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Clavier à 4 chiffres de la porte interdite : E pour l'ouvrir, souris ou touches 0-9, E / Échap pour fermer.</summary>
public class ClavierCode : MonoBehaviour, IInteractable, IEtiquette
{
    public string code = "1411";
    public VerrouDouble verrou;

    bool ouvert, demandeFermer;
    float ouvertA;
    string saisie = "", info = "";
    SimpleFPS fps;

    public string Etiquette { get { return "E - composer le code"; } }

    public void Interagir()
    {
        if (ouvert || verrou == null || verrou.codeOk) return;
        var j = GameObject.Find("Joueur");
        fps = j != null ? j.GetComponent<SimpleFPS>() : null;
        if (fps != null) fps.bloque = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ouvert = true;
        demandeFermer = false;
        saisie = info = "";
        ouvertA = Time.unscaledTime;
    }

    void Fermer()
    {
        ouvert = false;
        if (fps != null) fps.bloque = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Taper(int chiffre)
    {
        if (saisie.Length >= code.Length) return;
        saisie += chiffre.ToString();
        info = "";
        SonsProcedural.Jouer2D(Son.Clic, 0.6f);
        if (saisie.Length < code.Length) return;
        if (saisie == code)
        {
            Fermer();
            verrou.ValiderCode();
            gameObject.GetComponent<Collider>().enabled = false;
        }
        else
        {
            saisie = "";
            info = "Mauvais code.";
            SonsProcedural.Jouer2D(Son.PorteVerrouillee, 0.6f);
        }
    }

    void Update()
    {
        if (!ouvert || Time.timeScale == 0f || Time.unscaledTime - ouvertA < 0.3f) return;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return;
        var haut = new[] { k.digit0Key, k.digit1Key, k.digit2Key, k.digit3Key, k.digit4Key, k.digit5Key, k.digit6Key, k.digit7Key, k.digit8Key, k.digit9Key };
        var pave = new[] { k.numpad0Key, k.numpad1Key, k.numpad2Key, k.numpad3Key, k.numpad4Key, k.numpad5Key, k.numpad6Key, k.numpad7Key, k.numpad8Key, k.numpad9Key };
        for (int i = 0; i < 10 && ouvert; i++)
            if (haut[i].wasPressedThisFrame || pave[i].wasPressedThisFrame) Taper(i);
        if (k.eKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame) demandeFermer = true;
#else
        for (int i = 0; i < 10 && ouvert; i++)
            if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i)) Taper(i);
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape)) demandeFermer = true;
#endif
    }

    // Fermeture en fin d'image : sinon le même appui sur E rouvrirait le clavier
    void LateUpdate()
    {
        if (demandeFermer) { demandeFermer = false; if (ouvert) Fermer(); }
    }

    void OnDisable() { if (ouvert) Fermer(); }

    void OnGUI()
    {
        if (!ouvert || Time.timeScale == 0f) return;
        float s = Screen.height * 0.09f, x0 = Screen.width * 0.5f - s * 1.5f, y0 = Screen.height * 0.22f;
        GUI.Box(new Rect(x0 - 20f, y0 - s - 20f, s * 3f + 40f, s * 5f + 80f), "");
        var gros = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(s * 0.5f) };
        var bouton = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(s * 0.4f) };
        GUI.Label(new Rect(x0, y0 - s, s * 3f, s), saisie.PadRight(code.Length, '_'), gros);
        for (int i = 1; i <= 9; i++)
            if (GUI.Button(new Rect(x0 + (i - 1) % 3 * s, y0 + (i - 1) / 3 * s, s - 4f, s - 4f), i.ToString(), bouton) && ouvert) Taper(i);
        if (GUI.Button(new Rect(x0 + s, y0 + 3f * s, s - 4f, s - 4f), "0", bouton) && ouvert) Taper(0);
        var petit = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(s * 0.26f) };
        GUI.Label(new Rect(x0, y0 + 4f * s, s * 3f, 30f), Langue.T(info), petit);
        GUI.Label(new Rect(x0, y0 + 4f * s + 28f, s * 3f, 30f), Langue.T("E : refermer"), petit);
    }
}
