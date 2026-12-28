using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

/// Le prologue, scène par scène (document 03). Les cinq personnages que l'on croise sont dans les lieux ; le héros, lui, ne se voit jamais : le jeu est à la première personne.
public class Prologue : MonoBehaviour
{
    public Main main; public Affichage vue; public ReseauClub reseau; public PorteBattante porteLocal; public PorteCoffret coffret; public TesteurCable testeur; public GameObject lotTesteur; public Branchement coupe, croise; public GameObject etiquette; public UniteCentrale[] postes; public Imprimante imprimante; public Texture horsLigne, enLigne; public Bounds local, bac; public Element loge;
    public float vitesse = 6.5f; // minutes d'histoire par minute de jeu : 4 h 40 d'histoire en 43 minutes, durée du document 03
    public int Scene { get; private set; } public bool Fini { get; private set; } public int SansTest { get; private set; } public int CoupuresCourant { get; private set; } public float HeureFin { get; private set; }
    public const int Voulus = 20; const string Gard = "Le gardien", Ment = "Le Mentor", Mb1 = "Le membre à la lampe", Mb2 = "Le membre du club"; public Personnage presidente, membre1, membre2, mentore, gardien; public Texture portraitElle, portraitLui; public Vector3[] versLocal, dansLocal, versCouloir; public Vector3 baie; public Vector3 pointLoge; public CableSouple modele; public Transform clavierAssis; // presidente : le Mentor, qui accompagne le joueur ; mentore : ancien personnage, gardé pour le film
    public Ecrans ecrans; public static readonly string[] Titres = { "Demain, 8 heures", "Demain, 8 heures", "Le local technique", "Le courant", "Les quatre derniers ports", "Le poste muet", "Au propre", "Bilan" };
    readonly List<string> notes = new(); readonly HashSet<string> vus = new(); readonly HashSet<Branchement> pris = new(), testes = new(); readonly Dictionary<int, Branchement> avant = new(); readonly Dictionary<Branchement, string> etiquettes = new(); readonly bool[] ligne = new bool[23]; Branchement dernier; int priseLue; bool carnetVu, pret; float prochain; Branchement[] cordons;

    // ------------------------------------------------------------------ état du brassage
    /// Port du switch atteint depuis le port n du panneau, 0 sinon.
    public int Vers(int n, out Branchement b) { var p = reseau.panneau[n - 1]; b = p.Enclenche ? p.Cordon : null; if (!b) return 0; var q = b.Port(1 - p.Bout); return q && q.Enclenche ? Array.IndexOf(reseau.ports, q) + 1 : 0; }
    public bool EnLigne(int n) { int k = Vers(n, out _); return k > 0 && reseau.EtatPort(k) == ReseauClub.Lien.Actif; }
    public int Postes { get { int k = 0; for (int n = 1; n <= Voulus; n++) if (EnLigne(n)) k++; return k; } }
    IEnumerable<(int n, int k, Branchement b)> Brassage() { for (int n = 1; n <= 24; n++) { int k = Vers(n, out var b); if (k > 0) yield return (n, k, b); } }
    static bool Bleu(Branchement b, Branchement croise) => b.rj45A && b.rj45B && b != croise; static float L(Branchement b) => b.GetComponent<CableSouple>().longueur; static string Lg(Branchement b) { float l = L(b); return l < .6f ? "0,5 m" : l < 1.2f ? "1 m" : "2 m"; }
    static string Texte(int n, int k) => $"P{n:00}-{k:00}"; bool Etiquete(int n, int k, Branchement b) => etiquettes.TryGetValue(b, out var t) && t == Texte(n, k);

    /// Les essais de gestes et les mesures se font sans l'histoire.
    void Awake() { var a = Environment.GetCommandLineArgs(); if (a.Contains("-essai") || a.Contains("-mesure") || a.Contains("-calme") || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CALME_DIR")) || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ESSAI_DIR"))) { lotTesteur.SetActive(false); vue.muet = true; if (mentore) mentore.gameObject.SetActive(false); if (a.Contains("-mesure")) Remettre16(); enabled = false; } }
    void Start()
    {
        main.Numero = p => { int i = Array.IndexOf(reseau.murales, p); if (i < 0) i = Array.IndexOf(reseau.panneau, p); if (i < 0) i = Array.IndexOf(reseau.ports, p); return i + 1; };
        Remettre16(); cordons = FindObjectsByType<Branchement>(FindObjectsSortMode.None).Where(b => !b.portA).OrderBy(b => b.name).ToArray(); reseau.acceleration = HeureJeu.Vitesse = vitesse; porteLocal.verrouillee = true; lotTesteur.SetActive(false); Branchement.Recenser(); foreach (var p in postes) { p.ecran.contenu = horsLigne; p.Alimenter(true); } if (imprimante) imprimante.Allumer(true);
        main.Vu += (e, n) => { if (vus.Add(e.nom) && Scene == 2 && cherches.Contains(e.nom)) Noter($"{e.nom} : {e.role}"); if (e.nom.StartsWith("Prise réseau") && n > 0) priseLue = n; if (e.nom.StartsWith("Panneau") && n > 0) portLu = n; }; main.EtiqueterPossible = b => Scene >= 6 && !Fini && Ou(b, out int n, out int k) && (!Etiquete(n, k, b) || Depasse(b) && L(b) < 1.2f); coffret.gene = () => Brassage().Any(x => Depasse(x.b)); main.Etiqueter += Poser; vue.carnet = Carnet; vue.CarnetVu += () => carnetVu = true; reseau.Demarrage += p => { if (p == ReseauClub.Phase.Eteint && pret) { CoupuresCourant++; vue.Dire("Vous", "Le switch s'est éteint. Il faut tout redémarrer."); } }; if (clavierAssis) { membre1.clavier = clavierAssis; membre1.Tenir(Posture.Clavier); } foreach (var p in Gens) { p.regarde = main.oeil.transform; var moi = p; if (p != gardien && !p.GetComponent<Element>()) { var e = p.gameObject.AddComponent<Element>(); e.nom = p.nom; e.geste = "Parler"; e.agir = () => Causer(moi); } p.gene = q => Proche(q, transform.position) || Gens.Any(o => o != moi && o.gameObject.activeSelf && Proche(q, o.transform.position)); } mentore.gameObject.SetActive(false); vue.aLaParole = Parole; vue.presence = Presence; vue.tait = q => { var p = Qui(q); if (p) p.Taire(); }; suite = Accompagnateur.Creer(presidente, main.transform); Plan.Creer(new Rect(-13.4f, -8.6f, 26.4f, 14), main.transform); guide = gameObject.AddComponent<Guide>(); guide.Naitre(vue.Racine, main); guide.vise = Viser; guide.mentor = () => presidente.gameObject.activeInHierarchy ? presidente.transform.position : null; guide.Relance += () => { if (++relances % 2 == 0 && !vue.Parle && !main.pilote && consigne != null && Presence(Ment, false) == 0) vue.Dire(Ment, consigne); };
        StartCoroutine(Jouer());
    }
    IEnumerable<Personnage> Gens => new[] { presidente, membre1, membre2, mentore, gardien }; static bool Proche(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).sqrMagnitude < .5f * .5f; }
    Personnage Qui(string q) => q switch { Gard => gardien, Ment => presidente, Mb1 => membre1, Mb2 => membre2, _ => null };
    /// On ne parle qu'à quelqu'un qui est là : près, et dans la même pièce. Le Mentor attend qu'on revienne ; les autres n'insistent pas.
    int Presence(string q, bool parle)
    {
        var p = Qui(q); if (!p) return 0; if (!p.gameObject.activeInHierarchy) return 2; Vector3 o = main.oeil.transform.position, t = p.tete.position; float d = Vector3.Distance(o, t); bool ici = Piece(o) == Piece(t); bool ok = parle ? d < 9 && (ici || d < 6) : d < (p == gardien ? 6 : 7) && (ici || d < 3.5f); return ok ? 0 : p == presidente ? 1 : 2;
    }
    /// Celui qui parle bouge ; les autres se taisent.
    string Parole(string q, float duree, string t0) { if (q == "Vous") return string.IsNullOrEmpty(vue.Prenom) ? q : vue.Prenom; var p = Qui(q); if (!p) return q; foreach (var x in Gens) x.Taire(); p.Dire(duree - .3f, t0); Jouer(p, t0); return q; }
    /// L'humeur et le geste qui vont avec la réplique.
    void Jouer(Personnage p, string t)
    {
        bool A(string s) => t.Contains(s); p.humeur = A("pas de réseau") || A("tout débranché") || A("reste éteint") || A("un seul fil est coupé") ? Humeur.Soucieux : A("!") || A("repas") || A("moitié") || A("lampe") || A("chance") || A("bien") || A("Courage") || A("en ligne") ? Humeur.Content : A("hasard") || A("sans tester") || A("rat") || A("ferme à") || A("Demain 8 h") ? Humeur.Serieux : Humeur.Neutre;
        Vector3 Voir(Transform t) => Guide.Sur(t, "").Value.p; if (A("Ça, c'est le panneau")) p.Faire(Signe.Montrer, 2.6f, Voir(reseau.panneau[11].transform)); else if (A("Ça, c'est le switch") || A("Regarde le voyant")) p.Faire(Signe.Montrer, 2.6f, Voir(FaceSwitch)); else if (A("Ça, c'est le bandeau")) p.Faire(Signe.Montrer, 2.6f, bandeauTouche); else if (A("ce sont les cordons") || A("cordon bleu dans le bac")) p.Faire(Signe.Montrer, 2.6f, bac.center); else if (A("l'écran de ce poste")) p.Faire(Signe.Montrer, 2.6f, postes.OrderBy(x => Vector3.Distance(x.transform.position, p.transform.position)).First().ecran.transform.position + Vector3.up * .3f); else if (A("au bout du couloir")) p.Faire(Signe.Montrer, 2.4f, porteLocal.transform.position + Vector3.up * 1.4f); else if (A("sur l'étagère")) p.Faire(Signe.Montrer, 2.6f, lotTesteur.transform.position + Vector3.up * .1f);
        else if (A("au hasard") || A("Je ne touche plus") || A("Pas vingt-deux")) p.Faire(Signe.Non); else if (A("Continue") || A("Ça marche") || A("C'est noté") || A("en ligne") || A("On est avec toi") || A("c'était bien")) p.Faire(Signe.Oui);
    }
    /// Parler à quelqu'un : une réplique qui dépend de la personne et du moment.
    int causes; void Causer(Personnage p)
    {
        if (vue.Parle || Fini) return; string q = p == gardien ? Gard : p == membre1 ? Mb1 : p == membre2 ? Mb2 : Ment; string[] l = q == Ment ? new[] { consigne ?? Paroles.De("ment_p32"), Paroles.De("ment_p31"), "Prends ton temps. Un câble bien posé, on n'y revient pas." } : p == gardien ? HeureJeu.Minutes > 20 * 60 ? new[] { "Encore là ? Vous allez dormir ici.", "La clé, vous me la rapportez." } : new[] { "Bonsoir. Je ferme à 22 heures. Pas 22 heures 5.", "La clé, vous me la rapportez." } : p == membre1 ? new[] { "Moi, je tiens la lampe. C'est un vrai travail, hein.", "Si ça marche, je dirai que c'est grâce à la lampe.", "Courage, chef. On est avec toi." } : new[] { "Je ne touche plus à rien, promis.", "Il paraît que chaque prise a son numéro. Je ne savais même pas." }; vue.Dire(q, l[causes++ % l.Length]);
    }
    int Piece(Vector3 p) { float x = p.x + 13, y = 5 - p.z; return y > 9 ? 1 : x > 21 ? 3 : 2; } // plan : couloir et hall, local, salle
    static readonly HashSet<string> cherches = new() { "Panneau de brassage", "Switch", "Bandeau de prises", "Bac à cordons" }; int portLu;
    void Noter(string t) { if (!notes.Contains(t)) notes.Add(t); }
    bool Ou(Branchement b, out int n, out int k) { foreach (var x in Brassage()) if (x.b == b) { n = x.n; k = x.k; return true; } n = k = 0; return false; }

    void Update()
    {
        var t = main.Tenu; if (t != dernier) { dernier = t; if (t && Bleu(t, croise) && Scene == 4 && !equipe.Contains(t) && !t.Port(0) && !t.Port(1) && pris.Add(t) && pris.Count == 3 && !pris.Contains(coupe)) { (t.coupure, coupe.coupure) = (coupe.coupure, t.coupure); coupe = t; } } // le cordon coupé passe forcément par la main du joueur
        if (Time.time < prochain) return; prochain = Time.time + .25f;
        for (int n = 1; n <= 21; n++) { bool o = EnLigne(n); if (o == ligne[n]) continue; ligne[n] = o; if (pret) Reagir(o); var e = postes[n - 1].ecran; e.contenu = o ? enLigne : horsLigne; e.Afficher(postes[n - 1].Allume); }
        foreach (var p in Gens) Laisser(p); if (calme > 0 && Time.time > calme) { calme = 0; if (!vue.Parle) foreach (var p in Gens) p.humeur = Humeur.Neutre; }
        if (lotTesteur.activeSelf) { var m = testeur.Lue; if (testeur.Allume && m.branche && m.adaptateur && testeur.port.Cordon) testes.Add(testeur.port.Cordon); }
foreach (var (n, _, b) in Brassage()) { if (avant.TryGetValue(n, out var vieux) && vieux != b && Scene is (4 or 5) && !testes.Contains(vieux)) SansTest++; avant[n] = b; } // cordon remplacé sur un port sans être passé au testeur
    }

    float calme; readonly Dictionary<Personnage, (Vector3 ou, Vector3 face, Vector3 va)> places = new();
    /// Un poste arrive en ligne ou tombe : ceux qui sont dans la pièce le montrent.
    void Reagir(bool bien) { if (vue.Parle) return; foreach (var p in Gens) if (p.gameObject.activeSelf && !p.EnMarche && Vector3.Distance(p.transform.position, main.oeil.transform.position) < 14) { p.humeur = bien ? Humeur.Content : Humeur.Soucieux; if (bien && !p.EstAssis) p.Faire(Signe.Oui, 1.2f); } calme = Time.time + 4; }
    /// On ne pousse pas les gens : trop près, la personne fait un pas de côté là où c'est libre, puis revient quand on s'éloigne.
    void Laisser(Personnage p)
    {
        if (!p || !p.gameObject.activeInHierarchy || p.EstAssis || main.pilote || p == presidente && suite.EnRoute) return; Vector3 a = p.transform.position, j = transform.position; j.y = a.y; float d = Vector3.Distance(a, j);
        if (places.TryGetValue(p, out var l)) { if (p.EnMarche) return; if (Vector3.Distance(a, l.va) > .25f) { places.Remove(p); return; } /* l'histoire l'a envoyé ailleurs */ if (d > 2.4f && Vector3.Distance(j, l.ou) > 1.6f) { p.Aller(new[] { l.ou }, l.face); places.Remove(p); } return; }
        if (p.EnMarche || d > .72f || p.Tenue != Posture.Debout) return; var vers = (a - j).normalized; var cote = Vector3.Cross(Vector3.up, vers); foreach (var u in new[] { cote, -cote, vers }) { var b = a + u * .7f; if (Physics.CheckCapsule(b + Vector3.up * .35f, b + Vector3.up * 1.5f, .24f, ~0, QueryTriggerInteraction.Ignore) || Physics.Linecast(a + Vector3.up * .9f + u * .3f, b + Vector3.up * .9f, ~0, QueryTriggerInteraction.Ignore) || !Physics.Raycast(b + Vector3.up * .5f, Vector3.down, .7f)) continue; places[p] = (a, p.transform.forward, b); p.Aller(new[] { b }, (j - b).normalized); return; }
    }

    // ------------------------------------------------------------------ scènes
    IEnumerator Attendre(Func<bool> f) { while (!f()) yield return null; }
    bool DansLocal => local.Contains(main.oeil.transform.position);

    Accompagnateur suite; Guide guide; Func<Guide.Cible?> ou; bool resteEcouter; string consigne; int relances; readonly List<Branchement> equipe = new(); public IReadOnlyList<Branchement> Equipe => equipe; public const int Miens = 4; // les ports que le joueur câble lui-même : 1 à 4
    void Mentor(params string[] ids) { foreach (var i in ids) { consigne = Paroles.De(i); vue.Dire(Ment, consigne); } }
    /// Une chose à faire : quoi, comment, et où. On passe à la suite quand c'est fait et que le Mentor a fini sa phrase.
    IEnumerator Faire(Func<bool> f, Func<string> but, Func<string> comment, Func<Guide.Cible?> cible, bool ecoute = false)
    {
        ou = cible; string a = null, c = null; float n = 0; while (true)
        {
            bool fait = f(); if (fait && (!ecoute || !vue.Parle)) break; resteEcouter = fait; if (Time.time >= n) { n = Time.time + .12f; string b = fait ? "Écouter le Mentor" : but(), h = fait ? $"{Touches.Nom(Geste.Suivante)} : passer à la suite" : comment?.Invoke(); if (b != a || h != c) { if (b != a) guide.Avance(); vue.Fixer(a = b, c = h); } } yield return null;
        }
        resteEcouter = false; ou = null; guide.Avance();
    }
    IEnumerator Ecouter() => Faire(() => true, null, null, null, true);
    Guide.Cible? Viser()
    {
        if ((resteEcouter || ou == null) && vue.AttendQui == Ment) return new Guide.Cible(presidente.tete.position, "Le Mentor", .4f); return resteEcouter ? null : ou?.Invoke();
    }
    static Guide.Cible? Sur(Transform t, string nom) => Guide.Sur(t, nom);
    static Guide.Cible? Port(PortRJ45 p, string nom) => p ? new Guide.Cible(p.transform.position, nom, .035f) : null;
    static Vector3 Bout(Branchement b, int e) { var c = b.GetComponent<CableSouple>(); return (e == 0 ? c.boutA : c.boutB).TransformPoint(0, .003f, -.02f); }

    /// Les cordons que l'équipe a déjà remis : du port 5 au port 20, rangés et étiquetés.
    void Remettre16()
    {
        if (!modele || equipe.Count > 0) return; var pere = new GameObject("Cordons_equipe").transform; for (int n = Miens + 1; n <= Voulus; n++)
        {
            var c = Instantiate(modele, pere); c.name = $"Equipe_{n:00}"; c.longueur = .4107f; c.gameObject.SetActive(true); var b = c.GetComponent<Branchement>(); b.coupure = new float[8]; PortRJ45 p = reseau.panneau[n - 1], q = reseau.ports[n - 1]; c.boutA.SetPositionAndRotation(p.transform.position, p.transform.rotation); c.boutB.SetPositionAndRotation(q.transform.position, q.transform.rotation); Ranger(b); b.Restaurer(0, p); b.Restaurer(1, q); equipe.Add(b); Coller(b, Texte(n, n)); etiquettes[b] = Texte(n, n);
        }
    }

    /// Le prochain geste du brassage : quel port, quel bout, et où le brancher.
    (string but, string comment, Guide.Cible? c) Brasser()
    {
        bool Mauvais(Branchement b) => b == croise || b == coupe && testes.Contains(coupe); int n = 0; Branchement faux = null; for (int i = 1; i <= Voulus && n == 0; i++) { int k = Vers(i, out var b); if (k == 0) n = i; else if (Mauvais(b)) { n = i; faux = b; } } var t = main.Tenu;
        if (n == 0) return ("Attendre le voyant vert", "Orange : le port s'ouvre. Vert : le lien marche", null); string but = $"Relier le port {n:00} du panneau au port {n:00} du switch";
        if (t && Mauvais(t) && !t.Port(1 - main.BoutTenu)) return (but, t == croise ? "Le cordon rouge est croisé : clic pour le poser, prends un bleu" : "Celui-ci est coupé : clic pour le poser, prends-en un autre", new Guide.Cible(bac.center, "Bac à cordons", .5f));
        if (faux && !t) return ($"Retirer le mauvais cordon du port {n:00}", "Vise sa fiche et clique : l'ergot se presse, la fiche sort", new Guide.Cible(Bout(faux, faux.Port(0) ? 0 : 1), "Débrancher ici", .04f));
        if (!t)
        {
            foreach (var b in cordons) { if (equipe.Contains(b) && b.Port(0) && b.Port(1) || Mauvais(b) || !Bleu(b, croise) || Main.AuBras(b)) continue; bool x = b.Port(0) && b.Enclenche(0), y = b.Port(1) && b.Enclenche(1); if (x == y || testeur.port.Cordon == b) continue; return (but, $"{Touches.Nom(Geste.Changer)} : reprendre l'autre bout de ce cordon", new Guide.Cible(Bout(b, x ? 1 : 0), "L'autre bout", .05f)); }
            var pr = cordons.Where(b => Bleu(b, croise) && !Mauvais(b) && !b.Port(0) && !b.Port(1) && !Main.AuBras(b)).OrderBy(b => L(b) < .6f ? 0 : L(b) < 1.2f ? 1 : 2).ThenByDescending(b => { var p = b.GetComponent<CableSouple>().Points; return Mathf.Round(p[p.Length / 2].y * 50); }).FirstOrDefault(); if (!pr) return (but, "Prends un cordon bleu dans le bac", new Guide.Cible(bac.center, "Bac à cordons", .5f)); var q = pr.GetComponent<CableSouple>().Points; return (but, "Prends un cordon bleu : vise-le et clique", new Guide.Cible(q[q.Length / 2], "Un cordon bleu", .14f));
        }
        var o = t.Port(1 - main.BoutTenu); int m = o ? Array.IndexOf(reseau.panneau, o) : -1; if (m >= 0) { int k = !reseau.ports[m].Cordon ? m : Array.FindIndex(reseau.ports, x => !x.Cordon); return ($"Relier le port {m + 1:00} du panneau au port {k + 1:00} du switch", $"Vise le port {k + 1:00} du switch et garde le clic enfoncé jusqu'au déclic", Port(reseau.ports[k], $"Switch, port {k + 1:00}")); }
        return (but, $"Vise le port {n:00} du panneau et garde le clic enfoncé jusqu'au déclic", Port(reseau.panneau[n - 1], $"Panneau, port {n:00}"));
    }
    /// Du brassage au testeur : le prochain geste pour lire le cordon muet.
    (string but, string comment, Guide.Cible? c) Tester()
    {
        const string but = "Tester le cordon du poste muet"; var t = main.Tenu; bool T(int e) => coupe.Port(e) && (coupe.Port(e) == testeur.port || coupe.Port(e).adaptateurDistant); var loin = testeur.transform.parent.GetComponentsInChildren<PortRJ45>().FirstOrDefault(p => p.adaptateurDistant);
        for (int e = 0; e < 2; e++) if (coupe.Port(e) && !T(e) && !(t == coupe && main.BoutTenu == e)) return ("Débrancher le cordon du poste muet", "Vise sa fiche et clique : l'ergot se presse, la fiche sort", new Guide.Cible(Bout(coupe, e), "Débrancher ici", .04f));
        if (t && t != coupe) return (but, "Clic : pose ce cordon, ce n'est pas lui", new Guide.Cible(bac.center, "Bac à cordons", .5f));
        if (!t) { int e = T(0) ? 1 : 0; if (T(0) && T(1)) return (but, "Lis les huit fils sur l'écran du testeur", Sur(testeur.transform, "Testeur")); return (but, "Reprends ce cordon : vise sa fiche et clique", new Guide.Cible(Bout(coupe, e), "Le cordon à tester", .06f)); }
        bool pris = testeur.port.Cordon == coupe; return (but, pris ? "L'autre bout va dans l'adaptateur : garde le clic enfoncé" : "Branche ce bout dans le testeur : garde le clic enfoncé", Port(pris ? loin : testeur.port, pris ? "Adaptateur" : "Testeur"));
    }
    IEnumerator Suivre(Func<bool> f, Func<(string but, string comment, Guide.Cible? c)> g, bool ecoute = false) { var r = g(); float n = 0; (string, string, Guide.Cible?) Lire() { if (Time.time >= n) { n = Time.time + .1f; r = g(); } return r; } return Faire(f, () => Lire().Item1, () => Lire().Item2, () => Lire().Item3, ecoute); }

    IEnumerator Jouer()
    {
        yield return null; int R = 0; if (ecrans && ecrans.enabled) { yield return Attendre(() => ecrans.EnJeu); R = Ecrans.Reprise; HeureJeu.Regler(HeureJeu.Debut); if (R > 0) { yield return null; Remettre(Sauvegarde.EnCours); } }
        else { var jo = main.GetComponent<Joueur>(); bool b0 = jo.bloque; jo.bloque = true; Joueur.Capturer(false); vue.Choisir(portraitElle, portraitLui); yield return Attendre(() => !vue.Choisit); jo.bloque = b0 || main.pilote; if (!main.pilote) Joueur.Capturer(true); HeureJeu.Regler(HeureJeu.Debut); }
        var tab = bandeauTouche; if (R <= 1) {
        Etape(1); int ici = Enumerable.Range(0, 20).Where(i => i != 10).OrderBy(i => (postes[i].ecran.transform.position - main.transform.position).sqrMagnitude).First(); vue.Dire("Commandes", Manette.Active ? Manette.Commandes : $"{Touches.Nom(Geste.Avancer)} {Touches.Nom(Geste.Gauche)} {Touches.Nom(Geste.Reculer)} {Touches.Nom(Geste.Droite)} : marcher. Souris : regarder. Clic : prendre ou appuyer. Clic droit : voir de près."); Mentor("ment_p01"); vue.Dire(Mb2, "J'avais tout débranché dans le local, pour nettoyer. Je croyais bien faire."); Mentor("ment_p02");
        yield return Faire(() => vus.Contains("Écran du poste"), () => "Regarder l'écran du poste", () => "Avance vers le repère orange et mets le point blanc sur l'écran", () => Sur(postes[ici].ecran.transform, "L'écran du poste")); vue.Oublier(Ment); Noter("Les postes sont allumés, mais aucun n'a de réseau."); Mentor("ment_p03"); yield return Ecouter(); Mentor("ment_p04");
        yield return Faire(() => priseLue > 0, () => "Lire le numéro de la prise murale", () => "Approche de la prise, au mur, et vise-la", () => Sur(reseau.murales[ici].transform, "La prise au mur")); vue.Oublier(Ment); Noter($"Les prises murales sont numérotées. J'ai lu la prise P{priseLue:00}."); Mentor("ment_p05"); yield return Ecouter(); Mentor("ment_p06"); carnetVu = false;
        yield return Faire(() => carnetVu && !vue.CarnetOuvert, () => vue.CarnetOuvert ? "Refermer le carnet" : "Ouvrir le carnet", () => $"Touche {Touches.Nom(Geste.Carnet)}", null); vue.Oublier(Ment); }

        if (R <= 2) {
        Etape(2); Mentor("ment_p07"); suite.Mener(pointLoge, gardien.transform.position); bool cle = false; loge.geste = "Clic : demander la clé du local"; loge.agir = () => { Sons.Jouer("cles", .8f); cle = true; loge.geste = null; loge.agir = null; };
        yield return Faire(() => cle, () => "Demander la clé au gardien", () => "Suis le Mentor jusqu'à la loge, vise-la et clique", () => Sur(loge.transform, "La loge du gardien")); vue.Oublier(Ment); porteLocal.verrouillee = false; vue.Dire(Gard, "La dernière fois qu'on a ouvert ici, c'était pour chercher un rat. Fermez bien en sortant."); Noter("Le gardien ferme le bâtiment à 22 h."); Mentor("ment_p08"); suite.Mener(dansLocal[^1], baie);
        yield return Faire(() => DansLocal, () => "Entrer dans le local technique", () => "Au bout du couloir. Garde le clic enfoncé sur la porte pour la pousser", () => Sur(porteLocal.transform, "Le local technique")); vue.Oublier(Ment); Mentor("ment_p09"); vus.RemoveWhere(cherches.Contains);
        yield return Faire(() => coffret.Angle > 50, () => "Ouvrir le coffret", () => coffret.verrouillee ? "Vise la porte et clique : la clé tourne" : "Garde le clic enfoncé sur la porte", () => Sur(coffret.porte, "Le coffret"));
        foreach (var (nom, but, voix) in new[] { ("Panneau de brassage", "Regarder le panneau de brassage", "ment_p10"), ("Switch", "Regarder le switch", "ment_p11"), ("Bandeau de prises", "Regarder le bandeau de prises", "ment_p12"), ("Bac à cordons", "Regarder le bac à cordons", "ment_p13") }) { var el = FindObjectsByType<Element>(FindObjectsSortMode.None).First(x => x.nom == nom).transform; vus.Remove(nom); yield return Faire(() => vus.Contains(nom), () => but, () => "Mets le point blanc dessus, et écoute", () => Sur(el, nom)); Mentor(voix); yield return Ecouter(); }
        Mentor("ment_p14"); portLu = 0; float q0 = Time.time; yield return Faire(() => portLu == 7, () => "Montrer le port 07 du panneau", () => "Vise les ports du panneau : leur numéro s'affiche", () => Time.time - q0 > 22 ? Port(reseau.panneau[6], "Port 07") : null); vue.Oublier(Ment); Noter("La prise P07 de la salle arrive au port 07 du panneau. Même numéro des deux côtés."); Noter("Chemin : poste, prise murale, câble dans le mur, panneau, cordon, switch."); Mentor("ment_p15"); yield return Ecouter(); }

        if (R <= 3) {
        Etape(3); PriseSecteur[] secteur = FindObjectsByType<PriseSecteur>(FindObjectsSortMode.None); bool Mise() => secteur.Any(p => p.Fiche == reseau.ficheSwitch); Mentor("ment_p16");
        yield return Faire(Mise, () => "Brancher le cordon du switch sur le bandeau", () => main.Occupee ? "Vise une prise libre et garde le clic enfoncé. Clic droit : voir de près" : "Vise la fiche noire et clique pour la prendre", () => { if (!main.Occupee) return new Guide.Cible(reseau.ficheSwitch.position, "La fiche du switch", .07f); var l = secteur.Where(p => !p.Fiche && p.bandeau == Bandeau).OrderBy(p => (p.transform.position - Bandeau.transform.position).sqrMagnitude).FirstOrDefault(); return l ? new Guide.Cible(l.transform.position, "Une prise libre", .06f) : null; }); vue.Oublier(Ment); if (!reseau.Alimente) Mentor("ment_p17");
        yield return Faire(() => reseau.Alimente, () => Mise() ? "Allumer le bandeau" : "Brancher le cordon du switch sur le bandeau", () => Mise() ? "Vise son interrupteur et clique" : "Vise la fiche noire et clique pour la prendre", () => Mise() ? new Guide.Cible(tab, "L'interrupteur", .05f) : new Guide.Cible(reseau.ficheSwitch.position, "La fiche du switch", .07f)); vue.Oublier(Ment); Mentor("ment_p18", "ment_p19");
        yield return Faire(() => reseau.Etat == ReseauClub.Phase.Pret, () => !reseau.Alimente ? "Rendre le courant au switch" : "Attendre que le switch soit prêt", () => !reseau.Alimente ? "Rebranche sa fiche et allume le bandeau" : reseau.Etat == ReseauClub.Phase.Autotest ? "Il se teste : tous ses voyants s'allument" : "Il charge son programme : SYST clignote", () => Sur(FaceSwitch, "Le switch"), true); pret = true; Noter("Voyant SYST vert fixe : le switch est prêt. Aucun port allumé tant que rien n'est branché."); }

        pret = true; bool Muet() { foreach (var x in Brassage()) if (x.b == coupe) return true; return false; }
        if (R <= 4) {
        Etape(4); Mentor("ment_p20", "ment_p21"); Noter("Voyant orange : le port s'ouvre. Vert : le lien marche."); float muet = 0, avantT = Time.time; bool un = false, vert = false;
        bool Fini4() { float dt = Time.time - avantT; avantT = Time.time; int faits = 0, bons = 0; for (int n = 1; n <= Miens; n++) { if (Vers(n, out _) > 0) faits++; if (EnLigne(n)) bons++; } if (!un && faits > 0) { un = true; vue.Oublier(Ment); Mentor("ment_p22"); } if (!vert && bons > 0) { vert = true; Mentor("ment_p23"); } muet = Muet() ? muet + dt : 0; return Postes >= Voulus || muet > 7 && reseau.Etat == ReseauClub.Phase.Pret && (faits >= Miens || muet > 60); }
        yield return Suivre(Fini4, Brasser); }

        if (R <= 5 && (Muet() || Postes < Voulus)) {
        Etape(5); vue.Oublier(Ment); if (Muet()) {
        Mentor("ment_p24"); yield return Ecouter(); lotTesteur.SetActive(true); Branchement.Recenser(); Noter("Testeur : un bout dans l'appareil, l'autre dans l'adaptateur, puis lire les huit fils."); vue.Dire(Ment, consigne = "Je pose mon testeur sur l'étagère. Un bout du cordon dans le testeur, l'autre dans l'adaptateur.");
        yield return Faire(() => testeur.Allume, () => "Allumer le testeur", () => main.Occupee ? "Clic : pose d'abord ce que tu tiens" : "Vise son bouton de marche et clique", () => new Guide.Cible(testeur.touches[(int)TesteurCable.Touche.Marche].GetComponentInChildren<Renderer>().bounds.center, "Le testeur", .03f));
        yield return Suivre(() => testes.Contains(coupe), Tester); vue.Oublier(Ment); int fil = Array.FindIndex(coupe.coupure, c => c > 0) + 1; Noter($"Cordon coupé : fil {fil} ouvert. À jeter."); vue.Dire(Ment, $"Fil {new[] { "", "un", "deux", "trois", "quatre", "cinq", "six", "sept", "huit" }[fil]} coupé. Celui-là, tu le mets de côté."); Mentor("ment_p25"); yield return Ecouter(); Mentor("ment_p26"); }
        yield return Suivre(() => Postes >= Voulus && !Brassage().Any(x => x.b == croise || x.b == coupe), Brasser); }

        Etape(6); vue.Oublier(Ment); vue.Dire(Ment, "Ça marche. Maintenant, fais en sorte que le prochain qui ouvre cette porte comprenne ce que tu as fait."); Mentor("ment_p27"); Branchement Nu() => Brassage().Where(x => !Etiquete(x.n, x.k, x.b)).Select(x => x.b).FirstOrDefault();
        yield return Faire(() => Postes >= Voulus && !Nu(), () => Postes < Voulus ? Brasser().but : $"Étiqueter tes cordons : {Miens - Mathf.Min(Miens, Brassage().Count(x => !Etiquete(x.n, x.k, x.b)))} sur {Miens}", () => Postes < Voulus ? Brasser().comment : main.Occupee ? "Clic : pose d'abord ce que tu tiens" : $"Vise la fiche et appuie sur {Touches.Nom(Geste.Ranger)}", () => { if (Postes < Voulus) return Brasser().c; var b = Nu(); return b ? new Guide.Cible(Bout(b, 0), "À étiqueter", .04f) : null; }); vue.Oublier(Ment); Noter("Chaque cordon porte le port du panneau, puis le port du switch."); Mentor("ment_p28");
        yield return Faire(() => coffret.Fermee, () => Brassage().Any(x => Depasse(x.b)) ? "Ranger le cordon qui dépasse" : "Fermer la porte du coffret", () => Brassage().Any(x => Depasse(x.b)) ? $"Vise sa fiche et appuie sur {Touches.Nom(Geste.Ranger)}" : "Garde le clic enfoncé sur la porte", () => { foreach (var x in Brassage()) if (Depasse(x.b)) return new Guide.Cible(Bout(x.b, 0), "Il dépasse", .04f); return Sur(coffret.porte, "La porte du coffret"); });

        Scene = 7; HeureFin = HeureJeu.Minutes; vue.Oublier(Ment); vue.Fixer("Écouter le Mentor", $"{Touches.Nom(Geste.Suivante)} : passer à la suite"); Mentor("ment_p29"); if (HeureFin < 21 * 60) Mentor("ment_p30"); vue.Dire(Ment, SansTest > 2 ? "Tu as encore changé trop de câbles sans tester. Lundi, 7 h 30, à l'atelier. On verra ce que tu vaux sans chance." : "Lundi, 7 h 30, à l'atelier. On verra ce que tu vaux sans chance.");
        resteEcouter = true; yield return Attendre(() => !vue.Parle); resteEcouter = false; vue.Fixer(null); Fini = true; if (ecrans && ecrans.enabled) { Sauvegarde.Effacer(); Bilans(); } else vue.Montrer("Bilan du prologue", Bilan());
    }
    Transform FaceSwitch => reseau.voyants.transform; Vector3 bandeauTouche => Bandeau.rendusTouche[0].bounds.center;

    // ------------------------------------------------------------------ partie gardée
    void Etape(int n) { Scene = n; if (ecrans && ecrans.enabled || Sauvegarde.Ailleurs != null) Garder(); }
    CableSouple CableSwitch => reseau.ficheSwitch.GetComponentInParent<CableSouple>();
    void Garder()
    {
        var s = Sauvegarde.EnCours ?? new Sauvegarde(); s.scene = Scene; s.heros = vue.Heros; s.prenom = vue.Prenom; s.minutes = HeureJeu.Minutes; s.heure = HeureJeu.Texte; s.notes = notes.ToArray(); s.vus = vus.ToArray(); s.priseLue = priseLue; s.sansTest = SansTest; s.coupures = CoupuresCourant; s.carnet = carnetVu; s.joueur = main.transform.position; s.lacet = main.transform.eulerAngles.y; s.porteCoffret = coffret.verrouillee ? -1 : coffret.Angle; s.porteLocal = porteLocal.Angle(0); s.porteLocalFermee = porteLocal.verrouillee; s.coupe = Sauvegarde.Cle(coupe.transform); s.coupure = (float[])coupe.coupure.Clone();
        s.fils = cordons.Select(b => { var f = Sauvegarde.Lever(b.GetComponent<CableSouple>(), b); f.teste = testes.Contains(b); f.etiquette = etiquettes.TryGetValue(b, out var t) ? t : null; return f; }).ToList(); s.secteur = Sauvegarde.Lever(CableSwitch, null); var p = FindObjectsByType<PriseSecteur>(FindObjectsSortMode.None).FirstOrDefault(x => x.Fiche == reseau.ficheSwitch); s.prise = p ? Sauvegarde.Cle(p.transform) : null; s.bandeau = Bandeau.ferme; s.Garder(); Sauvegarde.EnCours = s;
    }
    BandeauPrises Bandeau => FindObjectsByType<BandeauPrises>(FindObjectsSortMode.None).OrderBy(x => Vector3.Distance(x.transform.position, coffret.transform.position)).First();
    void Remettre(Sauvegarde s)
    {
        HeureJeu.Regler(s.minutes); notes.AddRange(s.notes); foreach (var v in s.vus) vus.Add(v); priseLue = s.priseLue; SansTest = s.sansTest; CoupuresCourant = s.coupures; carnetVu = s.carnet; var cc = main.GetComponent<CharacterController>(); cc.enabled = false; main.transform.position = s.joueur; cc.enabled = true; main.GetComponent<Joueur>().Regarder(s.lacet, 0); porteLocal.verrouillee = s.porteLocalFermee; for (int i = 0; i < porteLocal.vantaux.Length && !s.porteLocalFermee; i++) porteLocal.Placer(i, s.porteLocal); if (s.porteCoffret >= 0) coffret.Placer(s.porteCoffret);
        var pc = cordons.ToDictionary(b => Sauvegarde.Cle(b.transform)); var pp = FindObjectsByType<PortRJ45>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToDictionary(p => Sauvegarde.Cle(p.transform)); if (s.coupe != null && pc.TryGetValue(s.coupe, out var nc) && nc != coupe) { (nc.coupure, coupe.coupure) = (coupe.coupure, nc.coupure); coupe = nc; }
        foreach (var b in cordons) b.Detacher(); foreach (var f in s.fils) { if (!pc.TryGetValue(f.nom, out var b)) continue; var c = b.GetComponent<CableSouple>(); Sauvegarde.Remettre(f, c); if (!string.IsNullOrEmpty(f.a) && pp.TryGetValue(f.a, out var p0)) b.Restaurer(0, p0); if (!string.IsNullOrEmpty(f.b) && pp.TryGetValue(f.b, out var p1)) b.Restaurer(1, p1); if (f.teste) testes.Add(b); if (!string.IsNullOrEmpty(f.etiquette)) { Coller(b, f.etiquette); etiquettes[b] = f.etiquette; } }
        var cs = CableSwitch; Bandeau.ferme = s.bandeau; var pr = string.IsNullOrEmpty(s.prise) ? null : FindObjectsByType<PriseSecteur>(FindObjectsSortMode.None).FirstOrDefault(x => Sauvegarde.Cle(x.transform) == s.prise); foreach (var x in FindObjectsByType<PriseSecteur>(FindObjectsSortMode.None)) if (x.Fiche == reseau.ficheSwitch && x != pr) x.Debrancher(); if (s.secteur != null && s.secteur.points.Length > 6) Sauvegarde.Remettre(s.secteur, cs); if (pr && !pr.Fiche) pr.Brancher(reseau.ficheSwitch);
        if (s.scene >= 4) { reseau.Pas(reseau.autotest + reseau.chargement + 1); reseau.Pas(.2f); reseau.Pas(reseau.ecoute + 1); } foreach (var (n, _, b) in Brassage()) avant[n] = b;
        if (s.scene >= 6) { lotTesteur.SetActive(true); Branchement.Recenser(); } if (s.scene >= 3) suite.Poser(dansLocal[^1], baie);
    }
    void Bilans()
    {
        int h = Mathf.FloorToInt(HeureFin), br = Brassage().Count(), co = Brassage().Count(x => L(x.b) < .6f); ecrans.Bilan("Premier brassage", Proprete(), new[] { ("Postes en ligne", $"{Postes} sur {Voulus}", Postes >= Voulus), ("Heure de fin", $"{h / 60} h {h % 60:00}", HeureFin < 21 * 60), ("Cordons changés sans test", SansTest == 0 ? "aucun" : SansTest.ToString(), SansTest == 0), ("Cordons laissés hors du bac", AuSol().ToString(), AuSol() == 0), ("Brassages en cordon de 0,5 m", $"{co} sur {br}", co * 2 >= br), ("Coupures de courant du switch", CoupuresCourant.ToString(), CoupuresCourant == 0) },
            new[] { "Le chemin : poste, prise murale, câble dans le mur, panneau, cordon, switch.", "Le même numéro sur la prise et sur le panneau.", "Orange : le port s'ouvre. Vert : le lien marche.", "On teste un cordon avant de le changer.", "Une étiquette dit toujours les deux bouts." });
    }

    /// Vrai si le cordon sort du volume fermé par la porte (cotes du coffret, fiche 07).
    public bool Depasse(Branchement b) { var p = b.GetComponent<CableSouple>().Points; for (int i = 0; i < p.Length; i++) { var q = coffret.transform.InverseTransformPoint(p[i]); if (q.z > .434f || q.y < 0 || Mathf.Abs(q.x) > .30f) return true; } return false; }
    /// La main pousse le cordon dans le coffret : une boucle qui descend devant les montants, à la longueur du cordon ; la physique finit la pose.
    bool Ranger(Branchement b)
    {
        var c = b.GetComponent<CableSouple>(); var co = coffret.transform; Vector3 Sortie(Transform t) => co.InverseTransformPoint(t.TransformPoint(c.Ancre * .001f)); Vector3 A = Sortie(c.boutA), B = Sortie(c.boutB); float z = Mathf.Min(.425f, Mathf.Max(A.z, B.z) + .025f), xa = A.x, xb = B.x, s = xb >= xa ? 1 : -1; if (Mathf.Abs(xb - xa) < .064f) { float m = (xa + xb) / 2; xa = m - s * .032f; xb = m + s * .032f; } float h = Mathf.Min(A.y, B.y) - .02f;
        List<Vector3> Trace(float bas) { float r = Mathf.Min(.032f, Mathf.Abs(xb - xa) / 2, Mathf.Max(.01f, h - bas)); return Lisser(new[] { A, A + Vector3.forward * .012f, new Vector3(xa, A.y - .028f, z), new Vector3(xa, bas + r, z), new Vector3(xa + s * r, bas, z), new Vector3(xb - s * r, bas, z), new Vector3(xb, bas + r, z), new Vector3(xb, B.y - .028f, z), B + Vector3.forward * .012f, B }); }
        float lo = .012f, hi = h - .012f; if (Longueur(Trace(lo)) < c.longueur) { vue.Dire("Vous", "Ce cordon ne tient pas dans le coffret."); return false; } for (int i = 0; i < 24; i++) { float m = (lo + hi) / 2; if (Longueur(Trace(m)) > c.longueur) lo = m; else hi = m; }
        var (pa, ra, pb, rb) = (c.boutA.position, c.boutA.rotation, c.boutB.position, c.boutB.rotation); c.Poser(Trace(lo).Select(q => co.TransformPoint(q)).ToArray(), ra * Vector3.up, rb * Vector3.up); c.Tenir(0, pa, ra); c.Tenir(1, pb, rb); c.plaque = (co.TransformPoint(0, .31f, .4665f), new Vector3(.32f, .35f, .030f), co.rotation); return true;
    }
    static float Longueur(List<Vector3> l) { float s = 0; for (int i = 1; i < l.Count; i++) s += (l[i] - l[i - 1]).magnitude; return s; }
    static List<Vector3> Lisser(Vector3[] q) { var l = new List<Vector3>(); for (int i = 0; i < q.Length - 1; i++) { Vector3 a = q[Mathf.Max(i - 1, 0)], b = q[i], c = q[i + 1], d = q[Mathf.Min(i + 2, q.Length - 1)]; float lg = (c - b).magnitude; Vector3 t0 = i == 0 ? c - b : (c - a).normalized * lg, t1 = i == q.Length - 2 ? c - b : (d - b).normalized * lg; for (int k = 0; k < 10; k++) { float u = k / 10f, u2 = u * u, u3 = u2 * u; l.Add(b * (2 * u3 - 3 * u2 + 1) + t0 * (u3 - 2 * u2 + u) + c * (3 * u2 - 2 * u3) + t1 * (u3 - u2)); } } l.Add(q[^1]); return l; }

    void Poser(Branchement b)
    {
        if (!Ou(b, out int n, out int k)) return; if (L(b) > 1.2f) vue.Dire("Vous", "Ce cordon de 2 m est trop long pour le coffret. Mieux vaut un plus court."); else if (!Ranger(b)) return; var c = b.GetComponent<CableSouple>(); foreach (var a in c.GetComponentsInChildren<EtiquetteCable>()) Destroy(a.gameObject); Coller(b, Texte(n, k)); etiquettes[b] = Texte(n, k);
    }
    void Coller(Branchement b, string t) { var c = b.GetComponent<CableSouple>(); foreach (var a in c.GetComponentsInChildren<EtiquetteCable>()) Destroy(a.gameObject); for (int i = 0; i < 2; i++) { var e = Instantiate(etiquette, c.transform).GetComponent<EtiquetteCable>(); e.cable = c; e.boutB = i == 1; e.Texte = t; e.Suivre(); } }

    // ------------------------------------------------------------------ carnet et bilan
    string Carnet()
    {
        var s = new StringBuilder(); s.AppendLine($"<b>À faire</b>   {(string.IsNullOrEmpty(vue.But) ? "Rien" : vue.But)}\n"); if (notes.Count > 0) { s.AppendLine("<b>Notes</b>"); foreach (var n in notes.Skip(Mathf.Max(0, notes.Count - 11))) s.AppendLine("·  " + n); }
        var l = Brassage().Select(x => $"P{x.n:00}→{x.k:00}").ToList(); if (l.Count > 0) { s.AppendLine("\n<b>Brassage</b>   panneau → switch"); for (int i = 0; i < l.Count; i += 8) s.AppendLine(string.Join("    ", l.Skip(i).Take(8))); } string K(Geste g) => Touches.Nom(g); s.AppendLine(Manette.Active ? "\n<b>Commandes</b>\n" + Manette.Commandes + $"\n{K(Geste.Courir)} vite   ·   {K(Geste.Changer)} changer de bout   ·   {K(Geste.Ranger)} ranger et étiqueter   ·   {K(Geste.Lot)} lot de cordons   ·   {K(Geste.Pause)} pause" : $"\n<b>Commandes</b>\n{K(Geste.Avancer)} {K(Geste.Gauche)} {K(Geste.Reculer)} {K(Geste.Droite)} marcher   ·   {K(Geste.Courir)} vite   ·   {K(Geste.Accroupi)} s'accroupir   ·   Clic prendre, garder appuyé pour brancher   ·   Molette distance\n{K(Geste.Changer)} changer de bout   ·   Clic droit voir de près, ou tourner l'objet tenu   ·   {K(Geste.Ranger)} ranger et étiqueter   ·   {K(Geste.Lot)} lot de cordons   ·   {K(Geste.Carnet)} carnet   ·   {K(Geste.Pause)} pause"); return s.ToString();
    }
    /// Propreté sur 100 : étiquettes 50, longueurs 25, rien au sol 15, coffret fermé 10. Barème par défaut.
    public int Proprete()
    {
        var br = Brassage().ToList(); if (br.Count == 0) return 0; float et = br.Count(x => Etiquete(x.n, x.k, x.b)) / (float)br.Count; int courts = cordons.Count(b => Bleu(b, croise) && L(b) < .6f), ideal = Mathf.Min(courts, br.Count); float lg = ideal == 0 ? 1 : Mathf.Clamp01(br.Count(x => L(x.b) < .6f) / (float)ideal) - .1f * br.Count(x => L(x.b) > 1.2f);
        return Mathf.RoundToInt(50 * et + 25 * Mathf.Clamp01(lg) + 15 * Mathf.Clamp01(1 - AuSol() / 4f) + (coffret.Fermee ? 10 : 0));
    }
    public int AuSol() { int k = 0; foreach (var b in cordons) { if (b.Port(0) || b.Port(1) || Main.AuBras(b)) continue; var p = b.GetComponent<CableSouple>().Points; if (!bac.Contains(p[p.Length / 2])) k++; } return k; }
    string Bilan()
    {
        int p = Proprete(), h = Mathf.FloorToInt(HeureFin); return $"<b>Postes en ligne</b>     {Postes} sur {Voulus}\n\n<b>Heure de fin</b>     {h / 60} h {h % 60:00}\n\n<b>Méthode</b>     {(SansTest == 0 ? "aucun cordon changé sans test" : $"{SansTest} cordon{(SansTest > 1 ? "s changés" : " changé")} sans test")}\n\n<b>Propreté</b>     {p} sur 100\n     cordons laissés hors du bac : {AuSol()}\n     brassages en cordon de 0,5 m : {Brassage().Count(x => L(x.b) < .6f)} sur {Brassage().Count()}\n\n<b>Coupures de courant du switch</b>     {CoupuresCourant}\n\n\n<b>Badge : Premier brassage</b>\n\nTouche N : continuer la visite.";
    }
}
