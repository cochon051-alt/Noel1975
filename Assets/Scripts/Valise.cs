using UnityEngine;

/// <summary>La valise de Vadim : E pour la prendre. Elle entre dans l'inventaire et disparaît entièrement (toutes ses pièces sont enfants de cet objet).</summary>
public class Valise : MonoBehaviour, IInteractable
{
    public void Interagir()
    {
        if (!Inventaire.Ajouter("Valise", new Color(0.45f, 0.26f, 0.14f))) return;
        Inventaire.Message(Langue.T("Ramassé :") + " " + Langue.T("Valise"));
        SonsProcedural.Jouer2D(Son.Ramasse, 0.8f);
        if (IntroMoscou.Instance != null) IntroMoscou.Instance.PrendreValise();
        gameObject.SetActive(false);
    }
}
