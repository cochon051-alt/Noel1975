using UnityEngine;

/// <summary>
/// Inventaire du joueur : 4 emplacements. L'état est statique : il est conservé quand on passe de la scène Moscou à la scène Maison.
/// </summary>
public static class Inventaire
{
    public const int Taille = 8;
    public static readonly string[] noms = new string[Taille];
    public static readonly Color[] couleurs = new Color[Taille];
    public static int selection = -1;
    public static string message = "";
    public static float messageFin;

    public static bool Ajouter(string nom, Color couleur)
    {
        for (int i = 0; i < Taille; i++)
        {
            if (string.IsNullOrEmpty(noms[i]))
            {
                noms[i] = nom;
                couleurs[i] = couleur;
                return true;
            }
        }
        Message("Inventaire plein");
        return false;
    }

    public static bool Contient(string nom)
    {
        for (int i = 0; i < Taille; i++)
            if (noms[i] == nom) return true;
        return false;
    }

    public static void Retirer(string nom)
    {
        for (int i = 0; i < Taille; i++)
            if (noms[i] == nom) { noms[i] = null; if (selection == i) selection = -1; return; }
    }

    /// <summary>
    /// La clé qui vient de servir se casse dans la serrure : elle disparaît de l'inventaire (une case se libère).
    /// messageAvant : ce qui vient de se passer (« Tu déverrouilles la porte. »), affiché avec « La clé s'est cassée. ».
    /// </summary>
    public static void CasserCle(string nom, string messageAvant = null)
    {
        Retirer(nom);
        Succes.Debloquer("cle_cassee");
        SonsProcedural.Jouer2D(Son.CleCasse, 0.8f);
        string t = Langue.T("La clé s'est cassée.");
        if (!string.IsNullOrEmpty(messageAvant)) t = Langue.T(messageAvant) + " " + t;
        message = t;
        messageFin = Time.time + 3.5f;
    }

    public static void Vider()
    {
        for (int i = 0; i < Taille; i++) noms[i] = null;
        selection = -1;
        message = "";
    }

    public static void Message(string texte)
    {
        message = Langue.T(texte);   // traduit si le texte est dans le tableau de Langue.cs
        messageFin = Time.time + 2.5f;
    }
}
