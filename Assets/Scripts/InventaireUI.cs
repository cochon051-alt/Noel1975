using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Affiche les 4 emplacements de l'inventaire en bas de l'écran. Touches 1 à 4 (ou pavé numérique) : sélectionner un objet.
/// À placer sur le joueur.
/// </summary>
public class InventaireUI : MonoBehaviour
{
    static Texture2D px;
    GUIStyle styleNum, styleNom;

    void Update()
    {
        int k = -1;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) k = 0;
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) k = 1;
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) k = 2;
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) k = 3;
            else if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) k = 4;
            else if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame) k = 5;
            else if (kb.digit7Key.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame) k = 6;
            else if (kb.digit8Key.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame) k = 7;
        }
#else
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) k = 0;
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) k = 1;
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) k = 2;
        else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) k = 3;
        else if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5)) k = 4;
        else if (Input.GetKeyDown(KeyCode.Alpha6) || Input.GetKeyDown(KeyCode.Keypad6)) k = 5;
        else if (Input.GetKeyDown(KeyCode.Alpha7) || Input.GetKeyDown(KeyCode.Keypad7)) k = 6;
        else if (Input.GetKeyDown(KeyCode.Alpha8) || Input.GetKeyDown(KeyCode.Keypad8)) k = 7;
#endif
        if (k >= 0) Inventaire.selection = (Inventaire.selection == k) ? -1 : k;
    }

    void Rect(float x, float y, float w, float h, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new UnityEngine.Rect(x, y, w, h), px);
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        if (IntroMoscou.Instance != null && IntroMoscou.Instance.MenuOuvert) return;     // menu de début
        if (FinDeJeu.Instance != null && FinDeJeu.Instance.MenuFin) return;               // menu de fin
        if (px == null)
        {
            px = new Texture2D(1, 1);
            px.SetPixel(0, 0, Color.white);
            px.Apply();
        }
        if (styleNum == null)
        {
            styleNum = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerLeft };
            styleNom = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        }
        float h = Screen.height;
        float s = h * 0.085f, gap = h * 0.012f;
        float total = Inventaire.Taille * s + (Inventaire.Taille - 1) * gap;
        float x0 = (Screen.width - total) * 0.5f, y0 = h - s - h * 0.035f;
        styleNum.fontSize = Mathf.RoundToInt(s * 0.28f);
        styleNom.fontSize = Mathf.RoundToInt(h * 0.026f);

        for (int i = 0; i < Inventaire.Taille; i++)
        {
            float x = x0 + i * (s + gap);
            bool sel = Inventaire.selection == i;
            Rect(x, y0, s, s, new Color(0f, 0f, 0f, 0.55f));
            Color bord = sel ? new Color(1f, 0.75f, 0.2f, 1f) : new Color(0.85f, 0.8f, 0.7f, 0.55f);
            float e = sel ? 3f : 1.5f;
            Rect(x, y0, s, e, bord); Rect(x, y0 + s - e, s, e, bord); Rect(x, y0, e, s, bord); Rect(x + s - e, y0, e, s, bord);

            string nom = Inventaire.noms[i];
            if (!string.IsNullOrEmpty(nom))
            {
                if (nom == "Valise")
                {
                    // Petite icône de valise : corps, couvercle, poignée et fermoirs
                    Rect(x + s * 0.2f, y0 + s * 0.32f, s * 0.6f, s * 0.42f, new Color(0.45f, 0.26f, 0.14f, 1f));
                    Rect(x + s * 0.2f, y0 + s * 0.52f, s * 0.6f, s * 0.04f, new Color(0.1f, 0.06f, 0.04f, 1f));
                    Rect(x + s * 0.38f, y0 + s * 0.2f, s * 0.24f, s * 0.05f, new Color(0.1f, 0.1f, 0.1f, 1f));
                    Rect(x + s * 0.38f, y0 + s * 0.2f, s * 0.03f, s * 0.12f, new Color(0.1f, 0.1f, 0.1f, 1f));
                    Rect(x + s * 0.59f, y0 + s * 0.2f, s * 0.03f, s * 0.12f, new Color(0.1f, 0.1f, 0.1f, 1f));
                    Rect(x + s * 0.3f, y0 + s * 0.5f, s * 0.07f, s * 0.08f, new Color(0.8f, 0.65f, 0.25f, 1f));
                    Rect(x + s * 0.63f, y0 + s * 0.5f, s * 0.07f, s * 0.08f, new Color(0.8f, 0.65f, 0.25f, 1f));
                }
                else if (nom == "Lampe de poche")
                {
                    // Petite lampe de poche (couchée, la tête à droite) ; un halo jaune quand elle est allumée
                    Rect(x + s * 0.18f, y0 + s * 0.44f, s * 0.42f, s * 0.14f, new Color(0.25f, 0.25f, 0.27f, 1f));
                    Rect(x + s * 0.60f, y0 + s * 0.38f, s * 0.16f, s * 0.26f, new Color(0.65f, 0.65f, 0.68f, 1f));
                    Rect(x + s * 0.76f, y0 + s * 0.41f, s * 0.04f, s * 0.20f,
                         LampeDePoche.EstAllumee ? new Color(1f, 0.95f, 0.55f, 1f) : new Color(0.3f, 0.3f, 0.25f, 1f));
                    Rect(x + s * 0.30f, y0 + s * 0.40f, s * 0.05f, s * 0.04f, new Color(0.8f, 0.15f, 0.1f, 1f));
                }
                else if (nom == "Trousseau de clés" || nom == "Clé de la galerie" || nom == "Clé de la salle des outils" || nom == "Clé de la porte d'entrée" || nom == "Clé de l'atelier" || nom == "Clé du cadenas" || nom == "Clé de la cave" || nom == "Scie" || nom == "Colle" || nom == "Tournevis")
                {
                    float fs = s;
                    System.Action<float, float, float, float, Color> R = (fx, fy, fw, fh, c) => Rect(x + fs * fx, y0 + fs * fy, fs * fw, fs * fh, c);
                    Color laiton = new Color(0.8f, 0.62f, 0.25f, 1f), sombre = new Color(0.12f, 0.09f, 0.05f, 1f);
                    Color acier = new Color(0.72f, 0.74f, 0.78f, 1f), orange = new Color(0.9f, 0.45f, 0.12f, 1f);
                    if (nom == "Trousseau de clés")
                    {
                        R(0.12f, 0.30f, 0.24f, 0.24f, laiton); R(0.18f, 0.36f, 0.12f, 0.12f, sombre);              // anneau
                        R(0.34f, 0.27f, 0.46f, 0.05f, laiton); R(0.66f, 0.32f, 0.05f, 0.08f, laiton); R(0.74f, 0.32f, 0.05f, 0.06f, laiton);
                        R(0.34f, 0.40f, 0.40f, 0.05f, laiton); R(0.60f, 0.45f, 0.05f, 0.08f, laiton); R(0.68f, 0.45f, 0.05f, 0.06f, laiton);
                        R(0.34f, 0.53f, 0.34f, 0.05f, laiton); R(0.54f, 0.58f, 0.05f, 0.07f, laiton); R(0.62f, 0.58f, 0.05f, 0.05f, laiton);
                    }
                    else if (nom == "Clé de la galerie" || nom == "Clé de la salle des outils" || nom == "Clé de la porte d'entrée" || nom == "Clé de l'atelier" || nom == "Clé du cadenas" || nom == "Clé de la cave")
                    {
                        R(0.14f, 0.36f, 0.28f, 0.28f, laiton); R(0.21f, 0.43f, 0.14f, 0.14f, sombre);             // anneau
                        R(0.40f, 0.47f, 0.42f, 0.07f, laiton);                                                     // tige
                        R(0.66f, 0.54f, 0.06f, 0.13f, laiton); R(0.76f, 0.54f, 0.06f, 0.09f, laiton);             // dents
                        if (nom == "Clé de la salle des outils") R(0.14f, 0.30f, 0.12f, 0.08f, orange);            // petite étiquette orange sur l'anneau
                        if (nom == "Clé de l'atelier") R(0.14f, 0.30f, 0.12f, 0.08f, new Color(0.15f, 0.15f, 0.15f, 1f));            // étiquette noire
                        if (nom == "Clé de la porte d'entrée") { R(0.58f, 0.54f, 0.06f, 0.09f, laiton); R(0.14f, 0.30f, 0.12f, 0.08f, new Color(0.7f, 0.1f, 0.08f, 1f)); }   // dent en plus, étiquette rouge
                    }
                    else if (nom == "Scie")
                    {
                        R(0.08f, 0.30f, 0.19f, 0.38f, new Color(0.5f, 0.3f, 0.15f, 1f)); R(0.12f, 0.38f, 0.11f, 0.19f, sombre);   // manche
                        R(0.27f, 0.34f, 0.62f, 0.20f, acier);                                                                       // lame
                        R(0.27f, 0.34f, 0.62f, 0.03f, new Color(0.45f, 0.47f, 0.5f, 1f));
                        for (int dt = 0; dt < 10; dt++) R(0.29f + dt * 0.06f, 0.54f, 0.035f, 0.08f, acier);                           // dents
                    }
                    else if (nom == "Colle")
                    {
                        R(0.28f, 0.38f, 0.44f, 0.42f, new Color(0.94f, 0.9f, 0.72f, 1f));                          // pot
                        R(0.32f, 0.22f, 0.36f, 0.16f, orange);                                                      // bouchon
                        R(0.34f, 0.52f, 0.32f, 0.16f, new Color(0.35f, 0.2f, 0.1f, 1f));                            // étiquette
                    }
                    else
                    {
                        R(0.10f, 0.40f, 0.30f, 0.20f, orange);                                                      // manche
                        R(0.16f, 0.40f, 0.03f, 0.20f, sombre); R(0.24f, 0.40f, 0.03f, 0.20f, sombre); R(0.32f, 0.40f, 0.03f, 0.20f, sombre);
                        R(0.40f, 0.43f, 0.05f, 0.14f, acier); R(0.45f, 0.48f, 0.38f, 0.04f, acier); R(0.83f, 0.46f, 0.07f, 0.08f, acier);   // tige et pointe
                    }
                }
                else if (nom == "Manche en bois" || nom == "Crochet" || nom == "Bâton à crochet" || nom == "Coupe-verre" || nom == "Verre du cadran" || nom == "Fusible" || nom == "Pied de biche" || nom == "Radio")
                {
                    // Manche de bois usé, pièce métallique grise rayée : dessinés en petits blocs (le bâton est en diagonale)
                    float fs = s;
                    System.Action<float, float, float, float, Color> R = (fx, fy, fw, fh, c) => Rect(x + fs * fx, y0 + fs * fy, fs * fw, fs * fh, c);
                    Color bois = new Color(0.50f, 0.40f, 0.31f, 1f), boisSombre = new Color(0.33f, 0.26f, 0.2f, 1f);
                    Color acier = new Color(0.72f, 0.74f, 0.78f, 1f), acierSombre = new Color(0.45f, 0.47f, 0.5f, 1f), creux = new Color(0.08f, 0.07f, 0.06f, 1f);
                    if (nom == "Pied de biche")
                    {
                        Color fer = new Color(0.30f, 0.31f, 0.35f, 1f);
                        for (int dt = 0; dt < 9; dt++) R(0.14f + dt * 0.062f, 0.74f - dt * 0.055f, 0.09f, 0.09f, fer);       // barre en diagonale
                        R(0.66f, 0.12f, 0.22f, 0.08f, fer); R(0.80f, 0.12f, 0.08f, 0.22f, fer);                              // bec courbé en haut
                        R(0.08f, 0.76f, 0.16f, 0.07f, acier);                                                                  // pointe plate en bas
                    }
                    else if (nom == "Radio")
                    {
                        Color noyer = new Color(0.38f, 0.24f, 0.14f, 1f), haut = new Color(0.82f, 0.72f, 0.5f, 1f), cuivre = new Color(0.78f, 0.6f, 0.25f, 1f);
                        R(0.12f, 0.30f, 0.76f, 0.44f, noyer);                                                                  // le poste
                        R(0.18f, 0.36f, 0.28f, 0.32f, creux); R(0.20f, 0.40f, 0.24f, 0.04f, haut); R(0.20f, 0.50f, 0.24f, 0.04f, haut); R(0.20f, 0.60f, 0.24f, 0.04f, haut);   // haut-parleur
                        R(0.54f, 0.38f, 0.26f, 0.14f, haut);                                                                   // cadran
                        R(0.56f, 0.58f, 0.09f, 0.09f, cuivre); R(0.70f, 0.58f, 0.09f, 0.09f, cuivre);                         // boutons
                        for (int dt = 0; dt < 5; dt++) R(0.70f + dt * 0.035f, 0.26f - dt * 0.05f + 0.2f, 0.03f, 0.05f, acier);   // antenne
                    }
                    else if (nom == "Fusible")
                    {
                        Color porcelaine = new Color(0.93f, 0.9f, 0.8f, 1f), laiton = new Color(0.78f, 0.6f, 0.25f, 1f);
                        R(0.20f, 0.40f, 0.60f, 0.20f, porcelaine); R(0.12f, 0.38f, 0.12f, 0.24f, laiton); R(0.76f, 0.38f, 0.12f, 0.24f, laiton);
                    }
                    else if (nom == "Verre du cadran")
                    {
                        Color verre = new Color(0.72f, 0.86f, 0.92f, 0.55f), rebord = new Color(0.85f, 0.95f, 1f, 0.9f);
                        R(0.22f, 0.22f, 0.56f, 0.56f, verre);
                        R(0.22f, 0.22f, 0.56f, 0.04f, rebord); R(0.22f, 0.74f, 0.56f, 0.04f, rebord); R(0.22f, 0.22f, 0.04f, 0.56f, rebord); R(0.74f, 0.22f, 0.04f, 0.56f, rebord);
                    }
                    else if (nom == "Coupe-verre")
                    {
                        for (int dt = 0; dt < 9; dt++) R(0.18f + dt * 0.060f, 0.72f - dt * 0.055f, 0.08f, 0.08f, acier);   // manche en acier
                        R(0.08f, 0.70f, 0.17f, 0.17f, acierSombre);                                                          // boule du bout
                        R(0.70f, 0.14f, 0.16f, 0.09f, acierSombre); R(0.74f, 0.10f, 0.08f, 0.06f, acier);                    // tête et molette
                    }
                    else if (nom == "Crochet")
                    {
                        R(0.12f, 0.38f, 0.20f, 0.24f, acier); R(0.16f, 0.43f, 0.12f, 0.14f, creux);          // douille (le creux)
                        R(0.32f, 0.42f, 0.38f, 0.16f, acier); R(0.32f, 0.42f, 0.38f, 0.03f, acierSombre);     // tige plate
                        R(0.40f, 0.58f, 0.07f, 0.10f, acier); R(0.54f, 0.58f, 0.07f, 0.10f, acier);           // crans
                        R(0.70f, 0.30f, 0.08f, 0.30f, acier); R(0.60f, 0.30f, 0.18f, 0.07f, acier);           // pointe en crochet
                    }
                    else
                    {
                        for (int dt = 0; dt < 11; dt++)                                                          // bâton en diagonale
                        {
                            float bx = 0.12f + dt * 0.060f, by = 0.78f - dt * 0.052f;
                            R(bx, by, 0.10f, 0.09f, dt < 3 ? boisSombre : bois);
                        }
                        R(0.10f, 0.76f, 0.09f, 0.09f, acierSombre);                                              // bague métallique
                        if (nom == "Bâton à crochet") { R(0.74f, 0.14f, 0.07f, 0.20f, acier); R(0.66f, 0.14f, 0.15f, 0.06f, acier); }
                    }
                }
                else if (nom == "Mort-aux-rats")
                {
                    Rect(x + s * 0.28f, y0 + s * 0.2f, s * 0.44f, s * 0.6f, new Color(0.78f, 0.66f, 0.2f, 1f));
                    Rect(x + s * 0.32f, y0 + s * 0.38f, s * 0.36f, s * 0.24f, new Color(0.7f, 0.05f, 0.03f, 1f));
                    Rect(x + s * 0.4f, y0 + s * 0.46f, s * 0.2f, s * 0.09f, Color.black);
                }
                else if (nom == "Cuillère en bois")
                {
                    Color bois = new Color(0.68f, 0.48f, 0.26f, 1f);
                    for (int dt = 0; dt < 8; dt++) Rect(x + s * (0.15f + dt * 0.065f), y0 + s * (0.74f - dt * 0.06f), s * 0.09f, s * 0.09f, bois);
                    Rect(x + s * 0.62f, y0 + s * 0.17f, s * 0.22f, s * 0.22f, bois);
                }
                else if (nom == "Corde")
                {
                    Color chanvre = new Color(0.76f, 0.62f, 0.38f, 1f);
                    for (int dt = 0; dt < 3; dt++)
                    {
                        float yy = y0 + s * (0.28f + dt * 0.15f);
                        Rect(x + s * 0.2f, yy, s * 0.6f, s * 0.09f, chanvre);
                    }
                    Rect(x + s * 0.18f, y0 + s * 0.32f, s * 0.08f, s * 0.38f, chanvre);
                    Rect(x + s * 0.74f, y0 + s * 0.32f, s * 0.08f, s * 0.38f, chanvre);
                }
                else
                {
                    Rect(x + s * 0.25f, y0 + s * 0.25f, s * 0.5f, s * 0.5f, Inventaire.couleurs[i]);
                }
            }
            styleNum.normal.textColor = sel ? new Color(1f, 0.85f, 0.4f) : new Color(1f, 1f, 1f, 0.8f);
            GUI.Label(new UnityEngine.Rect(x + s * 0.08f, y0, s, s - s * 0.04f), (i + 1).ToString(), styleNum);
        }

        if (Inventaire.selection >= 0 && !string.IsNullOrEmpty(Inventaire.noms[Inventaire.selection]))
        {
            styleNom.normal.textColor = new Color(1f, 0.9f, 0.7f, 1f);
            GUI.Label(new UnityEngine.Rect(0f, y0 - h * 0.05f, Screen.width, h * 0.04f), Langue.T(Inventaire.noms[Inventaire.selection]), styleNom);
        }
        if (!string.IsNullOrEmpty(Inventaire.message) && Time.time < Inventaire.messageFin)
        {
            styleNom.normal.textColor = new Color(1f, 0.85f, 0.45f, 1f);
            GUI.Label(new UnityEngine.Rect(0f, y0 - h * 0.1f, Screen.width, h * 0.04f), Inventaire.message, styleNom);
        }
    }
}
