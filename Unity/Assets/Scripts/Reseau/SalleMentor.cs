using System;
using System.Collections.Generic;
using System.Linq;
using Reseau;
using UnityEngine;

/// Le Mentor dans la salle : il attend près de la baie, explique chaque étape, et le repère montre le prochain geste.
public partial class SalleReseau
{
    public const string Ment = "Le Mentor"; public Personnage mentor; Accompagnateur suite; Guide guide; int bravo, rappels; readonly HashSet<string> faitsEtape = new(); readonly Dictionary<Interf, Interf> origine = new();
    public Accompagnateur Suite => suite; public Guide Repere => guide; [NonSerialized] public Func<Guide.Cible?> vise; public bool EnVisite { get; private set; } public void Dit(string t) => vue.Dire(Ment, t);
    /// Les pièces du premier étage, au sol : de quoi savoir si l'on est dans la même.
    static readonly (string nom, float x0, float z0, float x1, float z1)[] Pieces = { ("Labo réseau A", -17.8f, -8.8f, -7.5f, -1.5f), ("Labo réseau B", -7.5f, -8.8f, 3.0f, -1.5f), ("Supervision", 3.0f, -8.8f, 12.0f, -1.5f), ("Couloir", -17.8f, -1.5f, 17.8f, 1.5f), ("Répartiteur", -.4f, 1.5f, 3.2f, 8.8f), ("Sas", 3.2f, 1.5f, 5.8f, 8.8f), ("Serveurs", 5.8f, 1.5f, 17.8f, 8.8f) };
    public static string PieceDe(Vector3 p) { foreach (var x in Pieces) if (p.x >= x.x0 && p.x < x.x1 && p.z >= x.z0 && p.z < x.z1) return x.nom; return null; }

    void Accueillir()
    {
        Plan.Creer(new Rect(-18, -9, 36, 18), main.transform); guide = gameObject.AddComponent<Guide>(); guide.Naitre(vue.Racine, main); guide.vise = Viser; guide.cache = () => EnTrajet; guide.mentor = () => mentor && mentor.gameObject.activeInHierarchy && !EnTrajet ? mentor.transform.position : null;
        guide.Relance += () => { if (EnVisite || vue.Parle || EcranLabo.Ouvert || partie == null || partie.Terminee || Presence(Ment, false) != 0 || ++rappels != 3) return; Dit(Paroles.De("ment_g05")); };
        if (!mentor) return; suite = Accompagnateur.Creer(mentor, main.transform); mentor.regarde = main.oeil.transform; if (!mentor.TryGetComponent<Element>(out var e)) e = mentor.gameObject.AddComponent<Element>(); e.nom = Ment; e.geste = "Clic : lui faire répéter"; e.agir = Repeter;
        vue.presence = Presence; vue.tait = _ => mentor.Taire(); vue.aLaParole = (q, duree, t) => { if (q != Ment) return q; mentor.Dire(duree - .3f, t); if (duree > 4 && Viser() is { } c && Vector3.Distance(c.p, mentor.tete.position) < 3.5f) mentor.Faire(Signe.Montrer, 2.4f, c.p); return q; };
    }
    void Repeter() { if (vue.Parle) return; if (EnVisite) { Dit(Paroles.De("ment_p31")); return; } if (partie == null) return; var t = partie.Terminee ? Paroles.De("ment_g01") : Lecons.Etape(niveau.n, partie.etape) ?? partie.Etape?.but; if (t != null) Dit(t); }
    /// Il parle à quelqu'un qui est dans la même pièce que lui. Devant un écran, il finit sa phrase, puis se tait.
    int Presence(string q, bool parle)
    {
        if (q != Ment || !mentor || !mentor.gameObject.activeInHierarchy) return 0; if (EnTrajet) return 1; if (EcranLabo.Ouvert) return parle ? 0 : 1; Vector3 o = main.oeil.transform.position, t = mentor.tete.position; float d = Vector3.Distance(o, t); if (Mathf.Abs(o.y - t.y) > 2) return 1; bool ici = PieceDe(o) == PieceDe(t); return (parle ? d < (ici ? 11 : 6) : d < (ici ? 8 : 4)) ? 0 : 1;
    }
    /// Sa place dans le labo : devant la baie, un peu de côté, tourné vers celui qui travaille.
    void PlacerMentor()
    {
        if (!mentor) return; mentor.transform.position += Vector3.down * 40; Physics.SyncTransforms(); var r = b.racine; float sol = r.position.y + .01f; suite.Poser(Accompagnateur.Place(r, 1.75f, 1.25f, sol), r.position + r.forward * 1.45f);
    }

    // ------------------------------------------------------------------ le repère
    void Marquer(string appareil) { faitsEtape.Add(appareil); }
    Guide.Cible? Viser()
    {
        if (Ailleurs && !EnTrajet) return Retour(); if (EnVisite) return vise?.Invoke(); if (partie == null || EnTrajet || EcranLabo.Ouvert) return null; var o = main.transform.position; var r = b.racine;
        if (PieceDe(o) != PieceDe(r.position)) return new(r.position + Vector3.up * 1.3f + r.forward * .35f, "La baie", .6f);
        if (partie.Terminee) { var u = postes.Values.OrderBy(x => (x.transform.position - o).sqrMagnitude).FirstOrDefault(); return u ? Guide.Sur(u.ecran.transform, "Terminer le niveau") : null; }
        for (int tour = 0; tour < 2; tour++) { foreach (var x in Reperes.De(niveau.n, partie.etape)) if (Lire(x) is { } c) return c; faitsEtape.Clear(); }
        return null;
    }
    /// Le prochain geste pour ce repère, ou rien s'il est déjà fait.
    Guide.Cible? Lire(string x)
    {
        var m = partie.monde; string q = x[2..]; switch (x[0])
        {
            case 'p': return faitsEtape.Contains(q) || m.etiquettes[q] is not Poste p || !postes.TryGetValue(p, out var u) ? null : Guide.Sur(u.ecran.transform, "Poste " + q);
            case 'c': return faitsEtape.Contains(q) ? null : VersConsole(q);
            case 'x': { var i = m.Port(q); var pr = Port(i); return i.autre == null || !pr ? null : new Guide.Cible(pr.transform.position, "Débrancher " + q, .035f); }
            case 'r': { var i = m.Port(q); if (i.autre != null || !origine.TryGetValue(i, out var j)) return null; return Relier(i, Port(i), j, Port(j), null); }
            case 'b':
            {
                var t = q.Split('>'); var i = m.Port(t[0]); if (t[1].EndsWith("*")) { var s = m.etiquettes[t[1].Split(' ')[0]]; if (i.autre?.ap == s) return null; var l = prises.Where(z => z.Value.ap == s && Seche(z.Value) && !z.Key.Cordon).OrderBy(z => z.Key.name).FirstOrDefault(); return Relier(i, Port(i), l.Value, l.Key, s); }
                var j = m.Port(t[1]); return i.autre == j ? null : Relier(i, Port(i), j, Port(j), null);
            }
        }
        return null;
    }
    Guide.Cible? VersConsole(string nom)
    {
        var m = partie.monde; if (m.lointains.ContainsKey(nom)) nom = m.etiquettes.FirstOrDefault(x => x.Value is Cisco && faces.ContainsKey(x.Value)).Key; if (nom == null || !m.etiquettes.TryGetValue(nom, out var a) || !faces.TryGetValue(a, out var f)) return null;
        if (main.Tenu && main.Tenu == tech.Fil) { var p = f.GetComponentsInChildren<PortRJ45>().FirstOrDefault(x => x.name == "Console_RJ45"); return p ? new Guide.Cible(p.transform.position, "Prise console de " + nom, .035f) : null; }
        if (AuBout != nom) return new Guide.Cible(tech.console.boutA.TransformPoint(0, .003f, -.02f), "Câble console, pour " + nom, .06f); if (!tech.Usb) return new Guide.Cible(tech.adaptateur.boutB.position, "Fiche USB, à brancher", .06f); return Guide.Sur(tech.portable, "Portable : console de " + nom);
    }
    string Dire(PortRJ45 p) { if (!prises.TryGetValue(p, out var i)) return p.name.Replace('_', ' '); int k = Array.IndexOf(b.panneau, p); return k >= 0 ? $"Panneau, port {k + 1:00}" : i.ap is Switch ? $"{Nom(i.ap)}, port {i.num[(i.num.LastIndexOf('/') + 1)..]}" : $"{Nom(i.ap)}, {i.Court}"; }
    Guide.Cible? Relier(Interf i, PortRJ45 p, Interf j, PortRJ45 q, Appareil nimporte)
    {
        if (!p || !q) return null; Guide.Cible V(PortRJ45 x) => new(x.transform.position, Dire(x), .035f); Guide.Cible Bout(Branchement c, int e, string n) { var k = c.GetComponent<CableSouple>(); return new((e == 0 ? k.boutA : k.boutB).TransformPoint(0, .003f, -.02f), n, .045f); }
        bool Bon(PortRJ45 x) => x == q || nimporte != null && prises.TryGetValue(x, out var y) && y.ap == nimporte; var t = main.Tenu; if (t && t != tech.Fil) { var z = t.Port(1 - main.BoutTenu); if (z == p) return V(q); if (z && !Bon(z)) return Bout(t, 1 - main.BoutTenu, "Débrancher ici"); return V(p); }
        foreach (var c in cordons) { if (!c || !(c.Port(0) ^ c.Port(1))) continue; int e = c.Port(0) ? 0 : 1; if (c.Port(e) == p || Bon(c.Port(e))) return Bout(c, 1 - e, "L'autre bout"); }
        if (p.Cordon && p.Cordon.Port(0) && p.Cordon.Port(1)) return Bout(p.Cordon, p.Cordon.Port(0) == p ? 1 : 0, "Débrancher ici"); if (q.Cordon && nimporte == null) return Bout(q.Cordon, q.Cordon.Port(0) == q ? 0 : 1, "Débrancher ici");
        Branchement pres = null; float md = 1e9f; foreach (var c in cordons) { if (!c || c.Port(0) || c.Port(1) || Main.AuBras(c) || c.coupure.Any(v => v > 0)) continue; var pt = c.GetComponent<CableSouple>().Points; if (!pt.IsCreated) continue; float d = ((Vector3)pt[pt.Length / 2] - main.transform.position).sqrMagnitude; if (d < md) { md = d; pres = c; } }
        if (!pres) return V(p); var l = pres.GetComponent<CableSouple>().Points; return new Guide.Cible(l[l.Length / 2], "Un cordon neuf", .14f);
    }

    // ------------------------------------------------------------------ les paroles
    bool finie; string Comment(EtapeNiveau e) => e.indices.Length > 1 ? e.indices[1] : null; void Consigne() { if (partie.Etape is { } e) vue.Fixer(e.but, Comment(e)); }
    void Dire(bool debut)
    {
        if (EnVisite) return; var e = partie.Etape; faitsEtape.Clear(); rappels = 0; guide.Avance(); vue.Oublier(Ment); if (debut) { vue.carnet = Carnet; Dit(niveau.histoire); Dit(Lecons.Cours(niveau.n)); } if (e == null) return; if (!debut && e.parole == null) Dit(Paroles.De("ment_g0" + (2 + bravo++ % 3)));
        Consigne(); Dit(e.parole); Dit(Lecons.Etape(niveau.n, partie.etape));
    }
    /// L'étape a changé pendant qu'on était devant l'écran : ce qui n'a pas été dit là-bas est dit ici.
    void Reprendre(int avant) { if (partie.etape == avant) return; faitsEtape.Clear(); rappels = 0; guide.Avance(); vue.Oublier(Ment); foreach (var t in EcranLabo.Restes) Dit(t); }

    /// La visite est finie : on choisit la suite.
    public void FinirVisite()
    {
        Bloquer(true); Time.timeScale = 0; menu = Kit.Toile("Fin_visite", 70); var p = Kit.Plein("Fond", menu.transform); p.Fond(new(Kit.Nuit.r, Kit.Nuit.g, Kit.Nuit.b, .82f), 0, true); Kit.Cadre("Titre", p, 96, 118, 1200, 80).Texte("Visite terminée", 60, Kit.Blanc, TextAnchor.MiddleLeft, true); Kit.Cadre("Barre", p, 98, 206, 92, 6).Fond(Kit.Or, 3); Kit.Cadre("Ou", p, 96, 228, 1100, 70).Texte("Tu peux la refaire quand tu veux, depuis l'accueil.", 24, Kit.Gris, TextAnchor.UpperLeft); float y = 356; var n = Aventure.Prochain ?? Programme.Numero(1);
        foreach (var (t, f) in new (string, Action)[] { ($"Commencer le niveau {n.n}", () => { Fermer(); Aventure.EnCours = true; if (Possible(n.n)) Entrer(n.n); else { Aventure.Attendu = n.n; Quitter(); } }), ("Continuer à regarder", Fermer), ("Retour à l'accueil", Quitter) }) { Kit.Bouton(p, 96, y, 520, 62, t, f, y < 400, 28); y += 74; }
    }
}
