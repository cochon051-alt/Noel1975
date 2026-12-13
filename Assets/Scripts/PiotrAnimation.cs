// Assets/Scripts/PiotrAnimation.cs
// Animation procédurale de Piotr : respiration + regard au repos, balancement des bras/jambes en marche.
// Pour le faire marcher : piotr.marche = true (depuis le script du chasseur plus tard).
using UnityEngine;

public class PiotrAnimation : MonoBehaviour
{
    public Transform brasG, brasD, jambeG, jambeD, torse, tete;
    public bool marche = false;
    public float vitesse = 6f;      // cadence des pas
    public float amplitude = 30f;   // degrés

    Vector3 echelleTorse = Vector3.one;

    void Start()
    {
        if (torse != null) echelleTorse = torse.localScale;
    }

    void Update()
    {
        float t = Time.time;
        float lisse = Time.deltaTime * 8f;

        if (marche)
        {
            float a = Mathf.Sin(t * vitesse) * amplitude;
            Tourner(jambeG, a, lisse);
            Tourner(jambeD, -a, lisse);
            Tourner(brasG, -a * 0.8f, lisse);
            Tourner(brasD, a * 0.8f, lisse);
            if (tete != null) tete.localRotation = Quaternion.Slerp(tete.localRotation, Quaternion.identity, lisse);
        }
        else
        {
            Tourner(jambeG, 0, lisse);
            Tourner(jambeD, 0, lisse);
            Tourner(brasG, Mathf.Sin(t * 1.5f) * 2f, lisse);
            Tourner(brasD, -Mathf.Sin(t * 1.5f) * 2f, lisse);
            if (torse != null)
                torse.localScale = new Vector3(echelleTorse.x, echelleTorse.y * (1f + 0.012f * Mathf.Sin(t * 1.5f)), echelleTorse.z);
            if (tete != null)
                tete.localRotation = Quaternion.Slerp(tete.localRotation, Quaternion.Euler(0, Mathf.Sin(t * 0.4f) * 18f, 0), lisse);
        }
    }

    static void Tourner(Transform t, float angleX, float k)
    {
        if (t == null) return;
        t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(angleX, 0, 0), k);
    }
}
