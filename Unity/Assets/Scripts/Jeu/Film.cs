using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Reseau;
using UnityEngine;
using UnityEngine.SceneManagement;
#if !CLUB_LEGER
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
#endif

/// Tournage du spot, image par image : -film <dossier> -scenario <fichier> [-plan nom] [-ips 60]. Chaque plan est un petit texte : une scène, une heure, des positions de caméra, des gestes.
/// Le temps du jeu avance d'une image à la fois : la vidéo est fluide même si une image met longtemps à se calculer.
public class Film : MonoBehaviour
{
    public static bool En { get; private set; } public static float Dt => En ? Time.deltaTime : Time.unscaledDeltaTime;
    string d, seul; int ips = 60; StreamWriter j; Camera cam; Prologue h; Joueur jo; Transform ancreFixe; float tremble; readonly List<Coroutine> encours = new(); readonly Dictionary<string, Transform> trouves = new();
    class Cle { public float t; public string ancre; public Vector3 p, v; public float champ, foyer; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Avant() => En = Environment.GetCommandLineArgs().Contains("-film");
    static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Lancer() { if (!En) return; var o = new GameObject("Film"); DontDestroyOnLoad(o); var f = o.AddComponent<Film>(); f.d = Arg("-film"); f.seul = Arg("-plan"); if (Arg("-ips") is { } n) f.ips = int.Parse(n); }
    static float N(string s) => float.Parse(s, CultureInfo.InvariantCulture); static Vector3 V3(string[] m, int i) => new(N(m[i]), N(m[i + 1]), N(m[i + 2]));
    void Dire(string t) { j.WriteLine(t); j.Flush(); }

    IEnumerator Start()
    {
        Directory.CreateDirectory(d); j = new StreamWriter(d + "/film.txt"); Application.logMessageReceived += (s, p, t) => { if (t == LogType.Exception) Dire("erreur : " + s + " " + p.Split('\n')[0] + " ECART"); }; Application.runInBackground = true; Cabine.Directe = true; yield return new WaitForSecondsRealtime(1);
        List<string> plan = null; var plans = new List<List<string>>(); foreach (var l in File.ReadAllLines(Arg("-scenario"))) { var x = l.Trim(); if (x == "" || x[0] == '#') continue; if (x.StartsWith("plan ")) plans.Add(plan = new()); plan?.Add(x); }
        foreach (var p in plans) { var nom = p[0].Split(' ')[1]; if (seul != null && !seul.Split(',').Contains(nom)) continue; yield return Tourner(nom, N(p[0].Split(' ')[2]), p.Skip(1).ToList()); } Dire("FILM FINI"); j.Close(); Application.Quit();
    }

    IEnumerator Tourner(string nom, float duree, List<string> l)
    {
        Time.captureFramerate = 0; Time.timeScale = 1; var cles = new List<Cle>(); var gestes = new List<(float t, string[] m)>(); string ancre = "monde"; tremble = 0; trouves.Clear(); ancreFixe = null; float attente = 1.5f;
        foreach (var x in l)
        {
            var m = x.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            switch (m[0])
            {
                case "ouverture": Lancement.Filmer = null; yield return SceneManager.LoadSceneAsync("Lancement"); yield return new WaitForSecondsRealtime(1); cam = null; break;
                case "accueil": Ecrans.PourFilm = true; Lancement.Filmer = null; SalleReseau.Demande = 0; Sauvegarde.EnCours = null; yield return SceneManager.LoadSceneAsync("Club"); yield return new WaitForSecondsRealtime(3); cam = null; break;
                case "scene": Ecrans.PourFilm = false; Lancement.Filmer = null; SalleReseau.Demande = m.Length > 2 ? int.Parse(m[2]) : 0; Sauvegarde.EnCours = null; yield return SceneManager.LoadSceneAsync(m[1]); yield return new WaitForSecondsRealtime(2.5f); h = FindAnyObjectByType<Prologue>(); jo = FindAnyObjectByType<Joueur>(); if (h) { h.vue.Commencer(0, "Awa"); yield return new WaitForSecondsRealtime(.6f); h.StopAllCoroutines(); foreach (var ac in FindObjectsByType<Accompagnateur>(FindObjectsSortMode.None)) ac.enabled = false; /* le tournage mène les personnages, l'histoire ne les retient plus */ } cam = jo.GetComponent<Main>().oeil; if (Arg("-cadre") is { } cd) { var w = cd.Split('x'); if (!toile) { toile = new(int.Parse(w[0]), int.Parse(w[1]), 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); toile.Create(); } cam.targetTexture = toile; } jo.bloque = true; jo.GetComponent<Main>().enabled = false; jo.GetComponent<CharacterController>().enabled = false; Joueur.Capturer(false); foreach (var a in FindObjectsByType<Affichage>(FindObjectsSortMode.None)) a.Cacher(true); Nettete(0, 0); break;
                case "heure": HeureJeu.Vitesse = 0; HeureJeu.Regler(N(m[1])); break;
                case "ancre": ancre = m[1]; break;
                case "tremble": tremble = N(m[1]); break;
                case "attente": attente = N(m[1]); break;
                case "avant": yield return Geste(m.Skip(1).ToArray()); break;
                case "cle": cles.Add(new() { t = N(m[1]), ancre = ancre, p = V3(m, 2), v = V3(m, 5), champ = N(m[8]), foyer = m.Length > 9 ? N(m[9]) : 0 }); break;
                case "a": gestes.Add((N(m[1]), m.Skip(2).ToArray())); break;
                case "ou": { var q = Ancre(m[1]); Dire($"{nom} : {m[1]} en {(q ? q.position.ToString("F3") : "introuvable")}, avant {(q ? q.forward.ToString("F2") : "")}"); break; }
            }
        }
        if (cles.Count > 0) Cadrer(cles, 0); yield return new WaitForSecondsRealtime(attente); var dossier = $"{d}/{nom}"; Directory.CreateDirectory(dossier); Time.captureFramerate = ips; int total = Mathf.RoundToInt(duree * ips); float reel = Time.realtimeSinceStartup;
        for (int i = 0; i < total; i++)
        {
            float t = i / (float)ips; foreach (var g in gestes.Where(g => g.t >= 0 && g.t <= t).ToList()) { gestes.Remove(g); encours.Add(StartCoroutine(Geste(g.m))); }
            if (cles.Count > 0) Cadrer(cles, t); Lancement.Filmer?.Invoke(t); yield return new WaitForEndOfFrame(); var im = Prendre(); File.WriteAllBytes($"{dossier}/{i:00000}.jpg", im.EncodeToJPG(96)); Destroy(im); yield return null;
        }
        foreach (var c in encours) if (c != null) StopCoroutine(c); encours.Clear(); /* un geste ne déborde pas sur le plan suivant */ Time.captureFramerate = 0; Dire($"plan {nom} : {total} images en {Time.realtimeSinceStartup - reel:F0} s OK"); if (EcranLabo.Ouvert) Destroy(EcranLabo.Ouvert.gameObject);
    }

    /// L'image de l'écran, ou celle de la caméra seule dans un cadre plus haut que l'écran : -cadre 1080x1920.
    Texture2D Prendre()
    {
        if (!toile) return ScreenCapture.CaptureScreenshotAsTexture(); var avant = RenderTexture.active; RenderTexture.active = toile; var im = new Texture2D(toile.width, toile.height, TextureFormat.RGB24, false); im.ReadPixels(new Rect(0, 0, toile.width, toile.height), 0, 0); im.Apply(); RenderTexture.active = avant; return im;
    }
    RenderTexture toile;

    Transform Ancre(string n)
    {
        if (n == "monde") return null; if (trouves.TryGetValue(n, out var t) && t) return t; var m = n.Split('/'); Transform r = null;
        if (m[0] == "baie") r = SalleReseau.Actif.LaBaie.racine; else if (m[0] == "coffret") r = h.coffret.transform; else if (m[0] == "gardien") r = h.gardien.transform; else if (m[0] == "vu") r = Vu(m); else if (m[0] == "port") r = h.reseau.ports[int.Parse(m[1]) - 1].transform; else if (m[0] == "panneau") r = h.reseau.panneau[int.Parse(m[1]) - 1].transform; else if (m[0] == "bport") r = SalleReseau.Actif.Prise(m[1] + " " + string.Join("/", m.Skip(2))).transform; else if (m[0] == "portable") r = FindAnyObjectByType<Technicien>().portable; else if (m[0] == "presidente") r = h.presidente.tete; else if (m[0] is "mentore" or "gardien" or "membre1" or "membre2") r = Qui(m[0]).tete; else if (m[0] == "devant") { r = Qui(m[1]).transform; } else r = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(x => x.name == n);
        trouves[n] = r; return r;
    }
    /// Un équipement vu de face : vu/labo/Switch_, vu/serveurs/Onduleur_, vu/table/Pare_feu, vu/borne. Le repère regarde vers nous.
    Transform Vu(string[] m)
    {
        const float SOL = 3.61f; Transform ra = null, ob = null; var et = GameObject.Find("Mobilier").transform.Find("Etage_1");
        Transform Dans(Transform t, string n) => t ? t.GetComponentsInChildren<Transform>(true).Where(x => x.name.Contains(n)).OrderByDescending(x => x.position.y).FirstOrDefault() : null;
        if (m[1] == "table") ra = GameObject.Find("Table_presentation").transform; else if (m[1] == "labo") ra = SalleReseau.Actif.LaBaie.racine; else if (m[1] == "borne") { foreach (Transform t in GameObject.Find("Bornes").transform) if (Mathf.Abs(t.position.y - SOL - 2.5f) < 1.1f && SalleReseau.PieceDe(t.position) == "Couloir") ob = t; ra = ob; }
        else ra = et.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Baie_") && t.parent.name.Contains("serveurs") && Dans(t, m[2])).OrderBy(t => (t.position - new Vector3(9.5f, SOL, 6.4f)).sqrMagnitude).FirstOrDefault();
        ob ??= Dans(ra, m[2]); if (!ob) { Dire($"introuvable {string.Join("/", m)}"); return null; } if (ra.GetComponentInChildren<PorteBattante>() is { } p && ra.name.Contains("aie")) p.Placer(0, 112);
        var rs = ob.GetComponentsInChildren<Renderer>().Where(x => x.enabled).ToArray(); var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds); var av = m[1] == "borne" ? Vector3.right : ra.forward; float pr = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(av.x), 0, Mathf.Abs(av.z)))); var o = new GameObject("Vu").transform; o.SetPositionAndRotation(b.center + (m[1] is "table" or "borne" ? Vector3.zero : av * pr), Quaternion.LookRotation(av)); Dire($"{string.Join("/", m)} en {b.center:F2}, taille {b.size:F2}"); return o;
    }
    /// Trajet doux entre les positions : départ et arrivée ralentis, passage arrondi aux positions du milieu.
    void Cadrer(List<Cle> k, float t)
    {
        int i = 0; while (i < k.Count - 2 && t >= k[i + 1].t) i++; var a = k[i]; var b = k[Mathf.Min(i + 1, k.Count - 1)]; float u = b.t > a.t ? Mathf.Clamp01((t - a.t) / (b.t - a.t)) : 0; Vector3 M(Cle c, Vector3 x) { var q = Ancre(c.ancre); return q ? q.position + q.rotation * x : x; }
        Vector3 P(Func<Cle, Vector3> f) { Vector3 p1 = f(a), p2 = f(b), p0 = i > 0 ? f(k[i - 1]) : p1, p3 = i + 2 < k.Count ? f(k[i + 2]) : p2; Vector3 m1 = i > 0 ? (p2 - p0) / 2 : Vector3.zero, m2 = i + 2 < k.Count ? (p3 - p1) / 2 : Vector3.zero; float s = u, s2 = s * s, s3 = s2 * s; return p1 * (2 * s3 - 3 * s2 + 1) + m1 * (s3 - 2 * s2 + s) + p2 * (3 * s2 - 2 * s3) + m2 * (s3 - s2); }
        Vector3 pos = P(c => M(c, c.p)), vise = P(c => M(c, c.v)); float g = u * u * (3 - 2 * u); pos += tremble * .01f * new Vector3(Mathf.PerlinNoise(t * .7f, 1) - .5f, Mathf.PerlinNoise(t * .8f, 5) - .5f, Mathf.PerlinNoise(t * .6f, 9) - .5f); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vise - pos) * Quaternion.Euler(tremble * .25f * (Mathf.PerlinNoise(t * .9f, 13) - .5f), tremble * .25f * (Mathf.PerlinNoise(t * .75f, 17) - .5f), 0)); cam.fieldOfView = Mathf.Lerp(a.champ, b.champ, g); float fo = Mathf.Lerp(a.foyer, b.foyer, g); Nettete(fo, 1);
    }
#if !CLUB_LEGER
    Volume flou; DepthOfField dof;
    void Nettete(float f, float force) { if (!flou) { flou = gameObject.AddComponent<Volume>(); flou.isGlobal = true; flou.priority = 1000; flou.profile = ScriptableObject.CreateInstance<VolumeProfile>(); dof = flou.profile.Add<DepthOfField>(true); dof.focusMode.Override(DepthOfFieldMode.Manual); dof.quality.Override(3); dof.nearSampleCount = 8; dof.farSampleCount = 14; dof.nearMaxBlur = 8; dof.farMaxBlur = 16; dof.resolution = DepthOfFieldResolution.Full; } flou.weight = f > 0 ? 1 : 0; if (f <= 0) return; dof.nearFocusStart.Override(f * .3f); dof.nearFocusEnd.Override(f * .85f); dof.farFocusStart.Override(f * 1.12f); dof.farFocusEnd.Override(f * 2.6f); }
#else
    void Nettete(float f, float force) { }
#endif

    Personnage Qui(string n) => n switch { "presidente" => h.presidente, "gardien" => h.gardien, "membre1" => h.membre1, "membre2" => h.membre2, _ => h.mentore };
    IEnumerator Geste(string[] m)
    {
        switch (m[0])
        {
            case "attendre": yield return new WaitForSeconds(N(m[1])); break;
            case "vitesse": h.reseau.acceleration = N(m[1]); break;
            case "local": h.porteLocal.verrouillee = false; h.porteLocal.Placer(0, 100); h.coffret.Placer(N(m[1])); break;
            case "courant": { bool on = m[1] == "1"; var f = h.reseau.ficheSwitch; var pr = FindObjectsByType<PriseSecteur>(FindObjectsSortMode.None).Where(x => x.bandeau).ToArray(); if (!pr.Any(x => x.Fiche == f)) pr.Where(x => !x.Fiche).OrderBy(x => Vector3.Distance(x.transform.position, f.position)).First().Brancher(f); foreach (var x in pr) if (x.Fiche == f) x.bandeau.ferme = on; break; }
            case "ecrans": foreach (var p in h.postes) p.ecran.contenu = m[1] == "1" ? h.enLigne : h.horsLigne; break;
            case "dire": { var p = m[1] == "presidente" ? h.presidente : m[1] == "gardien" ? h.gardien : m[1] == "membre1" ? h.membre1 : m[1] == "membre2" ? h.membre2 : h.mentore; p.gameObject.SetActive(true); p.regarde = cam.transform; if (N(m[2]) > 0) p.Dire(N(m[2])); break; }
            case "poser": { var p = m[1] == "presidente" ? h.presidente : m[1] == "gardien" ? h.gardien : m[1] == "membre1" ? h.membre1 : m[1] == "membre2" ? h.membre2 : h.mentore; p.gameObject.SetActive(true); p.Poser(V3(m, 2), V3(m, 5)); break; }
            case "aller": { var p = Qui(m[1]); p.gameObject.SetActive(true); p.Aller(new[] { V3(m, 2) }, V3(m, 5)); break; }
            case "humeur": Qui(m[1]).humeur = Enum.Parse<Humeur>(m[2]); break;
            case "tenir": Qui(m[1]).Tenir(Enum.Parse<Posture>(m[2])); break;
            case "signe": Qui(m[1]).Faire(Enum.Parse<Signe>(m[2]), N(m[3]), m.Length > 6 ? V3(m, 4) : default); break;
            case "phrase": { var p = Qui(m[1]); p.gameObject.SetActive(true); p.regarde = cam.transform; p.Dire(N(m[2]), string.Join(" ", m.Skip(3))); break; }
            case "voir": Qui(m[1]).regarde = m[2] == "camera" ? cam.transform : m[2] == "rien" ? null : Qui(m[2]).tete; break;
            case "brancher": { var b = m[1] == "libre" ? FindObjectsByType<Branchement>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Bleu_1m") && !x.Port(0) && !x.Port(1)).OrderBy(x => x.name).First() : GameObject.Find(m[1]).GetComponent<Branchement>(); yield return Mener(b, int.Parse(m[2]), Ancre(m[3]).GetComponent<PortRJ45>(), N(m[4])); break; }
            case "neuf": { var b = SalleReseau.Actif.Cordons.First(c => c && !c.Port(0) && !c.Port(1)); if (m.Length > 4) yield return new WaitForSeconds(N(m[4])); yield return Mener(b, 0, Ancre(m[1]).GetComponent<PortRJ45>(), N(m[3])); yield return Mener(b, 1, Ancre(m[2]).GetComponent<PortRJ45>(), N(m[3])); break; }
            case "porte": SalleReseau.Actif.LaBaie.racine.GetComponentInChildren<PorteBattante>().Placer(0, N(m[1])); break;
            case "arriere": foreach (var pb in SalleReseau.Actif.LaBaie.racine.GetComponentsInChildren<PorteBattante>()) { pb.Placer(1, N(m[1])); pb.Placer(2, N(m[1])); } break;
            case "monter": { var c = FindObjectsByType<Cabine>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(x => x.name.Contains("trajet")); c.gameObject.SetActive(true); c.Mission("Salle serveurs", "La salle serveurs", "Trois villes à relier."); yield return c.Voyage(0, 1, () => true); break; }
            case "labo": EcranLabo.Ouvrir(() => { }, int.Parse(m[1])); break;
            case "solution": { var p = EcranLabo.Ouvert.partie; for (int k = 0; k < int.Parse(m[1]); k++) { SolutionsNiveaux.S[p.niveau.n][k](p.monde); p.Avancer(35); p.Regarder(); } break; }
            case "appareil": EcranLabo.Ouvert.OuvrirAppareil(m[1]); break;
            case "taper": { var t = EcranLabo.Ouvert.Terminal(m[1]); float par = N(m[2]); string s = string.Join(" ", m.Skip(3)); for (int i = 1; i <= s.Length; i++) { t.Ecrire(s[..i]); yield return new WaitForSeconds(par); } yield return new WaitForSeconds(par * 3); t.Entrer(s); EcranLabo.Ouvert.Vivre(); break; }
            default: Dire("geste inconnu " + m[0] + " ECART"); break;
        }
    }
    /// Un cordon va de là où il est jusqu'au port, puis entre et s'enclenche.
    IEnumerator Mener(Branchement b, int e, PortRJ45 p, float duree)
    {
        var c = b.GetComponent<CableSouple>(); var bt = e == 0 ? c.boutA : c.boutB; var t = p.transform; Vector3 a = bt.position, dd = t.position - t.forward * .035f, ha = Vector3.Lerp(a, dd, .5f) - t.forward * .18f + Vector3.up * .08f; var q0 = bt.rotation;
        for (float u = 0; u < 1; u += Time.deltaTime / duree) { float s = Mathf.SmoothStep(0, 1, u); b.Tenir(e, Vector3.Lerp(Vector3.Lerp(a, ha, s), Vector3.Lerp(ha, dd, s), s), Quaternion.Slerp(q0, t.rotation, Mathf.Clamp01(s * 1.4f)), false); yield return null; }
        for (float x = 0; x < 3 && !b.Enclenche(e); x += Time.deltaTime) { float r = Mathf.Max(-.006f, .035f - .05f * Mathf.Max(0, x - .15f)); b.Tenir(e, t.position - t.forward * r, t.rotation, false); yield return null; } b.Lacher(e); if (!b.Enclenche(e)) Dire($"{b.name} ne s'enclenche pas ECART");
    }
}
