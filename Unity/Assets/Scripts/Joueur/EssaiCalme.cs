using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

/// Le câble reste-t-il calme dans la main ? Pris au bac, promené, arrêté, tête tournée. Lancé par -calme dossier, ou CALME_DIR dans l'éditeur.
[DefaultExecutionOrder(200)]
public class EssaiCalme : MonoBehaviour
{
    Joueur j; Main m; CableSouple c; string d; readonly StringBuilder res = new(); bool suit; readonly List<float> vite = new(), zig = new(), saut = new(); Vector3[] avant; Vector3 dv0; float tFixe;
    void Voir(Vector3 pieds, float lacet, float tangage) { j.transform.position = pieds; j.tete.position = pieds + Vector3.up * 1.62f; j.tete.rotation = Quaternion.Euler(tangage, lacet, 0); }
    /// Vitesse propre des points (hors déplacement de la fiche tenue) et zigzag : plis alternés d'un tronçon au suivant, en degrés.
    void FixedUpdate()
    {
        if (!suit || !c) return; var p = c.Points; if (avant == null || avant.Length != p.Length) { avant = p.ToArray().Select(x => (Vector3)x).ToArray(); return; } int e = m.BoutTenu, N = p.Length; Vector3 tenu = (Vector3)p[e == 0 ? 0 : N - 1] - avant[e == 0 ? 0 : N - 1]; float s = 0, z = 0; for (int i = 0; i < N; i++) s = Mathf.Max(s, ((Vector3)p[i] - avant[i] - tenu).magnitude / Time.fixedDeltaTime);
        for (int i = 2; i < N - 2; i++) { Vector3 a = (Vector3)(p[i] - p[i - 1]), b = (Vector3)(p[i + 1] - p[i]), q = (Vector3)(p[i + 2] - p[i + 1]); Vector3 k1 = Vector3.Cross(a.normalized, b.normalized), k2 = Vector3.Cross(b.normalized, q.normalized); if (Vector3.Dot(k1, k2) < 0) z = Mathf.Max(z, Mathf.Min(k1.magnitude, k2.magnitude) * Mathf.Rad2Deg); } vite.Add(s); zig.Add(z); for (int i = 0; i < N; i++) avant[i] = p[i];
    }
    /// Plis signés du câble tenu, maillon par maillon depuis la main, en degrés, et ce qu'il touche.
    void Plis()
    {
        var p = c.Points; int e = m.BoutTenu, N = p.Length; Vector3 P(int i) => p[e == 0 ? i : N - 1 - i]; var s = new StringBuilder("  plis :"); Vector3 r = Vector3.zero;
        for (int i = 1; i < Mathf.Min(N - 1, 60); i++) { Vector3 k = Vector3.Cross((P(i) - P(i - 1)).normalized, (P(i + 1) - P(i)).normalized); if (r == Vector3.zero || k.magnitude > .1f) r = r == Vector3.zero ? k : r; s.Append($" {k.magnitude * Mathf.Rad2Deg * Mathf.Sign(Vector3.Dot(k, r)):F0}"); }
        var t = (m.BoutTenu == 0 ? c.boutA : c.boutB); s.Append($"\n  fiche {t.position:F2} avant {t.forward:F2} ; milieu {P(N / 2):F2} ; bout {P(N - 1):F2} ; touche"); var n = new HashSet<string>(); for (int i = 3; i < N - 3; i++) foreach (var x in Physics.OverlapSphere(P(i), .006f)) if (!x.GetComponentInParent<CableSouple>()) n.Add(x.name); s.Append(" " + string.Join(", ", n)); res.AppendLine(s.ToString());
    }
    Vector3 fv; void LateUpdate() { if (!suit || !c) return; if (m.BoutTenu < 0) return; var x = m.oeil.transform.InverseTransformPoint((m.BoutTenu == 0 ? c.boutA : c.boutB).position); if (fv != Vector3.zero) saut.Add((x - fv).magnitude * 1000); fv = x; }
    int ecarts; void Exiger(string n, bool bon) { if (!bon) { ecarts++; res.AppendLine("  ECART " + n); } }
    /// À l'œil : main immobile, le câble ne doit plus bouger ni zigzaguer, et la fiche doit rester collée à la main.
    void Juger(bool repos) { Exiger("zigzag", Q(zig, .95f) < 3); if (repos) Exiger("câble agité", Q(vite, .95f) < .03f); else Exiger("fiche qui saute", Q(saut, .95f) < 1.5f); }
    void Vider() { vite.Clear(); zig.Clear(); saut.Clear(); fv = Vector3.zero; avant = null; if (c) c.retard = 0; }
    static float Q(List<float> l, float f) { if (l.Count == 0) return -1; var s = l.OrderBy(x => x).ToList(); return s[(int)((s.Count - 1) * f)]; }
    void Dire(string n) { res.AppendLine($"{n} : vitesse propre médiane {Q(vite, .5f) * 100:F1} cm/s, 95 % {Q(vite, .95f) * 100:F1} ; zigzag 95 % {Q(zig, .95f):F2}° ; saut de la fiche à l'image 95 % {Q(saut, .95f):F2} mm ({saut.Count} images) ; retard rattrapé {c.retard * 100:F1} cm"); File.WriteAllText(Path.Combine(d, "calme.txt"), res.ToString()); }
    IEnumerator Bouge(float duree, Func<float, (Vector3, float, float)> f) { var r = GetComponent<RegardEssai>(); if (!r) r = gameObject.AddComponent<RegardEssai>(); float t = 0; r.agir = () => { var (a, b, g) = f(Mathf.Min(1, t / duree)); Voir(a, b, g); t += Time.deltaTime; }; while (t < duree) yield return null; r.agir = null; }
    float calmeA; IEnumerator Calmer(float max) { calmeA = -1; float t = 0, bas = 0; while (t < max) { t += Time.deltaTime; if (vite.Count > 0 && vite[^1] < .03f) { bas += Time.deltaTime; if (bas > .25f && calmeA < 0) calmeA = t - bas; } else { bas = 0; calmeA = -1; } yield return null; } }

    /// Accroupi puis debout, sans toucher aux touches de marche : le corps ne doit pas reculer, même avec une fiche en main.
    IEnumerator Relever(string nom, Vector3 pieds, bool corrige)
    {
        var b = FindObjectsByType<Branchement>(FindObjectsSortMode.None).First(x => x.name == nom); c = b.GetComponent<CableSouple>(); var cc = GetComponent<CharacterController>(); var r = GetComponent<RegardEssai>(); if (!r) r = gameObject.AddComponent<RegardEssai>();
        var fiches = c.boutA.GetComponentsInChildren<Collider>().Concat(c.boutB.GetComponentsInChildren<Collider>()).ToArray(); foreach (var q in fiches) q.excludeLayers = corrige ? 1 << Joueur.Couche : 0;
        cc.enabled = false; j.transform.position = pieds; cc.enabled = true; float tangage = 60, t = 0, pire = 0; bool bas = false; Vector3 dep = pieds; r.agir = () => { j.Regarder(90, tangage); j.Avancer(Vector2.zero, false, bas, Time.deltaTime); };
        yield return new WaitForSeconds(.5f); m.Saisir(b, 0); yield return new WaitForSeconds(.5f); dep = j.transform.position;
        for (int k = 0; k < 4; k++) { bas = k % 2 == 0; for (t = 0; t < 1.2f; t += Time.deltaTime) { tangage = Mathf.PingPong(t * 60, 45) + 40; var e = j.transform.position - dep; e.y = 0; pire = Mathf.Max(pire, e.magnitude); yield return null; } }
        r.agir = null; cc.enabled = false; m.cmd.clic = true; yield return null; m.cmd = default; foreach (var q in fiches) q.excludeLayers = 1 << Joueur.Couche; yield return new WaitForSeconds(.2f);
        res.AppendLine($"relever, {nom}, {(corrige ? "corrigé" : "comme avant")} : corps déplacé de {pire * 100:F1} cm"); if (corrige) Exiger("le corps glisse en se relevant", pire < .01f); File.WriteAllText(Path.Combine(d, "calme.txt"), res.ToString());
    }

    IEnumerator Start()
    {
        var a = Environment.GetCommandLineArgs(); int ia = Array.IndexOf(a, "-calme"); d = ia >= 0 ? a[ia + 1] : Environment.GetEnvironmentVariable("CALME_DIR"); if (string.IsNullOrEmpty(d)) yield break; Directory.CreateDirectory(d); File.Delete(Path.Combine(d, "calme.txt")); Application.runInBackground = true; if (Application.isEditor) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = 150; }
        j = GetComponent<Joueur>(); m = GetComponent<Main>(); yield return new WaitForSecondsRealtime(2); GetComponent<CharacterController>().enabled = false; j.bloque = true; m.pilote = true; Joueur.Capturer(false); Vector3 P(float x, float y) => new(x - 13, 0, 5 - y);
        foreach (var nom in new[] { "Bleu_1m_01", "Croise_rouge" }) foreach (var ok in new[] { false, true }) yield return Relever(nom, P(21.0f, 7.5f), ok);
        foreach (var nom in new[] { "Bleu_0m5_01", "Bleu_1m_01", "Bleu_2m_01", "Croise_rouge" })
        {
            var b = FindObjectsByType<Branchement>(FindObjectsSortMode.None).First(x => x.name == nom); c = b.GetComponent<CableSouple>(); if (int.TryParse(System.Environment.GetEnvironmentVariable("CALME_IPS"), out int ips)) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = ips; } /* petite machine imitée */ Voir(P(21.6f, 7.5f), 90, 45); yield return null; suit = false; m.Saisir(b, 0); yield return new WaitForSeconds(.2f); Vider(); suit = true;
            yield return Bouge(1, u => (P(21.6f + .5f * u, 7.5f), 90, 45 - 35 * u)); Dire(nom + ", sorti du bac"); Vider(); yield return Calmer(4); Exiger("trop long à se calmer", calmeA >= 0 && calmeA < 3.5f); res.AppendLine($"  calme après {(calmeA < 0 ? "plus de 4" : calmeA.ToString("F1"))} s"); Vider(); yield return new WaitForSeconds(1); Dire(nom + ", main immobile"); Juger(true); Plis();
            Vider(); yield return Bouge(1.4f, u => (P(22.1f + 1.0f * Mathf.SmoothStep(0, 1, u), 7.5f), 90, 10)); Dire(nom + ", en marchant"); Juger(false); Vider(); yield return Calmer(4); Exiger("trop long à se calmer", calmeA >= 0 && calmeA < 3.5f); res.AppendLine($"  calme après {(calmeA < 0 ? "plus de 4" : calmeA.ToString("F1"))} s");
            Vider(); yield return Bouge(.4f, u => (P(23.1f, 7.5f), 90 - 90 * u, 10)); Dire(nom + ", tête tournée"); Juger(false); Vider(); yield return Calmer(4); Exiger("trop long à se calmer", calmeA >= 0 && calmeA < 3.5f); res.AppendLine($"  calme après {(calmeA < 0 ? "plus de 4" : calmeA.ToString("F1"))} s"); suit = false; m.cmd.clic = true; yield return null; m.cmd = default; yield return new WaitForSeconds(.3f);
        }
        res.AppendLine(ecarts == 0 ? "CALME OK" : $"CALME : {ecarts} écarts"); File.WriteAllText(Path.Combine(d, "calme.txt"), res.ToString());
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#else
        Application.Quit(0);
#endif
    }
}

/// Déplace le regard de l'essai au même moment que le joueur : avant la main.
[DefaultExecutionOrder(-50)]
public class RegardEssai : MonoBehaviour { public Action agir; void Update() => agir?.Invoke(); }
