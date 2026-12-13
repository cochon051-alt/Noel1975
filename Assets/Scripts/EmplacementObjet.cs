using UnityEngine;

/// <summary>
/// Endroit de base d'un objet ramassable : quand on a l'objet sur soi et qu'on vise cet endroit (vide), E le repose.
/// Placé par le menu « Maison > 6. Énigmes » (trousseau dans le tiroir, clé sous la planche, colle sur la table, tournevis près de la tête de cerf…).
/// DÉSACTIVÉ pour la suite de l'histoire : un objet ramassé ne peut plus être reposé (Piotrov ne doit pas remarquer qu'il manque quelque chose).
/// Pour réactiver la remise en place : EmplacementObjet.RemiseEnPlace = true (ici, ou depuis un autre script au démarrage).
/// </summary>
public class EmplacementObjet : MonoBehaviour, IInteractable, IEtiquette
{
    public string nomObjet = "";             // nom dans l'inventaire
    public GameObject objet;                 // l'objet ramassable (réactivé quand on le repose)
    public TeteDeCerf tete;                  // optionnel : actif seulement quand cette tête est par terre
    public PlancheMobile planche;            // optionnel : actif seulement quand cette planche est soulevée

    public static bool RemiseEnPlace = false;

    Collider col;

    void Awake()
    {
        col = GetComponent<Collider>();
    }

    void Update()
    {
        if (col == null || objet == null) return;
        bool actif = RemiseEnPlace && !objet.activeSelf && Inventaire.Contient(nomObjet)
                     && (tete == null || tete.AuSol) && (planche == null || planche.deplacee);
        if (col.enabled != actif) col.enabled = actif;      // invisible pour le curseur tant qu'il n'y a rien à reposer
    }

    public void Interagir()
    {
        if (!RemiseEnPlace || objet == null || objet.activeSelf || !Inventaire.Contient(nomObjet)) return;
        Inventaire.Retirer(nomObjet);
        objet.SetActive(true);
        SonsProcedural.Jouer3D(Son.Clic, transform.position, 0.7f);
        Inventaire.Message(Langue.T("Reposé :") + " " + Langue.T(nomObjet));
    }

    public string Etiquette
    {
        get { return Langue.T("E - reposer") + " " + Langue.T(nomObjet); }
    }
}
