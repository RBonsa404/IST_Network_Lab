using System.Linq;
using UnityEditor;
using UnityEngine;

/// Étiquettes (fiche 23) : préfabriqué, puis essai sur un cordon réseau et un cordon secteur posés au sol.
public static partial class ImportCordon
{
    public static void Etiquette()
    {
        F = new Fiche { dossier = "17-Etiquettes" }; AssetDatabase.Refresh(); var t = Tex("etiquette_caracteres", true, false); var a = Mat("Etiquette", t, null, null); a.SetFloat("_Smoothness", .6f); EditorUtility.SetDirty(a);
        var g = new GameObject("Etiquette"); g.AddComponent<MeshFilter>(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = a; g.AddComponent<EtiquetteCable>(); var l = g.AddComponent<LODGroup>(); l.SetLODs(new[] { new LOD(.006f, new Renderer[] { r }) }); l.size = .04f; Garder(g); AssetDatabase.SaveAssets(); V("préfabriqué", true, "Etiquette"); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}

public static partial class EssaiCable
{
    public static void Etiquettes()
    {
        string sor = "../Rendus/17-Etiquettes/"; System.IO.Directory.CreateDirectory(sor); var cols = Decor(true); Object.DestroyImmediate(cols[1].gameObject); GameObject.Find("Soleil").transform.rotation = Quaternion.Euler(50, 25, 0); var pe = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipements/17-Etiquettes/Etiquette.prefab"); float z = 0; Transform vue = null;
        foreach (var (p, t) in new[] { ("", "P07"), ("Assets/Equipements/14-Courant-et-cordons/Cordon_poste_C13.prefab", "POSTE 07") })
        {
            var c = p == "" ? Creer("Legrand", new Vector3(-.29f, .1f, 0), new Vector3(.29f, .1f, 0), new Vector3(0, .1f, 1)) : ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p))).GetComponent<CableSouple>(); float w = c.longueur * .32f; if (p != "") c.Poser(Arc(new Vector3(-w, .1f, z), new Vector3(w, .1f, z), new Vector3(0, .1f, 1), c.longueur), Vector3.up, Vector3.up); for (int i = 0; i < 900 && !c.Fige; i++) { c.Pas(dt); Physics.SyncTransforms(); }
            foreach (bool b in new[] { false, true })
            {
                var e = ((GameObject)PrefabUtility.InstantiatePrefab(pe)).GetComponent<EtiquetteCable>(); e.cable = c; e.boutB = b; e.Texte = t; e.Suivre(); var m = e.GetComponent<MeshFilter>().sharedMesh; float bas = m.vertices.Min(q => e.transform.TransformPoint(q).y) * 1000; float ax = Enumerable.Range(0, c.Points.Length - 1).Min(i => { Vector3 u = c.Points[i], v = c.Points[i + 1]; return Vector3.Distance(e.transform.position, u + Vector3.ClampMagnitude(Vector3.Project(e.transform.position - u, v - u), (v - u).magnitude)); }) * 1000;
                V($"étiquette {t} {(b ? "B" : "A")}", bas > -.6f && Mathf.Abs(bas - (e.transform.position.y - c.rayon) * 1000) < .6f && ax < .1f, $"point bas à {bas:F2} mm du sol, bas du cordon à {(e.transform.position.y - c.rayon) * 1000:F2} mm, axe à {ax:F2} mm du cordon, {m.triangles.Length / 3} triangles"); if (!vue) vue = e.transform; else if (t.Length > 4 && !b) { Photo(sor + "unity-secteur.png", e.transform.position + new Vector3(.02f, .16f, -.12f), e.transform.position, 34, 24, 1920, 1080); }
            }
            z -= .5f;
        }
        Photo(sor + "unity-reseau.png", vue.position + new Vector3(.02f, .13f, -.10f), vue.position, 34, 24, 1920, 1080); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
