using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Reseau;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Input = Entree;

/// Un niveau joué pour de vrai dans la Maison du Réseau : le matériel est dans la baie, les postes à côté, et chaque cordon branché à la main devient un lien du réseau simulé.
/// Chaque poste arrive par le mur au panneau de brassage : le poste n° 1 au port 1, comme au prologue.
public partial class SalleReseau : MonoBehaviour
{
    [Serializable] public class Baie { public string piece; public Transform racine; public PortRJ45[] panneau; public VoyantsSwitch[] switchs, routeurs; public UniteCentrale[] postes; }
    public Baie[] baies; public CableSouple modele; public Main main; public Affichage vue; public Joueur joueur; public Transform bac; public Texture horsLigne, enLigne; public int essaiNiveau; public Technicien tech; public Cabine cabine, trajet;
    public static SalleReseau Actif { get; private set; } public static int Demande; public static bool Occupe => Actif && (EcranLabo.Ouvert || Actif.menu); public Partie Partie => partie;
    /// Niveaux que ce matériel permet : les autres demandent la borne ou les téléphones, et se jouent sur le plan.
    public static bool Possible(int n) => n is not (0 or 17 or 18) && Application.CanStreamedLevelBeLoaded("Maison"); // GE 0/0/2 est une cage SFP : un module cuivre y est monté
    public bool EnCrise => niveau != null && niveau.n == Programme.Panne;
    Partie partie; Niveau niveau; Baie b; Canvas menu; float cumul, voyants; string but; readonly Dictionary<PortRJ45, Interf> prises = new(); readonly Dictionary<Appareil, VoyantsSwitch> faces = new(); readonly Dictionary<Poste, UniteCentrale> postes = new(); readonly List<Branchement> cordons = new(); readonly Dictionary<Interf, bool> ecran = new();
    public IReadOnlyList<Branchement> Cordons => cordons; public Baie LaBaie => b; public PortRJ45 Prise(string port) { var i = partie.monde.Port(port); return prises.First(x => x.Value == i).Key; }

    void Awake() { Actif = this; } void OnDestroy() { if (Actif == this) Actif = null; }
    void Start() { EnVisite = Visite.Demandee; Visite.Demandee = false; Accueillir(); int n = Demande > 0 ? Demande : essaiNiveau; Demande = 0; HeureJeu.Regler(7 * 60 + 30); HeureJeu.Vitesse = 1; main.Numero = p => { int i = Array.IndexOf(b.panneau, p); if (i >= 0) return i + 1; return prises.TryGetValue(p, out var f) && f.ap is Switch ? int.Parse(f.num[(f.num.LastIndexOf('/') + 1)..]) : 0; }; Installer(Programme.Numero(EnVisite ? 10 : n > 0 ? n : 1)); if (EnVisite) gameObject.AddComponent<Visite>().Lancer(this); }

    // ------------------------------------------------------------------ mise en place
    static bool Seche(Interf i) => i.type == "GigabitEthernet" && !i.Virtuel;
    /// Le labo où se joue un niveau : le sien s'il en a un, sinon les pairs au B et les impairs au A.
    public static string Piece(Niveau n) => n.lieu.StartsWith("Labo réseau") ? n.lieu : n.n % 2 == 0 ? "Labo réseau B" : "Labo réseau A";
    void Installer(Niveau n)
    {
        niveau = n; partie = new Partie(n, Environment.TickCount & 0xffff); var m = partie.monde; scenes = partie.scenes; { var l = baies.Where(x => x.piece == Piece(n)).ToArray(); b = l[Mathf.Min(1, l.Length - 1)]; /* la baie du milieu : derrière elle, rien ne gêne la porte de la salle */ } prises.Clear();
        int s = 0, r = 0, p = 0; foreach (var (nom, a) in m.etiquettes.Where(x => !m.lointains.ContainsKey(x.Key)).Select(x => (x.Key, x.Value)))
        {
            if (a is Switch) { var v = b.switchs[s++]; faces[a] = v; foreach (var i in a.interfaces.Where(i => Seche(i) && i.num.StartsWith("1/0/"))) { int k = int.Parse(i.num[4..]); if (k <= 24) prises[v.GetComponentsInChildren<PortRJ45>().First(x => x.name == $"Port_{k:00}")] = i; } Nommer(v.gameObject, nom, "Sa prise console est à l'arrière", "Un switch Catalyst 9200L. On le règle depuis le portable, par le câble console.", null, true); }
            else if (a is Routeur) { var v = b.routeurs[r++]; faces[a] = v; foreach (var i in a.interfaces.Where(Seche)) if (i.num is "0/0/0" or "0/0/1" or "0/0/2") prises[v.GetComponentsInChildren<PortRJ45>().First(x => x.name == "GE" + i.num[^1])] = i; Nommer(v.gameObject, nom, "Sa prise console est à l'arrière", "Un routeur ISR 4331. À gauche, Gi0/0/0 en haut et Gi0/0/1 en bas. À droite, Gi0/0/2 dans son module cuivre.", null, false); }
            else if (a is Poste q) { var u = b.postes[p]; prises[b.panneau[p]] = q.Carte; postes[q] = u; p++; if (!u.Allume) u.Appuyer(); foreach (var o in new[] { u.gameObject, u.ecran.gameObject }) Nommer(o, "Poste " + nom, "Clic : s'asseoir devant", $"Relié par le mur au port {p} du panneau de brassage.", nom, false); }
        }
        // ce qui part vers une autre ville arrive de l'opérateur par le mur, sur les derniers ports du panneau
        string dehors = ""; int d = 24; foreach (var i in m.etiquettes.Where(x => !m.lointains.ContainsKey(x.Key)).SelectMany(x => x.Value.interfaces).Where(i => i.autre != null && m.lointains.ContainsKey(Nom(i.autre.ap))).ToList()) { prises[b.panneau[d - 1]] = i.autre; string l = m.lointains[Nom(i.autre.ap)]; dehors += $"Port {d} : {(i.desc != null ? i.desc.ToLowerInvariant() + ", " : "")}{(l.StartsWith("Chez") ? "arrivée de l'opérateur" : "vers " + l)}\n"; d--; } arrivees = dehors;
        var pa = b.panneau[0].GetComponentInParent<CassettePanneau>() ? b.panneau[0].transform : b.panneau[0].transform; while (pa.parent && !pa.name.StartsWith("U")) pa = pa.parent; int nb = p; Nommer(pa.gameObject, "Panneau de brassage", null, "Port 1 : " + string.Join(", port ", postes.Keys.Select((q, i) => (i == 0 ? "" : i + 1 + " : ") + "poste " + Nom(q))) + "." + (dehors == "" ? "" : "\n" + dehors.TrimEnd()), null, true);
        var vus = new HashSet<Interf>(); foreach (var i in m.etiquettes.Values.SelectMany(a => a.interfaces).Where(i => i.autre != null).ToList()) { var (x, y) = (Port(i), Port(i.autre)); if (x && y && vus.Add(i) && vus.Add(i.autre)) { var c = Tendre(x, y); if (m.sim.cables_coupes.Contains(i) || m.sim.cables_coupes.Contains(i.autre)) c.coupure[1] = c.coupure[2] = .4f; } }
        CableSouple.Stabiliser(cordons.Select(c => c.GetComponent<CableSouple>()).ToList(), 4); // les cordons en place pendent déjà quand on arrive
        int libres = n.n == 1 ? 4 : 3; neufs = libres; annonce = false; for (int k = 0; k < libres; k++) { var (c, br) = Neuf("Cordon_neuf_" + k, .9107f); Poser(k, c); string cle = $"{b.racine.position}|{b.postes.Length}|{libres}|{k}"; if (reposes.TryGetValue(cle, out var f)) Sauvegarde.Remettre(f, c); else StartCoroutine(Retenir(cle, c, br)); StartCoroutine(Surveiller(k, c, br)); } tech.Installer(b.racine); CableSouple.Stabiliser(new() { tech.console, tech.adaptateur }, 4); { var e = tech.portable.GetComponent<Element>(); e.geste = "Clic : ouvrir la console"; e.agir = EnVisite ? null : Console; if (EnVisite) e.geste = null; } origine.Clear(); foreach (var i in prises.Values) if (i.autre != null) origine[i] = i.autre; Branchement.Recenser(); Placer(); PlacerMentor(); if (EnVisite && mentor) suite.Poser(Accompagnateur.Place(new Vector3(-1.6f, 0, .1f), Vector3.right, 1.5f, .35f, b.racine.position.y + .01f), new Vector3(-1.6f, 0, .6f)); Dire(true);
    }
    /// Un cordon neuf ne retombe qu'une fois : sa forme au repos est gardée, puis reprise telle quelle quand on recommence.
    static readonly Dictionary<string, Sauvegarde.Fil> reposes = new();
    IEnumerator Retenir(string cle, CableSouple c, Branchement br) { while (c && !c.Fige) { if (c.EnMain || br.Port(0) || br.Port(1)) yield break; yield return null; } if (c) reposes[cle] = Sauvegarde.Lever(c, br); }
    string Nom(Appareil a) => partie.monde.etiquettes.First(x => x.Value == a).Key; PortRJ45 Port(Interf i) => prises.FirstOrDefault(x => x.Value == i).Key;
    void Nommer(GameObject o, string nom, string geste, string role, string appareil, bool num) { if (!o.TryGetComponent<Element>(out var e)) e = o.AddComponent<Element>(); e.nom = nom; e.geste = geste; e.role = role; e.numeros = num; e.agir = appareil == null ? null : () => Ouvrir(appareil); }
    /// On sort de l'ascenseur, et on marche jusqu'à la baie. En recommençant, on reste devant elle.
    void Placer()
    {
        if (b.racine.GetComponentInChildren<PorteBattante>() is { } p0) p0.Placer(0, 100); if (!cabine) { if (EnVisite) Couloir(); else Devant(); return; } bool arrive = Cabine.Arrivee && !Cabine.Directe; Cabine.Arrivee = false; if (arrive && trajet) EnTrajet = true; Mission(cabine); cabine.Caler(1); cabine.Regler(0); cabine.Vivante(arrive); cabine.Etage("1", Cabine.Noms[1]); Desservir(); bool roule = arrive && EnTrajet; if (trajet) { trajet.gameObject.SetActive(roule); if (roule) { var ht = trajet.transform.position; ht.y = Cabine.Etg; trajet.transform.position = ht; trajet.Regler(0); Mission(trajet); trajet.Etage("0", "Rez-de-chaussée"); } } var ou = roule ? trajet : cabine; if (!arrive) { if (EnVisite) Couloir(); else Devant(); return; }
        var cc = joueur.GetComponent<CharacterController>(); cc.enabled = false; joueur.transform.position = ou.transform.TransformPoint(Cabine.Place + Vector3.up * .02f); cc.enabled = true; joueur.Regarder(cabine.transform.eulerAngles.y + 180 + Cabine.Lacet, Cabine.Tangage); StartCoroutine(Sortir());
    }
    void Mission(Cabine c) { if (EnVisite) c.Mission("Maison du Réseau", "Visite guidée", "Le matériel, présenté pièce par pièce."); else c.Mission(b.piece, $"{niveau.n}. {niveau.titre}", niveau.objectif); }
    void Couloir() { var cc = joueur.GetComponent<CharacterController>(); cc.enabled = false; joueur.transform.position = new(-1.6f, b.racine.position.y + .01f, .6f); cc.enabled = true; joueur.Regarder(100, 2); }
    public string Chemin => $"Sors de l'ascenseur et va au {char.ToLower(b.piece[0])}{b.piece[1..]} : la baie ouverte t'attend.";
    public bool EnTrajet { get; private set; }
    IEnumerator Sortir()
    {
        yield return null; if (!EnVisite) vue.Fixer(Chemin, "Suis le repère orange");
        if (EnTrajet) { enMouvement = true; yield return trajet.Voyage(0, 1, () => true); Passer(trajet, cabine); yield return Rendre(); }
        yield return new WaitForSeconds(.35f);
        StartCoroutine(Ouvrir()); while (Dedans) yield return null;
        if (EnVisite) yield break; while (Vector3.Distance(joueur.transform.position, b.racine.position) > 3.2f) yield return null; Consigne(); // le but ne s'affiche qu'une fois devant la baie
    }
    IEnumerator Ouvrir() { enMouvement = true; yield return cabine.Bouger(true); enMouvement = false; yield return Guetter(); }
    public void AllerDevant() => Devant(); public PortRJ45 PortDe(Interf i) => Port(i); // pour l'essai automatique
    /// D'un niveau au suivant, le bâtiment est déjà là : un fondu, la cabine, et la baie se prépare pendant la montée. Aucun chargement.
    IEnumerator Trajet(Niveau n)
    {
        Bloquer(true); var c = Kit.Toile("Voile", 100); var v = Kit.Plein("Noir", c.transform).Fond(Color.black); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .35f) { v.color = new(0, 0, 0, t); yield return null; } v.color = Color.black; yield return null;
        if (b.racine.GetComponentInChildren<PorteBattante>() is { } p) p.Placer(0, 0); HeureJeu.Regler(7 * 60 + 30); Cabine.Arrivee = true; Cabine.Lacet = 0; Cabine.Tangage = 2; EnTrajet = trajet; Remettre(n); Bloquer(false); { yield return null; yield return Cabine.Calme(.15f, 5); } // la baie se prépare dans le noir : l'image ne revient qu'une fois régulière
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .5f) { v.color = new(0, 0, 0, 1 - t); yield return null; } Destroy(c.gameObject);
    }
    void Devant() { var t = b.racine; var p = t.position + t.forward * 1.45f; p.y = t.position.y + .01f; var cc = joueur.GetComponent<CharacterController>(); cc.enabled = false; joueur.transform.SetPositionAndRotation(p, Quaternion.LookRotation(-t.forward)); cc.enabled = true; joueur.Regarder(joueur.transform.eulerAngles.y, 4); }

    // ------------------------------------------------------------------ cordons
    public static List<Vector3> Courbe(IList<Vector3> q)
    {
        var l = new List<Vector3>(); for (int i = 0; i < q.Count - 1; i++) { Vector3 a = q[Mathf.Max(i - 1, 0)], u = q[i], c = q[i + 1], d = q[Mathf.Min(i + 2, q.Count - 1)]; float lg = (c - u).magnitude; Vector3 t0 = i == 0 ? c - u : (c - a).normalized * lg, t1 = i == q.Count - 2 ? c - u : (d - u).normalized * lg; int n = Mathf.Max(2, Mathf.CeilToInt(lg / .008f)); for (int k = 0; k < n; k++) { float s = k / (float)n, s2 = s * s, s3 = s2 * s; l.Add(u * (2 * s3 - 3 * s2 + 1) + t0 * (s3 - 2 * s2 + s) + c * (3 * s2 - 2 * s3) + t1 * (s3 - s2)); } } l.Add(q[^1]); return l;
    }
    public static float Long(List<Vector3> l) { float s = 0; for (int i = 1; i < l.Count; i++) s += (l[i] - l[i - 1]).magnitude; return s; }
    (CableSouple, Branchement) Neuf(string nom, float longueur) { var c = Instantiate(modele, transform); c.name = nom; c.longueur = longueur; c.gameObject.SetActive(true); var br = c.GetComponent<Branchement>(); br.coupure = new float[8]; cordons.Add(br); return (c, br); }
    /// Un cordon déjà en place : les deux fiches enclenchées, le câble qui pend devant la baie.
    Branchement Tendre(PortRJ45 x, PortRJ45 y)
    {
        Vector3 A = x.transform.position, B = y.transform.position, av = -x.transform.forward, dr = Vector3.Cross(Vector3.up, av); float ecart = Vector3.Distance(A, B), L = ecart < .34f ? .5f : ecart < .8f ? 1 : 2; var (c, br) = Neuf("Cordon_" + cordons.Count, L == 1 ? .9107f : L == .5f ? .4107f : 1.9107f); c.boutA.SetPositionAndRotation(A, x.transform.rotation); c.boutB.SetPositionAndRotation(B, y.transform.rotation);
        Vector3 a = c.boutA.TransformPoint(c.Ancre * .001f), d = c.boutB.TransformPoint(c.Ancre * .001f), bas = Vector3.down; float cote = .02f * ((cordons.Count * 7) % 5 - 2), lo = 0, hi = 1.2f; IList<Vector3> R(float h) { var a1 = a + av * .035f; var d1 = d + av * .035f; float y0 = Mathf.Min(a.y, d.y); var m = (a1 + d1) / 2 + av * (.05f + h * .10f) + dr * cote; m.y = y0 - h * .45f; return new[] { a, a1, a1 + av * .02f + (m - a1) * .35f, m, d1 + av * .02f + (m - d1) * .35f, d1, d }; }
        for (int i = 0; i < 30; i++) { float h = (lo + hi) / 2; if (Long(Courbe(R(h))) < c.longueur) lo = h; else hi = h; } c.Poser(Courbe(R((lo + hi) / 2)).ToArray(), x.transform.up, y.transform.up); br.Restaurer(0, x); br.Restaurer(1, y); c.Tenir(0, A, x.transform.rotation); c.Tenir(1, B, y.transform.rotation); return br;
    }
    /// Un cordon neuf, posé en trois brins sur un bureau, à gauche de la souris. Bureau de 120 × 70 cm ; demi-tours de 24 mm de rayon. La place est vérifiée : un plateau dessous, rien dessus.
    readonly HashSet<(int, int)> placesPrises = new(); readonly Dictionary<CableSouple, Vector3[]> bonnes = new();
    /// Un cordon neuf qui quitte le bureau tout seul est noté, puis reposé ailleurs. Dès qu'une main le prend, on n'y touche plus.
    IEnumerator Surveiller(int k, CableSouple c, Branchement br)
    {
        float y0 = c.Points[c.Points.Length / 2].y; int fois = 0;
        for (float t = 0; t < 3; t += Time.deltaTime)
        {
            yield return null; if (!c || c.EnMain || br.Port(0) || br.Port(1)) yield break; float bas = float.MaxValue; foreach (var q in c.Points) bas = Mathf.Min(bas, q.y); if (bas > y0 - .04f) continue;
            Debug.Log($"CORDON tombé : {c.name}, {(y0 - bas) * 100:F0} cm sous le bureau après {t:F2} s, image de {Time.deltaTime * 1000:F0} ms"); if (++fois > 3) yield break; Poser(k, c); t = 0;
        }
    }
    /// Le cordon neuf garde le pli de son emballage : il dort sur le plateau et ne bouge que si on le prend.
    static void Plier(CableSouple c, Vector3[] t) { c.Poser(t.Select(p => p + Vector3.down * .0036f).ToArray(), Vector3.up, Vector3.up); c.Dormir(); }
    void Poser(int k, CableSouple c)
    {
        const float R = .024f; float brin = (c.longueur - 2 * Mathf.PI * R) / 3; Vector3[] secours = null; Physics.SyncTransforms();
        for (int essai = 0; essai < b.postes.Length * 2; essai++)
        {
            int po = (k + essai) % b.postes.Length, rang = essai / b.postes.Length; if (k >= 2 && essai < 2 * b.postes.Length) rang = 1 - rang; if (placesPrises.Contains((po, rang))) continue;
            var u = b.postes[po]; Vector3 ec = u.ecran.transform.position, av = u.transform.forward, dr = Vector3.ProjectOnPlane(u.transform.position - ec, Vector3.up); dr = (dr - av * Vector3.Dot(dr, av)).normalized; var o = ec + dr * .06f + av * .44f; o.y = u.transform.position.y + .007f; // milieu du bord avant
            float x0 = -.375f - .115f * rang; var l = new List<Vector3>(); Vector3 P(float x, float z) => o + dr * x - av * (.14f + z);
            for (int q = 0; q < 3; q++) { for (int i = 0; i <= 30; i++) l.Add(P(x0 - 2 * R * q, brin * (q % 2 == 0 ? i / 30f : 1 - i / 30f))); if (q < 2) for (int i = 1; i < 12; i++) { float a = Mathf.PI * i / 12; l.Add(P(x0 - 2 * R * q - R * (1 - Mathf.Cos(a)), q % 2 == 0 ? brin + R * Mathf.Sin(a) : -R * Mathf.Sin(a))); } }
            var t = l.ToArray(); secours ??= t; int vide = 0; foreach (var p in t) if (!Physics.Raycast(p + Vector3.up * .06f, Vector3.down, out var h, .09f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.point.y - (o.y - .007f)) > .006f) vide++;
            foreach (var p in t) if (!Physics.Raycast(p - dr * .14f + Vector3.up * .3f, Vector3.down, .33f, ~0, QueryTriggerInteraction.Ignore)) vide++; // le cordon se déploie : il lui faut du plateau à côté, pas le bout de la rangée
            if (vide > 0) { Debug.Log($"CORDON place refusée : poste {po}, rang {rang}, {vide} points sur {t.Length}"); continue; }
            placesPrises.Add((po, rang)); bonnes[c] = t; Debug.Log($"CORDON place : {c.name}, poste {po}, rang {rang}, en {o}"); Plier(c, t); return;
        }
        Plier(c, bonnes.TryGetValue(c, out var bonne) ? bonne : secours); // plus de place libre : il retourne à la sienne, jamais au-dessus du vide
    }
    /// Plus aucun bon cordon libre : le Mentor en repose deux sur un bureau. Au plus dix cordons neufs par niveau.
    int neufs; bool annonce; void Fournir()
    {
        if (neufs >= 10 || main.Occupee || cordons.Any(c => c && !c.Port(0) && !c.Port(1) && c.coupure.All(f => f <= 0))) return; placesPrises.Clear();
        for (int i = 0; i < 2; i++) { int k = i; var (c, br) = Neuf("Cordon_neuf_" + neufs++, .9107f); Poser(k, c); StartCoroutine(Surveiller(k, c, br)); } Branchement.Recenser(); if (!annonce) { annonce = true; vue.Dire(Ment, "Plus de cordons ? Je t'en ai posé d'autres sur le bureau."); }
    }
    /// Quand l'histoire change un lien (le Mentor déplace un cordon, quelqu'un prend une prise), les vrais cordons suivent.
    int scenes; void Accorder()
    {
        var sim = partie.monde.sim; bool change = false;
        foreach (var c in cordons.ToList()) { if (!c || !c.Port(0) || !c.Port(1) || !c.Enclenche(0) || !c.Enclenche(1) || !prises.TryGetValue(c.Port(0), out var x) || !prises.TryGetValue(c.Port(1), out var y)) continue; if (x.autre == y) { if (c.coupure.All(f => f <= 0) && (sim.cables_coupes.Contains(x) || sim.cables_coupes.Contains(y))) c.coupure[1] = c.coupure[2] = .4f; continue; } if (main.Tenu == c) main.Oublier(); cordons.Remove(c); c.Detacher(); c.gameObject.SetActive(false); Destroy(c.gameObject); change = true; }
        var vus = new HashSet<Interf>(); foreach (var i in partie.monde.etiquettes.Values.SelectMany(a => a.interfaces).Where(i => i.autre != null).ToList()) { var (p, q) = (Port(i), Port(i.autre)); if (!p || !q || !vus.Add(i) || !vus.Add(i.autre) || cordons.Any(c => c && (c.Port(0) == p && c.Port(1) == q || c.Port(0) == q && c.Port(1) == p))) continue; if (p.Cordon || q.Cordon) continue; Tendre(p, q); change = true; }
        if (change) { Branchement.Recenser(); Accords++; }
    }
    public int Accords { get; private set; }
    /// Ce que les mains ont fait devient le réseau : un lien pour chaque cordon enclenché des deux côtés.
    void Relire()
    {
        var sim = partie.monde.sim; var vus = new HashSet<Interf>(); bool change = false;
        foreach (var c in cordons) if (c && c.Port(0) && c.Port(1) && c.Enclenche(0) && c.Enclenche(1) && prises.TryGetValue(c.Port(0), out var x) && prises.TryGetValue(c.Port(1), out var y)) { vus.Add(x); vus.Add(y); if (x.autre == y) continue; sim.Relier(x, y); if (c.coupure.Any(f => f > 0)) sim.cables_coupes.Add(x); change = true; }
        foreach (var i in prises.Values) if (i.autre != null && !vus.Contains(i) && prises.ContainsValue(i.autre)) { sim.Couper(i); change = true; } if (change) cumul = 1;
    }

    // ------------------------------------------------------------------ vie du niveau
    void Update()
    {
        if (partie == null) return; if (EcranLabo.Ouvert) { Eclairer(); return; } if (menu) { if (Input.GetKeyDown(KeyCode.Escape)) Fermer(); return; }
        if (Input.GetKeyDown(KeyCode.Escape) || Touches.Appui(Geste.Pause)) { if (vue.CarnetOuvert) vue.Fermer(); else Menu(); return; }
        cumul += Time.deltaTime; if (cumul < .2f) return; float dt = Mathf.Min(cumul, 1); cumul = 0; if (partie.scenes != scenes) { scenes = partie.scenes; Accorder(); } if (EnVisite) { partie.Avancer(dt); Eclairer(); return; } Relire(); Fournir(); partie.Avancer(dt); while (partie.Regarder()) { Bouton.Son?.Invoke("etape"); Dire(false); } Eclairer(); if (partie.Terminee && !finie) { finie = true; Bouton.Son?.Invoke("etape"); vue.Oublier(Ment); Dit(Paroles.De("ment_g01")); vue.Fixer("Terminer le niveau", "Relis ton travail, puis assieds-toi devant un poste"); }
    }
    string Carnet() { if (EnVisite) return "<b>Visite guidée</b>\nLe matériel de la Maison du Réseau, pièce par pièce.\n\nSuis le Mentor et le repère orange."; var t = new System.Text.StringBuilder($"<b>{niveau.n}. {niveau.titre}</b>\n{niveau.objectif}\n\n"); for (int i = 0; i < niveau.etapes.Length; i++) t.Append(i < partie.etape ? "✓  " : i == partie.etape ? "→  " : "     ").Append(i <= partie.etape ? niveau.etapes[i].but : "Étape " + (i + 1)).Append('\n'); t.Append("\n<b>Câblage du mur</b>\n"); int k = 0; foreach (var p in postes.Keys) t.Append($"Panneau, port {++k} : poste {Nom(p)}\n"); t.Append(arrivees); foreach (var g in partie.monde.lointains.Where(x => !x.Value.StartsWith("Chez")).GroupBy(x => x.Value)) t.Append($"\n<b>{g.Key}</b>\n").Append(string.Join(", ", g.Select(x => x.Key))).Append($"\nEntrée par SSH : {Programme.CompteSite}, {Programme.CleSite}\n"); return t.ToString(); } string arrivees = "";
    void Eclairer()
    {
        if (Time.unscaledTime < voyants) return; voyants = Time.unscaledTime + .2f; var V = VoyantsSwitch.Vert; var F = VoyantsSwitch.Rythme.Fixe;
        foreach (var (a, v) in faces.Select(x => (x.Key, x.Value)))
        {
            bool on = a.Allume; if (!on) { v.Eteindre(); continue; } if (a is Switch s) { foreach (int i in new[] { VoyantsSwitch.AlimAC, VoyantsSwitch.AlimPS, VoyantsSwitch.Systeme, VoyantsSwitch.Actif, VoyantsSwitch.Status }) v.Regler(i, F, V); foreach (var i in s.interfaces.Where(i => Seche(i) && i.num.StartsWith("1/0/"))) { int k = int.Parse(i.num[4..]); if (k > 24) continue; var c = EcranLabo.Voyant(i); v.Regler(k - 1, !i.Lien ? VoyantsSwitch.Rythme.Eteint : c == EcranLabo.Vert ? VoyantsSwitch.Rythme.Clignote : F, c == EcranLabo.Vert ? V : VoyantsSwitch.Orange); } }
            else { for (int k = 18; k < 20; k++) v.Regler(k, F, V); foreach (var i in a.interfaces.Where(Seche)) { int k = i.num == "0/0/0" ? 0 : i.num == "0/0/1" ? 2 : -1; if (i.num == "0/0/2") { v.Regler(7, F, V); v.Regler(5, i.Lien ? VoyantsSwitch.Rythme.Clignote : VoyantsSwitch.Rythme.Eteint, V); } if (k < 0) continue; v.Regler(k, i.Lien ? F : VoyantsSwitch.Rythme.Eteint, V); v.Regler(k + 1, i.Lien ? VoyantsSwitch.Rythme.Clignote : VoyantsSwitch.Rythme.Eteint, V); } }
        }
        foreach (var (p, u) in postes.Select(x => (x.Key, x.Value))) { bool l = p.Carte.Lien; if (ecran.TryGetValue(p.Carte, out bool av) && av == l) continue; ecran[p.Carte] = l; u.ecran.contenu = l ? enLigne : horsLigne; u.ecran.Afficher(u.Allume); }
    }

    // ------------------------------------------------------------------ écrans
    void Bloquer(bool oui) { joueur.bloque = oui; Joueur.Capturer(!oui); vue.Cacher(oui); }
    public VoyantsSwitch Face(string nom) => faces[partie.monde.etiquettes[nom]];
    /// L'appareil au bout du câble console, ou rien.
    public string AuBout { get { var p = tech.Prise; if (!p || p.name != "Console_RJ45") return null; var v = p.GetComponentInParent<VoyantsSwitch>(); foreach (var (a, f) in faces.Select(x => (x.Key, x.Value))) if (f == v) return Nom(a); return null; } }
    /// Le portable n'ouvre une console que si le câble est branché des deux côtés, dans la bonne prise.
    public void Console()
    {
        string n = AuBout; if (tech.Usb && n != null) { Ouvrir(n); return; } var p = tech.Prise;
        vue.Dire(Ment, !tech.Usb && !p ? "Le câble console n'est branché nulle part. Un bout dans l'USB du portable, l'autre dans la prise CONSOLE, à l'arrière de l'appareil." : !tech.Usb ? "L'appareil est branché, mais pas le portable : il manque la fiche USB." : !p ? "Le portable est prêt. Branche l'autre bout dans la prise CONSOLE de l'appareil, à l'arrière de la baie." : p.name == "Console_RJ45" ? "Cet appareil ne sert pas dans ce niveau. Lis les étiquettes, ou ton carnet." : p.name == "MGMT" ? "Tu es dans la prise de gestion, MGMT. Elle a la même forme, mais c'est de l'Ethernet. Cherche CONSOLE, juste à côté." : p.name == "AUX" ? "Ça, c'est la prise AUX, pour un modem. Cherche CONSOLE, juste à côté." : "Un câble console ne va pas dans une prise réseau. Cherche la prise CONSOLE, à l'arrière.");
    }
    public void Ouvrir(string appareil) { if (EcranLabo.Ouvert || EnVisite) return; int etape0 = partie.etape; Relire(); Bloquer(true); FluxDonnees.Arreter(); var avant = Trajets(); EcranLabo.Dans(partie, niveau, appareil, () => { Bloquer(false); Marquer(appareil); Reprendre(etape0); Consigne(); foreach (var t in Trajets()) if (!avant.Contains(t)) { FluxDonnees.Passer(this, t); break; } }, Quitter); }
    /// Le dernier trajet connu de chaque appareil du niveau : un nouveau veut dire qu'un ping vient de partir.
    HashSet<List<Etape>> Trajets() => new(partie.monde.Trajets);
    void Menu()
    {
        Bloquer(true); Time.timeScale = 0; menu = Kit.Toile("Pause", 70); var p = Kit.Plein("Fond", menu.transform); p.Fond(new(Kit.Nuit.r, Kit.Nuit.g, Kit.Nuit.b, .82f), 0, true); Kit.Cadre("Titre", p, 96, 118, 900, 80).Texte("Pause", 60, Kit.Blanc, TextAnchor.MiddleLeft, true); Kit.Cadre("Barre", p, 98, 206, 92, 6).Fond(Kit.Or, 3); Kit.Cadre("Ou", p, 96, 228, 900, 70).Texte(EnVisite ? "Visite guidée" : $"{niveau.n}. {niveau.titre}\n{(partie.Etape?.but ?? "Niveau réussi")}", 22, Kit.Gris, TextAnchor.UpperLeft); float y = 356;
        foreach (var (t, f) in new (string, Action)[] { ("Continuer", Fermer), ("Demander la commande (un indice)", () => { var i = partie.Indice(); Fermer(); if (i != null) vue.Dire(Ment, i); }), (EnVisite ? "Recommencer la visite" : "Recommencer le niveau", () => { Fermer(); if (EnVisite) Visite.Entrer(); else Recommencer(); }), ("Quitter la salle", Quitter) }) { if (EnVisite && t.StartsWith("Demander")) continue; Kit.Bouton(p, 96, y, 460, 62, t, f, t == "Continuer", 28); y += 74; }
    }
    void Fermer() { if (menu) Destroy(menu.gameObject); menu = null; Time.timeScale = 1; Bloquer(false); }
    /// Le même niveau, remis en place sur-le-champ : aucun chargement.
    public void Recommencer() => Remettre(niveau);
    void Remettre(Niveau n)
    {
        StopAllCoroutines(); main.Oublier(); vue.Taire(); EnVisite = false; vise = null; if (TryGetComponent<Visite>(out var vi)) { vi.StopAllCoroutines(); Destroy(vi); } foreach (var c in cordons) if (c) { c.Detacher(); c.gameObject.SetActive(false); Destroy(c.gameObject); } foreach (var v in faces.Values) { v.Eteindre(); if (v.TryGetComponent<Element>(out var e)) e.agir = null; } foreach (var u in postes.Values) { u.ecran.contenu = horsLigne; u.ecran.Afficher(u.Allume); foreach (var o in new[] { u.gameObject, u.ecran.gameObject }) if (o.TryGetComponent<Element>(out var e)) DestroyImmediate(e); }
        cordons.Clear(); faces.Clear(); postes.Clear(); ecran.Clear(); placesPrises.Clear(); bonnes.Clear(); finie = false; cumul = 0; Installer(n);
    }
    void Quitter() { Ecrans.VersLabo = !Aventure.EnCours; Lancement.Descend = true; if (trajet && !Cabine.Directe) { if (menu) Destroy(menu.gameObject); menu = null; Time.timeScale = 1; StopAllCoroutines(); vue.Taire(); cabine.StartCoroutine(Descente()); } else Partir(null); }
    /// On redescend dans le bâtiment encore là ; la suite se charge une fois l'ascenseur arrêté en bas.
    IEnumerator Descente()
    {
        Bloquer(true); EnTrajet = true; var c = Kit.Toile("Voile", 100); var v = Kit.Plein("Noir", c.transform).Fond(Color.black); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .35f) { v.color = new(0, 0, 0, t); yield return null; } v.color = Color.black; yield return null;
        cabine.Regler(0); var ht = trajet.transform.position; ht.y = Cabine.Etg; trajet.transform.position = ht; trajet.gameObject.SetActive(true); trajet.Regler(0); trajet.Vivante(true); trajet.Mission("Maison du Réseau", "À bientôt", "Tes étoiles sont gardées. La baie t'attend quand tu veux."); trajet.Etage("1", "Premier étage"); var cc = joueur.GetComponent<CharacterController>(); cc.enabled = false; joueur.transform.position = trajet.transform.TransformPoint(Cabine.Place + Vector3.up * .02f); cc.enabled = true; joueur.Regarder(trajet.transform.eulerAngles.y + 180, 2); joueur.bloque = false; yield return null; yield return Cabine.Calme(.15f, 5);
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .5f) { v.color = new(0, 0, 0, 1 - t); yield return null; } Destroy(c.gameObject); yield return trajet.Voyage(1, 0, () => true);
        Cabine.Suite = true; Cabine.Lacet = Mathf.DeltaAngle(trajet.transform.eulerAngles.y + 180, main.oeil.transform.eulerAngles.y); Cabine.Tangage = Mathf.DeltaAngle(0, main.oeil.transform.eulerAngles.x); Partir(null);
    }
    public void Descendre() => Quitter();

    static void Partir(string scene) { Time.timeScale = 1; AudioListener.pause = false; Lancement.Vus = true; Lancement.Vers = scene; SceneManager.LoadScene(0); }
    public static void Entrer(int n, bool surPlace = true) { if (surPlace && Actif && Actif.cabine && !Cabine.Directe) { Actif.cabine.StartCoroutine(Actif.Trajet(Programme.Numero(n))); return; } Demande = n; Partir("Maison"); }
}
