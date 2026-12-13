using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ombres des lumières de la maison, sans faire ramer le jeu : seules les lumières les plus proches du joueur
/// (3 par défaut) projettent des ombres en temps réel ; les autres n'en ont pas. Le passage de l'une à l'autre se fait
/// en fondu, donc on ne voit pas d'ombre « sauter ».
/// La lampe de poche a toujours ses ombres (voir LampeDePoche). Les lumières cuites dans les lightmaps (menu 5f) sont ignorées.
/// À placer sur le joueur (le menu Maison > 5. Finitions > 5c le fait tout seul).
/// </summary>
public class GestionOmbres : MonoBehaviour
{
    public int maxLumieresAvecOmbres = 3;      // 3 lumières ponctuelles = 18 cartes d'ombre : confortable avec l'atlas de 4096
    public float distanceMax = 14f;            // au-delà, jamais d'ombre
    public float intervalle = 0.25f;           // fréquence du choix des lumières (secondes)
    public float vitesseFondu = 2.5f;          // force d'ombre par seconde
    public float forceOmbre = 0.9f;
    public LightShadows qualite = LightShadows.Soft;
    public string groupeLumieres = "Lumieres";

    class Entree
    {
        public Light lum;
        public float force;
        public bool voulue;
        public float distance;
    }

    readonly List<Entree> entrees = new List<Entree>();
    float prochain;

    void Start()
    {
        var g = GameObject.Find(groupeLumieres);
        if (g == null) return;
        foreach (var l in g.GetComponentsInChildren<Light>(true))
        {
            if (l.type != LightType.Point && l.type != LightType.Spot) continue;
            l.shadows = LightShadows.None;
            l.shadowStrength = 0f;
            l.shadowBias = 0.03f;
            l.shadowNormalBias = 0.3f;
            entrees.Add(new Entree { lum = l });
        }
    }

    static bool EstCuite(Light l)
    {
        var o = l.bakingOutput;
        return o.isBaked && o.lightmapBakeType == LightmapBakeType.Baked;
    }

    void Update()
    {
        if (entrees.Count == 0) return;

        if (Time.unscaledTime >= prochain)
        {
            prochain = Time.unscaledTime + intervalle;
            Choisir();
        }

        float dt = Time.unscaledDeltaTime;
        foreach (var e in entrees)
        {
            if (e.lum == null) continue;
            float cible = e.voulue ? forceOmbre : 0f;
            e.force = Mathf.MoveTowards(e.force, cible, vitesseFondu * dt);
            if (e.force > 0.01f)
            {
                e.lum.shadows = qualite;
                e.lum.shadowStrength = e.force;
            }
            else
            {
                e.lum.shadows = LightShadows.None;
            }
        }
    }

    void Choisir()
    {
        Camera cam = Camera.main;
        Vector3 p = cam != null ? cam.transform.position : transform.position;

        foreach (var e in entrees)
        {
            e.voulue = false;
            if (e.lum == null || !e.lum.isActiveAndEnabled || EstCuite(e.lum)) { e.distance = float.MaxValue; continue; }
            e.distance = (e.lum.transform.position - p).sqrMagnitude;
        }

        for (int k = 0; k < maxLumieresAvecOmbres; k++)
        {
            Entree meilleure = null;
            foreach (var e in entrees)
            {
                if (e.voulue || e.distance == float.MaxValue) continue;
                if (e.distance > distanceMax * distanceMax) continue;
                if (meilleure == null || e.distance < meilleure.distance) meilleure = e;
            }
            if (meilleure == null) break;
            meilleure.voulue = true;
        }
    }
}
