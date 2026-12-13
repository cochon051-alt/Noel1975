using UnityEngine;

/// <summary>
/// L'étagère à côté du boîtier électrique (derrière la maison) : quand les 2 fusibles sont en place, E avec la « Radio » la pose ici.
/// La radio grésille, capte la centrale électrique, et le courant revient (BoitierElectrique.CourantRetabli, succès « Le courant est revenu »).
/// La radio se trouve dans la pièce de chasse (salle des trophées), sur le bureau. Placé par le menu « Maison > 6e. Pied de biche et radio ».
/// </summary>
public class EmplacementRadio : MonoBehaviour, IInteractable, IEtiquette
{
    public GameObject radioVisuel;       // la radio posée sur l'étagère (cachée tant qu'on ne l'a pas posée)
    public bool posee;

    void Awake()
    {
        if (radioVisuel != null) radioVisuel.SetActive(posee);
        if (posee) { var c = GetComponent<Collider>(); if (c != null) c.enabled = false; }
    }

    public void Interagir()
    {
        if (posee) return;
        if (!Inventaire.Contient("Radio")) { Inventaire.Message("Il faudrait une radio."); return; }
        if (!BoitierElectrique.Complet) { Inventaire.Message("Il faut d'abord remettre les fusibles dans la borne."); return; }
        Inventaire.Retirer("Radio");
        posee = true;
        if (radioVisuel != null) radioVisuel.SetActive(true);
        var col = GetComponent<Collider>();
        if (col != null) col.enabled = false;
        BoitierElectrique.CourantRetabli = true;
        SonsProcedural.Jouer3D(Son.Parasites, transform.position, 0.7f);
        Inventaire.Message("La radio grésille, puis capte la centrale électrique. Le courant revient.");
    }

    public string Etiquette
    {
        get { return posee ? "" : "E - poser la radio"; }
    }
}
