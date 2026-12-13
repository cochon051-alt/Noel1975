using UnityEngine;

/// <summary>
/// Le lit de Vadim (chambre 2, la première pièce à gauche en haut de l'escalier) : E pour y déposer la valise.
/// La valise sort de l'inventaire et apparaît sur le lit. Placé par le générateur sur l'objet « Lit_de_Vadim ».
/// </summary>
public class DepotValise : MonoBehaviour, IInteractable
{
    public static bool ValiseDeposee;   // à utiliser plus tard dans l'histoire

    public GameObject valise;           // la valise posée sur le lit (cachée au départ)

    void Awake()
    {
        ValiseDeposee = false;
        var zone = GetComponent<Collider>();
        if (zone != null) zone.enabled = true;
    }

    public void Interagir()
    {
        if (ValiseDeposee)
        {
            Inventaire.Message("Ma valise est déjà sur mon lit.");
            return;
        }
        if (!Inventaire.Contient("Valise"))
        {
            Inventaire.Message("C'est mon lit pour les vacances.");
            return;
        }
        Inventaire.Retirer("Valise");
        ValiseDeposee = true;
        // la zone du lit englobait la valise ouverte : elle interceptait le curseur avant le carnet
        var zone = GetComponent<Collider>();
        if (zone != null) zone.enabled = false;
        if (valise != null) valise.SetActive(true);
        SonsProcedural.Jouer3D(Son.Ramasse, transform.position, 0.8f);
        Inventaire.Message("Valise posée sur ton lit.");
        // Piotrov attend au salon : il faut d'abord aller le voir (voir PresentationPiotrov)
        ArriveeMaison.Objectif(PresentationPiotrov.Attendue
            ? "Va voir l'oncle Piotrov : il t'attend au salon"
            : "Explore la maison de l'oncle Piotrov");
    }
}
