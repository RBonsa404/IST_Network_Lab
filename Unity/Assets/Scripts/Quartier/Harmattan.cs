using UnityEngine;
#if !CLUB_LEGER
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
#endif

/// Le voile de poussière de décembre : le lointain pâlit et tire vers l'ocre. Posé avec le ciel, partout où il y a la ville.
public static class Harmattan
{
    public const float Visibilite = 3500; // mètres, jour ordinaire de saison (hypothèse) ; un épisode fort descend sous 500 m
    public const float Hauteur = 220;     // épaisseur de la couche pour l'image (hypothèse)
    static float Parcours => Visibilite / 3.912f; // loi de Koschmieder : à cette distance il reste 2 % de contraste
#if CLUB_LEGER
    public static void Poser(Transform chez) { RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 1 / Parcours; Suivre(Soir.Hauteur); }
    /// La brume prend la couleur du ciel bas : claire l'après-midi, orangée au couchant, presque noire la nuit.
    public static void Suivre(float h) { var nuit = new Color(.035f, .04f, .06f); var soir = new Color(.62f, .42f, .30f); var jour = new Color(.78f, .74f, .67f); RenderSettings.fogColor = h < 0 ? Color.Lerp(nuit, soir, Mathf.InverseLerp(-8, 0, h)) : Color.Lerp(soir, jour, Mathf.InverseLerp(0, 9, h)); }
    public static void Oter() => RenderSettings.fog = false;
#else
    static Volume v;
    public static void Poser(Transform chez)
    {
        if (v) return; var p = ScriptableObject.CreateInstance<VolumeProfile>(); var f = p.Add<Fog>(false); f.enabled.Override(true); f.meanFreePath.Override(Parcours); f.baseHeight.Override(0); f.maximumHeight.Override(Hauteur); f.maxFogDistance.Override(4000); f.colorMode.Override(FogColorMode.SkyColor); f.tint.Override(new Color(1, .93f, .82f)); f.enableVolumetricFog.Override(false);
        v = new GameObject("Harmattan").AddComponent<Volume>(); v.transform.SetParent(chez, false); v.isGlobal = true; v.priority = 20; v.sharedProfile = p;
    }
    public static void Suivre(float h) { } // la couleur vient du ciel lui-même
    public static void Oter() { if (v) Object.Destroy(v.gameObject); v = null; }
#endif
}
