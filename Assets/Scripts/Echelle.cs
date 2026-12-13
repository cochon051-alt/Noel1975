using UnityEngine;

/// <summary>
/// Échelle de la pièce secrète : E pour monter ou descendre (téléportation entre les deux points).
/// </summary>
public class Echelle : MonoBehaviour, IInteractable
{
    public Vector3 haut;
    public Vector3 bas;

    static float dernierePassage = -10f;

    void Awake()
    {
        // La zone au-dessus du trou : E pour redescendre (plus de descente automatique en approchant du bord)
        if (name == "Echelle_grenier_haut")
        {
            var c = GetComponent<BoxCollider>();
            if (c != null)
            {
                c.isTrigger = true;
                // une colonne haute au-dessus du trou : le curseur la touche même en regardant droit devant soi
                c.center = new Vector3(0f, 0.5f, 0f);
                c.size = new Vector3(1.3f, 2.2f, 1.3f);
            }
        }
    }

    public void Interagir()
    {
        var j = GameObject.Find("Joueur");
        if (j == null) return;
        var cc = j.GetComponent<CharacterController>();
        Vector3 dest = j.transform.position.y > (haut.y + bas.y) * 0.5f ? bas : haut;
        if (cc != null) cc.enabled = false;
        j.transform.position = dest;
        if (cc != null) cc.enabled = true;
        dernierePassage = Time.time;
        SonsProcedural.Jouer3D(Son.Echelle, dest, 0.5f);
    }
}
