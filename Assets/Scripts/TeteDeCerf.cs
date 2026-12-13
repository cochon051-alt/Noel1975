using UnityEngine;

/// <summary>
/// Trophée de cerf de la galerie de chasse. Avec la scie sur soi : E scie la tête (elle tombe par terre et son contenu en sort).
/// Avec de la colle sur soi : E recolle la tête au mur (tout remettre en place, règle n°4 du carnet).
/// Placé par le menu « Maison > 6. Énigmes » sur chaque « Trophee_galerie » (la tête devient un objet « Tete_cerf » enfant du trophée).
/// </summary>
public class TeteDeCerf : MonoBehaviour, IInteractable, IEtiquette
{
    public Transform tete;                   // l'objet « Tete_cerf » (bois, museau, oreilles…) ; accroché au mur au départ
    public Vector3 posSol;                   // position (monde) de la tête une fois sciée
    public Vector3 eulerSol;                 // rotation (monde) de la tête une fois sciée
    public GameObject contenu;               // papier ou tournevis qui tombe de la tête (peut être vide)
    public float dureeScie = 2.4f;
    public float dureeChute = 0.5f;

    public bool AuSol { get { return etat == Etat.Sciee; } }       // la tête est par terre (arrivée)
    public bool Sciee { get { return etat == Etat.Sciee || etat == Etat.Chute || etat == Etat.Sciage; } }

    enum Etat { Accrochee, Sciage, Chute, Sciee, Retour }
    Etat etat = Etat.Accrochee;
    Vector3 posMur;
    Quaternion rotMur, rotSol;
    float t;
    bool contenuActifMemoire = true;         // le contenu est encore là (faux une fois ramassé)
    BoxCollider zone;
    Collider colSol;

    void Awake()
    {
        zone = GetComponent<BoxCollider>();
        rotSol = Quaternion.Euler(eulerSol);
        if (tete != null)
        {
            posMur = tete.position;
            rotMur = tete.rotation;
            colSol = tete.GetComponent<Collider>();
            if (colSol != null) colSol.enabled = false;
        }
        if (contenu != null) contenu.SetActive(false);
        Zone(true);
    }

    void Zone(bool tetePresente)
    {
        if (zone == null) return;
        if (tetePresente)
        {
            zone.center = new Vector3(0f, 0.2f, 0.28f);
            zone.size = new Vector3(0.5f, 1.0f, 0.6f);
        }
        else
        {
            zone.center = new Vector3(0f, 0f, 0.05f);     // seul l'écusson reste au mur
            zone.size = new Vector3(0.45f, 0.6f, 0.12f);
        }
    }

    public string Etiquette
    {
        get
        {
            if (etat == Etat.Accrochee) return "E - scier la tête";
            if (etat == Etat.Sciee) return "E - recoller la tête";
            return "…";
        }
    }

    public void Interagir()
    {
        if (tete == null) return;
        if (etat == Etat.Accrochee)
        {
            if (!Inventaire.Contient("Scie")) { Inventaire.Message("Il me faudrait une scie."); return; }
            etat = Etat.Sciage;
            t = 0f;
            SonsProcedural.Jouer3D(Son.Scie, transform.position, 0.8f);
            Inventaire.Message("Tu scies la tête du cerf.");
        }
        else if (etat == Etat.Sciee)
        {
            if (!Inventaire.Contient("Colle")) { Inventaire.Message("Il me faudrait de la colle pour la recoller."); return; }
            Recoller();
        }
    }

    void Recoller()
    {
        etat = Etat.Retour;
        t = 0f;
        if (colSol != null) colSol.enabled = false;
        if (contenu != null)
        {
            contenuActifMemoire = contenu.activeSelf;   // si le tournevis a été ramassé, il ne revient pas
            contenu.SetActive(false);
        }
        SonsProcedural.Jouer3D(Son.Clic, transform.position, 0.8f);
        Inventaire.Message("Tête recollée.");
    }

    void Arrivee()
    {
        etat = Etat.Sciee;
        Zone(false);
        if (colSol != null) colSol.enabled = true;
        SonsProcedural.Jouer3D(Son.TrappeFerme, tete.position, 0.5f);
        if (contenu != null)
        {
            contenu.SetActive(contenuActifMemoire);
            if (contenuActifMemoire) Inventaire.Message("Quelque chose est tombé de la tête.");
        }
    }

    void Update()
    {
        if (tete == null) return;
        switch (etat)
        {
            case Etat.Sciage:
                t += Time.deltaTime;
                tete.position = posMur + transform.right * (0.004f * Mathf.Sin(t * 60f));   // la tête vibre pendant qu'on la scie
                if (t >= dureeScie) { tete.position = posMur; etat = Etat.Chute; t = 0f; }
                break;
            case Etat.Chute:
            {
                t += Time.deltaTime / Mathf.Max(0.05f, dureeChute);
                float e = Mathf.Clamp01(t);
                Vector3 p = Vector3.Lerp(posMur, posSol, e);
                p.y = Mathf.Lerp(posMur.y, posSol.y, e * e);
                tete.SetPositionAndRotation(p, Quaternion.Slerp(rotMur, rotSol, e));
                if (e >= 1f) Arrivee();
                break;
            }
            case Etat.Retour:
            {
                t += Time.deltaTime / Mathf.Max(0.05f, dureeChute);
                float f = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                tete.SetPositionAndRotation(Vector3.Lerp(posSol, posMur, f), Quaternion.Slerp(rotSol, rotMur, f));
                if (t >= 1f)
                {
                    tete.SetPositionAndRotation(posMur, rotMur);
                    etat = Etat.Accrochee;
                    Zone(true);
                }
                break;
            }
        }
    }
}
