using UnityEngine;

/// <summary>
/// Trappe cachée : placer ce script sur le pivot (la charnière, axe Z).
/// Elle reste bloquée tant que les tonneaux qui la recouvrent n'ont pas été déplacés (voir Deplacable).
/// </summary>
public class Trappe : MonoBehaviour, IInteractable
{
    public float angleOuverture = 100f;
    public float vitesse = 120f;
    public bool ouverte;
    public bool bloquee = true;

    Quaternion ferme;
    float courant;

    void Awake()
    {
        ferme = transform.localRotation;
    }

    public void Debloquer()
    {
        bloquee = false;
    }

    // Les tonneaux sont remis en place : la trappe se referme et se bloque
    public void Bloquer()
    {
        if (ouverte) SonsProcedural.Jouer3D(Son.TrappeFerme, transform.position, 0.6f);
        bloquee = true;
        ouverte = false;
    }

    public void Interagir()
    {
        if (bloquee) return;
        ouverte = !ouverte;
        SonsProcedural.Jouer3D(ouverte ? Son.TrappeOuvre : Son.TrappeFerme, transform.position, 0.6f);
    }

    void Update()
    {
        float cible = ouverte ? angleOuverture : 0f;
        courant = Mathf.MoveTowards(courant, cible, vitesse * Time.deltaTime);
        transform.localRotation = ferme * Quaternion.Euler(0f, 0f, courant);
    }
}
