using UnityEngine;

/// <summary>
/// Boîtier électrique fixé sur le mur extérieur, derrière la maison (côté ouest). La porte est maintenue fermée par 4 vis (VisBoitier) :
/// il faut le pied de biche pour les arracher, puis E ouvre / ferme la porte. Dedans : 2 emplacements de fusibles (EmplacementFusible).
/// Une fois les 2 fusibles en place, on pose la radio (EmplacementRadio) à côté du boîtier : elle capte la centrale électrique et le courant revient.
/// Placé par le menu « Maison > 6. Énigmes » sur l'objet « Enigme_boitier_electrique ».
/// </summary>
public class BoitierElectrique : MonoBehaviour, IInteractable, IEtiquette
{
    public Transform porte;                  // pivot de la charnière (la porte tourne autour de l'axe Y)
    public VisBoitier[] vis;
    public EmplacementFusible[] fusibles;
    public bool ouverte;
    public float angle = -100f;
    public float duree = 0.5f;
    public bool fusibleDepart = true;        // le premier fusible est déjà en place au début du jeu : il manque le second (celui du cadran, au grenier)

    public static BoitierElectrique Instance;

    /// <summary>Nombre de fusibles en place (0 à 2), pour la suite de l'histoire.</summary>
    public int FusiblesPlaces
    {
        get
        {
            int n = 0;
            if (fusibles != null) foreach (var f in fusibles) if (f != null && f.rempli) n++;
            return n;
        }
    }

    public int VisEnPlace
    {
        get
        {
            int n = 0;
            if (vis != null) foreach (var v in vis) if (v != null && v.enPlace) n++;
            return n;
        }
    }

    public static int Fusibles { get { return Instance != null ? Instance.FusiblesPlaces : 0; } }
    public static bool Complet { get { return Fusibles >= 2; } }

    /// <summary>Vrai quand la radio est posée à côté du boîtier (fusibles en place) : l'électricité est rétablie. À utiliser pour la suite de l'histoire.</summary>
    public static bool CourantRetabli;

    float t;

    void Awake()
    {
        Instance = this;
        CourantRetabli = false;
        if (fusibleDepart && fusibles != null && fusibles.Length > 0 && fusibles[0] != null && FusiblesPlaces == 0) fusibles[0].Definir(true);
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
                Inventaire.Message("Le boîtier est fermé par des vis.");
                return;
            }
            ouverte = true;
        }
        else ouverte = false;
        SonsProcedural.Jouer3D(ouverte ? Son.PorteOuvre : Son.PorteFerme, transform.position, 0.4f);
    }

    public string Etiquette
    {
        get { return ouverte ? "E - fermer" : "E - ouvrir"; }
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
