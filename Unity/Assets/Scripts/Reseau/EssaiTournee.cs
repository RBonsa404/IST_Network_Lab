using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Reseau;
using UnityEngine;

/// Essai automatique : joue tous les niveaux de la salle à la suite, de bout en bout, sans quitter le bâtiment. Lancer avec -tournee <dossier>.
/// Les réglages passent par les consoles ; chaque nouveau lien est branché avec un vrai cordon.
public class EssaiTournee : MonoBehaviour
{
    string d; StreamWriter j; int faux;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Lancer() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-tournee"); if (i < 0) return; var o = new GameObject("EssaiTournee"); DontDestroyOnLoad(o); o.AddComponent<EssaiTournee>().d = a[i + 1]; }
    void V(string n, bool ok, string x = "") { j.WriteLine($"{n} : {x} {(ok ? "OK" : "ECART")}"); j.Flush(); if (!ok) faux++; }
    void Erreur(string m, string p, LogType t) { if (t == LogType.Exception) V("erreur", false, m + " " + p.Split('\n')[0]); }
    IEnumerator Photo(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes($"{d}/{n}.jpg", t.EncodeToJPG(85)); Destroy(t); }
    static List<(Interf, Interf)> Liens(SalleReseau s) { var vus = new HashSet<Interf>(); return s.Partie.monde.etiquettes.Values.SelectMany(a => a.interfaces).Where(i => i.autre != null && vus.Add(i) && vus.Add(i.autre)).Select(i => (i, i.autre)).ToList(); }
    static bool Physique(SalleReseau s, PortRJ45 x, PortRJ45 y) => s.Cordons.Any(c => c && (c.Port(0) == x && c.Port(1) == y || c.Port(0) == y && c.Port(1) == x));
    IEnumerator Brancher(Branchement b, int e, PortRJ45 p) { for (float t = 0; t < 4 && !b.Enclenche(e); t += Time.deltaTime) { float r = Mathf.Max(-.006f, .035f - .03f * Mathf.Max(0, t - .8f)); b.Tenir(e, p.transform.position - p.transform.forward * r, p.transform.rotation, false); yield return null; } b.Lacher(e); }

    IEnumerator Start()
    {
        Directory.CreateDirectory(d); j = new StreamWriter(d + "/tournee.txt"); Application.logMessageReceived += Erreur; Application.runInBackground = true; var garde = Enumerable.Range(0, 40).Select(i => (Prefs.GetInt("niveau_" + i, -1), Prefs.GetInt("points_" + i, -1))).ToArray();
        int premier = 0; var a = Environment.GetCommandLineArgs(); int ia = Array.IndexOf(a, "-seul"); if (ia > 0) premier = int.Parse(a[ia + 1]); Cabine.Directe = false; yield return new WaitForSecondsRealtime(2); int fait = 0; UnityEngine.SceneManagement.Scene scene = default;
        foreach (var n in Programme.Complet.OrderBy(x => x.n).Where(x => SalleReseau.Possible(x.n) && (premier == 0 || x.n == premier)))
        {
            var avant = SalleReseau.Actif; SalleReseau.Entrer(n.n); float t = 0; while ((!SalleReseau.Actif || SalleReseau.Actif.Partie == null || SalleReseau.Actif.Partie.niveau.n != n.n || SalleReseau.Actif.EnTrajet) && t < 90) { t += Time.unscaledDeltaTime; yield return null; }
            var s = SalleReseau.Actif; if (!s || s.Partie == null || s.Partie.niveau.n != n.n) { V($"niveau {n.n}", false, "la salle ne s'ouvre pas"); continue; } var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (!scene.IsValid()) scene = sc; V($"niveau {n.n} ouvert", sc == scene, sc == scene ? $"en {t:F1} s, sans recharger" : "la scène a été rechargée");
            s.AllerDevant(); yield return new WaitForSecondsRealtime(1.2f); yield return Photo($"{n.n:00}-debut"); var p = s.Partie; if (!SolutionsNiveaux.S.TryGetValue(n.n, out var sol)) { V($"niveau {n.n}", false, "pas de solution écrite"); continue; }
            bool juste = true; int poses = 0; for (int k = 0; k < sol.Length && juste; k++)
            {
                if (p.etape > k) continue; try { sol[k](p.monde); } catch (Exception e) { V($"niveau {n.n}, étape {k + 1}", false, e.GetType().Name + " " + e.Message); juste = false; break; }
                foreach (var (x, y) in Liens(s)) { var (px, py) = (s.PortDe(x), s.PortDe(y)); if (!px || !py || Physique(s, px, py)) continue; var c = s.Cordons.FirstOrDefault(q => q && !q.Port(0) && !q.Port(1)); for (float w = 0; !c && w < 5; w += Time.deltaTime) { yield return null; c = s.Cordons.FirstOrDefault(q => q && !q.Port(0) && !q.Port(1)); } if (!c) { V($"niveau {n.n}, cordon", false, "aucun cordon libre"); juste = false; break; } foreach (var port in new[] { px, py }) if (port.Cordon) port.Cordon.Detacher(); /* la main retire d'abord ce qui occupe la prise */ yield return null; yield return Brancher(c, 0, px); yield return Brancher(c, 1, py); poses++; if (!Physique(s, px, py)) { V($"niveau {n.n}, cordon", false, $"{px.name} vers {py.name} ne s'enclenche pas"); juste = false; break; } }
                p.Avancer(35); p.Regarder(); for (float w = 0; p.etape <= k && w < 6; w += Time.deltaTime) { p.Avancer(Time.deltaTime * 10); yield return null; } yield return new WaitForSeconds(.5f); if (p.etape <= k) { V($"niveau {n.n}, étape {k + 1}", false, n.etapes[Math.Min(k, n.etapes.Length - 1)].but); juste = false; } yield return null;
            }
            yield return new WaitForSecondsRealtime(.5f); yield return Photo($"{n.n:00}-fin"); if (juste) { fait++; V($"niveau {n.n} réussi", p.Terminee, $"{n.etapes.Length} étapes, {poses} cordons branchés, {p.Points} points"); }
        }
        for (int i = 0; i < garde.Length; i++) { if (garde[i].Item1 < 0) Prefs.DeleteKey("niveau_" + i); else Prefs.SetInt("niveau_" + i, garde[i].Item1); if (garde[i].Item2 < 0) Prefs.DeleteKey("points_" + i); else Prefs.SetInt("points_" + i, garde[i].Item2); }
        j.WriteLine($"TOURNEE {(faux == 0 ? "OK" : "ECART " + faux)}, {fait} niveaux réussis"); j.Close(); Application.Quit();
    }
}
