#if !CLUB_LEGER
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Rendu complet (HDRP) : applique les options de l'écran des paramètres, sans jamais retirer ce que la machine sait faire.
public class RenduComplet : Rendu
{
    VolumeProfile p; T Prendre<T>() where T : VolumeComponent { if (!p) { p = ScriptableObject.CreateInstance<VolumeProfile>(); var v = new GameObject("Reglages_image").AddComponent<Volume>(); v.transform.SetParent(transform); v.isGlobal = true; v.priority = 50; v.sharedProfile = p; } return p.TryGet<T>(out var c) ? c : p.Add<T>(false); }
    public override void Appliquer(Reglages r)
    {
        Commun(r); var ao = Prendre<ScreenSpaceAmbientOcclusion>(); ao.active = !r.occlusion; ao.intensity.Override(0); var bl = Prendre<Bloom>(); bl.active = !r.halo; bl.intensity.Override(0); var om = Prendre<HDShadowSettings>(); om.active = r.ombres < 3; om.maxShadowDistance.Override(new[] { 0, 25, 60, 130 }[Mathf.Clamp(r.ombres, 0, 3)]);
        var re = Prendre<ScreenSpaceReflection>(); re.active = r.reflets == 0; re.enabled.Override(false); re.enabledTransparent.Override(false); var cs = Prendre<ContactShadows>(); cs.active = !r.occlusion; cs.enable.Override(false); var br = Prendre<Fog>(); br.active = r.ombres == 0; br.enableVolumetricFog.Override(false);
        var ca = Prendre<ColorAdjustments>(); ca.active = Mathf.Abs(r.luminosite - 1) > .01f; ca.postExposure.Override(Mathf.Log(Mathf.Max(.25f, r.luminosite), 2));
        DynamicResolutionHandler.SetDynamicResScaler(() => r.echelle * 100, DynamicResScalePolicyType.ReturnsPercentage);
        foreach (var c in Camera.allCameras) if (c.TryGetComponent<HDAdditionalCameraData>(out var d)) { d.allowDynamicResolution = r.echelle < .99f; d.antialiasing = r.lissage == 0 ? HDAdditionalCameraData.AntialiasingMode.None : r.lissage == 1 ? HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing : HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing; }
    }
}
#endif
