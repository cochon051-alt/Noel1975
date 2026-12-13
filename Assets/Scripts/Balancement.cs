using UnityEngine;

/// <summary>
/// Balance doucement un objet autour de son pivot (carcasse suspendue, fauteuil à bascule qui bouge seul).
/// </summary>
public class Balancement : MonoBehaviour
{
    public Vector3 axe = Vector3.forward;
    public float amplitude = 5f;   // degrés
    public float vitesse = 1.2f;

    Quaternion depart;
    float decalage;

    void Awake()
    {
        depart = transform.localRotation;
        decalage = Random.value * 6f;
    }

    void Update()
    {
        float a = Mathf.Sin(Time.time * vitesse + decalage) * amplitude;
        transform.localRotation = depart * Quaternion.AngleAxis(a, axe);
    }
}
