using UnityEngine;

/// <summary>Cadenas de la porte interdite : il faut la « Clé du cadenas » (elle se casse en l'ouvrant).</summary>
public class CadenasPorte : MonoBehaviour, IInteractable, IEtiquette
{
    public VerrouDouble verrou;
    public string nomCle = "Clé du cadenas";

    public string Etiquette { get { return "E - ouvrir le cadenas"; } }

    public void Interagir()
    {
        if (verrou == null || verrou.cadenasOk) return;
        if (!Inventaire.Contient(nomCle))
        {
            SonsProcedural.Jouer3D(Son.PorteVerrouillee, transform.position, 0.5f);
            Inventaire.Message("Un gros cadenas. Il me faut sa clé.");
            return;
        }
        Inventaire.CasserCle(nomCle);
        verrou.OuvrirCadenas();
        gameObject.SetActive(false);     // le cadenas tombe
    }
}
