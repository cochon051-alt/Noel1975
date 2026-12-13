using UnityEngine;

/// <summary>
/// Objet que l'on pousse avec E (les tonneaux posés sur la trappe cachée).
/// Un 2e appui sur E le remet à sa place d'origine : la trappe est alors refermée et de nouveau bloquée.
/// </summary>
public class Deplacable : MonoBehaviour, IInteractable, IEtiquette
{
    public string objetRequis = "";     // nom de l'objet nécessaire (« Corde ») ; vide = on pousse à mains nues
    public GameObject attache;          // la corde nouée autour des tonneaux (cachée au départ)
    public Vector3 decalage = new Vector3(0f, 0f, 2f);
    public float vitesse = 1.2f;
    public Trappe trappe;

    bool deplace;
    Vector3 origine, cible;

    void Awake()
    {
        origine = transform.position;
        cible = origine;
    }

    public string Etiquette { get { return "E - utiliser"; } }

    public void Interagir()
    {
        if (!string.IsNullOrEmpty(objetRequis))
        {
            if (!Inventaire.Contient(objetRequis))
            {
                Inventaire.Message("Les tonneaux sont trop lourds. Il me faudrait une corde.");
                return;
            }
            Inventaire.Retirer(objetRequis);
            objetRequis = "";
            if (attache != null) attache.SetActive(true);
            Inventaire.Message("Tu attaches la corde et tu tires les tonneaux.");
        }
        deplace = !deplace;
        SonsProcedural.Jouer3D(Son.Raclement, transform.position, 0.5f);
        cible = deplace ? origine + decalage : origine;
        if (trappe != null)
        {
            if (deplace) trappe.Debloquer();
            else trappe.Bloquer();
        }
    }

    void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, cible, vitesse * Time.deltaTime);
    }
}
