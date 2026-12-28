using System.Linq;
using UnityEditor;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

/// Chaîne de console : RJ45 dans le port console du switch, DE-9 accouplés, fiche USB posée. Câble plat et bouts différents.
public static partial class EssaiCable
{
    static Vector3[] Arc(Vector3 a, Vector3 b, Vector3 bas, float longueur)
    {
        float corde = (b - a).magnitude, lo = .001f, hi = 2 * Mathf.PI - .001f; for (int i = 0; i < 60; i++) { float m = (lo + hi) / 2; if (2 * Mathf.Sin(m / 2) / m > corde / longueur) lo = m; else hi = m; }
        float R = longueur / lo; Vector3 x = (b - a).normalized, y = bas.normalized, o = (a + b) / 2 - y * R * Mathf.Cos(lo / 2); return Enumerable.Range(0, 201).Select(i => { float f = -lo / 2 + lo * i / 200; return o + x * (R * Mathf.Sin(f)) + y * (R * Mathf.Cos(f)); }).ToArray();
    }

    public static void Serie()
    {
        const string S = "Assets/Equipements/08-Console-serie/"; string sor = "../Rendus/08-Console-serie/"; var cols = Decor(true); Object.DestroyImmediate(cols[1].gameObject); GameObject.Find("Soleil").transform.rotation = Quaternion.Euler(50, 25, 0);
        T Inst<T>(string p) where T : Component => ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p))).GetComponent<T>();
        var sw = Inst<Transform>("Assets/Equipements/06-Switch-Cisco-C9200L-24T-4G/Switch_C9200L-24T-4G.prefab"); sw.SetPositionAndRotation(new Vector3(0, .12f, .2f), Quaternion.identity); Physics.SyncTransforms(); Branchement.Recenser(); var po = sw.GetComponentsInChildren<PortRJ45>().First(q => q.name == "Console_RJ45"); var t = po.transform;
        var c = Inst<CableSouple>(S + "Cable_console.prefab"); var br = c.GetComponent<Branchement>(); var d = Inst<CableSouple>(S + "Adaptateur_USB_serie.prefab");
        Vector3 a0 = t.position + new Vector3(.1f, .25f, -.25f), b0 = new(.35f, .35f, -.55f); c.Poser(Arc(a0, b0, new Vector3(.4f, .1f, -1), c.longueur), Vector3.up, Vector3.up); Vector3 u0 = new(-.15f, .20f, -.75f); d.Poser(Arc(b0 + new Vector3(-.12f, 0, -.1f), u0, Vector3.down, d.longueur), Vector3.up, Vector3.up);
        var so = new GameObject("Sonde essai"); so.transform.position = Vector3.down * 4000; var sonde = so.AddComponent<SphereCollider>(); sonde.isTrigger = true; var tous = sw.GetComponentsInChildren<Collider>().Append(cols[0]).ToArray(); var mc = new Mes { rayon = 9 }; var md = new Mes { rayon = 9 }; double pire = 0, som = 0; int np = 0;
        // les deux DE-9 dans la main : face à face, brides à 6,2 mm, haut du même côté
        Vector3 main = new(.12f, .16f, -.62f); Quaternion qa = Quaternion.LookRotation(new Vector3(-1, 0, -.15f), Vector3.up);
        void Avancer(float recul, bool tenir, Vector3 m)
        {
            if (br && !po.Enclenche) br.Tenir(0, t.TransformPoint(0, 0, -recul * .001f), t.rotation, false);
            if (tenir) { br.Tenir(1, m, qa, false); d.Tenir(0, c.boutB.TransformPoint(0, 0, .0062f), c.boutB.rotation * Quaternion.Euler(0, 180, 0)); }
            long q = Stopwatch.GetTimestamp(); br.Pas(dt); c.Pas(dt); d.Pas(dt); double ms = (Stopwatch.GetTimestamp() - q) * 1e3 / Stopwatch.Frequency; np++; Physics.SyncTransforms(); if (np > 100) { pire = System.Math.Max(pire, ms); som += ms; Mesurer(c, ref mc, tous, sonde); Mesurer(d, ref md, tous, sonde); }
        }
        for (int i = 0; i < 80; i++) Avancer(60, true, main); for (int i = 0; i < 30; i++) Avancer(12, true, main); for (int i = 0; i < 40 && !po.Enclenche; i++) Avancer(br.Recul(0) - 5, true, main); V("console, RJ45", br.Enclenche(0) && po.Enclenche, "enclenché dans le port console du switch");
        br.Lacher(0); for (int i = 0; i < 60; i++) Avancer(0, true, main); float ec = Vector3.Distance(d.boutA.position, c.boutB.TransformPoint(0, 0, .0062f)) * 1000; V("console, DE-9", ec < .3f && Quaternion.Angle(d.boutA.rotation, c.boutB.rotation * Quaternion.Euler(0, 180, 0)) < .5f, $"accouplés, écart {ec:F2} mm"); V("console, DE-9 hors port RJ45", !br.Port(1), "le bout DE-9 ignore les ports RJ45");
        for (int i = 0; i < 100; i++) Avancer(0, true, Vector3.Lerp(main, new Vector3(.12f, .0101f, -.62f), i / 80f)); d.Tenir(0, d.boutA.position, d.boutA.rotation);
        int n = 0; for (; n < 700 && !(c.Fige && d.Fige); n++) Avancer(0, false, main);
        V("console, posé", c.Fige && mc.pen < .001f && mc.rayon >= c.rayonMini && mc.etir < .01f, $"figé à {n * dt:F1} s, enfoncement {mc.pen * 1000:F2} mm, rayon mini {mc.rayon * 1000:F1} mm pour {c.rayonMini * 1000:F0}, étirement {mc.etir * 100:F2} %"); V("adaptateur, posé", d.Fige && md.pen < .001f && md.rayon >= d.rayonMini && md.etir < .01f, $"enfoncement {md.pen * 1000:F2} mm, rayon mini {md.rayon * 1000:F1} mm pour {d.rayonMini * 1000:F0}, étirement {md.etir * 100:F2} %");
        V("calcul des deux câbles", som / (np - 100) < 4, $"{som / (np - 100):F2} ms par pas en moyenne, pire {pire:F2} ms (éditeur)");
        c.Habiller(true); d.Habiller(true); foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) g.ForceLOD(0); Vector3 u = d.boutB.position, w = c.boutB.position;
        Photo(sor + "unity-chaine.png", new Vector3(.75f, .75f, -1.45f), new Vector3(.10f, .02f, -.38f), 34, 24, 1920, 1080); Photo(sor + "unity-de9.png", w + new Vector3(.02f, .16f, -.22f), w + new Vector3(-.02f, 0, 0), 30, 24, 1920, 1080); Photo(sor + "unity-usb.png", u + new Vector3(.06f, .15f, -.18f), u, 30, 24, 1920, 1080); Photo(sor + "unity-rj45.png", t.position + new Vector3(.12f, .13f, -.22f), t.position, 24, 24, 1920, 1080);
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
