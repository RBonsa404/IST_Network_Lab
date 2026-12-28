#if !CLUB_LEGER
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Ce qui rend une salle vivante : un sol à elle, des plantes, des fauteuils, des suspensions, des panneaux acoustiques de couleur. Modèles scannés Poly Haven (CC0).
/// Rien n'est posé devant une porte, une prise ou un équipement : chaque objet cherche sa place le long des murs, contre les volumes réels de la scène.
public static partial class ImportCordon
{
    const string SAL = "Assets/Equipements/38-Mobilier-salles/", PH = "../Telechargements/polyhaven/";
    static readonly Dictionary<string, Texture2D> dejaSalle = new();
    static Texture2D ImageSalle(string src, string n, bool couleur, bool normale, int max)
    {
        if (dejaSalle.TryGetValue(n, out var vu) && vu) return vu;         string p = SAL + "Textures/" + n; if (!File.Exists(p) || new FileInfo(p).Length != new FileInfo(src).Length) { File.Copy(src, p, true); AssetDatabase.ImportAsset(p); }
        var i = (TextureImporter)AssetImporter.GetAtPath(p); i.textureType = normale ? TextureImporterType.NormalMap : TextureImporterType.Default; i.sRGBTexture = couleur; i.mipmapEnabled = true; i.anisoLevel = 6; i.maxTextureSize = max; i.textureCompression = TextureImporterCompression.CompressedHQ; if (n.Contains("couleur") && n.EndsWith(".png")) { i.alphaIsTransparency = true; i.mipMapsPreserveCoverage = true; i.alphaTestReferenceValue = .4f; } if (i.userData != "salle" + max) { i.userData = "salle" + max; i.SaveAndReimport(); } return dejaSalle[n] = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }
    /// ARM (occultation, rugosité, métal) vers le masque HDRP (métal, occultation, détail, lissage) ; une rugosité seule suffit.
    static Texture2D MasqueSalle(string src, string n, bool arm)
    {
        string p = SAL + "Textures/" + n + "_masque.png"; if (!File.Exists(p)) { var t = new Texture2D(2, 2, TextureFormat.RGB24, false, true); t.LoadImage(File.ReadAllBytes(src)); var c = t.GetPixels32(); for (int i = 0; i < c.Length; i++) c[i] = arm ? new Color32(c[i].b, c[i].r, 128, (byte)(255 - c[i].g)) : new Color32(0, 255, 128, (byte)(255 - c[i].g)); var o = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false, true); o.SetPixels32(c); File.WriteAllBytes(p, o.EncodeToPNG()); Object.DestroyImmediate(t); Object.DestroyImmediate(o); AssetDatabase.ImportAsset(p); }
        var im = (TextureImporter)AssetImporter.GetAtPath(p); im.sRGBTexture = false; im.maxTextureSize = 1024; im.textureCompression = TextureImporterCompression.CompressedHQ; if (im.userData != "salle") { im.userData = "salle"; im.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }
    static Material MatSalle(string n) { string p = SAL + "Materiaux/" + n + ".mat"; var a = AssetDatabase.LoadAssetAtPath<Material>(p); if (!a) { a = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(a, p); } return a; }
    static Material FiniSalle(Material a) { a.enableInstancing = true; HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a); return a; }
    /// Matière d'un modèle scanné, d'après les noms de ses images : « base » vaut slug ou slug_partie.
    static Material Scan(string slug, string partie, Color teinte, bool feuille)
    {
        string b = slug + (partie == "" ? "" : "_" + partie), d = PH + slug + "/textures/"; string T(string f) => new[] { d + b + "_" + f + "_2k.jpg", PH + slug + "/" + b + "_" + f + "_2k.jpg" }.FirstOrDefault(File.Exists); var a = MatSalle(b); string alpha = "../Textures/38-Mobilier-salles/" + b + "_couleur.png"; bool fa = feuille && File.Exists(alpha);
        a.SetTexture("_BaseColorMap", ImageSalle(fa ? alpha : T("diff"), b + "_couleur" + (fa ? ".png" : ".jpg"), true, false, 1024)); if (T("nor_gl") != null) { a.SetTexture("_NormalMap", ImageSalle(T("nor_gl"), b + "_normale.jpg", false, true, 1024)); a.SetFloat("_NormalScale", 1); } var m = T("arm") ?? T("rough"); if (m != null) a.SetTexture("_MaskMap", MasqueSalle(m, b, T("arm") != null)); a.SetColor("_BaseColor", teinte);
        if (feuille) { var pr = AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>("Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/FoliageDiffusionProfile.asset"); a.SetFloat("_AlphaCutoffEnable", fa ? 1 : 0); a.SetFloat("_AlphaCutoff", .4f); a.SetFloat("_DoubleSidedEnable", 1); a.SetFloat("_MaterialID", 5); a.SetFloat("_TransmissionEnable", 1); a.SetFloat("_Thickness", .4f); HDMaterial.SetDiffusionProfile(a, pr); }
        return FiniSalle(a);
    }
    static readonly Dictionary<string, string[]> PARTIES = new() { ["modern_arm_chair_01"] = new[] { "legs", "pillow" }, ["modern_coffee_table_02"] = new[] { "base", "wood" }, ["modern_ceiling_lamp_01"] = new[] { "", "ampoule" }, ["potted_plant_01"] = new[] { "leaves", "pot" }, ["potted_plant_02"] = new[] { "pot", "leaves" }, ["pachira_aquatica_01"] = new[] { "bark", "leaves" } };
    static readonly string[] SALS = { "modern_arm_chair_01", "mid_century_lounge_chair", "modern_coffee_table_01", "modern_coffee_table_02", "modern_ceiling_lamp_01", "side_table_01", "Sofa_01", "planter_box_01", "planter_box_02", "potted_plant_01", "potted_plant_02", "potted_plant_04", "pachira_aquatica_01", "calathea_orbifolia_01", "anthurium_botany_01" };
    public static void PreparerSalles()
    {
        foreach (var x in new[] { "Textures", "Materiaux", "Modeles" }) Directory.CreateDirectory(SAL + x); foreach (var s in SALS) File.Copy($"../Blender/38-Mobilier-salles/{s}.fbx", $"{SAL}Modeles/{s}.fbx", true); AssetDatabase.Refresh();
        foreach (var s in SALS)
        {
            string f = $"{SAL}Modeles/{s}.fbx"; var im = (ModelImporter)AssetImporter.GetAtPath(f); im.materialImportMode = ModelImporterMaterialImportMode.None; im.importAnimation = im.importCameras = im.importLights = false; im.importNormals = ModelImporterNormals.Import; im.importTangents = ModelImporterTangents.CalculateMikk; im.generateSecondaryUV = false; im.SaveAndReimport();
            var pa = PARTIES.TryGetValue(s, out var q) ? q : new[] { "" }; bool plante = s.Contains("plant_0") || s.StartsWith("pachira") || s.StartsWith("calathea") || s.StartsWith("anthurium");
            var ma = pa.Select(p => { if (p == "ampoule") { var e = MatSalle("ampoule"); e.SetColor("_BaseColor", new Color(1, .9f, .75f)); e.SetColor("_EmissiveColor", new Color(1, .78f, .5f) * 900); e.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; return FiniSalle(e); } return Scan(s, p, Color.white, plante && p != "pot" && p != "bark"); }).ToArray();
            var o = new GameObject(s); var l = new LOD[2]; for (int j = 0; j < 2; j++) { var me = AssetDatabase.LoadAllAssetsAtPath(f).OfType<Mesh>().First(m => m.name.EndsWith("LOD" + j) || AssetDatabase.LoadAllAssetsAtPath(f).OfType<Mesh>().Count() == 1); var src = AssetDatabase.LoadAssetAtPath<GameObject>(f).GetComponentsInChildren<MeshFilter>().First(m => m.name.EndsWith("LOD" + j)); var g = new GameObject(s + "_LOD" + j); g.transform.SetParent(o.transform, false); g.transform.localRotation = src.transform.localRotation; g.transform.localScale = src.transform.lossyScale; g.AddComponent<MeshFilter>().sharedMesh = src.sharedMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = Enumerable.Range(0, src.sharedMesh.subMeshCount).Select(k => ma[Mathf.Min(k, ma.Length - 1)]).ToArray(); r.shadowCastingMode = j == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.BlendProbes; l[j] = new LOD(j == 0 ? .16f : .015f, new Renderer[] { r }); }
            var lg = o.AddComponent<LODGroup>(); lg.SetLODs(l); lg.RecalculateBounds(); if (!s.Contains("ceiling")) { var b = l[0].renderers[0].bounds; var c = o.AddComponent<BoxCollider>(); c.center = b.center; c.size = plante ? new(Mathf.Min(.45f, b.size.x), b.size.y, Mathf.Min(.45f, b.size.z)) : b.size; }
            PrefabUtility.SaveAsPrefabAsset(o, $"{SAL}{s}.prefab"); Debug.Log($"CORDON {s} {l[0].renderers[0].bounds.size} {pa.Length} matières, {l[0].renderers[0].GetComponent<MeshFilter>().sharedMesh.subMeshCount} parties"); Object.DestroyImmediate(o);
        }
        AssetDatabase.SaveAssets();
    }
}
#endif
