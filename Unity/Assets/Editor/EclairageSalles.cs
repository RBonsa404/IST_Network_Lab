#if !CLUB_LEGER
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// L'éclairage d'un architecte d'intérieur : la lumière générale baisse, le mur à motifs est caressé par des spots chauds, un halo tombe sur les tables. Tout est cuit : rien ne coûte pendant le jeu.
public static partial class ImportCordon
{
    static Material MatSpot() { var a = MatSalle("Spot_noir"); a.SetColor("_BaseColor", new Color(.03f, .03f, .034f)); a.SetFloat("_Metallic", .6f); a.SetFloat("_Smoothness", .45f); return FiniSalle(a); }
    static Material MatLentille() { var a = MatSalle("Spot_lentille"); a.SetColor("_BaseColor", Color.white * .5f); a.SetColor("_EmissiveColor", new Color(1, .80f, .56f) * 2500); a.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; return FiniSalle(a); }
    static Mesh Cylindre(string n) { string f = SAL + "Modeles/" + n + ".asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(f); if (m) return m; var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); m = Object.Instantiate(g.GetComponent<MeshFilter>().sharedMesh); Object.DestroyImmediate(g); AssetDatabase.CreateAsset(m, f); return m; }
    static Light Cuite(Transform pa, string n, Vector3 p, Quaternion q, float cd, float angle, float interieur, float kelvin, float portee)
    {
        var o = new GameObject(n); o.transform.SetParent(pa, false); o.transform.SetPositionAndRotation(p, q); var l = o.AddComponent<Light>(); l.type = LightType.Spot; o.AddComponent<HDAdditionalLightData>(); l.spotAngle = angle; l.innerSpotAngle = interieur; l.range = portee; l.lightUnit = LightUnit.Candela; l.intensity = cd; l.useColorTemperature = true; l.color = Color.white; l.colorTemperature = kelvin; l.shadows = LightShadows.Soft; l.lightmapBakeType = LightmapBakeType.Baked; return l;
    }
    /// Lumière générale d'une salle, part de l'intensité d'origine.
    static float Fond(string cle) => cle switch { "cafeteria" or "hall" => .60f, "reunion" or "crise" => .62f, "supervision" => .55f, "polyvalente" or "club" => .68f, _ => .78f };
    /// Un mur foncé demande plus de lumière qu'un mur clair pour montrer ses motifs.
    static float Force(string cle) => cle switch { "hall" or "supervision" or "labo_a" or "labo_b" or "sansfil" or "club" => 4200, "securite" or "crise" or "tp1" or "tp2" => 2600, _ => 1500 };
    public static void EclairerSalles()
    {
        F = new Fiche { dossier = "38-Mobilier-salles" }; var scene = EditorSceneManager.OpenScene(SCENE_M); var pl = LireMaison(); foreach (var x in scene.GetRootGameObjects().Where(x => x.name == "Accents").ToArray()) Object.DestroyImmediate(x); var rac = new GameObject("Accents").transform;
        // abat-jour de cuivre brossé : le noir mat d'origine faisait un trou dans l'image
        { var a = MatSalle("modern_ceiling_lamp_01"); a.SetTexture("_BaseColorMap", null); a.SetTexture("_MaskMap", null); a.SetColor("_BaseColor", new Color(.72f, .40f, .24f)); a.SetFloat("_Metallic", .85f); a.SetFloat("_Smoothness", .52f); FiniSalle(a); }
        // sols : le carrelage et le parquet renvoient la lumière
        { var c = AssetDatabase.LoadAssetAtPath<Material>("Assets/Equipements/18-Batiment/Materiaux/Carrelage.mat"); c.SetFloat("_SmoothnessRemapMin", .35f); c.SetFloat("_SmoothnessRemapMax", .92f); HDMaterial.ValidateMaterial(c); EditorUtility.SetDirty(c); foreach (var n in new[] { "hall", "polyvalente", "cours" }) { var p = MatSalle("Sol_" + n); p.SetFloat("_SmoothnessRemapMin", .25f); p.SetFloat("_SmoothnessRemapMax", .80f); FiniSalle(p); } }
        var lum = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.type == LightType.Rectangle && l.lightmapBakeType == LightmapBakeType.Baked).ToArray(); int baisses = 0, spots = 0, halos = 0; var cy = Cylindre("Spot"); var noir = MatSpot(); var le = MatLentille();
        MeshRenderer Forme(Transform pa, string n, Material m, Vector3 p, Quaternion q, Vector3 s) { var o = new GameObject(n); o.transform.SetParent(pa, false); o.transform.SetPositionAndRotation(p, q); o.transform.localScale = s; o.AddComponent<MeshFilter>().sharedMesh = cy; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; GameObjectUtility.SetStaticEditorFlags(o, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic); return r; }
        foreach (var s in SALLES)
        {
            var p = pl.pieces.First(x => x.etage == s.e && x.nom.Normalize() == s.piece.Normalize()); var gr = new GameObject(s.piece).transform; gr.SetParent(rac, false); bool Dans(Vector3 v) => v.x > p.x0 && v.x < p.x1 && v.z > p.z0 && v.z < p.z1 && v.y > p.y && v.y < p.y + 3.4f;
            foreach (var l in lum.Where(l => Dans(l.transform.position))) { var b = PrefabUtility.GetCorrespondingObjectFromSource(l); float i0 = b ? b.intensity : l.intensity; l.intensity = i0 * Fond(s.cle); EditorUtility.SetDirty(l); PrefabUtility.RecordPrefabInstancePropertyModifications(l); baisses++; }
            float mur = s.mur == 'E' ? p.x1 : p.x0, vers = s.mur == 'E' ? 1 : -1, lon = p.z1 - p.z0; int nb = Mathf.Max(3, Mathf.RoundToInt(lon / 1.35f)); float x = mur - vers * 1.05f, h = p.y + 2.8f;
            for (int i = 0; i < nb; i++)
            {
                float z = p.z0 + lon * (i + .5f) / nb; if (pl.luminaires.Any(q => q.etage == s.e && Mathf.Abs(q.x - x) < .38f && Mathf.Abs(q.z - z) < .38f)) z += z > (p.z0 + p.z1) / 2 ? -.45f : .45f;
                var tete = new Vector3(x, h - .10f, z); var q_ = Quaternion.LookRotation(new Vector3(mur, p.y + 1.45f, z) - tete); Forme(gr, "Tige", noir, new(x, h - .035f, z), Quaternion.identity, new(.014f, .035f, .014f)); Forme(gr, "Corps", noir, tete, q_ * Quaternion.Euler(90, 0, 0), new(.075f, .062f, .075f)); Forme(gr, "Lentille", le, tete + q_ * Vector3.forward * .0615f, q_ * Quaternion.Euler(90, 0, 0), new(.058f, .001f, .058f));
                Cuite(gr, "Accent", tete + q_ * Vector3.forward * .08f, q_, Force(s.cle), 58, 16, 3300, 6); spots++;
            }
        }
        foreach (var t in GameObject.Find("Ambiance_salles").GetComponentsInChildren<LODGroup>().Where(t => t.name.StartsWith("modern_ceiling_lamp"))) { var b = t.GetLODs()[0].renderers[0].bounds; Cuite(rac, "Halo", new(b.center.x, b.min.y - .02f, b.center.z), Quaternion.Euler(90, 0, 0), 520, 128, 50, 2900, 4); halos++; }
        // reflets, ombres de contact, relief : posés dans les deux profils ; l'option existe dans le rendu
        var hd = GraphicsSettings.currentRenderPipeline as HDRenderPipelineAsset; var so = new SerializedObject(hd); so.FindProperty("m_RenderPipelineSettings.supportSSR").boolValue = true; so.ApplyModifiedProperties(); EditorUtility.SetDirty(hd);
        foreach (var f in new[] { BA + "Ambiance.asset", QU + "Dehors.asset" })
        {
            bool dedans = f.StartsWith(BA); var v = AssetDatabase.LoadAssetAtPath<VolumeProfile>(f); T A<T>() where T : VolumeComponent { if (!v.TryGet<T>(out var c)) { c = v.Add<T>(false); AssetDatabase.AddObjectToAsset(c, v); } c.active = true; EditorUtility.SetDirty(c); return c; }
            var r = A<ScreenSpaceReflection>(); r.enabled.Override(true); r.usedAlgorithm.Override(ScreenSpaceReflectionAlgorithm.PBRAccumulation); r.quality.levelAndOverride = (1, false); var cs = A<ContactShadows>(); cs.enable.Override(true); cs.length.Override(.10f); cs.quality.levelAndOverride = (1, false); var mi = A<MicroShadowing>(); mi.enable.Override(true); mi.opacity.Override(.7f);
            if (dedans) { var ao = A<ScreenSpaceAmbientOcclusion>(); ao.intensity.Override(1.5f); ao.directLightingStrength.Override(.25f); var bl = A<Bloom>(); bl.intensity.Override(.12f); bl.scatter.Override(.6f); var g = A<LiftGammaGain>(); g.lift.Override(new Vector4(.985f, .99f, 1.025f, -.010f)); g.gain.Override(new Vector4(1.015f, 1, .975f, .015f)); A<ColorAdjustments>().contrast.Override(8); }
            var vi = A<Vignette>(); vi.intensity.Override(.14f); vi.smoothness.Override(.5f); EditorUtility.SetDirty(v);
        }
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional)) { var h = l.GetComponent<HDAdditionalLightData>(); h.useContactShadow.useOverride = true; h.useContactShadow.@override = true; EditorUtility.SetDirty(h); }
        V("éclairage des salles", baisses > 60 && spots > 60, $"{baisses} plafonniers adoucis, {spots} spots de mur, {halos} halos de table"); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
    /// Le bâtiment du club, vu à hauteur d'homme.
    public static void VoirClub()
    {
        EditorSceneManager.OpenScene(SCENE); string d = Path.GetFullPath("../Rendus/38-Beaute/club/"); Directory.CreateDirectory(d); var cam = Camera.main; if (!cam) { cam = new GameObject("Cam").AddComponent<Camera>(); cam.gameObject.AddComponent<HDAdditionalCameraData>(); } cam.nearClipPlane = .03f; var de = Object.FindFirstObjectByType<Dehors>();
        foreach (var (n, a, b) in new (string, Vector3, Vector3)[] { ("salle1", new(5.6f, 1.6f, -3.6f), new(-3, 1, 3)), ("salle2", new(-5.6f, 1.6f, 3.4f), new(4, 1, -3)), ("salle3", new(4.9f, 1.6f, .3f), new(2.1f, 1.25f, 2.7f)), ("couloir", new(2.2f, 1.5f, -5.35f), new(-6, 1.35f, -5.2f)), ("couloir2", new(-6, 1.5f, -5.3f), new(8, 1.3f, -5.2f)), ("local", new(8.1f, 1.6f, -3.6f), new(9.6f, 1.2f, -1.2f)), ("cour", new(-14, 1.7f, -14), new(0, 1.6f, -6)) }) { cam.transform.SetPositionAndRotation(a, Quaternion.LookRotation(b - a)); cam.fieldOfView = 66; if (de) de.Regler(a); Photo(cam, d + n + ".png", 24); }
        int k = 0; foreach (var g in Object.FindObjectsByType<Personnage>(FindObjectsSortMode.None).Take(4)) { var t = g.transform; var vue = t.position + Vector3.up * 1.55f; cam.transform.SetPositionAndRotation(vue + t.forward * 1.3f + t.right * .25f, Quaternion.LookRotation(-t.forward * 1.3f - t.right * .25f)); cam.fieldOfView = 40; if (de) de.Regler(cam.transform.position); Photo(cam, d + "visage" + k++ + ".png", 24); }
        Debug.Log("CORDON CONTROLE OK"); EditorApplication.Exit(0);
    }
    /// Les vues de travail, sans rien changer.
    public static void VoirSalles() { EditorSceneManager.OpenScene(SCENE_M); VuesSalles(LireMaison()); Debug.Log("CORDON CONTROLE OK"); EditorApplication.Exit(0); }
}
#endif
