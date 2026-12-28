using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// Chaîne de console : câble CAB-CONSOLE-RJ45 (fiche 09) et adaptateur ICUSB232V2 (fiche 14), en deux préfabriqués prêts à poser.
public static partial class ImportCordon
{
    static Vector3[] Coin8(float x, float y0, float y1, params float[] z) => z.SelectMany(q => new[] { new Vector3(-x, y0, q), new Vector3(x, y0, q), new Vector3(-x, y1, q), new Vector3(x, y1, q) }).ToArray();
    static Vector4[] Boules(float x, float y, float r, params float[] z) => z.SelectMany(q => x > 0 ? new[] { new Vector4(-x, y, q, r), new Vector4(x, y, q, r) } : new[] { new Vector4(0, y, q, r) }).ToArray();

    public static void Serie()
    {
        F = new Fiche { dossier = "08-Console-serie" }; AssetDatabase.Refresh(); var grain = Tex("grain_detail", false, false);
        var op = Mat("Connecteur_opaque", Tex("connecteur_couleur", true, true), Tex("connecteur_masque", false, true), grain); var gp = Mat("Gaine_plate", Tex("gaine_plate_couleur", true, false), Tex("gaine_plate_masque", false, false), grain); var gt = Mat("Gaine_tresse", Tex("gaine_tresse_couleur", true, false), Tex("gaine_tresse_masque", false, false), null); var pc = Verre("Polycarbonate", new Color(.90f, .93f, .96f, .06f), .93f);
        AssetDatabase.DeleteAsset(M + "PVC.physicMaterial"); var phy = new PhysicsMaterial("PVC") { dynamicFriction = .4f, staticFriction = .5f, bounciness = .05f }; AssetDatabase.CreateAsset(phy, M + "PVC.physicMaterial"); // hypothèse : frottement usuel
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject Con(string n, float masse, float zmax, float zmin, float larg, params (Vector3 c, Vector3 t)[] bo)
        {
            var g = Assembler(n, n, new[] { op, pc }, new[] { .10f, .02f, .003f }); var b = g.GetComponentsInChildren<MeshRenderer>().First(r => r.name == n + "_LOD0").bounds; foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) if (r.name.EndsWith("LOD0")) b.Encapsulate(r.bounds);
            V(n + " cotes", Mathf.Abs(b.max.z * 1000 - zmax) < .1f && Mathf.Abs(b.min.z * 1000 - zmin) < .1f && Mathf.Abs(b.size.x * 1000 - larg) < .1f, $"avant {b.max.z * 1000:F2}, arrière {b.min.z * 1000:F2}, largeur {b.size.x * 1000:F2} mm");
            foreach (var (c, t) in bo) Boite(g, c, t, phy); var rb = g.AddComponent<Rigidbody>(); rb.mass = masse; rb.isKinematic = true; var pre = PrefabUtility.SaveAsPrefabAsset(g, $"{D}/{n}.prefab"); Object.DestroyImmediate(g); return pre;
        }
        Vector3 v(float x, float y, float z) => new(x, y, z);
        var rj = Con("RJ45_console", .002f, .8f, -21.65f, 11.68f, (v(0, 3.3f, -10.8f), v(11.68f, 6.6f, 21.65f)));
        var df = Con("DB9_console", .014f, 6.1f, -45.5f, 34, (v(0, 0, -2.9f), v(34, 15.8f, 6.5f)), (v(0, 0, 3), v(16, 7.6f, 6)), (v(0, 0, -20), v(18.6f, 13.4f, 28)), (v(-12.6f, 0, -19.5f), v(8.2f, 8.2f, 27)), (v(12.6f, 0, -19.5f), v(8.2f, 8.2f, 27)), (v(0, 0, -39.7f), v(11.5f, 8.4f, 11.5f)));
        var dm = Con("DB9_adaptateur", .019f, 6.1f, -61.4f, 35, (v(0, 0, -2.3f), v(35, 20, 5.3f)), (v(12.5f, 0, 3), v(5, 5, 6)), (v(-12.5f, 0, 3), v(5, 5, 6)), (v(0, 0, -20), v(26, 14.4f, 31)), (v(0, 0, -43), v(14, 11, 16)), (v(0, 0, -56), v(8.5f, 8.5f, 11)));
        var us = Con("USB_adaptateur", .010f, 0, -53.6f, 16, (v(0, 0, -9.4f), v(12, 4.5f, 18.75f)), (v(0, 0, -26), v(16, 8.4f, 15)), (v(0, 0, -39.6f), v(14.6f, 7.4f, 10.4f)), (v(0, 0, -49), v(6.6f, 6.6f, 9)));
        var fdf = new CableSouple.FormeBout { Centre = v(0, 0, -16), Ancre = v(0, 0, -45.5f), longueur = 52, masse = .014f, Coins = Coin8(17, -7.9f, 7.9f, .35f, -6.2f).Concat(Coin8(8, -3.8f, 3.8f, 6.1f)).Concat(Coin8(16.6f, -3.8f, 3.8f, -33)).Concat(Coin8(4.5f, -3.4f, 3.4f, -45)).ToArray(), Corps = Boules(3, 0, 6.6f, -12, -20, -28).Concat(Boules(12.6f, 0, 4.1f, -10, -15, -20, -25, -29)).Concat(Boules(0, 0, 4.4f, -36, -40)).ToArray() };
        var fdm = new CableSouple.FormeBout { Centre = v(0, 0, -22), Ancre = v(0, 0, -61.4f), longueur = 67, masse = .019f, Coins = Coin8(17.5f, -10, 10, .35f, -5).Concat(Coin8(14.5f, -2.4f, 2.4f, 6.1f)).Concat(Coin8(2.8f, -2.8f, 2.8f, -61)).ToArray(), Corps = Boules(5.5f, 0, 7.2f, -12, -18, -24, -30).Concat(Boules(0, 0, 6.2f, -37, -41)).Concat(Boules(0, 0, 5.2f, -46, -50)).Concat(Boules(0, 0, 4.3f, -54, -58)).ToArray() };
        var fus = new CableSouple.FormeBout { Centre = v(0, 0, -26), Ancre = v(0, 0, -53.6f), longueur = 54, masse = .010f, Coins = Coin8(6, -2.25f, 2.25f, 0, -18.7f).Concat(Coin8(8, -4.2f, 4.2f, -19.2f, -31)).Concat(Coin8(7.5f, -3.7f, 3.7f, -41.2f, -44.4f)).Concat(Coin8(2.2f, -2.2f, 2.2f, -53)).ToArray(), Corps = Boules(3.6f, 0, 2.2f, -3, -7, -11, -15).Concat(Boules(3.6f, 0, 4.1f, -22, -27, -32)).Concat(Boules(0, 0, 3.6f, -37)).Concat(Boules(0, 0, 3.2f, -48)).ToArray() };
        void Cable(string n, GameObject a, GameObject b, float lg, float ml, float ray, float mini, float plat, float ei, Material ga, CableSouple.FormeBout fa, CableSouple.FormeBout fb, bool rjA)
        {
            var g = new GameObject(n); var c = g.AddComponent<CableSouple>(); c.longueur = lg; c.masseLineique = ml; c.rayon = ray; c.rayonMini = mini; c.plat = plat; c.raideur = ei; c.gaine = ga; c.boutsDifferents = true; c.formeB = fb;
            if (fa != null) { c.Centre = fa.Centre; c.Ancre = fa.Ancre; c.longueurBout = fa.longueur; c.masseBout = fa.masse; c.Coins = fa.Coins; c.Corps = fa.Corps; }
            else { c.Centre = v(0, 3.3f, -11); c.Ancre = v(0, 3.3f, -21.65f); c.longueurBout = 22; c.masseBout = .002f; c.Coins = c.Coins.Take(8).Concat(new[] { v(-3.1f, 12.9f, -15), v(3.1f, 12.9f, -15) }).ToArray(); c.Corps = c.Corps.Take(10).ToArray(); }
            c.boutA = ((GameObject)PrefabUtility.InstantiatePrefab(a, g.transform)).transform; c.boutB = ((GameObject)PrefabUtility.InstantiatePrefab(b, g.transform)).transform; if (rjA) g.AddComponent<Branchement>().rj45B = false;
            float tot = c.masseBout + fb.masse + ml * lg; V(n, true, $"masse {tot * 1000:F1} g, câble libre {lg * 1000:F1} mm"); PrefabUtility.SaveAsPrefabAsset(g, $"{D}/{n}.prefab"); Object.DestroyImmediate(g);
        }
        // hypothèses : masses du câble console, raideurs, rayons de courbure ; mesuré : longueurs hors tout 1 828,8 et 430 mm, masse 40 g de l'adaptateur
        Cable("Cable_console", rj, df, 1.8288f - .02245f - .0516f, .028f, .0012f, .012f, .0029f, 5e-4f, gp, null, fdf, true);
        Cable("Adaptateur_USB_serie", dm, us, .3089f, .0356f, .0023f, .023f, 0, 1.2e-3f, gt, fdm, fus, false);
        AssetDatabase.SaveAssets(); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
