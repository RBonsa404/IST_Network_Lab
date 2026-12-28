#if !CLUB_LEGER
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Recherche du plus beau rendu : reflets, lumière renvoyée, ombres de contact, relief, netteté. Rien n'est enregistré.
public static partial class ImportCordon
{
    static void Photo(Camera cam, string f, int images)
    {
        const int W = 1920, H = 1080; var rt = new RenderTexture(W, H, 24, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB); cam.targetTexture = rt; cam.aspect = W / (float)H; for (int i = 0; i < images; i++) cam.Render();
        RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); RenderTexture.active = null; cam.targetTexture = null; File.WriteAllBytes(f, t.EncodeToPNG()); Object.DestroyImmediate(t); Object.DestroyImmediate(rt);
    }
    public static void EssaiBeaute()
    {
        var hd = GraphicsSettings.currentRenderPipeline as HDRenderPipelineAsset; string avant = File.ReadAllText(AssetDatabase.GetAssetPath(hd)); var so = new SerializedObject(hd); foreach (var n in new[] { "supportSSR", "supportSSGI" }) so.FindProperty("m_RenderPipelineSettings." + n).boolValue = true; so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.OpenScene(SCENE_M); var cam = Camera.main; var de = Object.FindFirstObjectByType<Dehors>(); string d = Path.GetFullPath("../Rendus/38-Beaute/essais/"); Directory.CreateDirectory(d); var vg = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).First(v => v.name == "Volume"); var origine = vg.sharedProfile; var pl = LireMaison();
        foreach (var u in Object.FindObjectsByType<UniteCentrale>(FindObjectsSortMode.None)) { if (u.ecran) u.ecran.luminance = 120; if (!u.Allume) u.Appuyer(); }
        foreach (var k in origine.components) Debug.Log($"CORDON profil {k.GetType().Name} actif {k.active} : " + string.Join(", ", k.parameters.Where(q => q.overrideState).Take(14).Select(q => q.ToString())));
        var lu = Object.FindObjectsByType<Light>(FindObjectsSortMode.None); Debug.Log($"CORDON lampes {lu.Length} : " + string.Join(", ", lu.GroupBy(l => $"{l.type} {l.lightmapBakeType} ombres {l.shadows}").Select(g => $"{g.Key} x{g.Count()}")));
        var vues = new (string cle, Vector3 a, Vector3 b, float f)[] { ("hall", new(2.2f, 1.6f, -2.2f), new(-5.5f, .9f, -7.5f), 60), ("cafeteria", new(-11.8f, 1.5f, 2.6f), new(-17, .9f, 7.5f), 60), ("labo_a", new(-8.6f, 5.2f, -2.4f), new(-14.5f, 4.5f, -7f), 60), ("serveurs", new(16.8f, 5.2f, 5.2f), new(6.5f, 4.7f, 5.0f), 60), ("couloir", new(16f, 1.6f, .3f), new(-10f, 1.1f, 0), 60) };
        foreach (var (n, eff, gi, taa) in new[] { ("0-actuel", false, false, false), ("1-reflets", true, false, false), ("2-renvoi", true, true, false), ("3-net", true, true, true) })
        {
            var p = Object.Instantiate(origine); for (int i = 0; i < p.components.Count; i++) p.components[i] = Object.Instantiate(p.components[i]); vg.sharedProfile = p; T A<T>() where T : VolumeComponent { if (!p.TryGet<T>(out var c)) c = p.Add<T>(false); c.active = true; return c; }
            if (eff)
            {
                var r = A<ScreenSpaceReflection>(); r.enabled.Override(true); r.quality.levelAndOverride = (2, false); r.usedAlgorithm.Override(ScreenSpaceReflectionAlgorithm.PBRAccumulation); r.minSmoothness = .35f;
                var ao = A<ScreenSpaceAmbientOcclusion>(); ao.intensity.Override(1.5f); ao.radius.Override(.9f); ao.directLightingStrength.Override(.25f); ao.quality.levelAndOverride = (2, false);
                var cs = A<ContactShadows>(); cs.enable.Override(true); cs.length.Override(.12f); cs.quality.levelAndOverride = (2, false); var mi = A<MicroShadowing>(); mi.enable.Override(true); mi.opacity.Override(.8f);
                var bl = A<Bloom>(); bl.intensity.Override(.12f); bl.scatter.Override(.6f); var lgg = A<LiftGammaGain>(); lgg.lift.Override(new Vector4(.98f, .99f, 1.03f, -.015f)); lgg.gain.Override(new Vector4(1.02f, 1, .97f, .02f)); var ca = A<ColorAdjustments>(); ca.contrast.Override(10); var vi = A<Vignette>(); vi.intensity.Override(.16f); vi.smoothness.Override(.5f);
            }
            if (gi) { var g = A<GlobalIllumination>(); g.enable.Override(true); g.quality.levelAndOverride = (2, false); }
            var hc = cam.GetComponent<HDAdditionalCameraData>(); hc.customRenderingSettings = true; void Fs(FrameSettingsField f, bool on) { hc.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)f] = true; hc.renderingPathCustomFrameSettings.SetEnabled(f, on); } Fs(FrameSettingsField.SSR, eff); Fs(FrameSettingsField.SSGI, gi); Fs(FrameSettingsField.ContactShadows, true);
            hc.antialiasing = taa ? HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing : HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing; hc.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High; hc.taaSharpenMode = HDAdditionalCameraData.TAASharpenMode.PostSharpen; hc.taaSharpenStrength = .6f;
            foreach (var v in vues) { cam.transform.SetPositionAndRotation(v.a, Quaternion.LookRotation(v.b - v.a)); cam.fieldOfView = v.f; de.Regler(v.a); Photo(cam, d + v.cle + "-" + n + ".png", 40); }
        }
        File.WriteAllText(AssetDatabase.GetAssetPath(hd), avant); Debug.Log("CORDON CONTROLE OK"); EditorApplication.Exit(0);
    }
}
#endif
