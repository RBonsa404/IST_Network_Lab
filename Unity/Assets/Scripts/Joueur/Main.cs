using UnityEngine;
using Input = Entree;

/// Ce que vise le joueur et ce qu'il tient. Clic gauche : prendre, brancher, appuyer. Clic gauche sur un connecteur branché : presser l'ergot et tirer. E ou clic maintenu : pousser une porte.
public class Main : MonoBehaviour
{
    public Camera oeil; public float portee = 1.5f;
    public string Vise { get; private set; } public string Geste { get; private set; } public string Role { get; private set; } public Branchement Tenu => tenu; public int BoutTenu => bout; [System.NonSerialized] public bool suspendu;
    public System.Func<PortRJ45, int> Numero; public event System.Action<Element, int> Vu; public System.Func<Branchement, bool> EtiqueterPossible; public event System.Action<Branchement> Etiqueter; public const float PorteeVue = 2.6f; float champ; // champ : ouverture normale de l'œil
    Branchement tenu; int bout; float recul; PortRJ45 cible; Transform secteur; CableSouple cableSecteur; float avance; bool sort; Vector3 posSortie; Quaternion rotSortie;
    public bool Occupee => tenu || cableSecteur; public bool SurPort => tenu && cible; /* une fiche en face d'un port : le regard ralentit */ public bool DemiBranche => cableSecteur || tenu && tenu.Port(1 - bout); static float Large => Manette.Active ? 1.6f : 1;

    public struct Commande { public bool clic, garde, e, eGarde, tourne, tab, r, lot, dix; public float molette, sourisX; }
    public bool pilote; public Commande cmd; // pilote : les commandes viennent d'un essai, pas du clavier
    void Lire() => cmd = new Commande { clic = Input.GetMouseButtonDown(0), garde = Input.GetMouseButton(0), e = Touches.Appui(global::Geste.Tourner), eGarde = Touches.Tenue(global::Geste.Tourner), tourne = Input.GetMouseButton(1), tab = Touches.Appui(global::Geste.Changer), r = Touches.Appui(global::Geste.Ranger), lot = Touches.Appui(global::Geste.Lot), dix = Touches.Tenue(global::Geste.Courir), molette = Input.mouseScrollDelta.y, sourisX = Input.GetAxisRaw("Mouse X") };
    void Update() { if (!pilote) { if (Cursor.lockState != CursorLockMode.Locked) return; Lire(); } if (suspendu) return; champ = Reglages.A.champ; oeil.fieldOfView = Mathf.MoveTowards(oeil.fieldOfView, cmd.tourne ? champ * .36f : champ, 160 * Time.deltaTime); var r = new Ray(oeil.transform.position, oeil.transform.forward); Role = null; if (tenu) Tenir(r); else if (cableSecteur) TenirFiche(r); else Viser(r); }

    void Viser(Ray r)
    {
        Vise = Geste = null; bool clic = cmd.clic, garde = cmd.garde || cmd.eGarde, touche = Physics.Raycast(r, out var h, PorteeVue, ~0, QueryTriggerInteraction.Ignore); Collider col = touche && h.distance <= portee ? h.collider : null;
        // ce que l'on reconnaît de loin, sans le toucher
        var el = touche ? h.collider.GetComponentInParent<Element>() : null; string nomEl = null; if (el) { int num = el.numeros && Numero != null && PortVise(el, r) is { } pv ? Numero(pv) : 0; nomEl = num == 0 ? el.nom : el.nom.StartsWith("Prise") ? $"{el.nom} P{num:00}" : $"{el.nom}, port {num:00}"; Role = el.role; Vu?.Invoke(el, num); }
        bool commande = el && el.agir != null || col && (col.GetComponentInParent<TesteurCable>() || col.GetComponentInParent<BandeauPrises>()); var demi = Demi(r, out int libre); if (demi && cmd.tab) { Prendre(demi, libre); return; }
        if (Connecteur(r, col ? h.distance : portee, commande ? 1 : Large, out var br, out int e)) { if (br.Port(e) is { } pq0 && Numero != null && Numero(pq0) is > 0 and var nb && pq0.GetComponentInParent<Element>() is { numeros: true } eb) { el = eb; Role = eb.role; nomEl = $"{eb.nom}, port {nb:00}"; Vu?.Invoke(eb, nb); } Vise = br.Port(e) ? $"Cordon branché, {(nomEl != null && el.numeros && nomEl != el.nom ? nomEl : null) ?? br.Port(e).name.Replace('_', ' ')}" : Longueur(br); Geste = br.Port(e) ? "Presser l'ergot et tirer" : "Prendre"; if (EtiqueterPossible != null && EtiqueterPossible(br)) { Geste += "   ·   " + Touches.Nom(global::Geste.Ranger) + " : ranger et étiqueter"; if (cmd.r) { Sons.Jouer("etiquette", .6f); Etiqueter?.Invoke(br); return; } } if (EnLot(br) && Porte < BrasMax) { Geste += $"   ·   {Touches.Nom(global::Geste.Lot)} : un lot de 5"; if (cmd.lot) { StartCoroutine(PrendreLot(br, cmd.dix ? 10 : 5)); return; } } if (clic) Prendre(br, e); return; }
        if (cmd.lot && Porte > 0) { Sortir(); return; } if (!touche && Porte > 0) { Vise = Reste; Geste = $"{Touches.Nom(global::Geste.Lot)} : en prendre un"; }
        if (demi) { Vise = "Cordon branché d'un seul côté"; Geste = $"{Touches.Nom(global::Geste.Changer)} : reprendre l'autre bout"; }
        if (el) { Vise = nomEl; Geste = el.geste ?? (demi ? Geste : null); if (el.agir != null && (clic || cmd.e)) { el.agir(); return; } }
        if (!col) return;
        var fi = FicheSecteur(col.transform, out var cs); if (fi) { Vise = "Cordon d'alimentation du switch"; Geste = "Prendre la fiche"; if (clic) { cableSecteur = cs; secteur = fi; avance = 0; foreach (var p in FindObjectsByType<PriseSecteur>(FindObjectsSortMode.None)) if (p.Fiche == fi) p.Debrancher(); } return; }
        if (col.GetComponentInParent<PorteBattante>() is { } pb) { int i = 0; for (int k = 0; k < pb.vantaux.Length; k++) if (col.transform.IsChildOf(pb.vantaux[k].axe)) i = k; Vise = "Porte"; Geste = pb.verrouillee ? "Fermée à clé" : pb.Angle(i) > 60 ? "Fermer" : "Ouvrir"; if (cmd.clic || cmd.e) { avance = pb.Angle(i) > 60 ? -1 : 1; if (pb.verrouillee) Sons.Jouer("porte_verrou", .8f, h.point); } if (garde) pb.Pousser(i, 22 * avance); return; }
        if (col.GetComponentInParent<TesteurCable>() is { } te) { int k = -1; float pres = .014f; for (int i = 0; i < te.touches.Length; i++) { float d = Vector3.Distance(CentreRendu(te.touches[i]), h.point); if (d < pres) { pres = d; k = i; } } if (k >= 0) { Vise = "Testeur, touche " + new[] { "PORT", "haut", "bas", "MODE", "marche" }[k]; Geste = "Appuyer"; if (clic) StartCoroutine(Appuyer(te, (TesteurCable.Touche)k)); } else Geste = "Clic droit : regarder de près"; return; }
        if (col.GetComponentInParent<BandeauPrises>() is { } bp && SurTouche(bp, h.point)) { Vise = "Interrupteur du bandeau"; Geste = bp.ferme ? "Éteindre" : "Allumer"; if (clic) bp.Basculer(); return; }
        if (col.GetComponentInParent<UniteCentrale>() is { } uc && Vector3.Distance(h.point, uc.bouton.position) < .05f) { Vise = "Bouton de marche"; Geste = uc.Allume ? "Éteindre" : "Allumer"; if (clic) uc.Appuyer(); return; }
        if (col.GetComponentInParent<PorteCoffret>() is { } pc && col.transform.IsChildOf(pc.porte)) { Vise = "Porte du coffret"; Geste = pc.verrouillee ? "Tourner la clé" : pc.Angle > 60 ? "Fermer" : "Ouvrir"; if (cmd.clic || cmd.e) { if (pc.verrouillee) { pc.Tourner(false); Sons.Jouer("coffret_cle", .8f, h.point); avance = 0; } else avance = pc.Angle > 60 ? -1 : 1; } if (garde && !pc.verrouillee) pc.Pousser(.5f * avance); return; }
    }

    static Vector3 CentreRendu(Transform t) { var r = t.GetComponentInChildren<Renderer>(); return r ? r.bounds.center : t.position; }
    static System.Collections.IEnumerator Appuyer(TesteurCable te, TesteurCable.Touche k) { Sons.Jouer("menu_survol", .5f); te.Enfoncer(k, true); te.Appuyer(k, Time.time); yield return new WaitForSeconds(.12f); te.Enfoncer(k, false); }
    static PortRJ45 PortVise(Element el, Ray r) { PortRJ45 p = null; float mieux = .013f; foreach (var x in el.GetComponentsInChildren<PortRJ45>()) { float d = Ecart(r, x.transform.position - x.transform.forward * .007f, PorteeVue, out _); if (d < mieux) { mieux = d; p = x; } } return p; }
    static bool SurTouche(BandeauPrises b, Vector3 p) { foreach (var r in b.rendusTouche) { var x = r.bounds; x.Expand(.012f); if (x.Contains(p)) return true; } return false; }
    static string Longueur(Branchement b) { float l = b.GetComponent<CableSouple>().longueur; return b.name.StartsWith("Croise") ? "Cordon rouge de 1 m" : b.rj45B ? $"Cordon de {(l < .6f ? "0,5" : l < 1.2f ? "1" : "2")} m" : "Câble console"; }
    static Transform FicheSecteur(Transform t, out CableSouple c) { c = t.GetComponentInParent<CableSouple>(); if (!c || !t.IsChildOf(c.boutA)) return null; foreach (var x in c.boutA.GetComponentsInChildren<Transform>()) if (x.name.StartsWith("Fiche_CEE77")) return x; return null; }

    /// Le connecteur visé, ou à défaut le bout le plus proche du câble visé : un câble se prend n'importe où.
    /// Un cordon branché d'un seul côté, à portée de main : son bout libre se reprend sans avoir à le viser.
    Branchement Demi(Ray r, out int e)
    {
        Branchement br = null; e = 0; float mieux = 9; foreach (var b in Branchement.Actifs) for (int k = 0; k < 2; k++) { var p = b.Port(k); if (!p || !b.Enclenche(k) || b.Port(1 - k) || !(k == 0 ? b.rj45B : b.rj45A)) continue; var v = p.transform.position - r.origin; float d = v.magnitude; if (d > 1.7f || Vector3.Dot(v, r.direction) < d * .3f) continue; d *= 2 - Vector3.Dot(v, r.direction) / d; if (d < mieux) { mieux = d; br = b; e = 1 - k; } }
        return br;
    }
    bool Connecteur(Ray r, float max, float large, out Branchement br, out int e)
    {
        br = null; e = 0; float mieux = 1; /* l'écart, compté en marges : un bout qui pend se prend de plus loin qu'une fiche serrée entre deux autres */ foreach (var b in Branchement.Actifs)
        {
            var c = b.Cable; var p = c.Points; if (!p.IsCreated || Vector3.Distance(p[p.Length / 2], r.origin) > 3) continue;
            for (int k = 0; k < 2; k++) { var t = k == 0 ? c.boutA : c.boutB; if (!(k == 0 ? b.rj45A : b.rj45B)) continue; float d = Ecart(r, t.TransformPoint(0, .003f, -.02f), max, out _) / (b.Port(k) ? .012f : large * (b.Port(1 - k) && large > .99f ? .045f : .02f)); if (d < mieux) { mieux = d; br = b; e = k; } }
            if (b.Port(0) && b.Port(1)) continue; int seul = b.Port(0) ? 1 : b.Port(1) ? 0 : -1; if (seul >= 0 && !(seul == 0 ? b.rj45A : b.rj45B)) continue; for (int i = 0; i < p.Length; i += 2) { float d = (Ecart(r, p[i], max, out _) + .004f) / (.014f * large); if (d < mieux) { mieux = d; br = b; e = seul >= 0 ? seul : !b.rj45B || i < p.Length / 2 ? 0 : 1; } }
        }
        return br;
    }
    static float Ecart(Ray r, Vector3 p, float max, out float s) { s = Vector3.Dot(p - r.origin, r.direction); return s < .15f || s > max + .02f ? 9 : (r.origin + r.direction * s - p).magnitude; }

    // --- Lot : des cordons lovés, portés au bras. Ils quittent la scène (loin sous le sol, figés, sans calcul) et reviennent en main un par un.
    public const int BrasMax = 10; public struct Place { public Vector3[] points, pos; public Quaternion[] rot; public float angle; }
    public static readonly System.Collections.Generic.Dictionary<CableSouple, Place> Bras = new(); readonly System.Collections.Generic.List<Branchement> bras = new();
    void Awake() => Bras.Clear();
    public static bool AuBras(Branchement b) => Bras.ContainsKey(b.GetComponent<CableSouple>());
    public int Porte { get { bras.RemoveAll(b => { if (b && b.isActiveAndEnabled && AuBras(b)) return false; if (b) Bras.Remove(b.GetComponent<CableSouple>()); return true; }); return bras.Count; } }
    string Reste => Porte == 1 ? "1 cordon au bras" : $"{Porte} cordons au bras";
    /// Un cordon réseau droit, débranché des deux côtés. Le rouge et le câble console restent à part.
    static bool EnLot(Branchement b) => b.rj45A && b.rj45B && !b.Port(0) && !b.Port(1) && !b.name.StartsWith("Croise");
    static bool AuTesteur(Branchement b) { for (int e = 0; e < 2; e++) if (b.Port(e) && b.Port(e).GetComponentInParent<TesteurCable>()) return true; return false; }
    public System.Collections.IEnumerator PrendreLot(Branchement vise, int combien)
    {
        var c0 = vise.GetComponent<CableSouple>(); Vector3 m0 = c0.Points[c0.Points.Length / 2]; var l = new System.Collections.Generic.List<(float, Branchement)>();
        foreach (var b in Branchement.Actifs.ToArray()) { var c = b.Cable; var p = c.Points; if (!p.IsCreated || b == tenu || !EnLot(b) || AuBras(b)) continue; float d = Vector3.Distance(p[p.Length / 2], m0); if (d < 1) l.Add((b == vise ? -1 : d + (Mathf.Abs(c.longueur - c0.longueur) > .1f ? 1 : 0), b)); } // les plus proches, de même longueur d'abord
        l.Sort((x, y) => x.Item1.CompareTo(y.Item1)); int n = 0; foreach (var (_, b) in l) { if (n >= combien || Porte >= BrasMax) break; if (b == tenu || !EnLot(b)) continue; AuBrasMettre(b); n++; yield return new WaitForSeconds(.08f); }
        if (!Occupee) Sortir();
    }
    void AuBrasMettre(Branchement b)
    {
        var c = b.GetComponent<CableSouple>(); b.Lacher(0); b.Lacher(1); c.Memoriser(); Bras[c] = new Place { points = (Vector3[])c.memoire.Clone(), pos = (Vector3[])c.memPos.Clone(), rot = (Quaternion[])c.memRot.Clone(), angle = c.memAngle }; bras.Add(b);
        var bas = Vector3.down * (60 + bras.Count); for (int i = 0; i < c.memoire.Length; i++) c.memoire[i] += bas; for (int e = 0; e < 2; e++) c.memPos[e] += bas; c.Reposer();
    }
    /// Le cordon suivant glisse du bras à la main, encore lové.
    void Sortir()
    {
        if (Occupee || Porte == 0) return; var b = bras[0]; bras.RemoveAt(0); var c = b.GetComponent<CableSouple>(); Bras.Remove(c); var o = oeil.transform; float d = .45f; if (Physics.SphereCast(o.position, .1f, o.forward, out var h, .7f, ~(1 << Joueur.Couche), QueryTriggerInteraction.Ignore)) d = Mathf.Clamp(h.distance - .06f, .25f, .45f);
        Vector3 main = o.position + o.forward * d - Vector3.up * .04f, dr = Vector3.ProjectOnPlane(o.right, Vector3.up).normalized, av = Vector3.Cross(dr, Vector3.up); const float R = .07f; int N = 96; var axe = new Vector3[N + 1]; float tours = c.longueur / (2 * Mathf.PI * R);
        for (int i = 0; i <= N; i++) { float a = 2 * Mathf.PI * tours * i / N; axe[i] = main + dr * (R * (Mathf.Cos(a) - 1)) - av * (R * Mathf.Sin(a)) - Vector3.up * (.012f * a / (2 * Mathf.PI)); }
        c.Poser(axe, Vector3.up, Vector3.up); Prendre(b, 0); recul = d;
    }

    float loinDepuis;
    /// Les mains vides, sans rien poser : la scène se remet en place.
    public void Oublier() { tenu = null; cableSecteur = null; cible = null; sort = false; }
    public void Saisir(Branchement b, int e) { if (!Occupee) Prendre(b, e); }
    void Prendre(Branchement b, int e) { tenu = b; bout = e; loinDepuis = 0; sort = b.Port(e); var t = Bout; posSortie = t.position; rotSortie = t.rotation; avance = 0; recul = Mathf.Clamp(Vector3.Distance(t.position, oeil.transform.position), .3f, .6f); }
    Transform Bout { get { var c = tenu.GetComponent<CableSouple>(); return bout == 0 ? c.boutA : c.boutB; } }

    void Tenir(Ray r)
    {
        recul = Mathf.Clamp(recul + cmd.molette * .03f, .25f, .9f);
        var ca = tenu.GetComponent<CableSouple>(); ca.Promener(bout, false); if (sort) { avance += Time.deltaTime * .08f; tenu.Tenir(bout, posSortie - rotSortie * Vector3.forward * avance, rotSortie, true); Vise = "Cordon"; Geste = "Débrancher"; if (!tenu.Port(bout) && avance > .03f) { sort = false; recul = Mathf.Clamp(Vector3.Distance(Bout.position, r.origin), .3f, .6f); } return; }
        // au bras, même quand un port est sous le regard
        if (cmd.lot && EnLot(tenu) && Porte < BrasMax && !tenu.Port(0) && !tenu.Port(1)) { var g = tenu; ca.Promener(bout, false); tenu = null; cible = null; bool autres = Porte > 0; AuBrasMettre(g); if (autres) Sortir(); return; }
        // port libre visé : la main présente la fiche en face puis pousse tant que le bouton est tenu
        PortRJ45 p = null; float mieux = .03f * Large, voisin = 9; bool prise = tenu.Port(bout); if (prise) p = tenu.Port(bout); else foreach (var x in PortRJ45.Actifs) { if (x.Cordon || Vector3.Dot(x.transform.forward, r.direction) < .25f) continue; float d = Ecart(r, x.transform.position - x.transform.forward * .007f, 1.1f, out _); voisin = Mathf.Min(voisin, d); if (x == cible && (cmd.garde || cmd.tourne) && d < .06f) d = 0; /* on pousse, ou on regarde de près : la main garde ce port */ if (d < mieux) { mieux = d; p = x; } }
        // l'autre fiche du même cordon, encore branchée : on lâche celle-ci et on tire l'autre
        bool demi = !prise && tenu.Port(1 - bout); if (demi) { var oc = tenu.GetComponent<CableSouple>(); var ot = bout == 0 ? oc.boutB : oc.boutA; float eo = Ecart(r, ot.TransformPoint(0, .003f, -.02f), 1.1f, out _); if (eo < .012f && eo < mieux /* un port libre mieux visé l'emporte sur la fiche voisine */ && !(cible && cmd.garde)) { Vise = "L'autre bout, branché"; Geste = "Presser l'ergot et tirer"; cible = null; if (cmd.clic) { var b = tenu; int autre = 1 - bout; ca.Promener(bout, false); b.Lacher(bout); Prendre(b, autre); return; } Porter(r, ca); return; } }
        if (cmd.tab && !prise) { ca.Promener(bout, false); tenu.Lacher(bout); cible = null; avance = 0; if (demi) tenu = null; else Prendre(tenu, 1 - bout); return; }
        if (p != cible) { cible = p; avance = 0; }
        if (p)
        {
            Vise = p.name.Replace('_', ' '); Geste = "Maintenir pour brancher"; if (cmd.garde) avance += Time.deltaTime * .06f; else if (!tenu.Enclenche(bout)) avance = Mathf.Max(0, avance - Time.deltaTime * .1f);
            var t = p.transform; var face = t.position - t.forward * .035f; bool loin = !prise && Vector3.Distance(Bout.position, face) > .03f && Vector3.Distance(Bout.position, t.position) > .04f; if (loin) avance = 0; ca.Promener(bout, loin); tenu.Tenir(bout, loin ? ca.Passage(bout, face, r.origin) : t.position - t.forward * (.035f - avance), t.rotation, false); if (tenu.Enclenche(bout)) { tenu.Lacher(bout); int autre = 1 - bout; var b = tenu; tenu = null; cible = null; if (!b.Port(autre) && (autre == 0 ? b.rj45A : b.rj45B)) Prendre(b, autre); else if (Porte > 0 && !AuTesteur(b)) Sortir(); }
            return;
        }
        Vise = Longueur(tenu); if (Porte > 0) Vise += $"   ·   {Reste}"; bool pres = voisin < .1f; Geste = demi ? $"Vise un port, clic droit : de près   ·   {Touches.Nom(global::Geste.Changer)} : lâcher" : pres ? $"Vise un port   ·   {Touches.Nom(global::Geste.Changer)} : changer de bout" : $"Clic : poser   ·   Molette : distance   ·   {Touches.Nom(global::Geste.Changer)} : changer de bout"; if (EnLot(tenu) && (Porte > 0 || cmd.lot)) { Geste += $"   ·   {Touches.Nom(global::Geste.Lot)} : au bras"; } Porter(r, ca);
        // le cordon retient la main, mais elle ne lâche que si l'on s'en va pour de bon
        loinDepuis = demi && Vector3.Distance(tenu.Port(1 - bout).transform.position, r.origin) > ca.longueur + 1.2f ? loinDepuis + Time.deltaTime : 0; if (loinDepuis > .8f) { loinDepuis = 0; ca.Promener(bout, false); tenu.Lacher(bout); tenu = null; return; }
        if (cmd.tab && demi) { ca.Promener(bout, false); tenu.Lacher(bout); tenu = null; return; } if (cmd.tab) { ca.Promener(bout, false); tenu.Lacher(bout); Prendre(tenu, 1 - bout); return; } if (cmd.clic && !demi && !pres) { ca.Promener(bout, false); tenu.Lacher(bout); tenu = null; }
    }
    /// La fiche suit la main. Quand on regarde de près, elle s'écarte pour ne pas cacher les ports.
    void Porter(Ray r, CableSouple ca) { var o = oeil.transform; float z = Mathf.InverseLerp(champ, champ * .36f, oeil.fieldOfView); ca.Promener(bout, true); tenu.Tenir(bout, r.origin + r.direction * recul - o.up * (.04f + .03f * z) + o.right * (.05f * z), Quaternion.LookRotation(o.forward, o.up), false); }

    void TenirFiche(Ray r)
    {
        var c = cableSecteur; var o = oeil.transform; Quaternion Env(Quaternion fiche) => fiche * Quaternion.Inverse(secteur.localRotation); PriseSecteur p = null; float mieux = .045f * Large; foreach (var x in FindObjectsByType<PriseSecteur>(FindObjectsSortMode.None)) { if (x.Fiche || Vector3.Dot(x.transform.forward, r.direction) < .25f) continue; float d = Ecart(r, x.transform.position, 1.1f, out _); if (d < mieux) { mieux = d; p = x; } }
        c.Ceder(0, true); c.Promener(0, !p); if (p) { Vise = "Prise 2P+T"; Geste = "Maintenir pour brancher"; avance = cmd.garde ? avance + Time.deltaTime * .09f : 0; float reste = Mathf.Max(0, .045f - avance); c.Tenir(0, p.transform.position - p.transform.forward * reste, Env(p.transform.rotation)); if (reste <= 0) { c.Ceder(0, false); p.Brancher(secteur); secteur.localPosition = Vector3.zero; cableSecteur = null; avance = 0; } return; }
        Vise = "Fiche secteur"; Geste = $"Vise une prise libre   ·   {Touches.Nom(global::Geste.Changer)} : lâcher"; avance = 0; c.Tenir(0, r.origin + r.direction * .5f - o.up * .05f, Env(Quaternion.LookRotation(o.forward, o.up))); if (cmd.tab) { c.Lacher(0); cableSecteur = null; }
    }
}
