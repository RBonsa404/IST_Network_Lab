using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Capture le ciel physique de HDRP à plusieurs hauteurs du soleil, en luminance réelle, et mesure l'éclairement du soleil. Sert à la version URP.
public static class CaptureCiel
{
    public static void Lancer()
    {
        string D = "E:/IST_Network_Lab/Unity-URP/Assets/Ciel/"; EditorSceneManager.OpenScene("Assets/Scenes/Club.unity"); foreach (var o in EditorSceneManager.GetActiveScene().GetRootGameObjects()) if (!o.GetComponentInChildren<Volume>() && !o.GetComponentsInChildren<Light>().Any(l => l.type == LightType.Directional)) o.SetActive(false);
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) r.enabled = false; foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false; foreach (var pv in Object.FindObjectsByType<ProbeVolume>(FindObjectsSortMode.None)) pv.enabled = false;
        var s = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional); s.lightmapBakeType = LightmapBakeType.Realtime; s.gameObject.SetActive(true); var g = new GameObject("Cam"); var cam = g.AddComponent<Camera>(); cam.fieldOfView = 90; cam.aspect = 1; cam.nearClipPlane = .05f; cam.farClipPlane = 1000; g.transform.position = new Vector3(0, 40, 0); var h = g.AddComponent<HDAdditionalCameraData>(); h.customRenderingSettings = true; h.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
        foreach (var f in new[] { FrameSettingsField.Postprocess, FrameSettingsField.ExposureControl, FrameSettingsField.SSAO, FrameSettingsField.Volumetrics }) { h.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)f] = true; h.renderingPathCustomFrameSettings.SetEnabled(f, false); }
        const int N = 128; var rt = new RenderTexture(N, N, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); cam.targetTexture = rt; var q = GameObject.CreatePrimitive(PrimitiveType.Quad); var m = new Material(Shader.Find("HDRP/Lit")); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0); m.SetFloat("_DoubleSidedEnable", 1); HDMaterial.ValidateMaterial(m); q.GetComponent<Renderer>().sharedMaterial = m; q.transform.localScale = Vector3.one * 4;
        Color[] Lire(int fois) { for (int i = 0; i < fois; i++) cam.Render(); RenderTexture.active = rt; var t = new Texture2D(N, N, TextureFormat.RGBAFloat, false, true); t.ReadPixels(new Rect(0, 0, N, N), 0, 0); t.Apply(); var c = t.GetPixels(); Object.DestroyImmediate(t); return c; }
        var faces = new[] { (Vector3.right, Vector3.up), (Vector3.left, Vector3.up), (Vector3.up, Vector3.back), (Vector3.down, Vector3.forward), (Vector3.forward, Vector3.up), (Vector3.back, Vector3.up) }; var js = new StringBuilder();
        foreach (float e in new[] { 9f, 6, 3, .5f, -3, -6, -10, -16 })
        {
            s.transform.rotation = Quaternion.Euler(e, 63, 0); q.SetActive(false); var tout = new Texture2D(N * 6, N, TextureFormat.RGBAFloat, false, true); float mx = 0;
            for (int k = 0; k < 6; k++) { g.transform.rotation = Quaternion.LookRotation(faces[k].Item1, faces[k].Item2); var c = Lire(k == 0 ? 6 : 1); mx = Mathf.Max(mx, c.Max(x => x.g)); tout.SetPixels(k * N, 0, N, N, c); }
            tout.Apply(); File.WriteAllBytes($"{D}ciel_{e:0.0}.exr".Replace(",", "."), tout.EncodeToEXR(Texture2D.EXRFlags.CompressZIP)); Object.DestroyImmediate(tout);
            // éclairement du soleil : plan blanc face au soleil, avec puis sans soleil
            q.SetActive(true); q.transform.position = g.transform.position + s.transform.forward * 1.5f; q.transform.rotation = Quaternion.LookRotation(s.transform.forward); g.transform.rotation = q.transform.rotation; var ombre = s.shadows; s.shadows = LightShadows.None; Color Moy() { var c = Lire(4); return c[N / 2 * N + N / 2]; }
            var a = Moy(); var hl = s.GetComponent<HDAdditionalLightData>(); hl.affectDiffuse = false; hl.affectSpecular = false; var b = Moy(); hl.affectDiffuse = hl.affectSpecular = true; s.shadows = ombre; var d = (a - b) * Mathf.PI; var li = $"{e:0.0};{d.r:0.0};{d.g:0.0};{d.b:0.0};{b.r:0.0};{b.g:0.0};{b.b:0.0};{mx:0.0}"; js.AppendLine(li.Replace(",", ".")); Debug.Log("CORDON soleil " + li);
        }
        File.WriteAllText(D + "soleil.csv", js.ToString()); Debug.Log("CORDON CONTROLE OK"); EditorApplication.Exit(0);
    }
}
