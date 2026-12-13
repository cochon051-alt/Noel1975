using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Lampe de poche du joueur : elle ne marche que si « Lampe de poche » est dans l'inventaire (on la trouve au grenier).
/// F : allumer / éteindre. Elle s'éteint quand le joueur se cache. À placer sur le joueur.
/// </summary>
public class LampeDePoche : MonoBehaviour
{
    public static bool EstAllumee;

    Light lum;
    SimpleFPS fps;
    bool allumee;

    void Start()
    {
        fps = GetComponent<SimpleFPS>();
        Transform tete = (fps != null && fps.tete != null) ? fps.tete : transform;
        var go = new GameObject("Lampe_de_poche_lumiere");
        go.transform.SetParent(tete, false);
        go.transform.localPosition = new Vector3(0.12f, -0.1f, 0.15f);
        go.transform.localRotation = Quaternion.identity;
        lum = go.AddComponent<Light>();
        lum.type = LightType.Spot;
        lum.color = new Color(1f, 0.96f, 0.82f);
        lum.intensity = 4f;
        lum.range = 22f;
        lum.spotAngle = 60f;
        lum.innerSpotAngle = 28f;
        lum.shadows = LightShadows.Soft;
        lum.enabled = false;
        EstAllumee = false;
    }

    void Update()
    {
        bool possede = Inventaire.Contient("Lampe de poche");
        bool bloque = fps != null && (fps.cache || fps.bloque);
        if (!possede || bloque)
        {
            if (allumee) Regler(false, false);
            return;
        }
        if (Time.timeScale == 0f) return;
        if (ToucheF()) Regler(!allumee, true);
    }

    void Regler(bool etat, bool son)
    {
        allumee = etat;
        lum.enabled = etat;
        EstAllumee = etat;
        if (son) SonsProcedural.Jouer2D(Son.Clic, 0.7f);
    }

    bool ToucheF()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && k.fKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F);
#endif
    }

    void OnDestroy()
    {
        EstAllumee = false;
    }
}
