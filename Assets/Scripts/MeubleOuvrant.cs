using UnityEngine;

/// <summary>
/// Porte, tiroir ou abattant de meuble : E pour ouvrir / fermer (voir SimpleFPS).
/// À placer sur le pivot (la charnière) de la porte, ou sur le tiroir lui-même.
///  - PorteVerticale : tourne autour de l'axe Y local (porte d'armoire, de placard, hublot de machine).
///  - Abattant : tourne autour de l'axe X local (porte de four qui s'abaisse).
///  - Tiroir : glisse de « deplacement » (repère du parent).
/// Plusieurs vantaux peuvent être liés (armoire à deux portes) : ils s'ouvrent ensemble.
/// </summary>
public class MeubleOuvrant : MonoBehaviour, IInteractable
{
    public enum Mode { PorteVerticale, Abattant, Tiroir }

    public Mode mode = Mode.PorteVerticale;
    public float angle = 100f;                                   // sens et amplitude (degrés) pour une porte
    public Vector3 deplacement = new Vector3(0f, 0f, 0.4f);      // course du tiroir
    public float duree = 0.5f;                                   // secondes pour s'ouvrir complètement
    public float volume = 0.35f;
    public bool ouvert;
    public MeubleOuvrant[] lies;                                 // autres vantaux qui suivent celui-ci

    Quaternion ferme;
    Vector3 fermePos;
    float t;                       // 0 = fermé, 1 = ouvert
    bool claquementEnAttente;

    void Awake()
    {
        ferme = transform.localRotation;
        fermePos = transform.localPosition;
        t = ouvert ? 1f : 0f;
    }

    public void Interagir()
    {
        Definir(!ouvert, true);
        if (lies != null)
            foreach (var l in lies)
                if (l != null && l != this) l.Definir(ouvert, false);
    }

    public void Definir(bool etat, bool son)
    {
        if (ouvert == etat) return;
        ouvert = etat;
        if (ouvert)
        {
            claquementEnAttente = false;
            if (son) Jouer(mode == Mode.Tiroir ? Son.Raclement : Son.PorteOuvre);
        }
        else
        {
            claquementEnAttente = son;
        }
    }

    void Jouer(Son s)
    {
        SonsProcedural.Jouer3D(s, transform.position, volume);
    }

    void Update()
    {
        float cible = ouvert ? 1f : 0f;
        if (Mathf.Approximately(t, cible)) return;
        t = Mathf.MoveTowards(t, cible, Time.deltaTime / Mathf.Max(0.05f, duree));
        float e = Mathf.SmoothStep(0f, 1f, t);

        switch (mode)
        {
            case Mode.PorteVerticale:
                transform.localRotation = ferme * Quaternion.Euler(0f, angle * e, 0f);
                break;
            case Mode.Abattant:
                transform.localRotation = ferme * Quaternion.Euler(angle * e, 0f, 0f);
                break;
            case Mode.Tiroir:
                transform.localPosition = fermePos + deplacement * e;
                break;
        }

        if (!ouvert && t <= 0.0001f && claquementEnAttente)
        {
            claquementEnAttente = false;
            Jouer(mode == Mode.Tiroir ? Son.Raclement : Son.PorteFerme);
        }
    }
}
