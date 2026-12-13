using UnityEngine;

/// <summary>
/// Limite d'exploration de la forêt : des murs invisibles (BoxColliders enfants) empêchent de sortir de la zone jouable,
/// et ce script affiche un message quand le joueur s'approche d'un bord de la zone.
/// La zone n'est plus un rectangle : c'est la forêt autour de la maison + un long couloir le long de la route jusqu'au tunnel.
/// Le générateur de la maison renseigne la liste « segments » (un mur invisible par segment : x0, z0, x1, z1).
/// Sans segments (ancienne scène), l'ancien rectangle xMin / xMax / zMin / zMax est utilisé.
/// </summary>
public class LimiteExploration : MonoBehaviour
{
    public Vector4[] segments;                       // (x0, z0, x1, z1) de chaque mur invisible
    public float xMin = -32f, xMax = 52f, zMin = -32f, zMax = 41f;   // ancien rectangle (si « segments » est vide)
    public float marge = 6f;
    public string message = "Il fait trop sombre... je ne devrais pas m'éloigner davantage de la maison.";

    Transform joueur;
    float alpha;
    GUIStyle style;

    static float DistanceSegment(Vector2 p, Vector4 s)
    {
        Vector2 a = new Vector2(s.x, s.y), b = new Vector2(s.z, s.w);
        Vector2 ab = b - a;
        float l2 = ab.sqrMagnitude;
        float t = l2 > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2) : 0f;
        return Vector2.Distance(p, a + ab * t);
    }

    void Update()
    {
        if (joueur == null)
        {
            var j = GameObject.Find("Joueur");
            if (j == null) return;
            joueur = j.transform;
        }
        Vector3 p = joueur.position;
        float d;
        if (segments != null && segments.Length > 0)
        {
            d = float.MaxValue;
            Vector2 p2 = new Vector2(p.x, p.z);
            foreach (var s in segments) d = Mathf.Min(d, DistanceSegment(p2, s));
        }
        else
        {
            d = Mathf.Min(Mathf.Min(p.x - xMin, xMax - p.x), Mathf.Min(p.z - zMin, zMax - p.z));
        }
        float cible = d < marge ? 1f : 0f;
        alpha = Mathf.MoveTowards(alpha, cible, Time.unscaledDeltaTime * 2f);
    }

    void OnGUI()
    {
        if (alpha <= 0.01f) return;
        // À Moscou, rien tant que Vadim n'est pas descendu dans la rue (sinon le message s'affiche dès le menu)
        if (IntroMoscou.Instance != null && (joueur == null || joueur.position.y > 1f)) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 24,
                wordWrap = true
            };
        }
        style.normal.textColor = new Color(1f, 0.95f, 0.85f, alpha);
        GUI.Label(new Rect(Screen.width * 0.1f, Screen.height * 0.72f, Screen.width * 0.8f, 60f), Langue.T(message), style);
    }
}
