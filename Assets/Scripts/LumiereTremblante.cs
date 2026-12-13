using UnityEngine;

/// <summary>
/// Ampoule défaillante : la lumière vacille et s'éteint brièvement de temps en temps.
/// </summary>
[RequireComponent(typeof(Light))]
public class LumiereTremblante : MonoBehaviour
{
    public float chanceExtinction = 0.03f;   // par image
    Light lum;
    float base0;

    void Awake()
    {
        lum = GetComponent<Light>();
        base0 = lum.intensity;
    }

    void Update()
    {
        float v = 0.85f + 0.15f * Mathf.Sin(Time.time * 9f);
        lum.intensity = base0 * v * (Random.value < chanceExtinction ? 0.15f : 1f);
    }
}
