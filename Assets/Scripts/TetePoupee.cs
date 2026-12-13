using UnityEngine;

/// <summary>
/// La statue « poupée russe » : chaque appui sur E retire une tête, qui en cache une plus petite.
/// Sous la troisième se trouve la clé du cadenas.
/// </summary>
public class TetePoupee : MonoBehaviour, IInteractable, IEtiquette
{
    public Transform[] tetes;          // de la plus grande à la plus petite
    public Vector3[] depots;           // où chaque tête est posée (positions locales de la statue)
    public Collider cle;               // la clé, utilisable seulement quand tout est ouvert

    int retirees;
    Vector3[] departs;
    float[] t;

    public string Etiquette { get { return "E - soulever la tête"; } }

    void Awake()
    {
        departs = new Vector3[tetes.Length];
        t = new float[tetes.Length];
        for (int i = 0; i < tetes.Length; i++) departs[i] = tetes[i].localPosition;
        if (cle != null) cle.enabled = false;
    }

    public void Interagir()
    {
        if (retirees >= tetes.Length) return;
        if (retirees > 0 && t[retirees - 1] < 1f) return;   // attendre la fin du mouvement
        retirees++;
        SonsProcedural.Jouer3D(Son.Raclement, transform.position, 0.3f);
        if (retirees < tetes.Length) Inventaire.Message("Il y a une autre tête, plus petite, à l'intérieur...");
        else
        {
            Inventaire.Message("Une clé !");
            GetComponent<Collider>().enabled = false;
            if (cle != null) cle.enabled = true;
        }
    }

    void Update()
    {
        for (int i = 0; i < retirees; i++)
        {
            if (t[i] >= 1f) continue;
            t[i] = Mathf.Min(1f, t[i] + Time.deltaTime * 1.4f);
            tetes[i].localPosition = Vector3.Lerp(departs[i], depots[i], t[i]) + Vector3.up * Mathf.Sin(t[i] * Mathf.PI) * 0.3f;
        }
    }
}
