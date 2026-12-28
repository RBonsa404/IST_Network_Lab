using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;

/// Photographie l'ouverture à des instants choisis, sans construire le jeu.
public static partial class ImportCordon
{
    public static void EssaiOuverture()
    {
        AssetDatabase.Refresh(); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var cam = new GameObject("Oeil").AddComponent<Camera>(); var hd = cam.gameObject.AddComponent<HDAdditionalCameraData>(); hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color; hd.backgroundColorHDR = Kit.Nuit.linear; hd.customRenderingSettings = true; foreach (var f in new[] { FrameSettingsField.Postprocess, FrameSettingsField.ExposureControl }) { hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)f] = true; hd.renderingPathCustomFrameSettings.SetEnabled(f, false); }
        var rt = new RenderTexture(1920, 1080, 24, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB); cam.targetTexture = rt; var o = new GameObject("Toile", typeof(Canvas), typeof(CanvasScaler)); var c = o.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 10; var sc = o.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new(1920, 1080);
        var ou = Ouverture.Creer(o.transform, Logo("logo_club_sombre"), Logo("logo_ist_sombre"), Logo("logo_dedsec")); string d = "../Rendus/36-Ouverture"; Directory.CreateDirectory(d); var t = new Texture2D(1920, 1080, TextureFormat.RGB24, false); int n = 0;
        foreach (float s in new[] { .35f, .75f, 1.4f, 2.1f, 2.6f, 3.2f, 3.9f, 4.42f, 4.9f, 5.5f, 5.95f, 6.4f }) { ou.Regler(s); Canvas.ForceUpdateCanvases(); for (int i = 0; i < 3; i++) cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); t.Apply(); File.WriteAllBytes($"{d}/{++n:00}.png", t.EncodeToPNG()); }
        Debug.Log("CORDON CONTROLE OK"); EditorApplication.Exit(0);
    }
}
