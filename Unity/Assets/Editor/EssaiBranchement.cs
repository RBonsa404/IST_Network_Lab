using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// Essais du branchement : approche de travers, effort insuffisant, enclenchement, traction, sortie ergot pressé, arrachement.
public static partial class EssaiCable
{
    public static void Branchements() => Essayer("Assets/Equipements/03-Prise-Legrand-Mosaic-076546/Prise_076546.prefab", "../Rendus/03-Prise-Legrand-Mosaic-076546/", 0, -.0862f);
    public static void BranchementsPanneau() => Essayer("Assets/Equipements/05-Panneau-Legrand-LCS3-033761/Panneau_033761.prefab", "../Rendus/05-Panneau-Legrand-LCS3-033761/", 11, -.6f); // ports 12 et 13, voisins

    public static void BranchementsSwitch() => Essayer("Assets/Equipements/06-Switch-Cisco-C9200L-24T-4G/Switch_C9200L-24T-4G.prefab", "../Rendus/06-Switch-Cisco-C9200L-24T-4G/", 11, -.6f); // port 12 en bas, port 13 en haut

    static void Essayer(string pp, string sor, int p0, float zMur)
    {
        var cols = Decor(true); Object.DestroyImmediate(cols[1].gameObject);
        var mur = GameObject.CreatePrimitive(PrimitiveType.Cube); mur.name = "Mur"; mur.transform.localScale = new Vector3(2, 1, .1f); mur.transform.position = new Vector3(0, .5f, zMur); mur.GetComponent<Renderer>().sharedMaterial = cols[0].GetComponent<Renderer>().sharedMaterial;
        var prise = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(pp))).transform; prise.position = new Vector3(0, .3f, 0); Physics.SyncTransforms(); Branchement.Recenser(); var ports = prise.GetComponentsInChildren<PortRJ45>().OrderBy(q => -q.transform.position.x).ToArray(); var so = new GameObject("Sonde essai"); so.transform.position = Vector3.down * 4000; var sonde = so.AddComponent<SphereCollider>(); sonde.isTrigger = true;
        var gardes = new System.Collections.Generic.List<CableSouple>(); GameObject.Find("Soleil").transform.rotation = Quaternion.Euler(50, 145, 0);
        for (int cas = 0; cas < 2; cas++)
        {
            croise = cas == 1; string nom = croise ? "StarTech" : "Legrand"; var c = Creer(nom, new Vector3(.3f - cas * .75f, .5f, .35f), new Vector3(.5f - cas * .75f, .5f, .45f), Vector3.down); var br = c.gameObject.AddComponent<Branchement>(); int ev = 0, arr = 0; br.Change += (e, p, enc, force) => { ev++; if (force) arr++; };
            var tous = prise.GetComponentsInChildren<Collider>().Concat(new[] { cols[0], mur.GetComponent<Collider>() }).ToArray(); var m = new Mes { rayon = 9 }; var ch = new Stopwatch(); int np = 0; double pire = 0; float saut = 0;
            for (int e = 0; e < 2; e++)
            {
                if (croise && e == 1) break; var po = ports[p0 + (croise ? 1 : 0)]; var t = po.transform; // chaque cordon garde un bout branché
                void Aller(float recul, float lat, float ang, bool presse, int pas) { for (int i = 0; i < pas; i++) { br.Tenir(0, t.TransformPoint(lat * .001f, lat * .0005f, -recul * .001f), t.rotation * Quaternion.Euler(ang, ang, 0), presse); Avancer(); } }
                void Avancer() { Vector3 av = c.boutA.position; long q = Stopwatch.GetTimestamp(); br.Pas(dt); c.Pas(dt); double ms = (Stopwatch.GetTimestamp() - q) * 1e3 / Stopwatch.Frequency; pire = System.Math.Max(pire, ms); np++; if (br.Port(0)) saut = Mathf.Max(saut, (c.boutA.position - av).magnitude * 1000); Physics.SyncTransforms(); if (np > 60) Mesurer(c, ref m, tous, sonde); }
                Aller(60, 4, 10, false, 60); Aller(13, 3, 8, false, 25); V(nom + " guidage", br.Port(0) == po && (!po.volet || po.Levee > 0), $"pris par le port, volet levé à {po.Levee * 100:F0} %");
                float f0 = 12 / br.raideurMain * 1000; Aller(0, 0, 0, false, 15); for (int i = 0; i < 20; i++) Aller(br.Recul(0) - f0, 0, 0, false, 1); V(nom + " à 12 N", !br.Enclenche(0) && br.Recul(0) > .35f, $"pas enclenché, reste {br.Recul(0):F2} mm, ergot à {br.Angle(0):F1}°");
                float rr = 0; for (int i = 0; i < 20 && !br.Enclenche(0); i++) { Aller(br.Recul(0) - 16 / br.raideurMain * 1000, 0, 0, false, 1); rr = br.Force(0); } Aller(-3, 0, 0, false, 5); V(nom + " à 16 N", br.Enclenche(0) && po.Enclenche && ev == 1 && br.Recul(0) < .01f, $"enclenché, recul {br.Recul(0):F2} mm, ergot à {br.Angle(0):F1}°, volet {po.Levee * 100:F0} %");
                for (int i = 0; i < 40; i++) Aller(br.Recul(0) + 49 / br.raideurMain * 1000, 0, 0, false, 1); V(nom + " traction 49 N", br.Enclenche(0) && br.Recul(0) <= .351f, $"tient, jeu {br.Recul(0):F2} mm pour 1,14 au plus");
                float fs = 0; float r0 = br.Recul(0); for (int i = 0; i < 200 && br.Port(0); i++) { Aller(r0 + i * .1f, 0, 0, true, 1); if (br.Port(0)) fs = Mathf.Max(fs, -br.Force(0)); } V(nom + " ergot pressé", !br.Port(0) && arr == 0 && ev == 2 && fs > 3 && fs <= 20, $"sort sous {fs:F1} N pour 20 au plus, volet {po.Levee * 100:F0} %");
                Aller(30, 0, 0, false, 10); Aller(12, 0, 0, false, 15); Aller(-6, 0, 0, false, 15); bool re = br.Enclenche(0); for (int i = 0; i < 20 && br.Enclenche(0); i++) Aller(br.Recul(0) + 13.5f, 0, 0, false, 1); V(nom + " arrachement 54 N", re && arr == 1, "l'ergot cède au-delà de 50 N");
                Aller(40, 0, 0, false, 15); Aller(12, 0, 0, false, 15); Aller(-6, 0, 0, false, 15); br.Lacher(0); int n = 0; for (; n < 900 && !c.Fige; n++) Avancer(); V(nom + " pendu à la prise", br.Enclenche(0) && c.Fige && m.pen < .001f && m.rayon >= .024f && m.etir < .01f, $"figé à {n * dt:F1} s, enfoncement {m.pen * 1000:F2} mm, rayon mini {m.rayon * 1000:F1} mm, étirement {m.etir * 100:F2} %, pas le plus grand {saut:F2} mm, pire calcul {pire:F2} ms");
                c.Habiller(true); gardes.Add(c); break;
            }
        }
        foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) g.ForceLOD(0);
        if (p0 > 0) Photo(sor + "unity-branche_panneau.png", new Vector3(-.35f, .55f, .8f), new Vector3(0, .27f, .05f), 28, 24, 1920, 1080);
        Photo(sor + "unity-branche.png", new Vector3(.16f, .40f, .30f), new Vector3(0, .285f, 0), 22, 24, 1920, 1080); Photo(sor + "unity-branche_face.png", new Vector3(0, .25f, .28f), new Vector3(0, .29f, 0), 22, 24, 1920, 1080); Photo(sor + "unity-branche_loin.png", new Vector3(.5f, .75f, 1.3f), new Vector3(0, .17f, .1f), 45, 24, 1920, 1080);
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
