using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// Affaires d'étudiants posées dans la salle et les deux classes : gourdes, cahiers, sacs à dos. Relevé dans Blender/36-Quotidien. Rien sur les postes ni sur le passage.
public static partial class ImportCordon
{
    const string QT = "Assets/Equipements/36-Quotidien/";
    public static void Quotidien()
    {
        F = new Fiche { dossier = "36-Quotidien" }; AssetDatabase.Refresh(); var m = (GameObject)PrefabUtility.InstantiatePrefab(ModeleVille(QT + "Modeles/quotidien.fbx")); PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        Material Uni(string n, Color c, float lisse, float metal = 0) { c.a = 1; var a = Mat(n, null, null, null); a.SetColor("_BaseColor", c); a.SetFloat("_Smoothness", lisse); a.SetFloat("_Metallic", metal); a.enableInstancing = true; UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a); return a; }
        var noir = Uni("Bouchon", new Color(.05f, .05f, .055f), .45f); var papier = Uni("Papier", new Color(.86f, .85f, .80f), .2f); var sangle = Uni("Sangle", new Color(.045f, .045f, .05f), .2f);
        var teintes = new[] { new Color(.10f, .20f, .42f), new Color(.55f, .12f, .10f), new Color(.10f, .34f, .24f), new Color(.78f, .50f, .10f) }; var teinte = teintes.Select((c, i) => Uni("Teinte_" + i, c, .5f)).ToArray(); var toile = new[] { new Color(.09f, .10f, .15f), new Color(.24f, .09f, .09f), new Color(.17f, .18f, .13f) }.Select((c, i) => Uni("Toile_" + i, c, .15f)).ToArray();
        var pre = new Dictionary<string, List<GameObject>>();
        foreach (var (nom, nb, ho) in new[] { ("Gourde", 4, .255f), ("Cahier", 4, .017f), ("Sac", 3, .463f) })
        {
            pre[nom] = new List<GameObject>(); for (int v = 0; v < nb; v++)
            {
                var o = new GameObject(nom); var l = new LOD[2]; for (int k = 0; k < 2; k++) { var x = Object.Instantiate(m.GetComponentsInChildren<MeshRenderer>().First(r => r.name == $"{nom}_LOD{k}"), o.transform, true); x.name = $"{nom}_LOD{k}"; x.sharedMaterials = x.sharedMaterials.Select(y => y.name.StartsWith("Teinte") ? teinte[v] : y.name.StartsWith("Toile") ? toile[v % 3] : y.name.StartsWith("Papier") ? papier : y.name.StartsWith("Sangle") ? sangle : noir).ToArray(); x.lightProbeUsage = LightProbeUsage.BlendProbes; x.shadowCastingMode = k == 0 && nom != "Cahier" ? ShadowCastingMode.On : ShadowCastingMode.Off; l[k] = new LOD(k == 0 ? .10f : .012f, new Renderer[] { x }); }
                var g = o.AddComponent<LODGroup>(); g.SetLODs(l); g.RecalculateBounds(); var b = Cadre(o); if (v == 0) V("quotidien, " + nom, Mathf.Abs(b.size.y - ho) < .004f && b.min.y > -.002f, $"{b.size.x:F3} x {b.size.y:F3} x {b.size.z:F3} m"); if (nom != "Cahier") { var c = o.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size; }
                pre[nom].Add(PrefabUtility.SaveAsPrefabAsset(o, $"{QT}{nom}_{v}.prefab")); Object.DestroyImmediate(o);
            }
        }
        Object.DestroyImmediate(m); var s = EditorSceneManager.OpenScene(SCENE); var vieux = s.GetRootGameObjects().FirstOrDefault(x => x.name == "Quotidien"); if (vieux) Object.DestroyImmediate(vieux); var ra = new GameObject("Quotidien").transform; int poses = 0, refus = 0;
        var tous = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None); var tables = tous.Where(t => (t.name.StartsWith("Equipe_") || t.name.StartsWith("Jury") || t.name.StartsWith("Table_")) && t.GetComponent<LODGroup>()).OrderBy(t => t.position.x).ThenBy(t => t.position.z).ToArray(); var chaises = tous.Where(t => t.name.StartsWith("Chaise") && t.GetComponent<LODGroup>()).Select(t => Cadre(t.gameObject)).ToArray(); var r = new System.Random(36); float Al(float a, float b) => a + (b - a) * (float)r.NextDouble();
        void Poser(string q, Vector3 p, Vector3 av, float tourne) { var l = pre[q]; var o = (GameObject)PrefabUtility.InstantiatePrefab(l[r.Next(l.Count)], s); o.transform.SetParent(ra); o.transform.SetPositionAndRotation(p, Quaternion.LookRotation(av) * Quaternion.Euler(0, tourne, 0)); if (q == "Sac") { var b = Cadre(o); if (chaises.Any(c => c.Intersects(b))) { Object.DestroyImmediate(o); refus++; return; } } o.name = q + "_" + ++poses; }
        foreach (var t in tables)
        {
            var b = Cadre(t.gameObject); var av = t.forward; var d = t.right; float haut = b.max.y + .0005f, la = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(d.x), 0, Mathf.Abs(d.z)))), pr = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(av.x), 0, Mathf.Abs(av.z)))); Vector3 A(float x, float z, float y) { var c = b.center + d * (x * la) + av * (z * pr); c.y = y; return c; }
            double tir = r.NextDouble(); float cote = r.Next(2) * 2 - 1; bool jury = t.name.StartsWith("Jury");
            if (jury || tir < .45) Poser("Cahier", A(cote * Al(.36f, .5f), Al(.15f, .4f), haut), av, Al(-14, 14)); if (tir > .35 && tir < .7 || jury && cote > 0) Poser("Gourde", A(-cote * Al(.55f, .8f), Al(-.45f, -.1f), haut), av, Al(0, 360)); if (!jury && tir > .55) Poser("Sac", A(cote * Al(.1f, .55f), Al(-.55f, -.3f), .001f), av, Al(-25, 25));
        }
        V("quotidien, objets posés", poses is > 14 and < 60, $"{poses} sur {tables.Length} tables, {refus} sacs refusés contre une chaise");
        EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); string f = System.IO.Path.GetFullPath("../Rendus/36-Quotidien/"); System.IO.Directory.CreateDirectory(f); var cam = Camera.main; var de = Object.FindFirstObjectByType<Dehors>(); void Vue(string n, Vector3 a, Vector3 c, float fov) { cam.transform.SetPositionAndRotation(a, Quaternion.LookRotation(c - a)); cam.fieldOfView = fov; de.Regler(a); Image(cam, f + n + ".png"); }
        Vue("salle", W(8.4f, 7.6f, 1.62f), W(13.5f, 4.4f, .7f), 60); Vue("salle_pres", W(11.2f, 7.5f, 1.35f), W(12.4f, 5.8f, .7f), 50); Vue("classe", W(6.4f, 16.8f, 1.62f), W(11, 13.4f, .6f), 60); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
