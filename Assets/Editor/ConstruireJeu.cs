using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Menu : Maison > 7. Construire le jeu (.exe)
/// Prépare puis construit le jeu pour Windows (64 bits) :
///  - vérifie que les scènes « Moscou1975 » et « Maison » existent et les met dans les Build Settings (Moscou1975 en premier) ;
///  - vérifie que le module « Windows Build Support » de Unity est installé ;
///  - ajoute aux « Always Included Shaders » les shaders cherchés par les scripts pendant le jeu (neige, fumée de la cheminée),
///    sinon ils manqueraient dans le .exe (Shader.Find ne trouve que les shaders embarqués) ;
///  - demande un dossier, construit, puis ouvre le dossier du jeu.
/// </summary>
public static class ConstruireJeu
{
    const string SCENE_INTRO = "Assets/Scenes/Moscou1975.unity";
    const string SCENE_MAISON = "Assets/Scenes/Maison.unity";
    const string NOM_JEU = "Noel1975";

    static readonly string[] SHADERS = {
        "Universal Render Pipeline/Particles/Unlit",   // neige, fumée de la cheminée (ChuteDeNeige.cs, FumeeCheminee.cs)
        "Universal Render Pipeline/Lit",
        "Universal Render Pipeline/Unlit"
    };

    [MenuItem("Maison/7. Construire le jeu (.exe)", false, 90)]
    public static void Construire()
    {
        // 1. Les deux scènes
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SCENE_INTRO) == null || AssetDatabase.LoadAssetAtPath<SceneAsset>(SCENE_MAISON) == null)
        {
            EditorUtility.DisplayDialog("Construire le jeu",
                "Il manque une scène :\n  " + SCENE_INTRO + "\n  " + SCENE_MAISON +
                "\n\nCrée-les avec « Maison > 1. Enregistrer la scène ouverte comme « Maison » » et « Maison > 2. Générer l'intro Moscou 1975 ».", "OK");
            return;
        }
        // 2. Le module Windows de Unity
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
        {
            EditorUtility.DisplayDialog("Construire le jeu",
                "Le module « Windows Build Support (Mono) » n'est pas installé dans cette version de Unity.\n\n" +
                "Unity Hub > Installs > (roue dentée de ta version) > Add modules > coche « Windows Build Support (Mono) » > Install. " +
                "Ferme Unity pendant l'installation, puis relance ce menu.", "OK");
            return;
        }
        // 3. Sauvegarde des scènes ouvertes
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // 4. Build Settings : Moscou1975 d'abord, puis Maison (SampleScene et autres retirées)
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(SCENE_INTRO, true),
            new EditorBuildSettingsScene(SCENE_MAISON, true)
        };

        // 5. Shaders cherchés pendant le jeu
        int ajoutes = AjouterShaders();

        // 5b. Réglages pour un jeu fluide sur les PC modestes : Direct3D 11 (plus léger que D3D12 pour ce jeu), ramasse-miettes incrémental
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
        PlayerSettings.gcIncremental = true;
        PlayerSettings.productName = "Noël 1975";

        // 6. Dossier de destination
        string dossier = EditorUtility.SaveFolderPanel("Dans quel dossier construire le jeu ?", "", "");
        if (string.IsNullOrEmpty(dossier)) return;
        string cible = Path.Combine(Path.Combine(dossier, NOM_JEU), NOM_JEU + ".exe");
        Directory.CreateDirectory(Path.GetDirectoryName(cible));

        // 7. Construction
        var options = new BuildPlayerOptions
        {
            scenes = new[] { SCENE_INTRO, SCENE_MAISON },
            locationPathName = cible,
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None
        };
        BuildReport rapport = BuildPipeline.BuildPlayer(options);
        var resume = rapport.summary;
        if (resume.result == BuildResult.Succeeded)
        {
            Debug.Log("Jeu construit : " + cible + " (" + (resume.totalSize / (1024 * 1024)) + " Mo, " + resume.totalTime.TotalSeconds.ToString("0") + " s" +
                      (ajoutes > 0 ? ", " + ajoutes + " shader(s) ajouté(s) aux Always Included Shaders" : "") + "). Pour le partager : compresse TOUT le dossier « " + NOM_JEU + " » en .zip.");
            EditorUtility.RevealInFinder(cible);
        }
        else
        {
            Debug.LogError("La construction a échoué (" + resume.result + ", " + resume.totalErrors + " erreur(s)). Regarde les messages rouges dans la Console juste au-dessus.");
            EditorUtility.DisplayDialog("Construire le jeu", "La construction a échoué : " + resume.totalErrors + " erreur(s). Ouvre la Console (Window > General > Console) pour les lire.", "OK");
        }
    }

    // Ajoute les shaders cherchés par Shader.Find pendant le jeu aux « Always Included Shaders » (Project Settings > Graphics)
    static int AjouterShaders()
    {
        int ajoutes = 0;
        var graphics = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
        if (graphics == null) return 0;
        var so = new SerializedObject(graphics);
        var liste = so.FindProperty("m_AlwaysIncludedShaders");
        if (liste == null) return 0;
        foreach (var nom in SHADERS)
        {
            var sh = Shader.Find(nom);
            if (sh == null) continue;
            bool present = false;
            for (int i = 0; i < liste.arraySize; i++)
                if (liste.GetArrayElementAtIndex(i).objectReferenceValue == sh) { present = true; break; }
            if (present) continue;
            liste.arraySize++;
            liste.GetArrayElementAtIndex(liste.arraySize - 1).objectReferenceValue = sh;
            ajoutes++;
        }
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        return ajoutes;
    }
}
