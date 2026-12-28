#if !CLUB_LEGER
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Compare plusieurs réglages d'image sur les mêmes vues, sans rien enregistrer.
public static partial class ImportCordon
{
    /// Pose le réglage retenu dans les deux profils, dedans et dehors, puis photographie toutes les salles.
    public static void ImageClub()
    {
        foreach (var (f, ev, wb) in new[] { (BA + "Ambiance.asset", 6.8f, -42f), (QU + "Dehors.asset", 11.1f, 0f) })
        {
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(f); if (!p.TryGet<ColorAdjustments>(out var c)) { c = p.Add<ColorAdjustments>(false); AssetDatabase.AddObjectToAsset(c, p); }
            c.saturation.overrideState = true; c.saturation.value = 4; p.TryGet<Exposure>(out var e); e.fixedExposure.value = ev; p.TryGet<WhiteBalance>(out var w); w.temperature.value = wb; p.TryGet<Tonemapping>(out var t); t.mode.value = TonemappingMode.ACES; foreach (var k in p.components) EditorUtility.SetDirty(k); EditorUtility.SetDirty(p);
        }
        AssetDatabase.SaveAssets(); EditorSceneManager.OpenScene(SCENE_M); VuesMaison("decor-"); Debug.Log("CORDON CONTROLE OK"); EditorApplication.Exit(0);
    }

    public static void EssaiLumiere()
    {
        var hd = GraphicsSettings.currentRenderPipeline as HDRenderPipelineAsset; var so = new SerializedObject(hd); var ps = so.FindProperty("m_RenderPipelineSettings.supportSSR"); bool ssr0 = ps.boolValue; ps.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.OpenScene(SCENE_M); var cam = Camera.main; var de = Object.FindFirstObjectByType<Dehors>(); string d = Path.GetFullPath("../Rendus/34-Lumiere/"); Directory.CreateDirectory(d); var vg = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).First(v => v.name == "Volume"); var origine = vg.sharedProfile;
        foreach (var u in Object.FindObjectsByType<UniteCentrale>(FindObjectsSortMode.None)) { if (u.ecran) u.ecran.luminance = 120; if (!u.Allume) u.Appuyer(); }
        Vector3 P(float x, float y, int e, float h) => new(x - 18, e * ETAGE + h, 9 - y); var vues = new (string n, Vector3 a, Vector3 b, float f)[] { ("labo_a", P(2.4f, 11.6f, 1, 1.65f), P(10, 15.4f, 1, 1.1f), 66), ("couloir_1", P(20.6f, 9.9f, 1, 1.65f), P(10, 8.2f, 1, 1.5f), 66), ("hall", P(20.2f, 11.2f, 0, 1.65f), P(12.2f, 14.5f, 0, 1.3f), 66), ("cours", P(30.2f, 6.9f, 2, 1.65f), P(21.6f, 3.6f, 2, 1.2f), 66) };
        foreach (var (n, ev, wb, tm, contraste, sat, reflets) in new[] { ("a", 7.4f, -32f, TonemappingMode.Neutral, 0f, 0f, false), ("b", 7.4f, -42f, TonemappingMode.Neutral, 14f, 8f, true), ("c", 6.7f, -42f, TonemappingMode.ACES, 0f, 0f, true), ("d", 7.0f, -46f, TonemappingMode.ACES, -6f, 6f, true) })
        {
            var p = Object.Instantiate(origine); for (int i = 0; i < p.components.Count; i++) p.components[i] = Object.Instantiate(p.components[i]); vg.sharedProfile = p; T A<T>() where T : VolumeComponent { if (!p.TryGet<T>(out var c)) c = p.Add<T>(true); c.SetAllOverridesTo(true); return c; }
            if (p.TryGet<Exposure>(out var ex)) ex.fixedExposure.value = ev; if (p.TryGet<WhiteBalance>(out var w)) w.temperature.value = wb; if (p.TryGet<Tonemapping>(out var t)) t.mode.value = tm; var ca = A<ColorAdjustments>(); ca.postExposure.value = 0; ca.contrast.value = contraste; ca.saturation.value = sat; ca.hueShift.value = 0; ca.colorFilter.value = Color.white;
            if (reflets) { var r = A<ScreenSpaceReflection>(); r.enabled.value = true; r.quality.levelAndOverride = (1, false); }
            foreach (var v in vues) { cam.transform.SetPositionAndRotation(v.a, Quaternion.LookRotation(v.b - v.a)); cam.fieldOfView = v.f; var hc = cam.GetComponent<HDAdditionalCameraData>(); hc.customRenderingSettings = true; hc.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.SSR] = true; hc.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.SSR, reflets); de.Regler(v.a); Image(cam, d + v.n + "-" + n + ".png"); }
        }
        ps.boolValue = ssr0; so.ApplyModifiedPropertiesWithoutUndo(); Debug.Log("CORDON CONTROLE OK"); EditorApplication.Exit(0);
    }
}
#endif
