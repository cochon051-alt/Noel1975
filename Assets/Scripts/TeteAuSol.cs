using UnityEngine;

/// <summary>La tête sciée, posée par terre : E fait comme sur l'écusson du mur (la recoller si on a de la colle).</summary>
public class TeteAuSol : MonoBehaviour, IInteractable, IEtiquette
{
    public TeteDeCerf tete;

    public void Interagir()
    {
        if (tete != null) tete.Interagir();
    }

    public string Etiquette
    {
        get { return tete != null ? tete.Etiquette : "E - utiliser"; }
    }
}
