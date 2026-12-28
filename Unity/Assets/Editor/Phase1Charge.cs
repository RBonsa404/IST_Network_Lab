using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Phase 1 : scène de charge et son exécutable de mesure.
public static class Phase1Charge
{
    const string D = "Assets/Etalonnage", Scene = D + "/Scene-de-charge.unity";

    static Texture2D Uni(string nom, Color32 c, bool normale)
    {
        string p = $"{D}/Textures/{nom}.png"; var t = new Texture2D(4, 4); var px = new Color32[16]; System.Array.Fill(px, c); t.SetPixels32(px);
        File.WriteAllBytes(p, t.EncodeToPNG()); AssetDatabase.ImportAsset(p);
        var i = (TextureImporter)AssetImporter.GetAtPath(p); i.sRGBTexture = false; if (normale) i.textureType = TextureImporterType.NormalMap; i.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }

    static Material Mat(string nom)
    {
        string p = $"{D}/Materiaux/{nom}.mat"; AssetDatabase.DeleteAsset(p); var m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, p); return m;
    }

    static void Bloc(string nom, Vector3 pos, Vector3 taille, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = nom; g.transform.position = pos; g.transform.localScale = taille; g.GetComponent<Renderer>().sharedMaterial = m;
    }

    static T Ajouter<T>(VolumeProfile p) where T : VolumeComponent
    {
        var c = p.Add<T>(true); c.hideFlags = HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(c, p); return c;
    }

    public static void Construire()
    {
        Directory.CreateDirectory(D + "/Textures"); Directory.CreateDirectory(D + "/Materiaux"); AssetDatabase.Refresh();
        PlayerSettings.enableFrameTimingStats = true;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var modele = Mat("Charge-modele");
        modele.SetTexture("_NormalMap", Uni("charge-normale", new Color32(128, 128, 255, 255), true)); modele.SetTexture("_MaskMap", Uni("charge-masque", new Color32(0, 255, 255, 128), false));
        HDMaterial.ValidateMaterial(modele);
        var mur = Mat("Charge-mur"); mur.SetColor("_BaseColor", new Color(.7f, .7f, .68f)); mur.SetFloat("_Smoothness", .45f); HDMaterial.ValidateMaterial(mur);

        Bloc("Sol", new Vector3(0, -.05f, 0), new Vector3(9, .1f, 9), mur); Bloc("Plafond", new Vector3(0, 3.05f, 0), new Vector3(9, .1f, 9), mur);
        Bloc("Mur fond", new Vector3(0, 1.5f, 2.2f), new Vector3(9, 3, .1f), mur); Bloc("Mur gauche", new Vector3(-4.3f, 1.5f, 0), new Vector3(.1f, 3, 9), mur);

        string cp = D + "/Charge-volume.asset"; AssetDatabase.DeleteAsset(cp); var p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, cp);
        var env = Ajouter<VisualEnvironment>(p); env.skyType.value = (int)SkyType.Gradient; env.skyAmbientMode.value = SkyAmbientMode.Dynamic;
        var ciel = Ajouter<GradientSky>(p); ciel.top.value = ciel.middle.value = ciel.bottom.value = Color.white * .3f; ciel.skyIntensityMode.value = SkyIntensityMode.Exposure; ciel.exposure.value = 8;
        var ex = Ajouter<Exposure>(p); ex.mode.value = ExposureMode.Fixed; ex.fixedExposure.value = 8;
        Ajouter<Tonemapping>(p).mode.value = TonemappingMode.ACES;
        AssetDatabase.SaveAssets();
        var v = new GameObject("Volume").AddComponent<Volume>(); v.isGlobal = true; v.priority = 10; v.sharedProfile = p;

        Lampe("Soleil", LightType.Directional, new Vector3(0, 3, 0), Quaternion.Euler(40, 30, 0), 400, LightUnit.Lux);
        for (int i = 0; i < 6; i++) // six luminaires, tous avec ombres
            Lampe("Luminaire " + i, LightType.Spot, new Vector3(-2.6f + i % 3 * 2.6f, 2.95f, -1.6f + i / 3 * 2f), Quaternion.Euler(90, 0, 0), 900, LightUnit.Candela);

        var c = new GameObject("Camera"); c.tag = "MainCamera"; var cam = c.AddComponent<Camera>(); var hd = c.AddComponent<HDAdditionalCameraData>();
        hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing; cam.nearClipPlane = .05f; cam.farClipPlane = 50; cam.fieldOfView = 60;
        c.transform.position = new Vector3(0, 1.6f, -4.2f); c.transform.LookAt(new Vector3(0, 1.2f, 0));
        new GameObject("Charge").AddComponent<ChargeEtalon>().modele = modele;
        EditorSceneManager.SaveScene(scene, Scene); AssetDatabase.SaveAssets();

        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = "Builds/Charge/Charge.exe", target = BuildTarget.StandaloneWindows64 });
        Debug.Log($"PHASE1 BUILD {r.summary.result} erreurs={r.summary.totalErrors}"); EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    static void Lampe(string nom, LightType type, Vector3 pos, Quaternion rot, float force, LightUnit unite)
    {
        var g = new GameObject(nom); g.transform.SetPositionAndRotation(pos, rot); var l = g.AddComponent<Light>(); l.type = type; g.AddComponent<HDAdditionalLightData>();
        if (type == LightType.Spot) { l.spotAngle = 110; l.range = 8; }
        l.lightUnit = unite; l.intensity = force; l.shadows = LightShadows.Soft;
    }
}
