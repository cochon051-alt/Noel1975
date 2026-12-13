using UnityEngine;

/// <summary>
/// Sait si un point est à l'intérieur du bâtiment (grâce à l'objet « Zone_interieure_neige » que les deux générateurs créent).
/// </summary>
public static class Interieur
{
    static Collider[] zones = new Collider[0];
    static float prochaineRecherche;

    public static bool Contient(Vector3 p)
    {
        if (zones.Length == 0 || zones[0] == null)
        {
            if (Time.unscaledTime < prochaineRecherche) return false;
            prochaineRecherche = Time.unscaledTime + 1f;
            var go = GameObject.Find("Zone_interieure_neige");
            zones = go != null ? go.GetComponents<Collider>() : new Collider[0];
            if (zones.Length == 0) return false;
        }
        for (int i = 0; i < zones.Length; i++)
            if (zones[i] != null && zones[i].bounds.Contains(p)) return true;
        return false;
    }
}

/// <summary>
/// Bruits de pas du joueur : neige dehors, bois à l'intérieur, carrelage dans la cuisine, pierre dans la cave.
/// S'accroupir rend les pas plus discrets. À placer sur le joueur (ajouté par les générateurs).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class BruitsDePas : MonoBehaviour
{
    public float seuilDalleY = -0.5f;   // en dessous de ce niveau : pierre / béton
    public float tuileXMax = -1f;       // à l'intérieur, x en dessous de cette valeur : carrelage (-1 = jamais)
    public float volume = 0.3f;

    CharacterController cc;
    SimpleFPS fps;
    AudioSource src;
    float dist;
    int dernierVariante = -1;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        fps = GetComponent<SimpleFPS>();
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
    }

    void Update()
    {
        if (Time.timeScale == 0f || !cc.enabled) return;
        if (fps != null && (!fps.enabled || fps.cache || fps.bloque)) { dist = 0f; return; }

        Vector3 v = cc.velocity;
        v.y = 0f;
        float vit = v.magnitude;
        if (vit < 0.5f || !cc.isGrounded) return;

        bool accroupi = cc.height < 1.45f;
        float foulee = accroupi ? 0.55f : 0.85f;
        dist += vit * Time.deltaTime;
        if (dist >= foulee)
        {
            dist = 0f;
            Pas(accroupi);
        }
    }

    void Pas(bool accroupi)
    {
        Vector3 p = transform.position;
        Son s;
        if (!Interieur.Contient(p)) s = Son.PasNeige;
        else if (p.y < seuilDalleY) s = Son.PasDalle;
        else if (p.x < tuileXMax) s = Son.PasTuile;
        else s = Son.PasBois;

        int v;
        do { v = Random.Range(0, 4); } while (v == dernierVariante);
        dernierVariante = v;

        src.pitch = Random.Range(0.92f, 1.08f);
        src.PlayOneShot(SonsProcedural.Get(s, v), volume * (accroupi ? 0.4f : 1f));
    }
}
