using UnityEngine;

/// <summary>
/// Une vis (rouillée) de la porte du boîtier électrique : avec le pied de biche, E la fait sauter. Une vis arrachée ne se remet pas.
/// (Le tournevis ne sert plus qu'au miroir de la salle de bain.) Le pied de biche est dans la buanderie, avec le linge qui sèche.
/// </summary>
public class VisBoitier : MonoBehaviour, IInteractable, IEtiquette
{
    public BoitierElectrique boitier;
    public GameObject visuel;                // la vis elle-même (le trou reste visible quand elle est arrachée)
    public bool enPlace = true;

    void Awake()
    {
        if (visuel != null) visuel.SetActive(enPlace);
        if (!enPlace) { var c = GetComponent<Collider>(); if (c != null) c.enabled = false; }
    }

    public void Interagir()
    {
        if (!enPlace) return;
        if (boitier != null && boitier.ouverte) { Inventaire.Message("Referme d'abord le boîtier."); return; }
        if (!Inventaire.Contient("Pied de biche")) { Inventaire.Message("Il me faudrait un pied de biche."); return; }
        enPlace = false;
        if (visuel != null) visuel.SetActive(false);
        var col = GetComponent<Collider>();
        if (col != null) col.enabled = false;
        SonsProcedural.Jouer3D(Son.Clic, transform.position, 0.8f);
        if (boitier != null && boitier.VisEnPlace == 0)
        {
            Inventaire.Retirer("Pied de biche");     // le pied de biche se casse sur la dernière vis : une place de libérée
            SonsProcedural.Jouer2D(Son.CleCasse, 0.6f);
            Inventaire.Message("Tu fais sauter la vis avec le pied de biche. Le pied de biche se casse.");
        }
        else Inventaire.Message("Tu fais sauter la vis avec le pied de biche.");
    }

    public string Etiquette
    {
        get { return enPlace ? "E - arracher la vis" : ""; }
    }
}
