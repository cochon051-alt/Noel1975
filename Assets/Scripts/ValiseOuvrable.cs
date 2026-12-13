using UnityEngine;

/// <summary>
/// La valise de Vadim, une fois posée sur son lit (voir DepotValise) : E pour l'ouvrir et la refermer.
/// Ouverte, on voit ce qu'elle contient (pour le moment : un pull plié et le carnet de maman, qu'on lit avec E).
/// À placer sur l'objet « Valise_sur_lit » (le générateur de la maison le fait).
///  - couvercle : le pivot de la charnière (le couvercle, les sangles et la poignée sont dedans) ;
///  - contenu : les objets qui n'apparaissent que valise ouverte. Pour ajouter un objet : le créer dans le générateur,
///    puis l'ajouter à cette liste.
/// </summary>
public class ValiseOuvrable : MonoBehaviour, IInteractable
{
    public Transform couvercle;
    public GameObject[] contenu;
    public float angle = 112f;
    public float duree = 0.6f;
    public bool ouverte;

    Quaternion ferme = Quaternion.identity;
    Collider[] colCouvercle;
    float t;

    void Awake()
    {
        if (couvercle != null) ferme = couvercle.localRotation;
        t = ouverte ? 1f : 0f;
        Contenu(ouverte);
        if (couvercle != null) colCouvercle = couvercle.GetComponentsInChildren<Collider>(true);
        CouvercleSolide(!ouverte);
        // le carnet (et tout objet à lire dans la valise) a une zone de visée plus généreuse
        if (contenu != null)
            foreach (var o in contenu)
            {
                if (o == null || o.GetComponent<Lisible>() == null) continue;
                var bc = o.GetComponent<BoxCollider>();
                if (bc == null) continue;
                bc.size = new Vector3(Mathf.Max(bc.size.x, 0.22f), 0.12f, Mathf.Max(bc.size.z, 0.28f));
                bc.center = new Vector3(0f, 0.04f, 0f);
            }
    }

    // Valise ouverte, le couvercle dressé ne doit pas masquer ce qu'il y a dedans quand on le vise
    void CouvercleSolide(bool actif)
    {
        if (colCouvercle == null) return;
        foreach (var c in colCouvercle) if (c != null) c.enabled = actif;
    }

    void OnEnable()
    {
        // la valise apparaît fermée au moment où on la pose
        if (!ouverte) { t = 0f; Contenu(false); if (couvercle != null) couvercle.localRotation = ferme; }
    }

    public void Interagir()
    {
        ouverte = !ouverte;
        CouvercleSolide(!ouverte);
        if (ouverte) Contenu(true);
        SonsProcedural.Jouer3D(ouverte ? Son.PorteOuvre : Son.PorteFerme, transform.position, 0.3f);
    }

    void Contenu(bool visible)
    {
        if (contenu == null) return;
        foreach (var o in contenu) if (o != null) o.SetActive(visible);
    }

    void Update()
    {
        float cible = ouverte ? 1f : 0f;
        if (Mathf.Approximately(t, cible)) return;
        t = Mathf.MoveTowards(t, cible, Time.deltaTime / Mathf.Max(0.05f, duree));
        if (couvercle != null)
            couvercle.localRotation = ferme * Quaternion.Euler(angle * Mathf.SmoothStep(0f, 1f, t), 0f, 0f);
        if (!ouverte && t <= 0.0001f) Contenu(false);
    }
}
