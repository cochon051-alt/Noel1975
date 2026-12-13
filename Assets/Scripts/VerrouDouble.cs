using UnityEngine;

/// <summary>Porte interdite : elle ne se déverrouille que lorsque le code ET le cadenas sont ouverts.</summary>
public class VerrouDouble : MonoBehaviour
{
    public Porte porte;
    public bool codeOk;
    public bool cadenasOk;

    public void ValiderCode() { codeOk = true; Verifier("Le code est bon. Il reste le cadenas."); }
    public void OuvrirCadenas() { cadenasOk = true; Verifier("Le cadenas s'ouvre. Il reste le code."); }

    void Verifier(string reste)
    {
        if (codeOk && cadenasOk)
        {
            if (porte != null) porte.verrouillee = false;
            Inventaire.Message("La porte est déverrouillée.");
        }
        else Inventaire.Message(reste);
    }
}
