// Assets/Editor/NettoyerScriptsManquants.cs
// Menu : Maison > Nettoyer les scripts manquants
// Cherche les composants dont le script n'existe plus (avertissement « The referenced script (Unknown) on this Behaviour is missing! »)
// dans la scène ouverte et dans tous les prefabs du projet, dit où ils se trouvent dans la Console, puis les supprime.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class NettoyerScriptsManquants
{
    [MenuItem("Maison/Nettoyer les scripts manquants")]
    public static void Nettoyer()
    {
        int total = 0;

        // 1) La scène ouverte
        var scene = EditorSceneManager.GetActiveScene();
        int dansScene = 0;
        foreach (var racine in scene.GetRootGameObjects())
        {
            foreach (var t in racine.GetComponentsInChildren<Transform>(true))
            {
                int n = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (n <= 0) continue;
                Debug.Log("Script manquant supprimé dans la scène « " + scene.name + " » : " + Chemin(t) + " (" + n + ")", t.gameObject);
                Undo.RegisterCompleteObjectUndo(t.gameObject, "Supprimer les scripts manquants");
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                dansScene += n;
            }
        }
        if (dansScene > 0) EditorSceneManager.MarkSceneDirty(scene);
        total += dansScene;

        // 2) Les prefabs du projet (dossier Assets seulement)
        int dansPrefabs = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            var contenu = PrefabUtility.LoadPrefabContents(chemin);
            bool modifie = false;
            foreach (var t in contenu.GetComponentsInChildren<Transform>(true))
            {
                int n = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (n <= 0) continue;
                Debug.Log("Script manquant supprimé dans le prefab " + chemin + " : " + t.name + " (" + n + ")");
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                dansPrefabs += n;
                modifie = true;
            }
            if (modifie) PrefabUtility.SaveAsPrefabAsset(contenu, chemin);
            PrefabUtility.UnloadPrefabContents(contenu);
        }
        total += dansPrefabs;

        if (total == 0)
            Debug.Log("Aucun script manquant dans la scène « " + scene.name + " » ni dans les prefabs. Si l'avertissement revient, ouvre l'autre scène (Maison ou Moscou1975) et relance ce menu.");
        else
            Debug.Log(total + " script(s) manquant(s) supprimé(s) (" + dansScene + " dans la scène, " + dansPrefabs + " dans des prefabs). Enregistre la scène avec Ctrl+S.");
    }

    [MenuItem("Maison/Nettoyer toutes les scènes du projet")]
    public static void NettoyerToutesLesScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        int total = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            Scene sc = SceneManager.GetSceneByPath(chemin);
            bool etaitOuverte = sc.isLoaded;
            if (!etaitOuverte) sc = EditorSceneManager.OpenScene(chemin, OpenSceneMode.Additive);
            int dansScene = 0;
            foreach (var racine in sc.GetRootGameObjects())
                foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                {
                    int n = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                    if (n <= 0) continue;
                    Debug.Log("Script manquant supprimé dans la scène " + chemin + " : " + Chemin(t) + " (" + n + ")");
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                    dansScene += n;
                }
            if (dansScene > 0) EditorSceneManager.SaveScene(sc);
            total += dansScene;
            if (!etaitOuverte) EditorSceneManager.CloseScene(sc, true);
        }
        Debug.Log(total == 0
            ? "Aucun script manquant dans les scènes du projet. L'avertissement vient d'ailleurs (un asset qui n'est pas une scène) : il est sans danger."
            : total + " script(s) manquant(s) supprimé(s) dans les scènes du projet et enregistrés.");
    }

    static string Chemin(Transform t)
    {
        string s = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            s = t.name + "/" + s;
        }
        return s;
    }
}
