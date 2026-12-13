using UnityEngine;

/// <summary>
/// Le miroir de la salle de bain est en fait la porte d'une petite armoire : il est maintenu au mur par 4 vis (VisMiroir).
/// Avec le tournevis on retire les vis, puis E ouvre / ferme le miroir (il pivote sur sa charnière, comme une porte d'armoire).
/// Dedans : une clé (la clé de la salle des outils, sous le grenier).
/// Placé par le menu « Maison > 6. Énigmes » sur l'objet « Enigme_miroir_armoire ».
/// </summary>
public class MiroirArmoire : MonoBehaviour, IInteractable, IEtiquette
{
    public Transform porte;                  // pivot de la charnière (le miroir et les vis y sont rangés)
    public VisMiroir[] vis;
    public bool ouverte;
    public float angle = -105f;              // le miroir s'ouvre vers la pièce
    public float duree = 0.6f;

    // Pour le menu Énigmes (éditeur) : remettre le miroir d'origine quand on relance le menu
    public Transform glace;
    public Transform parentOrigine;
    public Vector3 positionOrigine;

    float t;
    bool revele;

    public int VisEnPlace
    {
        get
        {
            int n = 0;
            if (vis != null) foreach (var v in vis) if (v != null && v.enPlace) n++;
            return n;
        }
    }

    void Awake()
    {
        t = ouverte ? 1f : 0f;
        Poser();
    }

    public void Interagir()
    {
        if (!ouverte)
        {
            if (VisEnPlace > 0)
            {
                SonsProcedural.Jouer3D(Son.PorteVerrouillee, transform.position, 0.4f);
                Inventaire.Message("Le miroir est vissé au mur.");
                return;
            }
            ouverte = true;
            if (!revele)
            {
                revele = true;
                Succes.Debloquer("miroir");
                Inventaire.Message("Une clé était cachée derrière le miroir.");
            }
        }
        else ouverte = false;
        SonsProcedural.Jouer3D(ouverte ? Son.PorteOuvre : Son.PorteFerme, transform.position, 0.35f);
    }

    public string Etiquette
    {
        get { return ouverte ? "E - fermer le miroir" : "E - ouvrir le miroir"; }
    }

    void Poser()
    {
        if (porte != null)
            porte.localRotation = Quaternion.Euler(0f, angle * Mathf.SmoothStep(0f, 1f, t), 0f);
    }

    void Update()
    {
        float cible = ouverte ? 1f : 0f;
        if (Mathf.Approximately(t, cible)) return;
        t = Mathf.MoveTowards(t, cible, Time.deltaTime / Mathf.Max(0.05f, duree));
        Poser();
    }
}
