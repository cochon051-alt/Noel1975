using UnityEngine;

/// <summary>
/// Le cadran en verre du grenier : un fusible est caché derrière sa vitre.
/// 1. E avec le « Coupe-verre » : le verre est découpé et se range dans l'inventaire (« Verre du cadran »).
/// 2. E : on prend le fusible (objet « Fusible », pour le boîtier électrique derrière la maison).
/// 3. E avec le verre : on le remet en place, avec le message « Attention, c'est fragile. » (pour que Piotrov ne remarque rien).
/// Placé par le menu « Maison > 6d. Fusible, cadran en verre et coupe-verre (grenier) ».
/// </summary>
public class CadranFusible : MonoBehaviour, IInteractable, IEtiquette
{
    public const string Cutter = "Coupe-verre";
    public const string Verre = "Verre du cadran";
    public const string Fusible = "Fusible";

    public GameObject vitre;             // le verre du cadran (visible tant qu'il est en place)
    public GameObject fusibleVisuel;     // le fusible, visible à l'intérieur tant qu'on ne l'a pas pris
    public bool vitreEnPlace = true;
    public bool fusiblePresent = true;
    public Color couleurFusible = new Color(0.93f, 0.9f, 0.8f);
    public Color couleurVerre = new Color(0.7f, 0.85f, 0.9f);

    void Awake()
    {
        Appliquer();
    }

    void Appliquer()
    {
        if (vitre != null) vitre.SetActive(vitreEnPlace);
        if (fusibleVisuel != null) fusibleVisuel.SetActive(fusiblePresent);
    }

    public void Interagir()
    {
        if (vitreEnPlace)
        {
            if (!Inventaire.Contient(Cutter))
            {
                SonsProcedural.Jouer3D(Son.Clic, transform.position, 0.4f);
                Inventaire.Message("Le cadran est protégé par un verre. Il faudrait le découper.");
                return;
            }
            Inventaire.Retirer(Cutter);                                  // le coupe-verre se casse : sa place sert au verre découpé
            Inventaire.Ajouter(Verre, couleurVerre);
            vitreEnPlace = false;
            Appliquer();
            SonsProcedural.Jouer3D(Son.Raclement, transform.position, 0.5f);
            SonsProcedural.Jouer2D(Son.CleCasse, 0.5f);
            Inventaire.Message("Tu découpes le verre du cadran. Le coupe-verre se casse.");
            return;
        }
        if (fusiblePresent)
        {
            if (!Inventaire.Ajouter(Fusible, couleurFusible)) return;
            fusiblePresent = false;
            Appliquer();
            SonsProcedural.Jouer2D(Son.Ramasse, 0.8f);
            Inventaire.Message("Tu prends le fusible.");
            return;
        }
        if (Inventaire.Contient(Verre))
        {
            Inventaire.Retirer(Verre);
            vitreEnPlace = true;
            Appliquer();
            SonsProcedural.Jouer3D(Son.Clic, transform.position, 0.6f);
            Inventaire.Message("Tu remets le verre en place. Attention, c'est fragile.");
            return;
        }
        Inventaire.Message("Le cadran est vide.");
    }

    public string Etiquette
    {
        get
        {
            if (vitreEnPlace) return Inventaire.Contient(Cutter) ? "E - découper le verre" : "E - examiner le cadran";
            if (fusiblePresent) return "E - prendre le fusible";
            return Inventaire.Contient(Verre) ? "E - remettre le verre" : "E - examiner le cadran";
        }
    }
}
