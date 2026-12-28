using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

/// Essai des gestes dans l'exécutable, par les mêmes commandes que le joueur. Lancé par l'argument -essai dossier.
public class EssaiClub : MonoBehaviour
{
    Joueur j; Main m; string d; readonly StringBuilder res = new(); bool ok = true; int photo;
    void V(string n, bool v, string s) { ok &= v; res.AppendLine($"{n} : {s} {(v ? "OK" : "ECART")}"); File.WriteAllText(Path.Combine(d, "essai.txt"), res.ToString()); }
    IEnumerator Photo(string n) { if (Application.isBatchMode) yield break; yield return new WaitForSecondsRealtime(.8f); ScreenCapture.CaptureScreenshot(Path.Combine(d, $"{++photo:00}-{n}.png")); yield return new WaitForSecondsRealtime(.4f); }
    static void Finir(int code)
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(code);
#else
        Application.Quit(code);
#endif
    }
    static float Etirement(CableSouple c) { float l = 0; for (int i = 1; i < c.Points.Length; i++) l += Vector3.Distance(c.Points[i - 1], c.Points[i]); return l / c.longueur - 1; }
    static string Chemin(CableSouple c, Transform baie)
    {
        var s = new StringBuilder("    tracé (mm, repère du coffret) :"); for (int i = 0; i < c.Points.Length; i += 6) { var q = baie.InverseTransformPoint(c.Points[i]) * 1000; s.Append($" {q.x:F0}/{q.y:F0}/{q.z:F0}"); }
        var n = new System.Collections.Generic.Dictionary<string, int>(); for (int i = 4; i < c.Points.Length - 4; i++) foreach (var x in Physics.OverlapSphere(c.Points[i], .005f)) if (!x.transform.IsChildOf(c.transform)) { var k = x.transform.parent ? x.transform.parent.name + "/" + x.name : x.name; n.TryGetValue(k, out int deja); n[k] = deja + 1; } return s + "\n    touche : " + string.Join(", ", n.Select(x => $"{x.Key} ×{x.Value}"));
    }
    void Voir(Vector3 cible, Vector3 depuis) { j.transform.position = depuis - Vector3.up * 1.62f; j.tete.position = depuis; j.tete.rotation = Quaternion.LookRotation(cible - depuis); }
    IEnumerator Clic() { m.cmd.clic = m.cmd.garde = true; yield return null; m.cmd = default; yield return null; }
    IEnumerator Poser() { m.cmd.tab = m.DemiBranche; m.cmd.clic = !m.cmd.tab; yield return null; m.cmd = default; yield return null; }
    IEnumerator Tenir(Func<bool> fin, float max) { m.cmd = new Main.Commande { clic = true, garde = true }; yield return null; m.cmd.clic = false; float t = 0; while (!fin() && (t += Time.deltaTime) < max) yield return null; m.cmd = default; yield return null; }

    IEnumerator Start()
    {
        var a = Environment.GetCommandLineArgs(); int ia = Array.IndexOf(a, "-essai"); d = ia >= 0 ? a[ia + 1] : Environment.GetEnvironmentVariable("ESSAI_DIR"); if (string.IsNullOrEmpty(d)) yield break; Directory.CreateDirectory(d); Application.runInBackground = true; Application.logMessageReceived += (s, p, t) => { if (t != LogType.Exception) return; if (Application.isEditor && !p.Contains("Assets/Scripts")) { res.AppendLine("  exception de l'éditeur, ignorée : " + s.Split('\n')[0] + " / " + p.Split('\n')[0]); return; } V("erreur", false, s + p); Finir(4); }; j = GetComponent<Joueur>(); m = GetComponent<Main>(); var cc = GetComponent<CharacterController>(); yield return new WaitForSecondsRealtime(3);
        // marche : 2 s tout droit, puis contre un mur
        j.bloque = true; Joueur.Capturer(false); var p0 = transform.position; j.Regarder(90, 0); for (float t = 0; t < 1; t += Time.deltaTime) { j.Avancer(Vector2.up, false, false, Time.deltaTime); yield return null; } float dist = Vector3.Distance(p0, transform.position); V("marche", dist is > .8f and < 1.6f && Mathf.Abs(transform.position.y) < .05f, $"{dist:F2} m en 1 s, pieds à {transform.position.y * 1000:F0} mm");
        cc.enabled = false; transform.position = new Vector3(9.6f, .02f, -2.6f); cc.enabled = true; j.Regarder(180, 0); for (float t = 0; t < 3; t += Time.deltaTime) { j.Avancer(Vector2.up, true, false, Time.deltaTime); yield return null; } V("murs", transform.position.z is > -4.0f and < -3.5f, $"arrêté à z = {transform.position.z:F2}"); cc.enabled = false; m.pilote = true;
        var pc = FindFirstObjectByType<PorteCoffret>(); var baie = pc.transform; Vector3 av = baie.forward; Vector3 B(float x, float y, float z) => baie.TransformPoint(x, y, z); Vector3 poignee = Centre(pc.porte);
        Voir(poignee, poignee + av * .9f); yield return null; yield return null; string g0 = m.Geste; if (pc.verrouillee) yield return Clic(); yield return null; yield return null; V("clé du coffret", !pc.verrouillee, $"« {g0} »");
        yield return Tenir(() => { if (pc.Angle < 80) { var c = Centre(pc.porte); Voir(c, B(0, .45f, 1.35f)); } return pc.Angle > 110; }, 6); V("porte du coffret", pc.Angle > 60, $"ouverte à {pc.Angle:F0}°"); Voir(B(0, .3f, .1f), B(0, .4f, 1.25f)); yield return Photo("baie ouverte");
        var r = FindFirstObjectByType<ReseauClub>(); r.acceleration = 20; foreach (var u in FindObjectsByType<UniteCentrale>(FindObjectsSortMode.None)) u.Alimenter(true); var bp = FindObjectsByType<BandeauPrises>(FindObjectsSortMode.None).OrderBy(x => Vector3.Distance(x.transform.position, baie.position)).First();
        if (!bp.ferme) { var c = Centre(bp.touche); Voir(c, c + av * .6f); yield return null; yield return null; yield return Clic(); } V("interrupteur du bandeau", bp.ferme, "allumé");
        // fiche du switch
        var f = r.ficheSwitch; Voir(f.position, f.position + av * .55f + Vector3.up * .45f); yield return null; yield return null; g0 = m.Vise; yield return Clic(); V("prise en main de la fiche", m.Occupee, $"« {g0} »");
        var libre = FindObjectsByType<PriseSecteur>(FindObjectsSortMode.None).Where(x => !x.Fiche && x.bandeau == bp).OrderBy(x => Vector3.Distance(x.transform.position, f.position)).First(); Voir(libre.transform.position, libre.transform.position - libre.transform.forward * .65f + Vector3.up * .1f); yield return new WaitForSecondsRealtime(.6f); yield return Tenir(() => libre.Fiche, 5); V("switch branché", libre.Fiche == f && r.Alimente, $"{libre.name}, phase {r.Etat}"); Voir(B(0, .5f, .3f), B(0, .5f, 1f)); yield return Photo("démarrage"); float t1 = 0; while (r.Etat != ReseauClub.Phase.Pret && (t1 += Time.deltaTime) < 40) yield return null; V("démarrage du switch", r.Etat == ReseauClub.Phase.Pret && r.Actifs == 0, $"prêt, {r.Actifs} port actif avant brassage");
        yield return Cordon("Bleu_0m5_08", 0, true); yield return Cordon("Bleu_1m_coupe", 1, false); yield return Cordon("Croise_rouge", 2, true); yield return Refaire(6); Voir(B(0, .5f, .35f), B(0, .5f, .95f)); yield return Photo("brassage"); Voir(B(-.05f, .5f, .35f), B(-.02f, .53f, .72f)); yield return Photo("voyants");
        res.AppendLine("ESSAI " + (ok ? "OK" : "ECART")); File.WriteAllText(Path.Combine(d, "essai.txt"), res.ToString()); Finir(ok ? 0 : 3);

        // débranche et rebranche le croisé par des chemins au hasard ; l'étirement est relevé à chaque image
        IEnumerator Refaire(int fois)
        {
            var b = FindObjectsByType<Branchement>(FindObjectsSortMode.None).First(x => x.name == "Croise_rouge"); var c = b.GetComponent<CableSouple>(); var al = new System.Random(int.TryParse(System.Environment.GetEnvironmentVariable("ESSAI_GRAINE"), out int gr) ? gr : 5); float Al(float x, float y) => x + (y - x) * (float)al.NextDouble(); int bons = 0, premiers = 0, dits = 0; float pire = 0, tendu = 0;
            for (int k = 0; k < fois; k++)
            {
                for (int e = 0; e < 2; e++)
                {
                    var bt = e == 0 ? c.boutA : c.boutB; Voir(bt.TransformPoint(0, .003f, -.02f), bt.position + av * .5f + Vector3.up * .05f); yield return null; yield return null; yield return Clic(); if (!m.Occupee) { res.AppendLine($"  tour {k + 1} : bout {e} non saisi, visé {m.Vise}"); m.Saisir(b, e); }
                    float t = 0; while (b.Port(e) && (t += Time.deltaTime) < 3) yield return null; yield return new WaitForSecondsRealtime(.4f); for (int q = 0; q < 2; q++) { var o = B(Al(-.45f, .35f), Al(.15f, .7f), Al(.75f, 1.3f)); Voir(o - av * .5f, o); t = 0; while ((t += Time.deltaTime) < .5f) { float x = Etirement(c); pire = Mathf.Max(pire, x); if (x > .02f) { tendu += Time.deltaTime; if (x > .05f && dits++ < 1) res.AppendLine($"  tour {k + 1}, bout {e} : {x * 100:F1} % vers {bt.position:F2}\n" + Chemin(c, baie)); } yield return null; } }
                    var but = e == 0 ? r.panneau[2] : r.ports[2]; Voir(but.transform.position, but.transform.position + av * .55f + Vector3.up * .05f); t = 0; while ((t += Time.deltaTime) < .8f) { pire = Mathf.Max(pire, Etirement(c)); yield return null; } yield return Tenir(() => b.Enclenche(e), 5);
                    if (b.Enclenche(e)) premiers++; else { if (m.Occupee) { Voir(B(0, .3f, 1.6f), B(0, .3f, 1.1f)); yield return new WaitForSecondsRealtime(.5f); yield return Poser(); } yield return new WaitForSecondsRealtime(.5f); Voir(bt.position, bt.position + av * .5f + Vector3.up * .1f); yield return null; m.Saisir(b, e); Voir(B(0, .5f, .9f), B(0, .55f, 1.4f)); yield return new WaitForSecondsRealtime(.7f); Voir(but.transform.position, but.transform.position + av * .55f + Vector3.up * .05f); yield return new WaitForSecondsRealtime(.7f); yield return Tenir(() => b.Enclenche(e), 5); } // un joueur pose, reprend et recommence
                    if (b.Port(e) == but && b.Enclenche(e)) bons++; else { res.AppendLine($"  tour {k + 1} : bout {e} raté, étirement {Etirement(c) * 100:F1} %, fiche à {but.transform.InverseTransformPoint(bt.position) * 1000:F0} mm, visé {m.Vise}\n" + Chemin(c, baie)); if (!b.Port(e)) { if (m.Occupee) { Voir(B(0, .3f, 1.6f), B(0, .3f, 1.1f)); yield return null; yield return null; yield return Poser(); } } }
                    if (m.Occupee) { Voir(B(0, .3f, 1.6f), B(0, .3f, 1.1f)); yield return null; yield return null; yield return Poser(); }
                }
            }
            {   // s'éloigner avec un bout encore branché : la main lâche, le cordon reste entier
                int r0 = CableSouple.Reprises; float mx = 0, t = 0; Voir(c.boutB.TransformPoint(0, .003f, -.02f), c.boutB.position + av * .5f + Vector3.up * .05f); yield return null; yield return null; yield return Clic(); while (b.Port(1) && (t += Time.deltaTime) < 3) yield return null; Voir(B(0, .4f, 3.6f), B(0, .4f, 2.8f)); t = 0; while ((t += Time.deltaTime) < 2) { mx = Mathf.Max(mx, Etirement(c)); yield return null; }
                V("s'éloigner cordon branché", !m.Occupee && b.Port(0) && mx < .03f && CableSouple.Reprises == r0, $"lâché {!m.Occupee}, autre bout {(b.Port(0) ? "branché" : "libre")}, fiche à {Vector3.Distance(c.boutB.position, B(0, .4f, 3)):F2} m, visé {m.Vise}, étirement {mx * 100:F1} %, {CableSouple.Reprises - r0} reprises"); if (m.Occupee) yield return Poser();
            }
            yield return new WaitForSecondsRealtime(2); int dedans = 0; string ou = ""; foreach (var x in new[] { "Bleu_0m5_08", "Bleu_1m_coupe", "Croise_rouge" }) { var cc = FindObjectsByType<CableSouple>(FindObjectsSortMode.None).First(y => y.name == x); for (int i = 3; i < cc.Points.Length - 3; i++) foreach (var y in Physics.OverlapSphere(cc.Points[i], .001f)) if (y is BoxCollider && !y.GetComponentInParent<CableSouple>()) { dedans++; ou += $" {x}:{i}:{y.name}"; } }
            V("au repos, câbles hors de la matière", dedans == 0, $"{dedans} points{(ou.Length > 300 ? ou.Substring(0, 300) : ou)}"); res.AppendLine($"  pas refaits sans les tôles : {CableSouple.Traversees}");
            V("débrancher et rebrancher", bons == 2 * fois, $"{bons} sur {2 * fois}, dont {premiers} du premier coup"); V("cordon jamais étiré", pire < .05f && tendu < .2f && CableSouple.Reprises == 0, $"au plus {pire * 100:F1} %, {tendu:F2} s au-delà de 2 %, {CableSouple.Reprises} reprises");
        }

        IEnumerator Cordon(string nom, int i, bool attendu)
        {
            var b = FindObjectsByType<Branchement>(FindObjectsSortMode.None).First(x => x.name == nom); var c = b.GetComponent<CableSouple>(); var x0 = c.boutA.position; if (m.Occupee) { Voir(B(0, .3f, 1.6f), B(0, .3f, 1.1f)); yield return null; yield return null; yield return Poser(); yield return new WaitForSecondsRealtime(.5f); } Voir(x0, x0 + Vector3.up * .9f + av * .15f); yield return null; m.Saisir(b, 0); int rep = CableSouple.Reprises; yield return null; Voir(B(0, .5f, .9f), B(0, .6f, 1.6f)); yield return new WaitForSecondsRealtime(.8f); Voir(r.panneau[i].transform.position, r.panneau[i].transform.position + av * .55f + Vector3.up * .05f); yield return new WaitForSecondsRealtime(.7f);
            yield return Tenir(() => b.Enclenche(0), 6); V($"{nom}, panneau", b.Port(0) == r.panneau[i] && b.Enclenche(0), b.Port(0) ? b.Port(0).name : "non branché"); if (!m.Occupee) m.Saisir(b, 1); res.AppendLine($"  après le panneau : étirement {Etirement(c) * 100:F1} %"); Voir(r.ports[i].transform.position, r.ports[i].transform.position + av * .55f + Vector3.up * .05f); yield return new WaitForSecondsRealtime(.7f); yield return Tenir(() => b.Enclenche(1), 4); if (!b.Enclenche(1)) res.AppendLine(Chemin(c, baie)); V($"{nom}, switch", b.Port(1) == r.ports[i] && b.Enclenche(1), b.Port(1) ? b.Port(1).name : "non branché");
            { var q = r.ports[i].transform.InverseTransformPoint(c.boutB.position) * 1000; V($"{nom}, câble", Mathf.Abs(Etirement(c)) < .02f && CableSouple.Reprises == rep, $"étirement {Etirement(c) * 100:F1} %, {CableSouple.Reprises} reprises, fiche à {q:F1} mm du fond, visé {m.Vise}"); }
            yield return new WaitForSecondsRealtime(.3f); var avant = r.EtatPort(i + 1); yield return new WaitForSecondsRealtime(2); var apres = r.EtatPort(i + 1); V($"{nom}, lien", attendu ? avant == ReseauClub.Lien.Attente && apres == ReseauClub.Lien.Actif : apres == ReseauClub.Lien.Aucun, $"{avant} puis {apres}, {r.Debit(i + 1)} Mb/s");
        }
    }
    static Vector3 Centre(Transform t) { var c = t.GetComponentsInChildren<Collider>(); if (c.Length == 0) { var r = t.GetComponentsInChildren<Renderer>(); var q = r[0].bounds; foreach (var x in r) q.Encapsulate(x.bounds); return q.center; } var b = c[0].bounds; foreach (var x in c) b.Encapsulate(x.bounds); return b.center; }
}
