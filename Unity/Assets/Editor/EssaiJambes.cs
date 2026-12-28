using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// Tremblement des jambes à la marche : genou, cheville, cuisse et tibia relevés à chaque image, pour les cinq personnages. Tracé et chiffré par jambes.py.
public static partial class ImportCordon
{
    public static void Jambes()
    {
        F = new Fiche { dossier = "20-Personnages" }; const float dt = 1 / 60f; string d = Path.GetFullPath("../Rendus/20-Personnages/jambes/" + (System.Environment.GetEnvironmentVariable("CAS") ?? "avant")); Directory.CreateDirectory(d);
        var essais = System.Environment.GetEnvironmentVariable("ESSAIS"); foreach (var nn in essais?.Split(',') ?? new[] { "mentore", "presidente", "membre1", "membre2", "gardien" }) foreach (var brut in new[] { false, true })
        {
            var n = nn.Split(':')[0]; if (brut && essais != null) continue; var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{D}/{n}.prefab"); if (!pf) { Debug.Log("CORDON absent " + n); continue; }
            var o = (GameObject)PrefabUtility.InstantiatePrefab(pf); var p = o.GetComponent<Personnage>(); o.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate; p.brut = brut; if (nn.Contains(':')) { p.marche = Mouvement(nn.Split(':')[1], true); } Allure(p, n); p.Etalonner(); Debug.Log($"CORDON {nn} : {p.vitesseMarche:F2} m/s, cycle {p.marche.length:F2} s, hausse {p.hausse * 100:F1} cm, aplomb {p.aplomb[0]:F1}/{p.aplomb[1]:F1}°, bassin {(p.bassinH.Max() - p.bassinH.Min()) * 100:F1} cm de course, penchait {p.penche.x:F1}° x{p.penche.y:F2}"); p.Poser(Vector3.zero, Vector3.forward); p.Aller(new[] { new Vector3(0, 0, 60) }, Vector3.forward); for (float s = 0; s < 3; s += dt) p.Pas(dt);
            var l = new List<string> { "t,phase,k,genou,gx,gz,cx,cy,cz,hx,hy,hz,cuisse_torsion,tibia_torsion,pied_lacet,pied_tangage,l1,l2,bas,prevu,ph" }; Quaternion[] c0 = new Quaternion[4]; int N = Mathf.RoundToInt(p.marche.length * 4 / dt);
            for (int i = 0; i < N; i++)
            {
                p.Pas(dt); var T = p.transform; string ph = p.Etat.Split(' ')[1]; Vector3 L(Transform x) => T.InverseTransformPoint(x.position); static float Tors(Quaternion r, Quaternion r0, Vector3 axe) { var q = r * Quaternion.Inverse(r0); var v = Vector3.Project(new Vector3(q.x, q.y, q.z), axe); return Mathf.DeltaAngle(0, 2 * Mathf.Atan2(Vector3.Dot(v, axe), q.w) * Mathf.Rad2Deg); }
                for (int k = 0; k < 2; k++)
                {
                    Transform h = p.jambes[k * 4], g = p.jambes[k * 4 + 1], c = p.jambes[k * 4 + 2]; Vector3 a = L(h), b = L(g), e = L(c); var ax = (e - a).normalized; var ec = b - a - ax * Vector3.Dot(b - a, ax); float fl = 180 - Vector3.Angle(a - b, e - b); var rh = Quaternion.Inverse(T.rotation) * h.rotation; var rg = Quaternion.Inverse(T.rotation) * g.rotation; if (i == 0) { c0[k * 2] = rh; c0[k * 2 + 1] = rg; }
                    var pi = T.InverseTransformDirection(c.TransformPoint(p.semelle[k * 3 + 1]) - c.TransformPoint(p.semelle[k * 3])); var ic = CultureInfo.InvariantCulture; string F(float x) => x.ToString("F5", ic);
                    l.Add(string.Join(",", F(i * dt), ph.Replace(',', '.'), k.ToString(), F(fl), F(ec.x), F(ec.z), F(e.x), F(e.y), F(e.z), F(a.x), F(a.y), F(a.z), F(Tors(rh, c0[k * 2], (b - a).normalized)), F(Tors(rg, c0[k * 2 + 1], (e - b).normalized)), F(Mathf.Atan2(pi.x, pi.z) * Mathf.Rad2Deg), F(Mathf.Asin(pi.normalized.y) * Mathf.Rad2Deg), F((h.position - g.position).magnitude), F((g.position - c.position).magnitude), F(L(p.bassin).y), F(p.bassinH is { Length: > 1 } ? p.bassinH[(int)(p.Phase * 120) % 120] : 0), F(p.Phase)));
                }
            }
            File.WriteAllLines($"{d}/{nn.Replace(':', '_')}{(brut ? "_brut" : "")}.csv", l); Object.DestroyImmediate(o);
        }
        Debug.Log("CORDON CONTROLE OK"); EditorApplication.Exit(0);
    }
}
