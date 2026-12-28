using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Deux contrôles chiffrés sur chaque personnage, dans chaque attitude : tremblement à l'arrêt, main ou avant-bras dans le corps.
public static partial class ImportCordon
{
    static AnimationClip Clip(string n) => AssetDatabase.LoadAllAssetsAtPath($"{D}/Mouvements/mvt_{n}.fbx").OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__"));
    public static void Corps()
    {
        F = new Fiche { dossier = "20-Personnages" }; var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); int mauvais = 0, vus = 0; var pires = new List<string>();
        foreach (var g in Gens)
        {
            var cas = new List<(string q, string clip, int genre)>(); foreach (var r in Plus[g.n].repos.Prepend(g.repos)) cas.Add(("attente " + r, r, 0)); foreach (var r in Plus[g.n].parole.Prepend(g.parole)) cas.Add(("parole " + r, r, 1)); cas.Add(("téléphone", g.repos, 2)); cas.Add(("assis", g.repos, 3)); cas.Add(("clavier", g.repos, 4)); cas.Add(("mélange", null, 5));
            var seul = System.Environment.GetEnvironmentVariable("CAS"); foreach (var (q, clip, genre) in cas)
            {
                if (!string.IsNullOrEmpty(seul) && !seul.Split(',').Contains(genre.ToString())) continue;
                var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{D}/{g.n}.prefab")); var p = o.GetComponent<Personnage>(); var cl = clip == null ? null : Clip(clip); if (clip != null && !cl) { Object.DestroyImmediate(o); continue; }
                if (genre == 1) { p.parole = cl; p.parolePlus = new AnimationClip[0]; } else if (cl) { p.repos = cl; p.reposPlus = new AnimationClip[0]; }
                p.Poser(Vector3.zero, Vector3.forward); if (genre == 1) p.Dire(99); if (genre == 2) { p.Tenir(Posture.Telephone); p.Dire(99); } if (genre == 3) p.Tenir(Posture.Assis); if (genre == 4) { var k = new GameObject("clavier").transform; k.position = new Vector3(0, .77f, .42f); k.SetParent(o.transform); p.clavier = k; p.Tenir(Posture.Clavier); }
                var os = new[] { p.bassin, p.tete, p.bras[2], p.bras[5], p.jambes[1], p.jambes[5] }; var nomOs = new[] { "bassin", "tête", "main g", "main d", "genou g", "genou d" }; int n = genre == 5 ? 2400 : 900; var pos = new Vector3[os.Length, n]; const float dt = 1 / 60f;
                for (int i = 0; i < 110; i++) p.Pas(dt); var chair = new Chair(p); Vector3 plus = default; float pire = 0, pireT = 0; string ici = ""; int dedans = 0, nb = 0;
                for (int i = 0; i < n; i++) { p.Pas(dt); foreach (var a in p.angles) plus = Vector3.Max(plus, new Vector3(Mathf.Abs(a.x), Mathf.Abs(a.y), Mathf.Abs(a.z))); for (int k = 0; k < os.Length; k++) pos[k, i] = os[k].position; if (i % 45 == 0) { float e = chair.Profondeur(out var ou); nb++; if (e > .006f) dedans++; if (e > pire) { pire = e; pireT = i * dt; var x = o.transform.InverseTransformPoint(ou); ici = $"{(Vector3.Distance(ou, p.bras[2].position) < Vector3.Distance(ou, p.bras[5].position) ? "g" : "d")} x {x.x * 100:F0} haut {x.y * 100:F0} avant {x.z * 100:F0}, à {Mathf.Min(Vector3.Distance(ou, p.bras[2].position), Vector3.Distance(ou, p.bras[5].position)) * 100:F0} cm du poignet"; } } }
                var res = new string[os.Length]; float maxi = 0; for (int k = 0; k < os.Length; k++) { double s = 0; int c = 0; for (int i = 18; i < n - 18; i++) { Vector3 m = Vector3.zero; float w = 0; for (int j = -18; j <= 18; j++) { float x = Mathf.Exp(-j * j / 72f); m += pos[k, i + j] * x; w += x; } s += (pos[k, i] - m / w).sqrMagnitude; c++; } float r = Mathf.Sqrt((float)(s / c)) * 1000; res[k] = $"{nomOs[k]} {r:F2}"; if (k is 2 or 3) { if (genre is not (1 or 5)) maxi = Mathf.Max(maxi, r * .4f); } else maxi = Mathf.Max(maxi, k == 1 ? r * .5f : genre is 1 or 5 && k > 3 ? r * .25f : r); }
                vus++; bool bon = pire < .012f && maxi < (genre is 1 or 2 or 5 ? 1.2f : .5f); if (!bon) mauvais++; Debug.Log($"CORDON CORPS {(bon ? "OK" : "NON")} {g.n}, {q} : tremblement {string.Join(", ", res)} mm ; enfoncé {pire * 1000:F0} mm à {pireT:F1} s ({ici}), {dedans} poses sur {nb} ; poignet plié {plus.x:F0}, incliné {plus.y:F0}, tordu {plus.z:F0}°"); chair.Fin(); Object.DestroyImmediate(o);
            }
        }
        {
            var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{D}/{Gens[0].n}.prefab")); var p = o.GetComponent<Personnage>(); p.Poser(Vector3.zero, Vector3.forward); for (int i = 0; i < 60; i++) p.Pas(1 / 60f); var ch = new Chair(p); float av = ch.Profondeur(out _); var t = p.bras[5]; t.position = p.bassin.position + Vector3.up * .16f + Vector3.forward * .05f; float ap = ch.Profondeur(out _); V("témoin : main poussée dans le ventre", av < .012f && ap > .03f, $"{av * 1000:F0} mm avant, {ap * 1000:F0} mm après"); ch.Fin(); Object.DestroyImmediate(o);
        }
        V("corps", mauvais == 0, $"{vus - mauvais} attitudes bonnes sur {vus}"); Finir(scene);
    }
    /// Planche de près : bras et mains de chacun dans ses attitudes, dont trois instants de chaque gestuelle.
    public static void PlancheGestes()
    {
        F = new Fiche { dossier = "20-Personnages" }; var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var (cam, sl, vs) = Decor(); cam.farClipPlane = 30; sl.transform.rotation = Quaternion.Euler(38, 150, 0); GameObject.Find("Sol neutre").transform.localScale = Vector3.one * 2;
        foreach (var g in Gens)
        {
            var l = new List<Personnage>(); for (int k = 0; k < 10; k++)
            {
                var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{D}/{g.n}.prefab")); var p = o.GetComponent<Personnage>(); l.Add(p); var pos = new Vector3(-4.05f + .9f * k, 0, 0); o.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate; var plus = p.reposPlus; if (k < 9) p.reposPlus = new AnimationClip[0]; if (k is 1 or 2 && plus.Length >= k) p.repos = plus[k - 1]; if (k is >= 3 and <= 5) { p.parolePlus = new AnimationClip[0]; if (k == 5) p.parole = Clip("19_08"); } p.Poser(pos, Vector3.forward);
                if (k is >= 3 and <= 5) p.Dire(99); if (k == 6) { p.Tenir(Posture.Telephone); p.Dire(99); } if (k == 7) p.Tenir(Posture.Assis); if (k == 8) { var c = new GameObject("clavier").transform; c.position = pos + new Vector3(0, .77f, .42f); c.SetParent(o.transform); p.clavier = c; p.Tenir(Posture.Clavier); } if (k == 9) p.Faire(Signe.Montrer, 99, pos + new Vector3(1.2f, 1.5f, 2.5f));
                for (float t = 0; t < 3 + k * .37f; t += .02f) p.Pas(.02f);
            }
            Forcer(0); Figer(l, 0, true); for (int d = 0; d < 2; d++) for (int c = 0; c < 2; c++) { var v = new Vector3(-2.25f + 4.5f * d, 1.05f, 0); var pos = v + Quaternion.Euler(0, c == 0 ? 0 : 42, 0) * new Vector3(0, .15f, 9); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(v - pos)); cam.fieldOfView = 15; Image(cam, Path.GetFullPath($"../Rendus/20-Personnages/gestes_{g.n}_{(d == 0 ? "a" : "b")}{c}.png")); } Figer(l, 0, false); foreach (var p in l) Object.DestroyImmediate(p.gameObject);
        }
        V("planches des gestes", true, "20"); Finir(scene);
    }
    /// Le téléphone vu de tout près, sous quatre angles, à l'instant où la mesure trouvait le plus d'enfoncement.
    public static void PlancheTelephone()
    {
        F = new Fiche { dossier = "20-Personnages" }; var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var (cam, sl, vs) = Decor(); sl.transform.rotation = Quaternion.Euler(38, 150, 0);
        foreach (var (g, s) in Gens.Zip(new[] { 13.5f, 2.3f, 10.5f, 3.8f, 3.8f }, (a, b) => (a, b)))
        {
            var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{D}/{g.n}.prefab")); var p = o.GetComponent<Personnage>(); p.reposPlus = new AnimationClip[0]; o.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate; p.Poser(Vector3.zero, Vector3.forward); p.Tenir(Posture.Telephone); p.Dire(99); for (int i = 0; i < 110 + s * 60; i++) p.Pas(1 / 60f);
            var l = new List<Personnage> { p }; Forcer(0); Figer(l, 0, true); int c = 0; foreach (float an in new[] { 20f, 75f, 130f, 175f }) { var v = p.tete.position + new Vector3(.05f, -.04f, 0); var pos = v + Quaternion.Euler(-8, an, 0) * new Vector3(0, 0, 1.6f); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(v - pos)); cam.fieldOfView = 20; Image(cam, Path.GetFullPath($"../Rendus/20-Personnages/tel_{g.n}_{c++}.png")); } Figer(l, 0, false); Object.DestroyImmediate(o);
        }
        V("planche du téléphone", true, "20"); Finir(scene);
    }
    /// Peau des mains et des avant-bras contre celle du tronc et des jambes, relevées sur le maillage réel.
    class Chair
    {
        readonly SkinnedMeshRenderer peau; readonly (SkinnedMeshRenderer r, int[] i)[] corps; readonly int[] main; readonly Mesh m = new();
        static bool Bras(string n) => n.Contains("Arm") || n.Contains("Hand") || n.Contains("Shoulder");
        static int[] Choix(SkinnedMeshRenderer r, System.Func<float, bool> ok, System.Func<string, bool> quoi) { var bw = r.sharedMesh.boneWeights; var os = r.bones.Select(b => quoi(b.name) ? 1f : 0).ToArray(); return Enumerable.Range(0, bw.Length).Where(i => ok(bw[i].weight0 * os[bw[i].boneIndex0] + bw[i].weight1 * os[bw[i].boneIndex1] + bw[i].weight2 * os[bw[i].boneIndex2] + bw[i].weight3 * os[bw[i].boneIndex3])).ToArray(); }
        public Chair(Personnage p)
        {
            var rs = p.GetComponentsInChildren<SkinnedMeshRenderer>(true); peau = rs.First(r => r.name == "Peau_LOD0"); var l = Choix(peau, w => w > .95f, n => n.Contains("Hand") || n.Contains("ForeArm")); main = l.Where((_, i) => i % Mathf.Max(1, l.Length / 260) == 0).ToArray();
            corps = rs.Where(r => r.name is "Haut_LOD1" or "Bas_LOD1").Select(r => (r, Choix(r, w => w < .08f, Bras))).ToArray();
        }
        public float Profondeur(out Vector3 ou)
        {
            ou = default; var cp = new List<Vector3>(); var cn = new List<Vector3>(); foreach (var (r, ix) in corps) { r.BakeMesh(m, true); var v = m.vertices; var n = m.normals; foreach (int i in ix) { cp.Add(r.transform.TransformPoint(v[i])); cn.Add(r.transform.TransformDirection(n[i])); } }
            peau.BakeMesh(m, true); var h = m.vertices; float pire = 0; var a = cp.ToArray(); foreach (int i in main) { var x = peau.transform.TransformPoint(h[i]); float d = .0225f; int q = -1; for (int j = 0; j < a.Length; j++) { float e = (a[j] - x).sqrMagnitude; if (e < d) { d = e; q = j; } } if (q < 0) continue; float f = -Vector3.Dot(x - a[q], cn[q]); if (d - f * f > .000225f + .25f * f * f) continue; /* à côté du bord d'un col ou d'une manche, pas dedans */ if (f > pire) { pire = f; ou = x; } } return pire;
        }
        public void Fin() => Object.DestroyImmediate(m);
    }
}
