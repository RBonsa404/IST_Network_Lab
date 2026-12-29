using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Input = Entree;

/// Accueil, choix du héros, pause, paramètres, crédits et bilan. L'accueil filme le club en direct.
public class Ecrans : MonoBehaviour
{
    [Serializable] public class Plan { public Vector3 de, a, vise, viseFin; public float champ = 50; }
    public Joueur joueur; public Main main; public Affichage vue; public Prologue histoire; public Camera camAccueil; public Plan[] plans; public Texture2D logoClub, logoIst, logoDedsec; public Texture portraitElle, portraitLui; [TextArea] public string credits;
    public static Ecrans Actif { get; private set; } public bool EnJeu { get; private set; } public bool Ouvert => page != null; public static bool VersLabo; public static bool Bloque => Actif ? Actif.enabled && (!Actif.EnJeu || Actif.Ouvert) : SalleReseau.Occupe; public static int Reprise; public static bool Commence; // Commence : la partie démarre dès l'arrivée, sans repasser par l'accueil
    Canvas toile; Image voile; RectTransform page; string nomPage; readonly Stack<Action> retour = new(); Geste? ecoute; Text texteEcoute; Image fondTouche; int onglet; Vector2 defil;

    public static bool PourFilm; static bool Essai { get { if (PourFilm) return false; var a = Environment.GetCommandLineArgs(); return a.Contains("-essai") || a.Contains("-mesure") || a.Contains("-calme") || a.Contains("-prologue") || a.Contains("-film") || new[] { "CALME_DIR", "ESSAI_DIR", "PROLOGUE_DIR" }.Any(v => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(v))); } }
    void Awake() { Actif = this; if (Essai) { enabled = false; if (camAccueil) camAccueil.gameObject.SetActive(false); } }
    void OnDestroy() { if (Actif == this) Actif = null; }
    void Start()
    {
        toile = Kit.Toile("Ecrans", 50); voile = Kit.Plein("Voile", toile.transform).Fond(Color.black); voile.canvas.sortingOrder = 50; if (Commence) { Commence = false; Entrer(); return; }
        Reprise = 0; joueur.bloque = true; Joueur.Capturer(false); main.oeil.enabled = false; camAccueil.gameObject.SetActive(true); vue.Cacher(true); StartCoroutine(Filmer()); if (Aventure.Attendu > 0) { int n = Aventure.Attendu; Aventure.Attendu = 0; VersLabo = false; EcranLabo.Ouvrir(Accueil, n); } else if (VersLabo) { VersLabo = false; EcranLabo.Ouvrir(Accueil); } else Accueil();
    }

    // ------------------------------------------------------------------ mise en page
    RectTransform Ouvrir(string nom, float sombre)
    {
        Fermer(); nomPage = nom; page = Kit.Plein(nom, toile.transform); page.Fond(new(Kit.Nuit.r, Kit.Nuit.g, Kit.Nuit.b, sombre), 0, true); page.gameObject.AddComponent<CanvasGroup>(); StartCoroutine(Paraitre(page)); if (voile) voile.transform.SetAsLastSibling(); return page;
    }
    void Fermer() { if (page) Destroy(page.gameObject); page = null; nomPage = null; }
    IEnumerator Paraitre(RectTransform p) { var g = p.GetComponent<CanvasGroup>(); for (float t = 0; t < .18f; t += Time.unscaledDeltaTime) { if (!p) yield break; g.alpha = t / .18f; yield return null; } if (p) g.alpha = 1; }
    void Image(Transform p, Texture2D t, float x, float y, float h) { var r = Kit.Cadre("Logo", p, x, y, h * t.width / t.height, h); var i = r.gameObject.AddComponent<RawImage>(); i.texture = t; i.raycastTarget = false; }

    /// Le bandeau des trois logos, chacun sur le fond pour lequel il est dessiné : le club et l'IST dans leurs vraies couleurs sur une carte blanche, DEDSEC sur le bleu nuit.
    void Signature(Transform p)
    {
        Texture2D cl = Resources.Load<Texture2D>("Identite/logo_club"), il = Resources.Load<Texture2D>("Identite/logo_ist"); if (!cl) cl = logoClub; if (!il) il = logoIst; const float H = 148, marge = 20, ecart = 34; float lc = 116f * cl.width / cl.height, li = 88f * il.width / il.height, L = marge * 2 + lc + ecart + li;
        var b = Kit.Zone("Signature", p, Vector2.zero, Vector2.zero, new(96, 40), new(96 + L, 40 + H)); b.Fond(Color.white, 20); Image(b, cl, marge, (H - 116) / 2, 116); Kit.Cadre("Trait", b, marge + lc + ecart / 2 - 1, 30, 2, H - 60).Fond(new(0, .13f, .40f, .16f)); Image(b, il, marge + lc + ecart, (H - 88) / 2, 88);
        float ld = 128f * logoDedsec.width / logoDedsec.height, D = marge + ld + 12 + 250 + marge; var d = Kit.Zone("Dedsec", p, Vector2.zero, Vector2.zero, new(96 + L + 18, 40), new(96 + L + 18 + D, 40 + H)); d.Fond(new(Kit.Nuit.r, Kit.Nuit.g, Kit.Nuit.b, .92f), 20); Image(d, logoDedsec, marge, (H - 128) / 2, 128); Kit.Cadre("Par", d, marge + ld + 12, H / 2 - 30, 250, 60).Texte("Réalisé par\n<b>DEDSEC TECHNOLOGIES</b>", 20, Kit.Blanc);
    }

    // ------------------------------------------------------------------ accueil
    IEnumerator Filmer()
    {
        for (int i = 0; ; i = (i + 1) % plans.Length)
        {
            var p = plans[i]; const float D = 13; camAccueil.fieldOfView = p.champ; for (float t = 0; t < D; t += Time.unscaledDeltaTime) { if (EnJeu) yield break; float u = t / D, s = u * u * (3 - 2 * u); camAccueil.transform.position = Vector3.Lerp(p.de, p.a, s); camAccueil.transform.rotation = Quaternion.LookRotation(Vector3.Lerp(p.vise, p.viseFin, s) - camAccueil.transform.position); voile.color = new(0, 0, 0, Mathf.Max(1 - t / .8f, (t - D + .8f) / .8f)); yield return null; }
        }
    }
    void Accueil()
    {
        if (Reglages.A.avis)
        {
            var A = Reglages.A; A.avis = false; Reglages.Garder(); retour.Clear(); Demander("Réglages adaptés à ce PC", $"Pour que le jeu reste fluide, la beauté est sur « {Rendu.Noms[Mathf.Clamp(A.niveau, 0, 3)]} » et l'image est limitée à {A.ips} par seconde. Tu peux tout augmenter dans les paramètres, mais ce PC ne suivra peut-être pas.", "Jouer ainsi", Accueil, () => { onglet = 0; Aller(() => Parametres(), Accueil); }, "Paramètres"); return;
        }
        Aventure.EnCours = false; retour.Clear(); var p = Ouvrir("Accueil", 0); p.GetComponent<Image>().raycastTarget = false; var g = Kit.Zone("Panneau", p, Vector2.zero, new(0, 1), Vector2.zero, new(820, 0)); g.gameObject.AddComponent<Degrade>().color = Kit.Nuit;
        Kit.Cadre("Titre", p, 96, 118, 900, 92).Texte("IST NETWORK LAB", 74, Kit.Blanc, TextAnchor.MiddleLeft, true); Kit.Cadre("Barre", p, 98, 218, 92, 6).Fond(Kit.Or, 3); Kit.Cadre("Sous", p, 96, 238, 700, 40).Texte("Apprendre le réseau, les mains dans les câbles", 26, Kit.Gris);
        var s = Sauvegarde.Lire(); var suite = Aventure.Prochain; float y = s != null && suite != null ? 300 : 356; if (s != null) { Kit.Bouton(p, 96, y, 460, 66, "Reprendre", () => Partir(s), true, 28); Kit.Cadre("Quoi", p, 100, y + 72, 600, 30).Texte($"{s.prenom}{(string.IsNullOrEmpty(s.prenom) ? "" : ", ")}{Prologue.Titres[s.scene]}, {s.heure}", 19, Kit.Gris); y += 114; }
        if (suite != null) { Kit.Bouton(p, 96, y, 460, 66, Aventure.Commencee ? "Continuer l'aventure" : "L'aventure", () => Suite(suite.n), s == null && Aventure.Commencee, 28); Kit.Cadre("Suite", p, 100, y + 72, 640, 30).Texte($"Niveau {suite.n} : {suite.titre}", 19, Kit.Gris); y += 114; }
        foreach (var (t, f) in new (string, Action)[] { ("Nouvelle partie", () => Heros(s != null)), ("Visite guidée du matériel", () => { Aventure.EnCours = Aventure.Commencee; Visite.Entrer(); }), ("Le laboratoire", () => { Fermer(); EcranLabo.Ouvrir(Accueil); }), ("Paramètres", () => Aller(() => Parametres(), Accueil)), ("Crédits", () => Aller(Credits, Accueil)), ("Quitter", () => Demander("Quitter le jeu ?", "La progression est gardée au début de chaque étape.", "Quitter", Quitter, Accueil)) }) { if (t.StartsWith("Visite") && !Visite.Possible) continue; Kit.Bouton(p, 96, y, 460, 60, t, f, s == null && t == "Nouvelle partie" && !Aventure.Commencee, 28); y += 70; }
        Signature(p); Kit.Zone("Version", p, new(1, 0), new(1, 0), new(-420, 40), new(-48, 80)).Texte("Version " + Application.version, 18, new(1, 1, 1, .55f), TextAnchor.MiddleRight);
    }
    void Suite(int n) { if (!Aventure.Entrer(n)) { Fermer(); EcranLabo.Ouvrir(Accueil, n); } }
    void Aller(Action vers, Action revient) { retour.Push(revient); vers(); }
    void Revenir() { Bouton.Son?.Invoke("retour"); ecoute = null; if (retour.Count > 0) retour.Pop()(); }
    /// Le lanceur, à côté des deux versions du jeu. Il relit les réglages et ouvre la bonne.
    static string Lanceur { get { var f = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../IST Network Lab.exe")); var autre = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../" + (Rendu.Complet ? "Leger" : "Complet") + "/IST Network Lab.exe")); /* une seule version peut être installée : on ne propose alors aucun changement */ return System.IO.File.Exists(f) && System.IO.File.Exists(autre) ? f : null; } }
    static void Relancer() { Reglages.Garder(); System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Lanceur) { WorkingDirectory = System.IO.Path.GetDirectoryName(Lanceur), UseShellExecute = false }); Application.Quit(); }
    static void Quitter() { Reglages.Garder(); Application.Quit(); }
    void Demander(string titre, string detail, string oui, Action f, Action non, string annuler = "Annuler")
    {
        var p = Ouvrir("Question", EnJeu ? .82f : .72f); retour.Push(non); var c = Kit.Zone("Carte", p, Vector2.one / 2, Vector2.one / 2, new(-400, -160), new(400, 160)); c.Fond(Kit.Encre, 18, true); Kit.Cadre("Titre", c, 48, 40, 704, 48).Texte(titre, 34, Kit.Blanc, TextAnchor.MiddleLeft, true); Kit.Cadre("Detail", c, 48, 100, 704, 80).Texte(detail, 22, Kit.Gris, TextAnchor.UpperLeft); Kit.Bouton(c, 48, 218, 330, 62, annuler, Revenir); Kit.Bouton(c, 422, 218, 330, 62, oui, f, true);
    }

    // ------------------------------------------------------------------ choix du héros
    int heros; InputField champ; readonly Image[] cadres = new Image[2];
    void Heros(bool efface)
    {
        if (efface) { Demander("Commencer une nouvelle partie ?", "La partie gardée sera remplacée à la première étape franchie.", "Commencer", () => Heros(false), Accueil); return; }
        var p = Ouvrir("Heros", .93f); retour.Clear(); retour.Push(Accueil); Kit.Cadre("Titre", p, 96, 84, 1000, 70).Texte("Qui êtes-vous ?", 52, Kit.Blanc, TextAnchor.MiddleLeft, true); Kit.Cadre("Sous", p, 96, 158, 1200, 40).Texte("Vous étudiez les réseaux à l'IST et vous venez d'entrer au club. Le jeu se vit par vos yeux.", 24, Kit.Gris);
        var m = Kit.Zone("Milieu", p, new(.5f, .5f), new(.5f, .5f), new(-480, -400), new(480, 330)); for (int i = 0; i < 2; i++) { int k = i; var c = Kit.Cadre("Cadre", m, 28 + 462 * i, 40, 442, 610); cadres[i] = c.Fond(Kit.Trait, 16, true); var im = Kit.Zone("Portrait", c, Vector2.zero, Vector2.one, new(5, 5), new(-5, -5)).gameObject.AddComponent<RawImage>(); im.texture = i == 0 ? portraitElle : portraitLui; im.raycastTarget = false; float r = 432f / 600 * im.texture.height / im.texture.width; im.uvRect = r < 1 ? new Rect((1 - r) / 2, 0, r, 1) : new Rect(0, 1 - 1 / r, 1, 1 / r); var b = c.gameObject.AddComponent<Bouton>(); b.agir = () => { heros = k; Marquer(); }; }
        var z = Kit.Zone("Nom", p, new(.5f, 0), new(.5f, 0), new(-450, 66), new(450, 132)); var f = Kit.Cadre("Champ", z, 0, 0, 500, 66); var fi = f.Fond(new(1, 1, 1, .08f), 10, true); champ = f.gameObject.AddComponent<InputField>(); var t = Kit.Zone("Texte", f, Vector2.zero, Vector2.one, new(24, 0), new(-16, 0)).Texte("", 28, Kit.Blanc); t.supportRichText = false; var v = Kit.Zone("Vide", f, Vector2.zero, Vector2.one, new(24, 0), new(-16, 0)).Texte("Votre prénom", 28, new(1, 1, 1, .38f)); champ.textComponent = t; champ.placeholder = v; champ.targetGraphic = fi; champ.characterLimit = 16; champ.customCaretColor = true; champ.caretColor = Kit.Or; champ.selectionColor = new(1, .68f, .12f, .35f); champ.onValidateInput += (s, i, c) => char.IsLetter(c) || c is '-' or ' ' or '\'' ? i == 0 ? char.ToUpper(c) : c : '\0';
        Kit.Bouton(z, 524, 0, 376, 66, "Entrer au club", Debuter, true, 28); Kit.Bouton(p, 96, 984, 220, 56, "Retour", Revenir, false, 24); Marquer(); champ.ActivateInputField();
    }
    void Marquer() { for (int i = 0; i < 2; i++) cadres[i].color = i == heros ? Kit.Or : new Color(1, 1, 1, .10f); }
    void Debuter() { Sauvegarde.EnCours = new Sauvegarde { heros = heros, prenom = champ.text.Trim() }; Reprise = 0; StartCoroutine(Fondre(Entrer)); }
    void Partir(Sauvegarde s) { Sauvegarde.EnCours = s; Reprise = s.scene; StartCoroutine(Fondre(Entrer)); }
    IEnumerator Fondre(Action f) { for (float t = 0; t < .5f; t += Time.unscaledDeltaTime) { voile.transform.SetAsLastSibling(); voile.color = new(0, 0, 0, Mathf.Max(voile.color.a, t / .5f)); yield return null; } f(); }
    void Entrer()
    {
        Fermer(); retour.Clear(); EnJeu = true; camAccueil.gameObject.SetActive(false); main.oeil.enabled = true; var s = Sauvegarde.EnCours ?? new Sauvegarde(); vue.Cacher(false); vue.Definir(s.heros, s.prenom); joueur.bloque = false; Joueur.Capturer(true); StartCoroutine(Eclairer());
    }
    IEnumerator Eclairer() { for (float t = 0; t < 1.2f; t += Time.unscaledDeltaTime) { voile.color = new(0, 0, 0, 1 - t / 1.2f); yield return null; } voile.color = Kit.Vide; }

    // ------------------------------------------------------------------ pause
    void Update()
    {
        if (EcranLabo.Ouvert) return; if (ecoute != null) { Ecouter(); return; } if (nomPage == "Heros" && Input.GetKeyDown(KeyCode.Return)) { Debuter(); return; }
        if (Input.GetKeyDown(KeyCode.Escape) || EnJeu && page == null && Touches.Appui(Geste.Pause)) { if (page == null && EnJeu) { if (vue.CarnetOuvert) vue.Fermer(); else Pause(); } else if (nomPage == "Pause") { Bouton.Son?.Invoke("retour"); Continuer(); } else if (nomPage != "Accueil" && nomPage != "Bilan") Revenir(); }
        if (nomPage == "Credits" && roule) roule.anchoredPosition += Vector2.up * 42 * Time.unscaledDeltaTime;
    }
    void OnApplicationFocus(bool la) { if (Reglages.A.muetFond) AudioListener.volume = la ? Reglages.A.general : 0; if (!la && enabled && EnJeu && page == null) Pause(); }
    void Figer(bool oui) { Time.timeScale = oui ? 0 : 1; AudioListener.pause = oui; joueur.bloque = oui; Joueur.Capturer(!oui); }
    void Pause()
    {
        Figer(true); retour.Clear(); var p = Ouvrir("Pause", .55f); var g = Kit.Zone("Panneau", p, Vector2.zero, new(0, 1), Vector2.zero, new(760, 0)); g.gameObject.AddComponent<Degrade>().color = Kit.Nuit; Kit.Cadre("Titre", p, 96, 118, 700, 80).Texte("Pause", 60, Kit.Blanc, TextAnchor.MiddleLeft, true); Kit.Cadre("Barre", p, 98, 206, 92, 6).Fond(Kit.Or, 3);
        Kit.Cadre("Ou", p, 96, 228, 640, 70).Texte($"{Prologue.Titres[histoire.Scene]}   ·   {HeureJeu.Texte}\n{vue.But}", 22, Kit.Gris, TextAnchor.UpperLeft); float y = 356;
        foreach (var (t, f) in new (string, Action)[] { ("Continuer", Continuer), ("Carnet de chantier", () => { Continuer(); vue.Carnet(); }), ("Paramètres", () => Aller(() => Parametres(), Pause)), ("Recommencer l'étape", () => Demander("Recommencer cette étape ?", "Vous revenez au début de l'étape en cours.", "Recommencer", Refaire, Pause)), ("Revenir à l'accueil", () => Demander("Revenir à l'accueil ?", "Vous reprendrez au début de l'étape en cours.", "Quitter la partie", () => Recharger(false), Pause)) }) { Kit.Bouton(p, 96, y, 460, 62, t, f, t == "Continuer", 28); y += 74; }
    }
    void Continuer() { Fermer(); retour.Clear(); Figer(false); }
    void Refaire() { var s = Sauvegarde.EnCours; if (Sauvegarde.Lire() is { } g && g.scene == histoire.Scene) s = g; Sauvegarde.EnCours = s; Reprise = s != null ? s.scene : 0; Commence = true; Recharger(true); }
    static void Recharger(bool commence) { Commence = commence; Reglages.Garder(); Time.timeScale = 1; AudioListener.pause = false; SceneManager.LoadScene(0); }

    // ------------------------------------------------------------------ paramètres
    static readonly string[] Onglets = { "Image", "Son", "Commandes", "Jeu" };
    void Parametres(float haut = 0)
    {
        var A = Reglages.A; var p = Ouvrir("Parametres", EnJeu ? .9f : .94f); Kit.Cadre("Titre", p, 96, 64, 700, 70).Texte("Paramètres", 52, Kit.Blanc, TextAnchor.MiddleLeft, true); for (int i = 0; i < 4; i++) { int k = i; var b = Kit.Bouton(p, 96, 190 + 70 * i, 300, 60, Onglets[i], () => { onglet = k; Parametres(); }); b.coche = i == onglet; b.Peindre(); }
        Kit.Bouton(p, 96, 900, 300, 56, "Valeurs d'origine", () => Demander("Remettre les valeurs d'origine ?", "Seul l'onglet « " + Onglets[onglet] + " » est concerné.", "Remettre", () => { Origine(); Revenir(); }, () => Parametres()), false, 22); Kit.Bouton(p, 96, 964, 300, 60, "Retour", () => { Reglages.Garder(); if (Rendu.VeutComplet(A) != Rendu.Complet && Lanceur != null) Demander("Redémarrer le jeu ?", "La version " + (Rendu.Complet ? "légère" : "complète") + " s'ouvrira, avec les réglages qui conviennent à ce PC. Votre partie est gardée.", "Redémarrer", () => { A.niveau = -1; Relancer(); }, () => { A.rendu = Rendu.Complet ? 1 : 0; Reglages.Garder(); Revenir(); }); else Revenir(); }, true);
        const float L = 1330; var vue_ = Kit.Zone("Vue", p, new(0, 0), new(0, 1), new(460, 56), new(460 + L + 24, -56)); vue_.gameObject.AddComponent<RectMask2D>(); vue_.Fond(Kit.Vide, 0, true); var c = Kit.Cadre("Contenu", vue_, 0, 0, L, 100); float y = 0; void Titre(string t) { Kit.Cadre("Section", c, 4, y + (y > 0 ? 14 : 0), L, 44).Texte(t, 21, Kit.Or, TextAnchor.MiddleLeft, true); y += y > 0 ? 64 : 50; }
        RectTransform N(string n, string a = null) => Kit.Ligne(c, ref y, L, n, a); string Pc(float v) => Mathf.RoundToInt(v * 100) + " %"; void Maj() { A.niveau = 4; Reglages.Appliquer(); if (qualite) qualite.Fixer(4); }
        if (onglet == 0)
        {
            Titre("QUALITÉ"); if (Lanceur != null) Kit.Liste(N("Version du jeu", "Le même jeu dans les deux. La complète est la plus belle, la légère la moins gourmande. Le jeu redémarre pour changer"), new[] { "Légère", "Complète" }, Rendu.VeutComplet(A) ? 1 : 0, i => A.rendu = i); qualite = Kit.Liste(N("Niveau général", "Règle d'un coup les options ci-dessous. Conseillé pour ce PC : " + Rendu.Noms[Reglages.Conseil()] + ". Au-dessus, le jeu peut ralentir"), Rendu.Noms.Append("Personnalisé").ToArray(), A.niveau, i => { if (i < 4) { A.Prendre(i); Reglages.Appliquer(); Parametres(c.anchoredPosition.y); } else A.niveau = 4; });
            Kit.Curseur(N("Finesse de l'image", "Le réglage qui allège le plus. À baisser en premier si le jeu est lent"), .5f, 1, .05f, A.echelle, Pc, v => { A.echelle = v; Maj(); }); Kit.Oui(N("Fluidité automatique", "Si l'image ralentit, le jeu baisse un peu la finesse, puis la remonte dès que possible"), A.fluide, v => A.fluide = v); Kit.Liste(N("Ombres", "Ombres du soleil. Très lourdes pour une puce intégrée"), new[] { Rendu.Complet ? "Proches" : "Aucune", "Simples", "Douces", "Très fines" }, A.ombres, i => { A.ombres = i; Maj(); }); Kit.Liste(N("Textures", "À baisser si la mémoire graphique est petite"), new[] { "Réduites", "Moyennes", "Complètes" }, A.textures, i => { A.textures = i; Maj(); }); Kit.Liste(N("Bords lissés", "Atténue les escaliers sur les câbles et les angles"), new[] { "Non", "2 ×", "4 ×" }, A.lissage, i => { A.lissage = i; Maj(); });
            Kit.Oui(N("Reflets", "Sols, écrans et plastiques brillants"), A.reflets > 0, v => { A.reflets = v ? 1 : 0; Maj(); }); if (!Rendu.Complet) Kit.Oui(N("Relief des matières", "Grain des murs, des plastiques et des tissus"), A.relief > 0, v => { A.relief = v ? 1 : 0; Maj(); }); Kit.Liste(N("Détail des objets au loin"), new[] { "Bas", "Moyen", "Élevé", "Maximal" }, A.details, i => { A.details = i; Maj(); }); Kit.Oui(N("Ombres de contact", "Assombrit les coins et le dessous des objets"), A.occlusion, v => { A.occlusion = v; Maj(); }); Kit.Oui(N("Halo des lumières"), A.halo, v => { A.halo = v; Maj(); });
            Titre("AFFICHAGE"); var ts = Screen.resolutions.Select(r => (r.width, r.height)).Distinct().Where(r => r.width >= 1024).OrderByDescending(r => r.width * r.height).ToList(); var ac = (A.largeur > 0 ? A.largeur : Screen.width, A.hauteur > 0 ? A.hauteur : Screen.height); if (!ts.Contains(ac)) ts.Insert(0, ac); Kit.Liste(N("Définition de l'écran"), ts.Select(r => $"{r.Item1} × {r.Item2}").ToArray(), ts.IndexOf(ac), i => { (A.largeur, A.hauteur) = ts[i]; Reglages.Appliquer(); }); Kit.Liste(N("Affichage"), new[] { "Fenêtre", "Plein écran" }, A.plein, i => { A.plein = i; Reglages.Appliquer(); });
            Kit.Oui(N("Synchronisation verticale", "Évite les images coupées en deux"), A.synchro, v => { A.synchro = v; Reglages.Appliquer(); }); int[] li = { 30, 45, 60, 120, 0 }; Kit.Liste(N("Images par seconde, au plus", "Une limite basse rend l'image plus régulière si le PC peine, et ménage la batterie"), new[] { "30", "45", "60", "120", "Sans limite" }, Mathf.Max(0, Array.IndexOf(li, A.ips)), i => { A.ips = li[i]; Reglages.Appliquer(); }); Kit.Curseur(N("Champ de vision", "Plus large : moins de gêne pour certains yeux, un peu plus lourd"), 50, 85, 1, A.champ, v => $"{v:0}°", v => { A.champ = v; Reglages.Appliquer(); }); Kit.Curseur(N("Luminosité"), .6f, 1.6f, .05f, A.luminosite, Pc, v => { A.luminosite = v; Reglages.Appliquer(); }); Kit.Oui(N("Montrer les images par seconde"), A.compteur, v => { A.compteur = v; Reglages.Appliquer(); });
        }
        else if (onglet == 1)
        {
            Titre("VOLUMES"); void V(string n, string a, float v, Action<float> f) => Kit.Curseur(N(n, a), 0, 1, .05f, v, Pc, x => { f(x); Reglages.Appliquer(); }); V("Volume général", null, A.general, v => A.general = v); V("Voix", "Personnages et téléphone", A.voix, v => A.voix = v); V("Musique", null, A.musique, v => A.musique = v); V("Ambiances", "Ventilateurs, rue, cour, nuit", A.ambiance, v => A.ambiance = v); V("Bruitages", "Connecteurs, portes, pas", A.bruitages, v => A.bruitages = v); Titre("AUTRE"); Kit.Oui(N("Couper le son quand le jeu n'est pas devant"), A.muetFond, v => A.muetFond = v);
        }
        else if (onglet == 2)
        {
            Titre("SOURIS"); Kit.Curseur(N("Vitesse du regard"), .2f, 3, .05f, A.souris, Pc, v => { A.souris = v; Reglages.Appliquer(); }); Kit.Oui(N("Inverser haut et bas"), A.inverser, v => { A.inverser = v; Reglages.Appliquer(); }); Titre("CLAVIER   ·   cliquer sur une touche, puis appuyer sur la nouvelle");
            for (int i = 0; i < Touches.Noms.Length; i++) { var g = (Geste)i; var l = N(Touches.Noms[i]); var b = Kit.Bouton(l, L - 404, 13, 380, 48, Touches.Nom(g), null, false, 22); b.fond.color = new(1, 1, 1, .06f); b.texte.alignment = TextAnchor.MiddleCenter; b.agir = () => { if (ecoute != null) return; StartCoroutine(Armer(g, b.texte)); }; }
            Titre("MANETTE"); Kit.Oui(N("Vibrations", "L'ergot qui s'enclenche se sent dans les mains"), A.vibration, v => A.vibration = v); Titre("TOUJOURS PAREIL"); foreach (var (n, t) in new[] { ("Prendre, brancher, appuyer", "Clic gauche"), ("Voir de près, tourner l'objet tenu", "Clic droit"), ("Approcher ou éloigner l'objet", "Molette") }) Kit.Cadre("Valeur", N(n), L - 404, 13, 380, 48).Texte(Manette.Traduire(t), 22, Kit.Gris, TextAnchor.MiddleCenter);
        }
        else
        {
            Titre("SOUS-TITRES"); Kit.Oui(N("Afficher les sous-titres"), A.sousTitres, v => { A.sousTitres = v; Reglages.Appliquer(); }); Kit.Liste(N("Taille du texte"), new[] { "Petite", "Normale", "Grande", "Très grande" }, A.tailleTexte, i => { A.tailleTexte = i; Reglages.Appliquer(); }); Kit.Curseur(N("Fond derrière le texte", "Plus foncé : plus facile à lire"), 0, 1, .05f, A.fondTexte, Pc, v => { A.fondTexte = v; Reglages.Appliquer(); });
            Titre("CONFORT"); Kit.Curseur(N("Balancement de la marche", "À zéro si le mouvement donne la nausée"), 0, 1, .05f, A.balancement, Pc, v => { A.balancement = v; Reglages.Appliquer(); }); Kit.Oui(N("Rappeler les touches à l'écran"), A.aide, v => { A.aide = v; Reglages.Appliquer(); }); Kit.Oui(N("Repère et plan", "Le repère orange montre où aller, et le plan est en bas à gauche"), A.guide, v => { A.guide = v; Reglages.Appliquer(); }); Kit.Oui(N("Voir passer les données", "Après un ping, une lueur suit le trajet dans les vrais câbles"), A.flux, v => { A.flux = v; Reglages.Appliquer(); });
        }
        c.sizeDelta = new(L, y); var s = vue_.gameObject.AddComponent<ScrollRect>(); s.content = c; s.viewport = vue_; s.horizontal = false; s.scrollSensitivity = 42; s.movementType = ScrollRect.MovementType.Clamped; s.inertia = false; var ba = Kit.Zone("Ascenseur", p, new(0, 0), new(0, 1), new(460 + L + 34, 56), new(460 + L + 42, -56)); ba.Fond(new(1, 1, 1, .06f), 4, true); var po = Kit.Plein("Poignee", ba); var pi = po.Fond(new(1, 1, 1, .32f), 4, true); var sb = ba.gameObject.AddComponent<Scrollbar>(); sb.handleRect = po; sb.targetGraphic = pi; sb.direction = Scrollbar.Direction.BottomToTop; s.verticalScrollbar = sb; s.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide; c.anchoredPosition = new(0, haut);
    }
    Liste qualite;
    void Origine()
    {
        var A = Reglages.A; var o = new Reglages(); if (onglet == 0) { A.Adapter(); A.avis = false; A.fluide = true; A.synchro = o.synchro; A.champ = o.champ; A.luminosite = 1; A.plein = 1; A.largeur = A.hauteur = 0; } else if (onglet == 1) { A.general = o.general; A.voix = o.voix; A.musique = o.musique; A.ambiance = o.ambiance; A.bruitages = o.bruitages; A.muetFond = true; } else if (onglet == 2) { A.souris = 1; A.inverser = false; A.vibration = true; Touches.Origine(); } else { A.sousTitres = true; A.tailleTexte = 1; A.fondTexte = o.fondTexte; A.balancement = o.balancement; A.aide = A.flux = A.guide = true; } Reglages.Appliquer();
    }
    IEnumerator Armer(Geste g, Text t) { if (Manette.Active) yield break; /* une touche du clavier se choisit au clavier */ yield return null; ecoute = g; texteEcoute = t; t.text = "Appuyer sur une touche…"; t.color = Kit.Or; }
    void Ecouter()
    {
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape) && ecoute != Geste.Pause) { ecoute = null; Parametres(((RectTransform)page.Find("Vue/Contenu")).anchoredPosition.y); return; }
        foreach (KeyCode k in Enum.GetValues(typeof(KeyCode))) if (k < KeyCode.Mouse0 && k != KeyCode.None && Input.GetKeyDown(k)) { Touches.Donner(ecoute.Value, k); ecoute = null; Parametres(((RectTransform)page.Find("Vue/Contenu")).anchoredPosition.y); return; }
    }

    // ------------------------------------------------------------------ crédits
    RectTransform roule;
    void Credits()
    {
        var p = Ouvrir("Credits", .95f); var v = Kit.Zone("Vue", p, new(.5f, 0), new(.5f, 1), new(-620, 0), new(620, 0)); v.gameObject.AddComponent<RectMask2D>(); roule = Kit.Cadre("Texte", v, 0, 0, 1240, 4000); roule.anchoredPosition = new(0, -760); float y = 0;
        void Logo(Texture2D t, float h, bool blanc) { float l = h * t.width / t.height; if (blanc) { var f = Kit.Cadre("Fond", roule, 620 - l / 2 - 40, y, l + 80, h + 56); f.Fond(Color.white, 20); Image(f, t, 40, 28, h); y += h + 56 + 40; } else { Image(roule, t, 620 - l / 2, y, h); y += h + 30; } }
        void T(string t, int s, Color c, bool g, float h) { Kit.Cadre("T", roule, 0, y, 1240, h).Texte(t, s, c, TextAnchor.UpperCenter, g); y += h; }
        Logo(logoClub, 300, false); T("Un projet pour le Club Informatique de l'IST", 32, Kit.Blanc, true, 90); Logo(logoIst, 210, false); T("Institut Supérieur de Technologies, Ouagadougou, Burkina Faso", 28, Kit.Blanc, true, 110); Logo(logoDedsec, 330, false); T("Conçu et réalisé par DEDSEC TECHNOLOGIES", 32, Kit.Blanc, true, 56); T("Bonsa Abdul Rachid, CIO de DEDSEC", 28, Kit.Or, false, 110);
        foreach (var l in (credits ?? "").Split('\n')) { if (l.StartsWith("# ")) { y += 34; T(l[2..], 28, Kit.Or, true, 50); } else T(l, 22, Kit.Gris, false, l.Length > 110 ? 60 : 32); } y += 60; T("Merci d'avoir joué.", 34, Kit.Blanc, true, 200); Kit.Bouton(p, 96, 984, 220, 56, "Retour", Revenir, false, 24);
    }

    // ------------------------------------------------------------------ bilan
    public void Bilan(string badge, int propre, (string nom, string valeur, bool bien)[] lignes, string[] retenir)
    {
        Figer(true); Musiques.Fanfare("mus_reussite"); retour.Clear(); vue.Cacher(true); var p = Ouvrir("Bilan", .93f); Kit.Cadre("Titre", p, 96, 72, 1200, 70).Texte("Prologue terminé", 54, Kit.Blanc, TextAnchor.MiddleLeft, true); Kit.Cadre("Sous", p, 96, 146, 1200, 40).Texte("Demain à 8 h, quarante personnes auront du réseau.", 26, Kit.Gris);
        var g = Kit.Cadre("Note", p, 96, 236, 420, 560); g.Fond(Kit.Encre, 18); Kit.Cadre("N", g, 0, 56, 420, 150).Texte(propre.ToString(), 132, propre >= 80 ? Kit.Or : Kit.Blanc, TextAnchor.MiddleCenter, true); Kit.Cadre("Sur", g, 0, 212, 420, 40).Texte("Propreté du travail, sur 100", 22, Kit.Gris, TextAnchor.MiddleCenter); var ra = Kit.Cadre("Rail", g, 48, 276, 324, 8); ra.Fond(new(1, 1, 1, .12f), 4); Kit.Zone("Plein", ra, Vector2.zero, new(propre / 100f, 1), Vector2.zero, Vector2.zero).Fond(Kit.Or, 4); Kit.Cadre("Badge", g, 48, 340, 324, 40).Texte("BADGE OBTENU", 18, Kit.Gris, TextAnchor.MiddleCenter, true); Kit.Cadre("Nom", g, 24, 380, 372, 60).Texte(badge, 32, Kit.Or, TextAnchor.MiddleCenter, true);
        float y = 0; var c = Kit.Cadre("Lignes", p, 556, 236, 760, 560); foreach (var (n, v, b) in lignes) { var l = Kit.Cadre("Ligne", c, 0, y, 760, 72); l.Fond(new(1, 1, 1, .04f), 10); Kit.Cadre("Point", l, 22, 30, 12, 12).Fond(b ? new Color(.36f, .82f, .50f) : Kit.Rouge, 6); Kit.Cadre("Nom", l, 52, 0, 430, 72).Texte(n, 23, Kit.Blanc); Kit.Cadre("Valeur", l, 440, 0, 296, 72).Texte(v, 23, Kit.Blanc, TextAnchor.MiddleRight, true); y += 81; }
        var r = Kit.Cadre("Retenir", p, 1356, 236, 468, 560); r.Fond(Kit.Encre, 18); Kit.Cadre("T", r, 32, 26, 404, 40).Texte("À retenir", 26, Kit.Or, TextAnchor.MiddleLeft, true); Kit.Cadre("L", r, 32, 82, 404, 460).Texte(string.Join("\n\n", retenir), 21, Kit.Blanc, TextAnchor.UpperLeft);
        Aventure.PrologueFini = true; var suite = Aventure.Prochain; if (suite != null) { Kit.Cadre("Suite", p, 96, 820, 1700, 40).Texte($"La suite : lundi, 7 h 30, à la Maison du Réseau. Niveau {suite.n} : {suite.titre}.", 24, Kit.Or); Kit.Bouton(p, 96, 880, 420, 66, "Continuer l'aventure", () => { Reglages.Garder(); Suite(suite.n); }, true); }
        Kit.Bouton(p, 556, 880, 360, 66, "Rejouer le prologue", () => { Sauvegarde.EnCours = new Sauvegarde { heros = vue.Heros, prenom = vue.Prenom }; Reprise = 0; Recharger(true); }); Kit.Bouton(p, 940, 880, 376, 66, "Continuer la visite", () => { vue.Cacher(false); Continuer(); }); Kit.Bouton(p, 1356, 880, 468, 66, "Revenir à l'accueil", () => Recharger(false), suite == null);
    }
}

/// Fond qui s'efface vers la droite, pour lire le menu sans cacher le club.
public class Degrade : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper h) { h.Clear(); var r = rectTransform.rect; float[] x = { 0, .55f, .8f, 1 }, a = { .92f, .80f, .38f, 0 }; for (int i = 0; i < 4; i++) { Color32 k = new Color(color.r, color.g, color.b, a[i]); h.AddVert(new Vector3(Mathf.Lerp(r.xMin, r.xMax, x[i]), r.yMin), k, Vector2.zero); h.AddVert(new Vector3(Mathf.Lerp(r.xMin, r.xMax, x[i]), r.yMax), k, Vector2.zero); if (i > 0) { int n = 2 * i; h.AddTriangle(n - 2, n - 1, n + 1); h.AddTriangle(n - 2, n + 1, n); } } }
}
