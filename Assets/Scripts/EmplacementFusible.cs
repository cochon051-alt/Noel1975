using UnityEngine;

/// <summary>
/// Un emplacement de fusible dans le boîtier électrique : E place un fusible (objet « Fusible » de l'inventaire) ou le reprend.
/// Pour que ça se voie : le fusible en place est plus gros et avance devant le porte-fusible, et un voyant sous le porte-fusible
/// passe du rouge (vide) au vert (fusible en place). Le voyant est créé tout seul au lancement s'il n'existe pas (enfant « Voyant »).
/// </summary>
public class EmplacementFusible : MonoBehaviour, IInteractable, IEtiquette
{
    public GameObject fusibleVisuel;
    public bool rempli;
    public Color couleurFusible = new Color(0.93f, 0.9f, 0.8f);
    public Renderer voyant;
    public Color couleurVoyantVide = new Color(0.85f, 0.1f, 0.08f);
    public Color couleurVoyantPlein = new Color(0.15f, 0.85f, 0.25f);

    Vector3 posBase, echelleBase;
    bool baseNotee;

    void Awake()
    {
        if (fusibleVisuel != null)
        {
            posBase = fusibleVisuel.transform.localPosition;
            echelleBase = fusibleVisuel.transform.localScale;
            baseNotee = true;
        }
        CreerVoyant();
        Appliquer();
    }

    // Le voyant : une petite sphère sous le porte-fusible, du matériau d'un des capuchons de laiton (même shader que le boîtier)
    void CreerVoyant()
    {
        if (voyant == null)
        {
            var t = transform.Find("Voyant");
            if (t != null) voyant = t.GetComponent<Renderer>();
        }
        if (voyant != null) return;
        Renderer modele = fusibleVisuel != null ? fusibleVisuel.GetComponentInChildren<Renderer>(true) : null;
        if (modele == null) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(go.GetComponent<Collider>());
        go.name = "Voyant";
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, -0.135f, 0.012f);
        go.transform.localScale = Vector3.one * 0.026f;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = new Material(modele.sharedMaterial);
        voyant = r;
    }

    void Appliquer()
    {
        if (fusibleVisuel != null)
        {
            fusibleVisuel.SetActive(rempli);
            if (baseNotee)
            {
                // en place : plus gros et avancé de 3 cm devant le porte-fusible, pour qu'on voie la différence
                fusibleVisuel.transform.localPosition = posBase + (rempli ? new Vector3(0f, 0f, 0.03f) : Vector3.zero);
                fusibleVisuel.transform.localScale = echelleBase * (rempli ? 1.5f : 1f);
            }
        }
        if (voyant != null)
        {
            Color c = rempli ? couleurVoyantPlein : couleurVoyantVide;
            var m = voyant.material;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.6f);
        }
    }

    /// <summary>Pose ou retire le fusible sans passer par l'inventaire (fusible déjà en place au début du jeu).</summary>
    public void Definir(bool plein)
    {
        rempli = plein;
        Appliquer();
    }

    public void Interagir()
    {
        if (!rempli)
        {
            if (!Inventaire.Contient("Fusible")) { Inventaire.Message("Il manque un fusible."); return; }
            Inventaire.Retirer("Fusible");
            Definir(true);
            SonsProcedural.Jouer3D(Son.Clic, transform.position, 0.8f);
            Inventaire.Message("Fusible placé.");
        }
        else if (Inventaire.Ajouter("Fusible", couleurFusible))
        {
            Definir(false);
            SonsProcedural.Jouer3D(Son.Clic, transform.position, 0.8f);
            Inventaire.Message("Fusible retiré.");
        }
    }

    public string Etiquette
    {
        get { return rempli ? "E - retirer le fusible" : "E - placer un fusible"; }
    }
}
