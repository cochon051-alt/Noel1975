using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu Maison > 6i : au grenier, regroupe la malle au fusible et la malle au coupe-verre / lampe de poche
/// dans l'espace libre côté nord (à gauche quand on avance dans le couloir). Sans danger si on le relance.
/// </summary>
public static class CorrectifsGrenier
{
    [MenuItem("Maison/6i. Grenier : déplacer les malles", false, 88)]
    public static void Installer()
    {
        var m1 = GameObject.Find("Malle_1");
        var m2 = GameObject.Find("Malle_2");
        if (m1 == null || m2 == null) { Debug.LogError("Malles introuvables : ouvre la scène « Maison », puis relance ce menu."); return; }
        if (m1.transform.position.x > 3.5f && m2.transform.position.x > 3.5f)
        {
            Debug.Log("Grenier : les malles sont déjà déplacées.");
            return;
        }
        float sol = m1.GetComponent<Renderer>() != null ? m1.GetComponent<Renderer>().bounds.min.y : m1.transform.position.y - 0.25f;

        // On relève TOUT ce qui est posé sur / dans chaque malle avant de déplacer (rien n'est oublié)
        var avecFusible = Contenu(sol, new Vector3(0.9f, 0f, 2.95f), new Vector3(2.2f, 0f, 3.66f));
        var avecLampe = Contenu(sol, new Vector3(0.9f, 0f, 5.33f), new Vector3(2.25f, 0f, 5.97f));

        // malle au fusible : demi-tour pour que le cadran regarde le couloir
        var centre = new Vector3(1.45f, 0f, 3.35f);
        foreach (var t in avecFusible)
        {
            t.RotateAround(centre, Vector3.up, 180f);
            t.position += new Vector3(5.65f - centre.x, 0f, 5.65f - centre.z);
            EditorUtility.SetDirty(t);
        }
        foreach (var t in avecLampe)
        {
            t.position += new Vector3(5.2f, 0f, 0f);        // x 1,2 -> 6,4
            EditorUtility.SetDirty(t);
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Grenier : " + avecFusible.Count + " + " + avecLampe.Count + " éléments déplacés. Enregistre la scène (Ctrl+S).");
    }

    static List<Transform> Contenu(float sol, Vector3 min, Vector3 max)
    {
        var liste = new List<Transform>();
        foreach (var r in EditorSceneManager.GetActiveScene().GetRootGameObjects()) Chercher(r.transform, sol, min, max, liste);
        return liste;
    }

    static void Chercher(Transform t, float sol, Vector3 min, Vector3 max, List<Transform> liste)
    {
        Bounds b = new Bounds();
        bool a = false;
        var rendu = t.GetComponent<Renderer>();
        var col = t.GetComponent<Collider>();
        if (rendu != null) { b = rendu.bounds; a = true; }
        else if (col != null) { b = col.bounds; a = true; }
        Vector3 c = b.center;
        if (a && b.size.x < 1.2f && b.size.z < 1.2f && c.x > min.x && c.x < max.x && c.z > min.z && c.z < max.z
            && c.y > sol - 0.02f && c.y < sol + 1.3f)
        {
            liste.Add(t);       // ses enfants le suivent
            return;
        }
        foreach (Transform e in t) Chercher(e, sol, min, max, liste);
    }
}
