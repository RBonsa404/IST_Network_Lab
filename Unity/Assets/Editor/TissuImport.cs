using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Monte la simulation du tissu sur un personnage, puis la met à l'épreuve : contacts, étirement, repos.
public static partial class ImportCordon
{
    [System.Serializable] class LuGrille { public string nom; public int rangs, cols; public float[] lieu; public string[] os; public float[] poids; }
    [System.Serializable] class LuTissu { public float[] corps, appui; public LuGrille[] grilles; }
    static Vector3[] Trois(float[] f) { var r = new Vector3[f.Length / 3]; for (int i = 0; i < r.Length; i++) r[i] = new(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]); return r; }
    static Personnage.Enveloppe Rayons(Transform os, Vector3 a, Vector3 b, IEnumerable<Vector3> v, float plus)
    {
        const int H = Personnage.Enveloppe.H, A = Personnage.Enveloppe.A; var e = new Personnage.Enveloppe { os = os }; var q = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, b - a), b - a); float L = (b - a).magnitude, pas = L / (H - 1); var d = v.Select(p => Quaternion.Inverse(q) * (p - a)).Where(p => p.y > -.03f && p.y < L + .03f).ToArray(); if (d.Length < 40) return null;
        float mx = (d.Min(p => p.x) + d.Max(p => p.x)) / 2, mz = (d.Min(p => p.z) + d.Max(p => p.z)) / 2; e.c = os.InverseTransformPoint(a + q * new Vector3(mx, 0, mz)); e.q = Quaternion.Inverse(os.rotation) * q; e.haut = L;
        for (int h = 0; h < H; h++) for (int k = 0; k < A; k++) { float an = k * 2 * Mathf.PI / A, m = 0; var u = new Vector2(Mathf.Sin(an), Mathf.Cos(an)); for (float la = 1; m == 0 && la < 8; la++) foreach (var p in d) { if (Mathf.Abs(p.y - h * pas) > Mathf.Max(pas * .6f, .012f) * la) continue; var w = new Vector2(p.x - mx, p.z - mz); float r = w.magnitude; if (r > 1e-4f && Vector2.Dot(w, u) / r > Mathf.Cos(Mathf.PI / A * 1.1f * la)) m = Mathf.Max(m, r); } e.r[h * A + k] = m + plus; }
        return e;
    }
    static void Etoffer(Personnage c, SkinnedMeshRenderer[] rs, string n)
    {
        string f = $"{D}/Modeles/{n}_tissu.json"; if (!File.Exists(f)) return; var lu = JsonUtility.FromJson<LuTissu>(File.ReadAllText(f)); var tous = c.GetComponentsInChildren<Transform>(); static string Nu(string s) => s[(s.LastIndexOf(':') + 1)..]; Transform Os(string s) => tous.First(t => Nu(t.name) == s); Vector3 P(string s) => Os(s).position;
        var t = c.gameObject.AddComponent<Tissu>(); var corps = Trois(lu.corps); var appui = Trois(lu.appui); var env = new List<Personnage.Enveloppe>(); var nom = new List<string>(); void Plus(string s, Personnage.Enveloppe e) { V($"{n}, contact {s}", e != null, e == null ? "trop peu de points" : $"{e.r.Min() * 100:F1} à {e.r.Max() * 100:F1} cm sur {e.haut * 100:F0}"); if (e != null) { env.Add(e); nom.Add(s); } }
        float cu = P("LeftUpLeg").y; Plus("Bassin", Rayons(Os("Hips"), new(0, cu - .05f, 0), new(0, P("Spine").y + .02f, 0), appui.Where(p => Mathf.Abs(p.x) < .26f), 0)); Plus("Taille", Rayons(Os("Spine"), new(0, P("Spine").y, 0), new(0, P("Spine1").y, 0), appui.Where(p => Mathf.Abs(p.x) < .22f), 0));
        foreach (var (s, g) in new[] { ("Left", -1), ("Right", 1) })
        {
            IEnumerable<Vector3> Pres(string a, string b, float r) { Vector3 o = P(a), u = (P(b) - o).normalized; return corps.Where(p => Vector3.Cross(p - o, u).magnitude < r); } float sg = Mathf.Sign(P(s + "UpLeg").x);
            Plus(s + "Cuisse", Rayons(Os(s + "UpLeg"), P(s + "Leg"), P(s + "UpLeg") + Vector3.down * .06f, Pres(s + "UpLeg", s + "Leg", .13f).Where(p => p.x * sg > .002f), 0)); Plus(s + "Mollet", Rayons(Os(s + "Leg"), P(s + "Foot") + Vector3.up * .04f, P(s + "Leg"), Pres(s + "Leg", s + "Foot", .10f).Where(p => p.x * sg > .002f), 0));
            Plus(s + "Haut", Rayons(Os(s + "Arm"), P(s + "ForeArm"), Vector3.Lerp(P(s + "ForeArm"), P(s + "Arm"), .75f), Pres(s + "Arm", s + "ForeArm", .085f), 0)); Plus(s + "Avant", Rayons(Os(s + "ForeArm"), P(s + "Hand") + (P(s + "Hand") - P(s + "ForeArm")).normalized * .045f /* le poignet de la chemise couvre le haut de la main */, P(s + "ForeArm"), Pres(s + "ForeArm", s + "Hand", .07f), .002f));
        }
        var l = new List<Tissu.Grille>(); var poses = new List<Tissu.Pose>(); float decale = 0;
        foreach (var g in lu.grilles)
        {
            int k = g.rangs * g.cols; var x = Trois(g.lieu); var r = new Tissu.Grille { nom = g.nom, rangs = g.rangs, cols = g.cols, noeuds = new Transform[k], os = new Transform[k * 4], poids = g.poids, attache = new Vector3[k * 4] }; for (int i = 0; i < k; i++) { r.noeuds[i] = Os($"Tissu_{g.nom}_{i / g.cols}_{i % g.cols}"); decale = Mathf.Max(decale, Vector3.Distance(r.noeuds[i].position, x[i])); x[i] = r.noeuds[i].position; for (int j = 0; j < 4; j++) { var o = Os(g.os[i * 4 + j]); r.os[i * 4 + j] = o; r.attache[i * 4 + j] = o.InverseTransformPoint(x[i]); } }
            string cote = g.nom.EndsWith("Left") ? "Left" : "Right"; var voulu = g.nom == "Pan" ? new[] { "Bassin", "Taille", "LeftCuisse", "RightCuisse" } : g.nom.StartsWith("Jambe") ? new[] { cote + "Cuisse", cote + "Mollet" } : new[] { cote + "Haut", cote + "Avant" }; r.contacts = voulu.Select(s => nom.IndexOf(s)).Where(i => i >= 0).ToArray(); (r.jeu, r.tenue) = g.nom == "Pan" ? (.07f, 2.2f) : g.nom.StartsWith("Jambe") ? (.035f, 3f) : (.03f, 3f);
            l.Add(r); poses.Add(new Tissu.Pose { p = x, q = r.noeuds.Select(o => o.rotation).ToArray() });
        }
        // cousu, l'habit touche le corps sans y entrer : le corps cède là où un point du tissu y serait déjà
        float cede = 0; for (int tour = 0; tour < 12; tour++) for (int gi = 0; gi < l.Count; gi++) foreach (int k in l[gi].contacts) { var e = env[k]; e.Caler(); foreach (var p in poses[gi].p) { float h = e.Profondeur(p, .0045f, out _); if (h <= 0) continue; if (tour == 0) cede = Mathf.Max(cede, h); var d = Quaternion.Inverse(e.os.rotation * e.q) * (p - e.os.TransformPoint(e.c)); float y = Mathf.Clamp01(d.y / e.haut) * (Personnage.Enveloppe.H - 1), a = Mathf.Repeat(Mathf.Atan2(d.x, d.z) / (2 * Mathf.PI), 1) * Personnage.Enveloppe.A; int h0 = Mathf.Min((int)y, Personnage.Enveloppe.H - 2), a0 = (int)a % Personnage.Enveloppe.A, a1 = (a0 + 1) % Personnage.Enveloppe.A; foreach (int hh in new[] { h0, h0 + 1 }) foreach (int aa in new[] { a0, a1 }) e.r[hh * Personnage.Enveloppe.A + aa] = Mathf.Max(.01f, e.r[hh * Personnage.Enveloppe.A + aa] - h); } }
        t.grilles = l.ToArray(); t.rot0 = poses.ToArray(); t.corps = env.ToArray(); t.vus = rs.Where(r => r.name.StartsWith("Haut") || r.name.StartsWith("Bas")).ToArray(); V($"{n}, tissu", decale < .003f, $"{l.Count} grilles, {l.Sum(g => g.noeuds.Length)} points, écart avec le modèle {decale * 1000:F1} mm, corps cédé de {cede * 1000:F0} mm au plus");
    }
    /// Debout, en marche, à l'arrêt, en parlant : rien dans le corps, fil jamais étiré, repos vraiment immobile.
    static void EprouverTissu(Personnage p)
    {
        var t = p.GetComponent<Tissu>(); if (!t) return; t.toujours = true; t.releve = true; t.Preparer(); const float D = 1 / 60f; var ch = System.Diagnostics.Stopwatch.StartNew(); double ms = 0; int im = 0; Vector3[] avant = null, avant2 = null; float repos = 0, chair = 0, paix = 0; string quiP = ""; string qui = "", quoiC = ""; var o = p.transform.position; var fa = p.transform.forward;
        void Jouer(float s, bool calme) { for (float k = 0; k < s; k += D) { p.Pas(D); double a = ch.Elapsed.TotalMilliseconds; t.Avancer(D); t.Ecart(0); ms += ch.Elapsed.TotalMilliseconds - a; im++; int n = t.Nombre; var x = new Vector3[n * 2]; for (int i = 0; i < n; i++) { x[i] = p.transform.InverseTransformPoint(t.Lieu(i)); x[n + i] = p.transform.InverseTransformPoint(t.But(i)); } if (avant2 != null) for (int i = 0; i < n * 2; i++) { float v = (x[i] - 2 * avant[i] + avant2[i]).magnitude / 2; if (float.IsNaN(v)) v = 9; if (i < n) { if (calme && v > paix) { paix = v; quiP = $"{t.Nom(i)} à {k:F1} s"; } if (t.Nom(i).StartsWith("Jambe")) v *= .75f; /* une jambe qui prend appui freine de près de 10 g, un bras jamais */ if (v > repos) { repos = v; qui = $"{t.Nom(i)} à {k:F1} s"; } } else if (v > chair) { chair = v; quoiC = $"{t.Nom(i - n)} à {k:F2} s, {p.Etat}"; } } avant2 = avant; avant = x; } }
        Jouer(.5f, false); foreach (var (quoi, faire) in new (string, System.Action)[] { ("debout", () => { Jouer(2, false); Jouer(3, true); }), ("marche", () => { p.Aller(new[] { o + fa * 3, o + fa * 3 + Vector3.right * 2.5f, o }, fa); Jouer(9, false); }), ("arrêt", () => { float att = 0; while (p.EnMarche && att < 8) { Jouer(.5f, false); att += .5f; } V($"{p.nom}, arrive au but", !p.EnMarche, $"{att:F1} s de plus, à {(p.transform.position - o).magnitude * 100:F0} cm, allure {p.Allure:F2}"); Jouer(3, false); Jouer(3, true); }), ("parole", () => { p.Dire(6); Jouer(6, false); }) })
        {
            t.Effacer(); repos = chair = paix = 0; quiP = ""; ms = 0; im = 0; faire(); var m = t.Mesures; V($"{p.nom}, tissu {quoi}", m.fond < .001f && m.etire < .16f && paix < .0026f /* un pixel à 2 m en 1080p */ && repos < .012f && (quoi != "marche" || m.ecart > .01f), $"dans le corps {m.fond * 1000:F1} mm, fil étiré de {m.etire * 100:F1} % ({m.ou}), mouvement propre {m.ecart * 1000:F0} mm, à-coup {repos * 1000:F1} mm ({qui}), au repos {paix * 1000:F2} mm {quiP}, le corps lui-même {chair * 1000:F1} mm ({quoiC}), {ms / im:F2} ms par image");
        }
        t.releve = t.toujours = false; p.Poser(o, fa); t.Remettre();
    }
    /// Suit les mains image par image quand il prend la parole.
    public static void EssaiBras()
    {
        F = new Fiche { dossier = "20-Personnages" }; EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        foreach (var n in new[] { Gens[0].n, Gens[^1].n })
        {
            var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{D}/{n}.prefab")); var p = o.GetComponent<Personnage>(); o.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate; p.Poser(Vector3.zero, Vector3.forward); var os = new[] { "LeftForeArm", "LeftHand", "RightForeArm", "RightHand" }.Select(x => o.GetComponentsInChildren<Transform>().First(y => y.name == x || y.name.EndsWith(":" + x))).ToArray(); Vector3[] a = null, b = null, ta = null, tb = null; Tissu t_ = null; Quaternion[] ra = null, rb = null; string quoi = ""; float t = 0;
            void Joue(float d) { for (float k = 0; k < d; k += 1 / 60f, t += 1 / 60f) { p.Suivi = new(); p.Pas(1 / 60f); if (quoi == "tissu") { t_.Avancer(1 / 60f); t_.Ecart(0); var l = Enumerable.Range(0, t_.Nombre).Select(i => p.transform.InverseTransformPoint(t_.Lieu(i))).ToArray(); if (tb != null) { int w = Enumerable.Range(0, l.Length).OrderByDescending(i => (l[i] - 2 * ta[i] + tb[i]).sqrMagnitude).First(); float v = (l[w] - 2 * ta[w] + tb[w]).magnitude * 500; if (v > 11) Debug.Log($"CORDON {n} TISSU {t:F2} {t_.Nom(w)} {v:F1} ecart {t_.Ecart(w) * 1000} avant {(ta[w] - tb[w]) * 1000} apres {(l[w] - ta[w]) * 1000}"); } tb = ta; ta = l; } var x = os.Select(q => p.transform.InverseTransformPoint(q.position)).ToArray(); var r = os.Select(q => Quaternion.Inverse(p.transform.rotation) * q.rotation).ToArray(); if (b != null) { var acc = x.Select((v, i) => (v - 2 * a[i] + b[i]).magnitude * 500).ToArray(); var tor = r.Select((v, i) => Quaternion.Angle(v, a[i] is var _ ? ra[i] * Quaternion.Inverse(rb[i]) * ra[i] : v)).ToArray(); if (!quoi.StartsWith("marche") && (acc.Max() > (quoi == "calme" ? .8f : 6) || tor.Max() > (quoi == "calme" ? 1 : 9))) Debug.Log($"CORDON {n} {quoi} {t:F2} acc {string.Join(" ", acc.Select(v => v.ToString("F1")))} rot {string.Join(" ", tor.Select(v => v.ToString("F0")))} | " + string.Join(" | ", p.Suivi.Skip(1))); } b = a; a = x; rb = ra; ra = r; } }
            t_ = o.GetComponent<Tissu>(); t_.toujours = t_.releve = true; t_.Preparer();
            for (int g = 0; g < 6; g++) { UnityEngine.Random.InitState(100 + g); quoi = $"debut{g}"; t = 0; p.Poser(Vector3.zero, Vector3.forward); a = b = null; for (int i = 0; i < 60; i++) p.Pas(1 / 60f); Joue(8); quoi = $"parole{g}"; t = 0; p.Dire(6); Joue(8); quoi = $"marche{g}"; t = 0; p.Aller(new[] { Vector3.forward * 1.5f }, Vector3.forward); Joue(4); quoi = $"arret{g}"; t = 0; Joue(8); } Object.DestroyImmediate(o);
        }
        Debug.Log("CORDON CONTROLE OK"); EditorApplication.Exit(0);
    }
    /// Essai court, sans rien réimporter : les cinq personnages, leur tissu et leurs pas. Variable QUI pour n'en prendre qu'un.
    public static void EssaiTissu()
    {
        F = new Fiche { dossier = "20-Personnages" }; EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); string qui = System.Environment.GetEnvironmentVariable("QUI");
        foreach (var g in Gens) { if (string.IsNullOrEmpty(qui) ? g.n == "mentore" : qui != g.n) continue; /* elle n'apparaît plus dans le jeu */ var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{D}/{g.n}.prefab")); var p = o.GetComponent<Personnage>(); o.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate; p.Poser(Vector3.zero, Vector3.forward); for (int i = 0; i < 40; i++) p.Pas(1 / 60f); EprouverPas(p); EprouverTissu(p); p.GetComponent<Tissu>()?.Liberer(); Object.DestroyImmediate(o); }
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
    /// Glissement vrai : le talon puis la plante, chacun pendant qu'il porte.
    static void EprouverPas(Personnage p)
    {
        const float D = 1 / 60f; var o = p.transform.position; var fa = p.transform.forward; p.Aller(new[] { o + fa * 6 }, fa); float gT = 0, gP = 0, sT = 0, sP = 0; int nT = 0, nP = 0; Vector3[] av = null; float[] ua = { 0, 0 };
        for (float t = 0; t < 5; t += D) { p.Pas(D); var x = new Vector3[4]; for (int k = 0; k < 2; k++) { x[k * 2] = p.jambes[k * 4 + 2].TransformPoint(p.semelle[k * 3]); x[k * 2 + 1] = p.jambes[k * 4 + 2].TransformPoint(p.semelle[k * 3 + 1]); } if (av != null && t > 1.2f && p.Allure > p.vitesseMarche * .9f) for (int k = 0; k < 2; k++) { float u = Mathf.Repeat(p.Phase - p.appui[k * 2], 1); float G(int i) { var d = x[i] - av[i]; d.y = 0; return d.magnitude / D; } if (u > .03f && u < .34f && ua[k] > .02f && ua[k] < u) { float g = G(k * 2); gT = Mathf.Max(gT, g); sT += g; nT++; } if (u > .15f && u < .58f && ua[k] > .13f && ua[k] < u) { float g = G(k * 2 + 1); gP = Mathf.Max(gP, g); sP += g; nP++; } ua[k] = u; } av = x; }
        V($"{p.nom}, appui des pieds", nT > 10 && gT < .03f && gP < .03f && sT / nT < .0035f && sP / nP < .0035f, $"talon {sT / Mathf.Max(1, nT) * 100:F1} cm/s, au plus {gT * 100:F1} ; plante {sP / Mathf.Max(1, nP) * 100:F1} cm/s, au plus {gP * 100:F1}"); p.Poser(o, fa);
    }
}
