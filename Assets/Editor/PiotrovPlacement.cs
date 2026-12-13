// Assets/Editor/PiotrovPlacement.cs
// Menu : Maison > 4. Placer Piotrov dans la maison
// Place l'oncle Piotrov (prefab généré par « Maison > 3. Générer Piotr (prefab) »), son réseau de déplacements
// (groupe « Piotrov_Points ») et les pièces interdites (groupe « Zones_interdites ») dans la scène « Maison ».
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PiotrovPlacement
{
    const float EY = 2.95f;    // sol de l'étage
    const float AY = 5.9f;     // sol du grenier
    const float CY = -3.0f;    // sol de la cave
    const float H = 2.8f;      // hauteur sous plafond

    [MenuItem("Maison/4. Placer Piotrov dans la maison")]
    public static void Placer()
    {
        if (GameObject.Find("Maison_RDC") == null)
        {
            EditorUtility.DisplayDialog("Piotrov", "Ouvre la scène « Maison » (celle qui contient la maison générée) avant de placer Piotrov.", "OK");
            return;
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Piotrov.prefab");
        if (prefab == null) prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Piotr.prefab");
        if (prefab == null)
        {
            EditorUtility.DisplayDialog("Piotrov", "Le prefab de Piotrov est introuvable. Lance d'abord le menu « Maison > 3. Générer Piotr (prefab) », puis relance celui-ci.", "OK");
            return;
        }

        // On efface une ancienne version
        foreach (var nom in new[] { "Piotrov", "Piotrov_Points", "Zones_interdites" })
        {
            GameObject vieux;
            while ((vieux = GameObject.Find(nom)) != null) Object.DestroyImmediate(vieux);
        }

        var points = new GameObject("Piotrov_Points").transform;
        Undo.RegisterCreatedObjectUndo(points.gameObject, "Piotrov");
        Points(points);

        var zones = new GameObject("Zones_interdites").transform;
        Undo.RegisterCreatedObjectUndo(zones.gameObject, "Piotrov");
        Zones(zones);

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = "Piotrov";
        go.transform.position = new Vector3(2.2f, 0f, 7.55f);   // cuisine
        go.transform.rotation = Quaternion.identity;
        Undo.RegisterCreatedObjectUndo(go, "Piotrov");
        var routine = go.GetComponent<PiotrovRoutine>();
        if (routine == null) routine = go.AddComponent<PiotrovRoutine>();
        routine.anim = go.GetComponent<PiotrAnimation>();
        routine.points = points;
        routine.zones = zones;

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = go;
        Debug.Log("Piotrov placé dans la cuisine. Lance Play : il commence sa routine (ordre aléatoire) quand Vadim est entré dans la maison. "
                + "Sélectionne « Piotrov » pour voir son réseau de déplacements dans la vue Scène ; les points « Piotrov_Points » se déplacent à la main.");
    }

    // ------------------------------------------------------------------ Points du réseau (le nom compte : PiotrovRoutine les utilise)
    static void P(Transform g, string nom, float x, float y, float z)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(g, false);
        go.transform.position = new Vector3(x, y, z);
        var icone = EditorGUIUtility.IconContent("sv_label_3").image as Texture2D;
        if (icone != null) EditorGUIUtility.SetIconForObject(go, icone);
    }

    static void Points(Transform g)
    {
        // Dehors
        P(g, "PERRON", 15.1f, 0.12f, 4.0f); P(g, "JARDIN", 19.0f, 0f, 4.0f); P(g, "PORTAIL", 26.5f, 0f, 4.0f);
        P(g, "DEH_ROUTE", 30.0f, 0f, 4.0f); P(g, "DEH_FAR", 36.0f, 0f, 8.6f);
        // Sentiers de chasse dans la forêt : FOR_0 à FOR_22 (coordonnées dans MaisonMontagnes.cs ; les liens sont dans PiotrovRoutine.cs)
        for (int i = 0; i < MaisonRezDeChaussee.SENTIERS.GetLength(0); i++)
            P(g, "FOR_" + i, MaisonRezDeChaussee.SENTIERS[i, 0], 0f, MaisonRezDeChaussee.SENTIERS[i, 1]);
        // Hall et salle à manger
        P(g, "SEUIL", 14.0f, 0f, 4.0f); P(g, "HALL", 13.0f, 0f, 3.9f); P(g, "HALL_O", 11.4f, 0f, 3.9f);
        P(g, "SAM_E", 10.0f, 0f, 4.1f); P(g, "SAM_NE", 8.9f, 0f, 4.4f); P(g, "SAM_N", 7.4f, 0f, 4.2f); P(g, "SAM_W", 4.6f, 0f, 4.2f);
        P(g, "SAM_SE", 8.9f, 0f, 7.7f); P(g, "FEU", 7.5f, 0f, 7.95f);
        // Salon
        P(g, "SAL_O", 7.9f, 0f, 3.35f); P(g, "SAL_M", 6.6f, 0f, 2.6f); P(g, "FAUT", 6.5f, 0f, 1.65f);
        // Cuisine
        P(g, "K_A", 3.0f, 0f, 4.3f); P(g, "K_B", 3.05f, 0f, 6.2f); P(g, "CUIS", 2.2f, 0f, 7.55f);
        // Escalier de l'étage
        P(g, "ST0", 10.6f, 0f, 8.2f); P(g, "ST1", 11.45f, 0f, 8.2f); P(g, "UP0", 14.4f, EY, 8.2f);
        // Cave (escalier, cave, pièce interdite du fond)
        P(g, "CAV_P", 9.6f, 0f, 5.45f); P(g, "CAV_I", 10.9f, 0f, 5.45f); P(g, "CAV_E", 13.5f, 0f, 5.45f); P(g, "CAV_T", 14.35f, 0f, 6.6f);
        P(g, "CAV_D1", 14.05f, -0.2f, 6.6f); P(g, "CAV_D2", 11.9f, -2.8f, 6.6f); P(g, "CAVE_B", 11.3f, CY, 6.6f);
        P(g, "DI_C", 11.1f, CY, 4.65f); P(g, "DI_IN", 12.7f, CY, 4.65f); P(g, "PIECE", 13.6f, CY, 4.7f);
        // Étage : palier et couloir
        P(g, "UP1", 14.0f, EY, 6.6f); P(g, "PAL", 13.5f, EY, 5.25f); P(g, "COR_12", 12.0f, EY, 5.25f);
        P(g, "INS_BAIN", 11.0f, EY, 5.25f); P(g, "INS_CH2", 10.1f, EY, 5.25f); P(g, "INS_BUAN", 8.5f, EY, 5.25f);
        P(g, "COR_6", 6.1f, EY, 5.25f); P(g, "COR_1", 1.5f, EY, 5.25f);
        // Chambre de Piotrov
        P(g, "CH1_P", 6.1f, EY, 5.0f); P(g, "CH1_I", 6.1f, EY, 4.1f); P(g, "CH1", 5.3f, EY, 3.4f);
        // Salle des outils, échelle, grenier
        P(g, "OUT_I", 1.5f, EY, 4.1f); P(g, "LAD_B", 2.85f, EY, 3.3f); P(g, "LAD_T", 2.85f, AY, 4.07f);
        P(g, "ATT_A", 3.0f, AY, 4.75f); P(g, "ATT_B", 8.6f, AY, 4.6f); P(g, "REP", 11.0f, AY, 4.55f);
        // Points de regard (là où il tourne la tête pendant une activité)
        P(g, "LOOK_CUIS", 2.2f, 0f, 9.0f); P(g, "LOOK_FEU", 7.5f, 0f, 9.0f); P(g, "LOOK_FAUT", 7.4f, 0f, 1.6f);
        P(g, "LOOK_DEH", 38.0f, 0f, 11.0f); P(g, "LOOK_PIECE", 14.6f, CY, 4.7f); P(g, "LOOK_REP", 12.6f, AY, 4.7f);
        P(g, "LOOK_CH1", 7.2f, EY, 3.2f); P(g, "LOOK_BAIN", 11.0f, EY, 7.5f); P(g, "LOOK_CH2", 10.1f, EY, 3.0f); P(g, "LOOK_BUAN", 8.5f, EY, 7.5f);
    }

    // ------------------------------------------------------------------ Pièces interdites (volumes invisibles, sans collider)
    static void Z(Transform g, string nom, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(g, false);
        go.transform.position = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
        var z = go.AddComponent<ZoneInterdite>();
        z.taille = new Vector3(x1 - x0, y1 - y0, z1 - z0);
    }

    static void Zones(Transform g)
    {
        Z(g, "Zone_cave_et_piece_du_fond", 3.85f, 14.7f, CY - 0.2f, -0.25f, 3.3f, 9.15f);
        Z(g, "Zone_chambre_Piotrov", 4.0f, 8.0f, EY, EY + H, 2.2f, 4.7f);
        Z(g, "Zone_salle_des_outils", 0.0f, 4.0f, EY, EY + H, 0.0f, 4.7f);
        Z(g, "Zone_galerie_de_chasse", 4.0f, 14.6f, EY, EY + H, 0.0f, 2.2f);
        Z(g, "Zone_atelier_taxidermie", 0.0f, 4.0f, EY, EY + H, 5.85f, 9.0f);
        Z(g, "Zone_piece_de_chasse", 4.0f, 7.2f, EY, EY + H, 5.85f, 9.0f);
        Z(g, "Zone_grenier", 0.0f, 14.6f, AY, AY + 3.0f, 0.0f, 9.0f);
    }
}
