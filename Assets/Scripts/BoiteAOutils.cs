using UnityEngine;

/// <summary>
/// Boîte à outils posée sur l'établi de l'arrière-cuisine. Fermée à clé : il faut le trousseau de clés (trouvé dans la table de nuit de Piotrov).
/// E : ouvrir (avec le trousseau la première fois) / fermer. Dedans : la scie (voir ScieDansBoite).
/// Placé par le menu « Maison > 6. Énigmes » sur l'objet « Enigme_boite_a_outils ».
/// </summary>
public class BoiteAOutils : MonoBehaviour, IInteractable, IEtiquette
{
    public Transform couvercle;              // pivot de la charnière (le couvercle tourne autour de l'axe Z)
    public Collider[] collidersFerme;        // le dessus de la boîte : actif seulement quand elle est fermée
    public ScieDansBoite scie;
    public bool verrouillee = true;
    public bool ouverte;
    public string cleRequise = "Trousseau de clés";
    public float angle = 112f;
    public float duree = 0.55f;

    Quaternion ferme = Quaternion.identity;
    float t;

    void Awake()
    {
        if (couvercle != null) ferme = couvercle.localRotation;
        t = ouverte ? 1f : 0f;
        if (couvercle != null) couvercle.localRotation = ferme * Quaternion.Euler(0f, 0f, angle * t);
        Appliquer();
    }

    public void Interagir()
    {
        if (verrouillee)
        {
            if (Inventaire.Contient(cleRequise))
            {
                verrouillee = false;
                // la clé se casse dans la serrure : le trousseau disparaît de l'inventaire
                SonsProcedural.Jouer3D(Son.Clic, transform.position, 0.8f);
                Inventaire.CasserCle(cleRequise, "Le trousseau ouvre la boîte à outils.");
                Definir(true);
            }
            else
            {
                SonsProcedural.Jouer3D(Son.PorteVerrouillee, transform.position, 0.4f);
                Inventaire.Message("La boîte à outils est fermée à clé.");
            }
            return;
        }
        Definir(!ouverte);
    }

    public string Etiquette
    {
        get { return ouverte ? "E - fermer" : "E - ouvrir"; }
    }

    void Definir(bool o)
    {
        ouverte = o;
        Appliquer();
        SonsProcedural.Jouer3D(o ? Son.PorteOuvre : Son.PorteFerme, transform.position, 0.3f);
    }

    void Appliquer()
    {
        if (collidersFerme != null)
            foreach (var c in collidersFerme) if (c != null) c.enabled = !ouverte;
        if (scie != null) scie.Activer(ouverte);
    }

    void Update()
    {
        float cible = ouverte ? 1f : 0f;
        if (Mathf.Approximately(t, cible)) return;
        t = Mathf.MoveTowards(t, cible, Time.deltaTime / Mathf.Max(0.05f, duree));
        if (couvercle != null)
            couvercle.localRotation = ferme * Quaternion.Euler(0f, 0f, angle * Mathf.SmoothStep(0f, 1f, t));
    }
}
