using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Câblage des postes : chaque cordon part d'une boucle derrière le bureau, la physique le pose, puis il est figé. Cordons du décor : maillage gardé, sans calcul. Cordons réseau : restent manipulables.
public static partial class ImportCordon
{
    static Vector3 Sortie(Transform b, Vector3 ancre) => b.position + b.rotation * (ancre * .001f);
    /// Courbe lisse passant par des points, échantillonnée tous les 8 mm environ.
    static List<Vector3> Courbe(IList<Vector3> q)
    {
        var l = new List<Vector3>(); for (int i = 0; i < q.Count - 1; i++) { Vector3 a = q[Mathf.Max(i - 1, 0)], b = q[i], c = q[i + 1], d = q[Mathf.Min(i + 2, q.Count - 1)]; float lg = (c - b).magnitude; Vector3 t0 = (c - a).normalized * lg, t1 = (d - b).normalized * lg; if (i == 0) t0 = (c - b); if (i == q.Count - 2) t1 = (c - b); int n = Mathf.Max(2, Mathf.CeilToInt(lg / .008f)); for (int k = 0; k < n; k++) { float u = k / (float)n, u2 = u * u, u3 = u2 * u; l.Add(b * (2 * u3 - 3 * u2 + 1) + t0 * (u3 - 2 * u2 + u) + c * (3 * u2 - 2 * u3) + t1 * (u3 - u2)); } }
        l.Add(q[^1]); return l;
    }
    static float Long(List<Vector3> l) { float s = 0; for (int i = 1; i < l.Count; i++) s += (l[i] - l[i - 1]).magnitude; return s; }
    /// Règle la profondeur de la boucle pour que la courbe ait la longueur du câble.
    static Vector3[] Ajuster(System.Func<float, IList<Vector3>> f, float voulu, float lo, float hi) { for (int i = 0; i < 40; i++) { float m = (lo + hi) / 2; if (Long(Courbe(f(m))) < voulu) lo = m; else hi = m; } return Courbe(f((lo + hi) / 2)).ToArray(); }

    static int nCab; static float pireEtir, pirePen, pireFr; static int nonPoses; static readonly List<string> soucis = new();
    static bool Laisser(CableSouple c, string nom, int pas = 1000)
    {
        int i = 0; float am = c.amorti; for (; i < pas * 3 && !c.Fige; i++) { if (i == pas) c.amorti = Mathf.Max(8, am); c.Pas(.02f); } if (!c.Fige) { int sp0 = c.sousPas; c.sousPas = 60; for (int e = 0; e < 3 && !c.Fige; e++) { c.amorti = 25 << e; for (int k = 0; k < 400 && !c.Fige; k++) c.Pas(.02f); } c.sousPas = sp0; } float fr = 0; if (!c.Fige) { var av = c.Points.ToArray(); c.Pas(.02f); for (int k = 0; k < av.Length; k++) fr = Mathf.Max(fr, ((Vector3)c.Points[k] - (Vector3)av[k]).magnitude); } bool pose = c.Fige || fr < 1e-3f; pireFr = Mathf.Max(pireFr, fr); c.amorti = am; var p = c.Points; float L = 0; for (int k = 1; k < p.Length; k++) L += ((Vector3)p[k] - (Vector3)p[k - 1]).magnitude; float et = Mathf.Abs(L / c.longueur - 1), bas = 9; for (int k = 0; k < p.Length; k++) bas = Mathf.Min(bas, p[k].y - c.rayon); nCab++; pireEtir = Mathf.Max(pireEtir, et); pirePen = Mathf.Max(pirePen, -bas); bool bon = pose && et < .01f && bas > -.001f; if (!pose) nonPoses++; if (!bon) soucis.Add($"{(c.transform.parent.parent ? c.transform.parent.parent.name : "")} {nom} : {(pose ? "posé" : "bouge encore")}, étirement {et * 100:F1} %, point bas {bas * 1000:F1} mm"); return bon;
    }
    static CableSouple Cordon(Transform parent, string pre, string nom, Transform a, Transform b, System.Func<Vector3, Vector3, Vector3, Vector3, float, IList<Vector3>> route, float lo, float hi, float longueur = 0)
    {
        var o = pre == null ? new GameObject(nom) : (GameObject)PrefabUtility.InstantiatePrefab(Pre(pre)); var c = pre == null ? o.AddComponent<CableSouple>() : o.GetComponent<CableSouple>(); o.name = nom; o.transform.SetParent(parent, false);
        if (pre == null) { const string S = "01-Cordon-Legrand-051762/"; c.gaine = AssetDatabase.LoadAssetAtPath<Material>("Assets/Equipements/" + S + "Materiaux/Gaine.mat"); c.boutA = ((GameObject)PrefabUtility.InstantiatePrefab(Pre(S + "Connecteur_051762"), o.transform)).transform; c.boutB = ((GameObject)PrefabUtility.InstantiatePrefab(Pre(S + "Connecteur_051762"), o.transform)).transform; } if (longueur > 0) c.longueur = longueur;
        // une fiche CEE 7/7 est tournée dans son enveloppe : c'est la fiche qui se place dans la prise
        Quaternion Rot(Transform bout, Transform but) { var f = bout.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name.StartsWith("Fiche_CEE77")); return f && f != bout ? but.rotation * Quaternion.Inverse(f.localRotation) : but.rotation; }
        c.boutA.SetPositionAndRotation(a.position, Rot(c.boutA, a)); c.boutB.SetPositionAndRotation(b.position, Rot(c.boutB, b)); var aB = c.boutsDifferents ? c.formeB.Ancre : c.Ancre; Vector3 A = Sortie(c.boutA, c.Ancre), B = Sortie(c.boutB, aB), dA = -c.boutA.forward, dB = -c.boutB.forward; var (pa, ra, pb, rb) = (c.boutA.position, c.boutA.rotation, c.boutB.position, c.boutB.rotation);
        int sp = c.sousPas; for (int essai = 0; ; essai++) // un cordon coincé dans une position qui bat est reposé par un chemin un peu différent, comme on le referait à la main
        {
            float ec = .03f * essai; var cote = Vector3.Cross(Vector3.up, B - A).normalized; var (n0, ns, pf, pe, pp, np0) = (nCab, soucis.Count, pireFr, pireEtir, pirePen, nonPoses); if (essai > 0) { c.Liberer(); c.boutA.SetPositionAndRotation(pa, ra); c.boutB.SetPositionAndRotation(pb, rb); }
            c.Poser(Ajuster(x => { var r = route(A, dA, B, dB, x); if (essai == 0) return r; var q = r.ToList(); for (int k = 2; k < q.Count - 2; k++) q[k] += cote * (ec * ((essai & 1) == 0 ? 1 : -1) * Mathf.Sin(Mathf.PI * k / (q.Count - 1))); return q; }, c.longueur, lo, hi), c.boutA.up, c.boutB.up); c.Tenir(0, pa, ra); c.Tenir(1, pb, rb); Physics.SyncTransforms(); c.sousPas = 24; bool bon = Laisser(c, nom); c.sousPas = sp; if (bon || essai == 4) break;
            nCab = n0; soucis.RemoveRange(ns, soucis.Count - ns); (pireFr, pireEtir, pirePen, nonPoses) = (pf, pe, pp, np0); Debug.Log($"CORDON reposé {parent.parent?.name} {nom}, essai {essai + 2}");
        }
        foreach (var (bout, but) in new[] { (c.boutA, a), (c.boutB, b) }) if (but.TryGetComponent<PriseSecteur>(out var ps)) ps.Brancher(bout.GetComponentsInChildren<Transform>().First(x => x.name.StartsWith("Fiche_CEE77"))); return c;
    }
    static Mesh boiteMail;
    /// Cordon du décor : on garde son maillage et on retire le calcul.
    static void Decorer(CableSouple c)
    {
        c.Habiller(true); var ga = c.transform.Find("Gaine"); var fs = ga.GetComponentsInChildren<MeshFilter>(); var copies = fs.Select(f => { var m = Object.Instantiate(f.sharedMesh); m.name = c.transform.parent.name + "_" + c.name + "_" + f.name[^1]; m.UploadMeshData(false); return m; }).ToArray(); c.Liberer(); for (int i = 0; i < fs.Length; i++) { if (!boiteMail) { string p = BA + "Cables_decor.asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(boiteMail = copies[i], p); } else AssetDatabase.AddObjectToAsset(copies[i], boiteMail); fs[i].sharedMesh = copies[i]; } ga.GetComponent<LODGroup>().ForceLOD(-1); Object.DestroyImmediate(c);
    }

    public static void Cabler()
    {
        F = new Fiche { dossier = "18-Batiment" }; var scene = EditorSceneManager.OpenScene(SCENE); Physics.simulationMode = SimulationMode.Script; Physics.SyncTransforms(); var t = System.Diagnostics.Stopwatch.StartNew(); boiteMail = null; var pos = GameObject.Find("Postes").transform; var gou = GameObject.Find("Goulottes").transform;
        foreach (Transform vieux in pos.Cast<Transform>().Select(p => p.Find("Cables")).Where(x => x).ToArray()) Object.DestroyImmediate(vieux.gameObject); foreach (var ps in gou.GetComponentsInChildren<PriseSecteur>()) ps.Debrancher();
        string seul = System.Environment.GetEnvironmentVariable("POSTE");
        foreach (Transform g in pos)
        {
            int n = int.Parse(g.name.Substring(1, 2)); if (!string.IsNullOrEmpty(seul) && !seul.Split(',').Contains(n.ToString())) continue; var cab = new GameObject("Cables").transform; cab.SetParent(g, false); Vector3 Lo(float x, float y, float z) => g.TransformPoint(x, y, z); Vector3 In(Vector3 w) => g.InverseTransformPoint(w); const float ZG = -.737f; // milieu du vide entre bureau et goulotte
            var soc = gou.Find($"Prise_courant_P{n:00}").GetComponentsInChildren<PriseSecteur>().OrderBy(x => In(x.transform.position).x).ToArray(); var res = gou.GetComponentsInChildren<PortRJ45>().OrderBy(x => (x.transform.position - Attendu(n)).sqrMagnitude).First(); Transform Tr(string obj, string nom) => g.Find(obj).GetComponentsInChildren<Transform>().First(x => x.name == nom);
            // boucle qui descend derrière le bureau ; dx écarte les boucles les unes des autres
            System.Func<Vector3, Vector3, Vector3, Vector3, float, IList<Vector3>> Boucle(float zg, float av = .03f, float dx = 0) => (A, dA, B, dB, y) => { Vector3 a = In(A), b = In(B), a1 = In(A + dA * av), b1 = In(B + dB * av); float xa = a1.x + dx, xb = b1.x - dx, h = .73f; if (Mathf.Abs(xa - xb) < .07f) { float m = (xa + xb) / 2, s = xa <= xb ? -1 : 1; xa = m + s * .035f; xb = m - s * .035f; } float bas = h - y, r = Mathf.Min(.05f, Mathf.Abs(xb - xa) / 2); float sg = Mathf.Sign(xb - xa); return new[] { A, Lo(a1.x, a1.y, a1.z), Lo(xa, h, zg), Lo(xa, bas + r, zg), Lo(xa + sg * r, bas, zg), Lo(xb - sg * r, bas, zg), Lo(xb, bas + r, zg), Lo(xb, h, zg), Lo(b1.x, b1.y, b1.z), B }; };
            if (n == 22)
            {
                var im = "Imprimante"; Decorer(Cordon(cab, "14-Courant-et-cordons/Cordon_poste_C13", "Secteur", soc[1].transform, Tr(im, "C14"), Boucle(ZG), 0, .7f)); Reseau(cab, res, Tr(im, "RJ45").GetComponent<PortRJ45>(), Boucle(ZG, .02f), n); continue;
            }
            string to = "Tour_HP", ec = "Ecran_HP"; float cote = Mathf.Sign(In(g.Find(to).position).x), xs = In(g.Find(ec).position).x; int st = cote > 0 ? 1 : 0;
            Decorer(Cordon(cab, "14-Courant-et-cordons/Cordon_poste_C13", "Secteur_tour", soc[st].transform, Tr(to, "C14"), Boucle(ZG), 0, .7f)); Decorer(Cordon(cab, "14-Courant-et-cordons/Cordon_poste_C13", "Secteur_ecran", soc[1 - st].transform, Tr(ec, "C14"), Boucle(ZG - .008f, .02f), 0, .7f));
            Decorer(Cordon(cab, "14-Courant-et-cordons/Cable_DisplayPort", "Image", Tr(to, "DisplayPort"), Tr(ec, "DisplayPort"), Boucle(ZG + .008f, .02f), 0, .7f));
            // clavier et souris : à plat sur le bureau, entre le pied de l'écran et l'unité centrale, puis une boucle derrière
            float xp = cote > 0 ? .15f : -.165f; int u = 0; foreach (var (obj, usb, dx) in new[] { ("Clavier_HP", "USB_dos_1", .010f), ("Souris_HP", "USB_dos_2", -.010f) })
            {
                IList<Vector3> R(Vector3 A, Vector3 dA, Vector3 B, Vector3 dB, float y) { Vector3 b = In(B), b1 = In(B + dB * .03f), a1 = In(A + dA * .03f); float p = .7535f, xg = xp + dx, xb = b1.x + dx, bas = .73f - y; if (Mathf.Abs(xg - xb) < .06f) xg = xb - cote * .06f; float r = Mathf.Min(.04f, Mathf.Abs(xb - xg) / 2), sg = Mathf.Sign(xb - xg); return new[] { A, Lo(a1.x, p, a1.z), Lo(xp + dx, p, -.36f), Lo(xp + dx, p, -.62f), Lo(xg, p - .001f, -.700f), Lo(xg, .70f, ZG + .014f), Lo(xg, bas + r, ZG + .014f), Lo(xg + sg * r, bas, ZG + .014f), Lo(xb - sg * r, bas, ZG + .014f), Lo(xb, bas + r, ZG + .014f), Lo(xb, .73f, ZG + .014f), Lo(b1.x, b1.y, b1.z), B }; }
                // le câble part de l'appareil : l'attache est son bout B, la fiche USB son bout A
                IList<Vector3> Inv(Vector3 A, Vector3 dA, Vector3 B, Vector3 dB, float y) => R(B, dB, A, dA, y).Reverse().ToArray(); var att = new GameObject("Depart_" + ++u).transform; att.SetParent(g.Find(obj), false); var so = Tr(obj, "Sortie_cable"); att.SetPositionAndRotation(so.position, so.rotation); Decorer(Cordon(cab, "14-Courant-et-cordons/Cable_USB_1m8", obj == "Clavier_HP" ? "USB_clavier" : "USB_souris", Tr(to, usb), att, Inv, 0, .65f));
            }
            Reseau(cab, res, Tr(to, "RJ45").GetComponent<PortRJ45>(), n == 9 ? Longe : Boucle(ZG, .02f), n);
            // P09 : sa prise est sur l'autre mur, le cordon de 2 m longe la goulotte
            IList<Vector3> Longe(Vector3 A, Vector3 dA, Vector3 B, Vector3 dB, float y) { Vector3 a = In(A), a1 = In(A + dA * .06f), b1 = In(B + dB * .04f); return new[] { A, Lo(a1.x, a1.y, a1.z), Lo(-.72f, .80f - y, -.60f), Lo(-.66f, .60f - y, ZG + .02f), Lo(b1.x - .12f, .60f - y, ZG + .012f), Lo(b1.x, .72f - y * .4f, ZG + .012f), Lo(b1.x, b1.y, b1.z), B }; }
        }
        foreach (var s in soucis.Take(30)) Debug.Log("CORDON à revoir " + s); V("obstacles tous vus", CableSouple.Debordements == 0, $"{CableSouple.Debordements} débordements"); V("cordons posés", soucis.Count == 0, $"{nCab} cordons en {t.Elapsed.TotalSeconds:F0} s, {nonPoses} encore en mouvement, frémissement au plus {pireFr * 1000:F2} mm par pas, étirement au plus {pireEtir * 100:F2} %, enfoncement au sol {pirePen * 1000:F2} mm");
        Cordons_verifier(pos); var cam = Object.FindFirstObjectByType<Camera>(); string f = System.IO.Path.GetFullPath("../Rendus/18-Batiment/unity-"); int v = string.IsNullOrEmpty(seul) ? 7 : int.Parse(seul.Split(',')[0]); var gv = pos.Cast<Transform>().First(x => x.name.StartsWith($"P{v:00}"));
        void Vue(string nom, Vector3 p, Vector3 vers, float fov) { p = gv.TransformPoint(p); vers = gv.TransformPoint(vers); cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(vers - p)); cam.fieldOfView = fov; Image(cam, f + nom + ".png"); }
        Vue("cables_dessus", new Vector3(0, 1.75f, .05f), new Vector3(0, .8f, -.55f), 48); Vue("cables_dessous", new Vector3(.3f, .45f, .55f), new Vector3(0, .5f, -.72f), 60); foreach (var c in Object.FindObjectsByType<CableSouple>(FindObjectsSortMode.None)) { c.Liberer(); var ga = c.transform.Find("Gaine"); if (ga) Object.DestroyImmediate(ga.gameObject); }
        EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
    static Vector3 Attendu(int n) { var x = PrisesReseau.First(q => q.n == n - (n + 1) % 2); var nn = x.m == 'n' ? Vector3.back : x.m == 'e' ? Vector3.left : x.m == 's' ? Vector3.forward : Vector3.right; return x.p + nn * .05f + Quaternion.LookRotation(nn) * new Vector3(n % 2 == 1 ? .0176f : -.0176f, .0255f, 0); } // port impair à gauche vu de face, soit +X du repère de la prise
    static void Reseau(Transform cab, PortRJ45 a, PortRJ45 b, System.Func<Vector3, Vector3, Vector3, Vector3, float, IList<Vector3>> route, int n)
    {
        var c = Cordon(cab, null, $"Reseau_P{n:00}", a.transform, b.transform, route, 0, .6f, n == 9 ? 1.9107f : 0); a.Lever(1); var br = c.gameObject.AddComponent<Branchement>(); br.portA = a; br.portB = b; c.Memoriser(); EditorUtility.SetDirty(c);
    }
    /// Les deux bouts sont-ils exactement à fond dans leur port ?
    static void Cordons_verifier(Transform pos) { float pire = 0; int k = 0; var ports = new HashSet<PortRJ45>(); foreach (var br in pos.GetComponentsInChildren<Branchement>()) { var c = br.GetComponent<CableSouple>(); foreach (var (bo, po) in new[] { (c.boutA, br.portA), (c.boutB, br.portB) }) { pire = Mathf.Max(pire, (bo.position - po.transform.position).magnitude); ports.Add(po); k++; } } V("fiches réseau à fond", pire < .0002f && ports.Count == k, $"{k} fiches, {ports.Count} ports différents, écart au plus {pire * 1000:F2} mm"); }
}
