using System.Linq;
using UnityEditor;
using UnityEngine;

/// Le testeur lit le cordon réellement branché : droit, un fil coupé, une paire coupée, adaptateur absent, court-circuit, croisé, port de switch.
public static partial class EssaiCable
{
    public static void Testeur()
    {
        const string S = "Assets/Equipements/10-Testeur-Fluke-MS2-100/"; string sor = "../Rendus/10-Testeur-Fluke-MS2-100/"; var cols = Decor(true); Object.DestroyImmediate(cols[1].gameObject); GameObject.Find("Soleil").transform.rotation = Quaternion.Euler(55, 200, 0);
        T Inst<T>(string p, Vector3 pos, Vector3 haut) where T : Component { var o = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p))).GetComponent<T>(); o.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.up, haut)); return o; }
        var te = Inst<TesteurCable>(S + "Testeur_MS2-100.prefab", new Vector3(-.12f, .0361f, 0), Vector3.forward); var ad = Inst<Transform>(S + "Adaptateur_MS2.prefab", new Vector3(.16f, .0346f, .16f), Vector3.back); Physics.SyncTransforms(); Branchement.Recenser(); var pd = ad.GetComponentInChildren<PortRJ45>(); var so = new GameObject("Sonde essai"); so.transform.position = Vector3.down * 4000; var sonde = so.AddComponent<SphereCollider>(); sonde.isTrigger = true;
        var tous = te.GetComponentsInChildren<Collider>().Concat(ad.GetComponentsInChildren<Collider>()).Append(cols[0]).ToArray(); float h = 0;
        string Voir() { h += 1; te.Pas(Mathf.Ceil(h / .8f) * .8f + .1f); h = Mathf.Ceil(h / .8f) * .8f + .1f; return ""; } // instant où les segments clignotants sont visibles
        bool Haut(int c, int n) { byte[] k = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F }; for (int j = 0; j < 7; j++) if (te.Segment(60 + 7 * c + j) != (n >= 0 && (k[n] >> j & 1) != 0)) return false; return true; }
        int Fil(int c) => Enumerable.Range(0, 4).Count(j => te.Segment(132 + 4 * c + j)); int[] ordre = { 1, 2, 3, 6, 4, 5, 7, 8 }; bool Cache(int i) { te.Pas(h + .4f); bool v = !te.Segment(i); te.Pas(h); return v; }
        te.Appuyer(TesteurCable.Touche.Marche, 0);
        for (int cas = 0; cas < 2; cas++)
        {
            croise = cas == 1; string nom = croise ? "StarTech" : "Legrand"; var pa = te.port.transform; var pb = pd.transform; Vector3 a0 = pa.TransformPoint(0, 0, -.06f), b0 = pb.TransformPoint(0, 0, -.06f);
            var c = Creer(nom, a0, b0, Vector3.forward); var br = c.gameObject.AddComponent<Branchement>(); if (croise) br.fils = Branchement.Croise; var m = new Mes { rayon = 9 }; int np = 0;
            void Avancer() { br.Pas(dt); c.Pas(dt); Physics.SyncTransforms(); if (++np > 150) Mesurer(c, ref m, tous, sonde); }
            void Brancher(int e, Transform p) { for (int i = 0; i < 80; i++) { br.Tenir(e, p.TransformPoint(0, 0, -.06f), p.rotation, false); Avancer(); } for (int i = 0; i < 30; i++) { br.Tenir(e, p.TransformPoint(0, 0, -.012f), p.rotation, false); Avancer(); } for (int i = 0; i < 40 && !br.Enclenche(e); i++) { br.Tenir(e, p.TransformPoint(0, 0, (5 - br.Recul(e)) * .001f), p.rotation, false); Avancer(); } br.Lacher(e); }
            Brancher(0, pa); Voir();
            if (!croise) V("testeur, sans adaptateur", te.Lue.branche && !te.Segment(36) && Enumerable.Range(0, 8).All(i => Fil(i) == 4 && Haut(i, -1)), "huit fils, pas de chiffres en haut");
            Brancher(1, pb); int n = 0; for (; n < 900 && !c.Fige; n++) Avancer(); Voir(); V(nom + " posé entre testeur et adaptateur", br.Enclenche(0) && br.Enclenche(1) && c.Fige && m.pen < .001f && m.rayon >= .024f, $"figé, enfoncement {m.pen * 1000:F2} mm, rayon mini {m.rayon * 1000:F1} mm");
            string sfx = croise ? "croise" : "droit"; c.Habiller(true); foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) g.ForceLOD(0);
            void Ecran(string f) => Photo(sor + "unity-ecran-" + f + ".png", te.transform.TransformPoint(0, .06f, .30f), te.transform.TransformPoint(0, .092f, 0), 17, 24, 960, 960);
            if (!croise)
            {
                V("écran, cordon droit", te.Segment(36) && !te.Segment(55) && Enumerable.Range(0, 8).All(i => Fil(i) == 4 && Haut(i, ordre[i])), $"longueur {te.Lue.longueur:F2} m, huit fils droits, sans alerte"); Ecran(sfx); Photo(sor + "unity-branche.png", new Vector3(.02f, .55f, -.45f), new Vector3(.02f, 0, .16f), 48, 24, 1920, 1080);
                br.coupure[3] = .75f; Voir(); V("écran, fil 4 coupé aux trois quarts", Fil(4) == 3 && Haut(4, -1) && Haut(5, 5) && te.Segment(55), "trois segments, alerte (manuel p. 16)"); Ecran("coupure"); te.Appuyer(TesteurCable.Touche.Haut, h); te.Appuyer(TesteurCable.Touche.Haut, h); te.Appuyer(TesteurCable.Touche.Haut, h); Voir(); V("détail de la paire 4-5", te.Paire == 2 && te.Segment(31) && Fil(0) == 0 && Fil(4) == 3, "loupe, une seule paire"); te.Appuyer(TesteurCable.Touche.Haut, h); te.Appuyer(TesteurCable.Touche.Haut, h);
                br.coupure[4] = .75f; Voir(); V("écran, paire 4-5 coupée", !te.Segment(55) && Fil(4) == 3 && Fil(5) == 3, "pas d'alerte (manuel p. 16)"); br.coupure[3] = br.coupure[4] = 0;
                pd.adaptateurDistant = false; pd.vitesse = 1000; Voir(); V("écran, port de switch", te.Segment(46) && !te.Segment(36), "icône du port et 1000"); pd.vitesse = 0; pd.adaptateurDistant = true; Object.DestroyImmediate(c.gameObject); foreach (var p in new[] { te.port, pd }) V("port libéré", !p.Cordon, p.name); Branchement.Recenser();
            }
            else { V("écran, cordon croisé", te.Segment(55) && Haut(0, 3) && Haut(1, 6) && Haut(2, 1) && Haut(3, 2) && Haut(4, 4) && Cache(123), "36 12 45 78 en haut, chiffres qui clignotent (manuel p. 19)"); Ecran(sfx); }
        }
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
