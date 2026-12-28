using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Input = Entree;

/// Première scène : les logos du club, de l'IST et de DEDSEC, puis celui du jeu pendant que tout se charge derrière. Vers la Maison du Réseau, le chargement se cache dans l'ascenseur.
public class Lancement : MonoBehaviour
{
    public Texture2D club, ist, dedsec, icone, mot; public Cabine cabine; public Camera oeil; public static bool Vus; public static bool Descend; public static string Vers; /* scène à charger, le club par défaut */

    /// Tournage : l'ouverture se règle image par image depuis le film.
    public static System.Action<float> Filmer;
    void PourLeFilm() { if (cabine) cabine.gameObject.SetActive(false); if (oeil) oeil.gameObject.SetActive(false); Cursor.visible = false; Preparer(); var ou = Ouverture.Creer(toile.transform, club, ist, dedsec); lo.transform.SetAsLastSibling(); Filmer = s => { if (ou) ou.Regler(Mathf.Min(s, Ouverture.Duree)); lo.Alpha = Mathf.Clamp01((s - 6.35f) / .4f); lo.avance = Mathf.Clamp01((s - 6.6f) / 2.2f); }; Filmer(0); }

    IEnumerator Start()
    {
        if (Film.En) { PourLeFilm(); yield break; }
        Time.timeScale = 1; AudioListener.pause = false; Cursor.visible = false; string vers = Vers; Vers = null; bool monte = vers == "Maison" && cabine, descend = Descend && vers == null && cabine && !Cabine.Directe, lift = monte || descend; Descend = false; if (cabine) cabine.gameObject.SetActive(lift); if (oeil) oeil.gameObject.SetActive(lift);
        yield return null; string essai = Option("-fluide"), mode = Option("-charge") ?? "normal"; if (!lift) QualitySettings.vSyncCount = 1; bool intro = !lift && !Vus; if (intro && mode == "tard") { yield return Intro(null, essai, mode); } Application.backgroundLoadingPriority = lift ? ThreadPriority.Normal : intro && mode == "bas" ? ThreadPriority.Low : ThreadPriority.BelowNormal; var op = vers != null ? SceneManager.LoadSceneAsync(vers) : SceneManager.LoadSceneAsync(1); op.allowSceneActivation = false;
        if (lift) { yield return Prendre(op, monte); yield break; }
        if (!Vus) yield return Intro(op, essai, mode); if (!lo) Preparer(); float a0 = intro ? 1 : 0;
        for (float t = 0; t < .4f; t += Time.unscaledDeltaTime) { lo.avance = op.progress / .9f * .97f; lo.Alpha = Mathf.Max(a0, t / .4f); yield return null; } lo.Alpha = 1; Application.backgroundLoadingPriority = ThreadPriority.High; float mini = Vus ? .8f : 2.2f; Vus = true;
        for (float t = 0; t < mini || op.progress < .9f; t += Time.unscaledDeltaTime) { lo.avance = op.progress / .9f * .97f; yield return null; } lo.avance = 1; while (!lo.Plein) yield return null; yield return null; op.allowSceneActivation = true;
    }
    LogoAnime lo; Canvas toile; bool joue;
    void Preparer() { toile = Kit.Toile("Lancement", 100); var fond = Kit.Plein("Fond", toile.transform).Fond(Kit.Nuit); fond.transform.SetAsFirstSibling(); lo = LogoAnime.Creer(toile.transform, icone, mot, 420); lo.Alpha = 0; }
    /// L'ouverture animée ; op est nul quand le chargement ne commence qu'après elle.
    IEnumerator Intro(AsyncOperation op, string essai, string mode)
    {
        if (joue) yield break; joue = true; Preparer(); Ouverture ou = Ouverture.Creer(toile.transform, club, ist, dedsec); lo.transform.SetAsLastSibling(); string photos = Option("-ouverture"); if (photos != null) { yield return Photos(ou, photos); yield break; }
        Musiques.Preparer("mus_logo"); yield return null; System.GC.Collect(); yield return null;
        // le début du chargement fige quelques images : l'animation et sa musique partent quand douze images de suite sont régulières
        float debut = Time.realtimeSinceStartup; for (int calme = 0; calme < 12 && Time.realtimeSinceStartup - debut < 15;) { yield return null; calme = Time.unscaledDeltaTime < .024f ? calme + 1 : 0; }
        float attente = Time.realtimeSinceStartup - debut; var ms = essai != null ? new System.Collections.Generic.List<string>(4000) : null; Musiques.Fanfare("mus_logo"); float vu = 0;
        for (float s = 0; s < Ouverture.Duree;)
        {
            ou.Regler(s); lo.avance = op != null ? op.progress / .9f * .97f : 0; lo.Alpha = Mathf.Clamp01((s - 6.35f) / .4f); yield return null; float dt = Time.unscaledDeltaTime; ms?.Add(System.FormattableString.Invariant($"{s:F3};{dt * 1000:F2};{(op != null ? op.progress : 0):F2};{(Musiques.Frappe ? 1 : 0)}"));
            vu = vu <= 0 ? dt : Mathf.Lerp(vu, dt, .35f); s += Mathf.Min(.034f, vu); if (s > .4f && Input.anyKeyDown) s = Ouverture.Suivant(s);
        }
        ou.Regler(Ouverture.Duree); if (essai == null) yield break;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime) { yield return null; ms.Add(System.FormattableString.Invariant($"{Ouverture.Duree + t:F3};{Time.unscaledDeltaTime * 1000:F2};1;{(Musiques.Frappe ? 1 : 0)}")); }
        System.IO.Directory.CreateDirectory(essai); System.IO.File.WriteAllLines(System.IO.Path.Combine(essai, $"fluide-{mode}.csv"), ms); System.IO.File.WriteAllText(System.IO.Path.Combine(essai, $"attente-{mode}.txt"), System.FormattableString.Invariant($"{attente:F2} s avant de partir")); System.Diagnostics.Process.GetCurrentProcess().Kill();
    }
    /// Le trajet : la gaine défile derrière la porte vitrée, l'écran donne la mission, on peut regarder autour de soi. À l'arrêt, la Maison prend le relais, portes encore fermées.
    IEnumerator Prendre(AsyncOperation op, bool monte)
    {
#if CLUB_LEGER
        Shader.SetGlobalFloat("_ClubExpo", 1 / (1.2f * Mathf.Pow(2, 6.8f))); Shader.SetGlobalVector("_ClubGain", RenduClub.Blanc(-42)); // cette scène n'a pas de rendu à elle
#endif
        Vus = true; if (monte && Visite.Demandee) cabine.Mission("Maison du Réseau", "Visite guidée", "Le matériel, présenté pièce par pièce."); else if (monte) { var n = Reseau.Programme.Numero(Mathf.Max(1, SalleReseau.Demande)); cabine.Mission(SalleReseau.Piece(n), $"{n.n}. {n.titre}", n.objectif); } else cabine.Mission("Maison du Réseau", "À bientôt", "Tes étoiles sont gardées. La baie t'attend quand tu veux.");
        cabine.Regler(0); Joueur.Capturer(true); var c = Kit.Toile("Voile", 100); var v = Kit.Plein("Noir", c.transform).Fond(Color.black); float la = 0, ta = 2; bool fini = Cabine.Directe, suite = Cabine.Suite; Cabine.Suite = false; if (suite) { la = Cabine.Lacet; ta = Cabine.Tangage; }
        // tout se charge à l'arrêt, portes fermées ; la montée se fait ensuite dans la Maison déjà prête, et la descente s'y est faite avant : rien ne peut plus saccader
        if (!fini && (monte || suite)) { cabine.Attendre(monte); fini = true; }
        if (!fini) StartCoroutine(Aller()); IEnumerator Aller() { yield return cabine.Voyage(monte ? 0 : 1, monte ? 1 : 0, () => op.progress >= .9f); fini = true; }
        for (float t = 0; !fini || op.progress < .9f; t += Time.unscaledDeltaTime) { v.color = new(0, 0, 0, suite ? 0 : Mathf.Clamp01(1 - t / .5f)); Voir(); yield return null; }
        void Voir() { la += Input.GetAxisRaw("Mouse X") * 1.6f * Reglages.A.souris; ta = Mathf.Clamp(ta - Input.GetAxisRaw("Mouse Y") * 1.6f * Reglages.A.souris * (Reglages.A.inverser ? -1 : 1), -70, 70); var q = cabine.transform; oeil.fieldOfView = Reglages.A.champ; oeil.transform.SetPositionAndRotation(q.TransformPoint(Cabine.Place + Vector3.up * 1.64f), q.rotation * Quaternion.Euler(ta, 180 + la, 0)); }
        if (monte) { Cabine.Arrivee = true; Cabine.Lacet = la; Cabine.Tangage = ta; } else for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .6f) { v.color = new(0, 0, 0, t); Voir(); yield return null; }
        yield return null; yield return null; op.allowSceneActivation = true;
    }
    static string Option(string n) { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    /// Essai : photographie l'ouverture à des instants choisis, puis quitte.
    static IEnumerator Photos(Ouverture o, string d) { System.IO.Directory.CreateDirectory(d); int k = 0; foreach (float s in new[] { .35f, .8f, 1.6f, 2.2f, 2.65f, 3.3f, 3.95f, 4.3f, 5.2f, 6.45f }) { o.Regler(s); yield return null; yield return new WaitForEndOfFrame(); var x = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(System.IO.Path.Combine(d, $"ouverture-{++k:00}.png"), x.EncodeToPNG()); Destroy(x); } Application.Quit(); }
}
