using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Menu des indices : touche H (ou bouton « Indices » du menu pause). Le jeu est en pause.
/// Il suit l'avancement de la partie : étapes faites cochées, étape en cours avec un premier indice puis la solution.
/// </summary>
public class Indices : MonoBehaviour
{
    public static Indices Instance;

    class Etape
    {
        public string[] titre, indice, solution;     // anglais, français, russe
        public System.Func<bool> fait;
    }

    static string[] T(string en, string fr, string ru) { return new[] { en, fr, ru }; }

    List<Etape> etapes;
    bool ouvert, voirAutres;
    int niveau;                    // 0 = rien, 1 = indice, 2 = solution
    int etapeAffichee = -1;
    float majFaits;
    bool[] faits;
    Vector2 defil;
    SimpleFPS fps;
    float avant;

    GUIStyle sTitre, sTexte, sBouton, sPetit;

    void Awake() { Instance = this; }

    void Start()
    {
        var j = GameObject.Find("Joueur");
        if (j != null) fps = j.GetComponent<SimpleFPS>();
        Construire();
    }

    public static void Ouvrir()
    {
        if (Instance != null) Instance.Afficher();
    }

    void Afficher()
    {
        if (ouvert || fps == null) return;
        if (FinDeJeu.Instance != null && FinDeJeu.Instance.Occupe) return;
        ouvert = true;
        avant = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        majFaits = 0f;
        etapeAffichee = -1;
        niveau = 0;
    }

    void Fermer()
    {
        ouvert = false;
        Time.timeScale = avant <= 0f ? 1f : avant;
        AudioListener.pause = false;
        if (fps != null && !fps.bloque) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
    }

    void OnDisable() { if (ouvert) Fermer(); }

    void Update()
    {
        bool h, echap;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        h = k != null && k.hKey.wasPressedThisFrame;
        echap = k != null && k.escapeKey.wasPressedThisFrame;
#else
        h = Input.GetKeyDown(KeyCode.H);
        echap = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (ouvert) { if (h || echap) Fermer(); return; }
        if (h && fps != null && !fps.bloque && !fps.EnPause) Afficher();
    }

    // ------------------------------------------------------------------ l'avancement
    static Porte P(string nom)
    {
        var g = GameObject.Find(nom);
        return g != null ? g.GetComponent<Porte>() : null;
    }

    static bool Ouverte(string nom)
    {
        var p = P(nom);
        return p != null && !p.verrouillee;
    }

    void Construire()
    {
        etapes = new List<Etape>
        {
            new Etape { fait = () => DepotValise.ValiseDeposee,
                titre = T("Drop your suitcase", "Poser ta valise", "Оставить чемодан"),
                indice = T("Your room is upstairs: first door on the left.", "Ta chambre est à l'étage : première porte à gauche en haut de l'escalier.", "Твоя комната наверху: первая дверь слева."),
                solution = T("Put the suitcase on the bed with E.", "Pose la valise sur le lit avec E.", "Положи чемодан на кровать клавишей E.") },
            new Etape { fait = () => PresentationPiotrov.DejaVue,
                titre = T("Talk to Piotrov", "Parler à Piotrov", "Поговорить с Пётровым"),
                indice = T("He is waiting in the living room.", "Il t'attend au salon.", "Он ждёт в гостиной."),
                solution = T("Walk up to him and press E.", "Approche-toi de lui et appuie sur E.", "Подойди к нему и нажми E.") },
            new Etape { fait = () => { var b = Object.FindFirstObjectByType<BoiteAOutils>(); return Inventaire.Contient("Scie") || (b != null && b.ouverte); },
                titre = T("Find a saw", "Trouver une scie", "Найти пилу"),
                indice = T("A toolbox sits in the scullery, locked. Piotrov keeps keys in his room, which is forbidden: go when he is elsewhere.",
                           "Une boîte à outils fermée est dans l'arrière-cuisine. Piotrov garde des clés dans sa chambre, interdite : vas-y quand il est ailleurs.",
                           "В задней кухне стоит запертый ящик с инструментами. Ключи лежат в комнате Пётрова, туда нельзя: иди, когда его нет.") ,
                solution = T("Take the key ring from Piotrov's bedside table (upstairs), open the toolbox on the scullery table: the saw is inside.",
                             "Prends le trousseau dans la table de nuit de Piotrov (étage), ouvre la boîte à outils sur la table de l'arrière-cuisine : la scie est dedans.",
                             "Возьми связку ключей в тумбочке Пётрова (наверху), открой ящик на столе в задней кухне: пила внутри.") },
            new Etape { fait = () => Ouverte("Etage_porte_galerie"),
                titre = T("Open the long room", "Ouvrir la longue salle", "Открыть длинную комнату"),
                indice = T("One floorboard near the entrance isn't nailed like the others.", "Une planche près de l'entrée, à gauche, n'est pas clouée comme les autres.", "Одна доска у входа прибита не так, как остальные."),
                solution = T("Lift the board with E: a key is underneath. It opens the long room upstairs. Put the board back afterwards.",
                             "Soulève la planche avec E : une clé est dessous. Elle ouvre la longue salle en haut. Remets la planche ensuite.",
                             "Подними доску клавишей E: под ней ключ. Он открывает длинную комнату наверху. Потом положи доску на место.") },
            new Etape { fait = () => Ouverte("Etage_porte_outils"),
                titre = T("Open the tool room", "Ouvrir la salle des outils", "Открыть комнату с инструментами"),
                indice = T("The antler heads hide things: glue on the table, your saw in hand. The bathroom mirror is held by screws.",
                           "Les têtes de cerf cachent des choses : colle sur la table, scie en main. Le miroir de la salle de bain tient avec des vis.",
                           "Оленьи головы что-то прячут: клей на столе, пила в руках. Зеркало в ванной держится на винтах."),
                solution = T("Saw the antler heads: the 2nd holds a diary page, the last one a screwdriver. Unscrew the bathroom mirror: the tool room key is behind it. Glue the heads back and put the saw back (rule 4).",
                             "Scie les têtes de cerf : la 2e contient une page du journal, la dernière un tournevis. Dévisse le miroir de la salle de bain : la clé de la salle des outils est derrière. Recolle les têtes et remets la scie en place (règle 4).",
                             "Отпили оленьи головы: во второй страница дневника, в последней отвёртка. Отвинти зеркало в ванной: за ним ключ от комнаты с инструментами. Приклей головы и верни пилу на место (правило 4).") },
            new Etape { fait = () => Ouverte("Etage_porte_atelier"),
                titre = T("Open the workshop", "Ouvrir l'atelier", "Открыть мастерскую"),
                indice = T("In the tool room, a chest of drawers holds a photo album.", "Dans la salle des outils, une commode contient un album photo.", "В комнате с инструментами в комоде лежит фотоальбом."),
                solution = T("Open the chest (first piece of furniture on the right), leaf through the album: the workshop key is on the last page. It opens the last room on the right.",
                             "Ouvre la commode (premier meuble à droite en entrant), feuillette l'album : la clé de l'atelier est sur la dernière page. Elle ouvre la dernière pièce à droite.",
                             "Открой комод (первый шкаф справа при входе), пролистай альбом: ключ от мастерской на последней странице. Он открывает последнюю комнату справа.") },
            new Etape { fait = () => { var t = Object.FindFirstObjectByType<TrappeGrenier>(); return t != null && !t.verrouillee; },
                titre = T("Unlatch the attic hatch", "Décrocher la trappe du grenier", "Отцепить люк на чердак"),
                indice = T("You need a hooked pole. The glue is also needed to re-glue the antlers: do that first.",
                           "Il faut un bâton à crochet. La colle sert aussi à recoller les cerfs : fais-le avant.",
                           "Нужна палка с крюком. Клей нужен и чтобы приклеить оленьи головы: сначала сделай это."),
                solution = T("In the workshop take the wooden handle, the hook and the glue, and assemble them on the workbench (E on the wedge). Use the pole on the hatch, in the tool room ceiling. In the attic, grab the flashlight: the cellar is pitch dark.",
                             "À l'atelier, prends le manche en bois, le crochet et la colle, puis assemble-les sur le plan de travail (E sur la cale). Utilise le bâton sur la trappe, au plafond de la salle des outils. Au grenier, prends la lampe de poche : la cave est noire.",
                             "В мастерской возьми деревянную ручку, крюк и клей и собери их на верстаке (E на колодке). Подцепи люк в потолке комнаты с инструментами. На чердаке возьми фонарик: в подвале темно.") },
            new Etape { fait = () => BoitierElectrique.CourantRetabli,
                titre = T("Restore the power", "Rétablir l'électricité", "Восстановить электричество"),
                indice = T("Piotrov's notebook mentions a hidden fuse and a power box behind the house. A pry bar hangs in the laundry room. You need the front door key (bench in the hall) to go out.",
                           "Le carnet de Piotrov parle d'un fusible caché et d'une borne derrière la maison. Un pied de biche est accroché dans la buanderie. Il faut la clé de la porte d'entrée (banc du hall) pour sortir.",
                           "В блокноте Пётрова — спрятанный предохранитель и щиток за домом. В прачечной висит лом. Чтобы выйти, нужен ключ от входной двери (скамья в холле)."),
                solution = T("In the attic, use the glass cutter (on the second trunk) on the glass dial to get the fuse. Take the pry bar, open the box behind the house, put both fuses in. Then take the radio from the hunting room and put it on the shelf next to the box.",
                             "Au grenier, utilise le coupe-verre (sur la 2e malle) sur le cadran de verre pour prendre le fusible. Prends le pied de biche, ouvre la borne derrière la maison, place les 2 fusibles. Prends ensuite la radio dans la salle de chasse et pose-la sur l'étagère à côté de la borne.",
                           "На чердаке стеклорезом (на втором сундуке) вырежи стекло циферблата и возьми предохранитель. Возьми лом, открой щиток за домом, вставь оба предохранителя. Затем возьми радио в охотничьей комнате и поставь на полку рядом со щитком.") },
            new Etape { fait = () => { var p = P("Porte_cave"); return p != null && !p.verrouillee && p.cleRequise == "Clé de la cave"; },
                titre = T("Go down to the cellar", "Descendre à la cave", "Спуститься в подвал"),
                indice = T("The cellar door is locked.", "La porte de la cave est fermée à clé.", "Дверь в подвал заперта."),
                solution = T("The cellar key lies on the furniture in the tool room. Bring the flashlight.", "La clé de la cave est sur le meuble de la salle des outils. Emporte la lampe de poche.", "Ключ от подвала лежит на мебели в комнате с инструментами. Возьми фонарик.") },
            new Etape { fait = () => { var d = GameObject.Find("Tonneaux"); var x = d != null ? d.GetComponent<Deplacable>() : null; return x != null && string.IsNullOrEmpty(x.objetRequis) && x.attache != null; },
                titre = T("Find the hidden room", "Trouver la pièce cachée", "Найти тайную комнату"),
                indice = T("The barrels are too heavy to move bare-handed.", "Les tonneaux sont trop lourds pour être poussés à mains nues.", "Бочки слишком тяжёлые, чтобы сдвинуть их голыми руками."),
                solution = T("Take the rope from the corner by the rocking chair, tie it to the barrels, pull them: the hatch is underneath.",
                             "Prends la corde dans le coin du fauteuil à bascule, attache-la aux tonneaux, tire-les : la trappe est dessous.",
                             "Возьми верёвку в углу у кресла-качалки, привяжи к бочкам и оттяни их: под ними люк.") },
            new Etape { fait = () => { var p = P("Porte_interdite"); return p != null && !p.verrouillee; },
                titre = T("Open the forbidden door", "Ouvrir la porte interdite", "Открыть запретную дверь"),
                indice = T("It needs a code and a padlock key. The code is written somewhere in the hidden room. The key is inside a statue.",
                           "Il faut un code et la clé d'un cadenas. Le code est écrit quelque part dans la pièce cachée. La clé est dans une statue.",
                           "Нужны код и ключ от замка. Код написан где-то в тайной комнате. Ключ внутри статуи."),
                solution = T("The code (1411) is painted on the wardrobe in the hidden room. In the cellar, between the workbench and the boiler, lift the statue's head: heads inside heads, the key is under the smallest.",
                             "Le code (1411) est peint sur l'armoire de la pièce cachée. Dans la cave, entre l'établi et la chaudière, soulève la tête de la statue : des têtes dans des têtes, la clé est sous la plus petite.",
                             "Код (1411) нарисован на шкафу в тайной комнате. В подвале между верстаком и котлом поднимай голову статуи: головы внутри голов, ключ под самой маленькой.") },
            new Etape { fait = () => BacheCorps.Decouvert,
                titre = T("Discover the secret", "Découvrir le secret", "Раскрыть тайну"),
                indice = T("Look in the room behind the door.", "Regarde dans la pièce derrière la porte.", "Загляни в комнату за дверью."),
                solution = T("Lift the tarp (E).", "Soulève la bâche (E).", "Подними брезент (E).") },
            new Etape { fait = () => false,
                titre = T("Call the police", "Appeler la police", "Вызвать милицию"),
                indice = T("The wall phone, left of the cellar door. The power must be back on, or Piotrov will hear.",
                           "Le téléphone mural, à gauche de la porte de la cave. Il faut que le courant soit rétabli, sinon Piotrov t'entend.",
                           "Настенный телефон слева от двери в подвал. Электричество должно быть включено, иначе Пётров услышит."),
                solution = T("Dial 02.", "Compose le 02.", "Набери 02.") }
        };
        faits = new bool[etapes.Count];
    }

    int L() { return Mathf.Clamp((int)Langue.Courante, 0, 2); }

    void Actualiser()
    {
        if (Time.unscaledTime < majFaits) return;
        majFaits = Time.unscaledTime + 0.4f;
        for (int i = 0; i < etapes.Count; i++)
        {
            try { faits[i] = etapes[i].fait(); } catch { faits[i] = false; }
        }
        // une étape plus avancée prouve que les précédentes sont faites (objets consommés, clés cassées...)
        for (int i = etapes.Count - 2; i >= 0; i--) faits[i] = faits[i] || faits[i + 1];
    }

    // ------------------------------------------------------------------ affichage
    static string U(string[] t, int l) { return t[l]; }

    void OnGUI()
    {
        if (!ouvert) return;
        Actualiser();
        int h = Screen.height, w = Screen.width, l = L();
        if (sTitre == null)
        {
            sTitre = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            sTexte = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            sBouton = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter };
            sPetit = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
        }
        sTitre.fontSize = Mathf.RoundToInt(h * 0.045f);
        sTexte.fontSize = Mathf.RoundToInt(h * 0.03f);
        sBouton.fontSize = Mathf.RoundToInt(h * 0.03f);
        sPetit.fontSize = Mathf.RoundToInt(h * 0.024f);

        float pw = Mathf.Min(w * 0.9f, h * 1.3f), ph = h * 0.88f, px = (w - pw) / 2f, py = (h - ph) / 2f;
        GUI.color = new Color(0f, 0f, 0f, 0.88f);
        GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
        GUI.color = new Color(0.12f, 0.09f, 0.07f, 1f);
        GUI.DrawTexture(new Rect(px, py, pw, ph), Texture2D.whiteTexture);
        GUI.color = Color.white;

        int actuelle = 0;
        while (actuelle < etapes.Count - 1 && faits[actuelle]) actuelle++;
        int nb = 0; foreach (var f in faits) if (f) nb++;
        if (actuelle != etapeAffichee) { etapeAffichee = actuelle; niveau = 0; defil = Vector2.zero; }

        string titre = (l == 1 ? "Indices" : l == 2 ? "Подсказки" : "Hints") + "  (" + nb + " / " + etapes.Count + ")";
        sTitre.normal.textColor = new Color(0.95f, 0.78f, 0.4f);
        GUI.Label(new Rect(px, py + ph * 0.02f, pw, ph * 0.09f), titre, sTitre);

        float x = px + pw * 0.04f, ww = pw * 0.92f, y = py + ph * 0.13f;
        var e = etapes[actuelle];
        GUI.color = new Color(1f, 0.92f, 0.7f);
        GUI.Label(new Rect(x, y, ww, ph * 0.07f), "▶  " + U(e.titre, l), sPetit);
        GUI.color = Color.white;
        y += ph * 0.08f;

        float bh = ph * 0.075f;
        string tx = niveau == 0 ? (l == 1 ? "Appuie sur « Un indice » si tu es bloqué." : l == 2 ? "Нажми «Подсказка», если застрял." : "Press “A hint” if you're stuck.")
                  : niveau == 1 ? U(e.indice, l) : U(e.indice, l) + "\n\n" + U(e.solution, l);
        GUI.Label(new Rect(x, y, ww, ph * 0.3f), tx, sTexte);
        y += ph * 0.31f;
        if (niveau < 2)
        {
            string b = niveau == 0 ? (l == 1 ? "Un indice" : l == 2 ? "Подсказка" : "A hint") : (l == 1 ? "Montrer la solution" : l == 2 ? "Показать решение" : "Show the solution");
            if (GUI.Button(new Rect(x, y, ww * 0.5f, bh), b, sBouton)) niveau++;
        }
        y += bh + ph * 0.02f;

        // étapes faites + fins secrètes
        float zh = py + ph - ph * 0.12f - y;
        defil = GUI.BeginScrollView(new Rect(x, y, ww, zh), defil, new Rect(0, 0, ww - 20f, ph * 0.04f * (etapes.Count + (voirAutres ? 8 : 2))));
        float yy = 0f, ligne = ph * 0.04f;
        for (int i = 0; i < etapes.Count; i++)
        {
            GUI.color = faits[i] ? new Color(0.6f, 0.85f, 0.55f) : new Color(0.55f, 0.55f, 0.55f);
            GUI.Label(new Rect(0, yy, ww, ligne), (faits[i] ? "✔  " : "○  ") + U(etapes[i].titre, l), sPetit);
            yy += ligne;
        }
        GUI.color = Color.white;
        yy += ligne * 0.3f;
        if (!voirAutres)
        {
            if (GUI.Button(new Rect(0, yy, ww * 0.5f, ligne * 1.2f), l == 1 ? "Autres fins…" : l == 2 ? "Другие концовки…" : "Other endings…", sBouton)) voirAutres = true;
        }
        else
        {
            string autres = l == 1
                ? "Poison : de la mort-aux-rats est cachée sous l'évier, une cuillère en bois traîne sur la table de la salle à manger. Quand Piotrov a fini de préparer sa soupe et s'en va, verse la poudre dans la marmite puis mélange.\nForêt : sortir du jardin est dangereux."
                : l == 2
                ? "Яд: под раковиной спрятана крысиная отрава, деревянная ложка лежит на обеденном столе. Когда Пётров приготовит суп и уйдёт, всыпь порошок в кастрюлю и размешай.\nЛес: выходить за пределы сада опасно."
                : "Poison: rat poison is hidden under the sink, a wooden spoon lies on the dining table. When Piotrov has made his soup and left, pour the powder into the pot, then stir.\nForest: leaving the garden is dangerous.";
            GUI.Label(new Rect(0, yy, ww, ligne * 6f), autres, sTexte);
        }
        GUI.EndScrollView();

        if (GUI.Button(new Rect(px + pw * 0.3f, py + ph * 0.89f, pw * 0.4f, ph * 0.08f), l == 1 ? "Fermer (H)" : l == 2 ? "Закрыть (H)" : "Close (H)", sBouton)) Fermer();
    }
}
