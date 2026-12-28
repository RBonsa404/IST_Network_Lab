using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// Plusieurs cordons calculés ensemble doivent bouger exactement comme l'un après l'autre.
public static partial class EssaiCable
{
    public static void Groupe()
    {
        Decor(true); CableSouple.IgnorerAutres = true; const int N = 6, P = 420; double[] ms = new double[3];
        List<float3[]> Jouer(int mode)
        {
            var l = Enumerable.Range(0, N).Select(_ => Vif()).ToList(); var s = new List<float3[]>(); var ch = new Stopwatch();
            for (int n = 0; n < P; n++) { for (int k = 0; k < N; k++) if (n * dt + k * .17f < 4 + dt) Bouger(l[k], n * dt + k * .17f); ch.Start(); if (mode == 0) foreach (var c in l) c.Pas(dt); else CableSouple.PasGroupe(mode == 2 && n < 3 ? l.Concat(l).ToList() : l, dt); ch.Stop(); foreach (var c in l) s.Add(c.Points.ToArray()); }
            ms[mode] = ch.Elapsed.TotalMilliseconds / P; V("cordons posés " + mode, l.All(c => c.Points.ToArray().All(x => math.all(math.isfinite(x)))), $"{l.Count(c => c.Fige)} sur {N} figés, reprises {CableSouple.Reprises}, pas refaits {CableSouple.Traversees}"); foreach (var c in l) UnityEngine.Object.DestroyImmediate(c.gameObject); return s;
        }
        Jouer(0); var a = Jouer(0); var a2 = Jouer(0); var b = Jouer(1);
        float Ecart(List<float3[]> x, List<float3[]> y) => x.Zip(y, (u, v) => u.Zip(v, (p, q) => math.distance(p, q)).Max()).Max();
        var d = Jouer(2); Debug.Log($"CORDON contre-essai, cordons inscrits deux fois pendant trois pas : écart {Ecart(a, d) * 1000:F3} mm");
        V("témoin", Ecart(a, a2) == 0, $"deux passages identiques, écart {Ecart(a, a2) * 1000:F6} mm"); V("groupe", Ecart(a, b) == 0, $"écart maximal {Ecart(a, b) * 1000:F6} mm sur {a.Count} relevés"); V("gain", ms[1] < ms[0], $"{N} cordons : {ms[0]:F2} ms par pas l'un après l'autre, {ms[1]:F2} ms ensemble");
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
