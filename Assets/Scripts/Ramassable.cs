using UnityEngine;

/// <summary>
/// Objet que le joueur ramasse avec E : il entre dans l'inventaire (8 emplacements) et disparaît de la scène.
/// Pour ajouter un objet ramassable : mettre ce script sur un objet qui a un collider, et renseigner le nom et la couleur.
/// « indice » : petit texte affiché en même temps que le message de ramassage (ex. la touche à utiliser).
/// </summary>
public class Ramassable : MonoBehaviour, IInteractable
{
    public string nom = "Objet";
    public Color couleur = Color.gray;
    public string indice = "";

    public void Interagir()
    {
        if (Inventaire.Ajouter(nom, couleur))
        {
            Inventaire.Message(Langue.T("Ramassé :") + " " + Langue.T(nom) + (string.IsNullOrEmpty(indice) ? "" : "   (" + Langue.T(indice) + ")"));
            SonsProcedural.Jouer2D(Son.Ramasse, 0.8f);
            gameObject.SetActive(false);
            // Un seul manche en bois à prendre dans le bac : les autres disparaissent avec lui (il en faut un seul pour le bâton)
            if (nom == "Manche en bois")
                foreach (var r in Object.FindObjectsByType<Ramassable>(FindObjectsSortMode.None))
                    if (r != this && r.nom == nom) r.gameObject.SetActive(false);
        }
    }
}
