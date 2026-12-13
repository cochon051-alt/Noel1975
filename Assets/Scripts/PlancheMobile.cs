using UnityEngine;

/// <summary>
/// Planche du sol un peu cassée, près de l'entrée (à gauche en entrant) : E pour la soulever (elle glisse de côté),
/// E de nouveau pour la remettre exactement à sa place, comme les tonneaux de la cave.
/// Dessous, la première fois, une clé apparaît (la clé de la galerie de chasse, voir Porte.cleRequise).
/// Placé par le menu « Maison > 6. Énigmes » sur l'objet « Enigme_planche ».
/// </summary>
public class PlancheMobile : MonoBehaviour, IInteractable, IEtiquette
{
    public Vector3 decalage = new Vector3(0.45f, 0f, 0f);   // glissement (repère du parent)
    public float vitesse = 1.0f;
    public GameObject cacheSous;                            // l'objet caché dessous (la clé)
    public bool deplacee;

    public static bool PlancheEnPlace = true;               // à utiliser plus tard dans l'histoire (règle « remettre tout en place »)

    Vector3 origine, cible;
    bool revele;

    void Awake()
    {
        origine = transform.localPosition;
        cible = origine;
        PlancheEnPlace = true;
        if (cacheSous != null) cacheSous.SetActive(false);   // invisible tant que la planche n'a pas été soulevée
    }

    public void Interagir()
    {
        deplacee = !deplacee;
        PlancheEnPlace = !deplacee;
        SonsProcedural.Jouer3D(Son.Raclement, transform.position, 0.5f);
        cible = deplacee ? origine + decalage : origine;
        if (deplacee && !revele && cacheSous != null)
        {
            revele = true;
            cacheSous.SetActive(true);
            Inventaire.Message("Une clé était cachée sous la planche.");
        }
    }

    public string Etiquette
    {
        get { return deplacee ? "E - remettre la planche" : "E - soulever la planche"; }
    }

    void Update()
    {
        transform.localPosition = Vector3.MoveTowards(transform.localPosition, cible, vitesse * Time.deltaTime);
    }
}
