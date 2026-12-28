using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// La ville refaite : rues bitumées, trottoirs pavés, immeubles, cour plantée. Remplace sur place le quartier des deux scènes, sans toucher au reste (soir, volumes, sondes).
public static partial class ImportCordon
{
    public static void Ville() { F = new Fiche { dossier = "21-Quartier" }; MatieresVille(); ArbresVille(); PreparerVie(); PoserVille(SCENE, QU + "Modeles/quartier.fbx", QU + "quartier.json"); VuesQuartier(); PoserVille(SCENE_M, MA + "Modeles/quartier_maison.fbx", MA + "quartier_maison.json"); VuesVilleMaison(); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3); }
    public static void VilleVues() { F = new Fiche { dossier = "21-Quartier" }; EditorSceneManager.OpenScene(SCENE); VuesQuartier(); EditorSceneManager.OpenScene(SCENE_M); VuesVilleMaison(); EditorApplication.Exit(0); }

    static void MatieresVille()
    {
        AssetDatabase.Refresh(); foreach (var n in new[] { "pave_gris", "pave_rouge", "gazon" }) { var a = Surface(n, n, Color.white); a.enableInstancing = true; }
        var sol = Surface("sol_ville", "pave_gris", Color.white); sol.SetTextureScale("_BaseColorMap", Vector2.one * 350); HDMaterial.ValidateMaterial(sol); EditorUtility.SetDirty(sol);
        foreach (var (n, teinte) in new[] { ("panneau_gris", new Color(120, 126, 132) / 255), ("panneau_bleu", new Color(58, 86, 120) / 255) }) { var c = teinte; c.a = 1; var a = Mat(n, null, null, null); a.SetColor("_BaseColor", c); a.SetFloat("_Smoothness", .55f); a.SetFloat("_Metallic", .3f); a.enableInstancing = true; HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a); } // hypothèse : panneaux composites
        foreach (var n in new[] { "palme", "flamboyant", "bougainvillier", "fleurs" })
        {
            var a = Mat(n, null, null, null); a.SetTexture("_BaseColorMap", Tex(n + "_couleur", true, false)); a.SetFloat("_Smoothness", .22f); a.SetFloat("_AlphaCutoffEnable", 1); a.SetFloat("_AlphaCutoff", .38f); a.SetFloat("_DoubleSidedEnable", 1); a.SetFloat("_DoubleSidedNormalMode", 2); a.enableInstancing = true; HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a);
            SansReflet(a);
            var i = (TextureImporter)AssetImporter.GetAtPath(T + n + "_couleur.png"); i.alphaIsTransparency = true; i.mipMapsPreserveCoverage = true; i.alphaTestReferenceValue = .38f; i.wrapMode = TextureWrapMode.Clamp; i.SaveAndReimport();
        }
    }

    /// Les normales des feuilles suivent la boule du houppier : vues de dos, elles renverraient le ciel et blanchiraient l'arbre.
    static void SansReflet(Material a) { a.SetFloat("_MaterialID", 4); a.SetColor("_SpecularColor", Color.black); a.SetFloat("_Smoothness", .05f); HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a); }
    public static void FeuillesVille() { F = new Fiche { dossier = "21-Quartier" }; MatieresVille(); SansReflet(Deja("21-Quartier", "feuillage")); AssetDatabase.SaveAssets(); VilleVues(); }

    static GameObject ModeleVille(string p) { var i = (ModelImporter)AssetImporter.GetAtPath(p); i.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; i.importAnimation = i.importCameras = i.importLights = false; i.importNormals = ModelImporterNormals.Import; i.importTangents = ModelImporterTangents.CalculateMikk; i.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<GameObject>(p); }
    static readonly Dictionary<string, Material> connusVille = new(); static Material MatVille(Material m) { string n = m ? m.name.Split('.')[0] : "beton"; if (!connusVille.TryGetValue(n, out var q) || !q) connusVille[n] = q = Deja("21-Quartier", n); return q; }

    /// 0 à 2 caïlcédrat et neem, 3 flamboyant, 4 palmier royal, 5 bougainvillier, 6 massif de fleurs.
    static void ArbresVille()
    {
        var ab = (GameObject)PrefabUtility.InstantiatePrefab(ModeleVille(QU + "Modeles/arbres.fbx")); PrefabUtility.UnpackPrefabInstance(ab, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        for (int k = 0; k < 7; k++)
        {
            var o = new GameObject("Arbre_" + k); var l = new LOD[2]; bool bas = k > 4;
            for (int j = 0; j < 2; j++) { var r = ab.GetComponentsInChildren<MeshRenderer>().First(x => x.name == $"Arbre_{k}_LOD{j}"); r.transform.SetParent(o.transform, true); r.sharedMaterials = r.sharedMaterials.Select(MatVille).ToArray(); r.lightProbeUsage = LightProbeUsage.BlendProbes; if (k == 6) r.shadowCastingMode = ShadowCastingMode.Off; l[j] = new LOD(j == 0 ? (bas ? .12f : .28f) : (bas ? .02f : .012f), new Renderer[] { r }); }
            var g = o.AddComponent<LODGroup>(); g.SetLODs(l); g.RecalculateBounds(); if (!bas) { var c = o.AddComponent<CapsuleCollider>(); c.radius = k == 4 ? .27f : .2f; c.height = 4; c.center = Vector3.up * 2; }
            PrefabUtility.SaveAsPrefabAsset(o, QU + o.name + ".prefab"); Object.DestroyImmediate(o);
        }
        Object.DestroyImmediate(ab);
    }

    static void PoserVille(string chemin, string fbx, string json)
    {
        var modele = ModeleVille(fbx); var scene = EditorSceneManager.OpenScene(chemin); var ra = scene.GetRootGameObjects().First(x => x.name == "Quartier").transform; foreach (var n in new[] { "Batis", "Arbres" }) { var x = ra.Find(n); if (x) Object.DestroyImmediate(x.gameObject); }
        var qu = (GameObject)PrefabUtility.InstantiatePrefab(modele, scene); PrefabUtility.UnpackPrefabInstance(qu, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); qu.name = "Batis"; qu.transform.SetParent(ra, false); int tri = 0;
        foreach (var r in qu.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterials = r.sharedMaterials.Select(MatVille).ToArray(); r.receiveGI = ReceiveGI.LightProbes; bool ca = r.name == "Campus"; tri += r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3; GameObjectUtility.SetStaticEditorFlags(r.gameObject, ca ? StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.BatchingStatic : StaticEditorFlags.BatchingStatic); if (ca) r.gameObject.AddComponent<MeshCollider>();
            bool plat = r.name.StartsWith("Rues") || r.name.StartsWith("Horizon") || r.name.StartsWith("Places"); r.shadowCastingMode = !plat && (ca || new Vector2(r.bounds.center.x, r.bounds.center.z).magnitude < 130) ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
        var so = ra.Find("Cour").GetComponent<Renderer>(); so.sharedMaterial = Deja("21-Quartier", "sol_ville");
        var pq = JsonUtility.FromJson<PlanQ>(File.ReadAllText(json)); var ta = new GameObject("Arbres").transform; ta.SetParent(ra, false); var pre = Enumerable.Range(0, 7).Select(k => AssetDatabase.LoadAssetAtPath<GameObject>(QU + $"Arbre_{k}.prefab")).ToArray();
        foreach (var a in pq.arbres) { var o = (GameObject)PrefabUtility.InstantiatePrefab(pre[a.v], ta); o.transform.SetLocalPositionAndRotation(new Vector3(a.x, -.15f, a.z), Quaternion.Euler(0, (a.x * 47 + a.z * 31) % 360, 0)); o.transform.localScale = Vector3.one * a.e; if (new Vector2(a.x, a.z).magnitude > 90) { var c = o.GetComponent<Collider>(); if (c) Object.DestroyImmediate(c); foreach (var r in o.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off; } }
        // lampadaires des rues, allumés avec les autres
        var sr = ra.GetComponentInChildren<Soir>(true); foreach (var x in sr.GetComponentsInChildren<Light>(true).Where(x => x.name == "Lampe_rue").ToArray()) Object.DestroyImmediate(x.gameObject); var feux = sr.feux.Where(f => f.source).ToList();
        foreach (var a in pq.rues) { var o = new GameObject("Lampe_rue"); o.transform.SetParent(sr.transform, false); o.transform.position = ra.TransformPoint(new Vector3(a.x, a.y, a.z)); o.transform.rotation = Quaternion.Euler(90, 0, 0); var l = o.AddComponent<Light>(); l.type = LightType.Spot; o.AddComponent<HDAdditionalLightData>(); l.spotAngle = 140; l.innerSpotAngle = 70; l.range = 20; l.lightUnit = LightUnit.Candela; l.intensity = 1000; l.useColorTemperature = true; l.color = Color.white; l.colorTemperature = 4000; l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime; l.enabled = false; feux.Add(new Soir.Feu { p = o.transform.position, candelas = 1000, portee = 20, source = l }); } // hypothèse : 1 000 cd à 6,2 m, soit 26 lux au pied
        PoserVie(ra); sr.feux = feux.ToArray(); EditorUtility.SetDirty(sr); V("ville " + scene.name, tri > 100000 && ta.childCount == pq.arbres.Length, $"{tri} triangles, {pq.arbres.Length} plantes, {feux.Count} lampes"); Physics.SyncTransforms();
        foreach (var de in Object.FindObjectsByType<Dehors>(FindObjectsSortMode.None)) foreach (var b in de.pieces) { var t = Physics.OverlapBox(b.center, b.extents - Vector3.one * .06f).Where(c => c.transform.IsChildOf(ta)).ToArray(); if (t.Length > 0) V("plante dans une pièce", false, t[0].name); }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
    }

    static void VuesVilleMaison()
    {
        string f = Path.GetFullPath("../Rendus/21-Quartier/"); var cam = Camera.main; if (!cam) { cam = new GameObject("Vue") { tag = "MainCamera" }.AddComponent<Camera>(); cam.gameObject.AddComponent<HDAdditionalCameraData>(); } cam.farClipPlane = 600; var de = Object.FindFirstObjectByType<Dehors>(); var ra = GameObject.Find("Quartier").transform; Vector3 P(float x, float y, float h) => ra.TransformPoint(new Vector3(x - 13, h, 5 - y));
        void Vue(string n, Vector3 a, Vector3 b, float fov) { cam.transform.SetPositionAndRotation(a, Quaternion.LookRotation(b - a)); cam.fieldOfView = fov; de.Regler(a); Image(cam, f + n + ".png"); }
        Vue("maison_cour", P(-9.5f, 14.6f, 1.62f), P(20, 24, 3.5f), 60); Vue("maison_allee", P(-17.5f, 12, 1.62f), P(20, 17, 2.2f), 60); Vue("maison_jardin", P(-2, 20, 1.62f), P(-20, 21, 1.8f), 60); Vue("maison_haut", P(-55, 75, 42), P(20, 8, 0), 50);
    }
}
