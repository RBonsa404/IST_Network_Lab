using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Panneau Legrand LCS3 0 337 61 (fiche 06) : quatre cassettes, 24 ports numérotés de gauche à droite, contrôles et rendus.
public static partial class ImportCordon
{
    public static void Panneau033761()
    {
        F = new Fiche { dossier = "05-Panneau-Legrand-LCS3-033761" }; const string N = "Panneau_033761"; AssetDatabase.Refresh();
        var op = Mat("Panneau_opaque", Tex("panneau_couleur", true, true), Tex("panneau_masque", false, true), Tex("grain_detail", false, false)); var pc = Verre("Polycarbonate", new Color(.92f, .97f, .95f, .02f), .93f); var pl = Tex("etiquettes_couleur", true, false);
        AssetDatabase.DeleteAsset(M + "ABS.physicMaterial"); var phy = new PhysicsMaterial("ABS") { dynamicFriction = .35f, staticFriction = .45f, bounciness = .05f }; AssetDatabase.CreateAsset(phy, M + "ABS.physicMaterial"); // hypothèse : frottement usuel d'un plastique
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler(N, N, new[] { op, pc }, new[] { .30f, .10f, .008f }); var rs = g.GetComponentsInChildren<MeshRenderer>().ToList();
        var mod = rs.Where(r => !r.name.StartsWith("Chassis")).ToArray(); const float PAS = 110.85f, PP = 18.09f;
        for (int k = 0; k < 4; k++) // cassette 1 à gauche vue de face, donc x positif dans Unity
        {
            var et = Mat("Etiquette_" + (k + 1), pl, null, null); et.SetFloat("_Smoothness", .25f); et.SetTexture("_MaskMap", null); et.SetTextureScale("_BaseColorMap", new Vector2(1, .25f)); et.SetTextureOffset("_BaseColorMap", new Vector2(0, (3 - k) * .25f)); HDMaterial.ValidateMaterial(et); EditorUtility.SetDirty(et);
            var c = new GameObject("Cassette_" + (k + 1)).transform; c.SetParent(g.transform, false); c.gameObject.AddComponent<CassettePanneau>().premierPort = k * 6 + 1;
            foreach (var r in mod) { var n = Object.Instantiate(r.gameObject, c, true).GetComponent<MeshRenderer>(); n.name = r.name; if (r.name.StartsWith("Etiquette")) { n.sharedMaterials = new[] { et }; n.shadowCastingMode = ShadowCastingMode.Off; } rs.Add(n); }
            c.localPosition = new Vector3(-(k - 1.5f) * PAS, 0, 0) * .001f; var o = c.gameObject;
            for (int i = 0; i < 6; i++) { var po = new GameObject($"Port_{k * 6 + i + 1:00}"); po.transform.SetParent(c, false); po.transform.localPosition = new Vector3(-(i - 2.5f) * PP, 15.435f, -6.93f) * .001f; po.transform.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.down); po.AddComponent<PortRJ45>(); }
            Boite(o, new Vector3(0, 30.3f, 1.1f), new Vector3(110, 26.4f, 2.9f), phy); Boite(o, new Vector3(0, 2.4f, -72), new Vector3(110, 4, 149), phy); for (int i = 0; i < 7; i++) Boite(o, new Vector3((i - 3) * PP, 10.8f, 1), new Vector3(i == 0 || i == 6 ? 1.6f : 4.1f, 12.6f, 3), phy);
            Boite(o, new Vector3(0, 14, -29), new Vector3(108, 20.6f, 35), phy); Boite(o, new Vector3(53.2f, 22, -116), new Vector3(3.5f, 38, 89), phy); Boite(o, new Vector3(-53.2f, 22, -116), new Vector3(3.5f, 38, 89), phy); Boite(o, new Vector3(0, 15, -130.5f), new Vector3(90, 23, 23), phy);
        }
        foreach (var r in mod) { rs.Remove(r); Object.DestroyImmediate(r.gameObject); }
        foreach (int s in new[] { -1, 1 }) { Boite(g, new Vector3(s * 232.5f, 21.9f, 1.25f), new Vector3(17.4f, 43.85f, 2.5f), phy); Boite(g, new Vector3(s * 232.4f, 22, 7), new Vector3(13.2f, 30, 9), phy); Boite(g, new Vector3(s * 222.2f, 18, -87), new Vector3(1, 34, 173), phy); }
        var lg = g.GetComponent<LODGroup>(); var se = new[] { .30f, .10f, .008f }; lg.SetLODs(Enumerable.Range(0, 3).Select(k => new LOD(se[k], rs.Where(r => r.name.EndsWith("LOD" + k)).ToArray())).ToArray()); lg.RecalculateBounds();
        var rb = g.AddComponent<Rigidbody>(); rb.mass = 1.786f; rb.isKinematic = true;
        var b = rs.First(r => r.name == "Chassis_LOD0").bounds; foreach (var r in rs.Where(r => r.name.EndsWith("LOD0"))) b.Encapsulate(r.bounds);
        V("cote largeur", Mathf.Abs(b.size.x * 1000 - 482.5f) < .05f, $"{b.size.x * 1000:F2} mm pour 482,5"); V("cote hauteur", Mathf.Abs(b.size.y * 1000 - 43.85f) < .05f, $"{b.size.y * 1000:F2} mm pour 43,85"); V("arrière", Mathf.Abs(b.min.z * 1000 + 319.2f) < .1f, $"{-b.min.z * 1000 + 2.5f:F1} mm derrière la façade pour 321,7");
        long tri = rs.Where(r => r.name.EndsWith("LOD0")).Sum(r => { var m = r.GetComponent<MeshFilter>().sharedMesh; long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.GetIndexCount(s) / 3; return t; }); V("triangles, quatre cassettes", tri < 35000, tri.ToString());
        var pre = PrefabUtility.SaveAsPrefabAsset(g, $"{D}/{N}.prefab"); Object.DestroyImmediate(g);

        var p = ((GameObject)PrefabUtility.InstantiatePrefab(pre)).transform; p.position = new Vector3(0, .1f, 0); var ports = p.GetComponentsInChildren<PortRJ45>().OrderBy(q => q.name).ToArray();
        V("ports", ports.Length == 24 && Enumerable.Range(1, 23).All(i => ports[i].transform.position.x < ports[i - 1].transform.position.x), "24, de gauche à droite vu de face");
        var ca = p.GetComponentsInChildren<CassettePanneau>()[1]; var p7 = ports[6].transform.position; ca.Glisser(.05f); V("cassette verrouillée", ca.Sortie == 0, "ne bouge pas"); ca.Appuyer(); ca.Glisser(1); V("cassette sortie", Mathf.Abs(ca.Sortie - .118f) < 1e-5f && Mathf.Abs(ports[6].transform.position.z - p7.z - .118f) < 1e-5f, $"{ca.Sortie * 1000:F0} mm, les ports suivent"); ca.Glisser(-1); V("cassette refermée", ca.Verrouillee && (ports[6].transform.position - p7).magnitude < 1e-6f, "reverrouillée, même place");

        var (cam, sl, vs) = Decor(); AssetDatabase.SaveAssets(); string f = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-"); sl.transform.rotation = Quaternion.Euler(50, 145, 0); Vector3 m0 = new(0, .12f, -.06f);
        void Vue(string nom, Vector3 pos, Vector3 vers, float fov, int lod) { foreach (var l in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) l.ForceLOD(lod); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; Image(cam, f + nom + ".png"); }
        Vector3 ph = new(-.75f, .74f, 1.5f); Vue("photo", ph, m0, 12, 0); Vue("photo_lod1", ph, m0, 12, 1); Vue("photo_lod2", ph, m0, 12, 2); Vue("face", new Vector3(.13f, .122f, .8f), new Vector3(.13f, .122f, 0), 9, 0); Vue("detail", new Vector3(.32f, .22f, .3f), new Vector3(.17f, .117f, 0), 22, 0); Vue("arriere", new Vector3(.3f, .55f, -.75f), new Vector3(.05f, .11f, -.12f), 18, 0);
        ca.Appuyer(); ca.Glisser(1); Vue("cassette_sortie", new Vector3(-.35f, .5f, .75f), new Vector3(.03f, .11f, 0), 26, 0); ca.Glisser(-1);
        // en place dans le coffret, emplacement 2U
        var cof = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipements/04-Coffret-Legrand-Linkeo-646202/Coffret_646202.prefab"))); var mo = cof.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Montant_G_LOD0").bounds; p.position = new Vector3(0, .0458f + 10 * .04445f + .0003f, mo.max.z);
        var bp = new Bounds(p.position, Vector3.zero); foreach (var r in p.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.EndsWith("LOD0"))) bp.Encapsulate(r.bounds); V("place dans le coffret", bp.min.z > .0045f && mo.max.z * 1000 - 331.2f < .1f, $"reste {bp.min.z * 1000 - 4.3f:F1} mm derrière les tiges");
        foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.sharedProfile.TryGet<HDShadowSettings>(out var hs) && v.name == "Ombres proches") hs.maxShadowDistance.value = 6; sl.transform.rotation = Quaternion.Euler(45, 150, 0);
        var pf = cof.GetComponent<PorteCoffret>(); pf.Tourner(false); for (float t = 0; t < 4; t += .02f) { pf.Pousser(t < .5f ? 0 : .5f); pf.Pas(.02f); } Vue("coffret", new Vector3(-.75f, .95f, 2.2f), new Vector3(.08f, .33f, .2f), 23, 0);
        foreach (var l in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) l.ForceLOD(-1); EditorSceneManager.SaveScene(scene, D + "/Scene-validation.unity"); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
