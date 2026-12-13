using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Le « relief » (neige des montagnes) passe à y = -0,35 sous toute la zone de la maison, donc en travers de la cage de
/// l'escalier de la cave : vu d'en haut, il faisait un grand sol blanc/gris entre les marches. Ce menu retire du relief
/// les mailles qui recouvrent la maison et sa cave (les dalles de neige autour de la maison cachent le trou).
/// À faire une seule fois, scène « Maison » ouverte et jeu arrêté, puis enregistrer la scène (Ctrl+S).
/// </summary>
public static class PercerRelief
{
    const float X0 = 3f, X1 = 14.9f, Z0 = 3f, Z1 = 9.3f;

    [MenuItem("Maison/Percer le relief sous la maison (sol blanc de la cave)")]
    static void Percer()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Percer le relief", "Arrête le jeu (bouton Play) puis relance ce menu.", "OK");
            return;
        }
        var go = GameObject.Find("Relief");
        var mf = go != null ? go.GetComponent<MeshFilter>() : null;
        if (mf == null || mf.sharedMesh == null)
        {
            EditorUtility.DisplayDialog("Percer le relief", "Je ne trouve pas l'objet « Relief ». Ouvre la scène « Maison » et recommence.", "OK");
            return;
        }
        var m = mf.sharedMesh;
        Transform t = mf.transform;
        var v = m.vertices;
        var copie = new Mesh { name = "Montagnes" };
        copie.indexFormat = m.indexFormat;
        copie.vertices = v;
        copie.uv = m.uv;
        copie.normals = m.normals;
        copie.subMeshCount = m.subMeshCount;
        int retires = 0;
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var tri = m.GetTriangles(s);
            var garde = new List<int>(tri.Length);
            for (int i = 0; i < tri.Length; i += 3)
            {
                Vector3 a = t.TransformPoint(v[tri[i]]), b = t.TransformPoint(v[tri[i + 1]]), c = t.TransformPoint(v[tri[i + 2]]);
                float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                float z0 = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), z1 = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                if (x1 > X0 && x0 < X1 && z1 > Z0 && z0 < Z1) { retires++; continue; }
                garde.Add(tri[i]); garde.Add(tri[i + 1]); garde.Add(tri[i + 2]);
            }
            copie.SetTriangles(garde, s);
        }
        if (retires == 0)
        {
            EditorUtility.DisplayDialog("Percer le relief", "Le relief est déjà percé sous la maison : rien à faire.", "OK");
            Object.DestroyImmediate(copie);
            return;
        }
        copie.RecalculateBounds();
        Undo.RecordObject(mf, "Percer le relief");
        mf.sharedMesh = copie;
        var mc = go.GetComponent<MeshCollider>();
        if (mc != null) { Undo.RecordObject(mc, "Percer le relief"); mc.sharedMesh = copie; }
        EditorSceneManager.MarkSceneDirty(go.scene);
        EditorUtility.DisplayDialog("Percer le relief", retires + " triangles retirés sous la maison.\nEnregistre la scène (Ctrl+S).", "OK");
    }
}
