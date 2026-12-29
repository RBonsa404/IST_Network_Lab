using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Rendering.Universal;

/// Bascule du projet de HDRP vers URP : réglages, matières, ciel, scène.
public static partial class ImportCordon
{
    const string RE = "Assets/Rendu/";
    static UniversalRenderPipelineAsset Niveau(string nom, bool hdr, int msaa, float ech, int ombre, int casc, float dist, bool doux, bool ao)
    {
        string pr = RE + "Rendu_" + nom + ".asset", pa = RE + "Urp_" + nom + ".asset"; AssetDatabase.DeleteAsset(pr); AssetDatabase.DeleteAsset(pa); var d = ScriptableObject.CreateInstance<UniversalRendererData>(); d.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); AssetDatabase.CreateAsset(d, pr);
        if (ao) { var f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion")); f.name = "Occlusion"; AssetDatabase.AddObjectToAsset(f, d); d.rendererFeatures.Add(f); var sf = new SerializedObject(f); void P(string n, float v) { var q = sf.FindProperty("m_Settings." + n); if (q == null) { Debug.Log("CORDON occlusion sans " + n); return; } if (q.propertyType == SerializedPropertyType.Float) q.floatValue = v; else if (q.propertyType == SerializedPropertyType.Boolean) q.boolValue = v > 0; else q.intValue = (int)v; } P("Intensity", 1.6f); P("Radius", .35f); P("Downsample", 1); P("AfterOpaque", 0); P("DirectLightingStrength", 0); sf.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(d); }
        var u = UniversalRenderPipelineAsset.Create(d); AssetDatabase.CreateAsset(u, pa); u.supportsHDR = hdr; u.msaaSampleCount = msaa; u.renderScale = ech; u.shadowDistance = dist; u.shadowCascadeCount = casc; u.useSRPBatcher = true; u.supportsCameraDepthTexture = false; u.supportsCameraOpaqueTexture = false; u.upscalingFilter = UpscalingFilterSelection.Linear; u.shadowDepthBias = .6f; u.shadowNormalBias = .5f; var s = new SerializedObject(u);
        void B(string n, bool v) => s.FindProperty(n).boolValue = v; void I(string n, int v) => s.FindProperty(n).intValue = v; B("m_MainLightShadowsSupported", ombre > 0); I("m_MainLightShadowmapResolution", ombre > 0 ? ombre : 256); I("m_AdditionalLightsRenderingMode", 0); B("m_AdditionalLightShadowsSupported", false); B("m_SoftShadowsSupported", doux); I("m_LightProbeSystem", 1); B("m_ReflectionProbeAtlas", false); B("m_ReflectionProbeBlending", false); B("m_ReflectionProbeBoxProjection", hdr); B("m_SupportsLightCookies", false); B("m_MixedLightingSupported", false); B("m_SupportsTerrainHoles", false); B("m_SupportDataDrivenLensFlare", false); B("m_SupportScreenSpaceLensFlare", false); B("m_EnableLODCrossFade", false); B("m_UseAdaptivePerformance", false); I("m_ColorGradingMode", hdr ? 1 : 0); I("m_ProbeVolumeMemoryBudget", 512); s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(u); return u;
    }

    /// Passe une matière HDRP/Lit sur Club/Lit : mêmes réglages, mots-clés et mélange recalculés.
    static void Matiere(Material m, Shader s)
    {
        bool nu = m.shader.name == "HDRP/Unlit"; var cu_ = nu ? m.GetColor("_UnlitColor") : Color.black; // lumière déjà peinte : fond noir et mat, seule l'image émise compte
        m.shader = s; if (nu) { m.SetColor("_BaseColor", cu_); m.SetTexture("_BaseColorMap", null); m.SetTexture("_NormalMap", null); m.SetTexture("_MaskMap", null); m.SetTexture("_DetailMap", null); m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", 0); } bool tr = m.GetFloat("_SurfaceType") > .5f, tro = m.GetFloat("_AlphaCutoffEnable") > .5f, db = m.GetFloat("_DoubleSidedEnable") > .5f; m.shaderKeywords = new string[0]; void K(string k, bool v) { if (v) m.EnableKeyword(k); }
        K("_NORMALMAP", m.GetTexture("_NormalMap")); K("_MASKMAP", m.GetTexture("_MaskMap")); K("_DETAIL_MAP", m.GetTexture("_DetailMap")); K("_EMISSIVE_COLOR_MAP", m.GetTexture("_EmissiveColorMap")); K("_ALPHATEST_ON", tro); K("_SURFACE_TYPE_TRANSPARENT", tr);
        m.SetFloat("_SrcBlend", 1); m.SetFloat("_DstBlend", tr ? 10 : 0); m.SetFloat("_ZWrite", tr ? 0 : 1); m.SetFloat("_CullMode", db ? 0 : 2); m.renderQueue = tr ? 3000 : tro ? 2450 : 2000; m.SetOverrideTag("RenderType", tr ? "Transparent" : tro ? "TransparentCutout" : "Opaque"); m.SetShaderPassEnabled("ShadowCaster", !tr); m.enableInstancing = false; string ou = AssetDatabase.GetAssetPath(m); m.SetFloat("_Eclat", ou.Contains("20-Personnages") || ou.Contains("22-Humains") ? 1.4f : 1); /* mesuré à côté de la version complète, où les lampes éclairent aussi les personnages en direct */ EditorUtility.SetDirty(m);
    }

    /// Une bande de six faces cuite par Unity devient un cube lisible tel quel par la matière ; l'import automatique rendait du noir. Éclats bornés à 5 000 nits.
    static Cubemap Cube(string f)
    {
        var i = (TextureImporter)AssetImporter.GetAtPath(f); i.textureShape = TextureImporterShape.Texture2D; i.isReadable = true; i.npotScale = TextureImporterNPOTScale.None; i.mipmapEnabled = false; i.sRGBTexture = false; i.textureCompression = TextureImporterCompression.Uncompressed; i.SaveAndReimport(); var t = AssetDatabase.LoadAssetAtPath<Texture2D>(f); int n = t.height; if (t.width != 6 * n) throw new System.Exception($"reflet {t.width}x{t.height}");
        var cu = new Cubemap(n, TextureFormat.RGBAHalf, true); float tot = 0; for (int k = 0; k < 6; k++) { var p = t.GetPixels(k * n, 0, n, n); var q = new Color[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var c = p[y * n + x]; float m = Mathf.Max(c.r, c.g, c.b, 1e-4f); if (m > 5000) c *= 5000 / m; c.a = 1; tot += c.g; q[(n - 1 - y) * n + x] = c; } cu.SetPixels(q, (CubemapFace)k); }
        cu.Apply(true); cu.SmoothEdges(2); cu.Apply(true); Rugosite(cu); cu.wrapMode = TextureWrapMode.Clamp; cu.filterMode = FilterMode.Trilinear; string a = f.Replace(".exr", ".asset"); AssetDatabase.DeleteAsset(a); AssetDatabase.CreateAsset(cu, a); if (tot / (6 * n * n) < 1) V("reflet " + f, false, "vide"); return cu;
    }
    /// Chaque réduction du cube reçoit le flou de sa rugosité (lobe GGX, n = v = r ; Karis, « Real Shading in Unreal Engine 4 »), selon la règle rugosité vers niveau d'URP (6 niveaux). De simples moyennes laissaient des éclats nets sur la peau.
    static Vector4[] Directions(int n)
    {
        var d = new Vector4[6 * n * n]; for (int k = 0; k < 6; k++) for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float u = (x + .5f) / n * 2 - 1, v = (y + .5f) / n * 2 - 1; var a = k == 0 ? new Vector3(1, -v, -u) : k == 1 ? new Vector3(-1, -v, u) : k == 2 ? new Vector3(u, 1, v) : k == 3 ? new Vector3(u, -1, -v) : k == 4 ? new Vector3(u, -v, 1) : new Vector3(-u, -v, -1);
            float l = a.magnitude; a /= l; d[(k * n + y) * n + x] = new Vector4(a.x, a.y, a.z, 1 / (l * l * l)); // w : angle solide
        }
        return d;
    }
    static void Rugosite(Cubemap cu)
    {
        const int S = 2; int ns = cu.width >> S; var src = new Color[6 * ns * ns]; for (int k = 0; k < 6; k++) cu.GetPixels((CubemapFace)k, S).CopyTo(src, k * ns * ns); var ds = Directions(ns);
        for (int m = S; m < cu.mipmapCount; m++)
        {
            int n = Mathf.Max(1, cu.width >> m); float pr = (1.7f - Mathf.Sqrt(2.89f - 2.8f * Mathf.Min(m, 6) / 6f)) / 1.4f, al = Mathf.Max(pr * pr, 1e-3f), a2 = al * al; var dn = Directions(n); var res = new Color[dn.Length];
            System.Threading.Tasks.Parallel.For(0, dn.Length, i =>
            {
                float r = 0, g = 0, b = 0, w = 0; var o = dn[i]; for (int j = 0; j < ds.Length; j++) { var e = ds[j]; float c = o.x * e.x + o.y * e.y + o.z * e.z; if (c <= 0) continue; float q = (1 + c) * .5f * (a2 - 1) + 1, p = c * e.w * a2 / (q * q); r += src[j].r * p; g += src[j].g * p; b += src[j].b * p; w += p; }
                res[i] = new Color(r / w, g / w, b / w, 1);
            });
            for (int k = 0; k < 6; k++) { var f = new Color[n * n]; System.Array.Copy(res, k * n * n, f, 0, n * n); cu.SetPixels(f, (CubemapFace)k, m); }
        }
        cu.Apply(false);
    }
    static Cubemap Ciel(string h, Vector3 soleil, out float[] sh)
    {
        string f = $"Assets/Ciel/ciel_{h}.exr", c = $"Assets/Ciel/Ciel_{h.Replace(".0", "").Replace(".", "_")}.asset"; var i = (TextureImporter)AssetImporter.GetAtPath(f); i.isReadable = true; i.npotScale = TextureImporterNPOTScale.None; i.mipmapEnabled = false; i.sRGBTexture = false; i.textureCompression = TextureImporterCompression.Uncompressed; i.maxTextureSize = 1024; i.SaveAndReimport(); var t = AssetDatabase.LoadAssetAtPath<Texture2D>(f); int n = t.height; if (t.width != 6 * n) throw new System.Exception($"ciel {t.width}x{t.height}");
        var fa = new[] { (Vector3.right, Vector3.up), (Vector3.left, Vector3.up), (Vector3.up, Vector3.back), (Vector3.down, Vector3.forward), (Vector3.forward, Vector3.up), (Vector3.back, Vector3.up) }; var cu = new Cubemap(n, TextureFormat.RGBAHalf, true); var sp = new SphericalHarmonicsL2();
        for (int k = 0; k < 6; k++)
        {
            var p = t.GetPixels(k * n, 0, n, n); var q = new Color[n * n]; var (av, ha) = fa[k]; var dr = Vector3.Cross(ha, av);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) / n * 2 - 1, v = (y + .5f) / n * 2 - 1; var di = (av + dr * u + ha * v).normalized; var col = p[y * n + x];
                if (Vector3.Angle(di, soleil) < 2.2f) { int x2 = Mathf.Clamp(x + (x < n / 2 ? 4 : -4), 0, n - 1); col = p[y * n + x2]; } // le disque est dessiné par le shader, le soleil éclaire par sa lumière
                col.a = 1; q[(n - 1 - y) * n + x] = col; float om = 4f / (n * n) / Mathf.Pow(1 + u * u + v * v, 1.5f); sp.AddDirectionalLight(di, new Color(col.r, col.g, col.b), om / Mathf.PI);
            }
            cu.SetPixels(q, (CubemapFace)k);
        }
        cu.Apply(true); AssetDatabase.DeleteAsset(c); AssetDatabase.CreateAsset(cu, c); sh = new float[27]; for (int a = 0; a < 3; a++) for (int b = 0; b < 9; b++) sh[a * 9 + b] = sp[a, b]; return cu;
    }

    public static void VersUrp()
    {
        F = new Fiche { dossier = "22-Leger" }; Directory.CreateDirectory("../Rendus/22-Leger"); var pr = AssetDatabase.LoadAssetAtPath<VolumeProfile>(BA + "Ambiance.asset"); var pd = AssetDatabase.LoadAssetAtPath<VolumeProfile>(QU + "Dehors.asset"); float V1(VolumeProfile p) { p.TryGet<UnityEngine.Rendering.HighDefinition.Exposure>(out var e); return e.fixedExposure.value; } float V2(VolumeProfile p) { p.TryGet<UnityEngine.Rendering.HighDefinition.WhiteBalance>(out var w); return w ? w.temperature.value : 0; } float e1 = V1(pr), e2 = V1(pd), b1 = V2(pr), b2 = V2(pd);
        foreach (var x in new[] { "Bas", "Moyen", "Eleve", "Ultra" }) { AssetDatabase.DeleteAsset(RE + "Urp_" + x + ".asset"); AssetDatabase.DeleteAsset(RE + "Rendu_" + x + ".asset"); } var ni = Niveau("Club", true, 4, 1, 2048, 3, 70, true, true); /* un seul moteur, réglé à chaud : en changer perd la lumière cuite */ GraphicsSettings.defaultRenderPipeline = ni; int qn = QualitySettings.names.Length; for (int i = 0; i < qn; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = ni; } AssetDatabase.SaveAssets();
        var sh = Shader.Find("Club/Lit"); V("matière compilée", sh && !ShaderUtil.ShaderHasError(sh) && !ShaderUtil.ShaderHasError(Shader.Find("Club/Ciel")), sh ? "Club/Lit" : "absente"); foreach (var m in ShaderUtil.GetShaderMessages(sh)) Debug.Log($"CORDON shader {m.message} {m.file}:{m.line}"); int nm = 0; foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets" })) { var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); if (!m.shader.name.StartsWith("HDRP/")) continue; Matiere(m, sh); nm++; } AssetDatabase.SaveAssets(); V("matières converties", nm > 170, $"{nm}");
        RenduClub.Heure[] hs = null; Material mc = null; VolumeProfile vp = null; Cubemap cu = null; UnityEngine.SceneManagement.Scene sc = default; T[] Tous<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None); 
        foreach (var chemin in new[] { SCENE, SCENE_M }.Where(File.Exists))
        {
        sc = EditorSceneManager.OpenScene(chemin); var de = Tous<Dehors>().First(); var pi = de.pieces; var lieux = de.pieces; if (pi.Length > 12) pi = pi.GroupBy(b => Mathf.RoundToInt(b.min.y / 3.6f)).Select(q => { var b = q.First(); foreach (var x in q) b.Encapsulate(x); return b; }).ToArray(); /* un grand bâtiment : un volume par étage */ Object.DestroyImmediate(de);
        foreach (var x in Tous<Volume>()) Object.DestroyImmediate(x.gameObject); foreach (var x in Tous<StaticLightingSky>()) Object.DestroyImmediate(x.gameObject); foreach (var x in Tous<HDAdditionalLightData>()) Object.DestroyImmediate(x); foreach (var x in Tous<HDAdditionalCameraData>()) Object.DestroyImmediate(x); foreach (var x in Tous<HDAdditionalReflectionData>()) Object.DestroyImmediate(x);
        foreach (var x in Tous<Rendu>()) Object.DestroyImmediate(x.gameObject); var sr = Tous<Soir>().First(); if (sr.lune) Object.DestroyImmediate(sr.lune.gameObject); foreach (var f in sr.feux) if (f.source) { Object.DestroyImmediate(f.source.gameObject); f.source = null; } sr.soleil = null; EditorUtility.SetDirty(sr); // la lune et les lampes sont calculées par la matière
        var so = Tous<Light>().First(l => l.name == "Soleil"); so.useColorTemperature = false; var E = new Vector3(39357.9f, 22343f, 8645.7f) / Mathf.PI; float mx = E.x; so.color = new Color(E.x / mx, E.y / mx, E.z / mx).gamma; so.intensity = mx; GraphicsSettings.lightsUseLinearIntensity = true; so.shadows = LightShadows.Soft; so.gameObject.AddComponent<UniversalAdditionalLightData>();
        if (hs == null) { var ls = File.ReadAllLines("Assets/Ciel/soleil.csv").Where(l => l.Contains(';')).ToArray(); hs = new RenduClub.Heure[ls.Length]; for (int i = 0; i < ls.Length; i++) { var q = ls[i].Split(';').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); var d = Quaternion.Euler(q[0], Soir.Azimut.y, 0) * Vector3.back; hs[i] = new RenduClub.Heure { h = q[0], ciel = Ciel(q[0].ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), q[0] > -2 ? d : Vector3.down, out var spc), soleil = new Color(q[1], q[2], q[3]) / Mathf.PI, sh = spc }; }
        cu = hs[0].ciel; mc = new Material(Shader.Find("Club/Ciel")); mc.SetTexture("_A", cu); mc.SetTexture("_B", cu); mc.SetColor("_Soleil", new Color(E.x, E.y, E.z) * 8000); AssetDatabase.DeleteAsset(RE + "Ciel.mat"); AssetDatabase.CreateAsset(mc, RE + "Ciel.mat"); }
        RenderSettings.skybox = mc; RenderSettings.sun = so; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = cu; RenderSettings.reflectionIntensity = 1; RenderSettings.fog = false;
        var go = new GameObject("Rendu"); var r = go.AddComponent<RenduClub>(); r.moteur = ni; r.pieces = pi; r.evDedans = e1; r.evDehors = e2; r.blancDedans = b1; r.blancDehors = b2; r.heures = hs; r.soleil = so; r.fond = mc; Debug.Log($"CORDON exposition {e1} / {e2}, blancs {b1} / {b2}");
        if (!vp) { vp = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.DeleteAsset(RE + "Image.asset"); AssetDatabase.CreateAsset(vp, RE + "Image.asset"); var to = vp.Add<UnityEngine.Rendering.Universal.Tonemapping>(true); to.mode.value = UnityEngine.Rendering.Universal.TonemappingMode.ACES; /* même courbe que la version complète */ AssetDatabase.AddObjectToAsset(to, vp); var co = vp.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true); co.postExposure.value = 0; co.saturation.value = 4; AssetDatabase.AddObjectToAsset(co, vp); var bl = vp.Add<UnityEngine.Rendering.Universal.Bloom>(true); bl.intensity.value = .12f; bl.threshold.value = 1.1f; bl.scatter.value = .6f; AssetDatabase.AddObjectToAsset(bl, vp); }
        var vo = go.AddComponent<Volume>(); vo.isGlobal = true; vo.sharedProfile = vp;
        r.Lieu(); r.enabled = false; Shader.SetGlobalFloat("_ClubExpo", 1); Shader.SetGlobalVector("_ClubGain", Vector4.one); Shader.DisableKeyword("TON_DIRECT"); Shader.DisableKeyword("QUALITE_BAS"); Shader.SetGlobalFloat("_ClubRefs", 0); Directory.CreateDirectory(RE + "Reflets"); var cubes = new System.Collections.Generic.List<Cubemap>(); var lr = new System.Collections.Generic.List<RenduClub.Reflet>(); var caches = Tous<Renderer>().Where(x => x.enabled && (x.lightmapIndex < 0 || x.lightmapIndex >= 65534) && lieux.Any(b => b.Contains(x.bounds.center)) && !x.sharedMaterials.Any(m => m && m.HasProperty("_EmissiveColor") && m.GetColor("_EmissiveColor").maxColorComponent > .01f)).ToArray(); foreach (var x in caches) x.enabled = false; Debug.Log($"CORDON reflets : {caches.Length} objets mobiles masqués le temps du calcul"); // éclairés par les sondes, ils y seraient dix fois trop clairs
        bool asy = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = false; bool chaud = false; /* le premier reflet partait avant que les matières soient compilées : une face bleue */
        foreach (var p in Tous<ReflectionProbe>()) { p.mode = ReflectionProbeMode.Baked; p.hdr = true; p.resolution = 128; p.boxProjection = true; p.intensity = 1; var o = p.transform.position; var dans = lieux.Where(b => b.Contains(o)).OrderBy(b => b.size.x * b.size.y * b.size.z).ToArray(); if (dans.Length > 0) { p.size = dans[0].size + Vector3.one * .1f; p.center = dans[0].center - o; }
            string ex = RE + "Reflets/" + sc.name + "_" + p.name.Replace("/", "-") + ".exr"; if (!chaud) { chaud = true; Lightmapping.BakeReflectionProbe(p, ex); } bool ok2 = Lightmapping.BakeReflectionProbe(p, ex); var tx = Cube(ex); if (tx) { int faux = 0; for (int k = 0; k < 6; k++) foreach (var c in tx.GetPixels((CubemapFace)k)) if (c.b > 2000 && c.r + c.g < 200) faux++; if (faux > 0) V("reflet " + p.name, false, faux + " points bleu pur : matières non compilées"); } cubes.Add(tx); lr.Add(new RenduClub.Reflet { piece = new Bounds(o + p.center, p.size), centre = o }); if (!ok2 || !tx || dans.Length == 0) V("reflet " + p.name, false, $"cuit {ok2}, texture {tx}, pièce {dans.Length}"); }
        ShaderUtil.allowAsyncCompilation = asy; foreach (var x in caches) x.enabled = true; foreach (var p in Tous<ReflectionProbe>()) Object.DestroyImmediate(p); if (cubes.Count > 0) { var ca = new CubemapArray(128, cubes.Count, TextureFormat.RGBAHalf, true); for (int c = 0; c < cubes.Count; c++) for (int k = 0; k < 6; k++) for (int m = 0; m < ca.mipmapCount; m++) ca.SetPixelData(cubes[c].GetPixelData<ulong>(m, (CubemapFace)k), m, (CubemapFace)k, c); ca.wrapMode = TextureWrapMode.Clamp; ca.filterMode = FilterMode.Trilinear; ca.Apply(false, false); string na = RE + "Reflets/" + sc.name + "_pieces.asset"; AssetDatabase.DeleteAsset(na); AssetDatabase.CreateAsset(ca, na); AssetDatabase.SaveAssets(); long oc = new FileInfo(na).Length; V("reflets enregistrés " + sc.name, oc > cubes.Count * 1000000L, $"{oc / 1000000} Mo"); r.reflets = ca; r.lieux = lr.ToArray(); EditorUtility.SetDirty(r); } V("reflets de " + sc.name, cubes.Count > 5, $"{cubes.Count} pièces"); r.enabled = true;
        EditorSceneManager.SaveScene(sc); AssetDatabase.SaveAssets();
        }
        ScenesDuJeu(); sc = EditorSceneManager.OpenScene(SCENE); LegerVues(false);
    }

    /// Vues de contrôle aux quatre niveaux, aux points de la mesure.
    public static void LegerVuesSeules() { F = new Fiche { dossier = "22-Leger" }; EditorSceneManager.OpenScene(SCENE); LegerVues(true); }
    static void LegerVues(bool court)
    {
        int nv = -1; if (int.TryParse(System.Environment.GetEnvironmentVariable("NIVEAU"), out var nn)) nv = nn; var r = Object.FindFirstObjectByType<RenduClub>(); var cg = new GameObject("CamVue"); var cam = cg.AddComponent<Camera>(); cam.nearClipPlane = .03f; cam.farClipPlane = 600; cam.fieldOfView = 62; foreach (var u in Object.FindObjectsByType<UniteCentrale>(FindObjectsSortMode.None)) if (!u.Allume) u.Appuyer(); foreach (var c in Object.FindObjectsByType<CableSouple>(FindObjectsSortMode.None)) if (c.memoire.Length > 6) c.Reposer();
        var vs = new (string n, Vector3 p, float t)[] { ("salle_est", W(18.2f, 8.2f), 8), ("salle_milieu", W(13, 4.1f), 10), ("couloir", W(13, 10), 5), ("local", W(22.5f, 7.2f), 5), ("hall", W(3.6f, 11.5f), 5), ("cour", W(-9, 13), 0), ("classes", W(10, 16.5f), 0) };
        foreach (int n in nv >= 0 ? new[] { nv } : new[] { 0, 1, 2 }) { r.Choisir(n); var lu = Object.FindFirstObjectByType<RenduClub>().soleil; var ua = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; Debug.Log($"CORDON niveau {n} : {ua.name}, ombres {ua.supportsMainLightShadows} {ua.mainLightShadowmapResolution} à {ua.shadowDistance} m, soleil {lu.shadows} {lu.enabled} {lu.intensity}, camera {cam.GetUniversalAdditionalCameraData().renderShadows}"); foreach (var (nom, p, t) in vs) { cg.transform.SetPositionAndRotation(p + Vector3.up * 1.62f, Quaternion.Euler(t, 20, 0)); r.Regler(cg.transform.position); Image(cam, Path.GetFullPath($"../Rendus/22-Leger/{nom}_{n}.png")); } } Object.DestroyImmediate(cg); r.Choisir(2);
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }

    public static void JeuUrp()
    {
        F = new Fiche { dossier = "22-Leger" }; bool il = System.Environment.GetEnvironmentVariable("ESSAI") != "1"; bool rel = System.Environment.GetEnvironmentVariable("PROFILEUR") == "1"; string so = rel ? "Builds/Mesure" : il ? "Builds/Club" : "Builds/Essai"; System.IO.Directory.CreateDirectory(so); PlayerSettings.enableFrameTimingStats = true; PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, il ? ScriptingImplementation.IL2CPP : ScriptingImplementation.Mono2x); var scs = new[] { LANCE, SCENE, SCENE_M }.Where(File.Exists).ToArray(); EditorBuildSettings.scenes = scs.Select(x => new EditorBuildSettingsScene(x, true)).ToArray();
        var b = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scs, locationPathName = so + "/IST Network Lab.exe", target = BuildTarget.StandaloneWindows64, options = rel ? BuildOptions.Development : BuildOptions.None }); V("exécutable", b.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded, $"{b.summary.totalSize / 1e6:F0} Mo, {b.summary.totalErrors} erreurs"); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
