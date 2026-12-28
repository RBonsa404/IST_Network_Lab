using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Bandeau Legrand LCS3 6 468 22 (fiche 13) et sa fiche CEE 7/7 : matières, huit prises, interrupteur lumineux, contrôles et rendus.
public static partial class ImportCordon
{
    public static void Bandeau646822()
    {
        F = new Fiche { dossier = "07-Bandeau-Legrand-LCS3-646822" }; const string N = "Bandeau_646822"; AssetDatabase.Refresh();
        var op = Mat("Bandeau_opaque", Tex("bandeau_couleur", true, true), Tex("bandeau_masque", false, true), Tex("grain_detail", false, false));
        AssetDatabase.DeleteAsset(M + "Plastique.physicMaterial"); var phy = new PhysicsMaterial("Plastique") { dynamicFriction = .35f, staticFriction = .45f, bounciness = .05f }; AssetDatabase.CreateAsset(phy, M + "Plastique.physicMaterial"); // hypothèse : frottement usuel
        var to = Mat("Touche", null, null, null); to.SetColor("_BaseColor", new Color(.80f, .82f, .84f)); to.SetFloat("_Smoothness", .7f); to.SetColor("_EmissiveColor", Color.black); HDMaterial.ValidateMaterial(to); EditorUtility.SetDirty(to);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // fiche
        var fi = Assembler("Fiche_CEE77", "Fiche_CEE77", new[] { op, op }, new[] { .15f, .04f, .003f }); var fb = fi.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Fiche_LOD0").bounds; V("fiche, broches vers l'avant", Mathf.Abs(fb.max.z * 1000 - 19) < .1f, $"{fb.max.z * 1000:F2} mm pour 19");
        foreach (var (l, k) in new[] { (26f, 26f), (35f, 11.5f), (11.5f, 35f) }) Boite(fi, new Vector3(0, 0, -8.5f), new Vector3(l, k, 17), phy); /* disque de 36,9 mm */ Boite(fi, new Vector3(0, 0, -31), new Vector3(33.5f, 24, 28), phy); // broches sans collision : elles entrent dans les alvéoles, que les boîtes ne creusent pas
        var so = new GameObject("Sortie_cordon").transform; so.SetParent(fi.transform, false); so.localPosition = new Vector3(-34.58f, 0, -39.92f) * .001f; so.localRotation = Quaternion.LookRotation(new Vector3(-.907f, 0, -.42f), Vector3.up); var rf = fi.AddComponent<Rigidbody>(); rf.mass = .045f; rf.isKinematic = true; var pfi = PrefabUtility.SaveAsPrefabAsset(fi, D + "/Fiche_CEE77.prefab"); Object.DestroyImmediate(fi); // masse : hypothèse
        // bandeau
        var g = Assembler(N, N, new[] { op, op }, new[] { .30f, .10f, .008f }); var rs = g.GetComponentsInChildren<MeshRenderer>().ToList(); Bounds B(string n) => rs.First(r => r.name == n + "_LOD0").bounds; var b = B("Bandeau_corps");
        V("cote longueur", Mathf.Abs(b.size.x * 1000 - 442.2f) < .3f, $"{b.size.x * 1000:F2} mm pour 442 et têtes de vis"); V("cote hauteur", Mathf.Abs(b.size.y * 1000 - 44.3f) < .05f, $"{b.size.y * 1000:F2} mm pour 44,3"); V("cote profondeur", Mathf.Abs(b.size.z * 1000 - 52.55f) < .1f, $"{b.size.z * 1000:F2} mm pour 52,5"); V("19 pouces", Mathf.Abs(B("Equerres").size.x * 1000 - 482.6f) < .05f, $"{B("Equerres").size.x * 1000:F2} mm pour 482,6"); V("façade en +Z", Mathf.Abs(b.max.z * 1000 - 4.05f) < .1f, $"{b.max.z * 1000:F2} mm");
        var ba = g.AddComponent<BandeauPrises>(); var ti = new GameObject("Interrupteur").transform; ti.SetParent(g.transform, false); var tr = rs.Where(r => r.name.StartsWith("Touche")).ToArray(); ti.position = tr[0].transform.position; V("axe de la touche", (ti.localPosition * 1000 - new Vector3(169.75f, 22.15f, -5.5f)).magnitude < .05f, (ti.localPosition * 1000).ToString("F2")); foreach (var r in tr) { r.transform.SetParent(ti, true); r.sharedMaterials = new[] { to }; } ba.touche = ti; ba.rendusTouche = tr;
        var e0 = rs.Where(r => r.name.StartsWith("Eclipses")).ToArray();
        for (int i = 0; i < 8; i++)
        {
            float x = -(103.25f + 41.7f * i - 221); var pr = new GameObject("Prise_" + (i + 1)).transform; pr.SetParent(g.transform, false); pr.localPosition = new Vector3(x, 22.15f, -11) * .001f; pr.localRotation = Quaternion.LookRotation(Vector3.back, new Vector3(-Mathf.Sin(35 * Mathf.Deg2Rad), Mathf.Cos(35 * Mathf.Deg2Rad), 0)); var ps = pr.gameObject.AddComponent<PriseSecteur>(); ps.bandeau = ba;
            var ec = new GameObject("Eclipses").transform; ec.SetParent(g.transform, false); foreach (var r in e0) { var n = Object.Instantiate(r.gameObject, ec, true).GetComponent<MeshRenderer>(); n.name = r.name; n.shadowCastingMode = ShadowCastingMode.Off; rs.Add(n); } ec.localPosition = new Vector3(-41.7f * i * .001f, 0, 0); ec.SetParent(pr, true); ps.eclipses = ec.gameObject;
        }
        foreach (var r in e0) { rs.Remove(r); Object.DestroyImmediate(r.gameObject); }
        var lg = g.GetComponent<LODGroup>(); var se = new[] { .30f, .10f, .008f }; lg.SetLODs(Enumerable.Range(0, 3).Select(k => new LOD(se[k], rs.Where(r => r.name.EndsWith("LOD" + k)).ToArray())).ToArray()); lg.RecalculateBounds();
        // le corps derrière les puits, la façade entre les puits : une fiche entre jusqu'au fond
        void Bo(float a0, float a1, float y0, float y1, float p0, float p1) => Boite(g, new Vector3(221 - (a0 + a1) / 2, (y0 + y1) / 2, 4 - (p0 + p1) / 2), new Vector3(a1 - a0, y1 - y0, p1 - p0), phy);
        Bo(17, 442, 0, 44.3f, 35, 52.5f); Bo(0, 17, 0, 13, 35, 52.5f); Bo(0, 17, 31.3f, 44.3f, 35, 52.5f); Bo(0, 83.8f, 0, 44.3f, 3, 35); Bo(414.7f, 442, 0, 44.3f, 0, 35); Bo(0, 35.1f, 0, 44.3f, 0, 3); Bo(67.4f, 83.8f, 0, 44.3f, 0, 3); Bo(83.8f, 414.7f, 0, 2.7f, 0, 35); Bo(83.8f, 414.7f, 41.6f, 44.3f, 0, 35); for (int i = 0; i < 7; i++) { float a = 103.25f + 41.7f * (i + .5f); Bo(a - 1.4f, a + 1.4f, 2.7f, 41.6f, 0, 35); }
        foreach (int s in new[] { -1, 1 }) Boite(g, new Vector3(s * 232.4f, 22.15f, 1), new Vector3(17.9f, 42.5f, 2), phy);
        var rb = g.AddComponent<Rigidbody>(); rb.mass = 1.01f; rb.isKinematic = true; var pre = PrefabUtility.SaveAsPrefabAsset(g, $"{D}/{N}.prefab"); Object.DestroyImmediate(g);

        var p = ((GameObject)PrefabUtility.InstantiatePrefab(pre)).transform; p.position = new Vector3(0, .1f, 0); ba = p.GetComponent<BandeauPrises>(); var pri = p.GetComponentsInChildren<PriseSecteur>(); V("prises", pri.Length == 8 && Enumerable.Range(1, 7).All(i => pri[i].transform.position.x < pri[i - 1].transform.position.x), "8, de gauche à droite vu de face");
        ba.Pas(0); bool off = !ba.SousTension; ba.Basculer(); ba.Pas(.1f); V("interrupteur", off && ba.SousTension && pri[0].SousTension, "éteint, puis sous tension"); ba.alimente = false; ba.Pas(.02f); V("sans secteur", !pri[0].SousTension, "voyant et prises éteints"); ba.alimente = true;
        var f1 = ((GameObject)PrefabUtility.InstantiatePrefab(pfi)).transform; var f2 = ((GameObject)PrefabUtility.InstantiatePrefab(pfi)).transform; V("branchement", pri[2].Brancher(f1) && !pri[2].Brancher(f2) && !pri[2].eclipses.activeSelf, "une seule fiche par prise, éclipses effacées");
        Physics.SyncTransforms(); float pire = 0; foreach (var a in f1.GetComponentsInChildren<Collider>()) foreach (var c in p.GetComponentsInChildren<Collider>()) if (Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, c, c.transform.position, c.transform.rotation, out _, out float dd)) pire = Mathf.Max(pire, dd * 1000); V("collisions, fiche à fond", pire < .05f, $"{pire:F2} mm");
        f2.SetPositionAndRotation(new Vector3(.29f, .125f, .10f), Quaternion.LookRotation(new Vector3(-.5f, .1f, 1), Vector3.right)); ba.ferme = false; ba.Pas(1);

        var (cam, sl, vs) = Decor(); AssetDatabase.SaveAssets(); string f = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-"); sl.transform.rotation = Quaternion.Euler(50, 145, 0);
        void Vue(string nom, Vector3 pos, Vector3 vers, float fov, int lod) { foreach (var l in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) l.ForceLOD(lod); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; Image(cam, f + nom + ".png"); }
        Vector3 ph = new(.62f, .46f, .85f), m0 = new(.03f, .12f, 0); Vue("photo", ph, m0, 26, 0); Vue("photo_lod1", ph, m0, 26, 1); Vue("photo_lod2", ph, m0, 26, 2); Vue("eteint", new Vector3(.22f, .22f, .25f), new Vector3(.15f, .12f, 0), 28, 0); ba.Basculer(); ba.Pas(1); Vue("allume", new Vector3(.22f, .22f, .25f), new Vector3(.15f, .12f, 0), 28, 0); Vue("fiche", new Vector3(.12f, .24f, .22f), new Vector3(.04f, .12f, 0), 28, 0);
        // local : coffret complet, bandeau en 11U
        var cof = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipements/04-Coffret-Legrand-Linkeo-646202/Coffret_646202.prefab")); var mt = cof.transform.Find("Montants"); mt.position += Vector3.forward * .03f; float zm = cof.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Montant_G_LOD0").bounds.max.z;
        Vector3 U(int u) => new(0, .0458f + (12 - u) * .04445f + .0001f, zm); f2.gameObject.SetActive(false); pri[2].Debrancher(); p.position = U(11); pri[2].Brancher(f1); foreach (var (c, u) in new[] { ("05-Panneau-Legrand-LCS3-033761/Panneau_033761", 2), ("06-Switch-Cisco-C9200L-24T-4G/Switch_C9200L-24T-4G", 4) }) ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipements/" + c + ".prefab"))).transform.position = U(u);
        foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.sharedProfile.TryGet<HDShadowSettings>(out var hs) && v.name == "Ombres proches") hs.maxShadowDistance.value = 6; sl.transform.rotation = Quaternion.Euler(35, 165, 0);
        var pf = cof.GetComponent<PorteCoffret>(); pf.Tourner(false); for (float t = 0; t < 4; t += .02f) { pf.Pousser(t < .5f ? 0 : .5f); pf.Pas(.02f); } Vue("coffret", new Vector3(-.45f, .75f, 2.0f), new Vector3(.03f, .31f, .2f), 22, 0);
        foreach (var l in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) l.ForceLOD(-1); EditorSceneManager.SaveScene(scene, D + "/Scene-validation.unity"); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
