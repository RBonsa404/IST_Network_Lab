using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// Ventilateurs de plafond de la salle et des deux classes, entre les luminaires. Relevé dans Blender/35-Ventilateur.
public static partial class ImportCordon
{
    const string VT = "Assets/Equipements/35-Ventilateur/";
    public static void Ventilateurs()
    {
        F = new Fiche { dossier = "35-Ventilateur" }; AssetDatabase.Refresh(); var m = (GameObject)PrefabUtility.InstantiatePrefab(ModeleVille(VT + "Modeles/ventilateur.fbx")); PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        Material Uni(string n, Color c, float lisse, float metal) { c.a = 1; var a = Mat(n, null, null, null); a.SetColor("_BaseColor", c); a.SetFloat("_Smoothness", lisse); a.SetFloat("_Metallic", metal); a.enableInstancing = true; UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a); return a; }
        var blanc = Uni("Email_blanc", new Color(.90f, .89f, .86f), .62f, 0); var gris = Uni("Acier", new Color(.68f, .68f, .69f), .55f, .8f);
        var o = new GameObject("Ventilateur"); var tour = new GameObject("Tourne").transform; tour.SetParent(o.transform, false); var l = new LOD[2];
        for (int k = 0; k < 2; k++) { var r = new[] { "Fixe", "Tourne" }.Select(n => m.GetComponentsInChildren<MeshRenderer>().First(x => x.name == $"{n}_LOD{k}")).ToArray(); r[0].transform.SetParent(o.transform, true); r[1].transform.SetParent(tour, true); foreach (var x in r) { x.sharedMaterials = x.sharedMaterials.Select(y => y.name.StartsWith("Acier") ? gris : blanc).ToArray(); x.lightProbeUsage = LightProbeUsage.BlendProbes; x.shadowCastingMode = ShadowCastingMode.Off; } l[k] = new LOD(k == 0 ? .16f : .015f, r); }
        var g = o.AddComponent<LODGroup>(); g.SetLODs(l); g.RecalculateBounds(); o.AddComponent<Ventilateur>().tourne = tour; var b = Cadre(o); float e = Mathf.Max(b.size.x, b.size.z); V("ventilateur, encombrement", e > .95f && e < 1.2f, $"{e:F3} m pour 1,20 m d'envergure"); V("ventilateur, sous le plafond", b.max.y < .001f && b.min.y > -.45f, $"{b.min.y:F3} à {b.max.y:F3}"); var pre = PrefabUtility.SaveAsPrefabAsset(o, VT + "Ventilateur.prefab"); Object.DestroyImmediate(o); Object.DestroyImmediate(m);
        var s = EditorSceneManager.OpenScene(SCENE); var vieux = s.GetRootGameObjects().FirstOrDefault(x => x.name == "Ventilateurs"); if (vieux) Object.DestroyImmediate(vieux); var ra = new GameObject("Ventilateurs").transform; int i = 0; float bas = 9;
        foreach (var (x, y) in new[] { (10f, 3.2f), (16f, 3.2f), (10f, 6.8f), (16f, 6.8f), (8.1f, 14.3f), (11.1f, 14.3f), (17.4f, 14.3f), (20.4f, 14.3f) }) { var v = (GameObject)PrefabUtility.InstantiatePrefab(pre, s); v.name = "Ventilateur_" + ++i; v.transform.SetParent(ra); v.transform.position = W(x, y, 2.8f); v.transform.Find("Tourne").localRotation = Quaternion.Euler(0, i * 47, 0); bas = Mathf.Min(bas, Cadre(v).min.y); }
        V("ventilateurs, hauteur libre", bas > 2.13f, $"{bas:F2} m sous les pales, 2,13 m au moins"); EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); string f = System.IO.Path.GetFullPath("../Rendus/35-Ventilateur/"); System.IO.Directory.CreateDirectory(f); var cam = Camera.main; var de = Object.FindFirstObjectByType<Dehors>(); void Vue(string n, Vector3 a, Vector3 c, float fov) { cam.transform.SetPositionAndRotation(a, Quaternion.LookRotation(c - a)); cam.fieldOfView = fov; de.Regler(a); Image(cam, f + n + ".png"); }
        Vue("ventilateurs_salle", W(7.6f, 8.5f, 1.65f), W(13, 4.6f, 2.2f), 58); Vue("ventilateurs_classe", W(13.6f, 16.8f, 1.65f), W(8, 13.6f, 2.0f), 58); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
