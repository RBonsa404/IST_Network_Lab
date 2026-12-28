#if !CLUB_LEGER
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Végétation tirée de vraies plantes scannées (Poly Haven, CC0), feuilles qui laissent passer le soleil, et ciel nuageux éclairé par le soleil du jeu.
public static partial class ImportCordon
{
    static readonly string[] FEUILLES = { "feuillage", "flamboyant", "bougainvillier", "fleurs", "palme" };
    public static void VegetationReelle()
    {
        F = new Fiche { dossier = "21-Quartier" }; foreach (var f in Directory.GetFiles("../Textures/37-Vegetation", "*_*.png")) if (!Path.GetFileName(f).StartsWith("apercu")) File.Copy(f, QU + "Textures/" + Path.GetFileName(f), true); File.Copy("../Blender/37-Vegetation/arbres.fbx", QU + "Modeles/arbres.fbx", true); AssetDatabase.Refresh();
        MatieresVille(); foreach (var n in new[] { "tronc", "branche" }) { var a = Surface(n, n, new Color(.86f, .82f, .78f), .6f, 1.3f); a.enableInstancing = true; EditorUtility.SetDirty(a); } FeuillesVivantes(); Nuages(); AssetDatabase.SaveAssets(); connusVille.Clear(); ArbresVille();
        AssetDatabase.SaveAssets(); EditorSceneManager.OpenScene(SCENE); VuesQuartier(); EditorSceneManager.OpenScene(SCENE_M); VuesVilleMaison(); Debug.Log("CORDON CONTROLE OK"); EditorApplication.Exit(0);
    }
    public static void CielVues() { F = new Fiche { dossier = "21-Quartier" }; Nuages(); AssetDatabase.SaveAssets(); EditorSceneManager.OpenScene(SCENE); VuesQuartier(); Debug.Log("CORDON CONTROLE OK"); EditorApplication.Exit(0); }
    /// Une feuille est mince : à contre-jour elle s'illumine en vert tendre. Sans cela, un arbre devant le soleil n'est qu'une tache noire.
    static void FeuillesVivantes()
    {
        var pr = AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>("Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/FoliageDiffusionProfile.asset"); if (!pr) throw new System.Exception("profil des feuilles introuvable");
        foreach (var n in FEUILLES)
        {
            string p = QU + "Textures/" + n + "_couleur.png"; var i = (TextureImporter)AssetImporter.GetAtPath(p); i.sRGBTexture = true; i.alphaIsTransparency = true; i.mipmapEnabled = true; i.mipMapsPreserveCoverage = true; i.alphaTestReferenceValue = .38f; i.wrapMode = TextureWrapMode.Clamp; i.maxTextureSize = 2048; i.anisoLevel = 4; i.textureCompression = TextureImporterCompression.CompressedHQ; i.SaveAndReimport();
            var a = Deja("21-Quartier", n); a.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(p)); a.SetFloat("_AlphaCutoffEnable", 1); a.SetFloat("_AlphaCutoff", .38f); a.SetFloat("_DoubleSidedEnable", 1); a.SetFloat("_DoubleSidedNormalMode", 2); a.SetFloat("_MaterialID", 5); a.SetFloat("_Smoothness", .12f); a.SetFloat("_TransmissionEnable", 1); a.SetFloat("_Thickness", .35f); a.SetFloat("_TransmissionMask", 1);
            HDMaterial.SetDiffusionProfile(a, pr); a.SetColor("_BaseColor", Color.white); a.enableInstancing = true; HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a);
        }
        foreach (var f in new[] { BA + "Ambiance.asset", QU + "Dehors.asset" }) { var v = AssetDatabase.LoadAssetAtPath<VolumeProfile>(f); if (!v.TryGet<DiffusionProfileList>(out var l)) { l = v.Add<DiffusionProfileList>(false); AssetDatabase.AddObjectToAsset(l, v); } l.active = true; l.diffusionProfiles.overrideState = true; l.diffusionProfiles.value = new[] { pr }.Concat((l.diffusionProfiles.value ?? new DiffusionProfileSettings[0]).Where(x => x && x != pr)).ToArray(); EditorUtility.SetDirty(l); EditorUtility.SetDirty(v); }
    }
    static void Nuages()
    {
        var carte = AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/Texture/DefaultCloudMap.png");
        foreach (var f in new[] { BA + "Ambiance.asset", QU + "Dehors.asset" })
        {
            var v = AssetDatabase.LoadAssetAtPath<VolumeProfile>(f); if (!v.TryGet<VisualEnvironment>(out var ve)) { ve = v.Add<VisualEnvironment>(false); AssetDatabase.AddObjectToAsset(ve, v); } ve.cloudType.overrideState = true; ve.cloudType.value = (int)CloudType.CloudLayer; if (!v.TryGet<CloudLayer>(out var c)) { c = v.Add<CloudLayer>(false); AssetDatabase.AddObjectToAsset(c, v); }
            c.active = true; c.opacity.Override(1); c.upperHemisphereOnly.Override(true); c.layers.Override(CloudMapMode.Double); c.resolution.Override(CloudResolution.CloudResolution2048);
            void Couche(CloudLayer.CloudMap m, float r, float g, float b, float al, float alt, float tourne, float ep, float vitesse) { m.cloudMap.Override(carte); m.opacityR.Override(r); m.opacityG.Override(g); m.opacityB.Override(b); m.opacityA.Override(al); m.altitude.Override(alt); m.rotation.Override(tourne); m.lighting.Override(true); m.steps.Override(8); m.thickness.Override(ep); m.distortionMode.Override(CloudDistortionMode.Procedural); m.scrollSpeed.Override(new WindParameter.WindParamaterValue { mode = WindParameter.WindOverrideMode.Custom, customValue = vitesse }); m.castShadows.Override(false); }
            Couche(c.layerA, .42f, 0, 0, 0, 2200, 40, .30f, 22); Couche(c.layerB, 0, 0, .30f, 0, 7000, 200, .05f, 45); // cumulus d'après-midi, puis un voile haut
            if (f.StartsWith(QU)) { if (v.TryGet<WhiteBalance>(out var wb)) { wb.temperature.Override(-20); EditorUtility.SetDirty(wb); } if (v.TryGet<ScreenSpaceAmbientOcclusion>(out var ao)) { ao.intensity.Override(1.1f); EditorUtility.SetDirty(ao); } if (v.TryGet<PhysicallyBasedSky>(out var ci)) { ci.groundTint.Override(new Color(.42f, .33f, .24f)); EditorUtility.SetDirty(ci); } if (v.TryGet<ColorAdjustments>(out var co)) { co.saturation.Override(8); EditorUtility.SetDirty(co); } } // l'œil s'habitue à la lumière du soir : le ciel reste bleu, l'ombre reste lisible
            EditorUtility.SetDirty(c); EditorUtility.SetDirty(ve); EditorUtility.SetDirty(v);
        }
    }
}
#endif
