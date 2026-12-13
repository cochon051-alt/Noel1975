using System.Collections;
using UnityEngine;

/// <summary>
/// Fluidité du jeu fini (.exe) : image par seconde plafonnée, résolution d'affichage limitée à 1080p
/// et, au tout premier lancement, baisse automatique de la qualité si le jeu rame (< 35 images par seconde).
/// S'installe tout seul ; ne fait rien dans l'éditeur Unity. Réglages : constantes ci-dessous.
/// </summary>
public class Performances : MonoBehaviour
{
    const int HAUTEUR_MAX = 1080;          // au-delà (écran 1440p, 4K), l'image est calculée en 1080p puis agrandie
    const float FPS_MINI = 35f;            // en dessous, la qualité baisse d'un cran
    const string CLE = "perf_auto_fait";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Demarrer()
    {
        if (Application.isEditor || FindAnyObjectByType<Performances>() != null) return;
        var go = new GameObject("Performances");
        DontDestroyOnLoad(go);
        go.AddComponent<Performances>();
    }

    void Awake()
    {
        double hz = Screen.currentResolution.refreshRateRatio.value;
        QualitySettings.vSyncCount = hz > 75.0 ? 2 : 1;      // synchronisé avec l'écran : pas de calcul inutile
        Application.targetFrameRate = -1;
        if (Screen.height > HAUTEUR_MAX && PlayerPrefs.GetInt("res_native", 0) == 0)
        {
            int l = Mathf.RoundToInt(Screen.width * (float)HAUTEUR_MAX / Screen.height);
            Screen.SetResolution(l, HAUTEUR_MAX, Screen.fullScreenMode);
        }
        if (PlayerPrefs.GetInt(CLE, 0) == 0) StartCoroutine(Surveiller());
    }

    // Mesure les images par seconde en jeu (hors pause) ; baisse la qualité d'un cran tant que c'est trop lent, puis mémorise
    IEnumerator Surveiller()
    {
        yield return new WaitForSecondsRealtime(12f);          // le temps que la scène se charge
        var niveauDepart = QualiteJeu.Actuel;
        for (int cycle = 0; cycle < 3; cycle++)
        {
            float duree = 0f; int images = 0;
            while (duree < 6f)
            {
                yield return null;
                if (Time.timeScale == 0f) { duree = 0f; images = 0; continue; }
                duree += Time.unscaledDeltaTime; images++;
            }
            float fps = images / duree;
            if (QualiteJeu.Actuel != niveauDepart && cycle > 0 && QualiteJeu.Actuel != (QualiteJeu.Niveau)Mathf.Min(2, (int)niveauDepart + cycle))
                yield break;                                     // le joueur a changé la qualité lui-même
            if (fps >= FPS_MINI || QualiteJeu.Actuel == QualiteJeu.Niveau.Basse) break;
            QualiteJeu.Suivant();
            yield return new WaitForSecondsRealtime(4f);
        }
        PlayerPrefs.SetInt(CLE, 1);
        PlayerPrefs.Save();
    }
}
