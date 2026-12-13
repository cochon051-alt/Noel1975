using UnityEngine;

/// <summary>
/// Pièce interdite : un volume invisible (sans collider, pour ne pas gêner la touche E) placé par le menu « Maison > 4. Placer Piotrov ».
/// Si Vadim est dedans et que Piotrov le voit, c'est perdu.
/// </summary>
public class ZoneInterdite : MonoBehaviour
{
    public Vector3 taille = Vector3.one;

    public bool Contient(Vector3 p)
    {
        Vector3 l = p - transform.position;
        return Mathf.Abs(l.x) <= taille.x * 0.5f && Mathf.Abs(l.y) <= taille.y * 0.5f && Mathf.Abs(l.z) <= taille.z * 0.5f;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0f, 0f, 0.18f);
        Gizmos.DrawCube(transform.position, taille);
        Gizmos.color = new Color(1f, 0f, 0f, 0.8f);
        Gizmos.DrawWireCube(transform.position, taille);
    }
}
