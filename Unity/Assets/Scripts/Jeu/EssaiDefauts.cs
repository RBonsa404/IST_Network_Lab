using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using I = System.FormattableString;

/// Les défauts qui se voient en jouant, mesurés image par image : « -defauts dossier ». Éclat au démarrage, traverse des portes d'ascenseur vue d'en bas, câbles qui tremblent devant la baie.
public class EssaiDefauts : MonoBehaviour
{
    string d; StreamWriter j; int faux; RenderTexture grand, petit; Texture2D lu; readonly List<string> lum = new(); string moment = "demarrage"; int photos; float t0; readonly List<float> suite = new();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Lancer() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-defauts"); if (i < 0) return; var o = new GameObject("EssaiDefauts"); DontDestroyOnLoad(o); var e = o.AddComponent<EssaiDefauts>(); e.d = a[i + 1]; }
    void V(string n, bool ok, string t) { if (!ok) faux++; j.WriteLine($"{(ok ? "OK      " : "ECART   ")}{n} : {t}"); j.Flush(); }
    IEnumerator Photo(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes($"{d}/{n}.jpg", t.EncodeToJPG(90)); Destroy(t); }

    // ---------------------------------------------------------------- lumière
    bool filme; IEnumerator Lumiere()
    {
        lu = new Texture2D(320, 180, TextureFormat.RGB24, false); petit = new RenderTexture(320, 180, 0);
        while (true)
        {
            yield return new WaitForEndOfFrame(); if (!filme) continue; if (!grand || grand.width != Screen.width) grand = new RenderTexture(Screen.width, Screen.height, 0); ScreenCapture.CaptureScreenshotIntoRenderTexture(grand); Graphics.Blit(grand, petit); var a = RenderTexture.active; RenderTexture.active = petit; lu.ReadPixels(new Rect(0, 0, 320, 180), 0, 0); RenderTexture.active = a;
            var p = lu.GetPixels32(); double s = 0; int clair = 0; foreach (var c in p) { int v = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); s += v; if (v > 235) clair++; } float m = (float)(s / p.Length); suite.Add(m); lum.Add(I.Invariant($"{moment};{Time.realtimeSinceStartup - t0:F3};{Time.unscaledDeltaTime * 1000:F1};{m:F1};{100f * clair / p.Length:F1}")); if (photos < 200) File.WriteAllBytes($"{d}/{moment}-{photos++:000}.jpg", lu.EncodeToJPG(88));
        }
    }
    void Filmer(string m) { moment = m; photos = 0; suite.Clear(); t0 = Time.realtimeSinceStartup; filme = true; }
    /// L'image ne doit pas dépasser de plus de 6 % sa clarté finale, une fois affichée.
    void Juger(string n) { filme = false; var fin = suite.Skip(Mathf.Max(0, suite.Count - 15)).DefaultIfEmpty().Average(); float haut = suite.DefaultIfEmpty().Max(); int k = suite.Count(x => x > fin * 1.06f + 1); V(n, k == 0, I.Invariant($"clarté finale {fin:F1}, au plus {haut:F1}, {k} images trop claires sur {suite.Count}")); }

    // ---------------------------------------------------------------- câbles
    class Suivi { public Vector3[] av, dep; public float[] long_; public float pire; public int ou; public string quand; }
    readonly Dictionary<CableSouple, Suivi> su = new(); bool mesure; float fen; readonly List<string> trace = new(); CableSouple tracer; string phase = "";
    void LateUpdate()
    {
        if (mesure && tracer && tracer.Points.IsCreated) { var q0 = tracer.Points; trace.Add(I.Invariant($"{Time.realtimeSinceStartup - t0:F3};{Time.deltaTime * 1000:F1};") + string.Join(";", new[] { 0, 20, 40, 55, 70, q0.Length - 1 }.Select(i => I.Invariant($"{q0[i].x:F4};{q0[i].y:F4};{q0[i].z:F4}")))); }
        if (!mesure) return; fen += Time.unscaledDeltaTime; bool clore = fen > .5f; if (clore) fen = 0;
        foreach (var c in FindObjectsByType<CableSouple>(FindObjectsSortMode.None))
        {
            if (!c.Points.IsCreated) continue; var q = c.Points; if (!su.TryGetValue(c, out var s) || s.av.Length != q.Length) { s = su[c] = new Suivi { av = new Vector3[q.Length], dep = new Vector3[q.Length], long_ = new float[q.Length] }; for (int i = 0; i < q.Length; i++) s.av[i] = s.dep[i] = q[i]; continue; }
            for (int i = 0; i < q.Length; i++) { Vector3 x = q[i]; s.long_[i] += (x - s.av[i]).magnitude; s.av[i] = x; if (!clore) continue; float t = (s.long_[i] - (x - s.dep[i]).magnitude) * 1000; if (t > s.pire) { s.pire = t; s.ou = i; s.quand = $"{Time.realtimeSinceStartup - t0:F1} s"; } s.long_[i] = 0; s.dep[i] = x; }
        }
    }
    /// Va-et-vient inutile : chemin parcouru moins déplacement, par demi-seconde. Au repos ou tenu immobile, un vrai câble n'en a pas.
    IEnumerator Cables(string n, float duree, float limite, Action chaque = null, float avant = 0)
    {
        for (float t = 0; t < avant; t += Time.deltaTime) { chaque?.Invoke(); yield return null; } su.Clear(); fen = 0; t0 = Time.realtimeSinceStartup; mesure = true; for (float t = 0; t < duree; t += Time.deltaTime) { chaque?.Invoke(); yield return null; } mesure = false;
        var l = su.Where(x => x.Key).OrderByDescending(x => x.Value.pire).ToList(); var a = l.FirstOrDefault(); float p = a.Key ? a.Value.pire : 0; V(n, p < limite, a.Key ? I.Invariant($"{p:F1} mm de va-et-vient par demi-seconde au plus ({a.Key.name}, point {a.Value.ou} sur {a.Value.av.Length}, à {a.Value.quand}) ; {l.Count(x => !x.Key.Fige)} câbles éveillés sur {l.Count}") : "aucun câble"); foreach (var x in l.Skip(1).Where(x => x.Value.pire > limite).Take(4)) j.WriteLine(I.Invariant($"          aussi {x.Key.name} : {x.Value.pire:F1} mm, point {x.Value.ou}, figé {x.Key.Fige}")); j.Flush(); yield return Photo("cable-" + n.Replace(' ', '-').Replace(",", "").Replace("'", ""));
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(d); Sauvegarde.Ailleurs = d; j = new StreamWriter(d + "/essai.txt"); Application.runInBackground = true; Lancement.Vus = true; StartCoroutine(Lumiere());
        float h = Time.realtimeSinceStartup; while (!(Ecrans.Actif && Ecrans.Actif.isActiveAndEnabled) && Time.realtimeSinceStartup - h < 90) yield return null; Filmer("accueil"); yield return new WaitForSecondsRealtime(4); Juger("éclat à l'accueil");
        // le trajet, les yeux levés vers la traverse
        Cabine.Directe = false; SalleReseau.Entrer(1, false); h = Time.realtimeSinceStartup; while ((!SalleReseau.Actif || SalleReseau.Actif.Partie == null) && Time.realtimeSinceStartup - h < 120) yield return null; var s = SalleReseau.Actif; Filmer("montee"); var jo = s.joueur; float la = jo.transform.eulerAngles.y; int k = 0; while (s.EnTrajet) { jo.Regarder(la, -16); if (s.trajet && s.trajet.Vitesse > .2f && k < 36) { filme = false; yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); var c = new Texture2D(Screen.width, 420, TextureFormat.RGB24, false); c.SetPixels(t.GetPixels(0, Screen.height - 620, Screen.width, 420)); File.WriteAllBytes($"{d}/traverse-{k++:00}.png", c.EncodeToPNG()); Destroy(t); Destroy(c); filme = true; } yield return null; }
        Juger("éclat dans la cabine"); for (int q = 0; q < 14; q++) { jo.Regarder(la, -14); yield return Photo($"porte-{q:00}"); yield return new WaitForSecondsRealtime(.25f); } yield return Photo("ouvert");
        // on revient au niveau sans la cabine : l'éclat à l'entrée d'un niveau
        Cabine.Directe = true; var av = SalleReseau.Actif; SalleReseau.Entrer(1); yield return null; h = Time.realtimeSinceStartup; while ((!SalleReseau.Actif || SalleReseau.Actif == av || SalleReseau.Actif.Partie == null) && Time.realtimeSinceStartup - h < 120) yield return null; Filmer("niveau"); yield return new WaitForSecondsRealtime(3); Juger("éclat à l'entrée du niveau"); s = SalleReseau.Actif; jo = s.joueur; var m = s.main; var te = s.tech; var o = s.LaBaie.racine; var cam = Camera.main.transform;
        yield return Cables("cordons à l'arrivée", 4, 1.5f, null, 6); jo.bloque = true; m.pilote = true; m.cmd = default; void Oeil(Vector3 p, Vector3 v) { cam.position = o.TransformPoint(p); cam.LookAt(o.TransformPoint(v)); }
        // devant la baie, un cordon neuf à la main
        var b = s.Cordons[0]; Action devant = () => { m.cmd = default; Oeil(new(0, 1.62f, 1.15f), new(0, 1.60f, .3f)); }; devant(); m.Saisir(b, 0); yield return Cables("cordon neuf tenu devant la baie", 4, 2, devant, 2.5f);
        float ph = 0; Action marche = () => { ph += Time.deltaTime; m.cmd = default; Oeil(new(Mathf.Sin(ph * 1.6f) * .25f, 1.62f + Mathf.Sin(ph * 5) * .01f, 1.15f), new(Mathf.Sin(ph * 1.1f) * .2f, 1.55f, .3f)); }; tracer = b.GetComponent<CableSouple>(); yield return Cables("cordon neuf tenu en bougeant (le geste compris)", 4, 450, marche); tracer = null; /* le balancement doit s'éteindre dès que la main s'arrête */ { Vector3 pa = cam.position; Quaternion qa = cam.rotation; yield return Cables("cordon neuf, la main vient de s'arrêter", 3, 10, () => { m.cmd = default; cam.SetPositionAndRotation(pa, qa); }, .7f); } File.WriteAllLines(d + "/trace.csv", trace); m.Oublier(); b.Lacher(0); yield return Cables("cordon neuf lâché", 4, 3, devant, 4);
        // derrière la baie, le câble console
        Action derriere = () => { m.cmd = default; Oeil(new(-.45f, 1.62f, -1.55f), new(-.30f, 1.55f, -.3f)); }; derriere(); yield return Cables("derrière, rien en main", 3, 1.5f, derriere, .5f); m.Saisir(te.Fil, 0); yield return Cables("câble console tenu", 5, 2, derriere, 2); foreach (var pb in o.GetComponentsInChildren<PorteBattante>()) { pb.Placer(1, 100); pb.Placer(2, 100); } yield return Cables("câble console tenu, porte ouverte", 4, 2, derriere, 2);
        Action pres = () => { m.cmd = default; Oeil(new(-.20f, 1.70f, -1.05f), new(-.19f, 1.70f, .15f)); }; yield return Cables("câble console devant les prises", 4, 2, pres, 2); var pr = s.Face("S1").GetComponentsInChildren<PortRJ45>().First(x => x.name == "Console_RJ45"); Action vise = () => { m.cmd = default; cam.position = pr.transform.position - pr.transform.forward * .55f + Vector3.up * .05f; cam.LookAt(pr.transform.position); }; yield return Cables("fiche présentée à la prise console", 4, 2, vise, 2); Action pousse = () => { vise(); m.cmd.garde = true; }; for (float t = 0; t < 4 && !te.Fil.Enclenche(0); t += Time.deltaTime) { pousse(); yield return null; } m.cmd = default; V("câble console enclenché", te.Fil.Enclenche(0), te.Fil.Port(0) ? te.Fil.Port(0).name : "aucune prise"); yield return Cables("câble console branché", 4, 2, derriere, 4); te.Basculer(); yield return Cables("fiche USB branchée", 3, 2, derriere, 3);
        foreach (var (nom, p, vers) in new[] { ("secteur-haut", new Vector3(-.10f, 1.72f, -1.35f), new Vector3(.04f, 1.55f, 0)), ("secteur-bas", new Vector3(-.10f, .75f, -1.30f), new Vector3(0, .22f, -.2f)), ("secteur-toit", new Vector3(.9f, 1.75f, -1.5f), new Vector3(0, 2.1f, -.2f)) }) { m.cmd = default; Oeil(p, vers); yield return null; yield return null; yield return Photo(nom); }
        // un autre niveau, tout câblé, puis un cordon que l'on débranche d'un côté
        foreach (int n in new[] { 7, 20 }) { m.pilote = false; jo.bloque = false; SalleReseau.Entrer(n); yield return null; h = Time.realtimeSinceStartup; while ((SalleReseau.Actif?.Partie == null || SalleReseau.Actif.Partie.niveau.n != n) && Time.realtimeSinceStartup - h < 60) yield return null; s = SalleReseau.Actif; jo = s.joueur; m = s.main; o = s.LaBaie.racine; cam = Camera.main.transform; yield return Cables($"niveau {n} à l'arrivée", 6, 1.5f, null, .5f); jo.bloque = true; m.pilote = true; var bb = s.Cordons.FirstOrDefault(c => c.Port(0) && c.Port(1)); if (!bb) continue; devant(); m.Saisir(bb, 0); yield return Cables($"niveau {n}, cordon débranché tenu", 5, 2, devant, 3); m.Oublier(); bb.Lacher(0); yield return Cables($"niveau {n}, cordon qui pend", 4, 3, devant, 4); }
        File.WriteAllLines(d + "/lumiere.csv", lum); j.WriteLine("DEFAUTS " + (faux == 0 ? "OK" : "ECART " + faux)); j.Close(); Application.Quit();
    }
}
