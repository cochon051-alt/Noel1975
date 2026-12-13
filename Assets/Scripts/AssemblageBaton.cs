using UnityEngine;

/// <summary>
/// Le plan de travail de l'atelier de taxidermie : le manche en bois (pris dans le bac) et le crochet (posé sur l'établi) se collent ensemble.
/// E sur la cale d'assemblage avec « Manche en bois », « Crochet » et « Colle » dans l'inventaire : les trois objets disparaissent
/// (le pot de colle se brise) et on obtient le « Bâton à crochet », qui décroche la trappe du grenier (TrappeGrenier.cs).
/// Placé par le menu « Maison > 6c. Album, atelier du bâton et carnet ».
/// </summary>
public class AssemblageBaton : MonoBehaviour, IInteractable, IEtiquette
{
    public const string Manche = "Manche en bois";
    public const string Crochet = "Crochet";
    public const string Colle = "Colle";
    public const string Resultat = "Bâton à crochet";

    public Color couleur = new Color(0.55f, 0.45f, 0.34f);

    public string Etiquette { get { return "E - assembler le bâton"; } }

    public void Interagir()
    {
        if (Inventaire.Contient(Resultat))
        {
            Inventaire.Message("Le bâton est déjà prêt.");
            return;
        }
        if (!(Inventaire.Contient(Manche) && Inventaire.Contient(Crochet) && Inventaire.Contient(Colle)))
        {
            SonsProcedural.Jouer3D(Son.Clic, transform.position, 0.5f);
            Inventaire.Message("Il me faut un manche en bois, un crochet et de la colle.");
            return;
        }
        Inventaire.Retirer(Manche);
        Inventaire.Retirer(Crochet);
        Inventaire.Retirer(Colle);          // le pot de colle est vidé : il se brise
        Inventaire.Ajouter(Resultat, couleur);
        SonsProcedural.Jouer3D(Son.Clic, transform.position, 0.8f);
        SonsProcedural.Jouer2D(Son.CleCasse, 0.5f);
        Inventaire.Message("Tu colles le crochet au bout du manche. Le pot de colle se brise.");
    }
}
