using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

/// Mesure de fluidité dans le club : un tour complet à chaque point de vue. Lancée par l'argument -mesure dossier.
public class MesureClub : MonoBehaviour
{
    static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static double Centile(List<double> l, double c) { var s = l.OrderBy(v => v).ToList(); return s[(int)((s.Count - 1) * c)]; }

    /// Porte de la salle : chaque effet d'image, puis chaque famille d'objets, coupé seul entre deux témoins ; le gain de la carte graphique en ms.
    IEnumerator Couts(string d, Joueur j)
    {
        j.transform.position = new(7.8f - 13, 0, 5 - 8.2f); var s = new StringBuilder(); var ft = new FrameTiming[1]; double val = 0;
        IEnumerator Tour() { var g = new List<double>(); yield return new WaitForSecondsRealtime(.7f); float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 3) { j.transform.rotation = Quaternion.Euler(0, 120 * (Time.realtimeSinceStartup - t0), 0); j.tete.localRotation = Quaternion.Euler(8, 0, 0); yield return null; FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) g.Add(ft[0].gpuFrameTime); } g.Sort(); val = g.Count == 0 ? 0 : g.Skip(g.Count / 10).Take(g.Count * 8 / 10).Average(); }
        yield return Tour(); yield return Tour(); double av = val; s.AppendLine($"tout : {av:F2} ms");
        IEnumerator Sans(string n, Action<bool> f) { f(false); yield return Tour(); double x = val; f(true); yield return Tour(); s.AppendLine($"{(av + val) / 2 - x,6:F2} ms : {n} (témoin {(av + val) / 2:F2})"); av = val; File.WriteAllText(Path.Combine(d, "couts.txt"), s.ToString()); }
        foreach (var v in FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None).Where(v => v.isGlobal && v.enabled && Environment.GetEnvironmentVariable("MESURE_GPU") != "ombres")) foreach (var c in v.profile.components.Where(c => c.active).ToArray()) yield return Sans($"effet {c.GetType().Name} [{v.name}]", o => c.active = o);
        if (Environment.GetEnvironmentVariable("MESURE_GPU") == "ombres")
        {
            // qui coûte dans les ombres du soleil : chaque groupe de la ville cesse d'en porter, puis chaque modèle
            IEnumerator Ombre(string n, IEnumerable<Renderer> l) { var a = l.Where(r => r && r.enabled && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off).Select(r => (r, m: r.shadowCastingMode)).ToArray(); if (a.Length == 0) yield break; long tri = 0; foreach (var (r, _) in a) { var me = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.TryGetComponent<MeshFilter>(out var mf) ? mf.sharedMesh : null; if (me) for (int q = 0; q < me.subMeshCount; q++) tri += me.GetIndexCount(q) / 3; } yield return Sans($"ombres {n} ({a.Length} objets, {tri / 1000} milliers de triangles)", o => { foreach (var (r, m) in a) if (r) r.shadowCastingMode = o ? m : UnityEngine.Rendering.ShadowCastingMode.Off; }); }
            var qu = GameObject.Find("Quartier").transform; foreach (Transform t in qu) yield return Ombre(t.name, t.GetComponentsInChildren<Renderer>());
            foreach (var g in qu.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh && m.TryGetComponent<Renderer>(out _)).GroupBy(m => m.sharedMesh).OrderByDescending(g => { long t = 0; for (int q = 0; q < g.Key.subMeshCount; q++) t += g.Key.GetIndexCount(q); return t * g.Count(); }).Take(14)) yield return Ombre("modèle " + g.Key.name, g.Select(m => m.GetComponent<Renderer>()));
            yield break;
        }
        IEnumerator Objets(string n, IEnumerable<Renderer> l) { var a = l.Where(r => r.enabled).ToArray(); if (a.Length > 0) yield return Sans($"objets {n} ({a.Length})", o => { foreach (var r in a) if (r) r.enabled = o; }); }
        var li = FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled).ToArray(); foreach (var g in li.GroupBy(l => l.type)) { yield return Sans($"lampes {g.Key} ({g.Count()})", o => { foreach (var l in g) if (l) l.enabled = o; }); yield return Sans($"ombres {g.Key} ({g.Count(l => l.shadows != LightShadows.None)})", o => { foreach (var l in g) if (l) l.shadows = o ? LightShadows.Soft : LightShadows.None; }); }
        yield return Objets("personnages", FindObjectsByType<Personnage>(FindObjectsSortMode.None).SelectMany(q => q.GetComponentsInChildren<Renderer>())); yield return Objets("cordons", FindObjectsByType<CableSouple>(FindObjectsSortMode.None).SelectMany(q => q.GetComponentsInChildren<Renderer>()));
        foreach (var ra in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) if (ra.activeInHierarchy) { var l = ra.GetComponentsInChildren<Renderer>(); if (l.Length > 20) yield return Objets("sous " + ra.name, l); }
        Debug.Log("CORDON COUTS\n" + s);
    }
    IEnumerator Start()
    {
        string d = Arg("-mesure"); if (d == null) yield break; CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; Directory.CreateDirectory(d); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Application.runInBackground = true;
        var j = FindFirstObjectByType<Joueur>(); j.bloque = true; Joueur.Capturer(false); j.GetComponent<CharacterController>().enabled = false; foreach (var u in FindObjectsByType<UniteCentrale>(FindObjectsSortMode.None)) u.Alimenter(true); yield return new WaitForSecondsRealtime(4);
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MESURE_GPU"))) { yield return Couts(d, j); Application.Quit(0); yield break; }
        Vector3 W(float x, float y) => new(x - 13, 0, 5 - y); var vues = new (string nom, Vector3 p, float t)[] { ("salle, porte", W(7.8f, 8.2f), 8), ("salle, angle est", W(18.2f, 8.2f), 8), ("salle, milieu", W(13, 4.1f), 10), ("postes, de près", W(13.5f, 2.3f), 25), ("couloir", W(13, 10), 5), ("local, baie", W(22.5f, 7.2f), 5), ("local, bac", W(21.6f, 7.6f), 40), ("hall", W(3.6f, 11.5f), 5), ("cour, devant le club", W(-9, 13), 0), ("cour, devant les classes", W(10, 16.5f), 0) };
        var ft = new FrameTiming[1]; var res = new StringBuilder($"carte={SystemInfo.graphicsDeviceName} ecran={Screen.width}x{Screen.height} plein_ecran={Screen.fullScreen}\n"); bool tenu = false; double pire = 0;
        for (int passe = 0; passe < 2; passe++) for (int k = 0; k < vues.Length; k++)
        {
            var (nom, p, tang) = vues[k]; if (passe == 1 && k != 6) continue; j.transform.position = p; if (passe == 1) { var b = FindObjectsByType<Branchement>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Bleu_1m")).OrderBy(x => x.name).Take(3).ToArray(); for (int q = 0; q < b.Length; q++) { var c = b[q].GetComponent<CableSouple>(); c.Tenir(0, c.boutA.position + Vector3.up * (.35f + .1f * q), c.boutA.rotation); } tenu = true; nom = "local, trois cordons en mouvement"; }
            yield return new WaitForSecondsRealtime(1); var im = new List<double>(); var cp = new List<double>(); var gp = new List<double>(); float t0 = Time.realtimeSinceStartup, duree = 4.5f;
            while (Time.realtimeSinceStartup - t0 < duree)
            {
                float a = (Time.realtimeSinceStartup - t0) / duree; j.transform.rotation = Quaternion.Euler(0, 360 * a, 0); j.tete.localRotation = Quaternion.Euler(tang, 0, 0); if (tenu) foreach (var x in FindObjectsByType<CableSouple>(FindObjectsSortMode.None)) if (x.name.StartsWith("Bleu_1m") && !x.Fige) x.Tenir(0, x.boutA.position + Vector3.right * Mathf.Sin(Time.time * 3) * .002f, x.boutA.rotation);
                yield return null; im.Add(Time.unscaledDeltaTime * 1000); FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) == 0) continue; cp.Add(ft[0].cpuMainThreadFrameTime); gp.Add(ft[0].gpuFrameTime);
            }
            if (tenu) foreach (var x in FindObjectsByType<CableSouple>(FindObjectsSortMode.None)) if (x.Demis > 0) res.AppendLine($"  {x.name} : {x.Demis} demi-pas, contacts {x.MsContacts / x.Demis:F2} ms, calcul {x.MsCalcul / x.Demis:F2} ms, {x.Obstacles} boîtes, {x.Points.Length} points, figé {x.Fige}");
            pire = Math.Max(pire, Centile(im, .99)); res.AppendLine($"[{nom}] ips={1000 / im.Average():F1} image={im.Average():F2}/{Centile(im, .99):F2} cpu={cp.DefaultIfEmpty().Average():F2} gpu={gp.DefaultIfEmpty().Average():F2} (moyenne/99e centile, ms)"); ScreenCapture.CaptureScreenshot(Path.Combine(d, $"mouvement-{passe}{k}.png")); yield return null; j.transform.rotation = Quaternion.Euler(0, 20, 0); yield return new WaitForSecondsRealtime(1); ScreenCapture.CaptureScreenshot(Path.Combine(d, $"vue-{passe}{k}.png")); yield return new WaitForSecondsRealtime(.6f);
        }
        res.AppendLine($"MESURE {(pire <= 16.7 ? "OK" : "ECART")} : 99 % des images en {pire:F2} ms au plus, pour 16,67"); File.WriteAllText(Path.Combine(d, "resume.txt"), res.ToString()); Application.Quit(0);
    }
}
