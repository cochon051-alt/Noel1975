using UnityEngine;

/// <summary>La voiture de papa : E pour monter (lance la cinématique de départ si on a la valise).</summary>
public class VoitureDepart : MonoBehaviour, IInteractable
{
    public void Interagir()
    {
        if (IntroMoscou.Instance != null) IntroMoscou.Instance.TenterDepart();
    }
}
