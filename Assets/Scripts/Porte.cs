using UnityEngine;

/// <summary>
/// Porte à charnière : placer ce script sur le pivot (la charnière).
/// Le joueur l'ouvre / la ferme avec E (voir SimpleFPS). Elle grince à l'ouverture et claque en se fermant.
/// </summary>
public class Porte : MonoBehaviour, IInteractable
{
    public float angleOuverture = 95f;   // signe = sens d'ouverture
    public float vitesse = 180f;         // degrés par seconde
    public bool ouverte;
    public bool deverrouilleParCle;     // vrai une fois la porte déverrouillée avec sa clé : elle ne se reverrouille plus
    public bool verrouillee;             // pour brancher plus tard une énigme / clé
    public string messageVerrouille = "C'est verrouillé.";   // texte affiché quand on essaie d'ouvrir une porte verrouillée
    public string cleRequise = "";                            // nom (dans l'inventaire) de l'objet qui déverrouille la porte ; vide = pas de clé prévue
    public string messageDeverrouille = "Tu déverrouilles la porte.";
    public bool consommerCle = true;                          // vrai (par défaut) : la clé se casse et disparaît de l'inventaire quand elle sert ; faux : on la garde

    Quaternion ferme;
    float courant;
    bool fermeture;                      // la porte est en train de se refermer (le claquement arrive à la fin)

    void Awake()
    {
        ferme = transform.localRotation;
    }

    public void Interagir()
    {
        Basculer();
    }

    /// <summary>Referme la porte (elle claque) puis la verrouille à clé.</summary>
    public void FermerEtVerrouiller()
    {
        if (deverrouilleParCle)       // la clé a servi : la porte ne peut plus être fermée à clé (Piotrov non plus)
        {
            if (ouverte) { ouverte = false; fermeture = true; }
            return;
        }
        if (ouverte)
        {
            ouverte = false;
            fermeture = true;
        }
        verrouillee = true;
    }

    /// <summary>Ouverture par un personnage (Piotrov) : il a la clé, donc ça marche même si la porte est verrouillée.</summary>
    public void OuvrirPourPNJ()
    {
        if (ouverte) return;
        ouverte = true;
        fermeture = false;
        SonsProcedural.Jouer3D(Son.PorteOuvre, transform.position, 0.5f);
    }

    /// <summary>Fermeture par un personnage (la porte claque en se refermant).</summary>
    public void FermerPourPNJ()
    {
        if (!ouverte) return;
        ouverte = false;
        fermeture = true;
    }

    public void Basculer()
    {
        if (verrouillee)
        {
            // La bonne clé est dans l'inventaire : la porte se déverrouille (la clé est utilisée) et s'ouvre
            if (!string.IsNullOrEmpty(cleRequise) && Inventaire.Contient(cleRequise))
            {
                verrouillee = false;
                deverrouilleParCle = true;
                SonsProcedural.Jouer3D(Son.Clic, transform.position, 0.8f);
                // Les clés se cassent toutes, même si la porte est restée réglée sur « garder la clé » (ancienne scène) : on ne peut plus les reposer
                if (consommerCle || !EmplacementObjet.RemiseEnPlace) Inventaire.CasserCle(cleRequise, messageDeverrouille);   // la clé se casse dans la serrure
                else Inventaire.Message(messageDeverrouille);
                if (cleRequise == "Clé de la salle des outils") Succes.Debloquer("outils");
                else if (cleRequise == "Clé de l'atelier") Succes.Debloquer("atelier");
                else if (cleRequise == "Clé de la porte d'entrée") Succes.Debloquer("entree");
            }
            else
            {
                SonsProcedural.Jouer3D(Son.PorteVerrouillee, transform.position, 0.5f);
                Inventaire.Message(messageVerrouille);
                return;
            }
        }
        ouverte = !ouverte;
        if (ouverte)
        {
            fermeture = false;
            SonsProcedural.Jouer3D(Son.PorteOuvre, transform.position, 0.5f);
        }
        else
        {
            fermeture = true;
        }
    }

    void Update()
    {
        float cible = ouverte ? angleOuverture : 0f;
        courant = Mathf.MoveTowards(courant, cible, vitesse * Time.deltaTime);
        transform.localRotation = ferme * Quaternion.Euler(0f, courant, 0f);

        if (fermeture && !ouverte && Mathf.Abs(courant) < 0.01f)
        {
            fermeture = false;
            SonsProcedural.Jouer3D(Son.PorteFerme, transform.position, 0.6f);
        }
    }
}
