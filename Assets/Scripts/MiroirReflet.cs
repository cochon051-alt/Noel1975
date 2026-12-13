using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reflet de miroir (caméra + RenderTexture), très économe :
///  - une seule caméra de reflet pour toute la maison, qui ne travaille que pour LE miroir le plus proche
///    que le joueur regarde (à moins de « distanceActive » mètres, dans le cadre, sans mur au milieu) ;
///  - les autres miroirs (et tous les miroirs quand on ne les regarde pas) affichent un verre sombre et sale.
/// À placer sur l'objet « glace » du miroir (le menu Maison > 5. Finitions > 5e le fait tout seul).
/// Le matériau doit utiliser le shader « Maison/Miroir » (Assets/Shaders/Miroir.shader).
/// </summary>
[DisallowMultipleComponent]
public class MiroirReflet : MonoBehaviour
{
    public Vector3 normale = Vector3.right;    // sens dans lequel le miroir regarde (monde)
    public float distanceActive = 8f;          // au-delà, le miroir est éteint
    public int largeurTexture = 640;           // la hauteur suit le format de l'écran
    public float farClip = 25f;
    public int couche = 4;                     // la glace est sur cette couche : la caméra de reflet ne la voit pas
    public bool mobile;                        // vrai si la glace bouge (miroir de la salle de bain qui s'ouvre) : plan et sens recalculés à chaque image

    static readonly List<MiroirReflet> tous = new List<MiroirReflet>();
    static readonly Plane[] plans = new Plane[6];
    static Camera camMiroir;
    static RenderTexture rt;
    static Camera principale;
    static MiroirReflet actif;
    static readonly int idTex = Shader.PropertyToID("_MiroirTex");
    static readonly int idActif = Shader.PropertyToID("_Actif");

    Renderer rend;
    MaterialPropertyBlock bloc;
    Vector3 pointPlan;
    Vector3 normaleLocale, pointPlanLocal;

    // Si Unity est réglé pour ne pas recharger le code à chaque Play, on repart d'un état propre
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser()
    {
        tous.Clear();
        camMiroir = null;
        rt = null;
        principale = null;
        actif = null;
    }

    void Awake()
    {
        rend = GetComponent<Renderer>();
        gameObject.layer = couche;
        normale = normale.normalized;
        if (rend != null)
        {
            Bounds b = rend.bounds;
            float demi = Mathf.Abs(normale.x) * b.extents.x + Mathf.Abs(normale.y) * b.extents.y + Mathf.Abs(normale.z) * b.extents.z;
            pointPlan = b.center + normale * demi;
        }
        normaleLocale = transform.InverseTransformDirection(normale);
        pointPlanLocal = transform.InverseTransformPoint(pointPlan);
        bloc = new MaterialPropertyBlock();
        Regler(false);
        tous.Add(this);
    }

    void OnDestroy()
    {
        tous.Remove(this);
        if (actif == this) actif = null;
        if (tous.Count == 0) Liberer();
    }

    // Glace qui a bougé (porte d'armoire) : on retrouve son plan à partir de sa position actuelle
    void Recalculer()
    {
        normale = transform.TransformDirection(normaleLocale).normalized;
        pointPlan = transform.TransformPoint(pointPlanLocal);
    }

    void Regler(bool allume)
    {
        if (rend == null) return;
        rend.GetPropertyBlock(bloc);
        bloc.SetFloat(idActif, allume ? 1f : 0f);
        if (allume && rt != null) bloc.SetTexture(idTex, rt);
        rend.SetPropertyBlock(bloc);
    }

    void LateUpdate()
    {
        // un seul miroir pilote tout le système
        if (tous.Count == 0 || tous[0] != this) return;
        Piloter();
    }

    static void Piloter()
    {
        if (principale == null || !principale.isActiveAndEnabled)
        {
            principale = Camera.main;
            if (principale == null) return;
        }

        Transform ct = principale.transform;
        Vector3 cp = ct.position, cf = ct.forward;
        GeometryUtility.CalculateFrustumPlanes(principale, plans);

        MiroirReflet meilleur = null;
        float meilleureDist = float.MaxValue;
        foreach (var m in tous)
        {
            if (m == null || m.rend == null || !m.isActiveAndEnabled) continue;
            if (m.mobile) m.Recalculer();
            Vector3 v = m.pointPlan - cp;
            float d = v.magnitude;
            if (d > m.distanceActive || d < 0.05f) continue;
            if (Vector3.Dot(m.normale, cp - m.pointPlan) <= 0.02f) continue;   // le joueur est derrière le miroir
            if (Vector3.Dot(cf, v / d) < 0.3f) continue;                       // il ne regarde pas dans sa direction
            if (!GeometryUtility.TestPlanesAABB(plans, m.rend.bounds)) continue;
            // un mur entre le joueur et le miroir ?
            Vector3 cible = m.pointPlan + m.normale * 0.05f;
            if (Physics.Linecast(cp, cible, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            if (d < meilleureDist) { meilleureDist = d; meilleur = m; }
        }

        if (meilleur != actif)
        {
            if (actif != null) actif.Regler(false);
            actif = meilleur;
        }

        if (actif == null)
        {
            if (camMiroir != null) camMiroir.enabled = false;
            return;
        }

        PreparerCamera();
        if (camMiroir == null) return;

        Vector3 n = actif.normale;
        float dist = Vector3.Dot(cp - actif.pointPlan, n);
        Vector3 pos = cp - 2f * dist * n;
        Vector3 fwd = Vector3.Reflect(cf, n);
        Vector3 up = Vector3.Reflect(ct.up, n);
        camMiroir.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(fwd, up));
        camMiroir.fieldOfView = principale.fieldOfView;
        camMiroir.aspect = principale.aspect;
        camMiroir.clearFlags = principale.clearFlags;
        camMiroir.backgroundColor = principale.backgroundColor;
        camMiroir.cullingMask = principale.cullingMask & ~(1 << actif.couche);
        camMiroir.depth = principale.depth - 5f;
        camMiroir.farClipPlane = actif.farClip;
        // le plan proche suit le plan du miroir : on ne voit pas le mur derrière la glace
        float profondeur = Vector3.Dot(actif.pointPlan - pos, fwd);
        camMiroir.nearClipPlane = Mathf.Clamp(profondeur - 0.04f, 0.05f, actif.farClip - 1f);
        camMiroir.enabled = true;
        actif.Regler(true);
    }

    static void PreparerCamera()
    {
        int w = Mathf.Max(128, actif.largeurTexture);
        int h = Mathf.Max(64, Mathf.RoundToInt(w / Mathf.Max(0.5f, principale.aspect)));

        if (rt == null || rt.width != w || rt.height != h)
        {
            if (rt != null)
            {
                if (camMiroir != null) camMiroir.targetTexture = null;
                rt.Release();
                Object.Destroy(rt);
            }
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.Default);
            rt.name = "Miroir_RT";
            rt.antiAliasing = 1;
            rt.useMipMap = false;
            rt.filterMode = FilterMode.Bilinear;
            rt.wrapMode = TextureWrapMode.Clamp;
            rt.Create();
        }

        if (camMiroir == null)
        {
            var go = new GameObject("Miroir_Camera");
            camMiroir = go.AddComponent<Camera>();
            camMiroir.enabled = false;
            camMiroir.allowHDR = false;
            camMiroir.allowMSAA = false;
            camMiroir.useOcclusionCulling = false;

            // URP : pas de post-traitement ni d'ombres supplémentaires pour la caméra de reflet (réflexion : on ne s'en sert pas de toute façon)
            var t = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (t != null)
            {
                var data = go.GetComponent(t) ?? go.AddComponent(t);
                var p1 = t.GetProperty("renderPostProcessing");
                if (p1 != null) p1.SetValue(data, false, null);
                var p2 = t.GetProperty("renderShadows");
                if (p2 != null) p2.SetValue(data, false, null);
            }
        }
        if (camMiroir.targetTexture != rt) camMiroir.targetTexture = rt;
    }

    static void Liberer()
    {
        if (camMiroir != null) Object.Destroy(camMiroir.gameObject);
        if (rt != null) { rt.Release(); Object.Destroy(rt); }
        camMiroir = null;
        rt = null;
        actif = null;
    }
}
