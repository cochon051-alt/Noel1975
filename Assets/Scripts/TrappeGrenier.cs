using UnityEngine;

/// <summary>
/// Trappe du grenier, dans le plafond de la salle des outils : refermée, elle se confond avec le plafond (même matériau, aucun anneau),
/// et l'échelle est rangée. Un crochet (accroche) la maintient fermée : il faut un bâton (objet « Bâton », à placer plus tard) pour la décrocher.
/// E en visant le plafond au-dessus de l'échelle : la trappe s'abaisse et l'échelle apparaît ; E de nouveau pour la refermer.
/// Placé par le menu « Maison > 6. Énigmes » sur l'objet « Enigme_trappe_grenier ».
/// </summary>
public class TrappeGrenier : MonoBehaviour, IInteractable, IEtiquette
{
    public Transform battant;            // pivot de la charnière (le panneau tourne autour de l'axe Z)
    public GameObject[] echelle;         // éléments de l'échelle : visibles et utilisables seulement trappe ouverte
    public bool ouverte;
    public bool verrouillee = true;      // la trappe est maintenue par un crochet (accroche)
    public string cleRequise = "Bâton à crochet";  // objet qui décroche la trappe : le manche + le crochet collés à l'atelier (voir AssemblageBaton)
    public float angle = -90f;
    public float duree = 0.7f;

    public static bool TrappeFermee = true;   // à utiliser plus tard dans l'histoire

    float t;

    void Awake()
    {
        if (cleRequise == "Bâton") cleRequise = "Bâton à crochet";   // scènes générées avant l'atelier du bâton
        t = ouverte ? 1f : 0f;
        TrappeFermee = !ouverte;
        Poser();
        Appliquer();
    }

    // Ajoutés au lancement du jeu : un cordon sous le plafond, une poignée au grenier et une rambarde autour du trou
    void Start()
    {
        var modele = battant != null ? battant.GetComponentInChildren<MeshRenderer>() : null;
        if (modele == null) return;
        var bois = Teinte(modele.sharedMaterial, new Color(0.3f, 0.19f, 0.1f));
        var rouge = Teinte(modele.sharedMaterial, new Color(0.65f, 0.1f, 0.07f));
        float x = transform.position.x, y = transform.position.y, z = transform.position.z;
        float sol = y + 0.15f;                       // plancher du grenier

        // le cordon (salle des outils), à côté de l'échelle : E pour ouvrir ou refermer
        Bloc("Cordon", new Vector3(x + 1.08f, y - 0.4f, z), new Vector3(0.015f, 0.8f, 0.015f), bois, 0, false);
        Bloc("Cordon_boule", new Vector3(x + 1.08f, y - 0.84f, z), new Vector3(0.08f, 0.1f, 0.08f), rouge, 0, true, 2.2f);

        // la rambarde (grenier) : on ne peut plus tomber dans le trou
        float x0 = x - 0.03f, x1 = x + 0.93f, z0 = z - 0.46f, z1 = z + 0.46f;
        foreach (var px in new[] { x0, x1 })
            foreach (var pz in new[] { z0, z1 })
                Bloc("Rambarde_poteau", new Vector3(px, sol + 0.29f, pz), new Vector3(0.05f, 0.58f, 0.05f), bois, 2, false);
        Bloc("Rambarde", new Vector3((x0 + x1) / 2f, sol + 0.56f, z0), new Vector3(x1 - x0, 0.045f, 0.04f), bois, 2, false);
        Bloc("Rambarde", new Vector3((x0 + x1) / 2f, sol + 0.56f, z1), new Vector3(x1 - x0, 0.045f, 0.04f), bois, 2, false);
        Bloc("Rambarde", new Vector3(x0, sol + 0.56f, z), new Vector3(0.04f, 0.045f, z1 - z0), bois, 2, false);
        Bloc("Rambarde", new Vector3(x1, sol + 0.56f, z), new Vector3(0.04f, 0.045f, z1 - z0), bois, 2, false);
        // murs invisibles (ignorés par le curseur : on vise toujours l'échelle à travers)
        Mur(new Vector3((x0 + x1) / 2f, sol + 0.7f, z0), new Vector3(x1 - x0, 1.4f, 0.04f));
        Mur(new Vector3((x0 + x1) / 2f, sol + 0.7f, z1), new Vector3(x1 - x0, 1.4f, 0.04f));
        Mur(new Vector3(x0, sol + 0.7f, z), new Vector3(0.04f, 1.4f, z1 - z0));
        Mur(new Vector3(x1, sol + 0.7f, z), new Vector3(0.04f, 1.4f, z1 - z0));
    }

    static Material Teinte(Material source, Color c)
    {
        var m = new Material(source);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        return m;
    }

    void Bloc(string nom, Vector3 pos, Vector3 taille, Material m, int couche, bool visable, float marge = 1f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nom;
        go.layer = couche;
        go.transform.position = pos;
        go.transform.localScale = taille;
        go.transform.SetParent(transform, true);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        var c = go.GetComponent<BoxCollider>();
        if (!visable) { Destroy(c); return; }
        c.isTrigger = true;
        c.size = new Vector3(marge, marge > 1f ? 1.5f : 1f, marge);      // un peu plus grand : plus facile à viser
    }

    void Mur(Vector3 pos, Vector3 taille)
    {
        var go = new GameObject("Rambarde_mur");
        go.layer = 2;                       // « Ignore Raycast »
        go.transform.position = pos;
        go.transform.SetParent(transform, true);
        go.AddComponent<BoxCollider>().size = taille;
    }

    public void Interagir()
    {
        if (!ouverte && verrouillee)
        {
            if (!Inventaire.Contient(cleRequise))
            {
                SonsProcedural.Jouer3D(Son.PorteVerrouillee, transform.position, 0.4f);
                Inventaire.Message("La trappe est maintenue par un crochet. Il me faudrait un bâton.");
                return;
            }
            verrouillee = false;
            Inventaire.Retirer(cleRequise);      // le bâton se casse : une place de libérée dans l'inventaire
            SonsProcedural.Jouer2D(Son.CleCasse, 0.6f);
            Inventaire.Message("Tu décroches la trappe avec le bâton. Le bâton se casse.");
        }
        ouverte = !ouverte;                      // le crochet reste décroché : on peut ouvrir et fermer la trappe sans bâton
        TrappeFermee = !ouverte;
        SonsProcedural.Jouer3D(ouverte ? Son.TrappeOuvre : Son.TrappeFerme, transform.position, 0.6f);
        Appliquer();
    }

    public string Etiquette
    {
        get { return ouverte ? "E - fermer la trappe" : "E - ouvrir la trappe"; }
    }

    void Appliquer()
    {
        if (echelle == null) return;
        // l'échelle n'apparaît qu'une fois la trappe complètement abaissée (sinon le battant la traverse) et se range dès qu'on la referme
        bool visible = ouverte && t >= 0.999f;
        AjusterZone();
        foreach (var o in echelle) if (o != null) o.SetActive(visible);
    }

    // La zone qu'on vise au plafond : grande et descendante tant que la trappe est fermée (on la vise sans se hausser ni s'accroupir),
    // fine quand elle est ouverte pour ne pas masquer l'échelle.
    void AjusterZone()
    {
        var z = transform.Find("Zone");
        var c = z != null ? z.GetComponent<BoxCollider>() : null;
        if (c == null) return;
        if (ouverte) { c.center = Vector3.zero; c.size = new Vector3(0.9f, 0.12f, 0.85f); }
        else { c.center = new Vector3(0f, -0.6f, 0f); c.size = new Vector3(1.2f, 1.4f, 1.1f); }
    }

    void Poser()
    {
        if (battant != null)
            battant.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.SmoothStep(0f, 1f, t));
    }

    void Update()
    {
        float cible = ouverte ? 1f : 0f;
        if (Mathf.Approximately(t, cible)) return;
        t = Mathf.MoveTowards(t, cible, Time.deltaTime / Mathf.Max(0.05f, duree));
        Poser();
        Appliquer();
    }
}
