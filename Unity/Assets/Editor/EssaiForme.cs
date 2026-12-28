#if !CLUB_LEGER
using System.Linq;
using UnityEditor;
using UnityEngine;

/// La forme cousue doit tenir hors du corps : si l'enveloppe d'un os dépasse l'habit au repos, le tissu se bosse sans raison.
public static partial class ImportCordon
{
    static float Fond(Personnage.Enveloppe e, Vector3 p)
    {
        const int H = Personnage.Enveloppe.H, A = Personnage.Enveloppe.A; var o = e.os.TransformPoint(e.c); var q = e.os.rotation * e.q; var d = Quaternion.Inverse(q) * (p - o); float L = e.haut - e.bas, y = (d.y - e.bas) / L, f = .035f / L; if (y <= -f || y >= 1 + f) return 0; float l = new Vector2(d.x, d.z).magnitude; if (l > .4f) return 0;
        float h = Mathf.Clamp01(y) * (H - 1), a = Mathf.Repeat(Mathf.Atan2(d.x, d.z) / (2 * Mathf.PI), 1) * A; int h0 = Mathf.Min((int)h, H - 2), a0 = (int)a % A, a1 = (a0 + 1) % A; h -= h0; a -= Mathf.Floor(a); float R = Mathf.Lerp(Mathf.Lerp(e.r[h0 * A + a0], e.r[h0 * A + a1], a), Mathf.Lerp(e.r[(h0 + 1) * A + a0], e.r[(h0 + 1) * A + a1], a), h); return (R + .004f) * Mathf.Clamp01(Mathf.Min(y + f, 1 + f - y) / f) - l;
    }
    public static void EssaiForme()
    {
        F = new Fiche { dossier = "20-Personnages" };
        foreach (var g in Gens)
        {
            var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{D}/{g.n}.prefab")); var t = o.GetComponentInChildren<Tissu>(); if (!t) { Debug.Log("CORDON sans tissu " + g.n); continue; }
            for (int gi = 0; gi < t.grilles.Length; gi++)
            {
                var gr = t.grilles[gi]; var l = Enumerable.Range(0, gr.noeuds.Length).SelectMany(i => gr.contacts.Select(c => (i, c, f: Fond(t.corps[c], gr.noeuds[i].position)))).Where(x => x.i / gr.cols > 1 && x.f > .004f).OrderByDescending(x => x.f).ToArray();
                Debug.Log($"CORDON {g.n} {gr.nom} {gr.rangs}x{gr.cols} : {l.Length} points poussés au repos" + (l.Length > 0 ? " ; " + string.Join(", ", l.GroupBy(x => x.c).Select(q => $"{t.corps[q.Key].os.name} {q.Count()} max {q.Max(x => x.f) * 1000:F0} mm rang {q.First().i / gr.cols} colonne {q.First().i % gr.cols}")) : ""));
            }
            Object.DestroyImmediate(o);
        }
        foreach (var n in Gens.Select(x => x.n))
        {
            var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{D}/{n}.prefab")); var p = o.GetComponent<Personnage>(); var jb = new[] { "Hips", "LeftUpLeg", "LeftLeg", "LeftFoot", "RightUpLeg", "RightLeg", "RightFoot" }.Select(x => o.GetComponentsInChildren<Transform>().First(y => y.name.EndsWith(x))).ToArray(); var q0 = jb.Select(x => x.rotation).ToArray(); o.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate; p.Poser(Vector3.zero, Vector3.forward); p.Tenir(Posture.Debout); var t = o.GetComponent<Tissu>(); t.toujours = true; t.Preparer();
            for (int k = 0; k < 240; k++) { p.Pas(1 / 60f); t.Avancer(1 / 60f); } t.Ecart(0);
            var g = t.grilles[0]; int devant = Enumerable.Range(0, g.cols).OrderByDescending(c => t.rot0[0].p[g.cols * 3 + c].z).First(); Quaternion R(string s) => o.GetComponentsInChildren<Transform>().First(x => x.name.EndsWith(s)).rotation;
            Debug.Log($"CORDON {n} bassin {R("Hips").eulerAngles:F0} dos {R("Spine").eulerAngles:F0} {R("Spine1").eulerAngles:F0} {R("Spine2").eulerAngles:F0} cuisse {R("LeftUpLeg").eulerAngles:F0}");
            Debug.Log($"CORDON   tours depuis la pose cousue : " + string.Join(", ", jb.Select((x, i) => { var d = x.rotation * Quaternion.Inverse(q0[i]); d.ToAngleAxis(out float a, out var ax); return $"{x.name.Split(':').Last()} {a:F0}° autour de {ax:F1}"; })));
            foreach (int k in new[] { 1, 2, 4, 5 }) { var d = jb[k].rotation * Quaternion.Inverse(q0[k]); var ax = (jb[k + 1].position - jb[k].position).normalized; float vr = 2 * Mathf.Atan2(Vector3.Dot(new Vector3(d.x, d.y, d.z), ax), d.w) * Mathf.Rad2Deg; vr = Mathf.DeltaAngle(0, vr); V($"{n}, {jb[k].name} droit", Mathf.Abs(vr) < 25, $"vrillé de {vr:F0}°"); }
            for (int r = 0; r < g.rangs; r++) { int i = r * g.cols + devant; var c = t.rot0[0].p[i]; var b = o.transform.InverseTransformPoint(t.But(i)); var x = o.transform.InverseTransformPoint(t.Lieu(i)); Debug.Log($"CORDON   rang {r} cousu y {c.y:F3} z {c.z:F3}, visé y {b.y:F3} z {b.z:F3}, posé y {x.y:F3} z {x.z:F3} ; os " + string.Join(" ", Enumerable.Range(0, 4).Where(k => g.poids[i * 4 + k] > .01f).Select(k => g.os[i * 4 + k].name.Split(':').Last() + " " + g.poids[i * 4 + k].ToString("F2"))) + " ; pousse " + string.Join(" ", g.contacts.Select(k => (Fond(t.corps[k], t.But(i)) * 1000).ToString("F0")))); }
            Object.DestroyImmediate(o);
        }
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
#endif
