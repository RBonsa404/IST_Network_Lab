using System.Linq;
using UnityEditor;
using UnityEngine;

/// Un vrai cordon Legrand, du port réseau du poste au testeur : enclenchement, pose, lecture du lien à 1000 Mb/s.
public static partial class EssaiCable
{
    public static void PosteInverse() => Poste(true);
    public static void Poste() => Poste(false);
    static void Poste(bool inverse)
    {
        var cols = Decor(true); Object.DestroyImmediate(cols[1].gameObject); GameObject.Find("Soleil").transform.rotation = Quaternion.Euler(50, -20, 0);
        GameObject Inst(string p, Vector3 pos, Quaternion rot) { var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipements/" + p + ".prefab")); o.transform.SetPositionAndRotation(pos, rot); return o; }
        var uc = Inst("11-Poste-HP/Tour_HP", new Vector3(0, 0, .30f), Quaternion.identity).GetComponent<UniteCentrale>(); var te = Inst("10-Testeur-Fluke-MS2-100/Testeur_MS2-100", new Vector3(.38f, .0361f, -.40f), Quaternion.LookRotation(Vector3.up, Vector3.forward)).GetComponent<TesteurCable>(); Physics.SyncTransforms(); Branchement.Recenser();
        var so = new GameObject("Sonde essai"); so.transform.position = Vector3.down * 4000; var sonde = so.AddComponent<SphereCollider>(); sonde.isTrigger = true; var tous = uc.GetComponentsInChildren<Collider>().Concat(te.GetComponentsInChildren<Collider>()).Append(cols[0]).ToArray();
        te.Appuyer(TesteurCable.Touche.Marche, 0); uc.luminance = 11; uc.Appuyer(); float h = 0;
        for (int cas = 0; cas < 2; cas++)
        {
        bool enS = cas == 1 != inverse; te.transform.SetPositionAndRotation(enS ? new Vector3(.38f, .0361f, -.40f) : new Vector3(.36f, .0361f, .15f), Quaternion.LookRotation(Vector3.up, enS ? Vector3.forward : Vector3.back)); Physics.SyncTransforms(); string t = enS ? ", testeur retourné" : ""; var pa = uc.reseau.transform; var pb = te.port.transform; var c = Creer("Legrand", pa.TransformPoint(0, 0, -.06f), pb.TransformPoint(0, 0, -.06f), Vector3.back); var br = c.gameObject.AddComponent<Branchement>(); var m = new Mes { rayon = 9 }; int np = 0;
        void Avancer() { br.Pas(dt); c.Pas(dt); Physics.SyncTransforms(); if (++np > 150) { float r0 = m.rayon, e0 = m.pen; Mesurer(c, ref m, tous, sonde); if (m.pen > e0 && m.pen > .0005f) Debug.Log($"CORDON enfonce{t} pas {np} {m.pen * 1000:F2} mm {m.ou}, traversées {CableSouple.Traversees}, étirement {m.etir * 100:F1} %"); if (m.rayon < 24e-3f && m.rayon < r0) { var q = c.Points; int im = 1; float km = 0; for (int i = 1; i < q.Length - 1; i++) { Vector3 u = q[i] - q[i - 1], w = q[i + 1] - q[i]; float k = Vector3.Angle(u, w); if (k > km) { km = k; im = i; } } Debug.Log($"CORDON pli{t} pas {np} rayon {m.rayon * 1000:F1} mm au point {im}/{q.Length}"); } } }
        void Brancher(int e, Transform p) { for (int i = 0; i < 80; i++) { br.Tenir(e, p.TransformPoint(0, 0, -.06f), p.rotation, false); Avancer(); } for (int i = 0; i < 30; i++) { br.Tenir(e, p.TransformPoint(0, 0, -.012f), p.rotation, false); Avancer(); } for (int i = 0; i < 40 && !br.Enclenche(e); i++) { br.Tenir(e, p.TransformPoint(0, 0, (5 - br.Recul(e)) * .001f), p.rotation, false); Avancer(); } br.Lacher(e); }
        Brancher(0, pa); V("cordon au poste" + t, br.Enclenche(0) && br.Port(0) == uc.reseau, "fiche enclenchée"); Brancher(1, pb); int n = 0; for (; n < 900 && !c.Fige; n++) Avancer(); if (enS) { float vif = m.rayon; m.rayon = 9; Mesurer(c, ref m, tous, sonde); Debug.Log($"CORDON pli passager pendant le retournement : {vif * 1000:F1} mm ; au repos {m.rayon * 1000:F1} mm"); } h += 2.5f; te.Pas(h);
        V("cordon posé" + t, br.Enclenche(0) && br.Enclenche(1) && c.Fige && m.pen < .001f && m.rayon >= .024f, $"figé, enfoncement {m.pen * 1000:F2} mm ({m.ou}), rayon mini {m.rayon * 1000:F1} mm"); V("testeur sur le poste allumé", te.Segment(46), "port Ethernet reconnu, 1000 Mb/s"); uc.Appuyer(); h += 2.5f; te.Pas(h); V("testeur sur le poste éteint", !te.Segment(46), "plus de lien");
        uc.Appuyer(); h += 2.5f; te.Pas(h); if (enS) { Object.DestroyImmediate(c.gameObject); Branchement.Recenser(); continue; } c.Habiller(true); foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) g.ForceLOD(0); Photo("../Rendus/11-Poste-HP/unity-branche.png", new Vector3(.25f, .55f, -1.15f), new Vector3(.12f, .02f, -.15f), 40, 24, 1920, 1080); Photo("../Rendus/11-Poste-HP/unity-port.png", new Vector3(.12f, .16f, -.42f), pa.position, 14, 24, 1280, 960); Object.DestroyImmediate(c.gameObject); Branchement.Recenser();
        }
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
