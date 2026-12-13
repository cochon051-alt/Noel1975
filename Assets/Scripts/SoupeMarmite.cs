using UnityEngine;

/// <summary>La marmite de Piotrov : verser la mort-aux-rats, puis mélanger avec la cuillère en bois.</summary>
public class SoupeMarmite : MonoBehaviour, IInteractable, IEtiquette
{
    public GameObject soupe, poudre;     // visuels (cachés au départ)
    static SoupeMarmite instance;
    bool pleine, poison, melangee;

    public static bool Pleine { get { return instance != null && instance.pleine; } }
    public static bool Poison { get { return instance != null && instance.poison; } }
    public static bool Melangee { get { return instance != null && instance.melangee; } }
    public static bool PiotrovDevant;    // il cuisine : on ne peut pas toucher à la marmite

    void Awake() { instance = this; PiotrovDevant = false; Afficher(); }

    public static void Remplir() { if (instance != null) { instance.pleine = true; instance.Afficher(); } }
    public static void Vider() { if (instance != null) { instance.pleine = instance.poison = instance.melangee = false; instance.Afficher(); } }

    void Afficher()
    {
        if (soupe != null) soupe.SetActive(pleine);
        if (poudre != null) poudre.SetActive(poison && !melangee);
    }

    public string Etiquette
    {
        get { return !pleine ? "E - regarder la marmite" : !poison ? "E - verser dans la soupe" : !melangee ? "E - mélanger" : "E - regarder la marmite"; }
    }

    public void Interagir()
    {
        if (PiotrovDevant) { Inventaire.Message("Pas pendant que Piotrov cuisine."); return; }
        if (!pleine) { Inventaire.Message("La marmite est vide."); return; }
        if (!poison)
        {
            if (!Inventaire.Contient("Mort-aux-rats")) { Inventaire.Message("La soupe de Piotrov. Il reviendra la manger."); return; }
            Inventaire.Retirer("Mort-aux-rats");
            poison = true;
            Inventaire.Message("Tu verses la mort-aux-rats. Il faut mélanger.");
        }
        else if (!melangee)
        {
            if (!Inventaire.Contient("Cuillère en bois")) { Inventaire.Message("La poudre flotte. Il me faut la cuillère en bois."); return; }
            Inventaire.Retirer("Cuillère en bois");
            melangee = true;
            SonsProcedural.Jouer3D(Son.Raclement, transform.position, 0.3f);
            Inventaire.Message("Tu mélanges. On ne voit plus rien.");
        }
        else Inventaire.Message("On ne voit plus rien.");
        Afficher();
    }
}
