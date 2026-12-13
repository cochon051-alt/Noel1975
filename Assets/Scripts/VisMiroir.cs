using UnityEngine;

/// <summary>Une vis du miroir de la salle de bain : avec le tournevis, E la retire ; E de nouveau la remet tant que le tournevis n'est pas cassé.
/// Le tournevis se casse sur la dernière vis retirée (on ne peut plus revisser ensuite).</summary>
public class VisMiroir : MonoBehaviour, IInteractable, IEtiquette
{
    public MiroirArmoire miroir;
    public GameObject visuel;                // la vis elle-même (le trou reste visible quand elle est retirée)
    public bool enPlace = true;

    void Awake()
    {
        if (visuel != null) visuel.SetActive(enPlace);
    }

    public void Interagir()
    {
        if (miroir != null && miroir.ouverte) { Inventaire.Message("Referme d'abord le miroir."); return; }
        if (!Inventaire.Contient("Tournevis")) { Inventaire.Message("Il me faudrait un tournevis."); return; }
        enPlace = !enPlace;
        if (visuel != null) visuel.SetActive(enPlace);
        SonsProcedural.Jouer3D(Son.Clic, transform.position, 0.6f);
        if (!enPlace && miroir != null && ToutesRetirees())
        {
            Inventaire.Retirer("Tournevis");     // le tournevis se casse sur la dernière vis : une place de libérée
            SonsProcedural.Jouer2D(Son.CleCasse, 0.6f);
            Inventaire.Message("Vis retirée. Le tournevis se casse.");
        }
        else Inventaire.Message(enPlace ? "Vis remise." : "Vis retirée.");
    }

    bool ToutesRetirees()
    {
        if (miroir.vis == null) return false;
        foreach (var v in miroir.vis) if (v != null && v.enPlace) return false;
        return true;
    }

    public string Etiquette
    {
        get { return enPlace ? "E - dévisser" : "E - revisser"; }
    }
}
