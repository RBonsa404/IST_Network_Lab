using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// Un personnage du prologue : mouvements captés (base CMU) mélangés, puis regard, paupières, mâchoire et doigts réglés par-dessus.
[RequireComponent(typeof(Animator))]
public partial class Personnage : MonoBehaviour
{
    public string nom; public AnimationClip repos, parole, marche, appel; /* appel : au téléphone, capté lui aussi */ public AnimationClip[] reposPlus = Array.Empty<AnimationClip>(), parolePlus = Array.Empty<AnimationClip>(); /* d'autres façons d'attendre et de parler, enchaînées en fondu */ public float vitesseMarche = 1.1f, doigts = 22; // vitesseMarche : mesurée sur le mouvement capté, à la taille du personnage
    public Transform tete, cou, oeilG, oeilD, machoire, paupiereG, paupiereD; public Transform bassin; public Transform[] jambes; public Transform[] phalanges; public Vector3[] plis; // axe de pli de chaque phalange, dans son repère
    [NonSerialized] public Transform regarde; [NonSerialized] public Func<Vector3, bool> gene; // regarde : ce que suivent les yeux ; gene : place occupée devant lui
    public bool EnMarche => chemin.Count > 0; public bool Parle { get; private set; }
    Animator an; PlayableGraph g; AnimationMixerPlayable mel; AnimationClipPlayable[] cl; readonly Queue<Vector3> chemin = new(); Quaternion versFin = Quaternion.identity; bool tourne; float raccroche, finParole, clin = 2, tClin, phase, ouvre, alerte, avance; Quaternion regardTete = Quaternion.identity; readonly float[] poids = { 1, 0, 0 }; Quaternion mach0, pg0, pd0, og0, od0; Quaternion[] doigts0; bool pret;

    public void Preparer()
    {
        if (pret) return; pret = true; an = GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; /* sinon, hors champ, la correction des pieds s'ajouterait à elle-même */ mach0 = machoire.localRotation; pg0 = paupiereG.localRotation; pd0 = paupiereD.localRotation; og0 = oeilG.localRotation; od0 = oeilD.localRotation; doigts0 = Array.ConvertAll(phalanges, p => p.localRotation);
        g = PlayableGraph.Create(nom); g.SetTimeUpdateMode(DirectorUpdateMode.Manual); var so = AnimationPlayableOutput.Create(g, "corps", an); var l = new List<AnimationClip> { repos, parole, marche }; groupe = new List<int> { 0, 1, 2 }; foreach (var x in reposPlus) if (x) { l.Add(x); groupe.Add(0); } foreach (var x in parolePlus) if (x) { l.Add(x); groupe.Add(1); } if (appel) { l.Add(appel); groupe.Add(3); } int nb = l.Count; mel = AnimationMixerPlayable.Create(g, nb); so.SetSourcePlayable(mel); cl = new AnimationClipPlayable[nb]; part = new float[nb]; naturel = new bool[nb]; for (int i = 0; i < nb; i++) naturel[i] = l[i] && (l[i].name.Contains("parle_") || l[i].name.Contains("expose_")); part[0] = part[1] = part[2] = 1; if (appel) part[nb - 1] = 1; hasard = new System.Random(nom.Length * 131 + nom[^1]); change = 6 + 8 * (float)hasard.NextDouble();
        for (int i = 0; i < nb; i++) { cl[i] = AnimationClipPlayable.Create(g, l[i]); cl[i].SetApplyFootIK(true); cl[i].SetTime((nom.Length * 1.7f) % l[i].length); g.Connect(cl[i], 0, mel, i); } g.Play(); phase = nom.Length * 1.3f; clin = 1 + phase % 2;
    }
    void OnDestroy() { if (pret && g.IsValid()) g.Destroy(); }
    void Start() => Preparer();
    readonly float[] voulu = new float[3];
    void LateUpdate() => Pas(Time.deltaTime);

    public void Dire(float duree) { Preparer(); if (!Parle && poids[1] < .05f) Choisir(1, true); if (!Parle) { change = 7; if (groupe != null && poids[1] < .05f) actif[0] = 0; } Parle = true; finParole = duree; }
    public void Taire() => Parle = false;
    /// Marche de point en point, puis se tourne vers « face ».
    public void Aller(IEnumerable<Vector3> points, Vector3 face) { Retient = false; chemin.Clear(); venu = transform.position; foreach (var p in points) chemin.Enqueue(p); face.y = 0; versFin = Quaternion.LookRotation(face); tourne = true; }
    public void Poser(Vector3 p, Vector3 face) { chemin.Clear(); tourne = false; Retient = false; avance = vCap = 0; poids[0] = 1; poids[1] = poids[2] = 0; mainsConnues = false; face.y = 0; Lacher(); transform.SetPositionAndRotation(p, Quaternion.LookRotation(face)); }

    public void Pas(float dt)
    {
        Preparer(); if (EstAssis != (bool)siege) Siege(); if (Parle && (finParole -= dt) <= 0) Parle = false; if (Tenue == Posture.Telephone && !Parle && (raccroche -= dt) <= 0) Tenir(Posture.Debout); else if (Parle) raccroche = 1.2f; if (!EstAssis) Deplacer(dt);
        float m = Mathf.Clamp01(avance / (vitesseMarche * .6f)), p = Parle ? 1 - m : 0; voulu[0] = 1 - Mathf.Max(m, p); voulu[1] = p; voulu[2] = m; float s = 0; for (int i = 0; i < 3; i++) { poids[i] = Mathf.MoveTowards(poids[i], voulu[i], dt / (i == 1 ? .6f : .55f)); s += poids[i]; } Varier(dt); appele = Mathf.MoveTowards(appele, appel && Tenue == Posture.Telephone ? 1 : 0, dt / .6f); float[] tot = new float[4]; for (int i = 0; i < 3; i++) tot[i] = Doux(poids[i] / s); { float a = Ampleur(dt); tot[0] += tot[1] * (1 - a); tot[1] *= a; } tot[3] = (tot[0] + tot[1]) * Doux(appele); tot[0] *= 1 - Doux(appele); tot[1] *= 1 - Doux(appele); for (int i = 0; i < cl.Length; i++) mel.SetInputWeight(i, tot[groupe[i]] * Doux(part[i]) / (groupe[i] < 2 ? Mathf.Max(.01f, reste[groupe[i]]) : 1));
        if (poids[2] <= 0 && appui is { Length: 4 }) cl[2].SetTime(Mathf.Repeat(appui[0] + DEPART, 1) * marche.length); cl[2].SetSpeed(Mathf.Max(.2f, avance / vitesseMarche)); g.Evaluate(dt); if (EstAssis) Asseoir(); else if (!brut) Pieds(dt); Visage(dt); Mains(dt);
    }
    // ------------------------------------------------------------------ variété : on n'attend pas et on ne parle pas toujours pareil
    List<int> groupe; float[] part; readonly int[] actif = { 0, 1, 2 }; System.Random hasard; float change;
    int Autre(int gr) { int n = 0, pris = actif[gr]; for (int i = 0; i < groupe.Count; i++) if (groupe[i] == gr && i != actif[gr] && hasard.Next(++n) == 0) pris = i; return pris; }
    void Varier(float dt)
    {
        // une nouvelle attente toutes les 9 à 20 s ; une nouvelle gestuelle à chaque prise de parole, ou toutes les 7 à 12 s dans une longue tirade
        change -= dt; int gr = Parle ? 1 : 0; if (change <= 0 && avance < .05f) { Choisir(gr, false); change = Parle ? 7 + 5 * (float)hasard.NextDouble() : 9 + 11 * (float)hasard.NextDouble(); }
        for (int k = 0; k < 2; k++) { float s = 0; for (int i = 0; i < part.Length; i++) if (groupe[i] == k) { part[i] = Mathf.MoveTowards(part[i], i == actif[k] ? 1 : 0, dt / .9f); s += Doux(part[i]); } reste[k] = s; }
    }
    readonly float[] reste = { 1, 1 }; float appele;
    /// Les captures de parole sont celles d'acteurs : à pleine force, on salue les bras en l'air. On parle surtout les mains basses, avec quelques gestes plus larges.
    float phaseGeste; float Ampleur(float dt) { phaseGeste += dt; if (phaseGeste < dt * 1.5f) phaseGeste += (nom ?? "").Length * 7.3f; float v = Mathf.PerlinNoise(phaseGeste * .22f, .37f); float a = Mathf.Lerp(.28f, .62f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, .75f, v))), vrai = 0, tout = .001f; for (int i = 0; i < part.Length; i++) if (groupe[i] == 1) { float w = Doux(part[i]); tout += w; if (naturel[i]) vrai += w; } return Mathf.Lerp(a, a * .5f + .55f, vrai / tout); }
    [System.NonSerialized] public bool brut; // essai : la capture seule, sans correction des pieds
    [System.NonSerialized] public float reserve; // marge de la jambe d'appui la plus tendue, relevée en marchant
    bool[] naturel; // gestes captés sur des personnes qui parlent vraiment : presque à pleine force
    void Choisir(int gr, bool net) { int n = Autre(gr); if (n == actif[gr]) return; actif[gr] = n; if (part[n] <= 0) cl[n].SetTime(0); if (net) for (int i = 0; i < part.Length; i++) if (groupe[i] == gr) part[i] = i == n ? 1 : 0; }
    static float Doux(float x) => x * x * (3 - 2 * x);

    const float Courbure = .75f; Vector3 venu; /* dernier point quitté */ float vCap; /* il attend quelqu'un : il ralentit, s'arrête, puis repart, sans quitter son chemin */ [NonSerialized] public bool Retient; public float Allure => avance; Vector3 Suivant() { int i = 0; foreach (var q in chemin) if (i++ == 1) return q; return chemin.Peek(); }
    public float Reste { get { float l = 0; var de = transform.position; foreach (var q in chemin) { l += Plat(q - de).magnitude; de = q; } return l; } }
    void Deplacer(float dt)
    {
        float veut = 0; if (chemin.Count > 0)
        {
            Vector3 v = Plat(chemin.Peek() - transform.position); // un coin est passé dès qu'on franchit sa bissectrice : sans cela, en l'arrondissant, il pouvait se figer juste après
            bool coin = chemin.Count > 1 && v.magnitude < Courbure && Vector3.Dot(v, Plat(Suivant() - chemin.Peek()).normalized + Plat(chemin.Peek() - venu).normalized) < 0;
            if (coin || v.magnitude < (chemin.Count > 1 ? .22f : .04f)) { venu = chemin.Dequeue(); if (chemin.Count == 0) { avance = Mathf.Min(avance, .3f); return; } v = Plat(chemin.Peek() - transform.position); }
            float d = v.magnitude; bool dernier = chemin.Count == 1; var vers = v; if (!dernier && d < Courbure) { var suite = Plat(Suivant() - chemin.Peek()); if (suite.sqrMagnitude > .01f) vers = v + suite.normalized * ((1 - d / Courbure) * Courbure); } // il arrondit les coins au lieu de pivoter dessus
            float cap = Lacet(transform.forward), ecart = Mathf.Abs(Mathf.DeltaAngle(cap, Lacet(vers))); if (!(dernier && d < .25f)) transform.rotation = Quaternion.Euler(0, Mathf.SmoothDampAngle(cap, Lacet(vers), ref vCap, .22f, 170, dt), 0); bool bloque = Porte() || gene != null && gene(transform.position + transform.forward * .55f);
            veut = bloque || Retient ? 0 : vitesseMarche * cadence * Mathf.Clamp01(1.35f - ecart / 60); if (dernier) veut = Mathf.Min(veut, Mathf.Max(.25f, d * 1.8f)); avance = Mathf.MoveTowards(avance, veut, (veut > avance ? 1.6f : 2.2f) * dt); if (!bloque || avance > .05f) transform.position += (dernier && d < .5f && ecart < 40 ? v / d : transform.forward) * Mathf.Min(avance * dt, d); return;
        }
        vCap = 0;
        avance = Mathf.MoveTowards(avance, 0, 2.2f * dt); if (tourne) { transform.rotation = Quaternion.RotateTowards(transform.rotation, versFin, Mathf.Min(110, 20 + Quaternion.Angle(transform.rotation, versFin) * 3) * dt); if (Quaternion.Angle(transform.rotation, versFin) < .5f) tourne = false; }
    }

    /// Une porte fermée devant : il s'arrête hors du battement, l'ouvre, attend qu'elle soit grande ouverte.
    bool Porte()
    {
        foreach (float h in new[] { 1.2f, .5f }) if (Physics.Raycast(transform.position + Vector3.up * h + transform.forward * .24f, transform.forward, out var x, 1.05f, ~0, QueryTriggerInteraction.Ignore) && x.collider.GetComponentInParent<PorteBattante>() is { } p && p.vantaux.Length < 3 /* jamais la porte d'une baie : ouverte, elle barre l'allée */) for (int i = 0; i < p.vantaux.Length; i++) if (x.transform.IsChildOf(p.vantaux[i].axe) && p.Angle(i) < 78) { p.Pousser(i, 20); return true; } return false;
    }

    // ------------------------------------------------------------------ pieds : posés, ils ne bougent plus ; la capture vient d'acteurs d'autres proportions
    /// jambes = cuisse, genou, cheville, orteils, gauche puis droite. semelle = talon et plante (repère cheville), bout (repère orteils). appui = début et fin de l'appui de chaque pied, en part du cycle de marche.
    public Vector3[] semelle; public float hausse; public float[] centre, voie, appui, lacet0, bout0; public Quaternion[] pied0, orteil0; // les trois derniers : pose neutre, semelle à plat
    class Pied { public bool tenu; public Vector3 pos, de, dec, talon; public float lac, delac, dl, dy, pas, duree = .42f; public Vector3 ec, vEc, der, vDer; public Quaternion er = Quaternion.identity, rder; public Vector3 brut; public bool connu, marchait, posait, suite; } readonly Pied[] pieds = { new(), new() }; float bas, monte, limite, flechi, vMonte, vBas; [System.NonSerialized] public List<string> Suivi; readonly float[] haut = new float[2]; public float Phase => Mathf.Repeat((float)(cl[2].GetTime() / marche.length), 1); public string Etat => $"phase {cl[2].GetTime() / marche.length % 1:F2} appui {(pieds[0].tenu ? 1 : 0)}{(pieds[1].tenu ? 1 : 0)} bas {bas * 1000:F0} monte {monte * 1000:F0} limite {limite * 1000:F0} flechi {flechi * 1000:F0} clair {haut[0] * 1000:F0}/{haut[1] * 1000:F0} ecart {pieds[0].dec.magnitude * 1000:F0}/{pieds[1].dec.magnitude * 1000:F0}";
    /// charniere = axe du genou vu de la cuisse puis du tibia, gauche puis droite ; bassinH = hauteur du bassin au fil du cycle ; pointes = bouts des pieds vers l'extérieur, en degrés ; large = demi-écart entre les deux lignes de pas, en mètres.
    public Vector3[] charniere, os; /* os = place du genou et de la cheville dans leur os parent : la transposition de la capture étirait les jambes de 3 cm à chaque pas */ public float[] bassinH; public float pointes = 6, cadence = 1; /* cadence : le même mouvement, joué un peu plus vite */ public Vector2 large = new(.06f, .075f);
    public Vector3[] contourCh, contourOr; public float[] contourP; // points bas de chaque chaussure, vus de la cheville et des orteils, et part des orteils : les mêmes poids que le maillage
    float PointBas(int k) { Transform c = jambes[k * 4 + 2], o = jambes[k * 4 + 3]; int n = contourP.Length / 2; float m = 99; for (int i = k * n; i < (k + 1) * n; i++) m = Mathf.Min(m, Mathf.Lerp(c.TransformPoint(contourCh[i]).y, o.TransformPoint(contourOr[i]).y, contourP[i])); return m; }
    static float Lacet(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; static bool Dans(float x, float a, float b) => a <= b ? x >= a && x <= b : x >= a || x <= b; static Vector3 Plat(Vector3 v) { v.y = 0; return v; }
    void Lacher() { vMonte = vBas = 0; foreach (var p in pieds) { p.connu = false; p.tenu = false; p.pas = 0; p.dec = Vector3.zero; p.dl = p.dy = 0; } }

    // Déroulé du pied au fil du cycle (0 = attaque du talon). Durées : appui 60 %, pied à plat vers 12 %, talon levé vers 35 %, pointe décollée à 60 % ; angles : hypothèse, ordre de grandeur courant en analyse de la marche.
    const float ENJAMBEE = 1.5f; // deux pas, en longueurs de jambe : allure tranquille (hypothèse, ordre de grandeur courant)
    const float DEPART = .60f; // on part toujours du même geste : le pied gauche se lève, le droit porte
    const float APPUI = .61f; static readonly float[] QU = { -.04f, 0, .05f, .09f, .14f, .34f, .46f, .55f, .61f, .67f, .75f, .83f, .90f, .96f, 1, 1.05f }, QA = { 19, 19, 12, 4, 0, 0, -16, -34, -47, -55, -42, -14, 8, 18, 19, 12 };
    static float Courbe(float u)
    {
        int i = 1; while (i < QU.Length - 3 && u > QU[i + 1]) i++; float P(int a) => (QA[a + 1] - QA[a]) / (QU[a + 1] - QU[a]); float D(int a) { float x = P(a - 1), y = P(a); return x * y <= 0 ? 0 : 2 * x * y / (x + y); } // pente sans dépassement
        float h = QU[i + 1] - QU[i], s = (u - QU[i]) / h, s2 = s * s, s3 = s2 * s; return (2 * s3 - 3 * s2 + 1) * QA[i] + (s3 - 2 * s2 + s) * h * D(i) + (3 * s2 - 2 * s3) * QA[i + 1] + (s3 - s2) * h * D(i + 1);
    }
    Vector3 PlatCheville(int k, float u, float vit, out Quaternion rot) // cheville, vue du corps, quand le pied est au sol : il roule sur le talon, reste à plat, puis roule sur la plante
    {
        float th = Courbe(u); var cap = Quaternion.AngleAxis(k == 0 ? -pointes : pointes, Vector3.up); var plat = cap * Quaternion.AngleAxis(-lacet0[k], Vector3.up) * pied0[k]; rot = Quaternion.AngleAxis(-th, cap * Vector3.right) * plat; var e = jambes[k * 4 + 2].lossyScale; Vector3 st = Vector3.Scale(semelle[k * 3], e), sp = Vector3.Scale(semelle[k * 3 + 1], e);
        var plante = new Vector3(voie[k], 0, centre[k] - vit * marche.length * (u - .3f)); var v = th > 0 ? plante - plat * (sp - st) - rot * st : plante - rot * sp; v.y = -Mathf.Min((rot * st).y, (rot * sp).y); return v;
    }
    Vector3 Cheville(int k, float u, out Quaternion rot)
    {
        if (u <= APPUI) return PlatCheville(k, u, vitesseMarche, out rot); const float e = .004f, n = 1 - APPUI; float s = (u - APPUI) / n, s2 = s * s, s3 = s2 * s; PlatCheville(k, u, vitesseMarche, out rot);
        Vector3 a = PlatCheville(k, APPUI, vitesseMarche, out _), va = (a - PlatCheville(k, APPUI - e, vitesseMarche, out _)) / e * n, b = PlatCheville(k, 0, vitesseMarche, out _), vb = (PlatCheville(k, e, vitesseMarche, out _) - b) / e * n; return (2 * s3 - 3 * s2 + 1) * a + (s3 - 2 * s2 + s) * va + (3 * s2 - 2 * s3) * b + (s3 - s2) * vb;
    }
    void Orteil(int k) { var o = jambes[k * 4 + 3]; o.localRotation = orteil0[k]; var v = o.TransformPoint(semelle[k * 3 + 2]) - o.position; float pl = Mathf.Clamp(bout0[k] - Mathf.Asin(Mathf.Clamp(v.y / v.magnitude, -1, 1)) * Mathf.Rad2Deg, 0, 45); if (pl > 0) o.rotation = Quaternion.AngleAxis(pl, Vector3.Cross(v, Vector3.up).normalized) * o.rotation; }
    static float Vol(float u) { if (u <= APPUI) return 0; float s = Mathf.Sin(Mathf.PI * (u - APPUI) / (1 - APPUI)); return .022f * s * s; } // garde au sol pendant le pas
    /// Bassin : la capture le fait parfois pencher de 9° d'un côté ; ramené autour de l'horizontale, à 4° au plus (ordre de grandeur courant, hypothèse), et le buste garde sa pose.
    public Vector2 penche = new(0, 1); Transform rachis;
    float Obliquite() { var v = transform.InverseTransformDirection(jambes[4].position - jambes[0].position); return Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg; }
    void Redresser(float f) { if (!rachis) { rachis = tete; while (rachis.parent != bassin) rachis = rachis.parent; } float o = Obliquite(); var q = Quaternion.AngleAxis(((o - penche.x) * penche.y - o) * f, transform.forward); var rb = rachis.rotation; bassin.rotation = q * bassin.rotation; rachis.rotation = rb; }
    void Longueurs() { if (os is { Length: 4 }) for (int k = 0; k < 2; k++) for (int q = 0; q < 2; q++) jambes[k * 4 + q + 1].localPosition = os[k * 2 + q]; }
    void Pieds(float dt)
    {
        Longueurs();
        if (poids[2] / (poids[0] + poids[1] + poids[2]) is var wb && wb > .3f) Redresser(Doux(Mathf.Clamp01((wb - .3f) / .4f)));
        float sol = transform.position.y, w = poids[2] / (poids[0] + poids[1] + poids[2]), ph = (float)(cl[2].GetTime() / marche.length); ph -= Mathf.Floor(ph); var A = new Vector3[2]; var B = new Vector3[2]; var T = new Vector3[2]; var R = new Quaternion[2]; var lac = new float[2]; var clair = new float[2]; var pose = new bool[2]; var prise = new float[2]; float fond = Mathf.Exp(-9 * dt);
        for (int k = 0; k < 2; k++) { var c = jambes[k * 4 + 2]; var depl = Vector3.zero; if (w > .3f && centre is { Length: 2 }) { float f = Doux(Mathf.Clamp01((w - .3f) / .4f)); var lieu = transform.position + transform.rotation * Cheville(k, Mathf.Repeat(ph - appui[k * 2], 1), out var rp); c.rotation = Quaternion.Slerp(c.rotation, transform.rotation * rp, f); depl = Plat(lieu - c.position) * f; }
            A[k] = c.position; R[k] = c.rotation; Vector3 t = c.TransformPoint(semelle[k * 3]); B[k] = c.TransformPoint(semelle[k * 3 + 1]); lac[k] = Lacet(B[k] - t);
            if (w < .5f) { c.rotation = R[k] = Quaternion.Slerp(R[k], Quaternion.AngleAxis(lac[k] - lacet0[k], Vector3.up) * pied0[k], 1 - 2 * w); t = c.TransformPoint(semelle[k * 3]); B[k] = c.TransformPoint(semelle[k * 3 + 1]); } // debout : semelle à plat
            Orteil(k); // la chaussure plie à la plante, 45° au plus
            clair[k] = PointBas(k) - sol; A[k] += depl; B[k] += depl; T[k] = t + depl; }
        for (int k = 0; k < 2; k++)
        {
            var p = pieds[k]; float leve = 0;
            if (w < .5f) // debout : le pied reste où il est ; trop loin du corps, il fait un petit pas, l'un après l'autre
            {
                if (!p.tenu) { p.tenu = true; p.pos = B[k] + p.dec; p.lac = lac[k] + p.dl; if (p.connu && p.marchait && !p.posait) { p.pas = 1; p.de = p.pos; p.delac = p.lac; p.duree = .34f; } } // surpris en l'air par l'arrêt : il finit son pas
                float loin = Plat(B[k] - p.pos).magnitude, autre = pieds[1 - k].tenu ? Plat(B[1 - k] - pieds[1 - k].pos).magnitude : 0; // le pied le plus en retard rentre le premier : jambes écartées, le bassin descendait et le corps semblait s'enfoncer
                if (p.pas <= 0 && pieds[1 - k].pas <= 0 && (loin >= autre || autre < .11f) && (loin > .11f || Mathf.Abs(Mathf.DeltaAngle(p.lac, lac[k])) > 22)) { p.pas = 1; p.de = p.pos; p.delac = p.lac; p.duree = Mathf.Lerp(.42f, .30f, Mathf.InverseLerp(.12f, .35f, loin)); }
                if (p.pas > 0) { p.pas = Mathf.Max(0, p.pas - dt / p.duree); float u = Doux(1 - p.pas); p.pos = Vector3.Lerp(p.de, B[k], u); p.lac = Mathf.LerpAngle(p.delac, lac[k], u); leve = .045f * Mathf.Sin(Mathf.PI * (1 - p.pas)); }
                pose[k] = p.pas <= 0; p.talon = T[k] + Plat(p.pos - B[k]);
            }
            else
            {
                { float a = appui[k * 2 + 1], n = Mathf.Repeat(appui[k * 2] - a, 1); leve = .005f + .016f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(Mathf.Repeat(ph - a, 1) / n)); } p.pas = 0; { float u = Mathf.Repeat(ph - appui[k * 2], 1); prise[k] = u < APPUI ? 1 - Doux(Mathf.Clamp01((u - .46f) / (APPUI - .46f))) : 0; pose[k] = u < APPUI; } if (pose[k] && !p.tenu) { p.pos = B[k] + p.dec; p.lac = lac[k] + p.dl; p.talon = T[k] + p.dec; } p.tenu = pose[k];
                if (p.tenu && T[k].y < B[k].y - .012f) p.pos = B[k] + Plat(p.talon - T[k]); // l'attaque se fait au talon : le pied pivote sur lui jusqu'à ce que la plante touche
                if (p.tenu && Plat(p.pos - B[k]) is var e && e.magnitude > .32f) p.pos = B[k] + e.normalized * .32f;
            }
            if (p.tenu) { p.dec = Plat(p.pos - B[k]); p.dl = Mathf.Clamp(Mathf.DeltaAngle(lac[k], p.lac), -45, 45); } else { if (w >= .5f) p.dec = Vector3.zero; else p.dec *= fond; p.dl *= fond; }
            p.dy = leve;
        }
        haut[0] = clair[0]; haut[1] = clair[1];
        float vise = 9; for (int k = 0; k < 2; k++) if (pose[k]) vise = Mathf.Min(vise, clair[k]); if (vise > 8) vise = Mathf.Min(clair[0], clair[1]); bas = dt <= 0 ? vise : Mathf.SmoothDamp(bas, w < .5f ? vise : -hausse, ref vBas, w < .5f ? .07f : .16f, 9, dt); /* en marche, le bassin garde son mouvement capté, à une hauteur fixe que les jambes atteignent toujours */ bassin.position -= Vector3.up * bas;
        var but = new Vector3[2]; var rot = new Quaternion[2]; float lim = 9, besoin = 0; for (int k = 0; k < 2; k++)
        {
            var p = pieds[k]; float h = clair[k] - bas, dy = w >= .5f ? Vol(Mathf.Repeat(ph - appui[k * 2], 1)) - h : pose[k] ? -h : w < .5f ? -h + p.dy : Mathf.Max(0, p.dy - h); var q = Quaternion.AngleAxis(p.dl, Vector3.up); rot[k] = q * R[k]; but[k] = B[k] + p.dec + Vector3.up * (dy - bas) - q * (B[k] - A[k]);
            int c = k * 4; float l = Vector3.Distance(jambes[c + 1].position, jambes[c].position) + Vector3.Distance(jambes[c + 2].position, jambes[c + 1].position); var d = jambes[c].position - but[k];
            if (w >= .5f) { if (pose[k]) { float r2 = l * l * .996f - d.x * d.x - d.z * d.z; { float manque = d.y - (r2 > 0 ? Mathf.Sqrt(r2) : 0); besoin = Mathf.Max(besoin, prise[k] * manque); if (w > .99f && prise[k] > .25f) reserve = Mathf.Min(reserve, -manque); } } lim = Mathf.Min(lim, 0); continue; }
            if (!pose[k]) continue; float h2 = l * l * .986f - d.x * d.x - d.z * d.z; lim = Mathf.Min(lim, (h2 > 0 ? Mathf.Sqrt(h2) : 0) - d.y); // .986 = 0,993² : genou déverrouillé d'une quinzaine de degrés, avec de quoi amortir
        }
        // en marche, le bassin suit sa courbe : au plus haut quand la jambe d'appui passe à la verticale, au plus bas quand les deux pieds portent
        limite = lim; { float vers = Mathf.Max(Mathf.Min(lim, .14f * (1 - w)), -.045f); // pied trop loin : c'est lui qui revient, le corps ne plonge pas
           monte = dt <= 0 ? vers : Mathf.SmoothDamp(monte, vers, ref vMonte, vers < monte ? .11f : .16f, 9, dt); } // jamais d'un coup : le bassin a son poids bassin.position += Vector3.up * monte;
        if (w > .3f && bassinH is { Length: > 1 }) { float x = ph * bassinH.Length; int i = (int)x % bassinH.Length; var q = bassin.position; q.y = Mathf.Lerp(q.y, sol + Mathf.Lerp(bassinH[i], bassinH[(i + 1) % bassinH.Length], x - Mathf.Floor(x)), Doux(Mathf.Clamp01((w - .3f) / .4f))); bassin.position = q; }
        for (int k = 0; k < 2; k++) { int c = k * 4; float l = Vector3.Distance(jambes[c + 1].position, jambes[c].position) + Vector3.Distance(jambes[c + 2].position, jambes[c + 1].position); var d = jambes[c].position - but[k]; float r2 = l * l * .998f - d.y * d.y, he = Plat(d).magnitude, re = r2 > 0 ? Mathf.Sqrt(r2) : 0; if (he > re && he > .05f) { var recul = Plat(d) * (1 - re / he); but[k] += recul; } } // reste infime : le pied cède sans perdre son ancrage
        if (Suivi != null) Suivi.Add($"ph {ph:F2} appui {pose[0]}/{pose[1]} clair {clair[0] * 1000:F0}/{clair[1] * 1000:F0} bas {bas * 1000:F0} lim {lim * 1000:F0}");
        for (int k = 0; k < 2; k++)
        {
            Inertie(pieds[k], ref but[k], ref rot[k], pose[k], w >= .5f, dt); Plier(k * 4, but[k], rot[k]);
        }
    }
    /// Un pied pèse : quand la consigne change d'un coup (départ, arrêt, pied qui se lève), il continue sur sa lancée et la rejoint en douceur. Posé, il ne glisse pas : c'est sa place qui change.
    void Inertie(Pied p, ref Vector3 but, ref Quaternion rot, bool pose, bool marche_, float dt)
    {
        if (dt <= 0) return; if (!p.connu || (but - p.der).sqrMagnitude > .5f) { p.connu = true; p.ec = p.vEc = p.vDer = Vector3.zero; p.er = Quaternion.identity; }
        else
        {
            p.ec = Vector3.SmoothDamp(p.ec, Vector3.zero, ref p.vEc, .15f, 9, dt); p.er = Quaternion.Slerp(p.er, Quaternion.identity, 1 - Mathf.Exp(-dt / .07f)); bool passe = marche_ != p.marchait || pose != p.posait; var saut = p.der + p.vDer * dt - (but + p.ec); if (passe) { p.ec += saut; p.vEc = marche_ ? Vector3.zero : Vector3.ClampMagnitude(p.vDer, 3); } else if (p.suite) { saut = p.der + p.vDer * dt - but; var ve = Vector3.ClampMagnitude(p.vDer - (but - p.brut) / dt, 4); p.ec = pose ? new(p.ec.x, saut.y, p.ec.z) : saut; p.vEc = pose ? new(p.vEc.x, ve.y, p.vEc.z) : ve; } p.suite = passe; // deux images pour connaître la vitesse d'arrivée : l'élan se raccorde aussi, pas seulement la place
           
            if (passe) p.er = p.rder * Quaternion.Inverse(rot);
            if (pose && passe) { var pl = Vector3.ClampMagnitude(p.dec + Plat(p.ec), .30f) - p.dec; pl.y = 0; p.pos += pl; p.talon += pl; p.dec += pl; but += pl; p.ec -= pl; }
        }
        p.brut = but; but += p.ec; rot = p.er * rot; p.vDer = (but - p.der) / dt; if (!p.connu || p.vDer.sqrMagnitude > 64) p.vDer = Vector3.zero; p.der = but; p.rder = rot; p.marchait = marche_; p.posait = pose;
    }
    void Plier(int c, Vector3 but, Quaternion rot)
    {
        // le genou plie comme une charnière, dans le plan du pied : jambe presque tendue, la capture ne dit plus de quel côté il va, et il basculait d'une image à l'autre
        Transform a = jambes[c], b = jambes[c + 1], e = jambes[c + 2]; int k = c / 4; float l1 = (b.position - a.position).magnitude, l2 = (e.position - b.position).magnitude; var v = but - a.position; float L = l1 + l2, d = v.magnitude, ds = L * .008f, da = L * .9995f - ds; if (d > da) d = da + ds * (1 - Mathf.Exp(-(d - da) / ds)); // presque tendue, la jambe finit de se tendre en douceur : sinon le genou claque d'un coup
         var ech = e.lossyScale; float cap = Lacet(rot * (Vector3.Scale(semelle[k * 3 + 1], ech) - Vector3.Scale(semelle[k * 3], ech)));
        Vector3 n = Vector3.ProjectOnPlane(Quaternion.AngleAxis(cap, Vector3.up) * Vector3.right, v).normalized, dir = v.normalized; float ca = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1); var u = Quaternion.AngleAxis(-Mathf.Acos(ca) * Mathf.Rad2Deg, n) * dir; var t = (dir * d - u * l1).normalized;
        a.rotation = Quaternion.LookRotation(u, n) * Quaternion.Inverse(Quaternion.LookRotation(a.InverseTransformDirection(b.position - a.position), charniere[k * 2])); b.rotation = Quaternion.LookRotation(t, n) * Quaternion.Inverse(Quaternion.LookRotation(b.InverseTransformDirection(e.position - b.position), charniere[k * 2 + 1])); e.rotation = rot;
    }
    /// À l'import : début et fin d'appui de chaque pied (pied au plus loin devant, puis au plus loin derrière : méthode de Zeni) et vitesse réelle des pieds posés.
    [NonSerialized] public float[] aplomb = new float[2], ecartGenou;
    public void Etalonner()
    {
        os = new[] { jambes[1].localPosition, jambes[2].localPosition, jambes[5].localPosition, jambes[6].localPosition }; lacet0 = new float[2]; bout0 = new float[2]; pied0 = new Quaternion[2]; orteil0 = new Quaternion[2]; for (int k = 0; k < 2; k++) { Transform c = jambes[k * 4 + 2], o = jambes[k * 4 + 3]; { var se = c.TransformPoint(semelle[k * 3 + 1]) - c.TransformPoint(semelle[k * 3]); aplomb[k] = Mathf.Asin(se.y / se.magnitude) * Mathf.Rad2Deg; c.rotation = Quaternion.AngleAxis(aplomb[k], transform.right) * c.rotation; } /* à plat : talon et plante à la même hauteur */ var q = o.TransformPoint(semelle[k * 3 + 2]) - o.position; pied0[k] = c.rotation; orteil0[k] = o.localRotation; lacet0[k] = Lacet(c.TransformPoint(semelle[k * 3 + 1]) - c.TransformPoint(semelle[k * 3])); bout0[k] = Mathf.Asin(q.y / q.magnitude) * Mathf.Rad2Deg; }
        var genou0 = new Vector3[4]; for (int k = 0; k < 2; k++) for (int i = 0; i < 2; i++) { Transform h = jambes[k * 4 + i], f = jambes[k * 4 + i + 1]; genou0[k * 2 + i] = h.InverseTransformDirection(Vector3.ProjectOnPlane(transform.right, f.position - h.position)).normalized; }
        var tous = GetComponentsInChildren<Transform>(); var lp = Array.ConvertAll(tous, t => t.localPosition); var lr = Array.ConvertAll(tous, t => t.localRotation); Preparer(); mel.SetInputWeight(0, 0); mel.SetInputWeight(1, 0); mel.SetInputWeight(2, 1); const int N = 120; var hanche = new Vector3[2, N]; float meilleur = 0; var creux = new float[N]; var ch = new Vector3[4]; centre = new float[2]; hausse = 0; var z = new float[2, N]; var zt = new float[2, N]; var xt = new float[2, N]; appui = new float[4]; float v = 0;
        { float lo = 99, hi = -99, m = 0; for (int i = 0; i < N; i++) { cl[2].SetTime(i * marche.length / N); g.Evaluate(0); float o = Obliquite(); m += o / N; lo = Mathf.Min(lo, o); hi = Mathf.Max(hi, o); } penche = new Vector2(m, Mathf.Min(1, 8 / Mathf.Max(.1f, hi - lo))); }
        for (int i = 0; i < N; i++) { cl[2].SetTime(i * marche.length / N); g.Evaluate(0); Redresser(1); for (int k = 0; k < 2; k++) { z[k, i] = transform.InverseTransformPoint(jambes[k * 4 + 2].TransformPoint(semelle[k * 3])).z; zt[k, i] = transform.InverseTransformPoint(jambes[k * 4 + 2].TransformPoint(semelle[k * 3 + 1])).z; xt[k, i] = transform.InverseTransformPoint(jambes[k * 4 + 2].TransformPoint(semelle[k * 3 + 1])).x; hanche[k, i] = Quaternion.Inverse(transform.rotation) * (jambes[k * 4].position - transform.position); hanche[k, i].y -= bassin.position.y - transform.position.y; creux[i] = bassin.position.y - transform.position.y; { Transform a = jambes[k * 4], b = jambes[k * 4 + 1], c = jambes[k * 4 + 2]; var x = Vector3.Cross((b.position - a.position).normalized, (c.position - b.position).normalized); if (x.magnitude > .4f) { ch[k * 2] += a.InverseTransformDirection(x); ch[k * 2 + 1] += b.InverseTransformDirection(x); } } } }
        for (int k = 0; k < 2; k++) { int d = 0, f = 0; for (int i = 1; i < N; i++) { if (z[k, i] > z[k, d]) d = i; if (zt[k, i] < zt[k, f]) f = i; } appui[k * 2] = (d + 2f) / N % 1; appui[k * 2 + 1] = (f - 2f + N) / N % 1; int n = (f - d + N) % N, a = (d + n / 4) % N, b = (d + n * 3 / 4) % N; v += (zt[k, a] - zt[k, b]) / (((b - a + N) % N) * marche.length / N) / 2; }
        charniere = new Vector3[4]; ecartGenou = new float[4]; for (int i = 0; i < 4; i++) { /* un genou plie autour de l'axe gauche-droite du corps : quand la capture dit autre chose de plus de 20 degrés, c'est elle qui se trompe, et la jambe se vrillait */ var an = genou0[i]; float ec = ch[i].magnitude < .5f ? 180 : Vector3.Angle(ch[i], an); ecartGenou[i] = ec; charniere[i] = ec > 20 ? an : ch[i].normalized; }
        voie = new float[2]; for (int k = 0; k < 2; k++) { int c = 0; for (int i = 0; i < N; i++) if (Dans(i / (float)N, appui[k * 2], appui[k * 2 + 1])) { voie[k] += xt[k, i]; c++; } voie[k] /= Mathf.Max(1, c); } { float m = (voie[0] + voie[1]) / 2, d = (voie[0] - voie[1]) / 2; d = Mathf.Sign(d) * Mathf.Clamp(Mathf.Abs(d), large.x, large.y); voie[0] = m + d; voie[1] = m - d; } // 12 à 15 cm entre les deux lignes de pas
        { float ec = Mathf.DeltaAngle(appui[0] * 360, appui[2] * 360) / 360, m = (Mathf.Repeat(ec, 1) - .5f) / 2; appui[0] = Mathf.Repeat(appui[0] + m, 1); appui[2] = Mathf.Repeat(appui[2] - m, 1); for (int k = 0; k < 2; k++) appui[k * 2 + 1] = Mathf.Repeat(appui[k * 2] + APPUI, 1); } // pas gauche et pas droit de même durée
        { float hz = 0, jl = 0; Longueurs(); for (int k = 0; k < 2; k++) { int c = k * 4; jl += (Vector3.Distance(jambes[c + 1].position, jambes[c].position) + Vector3.Distance(jambes[c + 2].position, jambes[c + 1].position)) / 2; for (int i = 0; i < N; i++) hz += hanche[k, i].z / N / 2; }
          var hc = new float[2, N]; for (int k = 0; k < 2; k++) for (int i = 0; i < N; i++) { PlatCheville(k, i / (float)N, v, out var rp); var c = jambes[k * 4 + 2]; c.rotation = transform.rotation * rp; Orteil(k); hc[k, i] = c.position.y - PointBas(k); } // hauteur exacte de la cheville au-dessus du sol, semelle réelle comprise
          v = Mathf.Min(v, ENJAMBEE * jl / marche.length); vitesseMarche = v; // enjambée à la taille des jambes, puis pied centré là où le bassin peut rester le plus haut
          float a0 = appui[0], a2 = appui[2], mde = 0, mieux = -9; var lon = new float[4]; Longueurs(); for (int k = 0; k < 2; k++) for (int q = 0; q < 2; q++) lon[k * 2 + q] = Vector3.Distance(jambes[k * 4 + q + 1].position, jambes[k * 4 + q].position);
          // genou le plus tendu permis pendant l'appui ; ordre de grandeur courant en analyse de la marche (hypothèse) : presque tendu à l'attaque, il amortit, se retend, puis lâche
          float Tendu(float u) { float[] x = { 0, .13f, .30f, .42f, .50f, .61f }, y = { 5, 14, 8, 6, 12, 36 }; if (u > .9f) return 5; int i = 1; while (i < 5 && u > x[i]) i++; return Mathf.Lerp(y[i - 1], y[i], Doux(Mathf.InverseLerp(x[i - 1], x[i], u))); }
          for (float de = -.04f; de < .09f; de += .01f) for (float ce = hz - .04f; ce < hz + .24f; ce += .01f)
          {
              appui[0] = Mathf.Repeat(a0 + de, 1); appui[2] = Mathf.Repeat(a2 + de, 1); centre[0] = centre[1] = ce; var pl = new float[N];
              for (int i = 0; i < N; i++) { pl[i] = 9; for (int k = 0; k < 2; k++) { float u = Mathf.Repeat(i / (float)N - appui[k * 2], 1); if (u > APPUI && u < .9f) continue; var q = u > APPUI ? Cheville(k, u, out _) : PlatCheville(k, u, v, out _); float x = hanche[k, i].x - q.x, z1 = hanche[k, i].z - q.z, l1 = lon[k * 2], l2 = lon[k * 2 + 1], r2 = l1 * l1 + l2 * l2 + 2 * l1 * l2 * Mathf.Cos(Tendu(u) * Mathf.Deg2Rad) - x * x - z1 * z1; pl[i] = Mathf.Min(pl[i], hc[k, u > APPUI ? 0 : Mathf.RoundToInt(u * N) % N] + (r2 > 0 ? Mathf.Sqrt(r2) : 0) - hanche[k, i].y); } }
              var co = new float[N]; for (int f = 0; f < 4; f++) { float re = 0, im = 0; for (int i = 0; i < N; i++) { float t = 2 * Mathf.PI * f * i / N; re += pl[i] * Mathf.Cos(t); im += pl[i] * Mathf.Sin(t); } for (int i = 0; i < N; i++) { float t = 2 * Mathf.PI * f * i / N; co[i] += (re * Mathf.Cos(t) + im * Mathf.Sin(t)) * (f == 0 ? 1 : 2) / N; } } // courbe douce : trois harmoniques
              float trop = 0, moy = 0; for (int i = 0; i < N; i++) trop = Mathf.Max(trop, co[i] - pl[i]); for (int i = 0; i < N; i++) { co[i] -= trop; moy += co[i] / N; } if (moy > mieux) { mieux = moy; meilleur = ce; mde = de; bassinH = co; }
          }
          { float m = 0; foreach (var x in creux) m += x / N; hausse = mieux - m; } appui[0] = Mathf.Repeat(a0 + mde, 1); appui[2] = Mathf.Repeat(a2 + mde, 1); appui[1] = Mathf.Repeat(appui[0] + APPUI, 1); appui[3] = Mathf.Repeat(appui[2] + APPUI, 1); centre[0] = centre[1] = meilleur; }
        g.Destroy(); pret = false; for (int i = 0; i < tous.Length; i++) { tous[i].localPosition = lp[i]; tous[i].localRotation = lr[i]; }
    }

    void Visage(float dt)
    {
        phase += dt; // tête et cou : au plus 55° de côté et 25° en hauteur, à vitesse humaine ; au-delà la personne ne suit plus
        var fr = transform.rotation; Quaternion cible = Quaternion.identity; Vector3 pt = Vector3.zero; bool voit = false; if (regarde) { pt = regarde.position; var d = Quaternion.Inverse(fr) * (pt - tete.position); float az = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, el = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; voit = d.magnitude < 5 && Mathf.Abs(az) < 95; if (voit) cible = Quaternion.Euler(Mathf.Clamp(el, -25, 25), Mathf.Clamp(az, -55, 55), 0); }
        alerte = Mathf.MoveTowards(alerte, voit ? 1 : 0, dt * 1.5f); regardTete = Quaternion.Slerp(regardTete, cible, 1 - Mathf.Exp(-4.5f * dt)); var moitie = fr * Quaternion.Slerp(Quaternion.identity, regardTete * Hocher(dt), .45f) * Quaternion.Inverse(fr); cou.rotation = moitie * cou.rotation; tete.rotation = moitie * tete.rotation;
        // yeux : vers le même point, 22° au plus dans l'orbite
        oeilG.localRotation = og0; oeilD.localRotation = od0; if (alerte > 0 && regarde) foreach (var o in new[] { oeilG, oeilD }) { var av = tete.rotation * avantTete; var v = Vector3.RotateTowards(av, (pt - o.position).normalized, 22 * Mathf.Deg2Rad * alerte, 0); o.rotation = Quaternion.FromToRotation(av, v) * o.rotation; }
        // paupières : un clignement de 0,25 s toutes les 3 à 6 s ; valeurs usuelles
        tClin += dt; float f = 0; if (tClin > clin) { float u = (tClin - clin) / .25f; f = u >= 1 ? 0 : Mathf.Sin(u * Mathf.PI); if (u >= 1) { tClin = 0; clin = 3 + 3 * Mathf.PerlinNoise(phase * 3.7f, .3f); } } paupiereG.localRotation = pg0 * Quaternion.AngleAxis(f * clignement, axePaupiere); paupiereD.localRotation = pd0 * Quaternion.AngleAxis(f * clignement, axePaupiere);
        // mâchoire : syllabes à 4 ou 5 par seconde, ouverture inégale
        Levres(dt, out float b); ouvre = Mathf.Lerp(ouvre, b, 1 - Mathf.Exp(-22 * dt)); machoire.localRotation = mach0 * Quaternion.AngleAxis(ouvre * 7, axeMachoire); Forme(8, Mathf.Max(f, .07f)); Forme(9, ouvre);
        for (int i = 0; i < phalanges.Length; i++) phalanges[i].localRotation = doigts0[i] * Quaternion.AngleAxis(Tenue == Posture.Clavier ? 16 + 16 * touche[Mathf.Min(9, i * 10 / phalanges.Length)] : Tenue == Posture.Porter ? 48 : Tenue == Posture.Telephone && i >= phalanges.Length / 2 ? 15 : Mathf.Lerp(doigts * (Parle ? .55f : 1), i / 12 != montreK ? doigts : i % 12 < 3 ? -4 : 46, montre), plis[i]);
    }
    public Vector3 avantTete = Vector3.forward, axePaupiere = Vector3.right, axeMachoire = Vector3.right; public float clignement = 28; // axes relevés à l'import, dans le repère de l'os
}
