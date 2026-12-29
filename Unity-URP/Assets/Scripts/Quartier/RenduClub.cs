#if CLUB_LEGER
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// Rendu léger (URP) : exposition selon l'endroit (dedans, dehors), lumière du ciel et niveau de qualité.
[ExecuteAlways]
public class RenduClub : Rendu
{
    /// Une pièce et le rang de son cube de reflets. Transmis à la main : dans cette version d'URP, une sonde chargée avec la scène reste noire.
    [Serializable] public struct Reflet { public Bounds piece; public Vector3 centre; } public CubemapArray reflets; public Reflet[] lieux; int[] rang; float[] loin; static readonly Vector4[] ra = new Vector4[8], rb = new Vector4[8], rc = new Vector4[8];
    void Refleter(Vector3 p)
    {
        int n = lieux == null || !reflets ? 0 : lieux.Length; if (n > 0 && (rang == null || rang.Length != n)) { rang = new int[n]; loin = new float[n]; }
        for (int i = 0; i < n; i++) { rang[i] = i; loin[i] = lieux[i].piece.SqrDistance(p); } if (n > 8) Array.Sort(loin, rang); n = Mathf.Min(8, n);
        for (int i = 0; i < n; i++) { var l = lieux[rang[i]]; ra[i] = l.piece.min; ra[i].w = rang[i]; rb[i] = l.piece.max; rc[i] = l.centre; }
        if (n > 0) { Shader.SetGlobalTexture("_ClubReflets", reflets); Shader.SetGlobalVectorArray("_ClubRefMin", ra); Shader.SetGlobalVectorArray("_ClubRefMax", rb); Shader.SetGlobalVectorArray("_ClubRefPos", rc); } Shader.SetGlobalFloat("_ClubRefs", n);
    }
    public UniversalRenderPipelineAsset moteur; public Bounds[] pieces; public float evDedans = 7.4f, evDehors = 12; public float blancDedans, blancDehors; Transform oeil; public static int Niveau { get; private set; } = 2; [Serializable] public class Heure { public float h; public Cubemap ciel; public Color soleil; public float[] sh; } public Heure[] heures; public Light soleil; public Material fond; float vuH = 99; /* degrés dont le soleil a tourné depuis la capture du ciel : le matin, il est à l'est */ static float Tour => Application.isPlaying ? (Soir.Actif ? Soir.Actif.tourne : 0) - (HeureJeu.Minutes < 720 ? 2 * Soir.Azimut.y : 0) : 0; float luminosite = 1; static readonly Vector4[] lp = new Vector4[4], lc = new Vector4[4];

    public static Vector3 Blanc(float t)
    {
        var c = ColorUtils.ColorBalanceToLMSCoeffs(t, 0); float l = .390405f + .549941f + .00892632f, m = .0708416f + .963172f + .00135775f, s = .0231082f + .128021f + .936245f; l *= c.x; m *= c.y; s *= c.z;
        var g = new Vector3(2.85847f * l - 1.62879f * m - .0248910f * s, -.210182f * l + 1.15820f * m + .000324281f * s, -.0418120f * l - .118169f * m + 1.06867f * s);
        return Vector3.Scale(g, Vector3.Lerp(Vector3.one, new Vector3(1.12f, .95f, 1), -t / 42)); // écart mesuré sur les murs avec la version complète, qui équilibre ses blancs dans un autre espace de couleurs
    }
    public void Regler(Vector3 p)
    {
        float d = 99; if (pieces != null) foreach (var b in pieces) d = Mathf.Min(d, Mathf.Sqrt(b.SqrDistance(p))); float w = Mathf.SmoothStep(0, 1, d / 2), ev = Mathf.Lerp(evDedans, Application.isPlaying ? Soir.Ev(Soir.Hauteur) : evDehors, w);
        Refleter(p); Shader.SetGlobalFloat("_ClubExpo", luminosite / (1.2f * Mathf.Pow(2, ev))); Shader.SetGlobalVector("_ClubGain", Blanc(Mathf.Lerp(blancDedans, blancDehors, w)));
    }
    public void Lieu()
    {
        if (pieces != null) { var a = new Vector4[12]; var b = new Vector4[12]; for (int i = 0; i < Mathf.Min(12, pieces.Length); i++) { a[i] = pieces[i].min - Vector3.one * .12f; b[i] = pieces[i].max + Vector3.one * .12f; } Shader.SetGlobalVectorArray("_ClubPieceMin", a); Shader.SetGlobalVectorArray("_ClubPieceMax", b); Shader.SetGlobalFloat("_ClubPieces", pieces.Length); }
        Ciel(Application.isPlaying ? Soir.Hauteur : 9);
    }
    /// Le ciel, sa lumière et le soleil à une hauteur donnée : fondu entre les deux captures voisines.
    public void Ciel(float h)
    {
        if (heures == null || heures.Length == 0) return; vuH = h; int i = 0; while (i < heures.Length - 2 && h < heures[i + 1].h) i++; Heure a = heures[i], b = heures[i + 1]; float u = Mathf.Clamp01((a.h - h) / (a.h - b.h));
        if (fond) { fond.SetTexture("_A", a.ciel); fond.SetTexture("_B", b.ciel); fond.SetFloat("_Fondu", u); float n = Mathf.InverseLerp(-3, -12, h); fond.SetFloat("_Etoiles", 9 * n); fond.SetColor("_Socle", new Color(.55f, .40f, .24f) * n); } RenderSettings.customReflectionTexture = u < .5f ? a.ciel : b.ciel;
        var sh = new SphericalHarmonicsL2(); for (int c = 0; c < 3; c++) for (int k = 0; k < 9; k++) sh[c, k] = Mathf.Lerp(a.sh[c * 9 + k], b.sh[c * 9 + k], u); float g = Mathf.InverseLerp(-3, -12, h); sh.AddAmbientLight(new Color(.16f, .15f, .17f) * g); float tr = Tour * Mathf.Deg2Rad, co = Mathf.Cos(tr), si = Mathf.Sin(tr); for (int c = 0; c < 3; c++) { float z = sh[c, 2], x = sh[c, 3]; sh[c, 3] = co * x + si * z; sh[c, 2] = co * z - si * x; } Shader.SetGlobalVector("_ClubTour", new Vector4(co, si)); RenderSettings.ambientMode = AmbientMode.Custom; RenderSettings.ambientProbe = sh; Vector4 L1(int c) => new Vector4(sh[c, 3], sh[c, 1], sh[c, 2], sh[c, 0] - sh[c, 6]); Shader.SetGlobalVector("_ClubCielR", L1(0)); Shader.SetGlobalVector("_ClubCielG", L1(1)); Shader.SetGlobalVector("_ClubCielB", L1(2)); // la nuit : lueur de la ville
        if (soleil) { soleil.transform.rotation = Quaternion.Euler(Mathf.Max(h, .3f), Soir.Azimut.y + Tour, 0); var E = Color.LerpUnclamped(a.soleil, b.soleil, u); if (h < -1.5f) { soleil.transform.rotation = Quaternion.Euler(48, -70, 0); E = new Color(.055f, .062f, .08f); } float m = Mathf.Max(E.r, E.g, E.b, 1e-4f); soleil.color = new Color(E.r / m, E.g / m, E.b / m).gamma; soleil.intensity = m; soleil.enabled = true; soleil.shadows = douces ? LightShadows.Soft : LightShadows.Hard; if (fond) fond.SetColor("_Soleil", h > -1 ? new Color(E.r, E.g, E.b) * 8000 : Color.black); } // passé le crépuscule, la même lumière devient la lune
    }
    void Lampes()
    {
        var s = Soir.Actif; int n = s ? Mathf.Min(4, s.Proches.Length) : 0; for (int i = 0; i < n; i++) { var f = s.Proches[i]; lp[i] = new Vector4(f.p.x, f.p.y, f.p.z, 1 / (f.portee * f.portee)); lc[i] = new Vector4(1, .70f, .38f, 0) * (f.candelas / Mathf.PI); lc[i].w = f.candelas > 1000 ? 1 : 0; } Shader.SetGlobalVectorArray("_ClubLampe", lp); Shader.SetGlobalVectorArray("_ClubLampeC", lc); Shader.SetGlobalFloat("_ClubLampes", n);
    }
    public void Choisir(int n) { var r = new Reglages(); r.Prendre(n); derniers = r; Appliquer(r); }
    protected override void Affiner() { if (moteur && Application.isPlaying) moteur.renderScale = Mathf.Clamp(Reglages.A.echelle * Fluide.Part, .4f, 1); }
    public override void Appliquer(Reglages r)
    {
        int n = Mathf.Clamp(r.ombres, 0, 3); if (r.halo || r.occlusion) n = Mathf.Max(n, 2); Niveau = n; var u = moteur; bool direct = n < 2; int o = Mathf.Clamp(r.ombres, 0, 3);
        // Un seul moteur de rendu, réglé à chaud. En changer en cours de route ferait perdre la lumière cuite des pièces.
        u.renderScale = Application.isPlaying ? Mathf.Clamp(r.echelle * Fluide.Part, .4f, 1) : 1; u.msaaSampleCount = new[] { 1, 2, 4 }[Mathf.Clamp(r.lissage, 0, 2)]; u.supportsHDR = !direct; u.mainLightShadowmapResolution = new[] { 256, 1024, 2048, 4096 }[o]; u.shadowCascadeCount = new[] { 2, 2, 3, 4 }[o]; u.shadowDistance = new[] { 10f, 40, 70, 130 }[o]; douces = o >= 2; if (soleil) soleil.shadows = douces ? LightShadows.Soft : LightShadows.Hard;
        foreach (var d in u.rendererDataList) if (d) foreach (var f in d.rendererFeatures) if (f) f.SetActive(n >= 2 && r.occlusion);
        void K(string k, bool oui) { if (oui) Shader.EnableKeyword(k); else Shader.DisableKeyword(k); } K("QUALITE_BAS", r.relief == 0); K("SANS_OMBRE", r.ombres == 0); K("TON_DIRECT", direct); Commun(r); luminosite = r.luminosite; if (halo == null && GetComponent<Volume>() is { } v && v.sharedProfile) v.sharedProfile.TryGet(out halo); if (halo != null) halo.active = r.halo;
        foreach (var c in Camera.allCameras) { var a = c.GetUniversalAdditionalCameraData(); a.renderPostProcessing = !direct; a.antialiasing = AntialiasingMode.None; a.renderShadows = r.ombres > 0; c.allowHDR = !direct; c.allowMSAA = u.msaaSampleCount > 1; }
    }
    Bloom halo; bool douces = true;
    protected override void OnEnable() { base.OnEnable(); if (Application.isPlaying && fond) RenderSettings.skybox = fond = Instantiate(fond); Lieu(); Regler(transform.position); }
    void Start() { if (!Application.isPlaying) return; var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-niveau"); if (i > 0) Choisir(int.Parse(a[i + 1])); else Appliquer(Reglages.A); i = Array.IndexOf(a, "-taille"); if (i > 0) { var t = a[i + 1].Split('x'); Screen.SetResolution(int.Parse(t[0]), int.Parse(t[1]), FullScreenMode.ExclusiveFullScreen); } }
    void LateUpdate() { if (!Application.isPlaying) return; if (Mathf.Abs(Soir.Hauteur - vuH) > .1f) Ciel(Soir.Hauteur); Lampes(); if (!oeil || !oeil.gameObject.activeInHierarchy) { oeil = Camera.main ? Camera.main.transform : null; if (oeil) Appliquer(derniers ?? Reglages.A); } if (oeil) Regler(oeil.position); } Reglages derniers;
}
#endif
