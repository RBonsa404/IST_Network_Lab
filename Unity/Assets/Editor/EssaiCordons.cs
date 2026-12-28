using System.Linq;
using UnityEditor;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

/// Cordons du poste et du local (fiche 20) : chacun est lâché en boucle au-dessus du sol, puis on le laisse se poser.
public static partial class EssaiCable
{
    /// Diagnostic : quel point du cordon C13 bouge encore, et de combien, toutes les 0,4 s.
    public static void CordonsDiag()
    {
        var cols = Decor(true); Object.DestroyImmediate(cols[1].gameObject); var c = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipements/14-Courant-et-cordons/Cordon_poste_C13.prefab"))).GetComponent<CableSouple>(); float w = c.longueur * .32f; c.Poser(Arc(new Vector3(-w, .16f, 0), new Vector3(w, .16f, 0), new Vector3(0, .12f, 1), c.longueur), Vector3.up, Vector3.up);
        var F_ = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance; var fp = typeof(CableSouple).GetField("p", F_); int N = ((Unity.Collections.NativeArray<Unity.Mathematics.float3>)fp.GetValue(c)).Length; var r = new Vector3[N + 2]; var ra = Quaternion.identity; var rb = ra;
        for (int i = 0; i < 1000 && !c.Fige; i++)
        {
            c.Pas(dt); Physics.SyncTransforms(); if (i % 20 != 19) continue; var p = (Unity.Collections.NativeArray<Unity.Mathematics.float3>)fp.GetValue(c); float dm = 0; int km = 0;
            for (int k = 0; k < N + 2; k++) { Vector3 x = k < N ? (Vector3)p[k] : (k == N ? c.boutA : c.boutB).position; float dd = (x - r[k]).magnitude; if (dd > dm) { dm = dd; km = k; } r[k] = x; }
            Debug.Log($"CORDON diag {(i + 1) * dt:F1} s point {km}/{N} {dm * 1000:F2} mm, fiche {(r[N]).y * 1000:F1} mm tourne {Quaternion.Angle(ra, c.boutA.rotation):F2}°, C13 {(r[N + 1]).y * 1000:F1} mm tourne {Quaternion.Angle(rb, c.boutB.rotation):F2}°, vmax {c.VitesseMax * 1000:F1} mm/s"); ra = c.boutA.rotation; rb = c.boutB.rotation;
        }
        EditorApplication.Exit(0);
    }

    public static void Cordons()
    {
        const string S = "Assets/Equipements/14-Courant-et-cordons/"; string sor = "../Rendus/14-Courant-et-cordons/"; var cols = Decor(true); Object.DestroyImmediate(cols[1].gameObject); GameObject.Find("Soleil").transform.rotation = Quaternion.Euler(50, 25, 0);
        var so = new GameObject("Sonde essai"); so.transform.position = Vector3.down * 4000; var sonde = so.AddComponent<SphereCollider>(); sonde.isTrigger = true; var sol = new Collider[] { cols[0] }; float z = 0;
        foreach (string n in new[] { "Cordon_poste_C13", "Cordon_CAB-TA-EU", "Cordon_bandeau", "Cable_DisplayPort", "Cable_USB_1m8" })
        {
            var c = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(S + n + ".prefab"))).GetComponent<CableSouple>(); float w = c.longueur * .32f; c.Poser(Arc(new Vector3(-w, .16f, z), new Vector3(w, .16f, z), new Vector3(0, .12f, 1), c.longueur), Vector3.up, Vector3.up);
            var m = new Mes { rayon = 9 }; double som = 0, pire = 0; int i = 0; for (; i < 900 && !c.Fige; i++) { long q = Stopwatch.GetTimestamp(); c.Pas(dt); double ms = (Stopwatch.GetTimestamp() - q) * 1e3 / Stopwatch.Frequency; if (i > 20) { som += ms; pire = System.Math.Max(pire, ms); } Physics.SyncTransforms(); if (i % 5 == 0) Mesurer(c, ref m, sol, sonde); }
            Mesurer(c, ref m, sol, sonde); V(n, c.Fige && m.pen < .001f && m.rayon >= c.rayonMini && m.etir < .01f && som / (i - 21) < 3, $"figé à {i * dt:F1} s, enfoncement {m.pen * 1000:F2} mm, rayon mini {m.rayon * 1000:F1} pour {c.rayonMini * 1000:F0} mm, étirement {m.etir * 100:F2} %, {som / (i - 21):F2} ms par pas, pire {pire:F2}"); c.Habiller(true); c.Habiller(true); if (n != "Cordon_poste_C13") c.transform.position = Vector3.zero; foreach (var t in new[] { c.boutA, c.boutB }) foreach (var k in t.GetComponentsInChildren<Collider>()) k.enabled = false; z -= .4f;
        }
        foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) g.ForceLOD(0);
        Photo(sor + "unity-cordons.png", new Vector3(0, 2.3f, -3.6f), new Vector3(0, 0, -.75f), 38, 24, 1920, 1080); var b = GameObject.Find("Cordon_poste_C13").GetComponent<CableSouple>(); Photo(sor + "unity-fiche.png", b.boutA.position + new Vector3(.16f, .22f, -.34f), b.boutA.position, 34, 24, 1920, 1080); Photo(sor + "unity-c13.png", b.boutB.position + new Vector3(-.12f, .18f, -.28f), b.boutB.position, 34, 24, 1920, 1080);
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
