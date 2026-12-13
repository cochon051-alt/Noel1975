using UnityEngine;

/// <summary>
/// Cachette (armoire à lattes) : E pour entrer, E pour sortir.
/// Pendant qu'il est caché, le joueur ne peut que regarder autour de lui (voir SimpleFPS).
/// Placer ce script sur l'objet qui porte le collider de la porte de l'armoire.
/// </summary>
public class Cachette : MonoBehaviour, IInteractable
{
    public Transform interieur;   // position et direction du regard à l'intérieur
    public Transform sortie;      // position quand on sort
    public bool occupee;

    SimpleFPS joueur;
    CharacterController cc;

    public void Interagir()
    {
        if (joueur == null)
        {
            var j = GameObject.Find("Joueur");
            if (j == null) return;
            joueur = j.GetComponent<SimpleFPS>();
            cc = j.GetComponent<CharacterController>();
            if (joueur == null || cc == null) return;
        }

        occupee = !occupee;
        SonsProcedural.Jouer3D(Son.CachettePorte, transform.position, 0.5f);
        Transform cible = occupee ? interieur : sortie;
        cc.enabled = false;
        joueur.transform.position = cible.position + new Vector3(0f, 0.05f, 0f);
        joueur.transform.rotation = Quaternion.Euler(0f, cible.eulerAngles.y, 0f);
        cc.enabled = true;
        joueur.cache = occupee;
        joueur.sortieCachette = occupee ? this : null;
    }
}
