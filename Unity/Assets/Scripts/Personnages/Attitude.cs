using System;
using System.Collections.Generic;
using UnityEngine;

public enum Posture { Debout, Assis, Clavier, Telephone, Porter }
public enum Humeur { Neutre, Content, Soucieux, Etonne, Serieux }
public enum Signe { Aucun, Oui, Non, Montrer }

/// Ce que la personne fait par-dessus les mouvements captés : s'asseoir, taper, téléphoner, porter, montrer ; et son visage : humeur et lèvres, calées sur le texte dit.
public partial class Personnage
{
    public Transform[] bras; public Transform[] doigtLong, doigtIndex, doigtPetit; // bras, avant-bras, main, gauche puis droite ; premières phalanges
    public SkinnedMeshRenderer[] masques = Array.Empty<SkinnedMeshRenderer>(); public GameObject telephone; public float hauteurAssise = .55f; // bassin au-dessus du sol, assis sur une chaise de 0,46 m
    [NonSerialized] public Humeur humeur; public Posture Tenue { get; private set; } [NonSerialized] public Transform clavier, objet; [NonSerialized] public Vector3 designe;
    int montreK; float prise, montre, tSigne, dSigne; Signe signe; static readonly string[] formes = { "Sourire", "Etire", "Rond", "Ferme", "Levres", "Haut", "Fronce", "Souci", "Clin", "Ouvre" }; readonly float[] fo = new float[10]; int[,] ix; struct Son { public float t, ouvre; public int forme; public float force; } readonly List<Son> sons = new(); float tDit;

    public void Tenir(Posture p) { if (Tenue == p) return; bool assis = EstAssis; Tenue = p; if (assis != EstAssis && Application.isPlaying && Time.timeSinceLevelLoad > 2) Sons.Jouer("chaise", .5f, transform.position + Vector3.up * .2f); if (p == Posture.Debout && objet) objet = null; if (telephone) telephone.SetActive(p == Posture.Telephone); }
    public void Faire(Signe s, float duree = 1.6f, Vector3 ou = default) { signe = s; tSigne = 0; dSigne = duree; designe = ou; }
    public bool EstAssis => Tenue is Posture.Assis or Posture.Clavier;

    /// Parole avec son texte : chaque voyelle ouvre la bouche à sa façon, m, b et p ferment les lèvres.
    public void Dire(float duree, string texte)
    {
        Dire(duree); sons.Clear(); tDit = 0; if (string.IsNullOrEmpty(texte)) return; var l = texte.ToLowerInvariant(); float n = 0; var br = new List<(float p, Son s)>();
        for (int i = 0; i < l.Length; i++)
        {
            char c = l[i]; char d = i + 1 < l.Length ? l[i + 1] : ' '; float poids = 1; var s = new Son { forme = -1 };
            if (c is 'o' or 'ô' or 'u' or 'ù' or 'û' || c == 'a' && d == 'u') { s.forme = 2; s.force = .75f; s.ouvre = c == 'o' ? .6f : .35f; poids = 1.5f; if (c == 'o' && d is ('u' or 'n' or 'i') || c == 'a') i++; }
            else if (c is 'a' or 'â' or 'à') { s.forme = 4; s.force = .5f; s.ouvre = 1; poids = 1.5f; } else if (c is 'é' or 'è' or 'ê' or 'i' or 'y' or 'î') { s.forme = 1; s.force = .55f; s.ouvre = c is 'i' or 'y' or 'î' ? .25f : .5f; poids = 1.4f; } else if (c == 'e') { s.forme = 4; s.force = .4f; s.ouvre = char.IsLetter(d) ? .45f : .1f; }
            else if (c is 'm' or 'b' or 'p') { s.forme = 3; s.force = .7f; poids = .9f; } else if (c is 'f' or 'v') { s.forme = 3; s.force = .4f; s.ouvre = .1f; poids = .8f; } else if (c is '.' or '?' or '!' or ':') poids = 5; else if (c == ',') poids = 3; else if (!char.IsLetterOrDigit(c)) poids = .5f; else { s.forme = 4; s.force = .3f; s.ouvre = .22f; poids = .7f; }
            if (char.IsDigit(c)) { s.ouvre = .6f; poids = 4; } br.Add((n, s)); n += poids;
        }
        float dure = Mathf.Min(duree, n * .062f); /* un signe toutes les 62 ms : débit parlé courant */ foreach (var (p, s) in br) { var q = s; q.t = p / n * dure; sons.Add(q); } finParole = dure;
    }

    void Levres(float dt, out float ouverture)
    {
        ouverture = 0; var v = new float[8]; if (Parle && sons.Count > 0) { tDit += dt; int i = sons.Count - 1; while (i > 0 && sons[i].t > tDit) i--; var s = sons[i]; ouverture = s.ouvre; if (s.forme >= 0) v[s.forme] = s.force; }
        else if (Parle) ouverture = Mathf.Abs(Mathf.Sin(phase * 14)) * Mathf.Lerp(.25f, 1, Mathf.PerlinNoise(phase * 2.3f, 7)) * (Mathf.PerlinNoise(phase * .9f, 3) > .28f ? 1 : 0);
        float vie = Mathf.PerlinNoise(phase * .35f, nom.Length) - .5f; switch (humeur) { case Humeur.Content: v[0] += .55f + .25f * vie; v[5] += .25f; break; case Humeur.Soucieux: v[7] += .75f; v[0] = Mathf.Max(0, v[0] - .2f); v[3] += Parle ? 0 : .2f; break; case Humeur.Etonne: v[5] += .8f; v[4] += .25f; break; case Humeur.Serieux: v[6] += .45f + .2f * vie; break; default: v[0] += .08f + .1f * vie; break; }
        if (Parle && Mathf.PerlinNoise(phase * 1.1f, 21) > .62f) v[5] += .45f; // les sourcils ponctuent la parole
        if (ix == null) { ix = new int[masques.Length, 10]; for (int m = 0; m < masques.Length; m++) for (int k = 0; k < 10; k++) { ix[m, k] = -1; var me = masques[m].sharedMesh; for (int j = 0; j < me.blendShapeCount; j++) if (me.GetBlendShapeName(j).EndsWith(formes[k])) ix[m, k] = j; } }
        for (int k = 0; k < 8; k++) { float a = Mathf.Lerp(fo[k], Mathf.Clamp01(v[k]), 1 - Mathf.Exp(-(k is >= 1 and <= 4 ? 20 : 5) * dt)); if (Mathf.Abs(a - fo[k]) < 1e-4f && a < 1e-3f) continue; fo[k] = a; for (int m = 0; m < masques.Length; m++) if (ix[m, k] >= 0) masques[m].SetBlendShapeWeight(ix[m, k], a * 100); }
    }

    /// Paupières et mâchoire des visages à formes : posées sans lissage, le mouvement l'a déjà.
    void Forme(int k, float a) { if (ix == null || Mathf.Abs(a - fo[k]) < 1e-3f) return; fo[k] = a; for (int m = 0; m < masques.Length; m++) if (ix[m, k] >= 0) masques[m].SetBlendShapeWeight(ix[m, k], a * 100); }

    // ------------------------------------------------------------------ corps
    /// Assis : le bassin descend sur la chaise, les pieds restent à plat devant.
    Rigidbody siege; bool siegeLibre;
    /// La chaise ne glisse pas sous quelqu'un : tenue par son poids tant qu'il y est assis, rendue libre une fois qu'il s'en est écarté.
    void Siege()
    {
        if (!Application.isPlaying) return;
        if (EstAssis && !siege) { foreach (var c in Physics.OverlapSphere(transform.position + Vector3.up * .4f, .3f, ~0, QueryTriggerInteraction.Ignore)) if (c.attachedRigidbody is { } r && r.name.StartsWith("Chaise")) { siege = r; siegeLibre = !r.isKinematic; r.isKinematic = true; break; } }
        else if (!EstAssis && siege) { var d = siege.worldCenterOfMass - transform.position; d.y = 0; if (d.magnitude > .62f) { if (siegeLibre) siege.isKinematic = false; siege = null; } }
    }
    void Asseoir()
    {
        float sol = transform.position.y; bassin.position = new Vector3(transform.position.x, sol + hauteurAssise, transform.position.z); Lacher();
        for (int k = 0; k < 2; k++) { float s = k == 0 ? -1 : 1; var ch = jambes[k * 4 + 2]; var q = transform.rotation * Quaternion.Euler(0, s * 7, 0); ch.rotation = q * pied0[k]; float h = ch.position.y - ch.TransformPoint(semelle[k * 3]).y; var but = transform.position + transform.right * (.13f * s) + transform.forward * (.40f + .05f * s) + Vector3.up * h; Plier(k * 4, but, ch.rotation); jambes[k * 4 + 3].localRotation = orteil0[k]; }
    }
    Vector3 Axe(Vector3 v) => transform.rotation * v;
    /// Amène une main à un point ; doigts vers « avant », dos de la main vers « dos ».
    void Main(int k, Vector3 but, Vector3 avant, Vector3 dos, float w, Vector3 cou = default)
    {
        if (w <= 0) return; Transform a = bras[k * 3], b = bras[k * 3 + 1], m = bras[k * 3 + 2]; Quaternion a0 = a.localRotation, b0 = b.localRotation, m0 = m.localRotation; float l1 = (b.position - a.position).magnitude, l2 = (m.position - b.position).magnitude; var v = but - a.position; float d = Mathf.Clamp(v.magnitude, .12f, (l1 + l2) * .985f); var u = v.normalized; float ca = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1); var coude = Vector3.ProjectOnPlane(cou != default ? cou : Axe(new Vector3(k == 0 ? -.45f : .45f, -1, -.35f)), u).normalized; // le coude pend, un peu écarté
        var pb = a.position + u * (l1 * ca) + coude * (l1 * Mathf.Sqrt(1 - ca * ca)); var pm = a.position + u * d; var pli = Vector3.Cross(pb - a.position, pm - pb).normalized; // le coude est une charnière : bras et avant-bras tournent autour du même axe
        a.rotation = Quaternion.LookRotation(pb - a.position, pli) * Quaternion.Inverse(Quaternion.LookRotation(axeBras[k * 2], pliBras[k * 2])); b.rotation = Quaternion.LookRotation(pm - b.position, pli) * Quaternion.Inverse(Quaternion.LookRotation(axeBras[k * 2 + 1], pliBras[k * 2 + 1]));
        var lon = (doigtLong[k].position - m.position).normalized; var large = (doigtIndex[k].position - doigtPetit[k].position).normalized; var dm = Vector3.Cross(lon, large) * (k == 0 ? 1 : -1); if (avant == default) avant = (pm - pb).normalized; m.rotation = Quaternion.LookRotation(avant, dos) * Quaternion.Inverse(Quaternion.LookRotation(lon, dm)) * m.rotation;
        a.localRotation = Quaternion.Slerp(a0, a.localRotation, w); b.localRotation = Quaternion.Slerp(b0, b.localRotation, w); m.localRotation = Quaternion.Slerp(m0, m.localRotation, w);
    }
    public Vector3[] axeBras, pliBras; public Quaternion[] mainRepos; public Vector3[] largeMain; // pose d'import : direction et axe de pli du bras et de l'avant-bras, main dans l'avant-bras, largeur de la paume
    [NonSerialized] public Vector3[] angles = new Vector3[2]; // flexion, inclinaison, torsion restantes du poignet, en degrés : pour les contrôles
    static float Borne(float x, float m) => m * (float)Math.Tanh(x / m);
    /// Le poignet ne tourne pas sur lui-même : c'est l'avant-bras qui tourne. Il plie de 50° au plus et s'incline de 20°, comme chacun dans un geste courant.
    void Poignet(int k)
    {
        Transform b = bras[k * 3 + 1], m = bras[k * 3 + 2]; Vector3 ax = axeBras[k * 2 + 1].normalized, la = Vector3.ProjectOnPlane(largeMain[k], ax).normalized, no = Vector3.Cross(ax, la); var q = Quaternion.Inverse(b.rotation) * m.rotation * Quaternion.Inverse(mainRepos[k]); if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
        float p = Vector3.Dot(new Vector3(q.x, q.y, q.z), ax); float tor = 2 * Mathf.Atan2(p, q.w) * Mathf.Rad2Deg; if (tor > 180) tor -= 360; if (tor < -180) tor += 360; var tw = Quaternion.AngleAxis(tor, ax); var sw = q * Quaternion.Inverse(tw); sw.ToAngleAxis(out float an, out var v); if (an > 180) an -= 360; v *= an; float fl = Borne(Vector3.Dot(v, la), 50), inc = Borne(Vector3.Dot(v, no), 20); float t = Borne(tor, 110), av = t * .8f; var s = la * fl + no * inc; float g = s.magnitude; angles[k] = new Vector3(fl, inc, t - av);
        b.rotation *= Quaternion.AngleAxis(av, ax); m.rotation = b.rotation * Quaternion.Inverse(Quaternion.AngleAxis(av, ax)) * (g > 1e-3f ? Quaternion.AngleAxis(g, s / g) : Quaternion.identity) * Quaternion.AngleAxis(t, ax) * mainRepos[k];
    }
    /// Enveloppe du corps habillé, os par os : à chaque hauteur et dans chaque direction, distance de l'axe au tissu. Relevée sur le maillage à l'import.
    [Serializable] public class Enveloppe
    {
        public const int H = 10, A = 24; public Transform os; public Vector3 c; public Quaternion q; public float bas, haut; public float[] r = new float[H * A];
        /// Enfoncement d'un point (positif dedans, marge comprise) et sortie la plus courte, à l'horizontale de l'os ; continu partout, donc sans à-coup.
        public float Dedans(Vector3 p, float marge, out Vector3 sortie) { Caler(); return Profondeur(p, marge, out sortie); }
        Quaternion rot, inv; Vector3 o; /// À faire une fois par image, avant une série de points.
        public void Caler() { rot = os.rotation * q; inv = Quaternion.Inverse(rot); o = os.TransformPoint(c); }
        public float Profondeur(Vector3 p, float marge, out Vector3 sortie)
        {
            sortie = default; p -= o; if (p.sqrMagnitude > (haut + .45f) * (haut + .45f)) return 0; var d = inv * p; float y = (d.y - bas) / (haut - bas); float f = .035f / (haut - bas); if (y <= -f || y >= 1 + f) return 0; float l = Mathf.Sqrt(d.x * d.x + d.z * d.z); if (l > .4f) return 0;
            float h = Mathf.Clamp01(y) * (H - 1), a = Mathf.Repeat(Mathf.Atan2(d.x, d.z) / (2 * Mathf.PI), 1) * A; int h0 = Mathf.Min((int)h, H - 2), a0 = (int)a % A, a1 = (a0 + 1) % A; h -= h0; a -= (int)a; float R = Mathf.Lerp(Mathf.Lerp(r[h0 * A + a0], r[h0 * A + a1], a), Mathf.Lerp(r[(h0 + 1) * A + a0], r[(h0 + 1) * A + a1], a), h);
            float bord = Mathf.Clamp01(Mathf.Min(y + f, 1 + f - y) / f), e = (R + marge) * bord - l; if (e <= 0) return 0; sortie = rot * new Vector3(d.x / Mathf.Max(l, 1e-4f), 0, d.z / Mathf.Max(l, 1e-4f)); return e;
        }
    }
    readonly Quaternion[] ecart1 = { Quaternion.identity, Quaternion.identity }, ecart2 = { Quaternion.identity, Quaternion.identity };
    [Serializable] public struct Point { public Transform os; public Vector3 p; } public Enveloppe[] corps = Array.Empty<Enveloppe>(); public Point[] peauG = Array.Empty<Point>(), peauD = Array.Empty<Point>(); // points de la peau des mains et des avant-bras
    /// Ni main ni avant-bras dans le corps : l'épaule écarte le bras juste assez pour que la peau effleure le tissu.
    void Ecarter(float dt)
    {
        if (!Vu()) { horsVue = true; return; } var T = transform.rotation; var Ti = Quaternion.Inverse(T); float suit = dt <= 0 || horsVue ? 1 : 1 - Mathf.Exp(-dt / .035f); horsVue = false; foreach (var v in corps) v.Caler();
        for (int k = 0; k < 2; k++)
        {
            var pts = k == 0 ? peauG : peauD; if (pts.Length == 0) continue; var ep = bras[k * 3]; var avant = ep.rotation; var o = ep.position; if (peau.Length < pts.Length) peau = new Vector3[pts.Length]; for (int i = 0; i < pts.Length; i++) peau[i] = pts[i].os.TransformPoint(pts[i].p) - o; // le bras tourne d'un bloc autour de l'épaule : on ne relit pas les os à chaque tour
            var tour = Sortir(pts.Length, o, Quaternion.identity, Mathf.Lerp(.014f, .030f, avance / .6f), 9); var veut = Ti * tour * T; ecart1[k] = Quaternion.Slerp(ecart1[k], veut, suit); ecart2[k] = Quaternion.Slerp(ecart2[k], ecart1[k], suit); // l'écart s'installe et se retire en douceur
            ep.rotation = Sortir(pts.Length, o, T * ecart2[k] * Ti, -.001f, 5) * avant; // geste trop vif pour la douceur : jamais dedans pour autant
        }
    }
    Vector3[] peau = Array.Empty<Vector3>(); bool horsVue; Renderer[] rendus;
    /// Hors de vue, personne ne verra la main : on économise le calcul.
    bool Vu() { if (!Application.isPlaying || Application.isBatchMode) return true; rendus ??= GetComponentsInChildren<SkinnedMeshRenderer>(); foreach (var x in rendus) if (x && x.isVisible) return true; return false; }
    Quaternion Sortir(int nb, Vector3 o, Quaternion tour, float marge, int tours)
    {
        for (int n = 0; n < tours; n++)
        {
            Vector3 pousse = Vector3.zero, ou = Vector3.zero; float s = 0, pire = 0; for (int i = 0; i < nb; i++) { var w = o + tour * peau[i]; for (int c = 0; c < corps.Length; c++) { float e = corps[c].Profondeur(w, marge, out var u); if (e <= 0) continue; float g = e * e; s += g; pousse += u * (g * e); ou += w * g; if (e > pire) pire = e; } }
            if (pire < .0004f) break; ou /= s; pousse /= s; if (pousse.magnitude > 1e-5f) pousse *= Mathf.Lerp(1, Mathf.Min(pire / pousse.magnitude, 2), .6f); tour = Quaternion.FromToRotation(ou - o, ou + pousse - o) * tour;
        }
        return tour;
    }
    readonly float[] angM = new float[2], vAngM = new float[2], rayM = new float[2], vRayM = new float[2], hautM = new float[2], vHautM = new float[2], suitM = new float[2]; readonly Vector3[] mainVue = new Vector3[2], mainPrec = new Vector3[2], coudeVue = new Vector3[2], coudeM = new Vector3[2]; bool mainsConnues;
    readonly float[] viseM = { -999, -999 }; static float Tronc(float a, float cote, float face) { a *= Mathf.Deg2Rad; return 1 / Mathf.Sqrt(Mathf.Pow(Mathf.Sin(a) / cote, 2) + Mathf.Pow(Mathf.Cos(a) / face, 2)); }
    static float Tour(Vector3 v, float s) { float a = Mathf.Atan2(v.x * s, v.z) * Mathf.Rad2Deg; return a < -110 ? a + 360 : a; } // 0 devant, 90 de son côté, 180 dans le dos
    /// Une main ne passe jamais du dos au ventre à travers le corps : elle en fait le tour, par son côté, en partant de là où on la voit.
    void Contourner(float dt, bool occupe)
    {
        if (dt <= 0) return; if (occupe) { mainsConnues = finSu = false; return; } if (!mainsConnues) { suitM[0] = suitM[1] = 0; return; } var T = transform.rotation; var Ti = Quaternion.Inverse(T); var o = bassin.position;
        for (int k = 0; k < 2; k++)
        {
            float s = k == 0 ? -1 : 1; var m = bras[k * 3 + 2]; var v = Ti * (m.position - o); float a = Tour(v, s), rb = new Vector2(v.x, v.z).magnitude; if (rb < .07f && viseM[k] > -900) a = viseM[k]; else viseM[k] = a; bool dedans = v.y > -.20f && v.y < .42f && rb < (suitM[k] > 0 ? 1.02f : .85f) * Tronc(a, .235f, .165f); /* la pose brute met la main dans le corps */ if (suitM[k] <= 0) { angM[k] = Tour(mainVue[k], s); rayM[k] = new Vector2(mainVue[k].x, mainVue[k].z).magnitude; hautM[k] = mainVue[k].y; coudeM[k] = coudeVue[k]; var pr = mainPrec[k]; float da = Mathf.DeltaAngle(Tour(pr, s), angM[k]), inv = 1 / Mathf.Max(dt, .004f); vAngM[k] = Mathf.Clamp(da * inv, -330, 330); vRayM[k] = Mathf.Clamp((rayM[k] - new Vector2(pr.x, pr.z).magnitude) * inv, -2, 2); vHautM[k] = Mathf.Clamp((hautM[k] - pr.y) * inv, -2, 2); } // elle garde son élan
            if (dedans || Mathf.Abs(a - angM[k]) > 45) { if (suitM[k] <= 0) ecart1[k] = ecart2[k] = Quaternion.identity; for (int i = k * 3; i < k * 3 + 3; i++) brasEc[i] = brasV[i] = 0; suitM[k] = suitM[k] <= 0 ? 1 : Mathf.MoveTowards(suitM[k], 1, dt / .30f); /* réarmé en cours de route : il revient, sans sursaut */ } else suitM[k] = Mathf.MoveTowards(suitM[k], 0, dt / .45f); if (suitM[k] <= 0) continue;
            angM[k] = Mathf.SmoothDamp(angM[k], a, ref vAngM[k], .26f, 300, dt); float af = angM[k] * Mathf.Deg2Rad, vif = Mathf.Clamp01(Mathf.Abs(Mathf.DeltaAngle(a, angM[k])) / 40), large = Tronc(angM[k], Mathf.Lerp(.235f, .29f, vif), Mathf.Lerp(.165f, .21f, vif)); /* au large en chemin, au plus près une fois posée */ rayM[k] = Mathf.SmoothDamp(rayM[k], Mathf.Max(new Vector2(v.x, v.z).magnitude, large), ref vRayM[k], .12f, 3, dt); hautM[k] = Mathf.SmoothDamp(hautM[k], v.y, ref vHautM[k], .20f, 3, dt); coudeM[k] = Vector3.Slerp(coudeM[k], new Vector3(s, -.35f, -.55f), 1 - Mathf.Exp(-dt / .18f));
            var lon = (doigtLong[k].position - m.position).normalized; var dm = Vector3.Cross(lon, (doigtIndex[k].position - doigtPetit[k].position).normalized) * (k == 0 ? 1 : -1); Main(k, o + T * new Vector3(Mathf.Sin(af) * rayM[k] * s, hautM[k], Mathf.Cos(af) * rayM[k]), lon, dm, Doux(suitM[k]), T * coudeM[k]);
        }
    }
    void Noter(string n) { var Ti = Quaternion.Inverse(transform.rotation); Vector3 a = Ti * (bras[2].position - bassin.position) * 100, b = Ti * (bras[5].position - bassin.position) * 100; Vector3 c = Ti * (bras[1].position - bassin.position) * 100, d = Ti * (bras[4].position - bassin.position) * 100; Suivi.Add($"{n} G {a.x:F0} {a.y:F0} {a.z:F0} cG {c.x:F1} {c.y:F1} {c.z:F1} D {b.x:F0} {b.y:F0} {b.z:F0} cD {d.x:F1} {d.y:F1} {d.z:F1}"); }
    void Voir() { for (int i = 0; i < 6; i++) { var q = bras[i].localRotation; finPrec[i] = finSu ? finVu[i] : q; finVu[i] = q; } finSu = true; var Ti = Quaternion.Inverse(transform.rotation); for (int k = 0; k < 2; k++) { mainPrec[k] = mainsConnues ? mainVue[k] : Ti * (bras[k * 3 + 2].position - bassin.position); mainVue[k] = Ti * (bras[k * 3 + 2].position - bassin.position); var l = Ti * (bras[k * 3 + 2].position - bras[k * 3].position); coudeVue[k] = Vector3.ProjectOnPlane(Ti * (bras[k * 3 + 1].position - bras[k * 3].position), l).normalized; } mainsConnues = true; }
    readonly float[] touche = new float[10];
    void Mains(float dt)
    {
        if (bras == null || bras.Length < 6) return; bool occupe = Tenue is Posture.Clavier or Posture.Telephone or Posture.Porter or Posture.Assis; if (Suivi != null) Noter("brut"); Contourner(dt, occupe); if (Suivi != null) Noter($"tour {suitM[0]:F2}/{suitM[1]:F2} {angM[0]:F0}/{angM[1]:F0}"); prise = Mathf.MoveTowards(prise, occupe ? 1 : 0, dt / .55f); float w = Doux(prise); Vector3 f = transform.forward, r = transform.right, h = Vector3.up;
        for (int i = 0; i < 10; i++) touche[i] = Mathf.MoveTowards(touche[i], 0, dt * 7);
        if (Tenue == Posture.Clavier && clavier)
        {
            bool frappe = !Parle && alerte < .5f && Mathf.PerlinNoise(phase * .22f, 4) > .3f; if (frappe && Mathf.PerlinNoise(phase * 5.3f, 8) > .42f && UnityEngine.Random.value < dt * 6) touche[UnityEngine.Random.Range(0, 10)] = 1; // des rafales, puis des pauses pour lire
            for (int k = 0; k < 2; k++) { float s = k == 0 ? -1 : 1; float g = Mathf.PerlinNoise(phase * .8f, k * 9 + 2) - .5f; Main(k, clavier.position + r * (s * .085f + (frappe ? g * .05f : 0)) - f * .115f + h * .062f, (f * 1f - h * .22f - r * (s * .12f)).normalized, (h + f * .22f).normalized, w); }
        }
        else if (Tenue == Posture.Assis) for (int k = 0; k < 2; k++) { float s = k == 0 ? -1 : 1; Main(k, transform.position + h * (hauteurAssise + .13f) + f * .30f + r * (s * .15f), (f + h * .05f).normalized, (h + r * (s * .3f)).normalized, w); }
        else if (Tenue == Posture.Telephone) { var fh = tete.rotation * avantTete; var rh = Vector3.Cross(Vector3.up, fh).normalized; var oreille = (oeilG.position + oeilD.position) * .5f - fh * .085f + rh * .078f; Main(1, oreille + rh * .064f - h * .105f + fh * .085f, (h * .85f - fh * .5f - rh * .10f).normalized, (rh + fh * .25f).normalized, w, (r * .75f - h + f * .6f).normalized); }
        else if (Tenue == Posture.Porter && objet) for (int k = 0; k < 2; k++) { float s = k == 0 ? -1 : 1; Main(k, objet.position + r * (s * .245f) + h * .47f, (f + h * .1f).normalized, r * s, w); }
        montre = Mathf.MoveTowards(montre, signe == Signe.Montrer && tSigne < dSigne - .4f ? 1 : 0, dt / .4f); if (montre > 0 && Tenue is (Posture.Debout or Posture.Telephone)) { int k = Tenue == Posture.Telephone || Vector3.Dot(designe - transform.position, r) < 0 ? 0 : 1; var a = bras[k * 3].position; var u = (designe - a).normalized; if (Vector3.Dot(u, f) > .1f) { montreK = k; Main(k, a + u * 2, u, (h * .8f + r * (k == 0 ? -.5f : .5f)).normalized, Doux(montre)); } }
        Poignet(0); Poignet(1); if (Suivi != null) Noter("poignet"); Elan(dt); if (Suivi != null) Noter($"elan {elanDe[0]}/{elanDe[1]} {resteB[0].magnitude:F0} {resteB[1].magnitude:F0} {resteB[2].magnitude:F0} / {resteB[3].magnitude:F0} {resteB[4].magnitude:F0} {resteB[5].magnitude:F0} ec {Quaternion.Angle(Quaternion.identity, ecart2[0]):F0}/{Quaternion.Angle(Quaternion.identity, ecart2[1]):F0}"); Ecarter(dt); if (Suivi != null) Noter("ecarte"); if (!occupe) Voir();
    }
    /// Un bras pèse : si la pose voulue change d'un coup, il poursuit son mouvement et rejoint la nouvelle en un quart de seconde.
    readonly Quaternion[] brasVu = new Quaternion[6], brasPrec = new Quaternion[6]; readonly Vector3[] brasAxe = new Vector3[6]; readonly float[] brasEc = new float[6], brasV = new float[6]; int brasSu; readonly Quaternion[] finVu = new Quaternion[6], finPrec = new Quaternion[6]; readonly Vector3[] resteB = new Vector3[6], vResteB = new Vector3[6]; readonly int[] elanDe = new int[2]; bool finSu;
    static Vector3 Vecteur(Quaternion e) { if (e.w < 0) e = new(-e.x, -e.y, -e.z, -e.w); e.ToAngleAxis(out float an, out var ax); return an < .001f ? Vector3.zero : ax * an; }
    void Elan(float dt)
    {
        if (dt <= 0) return; if (EstAssis && prise >= 1) { brasSu = 0; return; } float seuil = 1.2f + 5000 * dt * dt; // au-delà de 5 000 °/s², ce n'est plus un geste
        for (int i = 0; i < 6; i++)
        {
            var q = bras[i].localRotation; if (brasSu < 2 || suitM[i / 3] > 0) { /* le tour du corps est déjà réglé en douceur */ brasEc[i] = brasV[i] = 0; brasPrec[i] = brasVu[i]; brasVu[i] = q; continue; }
            brasEc[i] = Mathf.SmoothDamp(brasEc[i], 0, ref brasV[i], .11f, 2000, dt); var r = Quaternion.AngleAxis(brasEc[i], brasAxe[i]) * q; var suite = brasVu[i] * Quaternion.Inverse(brasPrec[i]) * brasVu[i];
            if (Quaternion.Angle(suite, r) > seuil && Quaternion.Angle(brasVu[i], brasPrec[i]) < 900 * dt) { var e = suite * Quaternion.Inverse(q); if (e.w < 0) e = new(-e.x, -e.y, -e.z, -e.w); e.ToAngleAxis(out float an, out var ax); if (an > 45) { brasEc[i] = brasV[i] = 0; r = q; } else if (an > .01f) { brasEc[i] = an; brasAxe[i] = ax; brasV[i] = 0; r = suite; } }
            bras[i].localRotation = r; brasPrec[i] = brasVu[i]; brasVu[i] = r;
        }
        if (brasSu < 2) brasSu++;
        for (int k = 0; k < 2; k++) // le tour du corps commence : épaule, coude et poignet gardent leur place et leur vitesse, puis rejoignent le geste
        {
            if (suitM[k] <= 0 || !finSu) { elanDe[k] = 0; for (int i = k * 3; i < k * 3 + 3; i++) resteB[i] = vResteB[i] = Vector3.zero; continue; }
            if (elanDe[k] < 3) elanDe[k]++;
            for (int i = k * 3; i < k * 3 + 3; i++)
            {
                var q = bras[i].localRotation;
                if (elanDe[k] < 3) { var suite = finVu[i] * Quaternion.Inverse(finPrec[i]) * finVu[i]; var n = Vecteur(suite * Quaternion.Inverse(q)); if (elanDe[k] == 2) { if ((n - resteB[i]).magnitude > 180) n -= n.normalized * 360; /* même rotation, dite dans l'autre sens */ vResteB[i] = (n - resteB[i]) / dt; } resteB[i] = n; }
                else resteB[i] = Vector3.SmoothDamp(resteB[i], Vector3.zero, ref vResteB[i], .16f, 3000, dt);
                float an = resteB[i].magnitude; if (an > .01f) bras[i].localRotation = Quaternion.AngleAxis(an, resteB[i] / an) * q;
            }
        }
    }
    /// Oui et non de la tête : deux allers-retours qui s'éteignent.
    Quaternion Hocher(float dt)
    {
        if (signe == Signe.Aucun) return Quaternion.identity; tSigne += dt; if (tSigne >= dSigne) { signe = Signe.Aucun; return Quaternion.identity; } float e = Mathf.Sin(Mathf.PI * Mathf.Clamp01(tSigne / dSigne)), a = Mathf.Sin(tSigne * 2 * Mathf.PI * 1.55f) * e; return signe == Signe.Oui ? Quaternion.Euler(a * 7 + e * 2, 0, 0) : signe == Signe.Non ? Quaternion.Euler(0, a * 11, 0) : Quaternion.identity;
    }
}
