using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Démarches comparées sur un même personnage : planches de face et de côté, et mesures (balancement du bassin, du buste, ouverture des pieds, genoux).
public static partial class ImportCordon
{
    /// Fait marcher le personnage et règle la hauteur de son bassin : la jambe d'appui se tend juste, sans que le pied décroche.
    static float ReglerMarche(Personnage p)
    {
return p.hausse; // depuis le 26/12/2026, Etalonner calcule lui-même la hauteur du bassin
    }
    public static void Marches()
    {
        F = new Fiche { dossier = "20-Personnages" }; var qui = System.Environment.GetEnvironmentVariable("QUI") ?? "mentore"; var noms = (System.Environment.GetEnvironmentVariable("CLIPS") ?? "08_04").Split(',').Select(x => x.Contains(':') ? x : qui + ":" + x).ToArray(); static string Clp(string x) => x.Split(':')[1].TrimEnd('*');
        foreach (var n in noms.Select(Clp).Distinct()) { string de = $"../../Blender/20-Personnages/fbx/mvt_{n}.fbx", a = $"{D}/Mouvements/mvt_{n}.fbx"; de = Path.GetFullPath(de.Replace("../../", "../")); if (!File.Exists(a)) { File.Copy(de, a); AssetDatabase.ImportAsset(a); } }
        var mv = noms.ToDictionary(n => n, n => Mouvement(Clp(n), true)); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var (cam, sl, vs) = Decor(); cam.farClipPlane = 30; sl.transform.rotation = Quaternion.Euler(38, 150, 0); GameObject.Find("Sol neutre").transform.localScale = Vector3.one * 2; const float dt = 1 / 60f; bool rapide = System.Environment.GetEnvironmentVariable("RAPIDE") == "1"; int NP = rapide ? 1 : 10; var trace = new List<string>();
        foreach (var n in noms)
        {
            qui = n.Split(':')[0];
            var l = new List<Personnage>(); float duree = mv[n].length; float vit = 0, haus = 0;
            for (int k = 0; k < NP; k++)
            {
                var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{D}/{qui}.prefab")); var p = o.GetComponent<Personnage>(); o.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate; p.marche = mv[n]; p.Etalonner(); if (k == 0) haus = ReglerMarche(p); p.hausse = haus; p.brut = n.EndsWith("*"); vit = p.vitesseMarche; l.Add(p); p.Poser(Vector3.zero, Vector3.forward); p.Aller(new[] { new Vector3(0, 0, 60) }, Vector3.forward);
                float t = 3; for (float s = 0; s < t + duree * k / NP; s += dt) p.Pas(dt);
                if (k == 0)
                {
                    var bx = new List<float>(); var by = new List<float>(); var roul = new List<float>(); var lac = new List<float>(); var tx = new List<float>(); var ouv = new[] { new List<float>(), new List<float>() }; var gen = new[] { new List<float>(), new List<float>() }; var larg = new List<float>(); var lev = new List<float>(); var mz = new List<float>(); var gl = new List<float>(); var sol = new List<float>(); var avant = new Vector3?[2]; var avT = new Vector3[2]; var pts = new[] { new List<Vector3>(), new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
                    for (int i = 0; i < Mathf.RoundToInt(duree * 4 / dt); i++)
                    {
                        p.Pas(dt); var T = p.transform; Vector3 L(Vector3 v) => T.InverseTransformPoint(v); var b = L(p.bassin.position); bx.Add(b.x); by.Add(b.y); var ep = L(p.bras[0].position) - L(p.bras[3].position); roul.Add(Mathf.Atan2(ep.y, Mathf.Abs(ep.x)) * Mathf.Rad2Deg); lac.Add(Mathf.Atan2(ep.z, Mathf.Abs(ep.x)) * Mathf.Rad2Deg); tx.Add(L(p.tete.position).x); var pg = L(p.jambes[2].position); var pd = L(p.jambes[6].position); larg.Add(Mathf.Abs(pg.x - pd.x)); mz.Add(L(p.bras[2].position).z);
                        for (int j = 0; j < 2; j++) { var c = p.jambes[j * 4 + 2]; var v = T.InverseTransformDirection(c.TransformPoint(p.semelle[j * 3 + 1]) - c.TransformPoint(p.semelle[j * 3])); ouv[j].Add(Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg * (j == 0 ? -1 : 1)); gen[j].Add(180 - Vector3.Angle(p.jambes[j * 4].position - p.jambes[j * 4 + 1].position, c.position - p.jambes[j * 4 + 1].position)); lev.Add(L(c.TransformPoint(p.semelle[j * 3])).y); var pl = c.TransformPoint(p.semelle[j * 3 + 1]); pts[j * 2].Add(pl); pts[j * 2 + 1].Add(c.TransformPoint(p.semelle[j * 3])); bool tenu = p.Etat.Split("appui ")[1][j] == '1'; if (tenu && avant[j] is { } q0) { var th = c.TransformPoint(p.semelle[j * 3]); gl.Add(Mathf.Min(Vector3.ProjectOnPlane(pl - q0, Vector3.up).magnitude, Vector3.ProjectOnPlane(th - avT[j], Vector3.up).magnitude) / dt); }; if (tenu) sol.Add(pl.y); avant[j] = tenu ? pl : null; avT[j] = c.TransformPoint(p.semelle[j * 3]); if (rapide && i < duree / dt) { var ta = c.TransformPoint(p.semelle[j * 3]); trace.Add($"TRACE {j} {i} {(tenu ? 1 : 0)} plante {pl.z * 100:F1} {pl.y * 1000:F0} talon {ta.z * 100:F1} {ta.y * 1000:F0} corps {T.position.z * 100:F1} | {p.Etat}"); } }
                    }
                    string Acc(int q) { var l2 = pts[q]; var x = Enumerable.Range(1, l2.Count - 2).Select(i => (i, a: (l2[i + 1] - 2 * l2[i] + l2[i - 1]).magnitude / dt / dt)).OrderByDescending(v => v.a).ToArray(); return $"{x[x.Length / 20].a:F0}/{x[0].a:F0}"; }
                    float E(List<float> x) => x.Max() - x.Min(); string Q(List<float> x) { var y = x.OrderBy(v => v).ToArray(); return $"{y[0]:F0}/{y[y.Length / 2]:F0}/{y[^1]:F0}"; }
                    Debug.Log($"CORDON MARCHE {n} : hausse {p.hausse * 100:F1} cm, appuis {p.appui[0]:F2}/{p.appui[2]:F2}, centre {p.centre[0] * 100:F0} cm ; cycle {duree:F2} s, {vit:F2} m/s ; bassin côté {E(bx) * 100:F1} cm, haut {E(by) * 100:F1} cm ; tête côté {E(tx) * 100:F1} cm ; épaules penchées {Q(roul)}°, tournées {Q(lac)}° ; pied ouvert g {Q(ouv[0])}° d {Q(ouv[1])}° ; genou g {Q(gen[0])}° d {Q(gen[1])}° ; écart des pieds {larg.Average() * 100:F1} cm ; talon levé {lev.Max() * 100:F1} cm ; main {E(mz) * 100:F0} cm ; pied posé glisse de {(gl.Count > 0 ? gl.Average() * 100 : 0):F1} cm/s, au pire {(gl.Count > 0 ? gl.Max() * 100 : 0):F0} ; plante à {(sol.Count > 0 ? sol.Min() * 1000 : 0):F0} à {(sol.Count > 0 ? sol.Max() * 1000 : 0):F0} mm ; accélération (95 %/pire, m/s²) plante g {Acc(0)} talon g {Acc(1)} plante d {Acc(2)} talon d {Acc(3)}");
                }
            }
            if (rapide) { foreach (var x in trace) Debug.Log(x); trace.Clear(); foreach (var p in l) Object.DestroyImmediate(p.gameObject); continue; }
            for (int k = 0; k < NP; k++) { l[k].transform.position = new Vector3(-3.6f + .8f * k, 0, 0); }; Forcer(0); Figer(l, 0, true); string f = Path.GetFullPath($"../Rendus/20-Personnages/marche_{n.Replace(":", "_").Replace("*", "_brut")}_"); void Vue(string s) { cam.transform.SetPositionAndRotation(new Vector3(0, 1.0f, 12), Quaternion.LookRotation(new Vector3(0, -.012f, -1))); cam.fieldOfView = 19; Image(cam, f + s + ".png"); }
            void Pres(string s) { cam.transform.SetPositionAndRotation(new Vector3(0, .55f, 9), Quaternion.LookRotation(new Vector3(0, -.035f, -1))); cam.fieldOfView = 6.5f; cam.aspect = 16f / 9; for (int m = 0; m < 2; m++) { cam.transform.position = new Vector3(-1.95f + 3.9f * m, .55f, 9); cam.fieldOfView = 14; Image(cam, f + s + m + ".png"); } }
            Pres("piedsface"); Vue("face"); Figer(l, 0, false); foreach (var p in l) p.transform.rotation = Quaternion.Euler(0, 90, 0); Figer(l, 0, true); Pres("piedscote"); Vue("cote"); Figer(l, 0, false); foreach (var p in l) Object.DestroyImmediate(p.gameObject);
        }
        V("planches des marches", true, noms.Length.ToString()); Finir(scene);
    }
}
