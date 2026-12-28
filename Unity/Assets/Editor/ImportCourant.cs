using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// Courant de la salle (fiche 20) : double prise Mosaic 0 771 02, connecteurs C13, C15 et DisplayPort, cordons souples en préfabriqués.
public static partial class ImportCordon
{
    const string EQ = "Assets/Equipements/";
    static GameObject Pre(string p) { var o = AssetDatabase.LoadAssetAtPath<GameObject>(EQ + p + ".prefab"); if (!o) V("préfabriqué " + p, false, "introuvable"); return o; }
    static CableSouple.FormeBout Forme(float centre, float ancre, float lg, float masse, Vector3[] coins, params Vector4[][] boules) => new() { Centre = new(0, 0, centre), Ancre = new(0, 0, ancre), longueur = lg, masse = masse, Coins = coins, Corps = boules.SelectMany(b => b).ToArray() };
    static readonly CableSouple.FormeBout Rien = new() { Centre = Vector3.zero, Ancre = Vector3.zero, longueur = 10, masse = .01f, Coins = new[] { Vector3.zero }, Corps = new Vector4[0] };

    static GameObject CordonPret(string n, GameObject a, GameObject b, float libre, float lineique, float ray, float mini, float ei, Material ga, CableSouple.FormeBout fa, CableSouple.FormeBout fb)
    {
        var g = new GameObject(n); var c = g.AddComponent<CableSouple>(); c.longueur = libre; c.masseLineique = lineique; c.rayon = ray; c.rayonMini = mini; c.raideur = ei; c.gaine = ga; c.boutsDifferents = true; c.formeB = fb; c.amorti = 2; c.maille = ray > .003f ? .018f : ray > .002f ? .015f : .012f;
        c.Centre = fa.Centre; c.Ancre = fa.Ancre; c.longueurBout = fa.longueur; c.masseBout = fa.masse; c.Coins = fa.Coins; c.Corps = fa.Corps; c.boutA = ((GameObject)PrefabUtility.InstantiatePrefab(a, g.transform)).transform; c.boutB = ((GameObject)PrefabUtility.InstantiatePrefab(b, g.transform)).transform;
        V(n, true, $"masse {(fa.masse + fb.masse + lineique * libre) * 1000:F0} g, câble libre {libre * 1000:F0} mm"); var p = PrefabUtility.SaveAsPrefabAsset(g, $"{D}/{n}.prefab"); Object.DestroyImmediate(g); return p;
    }

    public static void Courant()
    {
        F = new Fiche { dossier = "14-Courant-et-cordons" }; AssetDatabase.Refresh(); var grain = Tex("grain_detail", false, false); var op = Mat("Courant_opaque", Tex("courant_couleur", true, true), Tex("courant_masque", false, true), grain); var phy = Phy("PVC", .4f, .5f, .05f); // hypothèse : frottement usuel
        var gn = Mat("Gaine_noire", null, null, grain); gn.SetColor("_BaseColor", new Color(.010f, .010f, .011f)); gn.SetFloat("_Smoothness", .42f); HDMaterial.ValidateMaterial(gn); EditorUtility.SetDirty(gn);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Vector3 v(float x, float y, float z) => new(x, y, z);
        // double prise : façade en +Z, plan de pose à 7 mm
        var g = Assembler("Prise_077102", "Prise_077102", new[] { op, op }, new[] { .10f, .03f, .003f }); var t = Cadre(g).size; Cote("prise, largeur", t.x, 135, .1f); Cote("prise, profondeur", t.z, 41, .1f); var ec0 = g.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Eclipses")).ToArray(); var rs = g.GetComponentsInChildren<MeshRenderer>().Except(ec0).ToList();
        for (int i = 0; i < 2; i++)
        {
            var p = new GameObject("Prise_" + (i + 1)).transform; p.SetParent(g.transform, false); p.localPosition = v(i == 0 ? .0225f : -.0225f, 0, -.01495f); p.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up); var ps = p.gameObject.AddComponent<PriseSecteur>(); // l'embase 1 est à gauche vue de face
            var e = new GameObject("Eclipses").transform; e.SetParent(g.transform, false); foreach (var r in ec0) { var n = Object.Instantiate(r.gameObject, e, true).GetComponent<MeshRenderer>(); n.name = r.name; rs.Add(n); } e.localPosition = v(-.045f * i, 0, 0); e.SetParent(p, true); ps.eclipses = e.gameObject;
        }
        foreach (var r in ec0) Object.DestroyImmediate(r.gameObject); var lg = g.GetComponent<LODGroup>(); var se = new[] { .10f, .03f, .003f }; lg.SetLODs(Enumerable.Range(0, 3).Select(k => new LOD(se[k], rs.Where(r => r.name.EndsWith("LOD" + k)).ToArray())).ToArray()); lg.RecalculateBounds();
        foreach (int s in new[] { -1, 1 }) { Boite(g, v(s * 52.5f, 0, -3.5f), v(20.2f, 46, 7), phy); Boite(g, v(0, s * 21.3f, -3.5f), v(84.8f, 3.4f, 7), phy); } Boite(g, v(0, 0, -7.5f), v(5.8f, 39, 15), phy); Boite(g, v(0, 0, -25.5f), v(122, 34, 17), phy); foreach (int s in new[] { -1, 1 }) Boite(g, v(s * 64, 0, -27), v(6, 34, 26), phy);
        var rb = g.AddComponent<Rigidbody>(); rb.mass = .09f; rb.isKinematic = true; var pp = Garder(g); // masse : hypothèse
        // connecteurs : nez à l'origine, avant +Z, côté terre en haut
        GameObject Con(string n, float masse, float zmin, params (Vector3 c, Vector3 t)[] bo) { var q = Assembler(n, n, new[] { op, op }, new[] { .10f, .02f, .003f }); Cote(n + ", longueur", -Cadre(q).min.z, -zmin, .1f); foreach (var (c, d) in bo) Boite(q, c, d, phy); var r = q.AddComponent<Rigidbody>(); r.mass = masse; r.isKinematic = true; return Garder(q); }
        (Vector3, Vector3)[] iec = { (v(0, 0, -9.3f), v(23.6f, 15.2f, 18.6f)), (v(0, 0, -32.5f), v(26.4f, 18.4f, 28)), (v(0, 0, -62.5f), v(11, 11, 33)) }; var c13 = Con("IEC_C13", .022f, -79, iec); var c15 = Con("IEC_C15", .022f, -51.5f, iec.Take(2).ToArray()); var dp = Con("DisplayPort", .012f, -56.5f, (v(0, 0, -5.5f), v(15.9f, 4.6f, 11)), (v(0, 0, -25.5f), v(21, 11, 29)), (v(0, 0, -48), v(8, 8, 17)));
        // fiche CEE 7/7 coudée : enveloppe dont l'arrière suit la sortie du cordon
        var sortie = v(-34.58f, 0, -39.92f); var dir = v(-.907f, 0, -.42f).normalized; var rot = Quaternion.LookRotation(-dir, Vector3.up); var env = new GameObject("Bout_CEE77"); var fi = ((GameObject)PrefabUtility.InstantiatePrefab(Pre("07-Bandeau-Legrand-LCS3-646822/Fiche_CEE77"), env.transform)).transform; fi.localRotation = Quaternion.Inverse(rot); Object.DestroyImmediate(fi.GetComponent<Rigidbody>()); var re = env.AddComponent<Rigidbody>(); re.mass = .045f; re.isKinematic = true; var cee = Garder(env);
        Vector3 R(float x, float y, float z) => Quaternion.Inverse(rot) * v(x, y, z); var fcee = new CableSouple.FormeBout { Centre = R(0, 0, -22), Ancre = R(sortie.x, 0, sortie.z), longueur = 50, masse = .045f, Coins = Enumerable.Range(0, 12).SelectMany(i => { float a = i * Mathf.PI / 6, x = 18.45f * Mathf.Cos(a), y = 18.45f * Mathf.Sin(a); return new[] { R(x, y, -.6f), R(x, y, -16) }; }).Concat(new[] { R(-16, 10.5f, -44), R(16, 10.5f, -44), R(-16, -10.5f, -44), R(16, -10.5f, -44), R(9.5f, 0, 19), R(-9.5f, 0, 19) }).ToArray(), Corps = new[] { (-6f, -8f), (6f, -8f), (-8f, -28f), (0f, -28f), (8f, -28f), (-8f, -36f), (8f, -36f) }.Select(q => { var c = R(q.Item1, 0, q.Item2); return new Vector4(c.x, c.y, c.z, 10); }).ToArray() };
        var fiec = Forme(-32, -79, 75, .022f, Coin8(11.8f, -7.6f, 7.6f, 0, -18).Concat(Coin8(13.2f, -9.2f, 9.2f, -18.6f, -36)).Concat(Coin8(5, -5, 5, -78)).ToArray(), Boules(4, 0, 7.4f, -9, -15), Boules(4.2f, 0, 9, -24, -30, -37), Boules(0, 0, 7.5f, -46), Boules(0, 0, 5.4f, -54, -62, -70)); var fdp = Forme(-25, -56.5f, 50, .012f, Coin8(7.95f, -2.3f, 2.3f, 0, -10).Concat(Coin8(10.5f, -5.5f, 5.5f, -11.5f, -33)).Concat(Coin8(3.6f, -3.6f, 3.6f, -56)).ToArray(), Boules(5, 0, 5.4f, -17, -23, -30), Boules(0, 0, 4.6f, -38, -45));
        var ra = new GameObject("Attache"); var rr = ra.AddComponent<Rigidbody>(); rr.isKinematic = true; rr.mass = .01f; var att = Garder(ra); var usb = Pre("08-Console-serie/USB_adaptateur"); var fus = Forme(-26, -53.6f, 54, .010f, Coin8(6, -2.25f, 2.25f, 0, -18.7f).Concat(Coin8(8, -4.2f, 4.2f, -19.2f, -31)).Concat(Coin8(2.2f, -2.2f, 2.2f, -53)).ToArray(), Boules(3.6f, 0, 2.2f, -3, -9, -15), Boules(3.6f, 0, 4.1f, -22, -27, -32), Boules(0, 0, 3.4f, -38, -48));
        // sections H05VV-F : diamètres et masses [CAE], rayon de courbure 4 D en pose fixe [Helukabel] ; raideurs : hypothèses
        float pl = .0528f + .079f; CordonPret("Cordon_poste_C13", cee, c13, 1.8f - pl, .064f, .0034f, .0272f, 3e-3f, gn, fcee, fiec); var f15 = Forme(-26, -51.5f, 52, .022f, Coin8(11.8f, -7.6f, 7.6f, 0, -18).Concat(Coin8(13.2f, -9.2f, 9.2f, -18.6f, -36)).Concat(Coin8(7, -7, 7, -51)).ToArray(), Boules(4, 0, 7.4f, -9, -15), Boules(4.2f, 0, 9, -24, -30, -37), Boules(0, 0, 7.5f, -46)); CordonPret("Cordon_CAB-TA-EU", cee, c15, 2.44f - .0528f - .0515f, .076f, .0036f, .0288f, 4e-3f, gn, fcee, f15); CordonPret("Cordon_bandeau", cee, att, 3 - .0528f, .110f, .0042f, .0336f, 8e-3f, gn, fcee, Rien);
        CordonPret("Cable_DisplayPort", dp, dp, 1.8f - .113f, .055f, .0030f, .024f, 2e-3f, gn, fdp, fdp); CordonPret("Cable_USB_1m8", usb, att, 1.8f - .0536f, .024f, .0018f, .0144f, 6e-4f, gn, fus, Rien);

        var pr = ((GameObject)PrefabUtility.InstantiatePrefab(pp)).transform; pr.position = v(0, .1f, 0); var f1 = ((GameObject)PrefabUtility.InstantiatePrefab(Pre("07-Bandeau-Legrand-LCS3-646822/Fiche_CEE77"))).transform; var em = pr.GetComponentsInChildren<PriseSecteur>(); V("branchement", em.Length == 2 && em[1].Brancher(f1), "fiche à fond"); Physics.SyncTransforms(); float pire = 0; foreach (var a in f1.GetComponentsInChildren<Collider>()) foreach (var c in pr.GetComponentsInChildren<Collider>()) if (Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, c, c.transform.position, c.transform.rotation, out _, out float dd)) pire = Mathf.Max(pire, dd * 1000); V("collisions, fiche à fond", pire < .1f, $"{pire:F2} mm");
        var i1 = ((GameObject)PrefabUtility.InstantiatePrefab(c13)).transform; var i2 = ((GameObject)PrefabUtility.InstantiatePrefab(c15)).transform; var i3 = ((GameObject)PrefabUtility.InstantiatePrefab(dp)).transform; i1.SetPositionAndRotation(v(.09f, .0093f, .13f), Quaternion.Euler(0, 20, 0)); i2.SetPositionAndRotation(v(.04f, .0093f, .14f), Quaternion.Euler(0, 20, 0)); i3.SetPositionAndRotation(v(0, .006f, .14f), Quaternion.Euler(0, 20, 0));
        var (cam, sl, vs) = Decor(); AssetDatabase.SaveAssets(); string f = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-"); sl.transform.rotation = Quaternion.Euler(50, 145, 0);
        void Vue(string nom, Vector3 pos, Vector3 vers, float fov, int lod) { Forcer(lod); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; Image(cam, f + nom + ".png"); }
        Vue("prise", v(.14f, .20f, .32f), v(0, .1f, 0), 26, 0); Vue("prise_lod1", v(.14f, .20f, .32f), v(0, .1f, 0), 26, 1); Vue("connecteurs", v(.14f, .14f, .32f), v(.03f, .005f, .10f), 28, 0); Finir(scene);
    }
}
