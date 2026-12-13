using UnityEngine;

/// <summary>
/// La scie dans la boîte à outils. Boîte ouverte : E prend la scie ; sans la scie dans la boîte, E la range si on l'a sur soi
/// (règle n°4 du carnet de maman : tout remettre en place), sinon E ferme la boîte.
/// La remise en place est désactivée (EmplacementObjet.RemiseEnPlace = false) : une fois prise, la scie reste sur soi.
/// </summary>
public class ScieDansBoite : MonoBehaviour, IInteractable, IEtiquette
{
    public BoiteAOutils boite;
    public GameObject visuel;                // la scie posée dans la boîte
    public bool presente = true;
    public Color couleur = new Color(0.62f, 0.62f, 0.66f);

    public static bool ScieEnPlace = true;   // à utiliser plus tard dans l'histoire

    Collider col;

    void Awake()
    {
        col = GetComponent<Collider>();
        ScieEnPlace = presente;
        if (visuel != null) visuel.SetActive(presente);
        if (col != null) col.enabled = boite != null && boite.ouverte;
    }

    public void Activer(bool actif)
    {
        if (col == null) col = GetComponent<Collider>();
        if (col != null) col.enabled = actif;
    }

    public void Interagir()
    {
        if (presente)
        {
            if (Inventaire.Ajouter("Scie", couleur))
            {
                presente = false;
                ScieEnPlace = false;
                if (visuel != null) visuel.SetActive(false);
                Inventaire.Message(Langue.T("Ramassé :") + " " + Langue.T("Scie"));
                SonsProcedural.Jouer2D(Son.Ramasse, 0.8f);
            }
        }
        else if (EmplacementObjet.RemiseEnPlace && Inventaire.Contient("Scie"))
        {
            Inventaire.Retirer("Scie");
            presente = true;
            ScieEnPlace = true;
            if (visuel != null) visuel.SetActive(true);
            Inventaire.Message("Scie rangée dans la boîte à outils.");
            SonsProcedural.Jouer3D(Son.Clic, transform.position, 0.7f);
        }
        else if (boite != null)
        {
            boite.Interagir();                // rien à faire ici : on referme la boîte
        }
    }

    public string Etiquette
    {
        get
        {
            if (presente) return "E - prendre la scie";
            if (EmplacementObjet.RemiseEnPlace && Inventaire.Contient("Scie")) return "E - ranger la scie";
            return "E - fermer";
        }
    }
}
