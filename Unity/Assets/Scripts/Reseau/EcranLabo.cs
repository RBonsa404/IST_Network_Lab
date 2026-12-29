using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Reseau;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Input = Entree;

/// Le laboratoire : la liste des niveaux, le plan du réseau, les consoles, les cartes réseau, et le paquet qu'on suit à la trace.
public partial class EcranLabo : MonoBehaviour
{
    public static readonly Color Vert = new(.25f, .83f, .45f); static readonly Color Ambre = new(1, .68f, .12f), Eteint = new(.36f, .41f, .50f), Fonte = new(.86f, .90f, .95f); static readonly Color Sol = new(.045f, .07f, .125f);
    public static EcranLabo Ouvert { get; private set; } public Partie partie; static Font mono; public static Font Mono => mono ? mono : mono = Resources.Load<Font>("Polices/JetBrainsMono");
    Action quitter; Canvas toile; RectTransform page, carte, fenetre, gauche, bulle; string signature, ouvert; int onglet; bool grand, finie; float cligne, battement; Text heure, message, titreEtape; Dictionary<string, Terminal> terminaux = new(); readonly Dictionary<Appareil, Vector2> places = new(); readonly Dictionary<Appareil, RectTransform> cartes = new(); readonly List<string> ouverts = new(); Interf premier; List<Etape> suivi; int pas; float avance; RectTransform paquet; Niveau courant;

    public static void Ouvrir(Action fin, int n = 0) { var o = new GameObject("Labo"); var l = o.AddComponent<EcranLabo>(); l.quitter = fin; l.toile = Kit.Toile("Labo_ecran", 60); l.toile.transform.SetParent(o.transform); Ouvert = l; Restes.Clear(); if (n > 0) l.Jouer(Programme.Numero(n)); else l.Choisir(); }
    /// Le même écran, ouvert depuis la salle : les cordons se branchent à la main, pas ici.
    public static void Dans(Partie p, Niveau n, string appareil, Action fin, Action sortir) { var o = new GameObject("Labo"); var l = o.AddComponent<EcranLabo>(); l.quitter = fin; l.sortir = sortir; l.toile = Kit.Toile("Labo_ecran", 60); l.toile.transform.SetParent(o.transform); Ouvert = l; Restes.Clear(); l.seul = appareil; l.Installer(n, p); } string seul; /* dans la salle : une seule machine, celle devant laquelle on se trouve */ static Partie derniere; static readonly Dictionary<string, Terminal> gardes = new(); Action sortir; bool EnSalle => sortir != null;
    /// Ce que le Mentor doit encore dire ici ; ce qui reste quand on ferme est dit dans la salle.
    public static readonly List<string> Restes = new(); string enCours; void Parler(params string[] l) { Restes.Clear(); enCours = null; Musiques.Taire(); foreach (var t in l) if (!string.IsNullOrEmpty(t)) Restes.Add(t); }
    void Voix() { if (Musiques.Parle) return; enCours = null; while (Restes.Count > 0) { var t = Restes[0]; Restes.RemoveAt(0); if (Musiques.Parler(t) > 0) { enCours = t; return; } } }
    void Fermer() { if (EnSalle && enCours != null && Musiques.Parle && partie != null) { Musiques.Taire(); Restes.Insert(0, enCours); } Ouvert = null; Destroy(gameObject); quitter?.Invoke(); } void OnDestroy() { if (Ouvert == this) Ouvert = null; }
    RectTransform Page(string n) { if (page) Destroy(page.gameObject); var f = Kit.Plein(n, toile.transform); f.Fond(Kit.Nuit, 0, true); page = f; return Kit.Zone("Milieu", f, Vector2.one / 2, Vector2.one / 2, new(-960, -540), new(960, 540)); }
    static IEnumerable<Niveau> Niveaux => Programme.Complet;
    public static int Medailles(int n) => Prefs.GetInt("niveau_" + n, 0); static bool Libre { get => Prefs.GetInt("niveaux_ouverts", 0) == 1; set => Prefs.SetInt("niveaux_ouverts", value ? 1 : 0); }

    // ------------------------------------------------------------------ liste des niveaux
    static readonly string[] Etages = { "", "Les bases", "Le switch", "Le routeur", "Le réseau d'entreprise", "Les grands réseaux", "Entre les villes" };
    void Choisir()
    {
        Aventure.EnCours = false; GarderAtelier(); partie = null; terminaux.Clear(); ouverts.Clear(); suivi = null; var p = Page("Niveaux"); Kit.Cadre("Titre", p, 96, 60, 900, 70).Texte("Le laboratoire", 52, Kit.Blanc, TextAnchor.MiddleLeft, true); int gagnes = Niveaux.Sum(n => Bits(Medailles(n.n))), total = Niveaux.Count() * 3; Kit.Cadre("Sous", p, 96, 132, 1100, 36).Texte($"Chaque niveau apprend une seule chose nouvelle. Médailles : {gagnes} sur {total}.", 24, Kit.Gris);
        Kit.Bouton(p, 1480, 72, 340, 56, "Retour", Fermer, true); Kit.Bouton(p, 1190, 72, 270, 56, "Mon parcours", Parcours, false, 22); Kit.Bouton(p, 910, 72, 270, 56, "Aide-mémoire", () => AideMemoire(), false, 22); float y = 190; Niveau avant = null;
        foreach (var g in Niveaux.GroupBy(n => n.n >= 25 ? 6 : n.etoiles))
        {
            var t = Kit.Cadre("Groupe", p, 96, y, 330, 150); t.Texte(Etages[g.Key], 28, Kit.Blanc, TextAnchor.UpperLeft, true); Etoiles(t, 0, 44, g.Max(n => n.etoiles), 26); float x = 440; foreach (var n in g)
            {
                bool ok = Libre || avant == null || (Medailles(avant.n) & 1) > 0; var k = n; var c = Kit.Cadre("N" + n.n, p, x, y, 222, 124); var f = c.Fond(new(1, 1, 1, .045f), 14, true); var b = c.gameObject.AddComponent<Bouton>(); b.fond = f; b.agir = () => { if (ok) Jouer(k); }; b.fort = false; f.color = new(1, 1, 1, ok ? .06f : .025f); b.fond = null;
                Kit.Cadre("Num", c, 18, 9, 60, 32).Texte(n.n.ToString(), 26, ok ? Kit.Or : Eteint, TextAnchor.MiddleLeft, true); Kit.Cadre("Nom", c, 18, 40, 196, 48).Texte(n.titre, 19, ok ? Kit.Blanc : Eteint, TextAnchor.UpperLeft, true); Kit.Cadre("Quoi", c, 18, 88, 196, 34).Texte(ok ? n.nouveaute : "Termine le niveau d'avant", 14, ok ? Kit.Gris : Eteint, TextAnchor.UpperLeft); for (int i = 0; i < 3; i++) Medaille(c, 130 + 27 * i, 14, i, (Medailles(n.n) >> i & 1) > 0, 21); avant = n; x += 231;
            }
            y += 133;
        }
        { int sp = SeriePannes; Kit.Bouton(p, 1484, 1000, 340, 52, PanneFaite ? $"Panne du jour : réparée ({sp})" : sp > 0 ? $"Panne du jour (série : {sp})" : "Panne du jour", PanneDuJour, !PanneFaite, 20); } Kit.Bouton(p, 1194, 1000, 280, 52, "Calcul d'adresses", () => Entrainement(), false, 20); Kit.Bouton(p, 964, 1000, 220, 52, "Atelier libre", AtelierLibre, false, 20); { Bouton bj = null; bj = Kit.Bouton(p, 530, 1000, 424, 52, "Formateur : écrire le journal", () => { try { bj.texte.text = "Écrit : Documents, " + System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(Journal())); } catch (Exception) { bj.texte.text = "Impossible d'écrire dans Documents"; } }, false, 20); } Kit.Bouton(p, 96, 1000, 424, 52, Libre ? "Formateur : tout est ouvert" : "Formateur : ouvrir tous les niveaux", () => { Libre = !Libre; Choisir(); }, false, 20);
    }
    static int Bits(int v) => (v & 1) + (v >> 1 & 1) + (v >> 2 & 1);
    static readonly Color[] Metaux = { new(.80f, .52f, .30f), new(.80f, .84f, .90f), new(1, .77f, .25f) }; static void Medaille(RectTransform p, float x, float y, int i, bool gagnee, float d) { Kit.Cadre("Medaille", p, x, y, d, d).Fond(gagnee ? Metaux[i] : new(1, 1, 1, .10f), (int)(d / 2)); if (gagnee) Kit.Cadre("Coeur", p, x + d * .22f, y + d * .22f, d * .56f, d * .56f).Fond(new(1, 1, 1, .35f), (int)(d * .28f)); }
    static void Etoiles(RectTransform p, float x, float y, int n, float d) { for (int i = 0; i < 5; i++) { var r = Kit.Cadre("Etoile", p, x + i * (d + 8), y, d, d); var e = r.gameObject.AddComponent<Etoile>(); e.color = i < n ? Kit.Or : new(1, 1, 1, .12f); e.raycastTarget = false; } }

    // ------------------------------------------------------------------ partie
    public void Jouer(Niveau n) { Installer(n, new Partie(n, Environment.TickCount & 0xffff)); Parler(n.histoire, Lecons.Cours(n.n), Lecons.Etape(n.n, 0)); } public bool EnCrise => partie != null && courant != null && courant.n == Programme.Panne;
    void Installer(Niveau n, Partie pa)
    {
        courant = n; if (EnSalle) { if (derniere != pa) { gardes.Clear(); derniere = pa; } terminaux = gardes; } else terminaux.Clear(); ouverts.Clear(); suivi = null; premier = null; ouvert = null; finie = false; grand = EnSalle; signature = null; partie = pa; var p = Page("Partie");
        var h = Kit.Cadre("Haut", p, 0, 0, 1920, 68); h.Fond(Kit.Encre); Kit.Bouton(h, 16, 8, 170, 52, EnSalle ? "Quitter l'écran" : "Niveaux", EnSalle ? Fermer : Choisir, false, 21); Kit.Cadre("Nom", h, 210, 8, 620, 52).Texte(n.n is 0 or Programme.Panne ? n.titre : $"{n.n}. {n.titre}", 27, Kit.Blanc, TextAnchor.MiddleLeft, true); if (n.n > 0) Etoiles(h, 800, 23, n.etoiles, 22); heure = Kit.Cadre("Heure", h, 970, 8, 110, 52).Texte("", 22, Kit.Gris, TextAnchor.MiddleRight);
        Kit.Bouton(h, 1100, 8, 220, 52, "Suivre le paquet", Suivre, false, 20); Kit.Bouton(h, 1328, 8, 190, 52, "Passer 30 s", () => { partie.Avancer(30); Vivre(); }, false, 20); if (n.n > 0) Kit.Bouton(h, 1526, 8, 150, 52, "Commande", Indice, false, 20); if (!EnSalle && n.n > 0) { Kit.Bouton(h, 1684, 8, 210, 52, "Recommencer", () => Jouer(n), false, 20); if (n.n != Programme.Panne && SalleReseau.Possible(n.n)) Kit.Bouton(p, 1590, 84, 306, 52, "Jouer dans la salle", () => SalleReseau.Entrer(n.n), true, 20); }
        gauche = Kit.Cadre("Gauche", p, 0, 68, 440, 1012); gauche.Fond(new(.045f, .068f, .12f)); carte = Kit.Cadre("Carte", p, 440, 68, 1480, 492); carte.Fond(Sol, 0, true); fenetre = Kit.Cadre("Fenetre", p, 440, 560, 1480, 520); fenetre.Fond(new(.02f, .028f, .05f), 0, true); bulle = null; Ranger(); Tableau(); Dessiner(); OuvrirAppareil(seul ?? partie.monde.etiquettes.First(x => !partie.monde.lointains.ContainsKey(x.Key)).Key);
    }
    void Indice() { var i = partie.Indice(); if (i != null) { conseil = i; Tableau(); } } string conseil;
    void Tableau()
    {
        foreach (Transform t in gauche) Destroy(t.gameObject); if (Libre0) { TableauAtelier(); return; } var n = courant; float y = 28; void Dire(string t, int s, Color c, float h, bool g = false) { Kit.Cadre("T", gauche, 28, y, 388, h).Texte(t, s, c, TextAnchor.UpperLeft, g); y += h; }
        static float H(string t, int s, float l = 388) => Mathf.Ceil(t.Length * s * .50f / l) * s * 1.42f + 6;
        Dire(n.lieu, 17, Kit.Or, 28); if (partie.etape == 0) { Dire("« " + n.histoire + " »", 18, Kit.Gris, H(n.histoire, 18) + 8); if (Lecons.Cours(n.n) is { } co) Dire(co, 18, Kit.Blanc, H(co, 18) + 12); } Dire("Objectif", 17, Kit.Gris, 26); Dire(n.objectif, 21, Kit.Blanc, H(n.objectif, 21) + 14, true);
        int restent = n.etapes.Length - partie.etape - 1; for (int i = 0; i < n.etapes.Length; i++)
        {
            bool fait = i < partie.etape, ici = i == partie.etape; if (i > partie.etape) { if (i == partie.etape + 1) { Kit.Cadre("E", gauche, 28, y - 2, 360, 26).Texte(restent == 1 ? "Encore une étape ensuite" : $"Encore {restent} étapes ensuite", 17, Eteint); y += 32; } continue; } if (!ici) { Kit.Cadre("Point", gauche, 28, y + 4, 14, 14).Fond(fait ? Vert : new(1, 1, 1, .12f), 7); Kit.Cadre("E", gauche, 54, y - 2, 360, 26).Texte(fait ? "Étape " + (i + 1) + " réussie" : "Étape " + (i + 1), 17, fait ? Vert : Eteint); y += 32; continue; }
            var e = n.etapes[i]; float h = H(e.but, 20, 340) + 30; var c = Kit.Cadre("Ici", gauche, 20, y, 400, h); c.Fond(new(Kit.Bleu.r, Kit.Bleu.g, Kit.Bleu.b, .28f), 12); Kit.Cadre("B", c, 20, 14, 362, h - 20).Texte(e.but, 20, Kit.Blanc, TextAnchor.UpperLeft); y += h + 14; if (e.parole != null) { Kit.Cadre("M", gauche, 28, y, 388, H(e.parole, 18) + 26).Texte("<b>Le Mentor</b>\n« " + e.parole + " »", 18, Kit.Gris, TextAnchor.UpperLeft); y += H(e.parole, 18) + 34; }
            if (e.indices.Length > 1 && !string.IsNullOrEmpty(e.indices[1])) { var ou = e.indices[1]; Kit.Cadre("Ou", gauche, 28, y - 4, 388, H(ou, 18)).Texte(ou, 18, new(.72f, .86f, 1), TextAnchor.UpperLeft); y += H(ou, 18) + 6; } if (Lecons.Etape(n.n, i) is { } le) { float hl = H(le, 18, 350); var cl = Kit.Cadre("Lecon", gauche, 20, y, 400, hl + 46); cl.Fond(new(1, 1, 1, .055f), 12); Kit.Cadre("Q", cl, 20, 10, 360, 24).Texte("Le Mentor explique", 15, Kit.Or); Kit.Cadre("B", cl, 20, 34, 362, hl).Texte(le, 18, Kit.Blanc, TextAnchor.UpperLeft); y += hl + 58; }
        }
        if (conseil != null) { float h = H(conseil, 18, 350) + 52; var c = Kit.Cadre("Conseil", gauche, 20, y + 6, 400, h); c.Fond(new(Kit.Or.r, Kit.Or.g, Kit.Or.b, .14f), 12); Kit.Cadre("Q", c, 20, 12, 360, 24).Texte($"Indice, {partie.indices} pris", 15, Kit.Or); Kit.Cadre("B", c, 20, 38, 362, h - 44).Texte(conseil, 18, Kit.Blanc, TextAnchor.UpperLeft); y += h + 14; }
        if (partie.Terminee) { var c = Kit.Cadre("Gagne", gauche, 20, y + 6, 400, 172); c.Fond(new(Vert.r, Vert.g, Vert.b, .16f), 12, true); Kit.Cadre("T", c, 20, 14, 360, 74).Texte("<b>Ça marche.</b>\nRelis ton travail : est-il propre, est-il enregistré ?", 18, Kit.Blanc, TextAnchor.UpperLeft); Kit.Bouton(c, 20, 102, 360, 54, "Terminer le niveau", Bilan, true, 22); }
    }
    /// Une étape franchie, un voyant qui change, un message : tout ce qui bouge est relu ici.
    public void Vivre() { while (partie != null && partie.Regarder()) { conseil = null; Bouton.Son?.Invoke("etape"); if (partie.Etape != null) Parler(partie.Etape.parole, Lecons.Etape(courant.n, partie.etape)); else Parler(Paroles.De("ment_g01")); Tableau(); } string s = Signature(); if (s != signature) { signature = s; Dessiner(); } }

    void Bilan()
    {
        Restes.Clear(); enCours = null; Musiques.Taire(); Musiques.Fanfare(courant.n == Programme.Panne ? "mus_reussite" : "mus_niveau"); if (courant.n == Programme.Panne) PanneReparee(); Noter(courant, partie); var (a, b, c) = partie.Medailles; int v = (a ? 1 : 0) | (b ? 2 : 0) | (c ? 4 : 0), pts = partie.Points; Prefs.SetInt("niveau_" + courant.n, Medailles(courant.n) | v); Prefs.SetInt("points_" + courant.n, Mathf.Max(Prefs.GetInt("points_" + courant.n, 0), pts)); Prefs.Save(); var fautes = courant.reproches(partie.monde); float sec = partie.secondes; var n = courant; var suivant = Niveaux.FirstOrDefault(x => x.n > n.n); partie = null;
        var p = Page("Bilan"); Kit.Cadre("T", p, 200, 110, 1200, 80).Texte(n.n == Programme.Panne ? $"{n.titre} : {SeriePannes} d'affilée" : $"{n.n}. {n.titre}", 56, Kit.Blanc, TextAnchor.MiddleLeft, true); Kit.Cadre("P", p, 200, 196, 1200, 44).Texte($"{pts} points sur 100, en {(int)sec / 60} min {(int)sec % 60:00} s", 28, Kit.Or); string[] q = { "Ça marche", "Travail propre", "Sans aucun indice" }; bool[] w = { a, b, c };
        for (int i = 0; i < 3; i++) { var k = Kit.Cadre("M", p, 200 + 500 * i, 290, 470, 130); k.Fond(new(1, 1, 1, .045f), 16); Medaille(k, 30, 33, i, w[i], 64); Kit.Cadre("N", k, 120, 0, 330, 130).Texte(q[i], 26, w[i] ? Kit.Blanc : Eteint, TextAnchor.MiddleLeft, true); }
        float y = 462; if (fautes.Count > 0) { Kit.Cadre("R", p, 200, y, 1500, 34).Texte("À reprendre", 22, Kit.Or, TextAnchor.MiddleLeft, true); y += 38; foreach (var f in fautes) { Kit.Cadre("F", p, 200, y, 1500, 32).Texte(f, 22, Kit.Blanc); y += 34; } y += 18; }
        Kit.Cadre("F", p, 200, y, 1500, 34).Texte("À retenir pour l'examen", 22, Kit.Or, TextAnchor.MiddleLeft, true); Kit.Cadre("W", p, 200, y + 42, 1500, 36).Texte(string.Join(", ", n.mots), 24, Kit.Blanc); var cm = Kit.Cadre("C", p, 200, y + 92, 1500, 34 * n.commandes.Length + 10).Texte(string.Join("\n", n.commandes), 21, Kit.Gris, TextAnchor.UpperLeft); cm.font = Mono;
        if (suivant != null) Kit.Bouton(p, 200, 950, 460, 66, "Niveau " + suivant.n + " : suivant", () => { conseil = null; if (EnSalle && SalleReseau.Possible(suivant.n)) { Fermer(); SalleReseau.Entrer(suivant.n); } else if (EnSalle) { if (Aventure.EnCours) Aventure.Attendu = suivant.n; sortir(); } else if (Aventure.EnCours && SalleReseau.Possible(suivant.n)) SalleReseau.Entrer(suivant.n); else Jouer(suivant); }, true); Kit.Bouton(p, 690, 950, 300, 66, "Rejouer", () => { conseil = null; if (EnSalle) { Fermer(); SalleReseau.Actif.Recommencer(); } else Jouer(n); }); Kit.Bouton(p, 1010, 950, 300, 66, "Niveaux", EnSalle ? () => { Aventure.EnCours = false; sortir(); } : Choisir);
    }

    // ------------------------------------------------------------------ plan du réseau
    void Ranger()
    {
        places.Clear(); var l = partie.monde.etiquettes.Values.ToList(); var r = l.Where(a => a is Routeur).ToList(); var s = l.Where(a => a is Switch or Borne).ToList(); var p = l.Where(a => a is Poste).ToList(); var rangs = new[] { r, s, p }.Where(x => x.Count > 0).ToList(); for (int k = 0; k < rangs.Count; k++) for (int i = 0; i < rangs[k].Count; i++) places[rangs[k][i]] = new((i + 1f) / (rangs[k].Count + 1), (k + .5f) / rangs.Count);
        // dans chaque rangée, l'ordre qui croise le moins de cordons : les voisins reliés côte à côte, le reste sous ce à quoi il est relié
        for (int t = 0; t < 4; t++) foreach (var g in rangs)
        {
            float y = places[g[0]].y; float Cout(List<Appareil> o) { float c = 0; for (int i = 0; i < o.Count; i++) foreach (var x in o[i].interfaces) if (x.autre != null) { int j = o.IndexOf(x.autre.ap); c += j >= 0 ? Mathf.Max(0, Mathf.Abs(i - j) - 1) * 3 : Mathf.Abs((i + 1f) / (o.Count + 1) - places[x.autre.ap].x); } return c; }
            var mieux = g.OrderBy(a => places[a].x).ToList(); float m = Cout(mieux) - 1e-3f; foreach (var o in Ordres(mieux)) { float c = Cout(o); if (c < m) { m = c - 1e-3f; mieux = o; } } for (int i = 0; i < mieux.Count; i++) places[mieux[i]] = new((i + 1f) / (mieux.Count + 1), y);
        }
        foreach (var g in rangs) { var o = g.OrderBy(a => places[a].x).ToList(); float y = places[o[0]].y; for (int i = 0; i < o.Count; i++) foreach (var x in o[i].interfaces) if (x.autre != null) for (int j = i + 1; j < o.IndexOf(x.autre.ap); j++) places[o[j]] = new(places[o[j]].x, y - .115f); } // un cordon qui saute un voisin passe dessous
    }
    static IEnumerable<List<Appareil>> Ordres(List<Appareil> l) { if (l.Count <= 1) { yield return l; yield break; } for (int i = 0; i < l.Count; i++) { var r = l.ToList(); r.RemoveAt(i); foreach (var o in Ordres(r)) { var q = new List<Appareil> { l[i] }; q.AddRange(o); yield return q; } } }
    Vector2 Lieu(Appareil a) => new(80 + places[a].x * 1320, 34 + places[a].y * 424);
    string Nom(Appareil a) => partie.monde.etiquettes.First(x => x.Value == a).Key; IEnumerable<Interf> Liens => partie.monde.etiquettes.Values.SelectMany(a => a.interfaces).Where(i => i.autre != null);
    public static Color Voyant(Interf i) { if (!i.Lien) return Eteint; if (i.ap is Switch s) { var l = i.Logique; if (l.acces ? !s.Passe(l, l.vlan) : !s.vlans.Keys.Any(v => s.Passe(l, v))) return Ambre; } return Vert; }
    string Signature() => string.Join("|", Liens.Select(i => Nom(i.ap) + i.num + Nom(i.autre.ap) + i.autre.num + Voyant(i).g)) + string.Join("|", partie.monde.etiquettes.Values.Select(a => a.nom + a.Allume + (a is Poste p ? p.Carte.ip.ToString() : ""))) + partie.monde.sim.Tempete;
    void Dessiner()
    {
        foreach (Transform t in carte) Destroy(t.gameObject); cartes.Clear(); paquet = null; bulle = null; var vus = new HashSet<Interf>(); var paires = new Dictionary<(Appareil, Appareil), int>();
        foreach (var i in Liens.ToList())
        {
            if (!vus.Add(i) || !vus.Add(i.autre)) continue; var (a, b) = (Lieu(i.ap), Lieu(i.autre.ap)); var cle = (i.ap, i.autre.ap); paires.TryGetValue(cle, out int k); paires[cle] = k + 1; bool double_ = Liens.Count(x => x.ap == i.ap && x.autre.ap == i.autre.ap) > 1; var d = (b - a).normalized; var nrm = new Vector2(-d.y, d.x) * (double_ ? (k * 2 - 1) * 17 : 0); a += nrm; b += nrm; float l = (b - a).magnitude; bool vif = i.Lien;
            var t = Kit.Cadre("Lien", carte, a.x, a.y, l, vif ? 5 : 3); t.pivot = new(0, .5f); t.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); if (i.type == "Dot11Radio" || i.autre.type == "Dot11Radio") { for (float x = 0; x < l; x += 18) Kit.Cadre("Onde", t, x, 0, 9, 5).Fond(new(.36f, .85f, .95f)); vus.Add(i); } else t.Fond(vif ? new(.36f, .62f, .95f) : new(.45f, .48f, .54f, .7f)); bool radio = i.type == "Dot11Radio" || i.autre.type == "Dot11Radio";
            foreach (var (q, o, u) in new[] { (i, a, d), (i.autre, b, -d) }) { float rx = 76 / Mathf.Max(.001f, Mathf.Abs(u.x)), ry = 38 / Mathf.Max(.001f, Mathf.Abs(u.y)); var c = o + u * (Mathf.Min(rx, ry) + 13); /* juste à la sortie du cadre */ var v = Kit.Cadre("Voyant", carte, c.x - 8, c.y - 8, 16, 16); v.Fond(Voyant(q), 8); if (q.ap is not Poste) { bool droite = ry < rx; Kit.Cadre("Port", carte, c.x + (droite ? 14 : u.x > 0 ? -8 : -92), c.y + (droite ? -10 : 9), 100, 20).Texte(q.type == "Dot11Radio" ? "" : q.Court, 14, Kit.Gris, droite || u.x > 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight); } }
            if (radio || EnSalle || partie.monde.lointains.ContainsKey(Nom(i.ap)) && partie.monde.lointains.ContainsKey(Nom(i.autre.ap))) continue; var m = (a + b) / 2; var bt = Kit.Cadre("Cordon", carte, m.x - 13, m.y - 13, 26, 26); bt.Fond(new(.10f, .16f, .27f), 15, true); Kit.Plein("x", bt).Texte("…", 20, Kit.Blanc, TextAnchor.MiddleCenter, true); var bb = bt.gameObject.AddComponent<Bouton>(); var lien = i; bb.agir = () => MenuCordon(lien, m);
        }
        foreach (var (nom, a) in partie.monde.etiquettes.Select(x => (x.Key, x.Value)))
        {
            var c = Lieu(a); var r = Kit.Cadre("Appareil_" + nom, carte, c.x - 76, c.y - 38, 152, 76); cartes[a] = r; var f = r.Fond(nom == ouvert ? new(.14f, .24f, .42f) : new(.085f, .125f, .21f), 14, true); var b = r.gameObject.AddComponent<Bouton>(); var n = nom; b.agir = EnSalle ? null : () => OuvrirAppareil(n); Dessin(r, a); Kit.Cadre("Nom", r, 60, 14, 90, 28).Texte(nom, nom.Length > 7 ? 13 : nom.Length > 5 ? 15 : 19, a.Allume ? Kit.Blanc : Eteint, TextAnchor.MiddleLeft, true);
            string s = a is Poste p ? p.Carte.ip == 0 ? "sans adresse" : Ip.Texte(p.Carte.ip) : !a.Allume ? "éteint" : a.nom != nom ? a.nom : ""; if (partie.monde.lointains.TryGetValue(nom, out var ville)) { s = ville; f.color = new(.10f, .10f, .15f); } Kit.Cadre("Sous", r, 10, 50, 132, 22).Texte(s, 14, Kit.Gris, TextAnchor.MiddleCenter);
            if (EnSalle || partie.monde.lointains.ContainsKey(nom)) continue; var plus = Kit.Cadre("Brancher", r, 126, -10, 34, 34); bool choisi = premier != null && premier.ap == a; plus.Fond(choisi ? Kit.Or : Kit.Bleu, 17, true); Kit.Plein("P", plus).Texte("+", 24, Kit.Blanc, TextAnchor.MiddleCenter, true); plus.gameObject.AddComponent<Bouton>().agir = () => Brancher(a);
        }
        message = Kit.Cadre("Message", carte, 20, 452, 1300, 34).Texte(partie.monde.sim.Tempete ? "Tempête de diffusion : les trames tournent en rond et remplissent tous les liens." : premier != null ? $"Cordon en main, branché sur {Nom(premier.ap)} {(premier.ap is Poste ? "" : premier.Court)}. Choisis l'autre bout avec +." : "", 19, partie.monde.sim.Tempete ? Kit.Rouge : Kit.Or); if (paquetTexte != null && suivi != null) message.text = paquetTexte;
    }
    static void Dessin(RectTransform r, Appareil a)
    {
        var c = a.Allume ? a is Routeur ? new Color(.30f, .72f, .90f) : a is Switch or Borne ? new Color(.30f, .55f, .98f) : new Color(.78f, .83f, .90f) : Eteint; if (a is Telephone) { Kit.Cadre("T", r, 13, 13, 42, 34).Fond(c, 6); Kit.Cadre("C", r, 17, 17, 9, 26).Fond(new(.07f, .12f, .2f), 4); Kit.Cadre("I", r, 30, 17, 21, 10).Fond(new(.07f, .12f, .2f), 2); for (int i = 0; i < 9; i++) Kit.Cadre("p", r, 30 + i % 3 * 7.5f, 30 + i / 3 * 5, 5, 3).Fond(new(.07f, .12f, .2f)); } else if (a is Borne) { Kit.Cadre("B", r, 16, 32, 36, 14).Fond(c, 6); for (int i = 0; i < 3; i++) Kit.Cadre("o", r, 30.5f - i * 6, 26 - i * 6, 7 + i * 12, 3).Fond(c, 1); } else if (a is Poste) { Kit.Cadre("E", r, 14, 14, 40, 27).Fond(c, 4); Kit.Cadre("I", r, 17, 17, 34, 21).Fond(new(.07f, .12f, .2f), 2); Kit.Cadre("P", r, 31, 41, 6, 5).Fond(c); Kit.Cadre("S", r, 23, 46, 22, 3).Fond(c); }
        else if (a is Switch) { Kit.Cadre("S", r, 12, 20, 44, 20).Fond(c, 4); for (int i = 0; i < 6; i++) for (int j = 0; j < 2; j++) Kit.Cadre("p", r, 16.5f + i * 6, 24 + j * 7, 4, 5).Fond(new(.05f, .09f, .17f)); }
        else { Kit.Cadre("R", r, 14, 10, 40, 40).Fond(c, 20); foreach (float g in new[] { 45f, -45f }) { var b = Kit.Cadre("b", r, 34, 30, 28, 4); b.pivot = Vector2.one / 2; b.localRotation = Quaternion.Euler(0, 0, g); b.Fond(new(.05f, .09f, .17f), 2); } }
    }
    RectTransform Bulle(Vector2 o, float l, float h) { if (bulle) Destroy(bulle.gameObject); bulle = Kit.Cadre("Bulle", carte, Mathf.Clamp(o.x, 10, 1470 - l), Mathf.Clamp(o.y, 10, 482 - h), l, h); bulle.Fond(new(.11f, .16f, .26f), 14, true); return bulle; } void Crever() { if (bulle) Destroy(bulle.gameObject); bulle = null; }
    void MenuCordon(Interf i, Vector2 o)
    {
        var b = Bulle(o + new Vector2(20, -20), 290, 176); Kit.Bouton(b, 8, 8, 274, 50, "Débrancher", () => { partie.monde.sim.Couper(i); Vivre(); Dessiner(); }, false, 20); Kit.Bouton(b, 8, 62, 274, 50, "Mettre un cordon neuf", () => { partie.monde.sim.Relier(i, i.autre); conseil = null; Vivre(); Dessiner(); }, false, 20); Kit.Bouton(b, 8, 116, 274, 50, "Fermer", Crever, false, 20);
    }
    void Brancher(Appareil a)
    {
        if (a is Poste { sansFil: true }) { conseil = null; message.text = Nom(a) + " n'a pas de prise : il se connecte par le Wi-Fi, depuis son invite, avec netsh."; message.color = Kit.Or; return; } if (a is Poste p && a is not Telephone) { Prendre(p.Carte); return; } var l = a.interfaces.Where(i => !i.Virtuel).ToList(); int col = l.Count > 8 ? 14 : 3; float w = l.Count > 8 ? 50 : 120, lar = col * w + 24, hau = Mathf.Ceil(l.Count / (float)col) * 50 + 66; var b = Bulle(Lieu(a) + new Vector2(90, -40), lar, hau); Kit.Cadre("T", b, 16, 10, lar - 80, 34).Texte("Quel port de " + Nom(a) + " ?", 18, Kit.Blanc, TextAnchor.MiddleLeft, true); Kit.Bouton(b, lar - 56, 6, 48, 40, "×", Crever, false, 20);
        for (int k = 0; k < l.Count; k++) { var i = l[k]; var bt = Kit.Bouton(b, 12 + k % col * w, 54 + k / col * 50, w - 6, 44, "", () => Prendre(i), false, 15); bt.texte.text = ""; bool pris = i.autre != null; if (pris) bt.Actif = false; Kit.Plein("N", (RectTransform)bt.transform).Texte(l.Count > 8 ? (i.type.StartsWith("Ten") ? "T" : "") + i.num[(i.num.LastIndexOf('/') + 1)..] : i.Court, 15, pris ? Eteint : Kit.Blanc, TextAnchor.MiddleCenter); }
    }
    void Prendre(Interf i) { if (premier == null) premier = i; else if (premier.ap == i.ap) premier = i.ap is Poste ? null : i; else { partie.monde.sim.Relier(premier, i); premier = null; Bouton.Son?.Invoke("clic"); } Vivre(); Dessiner(); }

    // ------------------------------------------------------------------ suivre le paquet
    string paquetTexte;
    void Suivre()
    {
        if (suivi != null) { suivi = null; paquetTexte = null; Dessiner(); return; } if (ouvert == null) return; var a = partie.monde.etiquettes[ouvert]; var t = a is Poste ? partie.monde.Invite(ouvert).trajet : partie.monde.Console(ouvert).trajet; if (t == null || t.Count == 0) { message.text = "Lance d'abord un ping depuis " + ouvert + ", puis suis le paquet."; return; } suivi = t; pas = 0; avance = 0; grand = false; Fenetre(); Dessiner();
    }
    void Animer(float dt)
    {
        if (suivi == null) return; if (pas >= suivi.Count) { suivi = null; if (paquet) Destroy(paquet.gameObject); return; } var e = suivi[pas]; if (!paquet) { paquet = Kit.Cadre("Paquet", carte, 0, 0, 30, 22); paquet.Fond(Kit.Or, 5); } paquetTexte = $"{pas + 1} sur {suivi.Count}   {e.texte}"; if (message) { message.text = paquetTexte; message.color = e.perdu ? Kit.Rouge : Kit.Blanc; }
        paquet.GetComponent<Image>().color = e.perdu ? Kit.Rouge : (e.trame.proto ?? e.trame.type).StartsWith("ARP") ? Ambre : (e.trame.proto ?? "").StartsWith("DHCP") ? new(.75f, .5f, 1) : Vert; var o = Lieu(e.ap); var f = e.sortie?.autre != null ? Lieu(e.sortie.autre.ap) : o; float duree = Mathf.Clamp(e.texte.Length * .035f, 1.1f, 3.2f); avance += dt / duree; float u = Mathf.SmoothStep(0, 1, Mathf.Clamp01((avance - .45f) / .55f)); paquet.anchoredPosition = new Vector2(Mathf.Lerp(o.x, f.x, u) - 15, -(Mathf.Lerp(o.y, f.y, u) + (f == o ? 30 : 0) - 11)); if (avance >= 1) { avance = 0; pas++; }
    }

    // ------------------------------------------------------------------ fenêtre d'un appareil
    /// Un appareil d'une autre ville n'a pas de console ici : on y entre à distance.
    bool Lointain(string n) { if (!partie.monde.lointains.TryGetValue(n, out var ou)) return false; message.text = ou.StartsWith("Chez") ? n + " appartient à l'opérateur : personne d'ici n'y touche." : $"{n} est à {ou}. On ne peut pas y toucher d'ici" + (partie.monde.etiquettes[n] is Cisco ? $" : entre par SSH, compte {Programme.CompteSite}, mot de passe {Programme.CleSite}." : "."); message.color = Kit.Or; return true; }
    public void OuvrirAppareil(string n) { if (Lointain(n)) return; ouvert = n; if (!ouverts.Contains(n)) ouverts.Add(n); onglet = 0; Dessiner(); Fenetre(); if (Libre0) Tableau(); }
    void Fenetre()
    {
        foreach (Transform t in fenetre) Destroy(t.gameObject); float h = grand ? 1012 : 520; fenetre.anchoredPosition = new(440, grand ? -68 : -560); fenetre.sizeDelta = new(1480, h); fenetre.SetAsLastSibling(); var barre = Kit.Cadre("Onglets", fenetre, 0, 0, 1480, 48); barre.Fond(Kit.Encre); float x = 10; foreach (var n in ouverts) { var k = n; float l = 40 + n.Length * 13; var b = Kit.Bouton(barre, x, 4, l, 40, n, () => OuvrirAppareil(k), false, 18); b.coche = n == ouvert; b.Peindre(); x += l + 6; }
        Kit.Bouton(barre, 1310, 4, 160, 40, EnSalle ? grand ? "Voir le plan" : "Cacher le plan" : grand ? "Réduire" : "Agrandir", () => { grand = !grand; Fenetre(); }, false, 17); var a = partie.monde.etiquettes[ouvert]; if (a is Poste p && a is not Telephone) { Kit.Bouton(barre, 1090, 4, 210, 40, onglet == 0 ? "Carte réseau" : "Invite de commandes", () => { onglet = 1 - onglet; Fenetre(); }, false, 17); if (onglet == 1) { CarteReseau(p, h); return; } }
        else if (!EnSalle) { Kit.Bouton(barre, 1130, 4, 170, 40, a.Allume ? "Couper" : "Allumer", () => { if (a.Allume) a.Courant(false); else { a.Courant(true); partie.monde.Console(ouvert).Redemarrer(); } Vivre(); Dessiner(); Fenetre(); }, false, 17); }
        var z = Kit.Cadre("Ecran", fenetre, 18, 56, 1450, h - 62); var tx = z.Texte("", 18, Fonte, TextAnchor.UpperLeft); tx.font = Mono; tx.supportRichText = false; tx.lineSpacing = 1; tx.horizontalOverflow = HorizontalWrapMode.Overflow; tx.verticalOverflow = VerticalWrapMode.Truncate; var te = Terminal(ouvert); te.vue = tx; te.lignes = Mathf.FloorToInt((h - 62) / 23.8f); te.Peindre(true);
    }
    public Terminal Terminal(string n) { if (!terminaux.TryGetValue(n, out var t)) terminaux[n] = t = partie.monde.etiquettes[n] is Poste ? new Terminal(partie.monde.Invite(n)) : new Terminal(partie.monde.Console(n)); return t; }
    InputField Champ(RectTransform p, float x, float y, float l, string nom, string v)
    {
        Kit.Cadre("N", p, x, y, 300, 44).Texte(nom, 21, Kit.Gris); var r = Kit.Cadre("Champ", p, x + 300, y, l, 44); r.Fond(new(1, 1, 1, .08f), 8, true); var t = Kit.Zone("Texte", r, Vector2.zero, Vector2.one, new(16, 0), new(-10, 0)).Texte("", 21, Kit.Blanc); t.supportRichText = false; var i = r.gameObject.AddComponent<InputField>(); i.textComponent = t; i.text = v; i.characterLimit = 15; i.caretColor = Kit.Or; i.customCaretColor = true; return i;
    }
    void CarteReseau(Poste p, float h)
    {
        var c = p.Carte; var z = Kit.Cadre("Carte", fenetre, 40, 72, 1400, h - 90); Kit.Cadre("T", z, 0, 0, 900, 40).Texte((p.sansFil ? "Wi-Fi" : "Ethernet") + " : protocole Internet version 4", 25, Kit.Blanc, TextAnchor.MiddleLeft, true); var auto = Kit.Bouton(z, 0, 52, 430, 46, "Obtenir une adresse automatiquement", () => { p.Demander(); Vivre(); Dessiner(); Fenetre(); }, false, 19); auto.coche = c.dhcp; auto.Peindre(); var man = Kit.Bouton(z, 440, 52, 400, 46, "Utiliser l'adresse suivante", () => { c.dhcp = false; Fenetre(); }, false, 19); man.coche = !c.dhcp; man.Peindre();
        static string A(uint v) => v == 0 ? "" : Ip.Texte(v); var ip = Champ(z, 0, 118, 300, "Adresse IP", A(c.ip)); var ma = Champ(z, 0, 172, 300, "Masque de sous-réseau", A(c.masque)); var ga = Champ(z, 0, 226, 300, "Passerelle par défaut", A(p.passerelle)); foreach (var i in new[] { ip, ma, ga }) i.interactable = !c.dhcp; var dit = Kit.Cadre("D", z, 340, 290, 1000, 50).Texte(p.Conflit ? "Conflit : une autre machine utilise déjà cette adresse." : "", 20, p.Conflit ? Kit.Rouge : Kit.Gris);
        Kit.Bouton(z, 0, 290, 300, 54, "Appliquer", () =>
        {
            if (c.dhcp) { dit.text = "L'adresse est automatique : rien à appliquer."; return; } if (!Ip.Lire(ip.text, out uint a)) { dit.text = "L'adresse IP n'est pas valide."; dit.color = Kit.Rouge; return; } if (!Ip.Lire(ma.text, out uint m) || !Ip.Masque(m)) { dit.text = "Le masque n'est pas valide. Exemple : 255.255.255.0."; dit.color = Kit.Rouge; return; } uint g = 0; if (ga.text.Trim() != "" && !Ip.Lire(ga.text, out g)) { dit.text = "La passerelle n'est pas valide."; dit.color = Kit.Rouge; return; } if (g != 0 && (g & m) != (a & m)) { dit.text = "La passerelle n'est pas dans le même réseau que l'adresse."; dit.color = Kit.Rouge; return; }
            p.Regler(Ip.Texte(a), Ip.Texte(m), g == 0 ? null : Ip.Texte(g)); Vivre(); Dessiner(); Fenetre();
        }, true, 21);
    }

    // ------------------------------------------------------------------ clavier et temps
    void Update()
    {
        if (partie == null) { if (page && page.name == "Calcul") { if (Input.GetKeyDown(KeyCode.Escape)) Choisir(); else ClavierCalcul(); return; } if (Input.GetKeyDown(KeyCode.Escape)) { if (EnSalle) sortir(); else Fermer(); } return; } if (Libre0 && Time.unscaledTime > garde0) { garde0 = Time.unscaledTime + 5; GarderAtelier(); } Voix(); float dt = Time.unscaledDeltaTime; battement += dt; if (battement > .25f) { partie.Avancer(battement); battement = 0; Vivre(); heure.text = $"{(int)partie.secondes / 60:00}:{(int)partie.secondes % 60:00}"; } Animer(dt); if (Input.GetKeyDown(KeyCode.Escape)) { if (bulle) Crever(); else if (premier != null) { premier = null; Dessiner(); } else if (EnSalle) Fermer(); else Choisir(); return; }
        if (ouvert == null || partie.monde.etiquettes[ouvert] is Poste && onglet == 1) return; var t = Terminal(ouvert); if (t.Clavier()) Vivre(); t.Peindre(false);
    }
}

/// Une étoile à cinq branches, dessinée sans image.
public class Etoile : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper v) { v.Clear(); var r = GetPixelAdjustedRect(); var c = r.center; float R = r.width / 2; v.AddVert(c, color, Vector2.zero); for (int i = 0; i < 10; i++) { float a = Mathf.PI / 2 + i * Mathf.PI / 5, q = i % 2 == 0 ? R : R * .42f; v.AddVert(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * q, color, Vector2.zero); } for (int i = 0; i < 10; i++) v.AddTriangle(0, 1 + (i + 1) % 10, 1 + i); }
}

/// L'écran noir : texte, ligne en cours, flèches, Tab, « ? », Ctrl+Z, collage. Le même pour la console Cisco et l'invite de Windows.
public class Terminal
{
    readonly Ios ios; readonly Invite inv; readonly StringBuilder texte = new(); public string ligne = ""; int cur, hist, defil; public Text vue; public int lignes = 18; const int Large = 132; bool sale = true, allume; string montre;
    public Terminal(Ios i) { ios = i; Recevoir(); } public Terminal(Invite i) { inv = i; Recevoir(); }
    Ios Cisco => (ios ?? inv.distant)?.Devant; string Prompt => ios != null ? Cisco.Prompt : inv.Prompt; bool Masque => ios != null ? Cisco.masque : inv.Masque; List<string> Histoire => Cisco != null ? Cisco.histoire : inv.histoire; public string Tout => texte.ToString();
    void Recevoir() { var s = ios != null ? ios.Lire() : inv.Lire(); if (s == "") return; int k = s.LastIndexOf('\f'); if (k >= 0) { texte.Clear(); s = s[(k + 1)..]; } texte.Append(s); if (texte.Length > 60000) texte.Remove(0, 20000); sale = true; }
    public void Ecrire(string s) { ligne = s; cur = s.Length; sale = true; }
    public void Entrer(string s) { ligne = s; cur = s.Length; Valider(); }
    void Valider() { if (texte.Length > 0 && texte[^1] != '\n') texte.Append('\n'); texte.Append(Prompt).Append(Masque ? "" : ligne).Append('\n'); var l = ligne; ligne = ""; cur = 0; defil = 0; if (ios != null) ios.Taper(l); else inv.Taper(l); hist = Histoire.Count; Recevoir(); sale = true; }
    /// Vrai si une commande vient d'être envoyée.
    public bool Clavier()
    {
        Manette.Attendre(Masque ? "" : ligne, Cisco != null && Cisco.attente == null && !Masque ? () => Cisco.Aide(ligne) : null); bool envoi = false; bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl); if (Input.mouseScrollDelta.y != 0) { defil = Mathf.Max(0, defil + (int)(Input.mouseScrollDelta.y * 3)); sale = true; }
        if (ctrl) { if (Input.GetKeyDown(KeyCode.V)) { foreach (var x in GUIUtility.systemCopyBuffer.Replace("\r", "").Split('\n').Select((s, i) => (s, i))) { if (x.i > 0) { Valider(); envoi = true; } Inserer(x.s); } } if (Input.GetKeyDown(KeyCode.Z) && Cisco != null && Cisco.attente == null) { texte.Append(Prompt).Append(ligne).Append("^Z\n"); ligne = ""; cur = 0; Cisco.Fin(); Recevoir(); envoi = sale = true; } if (Input.GetKeyDown(KeyCode.C)) { texte.Append(Prompt).Append(Masque ? "" : ligne).Append("^C\n"); ligne = ""; cur = 0; sale = true; } if (Input.GetKeyDown(KeyCode.A)) { cur = 0; sale = true; } if (Input.GetKeyDown(KeyCode.E)) { cur = ligne.Length; sale = true; } return envoi; }
        if (Input.GetKeyDown(KeyCode.Tab) && Cisco != null) { ligne = Cisco.Completer(ligne); cur = ligne.Length; sale = true; } if (Input.GetKeyDown(KeyCode.LeftArrow)) { cur = Mathf.Max(0, cur - 1); sale = true; } if (Input.GetKeyDown(KeyCode.RightArrow)) { cur = Mathf.Min(ligne.Length, cur + 1); sale = true; } if (Input.GetKeyDown(KeyCode.Home)) { cur = 0; sale = true; } if (Input.GetKeyDown(KeyCode.End)) { cur = ligne.Length; sale = true; } if (Input.GetKeyDown(KeyCode.Delete) && cur < ligne.Length) { ligne = ligne.Remove(cur, 1); sale = true; }
        int d = Input.GetKeyDown(KeyCode.UpArrow) ? -1 : Input.GetKeyDown(KeyCode.DownArrow) ? 1 : 0; if (d != 0) { var h = Histoire; hist = Mathf.Clamp(hist + d, 0, h.Count); ligne = hist < h.Count ? h[hist] : ""; cur = ligne.Length; sale = true; } if (Input.GetKeyDown(KeyCode.PageUp)) { defil += lignes - 2; sale = true; } if (Input.GetKeyDown(KeyCode.PageDown)) { defil = Mathf.Max(0, defil - lignes + 2); sale = true; }
        foreach (char c in Input.inputString) { if (c is '\n' or '\r') { Valider(); envoi = true; } else if (c == '\b') { if (cur > 0) { ligne = ligne.Remove(--cur, 1); sale = true; } } else if (c == '?' && Cisco != null && Cisco.attente == null) { texte.Append(Prompt).Append(ligne).Append("?\n").Append(Cisco.Aide(ligne)); defil = 0; sale = true; } else if (!char.IsControl(c)) Inserer(c.ToString()); }
        return envoi;
    }
    void Inserer(string s) { Musiques.Frapper(); ligne = ligne.Insert(cur, s); cur += s.Length; defil = 0; sale = true; }
    static readonly Vector3[] coins = new Vector3[4];
    /// Les lignes que le clavier de la manette ne cache pas.
    int Visibles() { float h = Manette.Cache; if (h <= 0 || !vue.canvas || vue.canvas.renderMode != RenderMode.ScreenSpaceOverlay) return lignes; vue.rectTransform.GetWorldCorners(coins); float haut = coins[1].y, bas = coins[0].y; return h <= bas ? lignes : Mathf.Clamp(Mathf.FloorToInt(lignes * (haut - h) / Mathf.Max(1, haut - bas)), 3, lignes); }
    public void Peindre(bool force)
    {
        Recevoir(); bool a = Time.unscaledTime % 1 < .55f; if (!vue || !force && !sale && a == allume) return; allume = a; sale = false; string p = Prompt, l = Masque ? "" : ligne; int c = Masque ? 0 : cur; string fin = p + l[..c] + (a ? "█" : c < l.Length ? l[c].ToString() : " ") + (c < l.Length ? l[(c + 1)..] : ""); var t = texte.ToString(); if (t.Length > 12000) t = t[^12000..]; if (t.Length > 0 && t[^1] != '\n') t += "\n"; var o = new List<string>(); foreach (var x in (t + fin).Split('\n')) { var y = x.Replace("\r", "").Replace("\t", "    "); while (y.Length > Large) { o.Add(y[..Large]); y = y[Large..]; } o.Add(y); }
        int lignes = Visibles(); defil = Mathf.Clamp(defil, 0, Mathf.Max(0, o.Count - lignes)); int de = Mathf.Max(0, o.Count - lignes - defil); var s = string.Join("\n", o.Skip(de).Take(lignes)); if (s != montre || force) vue.text = montre = s;
    }
}
