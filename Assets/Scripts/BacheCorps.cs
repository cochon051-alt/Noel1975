using UnityEngine;

/// <summary>La bâche de la pièce interdite. « Decouvert » pourra servir à déclencher la fin (appeler la police).</summary>
public class BacheCorps : MonoBehaviour, IInteractable, IEtiquette
{
    public static bool Decouvert;

    public string Etiquette { get { return "E - soulever la bâche"; } }

    void Awake() { Decouvert = false; }

    public void Interagir()
    {
        Decouvert = true;
        Inventaire.Message("Un corps... C'est le géomètre disparu. Il faut appeler la police.");
        Inventaire.messageFin = Time.time + 5f;
    }
}
