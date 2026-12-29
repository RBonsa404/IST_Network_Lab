using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

/// Fait la visite guidée comme un joueur : il suit le repère à pied, regarde, et répond aux questions. « -visite dossier ».
public class EssaiVisite : MonoBehaviour
{
    string d; StreamWriter w; int faux; SalleReseau s; Visite v; Joueur j; Task<List<Vector3>> calcul; List<Vector3> chemin; Vector3 vers; float refait, bloque, pas; Vector3 avant; readonly List<float> images = new();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Lancer() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-visite"); if (i < 0) return; var o = new GameObject("EssaiVisite"); DontDestroyOnLoad(o); o.AddComponent<EssaiVisite>().d = a[i + 1]; }
    void V(string n, bool ok, string t) { if (!ok) faux++; w.WriteLine($"[{Time.realtimeSinceStartup:F0} s] {n} : {t} {(ok ? "OK" : "ECART")}"); w.Flush(); }
    IEnumerator Photo(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes($"{d}/{n}.jpg", t.EncodeToJPG(88)); Destroy(t); }
    static Vector3 Plat(Vector3 p) => new(p.x, 0, p.z);
    IEnumerator Start()
    {
        Directory.CreateDirectory(d); w = new StreamWriter(d + "/essai.txt"); Sauvegarde.Ailleurs = d; Application.runInBackground = true; Application.logMessageReceived += (m, p, t) => { if (t == LogType.Exception) V("erreur", false, m + " " + p.Split('\n')[0]); }; string r = Reseau.Reperes.Verifier(); V("repères et leçons des niveaux", r == "", r == "" ? "complets" : r);
        float g = Time.realtimeSinceStartup; while (!(Ecrans.Actif && Ecrans.Actif.isActiveAndEnabled) && Time.realtimeSinceStartup - g < 60) yield return null; yield return new WaitForSecondsRealtime(3); Cabine.Directe = !Environment.GetCommandLineArgs().Contains("-montee"); yield return Photo("00-accueil"); Visite.Entrer(); while (!SalleReseau.Actif || SalleReseau.Actif.Partie == null) yield return null; s = SalleReseau.Actif; v = s.GetComponent<Visite>(); j = s.joueur; V("visite ouverte", v && s.EnVisite && s.mentor, $"Mentor en {(s.mentor ? s.mentor.transform.position : default):F1}"); yield return new WaitForSecondsRealtime(3); j.bloque = true; s.main.pilote = true; Time.timeScale = 2; string vue = ""; float t0 = Time.time, tStation = Time.time;
        while (!v.Finie && Time.time - t0 < 900)
        {
            images.Add(Time.unscaledDeltaTime * 1000); if (v.Station != vue) { vue = v.Station; tStation = Time.time; bloque = 0; }
            if (!v.Attend) { if (s.vue.Parle && s.vue.AttendQui == null) { yield return new WaitForSeconds(1.2f); yield return Photo(vue); while (s.vue.Parle && s.vue.AttendQui == null) { s.vue.Suivante(); yield return null; yield return null; } } else if (s.vue.AttendQui != null) Marcher(s.mentor.tete.position, 1.8f); yield return null; continue; }
            if (vue is "ment_v25" or "ment_v26" or "ment_v27") { string bon = vue == "ment_v25" ? "Switch_" : vue == "ment_v26" ? "Routeur_" : "Panneau_"; if (vue == "ment_v25" && Time.time - tStation < 6) bon = "Onduleur_"; var ba = Physics.OverlapSphere(j.transform.position + Vector3.up, 2.2f).Select(c => c.transform).SelectMany(Parents).Where(t => t.name.StartsWith("U") && t.name.Contains(bon) && t.parent.name.StartsWith("Baie_") && t.parent.Cast<Transform>().Any(x => x.name.Contains("Routeur_"))).OrderBy(t => (Plat(t.position) - Plat(j.transform.position)).sqrMagnitude).FirstOrDefault(); if (ba) { var fa = Guide.Face(ba, "", ba.parent, 1.1f).Value; Marcher(fa.Sol, .4f, fa.p); } }
            else if (s.vise() is { } c) { if (c.ici is { } ou) Marcher(ou, .4f, c.p); else Marcher(c.p, vue is "ment_v22" or "ment_v23" ? 5 : c.p.y - j.transform.position.y > 2 ? 1.6f : 1.25f); }
            if (Time.time - tStation > 70) { V("station " + vue, false, $"pas atteinte, joueur en {j.transform.position:F1}, repère {s.vise()?.nom} en {s.vise()?.p:F1}"); yield return Photo("bloque-" + vue); if (s.vise() is { } q) { var ici = q.ici is { } la ? la : Accompagnateur.Place(q.p, (Plat(j.transform.position) - Plat(q.p)).normalized, 1.1f, .2f, 3.61f); var cc = j.GetComponent<CharacterController>(); cc.enabled = false; j.transform.position = ici; cc.enabled = true; } tStation = Time.time; }
            yield return null;
        }
        V("visite complète", v.Finie, $"arrivée à {v.Station} en {(Time.time - t0) / 60:F1} min de jeu, paroles passées"); V("questions", v.Questions == 3, $"{v.Questions} réponses"); V("matériel trouvé", v.Manque.Count == 0, v.Manque.Count == 0 ? "tout" : string.Join(", ", v.Manque)); Time.timeScale = 0; yield return new WaitForSecondsRealtime(.5f); yield return Photo("99-fin"); var l = images.OrderBy(x => x).ToArray(); V("fluidité", l[(int)(l.Length * .99f)] < 25, $"médiane {l[l.Length / 2]:F1} ms, 99 % sous {l[(int)(l.Length * .99f)]:F1} ms, pire {l[^1]:F0} ms, sur {l.Length} images"); w.WriteLine("VISITE " + (faux == 0 ? "OK" : "ECART " + faux)); w.Close(); Application.Quit();
    }
    static IEnumerable<Transform> Parents(Transform t) { for (; t; t = t.parent) yield return t; }
    void Regarder(Vector3 p) { Tourner(p); j.Avancer(Vector2.zero, false, false, Time.deltaTime); }
    void Tourner(Vector3 p) { var o = s.main.oeil.transform.position; var q = Quaternion.LookRotation(p - o).eulerAngles; var e = s.main.oeil.transform.eulerAngles; j.Regarder(Mathf.MoveTowardsAngle(e.y, q.y, 260 * Time.deltaTime), Mathf.Clamp(Mathf.MoveTowardsAngle(Mathf.DeltaAngle(0, e.x), Mathf.DeltaAngle(0, q.x), 200 * Time.deltaTime), -80, 80)); }
    /// Suit le chemin du plan jusqu'à être assez près, puis lève les yeux vers l'objet.
    void Marcher(Vector3 but, float pres, Vector3? voir = null)
    {
        var ici = j.transform.position; if (Vector3.Distance(Plat(ici), Plat(but)) < pres) { chemin = null; Regarder(voir ?? but); return; }
        if (calcul != null && calcul.IsCompleted) { chemin = calcul.Result; calcul = null; } if (calcul == null && Time.time > refait) { refait = Time.time + 1.2f; calcul = Plan.A.Chemin(ici, but); } if (chemin == null || chemin.Count == 0) { Regarder(voir ?? but); return; }
        while (chemin.Count > 1 && Vector3.Distance(Plat(chemin[0]), Plat(ici)) < .16f) chemin.RemoveAt(0); var c = chemin[0]; if (chemin.Count == 1 && Vector3.Distance(Plat(c), Plat(ici)) < .3f) { Regarder(voir ?? but); return; }
        foreach (var p in FindObjectsByType<PorteBattante>(FindObjectsSortMode.None)) if (Vector3.Distance(Plat(p.transform.position), Plat(ici)) < 1.9f && !p.transform.parent.name.StartsWith("Baie_") && !p.name.StartsWith("Baie_")) for (int i = 0; i < p.vantaux.Length; i++) if (p.Angle(i) < 88) p.Pousser(i, 26);
        Tourner(new(c.x, s.main.oeil.transform.position.y - .1f, c.z)); var f = Quaternion.Euler(0, -j.transform.eulerAngles.y, 0) * Plat(c - ici).normalized; var dir = new Vector2(f.x, f.z); if (Vector3.Distance(ici, avant) < .25f * Time.deltaTime) bloque += Time.deltaTime; else bloque = Mathf.Max(0, bloque - Time.deltaTime * .5f); avant = ici; if (bloque > .4f) dir += new Vector2(Mathf.Sin(Time.time * 1.3f) > 0 ? 1 : -1, -.5f); /* coincé : un pas de côté */ j.Avancer(dir, false, false, Time.deltaTime);
    }
}
