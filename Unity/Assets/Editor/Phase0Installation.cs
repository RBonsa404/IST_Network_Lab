using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Phase 0 : règle le projet HDRP et produit l'exécutable Windows vide de contrôle.
public static class Phase0Installation
{
    const string Reglages = "Assets/Reglages";
    const string Scene = "Assets/Scenes/Controle-installation.unity";
    const string Exe = "Builds/Controle/ISTNetworkLab.exe";

    public static void Regler()
    {
        Directory.CreateDirectory(Reglages);
        Directory.CreateDirectory("Assets/Scenes");
        AssetDatabase.Refresh();

        var chemin = Reglages + "/HDRP.asset";
        var hdrp = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(chemin);
        if (hdrp == null)
        {
            hdrp = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
            AssetDatabase.CreateAsset(hdrp, chemin);
        }
        GraphicsSettings.defaultRenderPipeline = hdrp;
        QualitySettings.renderPipeline = null; // tous les niveaux suivent le réglage par défaut

        PlayerSettings.companyName = "DEDSEC TECHNOLOGIES";
        PlayerSettings.productName = "IST Network Lab";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D12 });
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP);
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, Scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("PHASE0 REGLAGES OK pipeline=" + GraphicsSettings.currentRenderPipeline?.GetType().Name);
    }

    public static void Construire()
    {
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = Exe,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        Debug.Log($"PHASE0 BUILD {r.summary.result} erreurs={r.summary.totalErrors} taille={r.summary.totalSize}");
        EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
