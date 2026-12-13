using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Les objets à ramasser posés au sol (ou sur une caisse basse) reçoivent une zone de visée plus haute,
/// pour qu'on puisse les prendre en regardant devant soi, sans s'accroupir. S'installe tout seul dans la maison.
/// </summary>
public static class AideVisee
{
    const float HAUTEUR = 1.15f;      // la zone monte jusqu'à cette hauteur au-dessus du sol
    const float BAS_MAX = 0.6f;       // seuls les objets posés à moins de 0,6 m du sol sont concernés

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Brancher() { SceneManager.sceneLoaded -= Charge; SceneManager.sceneLoaded += Charge; }

    static void Charge(Scene scene, LoadSceneMode mode)
    {
        if (GameObject.Find("Maison_RDC") == null) return;
        int n = 0;
        foreach (var r in Object.FindObjectsByType<Ramassable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var bc = r.GetComponent<BoxCollider>();
            if (bc == null) bc = r.GetComponentInChildren<BoxCollider>(true);
            if (bc == null) continue;
            Bounds b = bc.bounds;
            // le sol : le point le plus bas touché sous l'objet
            float sol = float.MaxValue;
            foreach (var h in Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 0.05f, b.center.z), Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore))
                if (h.point.y < sol) sol = h.point.y;
            if (sol == float.MaxValue) sol = b.min.y;
            if (b.min.y - sol > BAS_MAX) continue;
            float haut = sol + HAUTEUR;
            if (b.max.y >= haut) continue;
            float echelle = Mathf.Max(0.0001f, bc.transform.lossyScale.y);
            float extra = (haut - b.max.y) / echelle;
            var s = bc.size; var c = bc.center;
            s.y += extra; c.y += extra / 2f;
            bc.size = s; bc.center = c;
            n++;
        }
        if (n > 0) Debug.Log("AideVisee : " + n + " objets bas avec une zone de visée plus haute.");
    }
}
