using System.Linq;
using System.Collections.Generic;
using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

/// Câble souple d'un cordon : chaîne de points à longueur fixe, raideur en flexion, rayon mini garanti,
/// deux connecteurs rigides couplés dans le même calcul. La torsion n'est pas simulée.
[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true, FloatMode = FloatMode.Fast)]
public struct PasCable : IJob
{
    public struct Corps { public double3 X, XP; public float3 x { get => (float3)X; set => X = value; } public float3 v, w; public quaternion q, qp; public float im; public float3 iI; public bool tenu; public float3 x0, x1; public quaternion q0, q1; }
    public struct Boite { public float3 c, h; public quaternion q; public int propre; } // propre : 0 ou 1 si la boîte appartient à un connecteur du cordon, sinon -1
    public struct Contact { public int i; public float3 n; public double d; }

    public NativeArray<double3> p, prev; public NativeArray<float3> v, pf; /* positions en double : en simple, le micron d'arrondi à 10 m de l'origine s'accumule le long du câble et le fait trembler */ public NativeArray<Corps> corps; public NativeArray<float4> coins; // forme du bout A puis du bout B, même nombre de points, repère du centre de masse ; w = rayon
    public NativeArray<Contact> contacts; public int nContacts, nBoites; [ReadOnly] public NativeArray<Boite> boites; public NativeArray<int2> candidats; int nFixes; public NativeArray<int2> paires; public NativeArray<float3> dir; public NativeArray<float> lam, cp, k; public NativeArray<float3> d2, d0, bz; public NativeArray<float> dur; public float durMonte, durBaisse, durMax; public NativeArray<double4> y, y1; public NativeArray<double4x4> A, U, X1, X2; public NativeArray<byte> touche; public NativeArray<float4> appui; // normale du contact d'un point ; w : 0 libre, 1 touché, 2 connu du système, 3 connu et encore touché
    public float h, w, EI, rayon, rayonMini, mu, muArret, dt, amorti, amortiInterne, viscosite, durcit; public float precision; public int sousPas, passes; public float3 g; public float3x2 ancre, fantome;

    public float dur_; // raideur d'un appui, en multiples de l'inertie d'un point
    const float Degagement = 1, VMax = 8, WMax = 150; // m/s : un point déjà enfoncé ressort à vitesse bornée, au lieu d'être projeté ; m/s et rad/s : garde-fous
    static float3 Borner(float3 u, float m) { float l = math.length(u); return l > m ? u * (m / l) : u; }
    static float3 InvI(in Corps c, float3 t) => math.rotate(c.q, c.iI * math.rotate(math.conjugate(c.q), t));
    static void Pousser(ref Corps c, float k, float3 bras, float3 P)
    {
        if (c.tenu) return;
        c.X += (double3)(c.im * k * P); float3 a = InvI(c, math.cross(bras, P)); c.q = math.normalize(new quaternion(c.q.value + .5f * math.mul(new quaternion(new float4(a, 0)), c.q).value));
    }
    static float Poids(in Corps c, float kp, float3 bras, float3 n) { if (c.tenu) return 0; float3 t = math.cross(bras, n); return c.im * kp * kp + math.dot(t, InvI(c, t)); }
    void Caler(int e) { var c = corps[e]; p[e == 0 ? 0 : p.Length - 1] = c.X + (double3)math.rotate(c.q, ancre[e]); }

    public void Execute()
    {
        int N = p.Length, np = 0; float s = dt / sousPas; for (int i = 0; i < N; i++) if (math.any((float3)p[i] != pf[i])) p[i] = pf[i];
        float seuil = h + 2 * rayon + .006f; // paires de tronçons proches, pour que le câble ne se traverse pas
        for (int i = 0; i < N - 1; i++) for (int j = i + 7; j < N - 1; j++)
            if (np < paires.Length && math.distancesq((float3)(p[i] + p[i + 1] - p[j] - p[j + 1]) * .5f, 0) < seuil * seuil) paires[np++] = new int2(i, j);
        nFixes = nContacts; int nCand = Candidats();
        float cMax = h * h / rayonMini, ci = 1 - math.exp(-amortiInterne * s);
        for (int sp = 0; sp < sousPas; sp++)
        {
            for (int i = 0; i < N; i++) { d0[i] = D(i); bz[i] = 0; } bx = bt = 0; // plis au début du sous-pas ; déplacements déjà donnés par la flexion
            for (int i = 1; i < N - 1; i++) { v[i] = (v[i] + g * s) * Frein(v[i], s, touche[i]); prev[i] = p[i]; p[i] += v[i] * s; }
            for (int e = 0; e < 2; e++)
            {
                var c = corps[e]; c.XP = c.X; c.qp = c.q;
                if (c.tenu) { float t = (sp + 1f) / sousPas; c.x = math.lerp(c.x0, c.x1, t); c.q = math.slerp(c.q0, c.q1, t); }
                else { c.v = (c.v + g * s) * Frein(c.v, s, touche[N + e]); c.w *= math.exp(-(touche[N + e] > 0 ? 25 : 3) * s); c.X += (double3)(c.v * s); c.q = math.normalize(new quaternion(c.q.value + .5f * s * math.mul(new quaternion(new float4(c.w, 0)), c.q).value)); }
                corps[e] = c; Caler(e);
            }
            nContacts = nFixes; for (int m = 0; m < nCand; m++) ContactBoite(candidats[m], s);
            for (int i = 0; i < N + 2; i++) touche[i] = 0; for (int i = 0; i < N; i++) appui[i] = 0;
            for (int it = 0; it < passes; it++) // une seule passe en général ; davantage si le rayon mini est menacé
            {
                Resoudre(s, cMax);
                for (int m = 0; m < np; m++) Croisement(paires[m]);
                for (int m = 0; m < nContacts; m++) Toucher(contacts[m]);
                for (int z = 0; z < 3; z++) for (int m = 0; m < nContacts; m++) { int q = contacts[m].i; if (q >= N && q < N + coins.Length) Toucher(contacts[m]); } // connecteurs posés bien stables
                float pire = 0; for (int i = 1; i < N - 1; i++) pire = math.max(pire, math.lengthsq(D(i))); if (it > 0 && pli2 < precision * precision && pire < cMax * cMax) break;
            }
            float tire = 0; for (int j = 0; j < N - 1; j++) tire = math.max(tire, math.distancesq((float3)(p[j + 1] - p[j]), 0)); if (tire > h * h * 1.04f) Resoudre(s, cMax); // un obstacle étire un maillon : la longueur a le dernier mot, le contact se finira au sous-pas suivant
            for (int i = 1; i < N - 1; i++) { float3 u = (float3)(p[i] - prev[i]); u = math.all(math.isfinite(u)) ? Borner(u, VMax * s) : 0; p[i] = prev[i] + (double3)u; v[i] = u / s; } // la position aussi est bornée : aucune correction ne projette un point
            for (int e = 0; e < 2; e++)
            {
                var c = corps[e]; if (!c.tenu) { float3 u = (float3)(c.X - c.XP); bool bon = math.all(math.isfinite(u)) && math.all(math.isfinite(c.q.value)); c.X = c.XP + (double3)(bon ? Borner(u, VMax * s) : 0); if (!bon) c.q = c.qp; else { float an = 2 * math.acos(math.min(1, math.abs(math.dot(c.q.value, c.qp.value)))); if (an > WMax * s) c.q = math.slerp(c.qp, c.q, WMax * s / an); } corps[e] = c; Caler(e); } c.v = (float3)(c.X - c.XP) / s; var d = math.mul(c.q, math.conjugate(c.qp)).value; c.w = 2 * d.xyz / s * (d.w < 0 ? -1 : 1); corps[e] = c;
            }
            float3 av = v[1];
            for (int i = 2; i < N - 2; i++) { float3 u = v[i]; v[i] = u + ci * ((av + v[i + 1]) * .5f - u); av = u; }
        }
        for (int i = 0; i < N; i++) pf[i] = (float3)p[i];
    }

    /// Couples (point, boîte) assez proches pour se toucher pendant ce pas. Point : nœud, sphère d'un connecteur, ou milieu de tronçon.
    int Candidats()
    {
        int N = p.Length, K = coins.Length / 2, nc = 0;
        for (int b = 0; b < nBoites; b++)
        {
            var B = boites[b]; float3 ext = math.abs(math.rotate(B.q, new float3(B.h.x, 0, 0))) + math.abs(math.rotate(B.q, new float3(0, B.h.y, 0))) + math.abs(math.rotate(B.q, new float3(0, 0, B.h.z)));
            if (Traverse(B)) continue;
            for (int id = 1; id < 2 * N + 2 * K - 1; id++)
            {
                if (id == N - 1) continue; float3 x, u; float ray = rayon; int nd = id < N ? id : id - N - 2 * K;
                if (id >= N && nd < 0)
                {
                    int m = id - N; var c = corps[m / K]; if (c.tenu || B.propre >= 0) { id = N + (m / K + 1) * K - 1; continue; }
                    float3 a = math.rotate(c.q, coins[m].xyz); x = c.x + a; u = c.v + math.cross(c.w, a); ray = coins[m].w;
                }
                else
                {
                    if (B.propre == 0 && nd < 4 || B.propre == 1 && nd > N - 6) continue;
                    if (id < N) { x = (float3)p[id]; u = v[id]; } else { x = (float3)((p[nd] + p[nd + 1]) * .5); u = (v[nd] + v[nd + 1]) * .5f; }
                }
                float R = ray + .004f + (math.length(u) + 20 * dt) * dt; if (nc < candidats.Length && math.all(math.abs(x - B.c) < ext + R)) candidats[nc++] = new int2(id, b);
            }
        }
        return nc;
    }

    /// Câble déjà passé au travers d'une paroi mince : elle ne doit plus le pincer des deux côtés.
    bool Traverse(in Boite B)
    {
        float m = math.cmin(B.h); if (m > .0105f) return false; int a = B.h.x == m ? 0 : B.h.y == m ? 1 : 2; var iq = math.conjugate(B.q); float3 q0 = math.rotate(iq, (float3)(p[0] - B.c)), li = B.h - .001f; li[a] = 9;
        for (int i = 1; i < p.Length; i++) { float3 q1 = math.rotate(iq, (float3)(p[i] - B.c)); if (q0[a] * q1[a] < 0) { float3 z = math.lerp(q0, q1, q0[a] / (q0[a] - q1[a])); if (math.all(math.abs(z) < li)) return true; } q0 = q1; }
        return false;
    }

    /// Plan de contact recalculé à chaque sous-étape, depuis la position d'avant le déplacement.
    void ContactBoite(int2 cd, float s)
    {
        int N = p.Length, K = coins.Length / 2, id = cd.x; var B = boites[cd.y]; double3 x, y; float ray = rayon;
        if (id < N) { x = prev[id]; y = p[id]; }
        else if (id < N + 2 * K) { var c = corps[(id - N) / K]; var k4 = coins[id - N]; x = c.XP + (double3)math.rotate(c.qp, k4.xyz); y = c.X + (double3)math.rotate(c.q, k4.xyz); ray = k4.w; }
        else { int j = id - N - 2 * K; double3 a0 = j == 0 ? p[0] : prev[j], a1 = j + 1 == N - 1 ? p[N - 1] : prev[j + 1]; x = (a0 + a1) * .5; y = (p[j] + p[j + 1]) * .5; }
        float R = ray + .001f + (float)math.distance(x, y); float3 q = math.rotate(math.conjugate(B.q), (float3)(x - B.c)), e = q - math.clamp(q, -B.h, B.h), n; float l = math.length(e), jeu;
        if (l > 1e-7f) { if (l > R) return; n = e / l; jeu = l; }
        else { float3 f = B.h - math.abs(q); n = f.x < f.y ? (f.x < f.z ? new float3(math.sign(q.x), 0, 0) : new float3(0, 0, math.sign(q.z))) : f.y < f.z ? new float3(0, math.sign(q.y), 0) : new float3(0, 0, math.sign(q.z)); jeu = -math.cmin(f); if (jeu < -.01f && id < N || jeu < -.01f && id >= N + 2 * K) return; } // point entraîné au cœur d'un volume : le repousser vers des faces opposées plierait le câble en zigzag
        if (nContacts >= contacts.Length) return; n = math.rotate(B.q, n); contacts[nContacts++] = new Contact { i = id, n = n, d = math.dot(n, x) - jeu + ray - math.max(0, ray - jeu - Degagement * s) };
    }

    // air, plus frottement interne qui n'agit qu'à faible vitesse ; un point posé perd vite ses petits tremblements
    float Frein(float3 u, float s, byte pose) { float q = 1 / (1 + 100 * math.lengthsq(u)); return math.exp(-(amorti + (pose > 0 ? 25 : 3) * q) * s); }
    float3 D(int i) { int N = p.Length; return (float3)((i == 0 ? Fant(0) : p[i - 1]) - 2 * p[i] + (i == N - 1 ? Fant(1) : p[i + 1])); }
    double3 Fant(int e) => corps[e].X + (double3)math.rotate(corps[e].q, fantome[e]);

    /// Flexion et longueurs résolues ensemble, connecteurs libres compris : un seul système à bandes, un bloc de quatre inconnues par point (déplacement, tension du maillon précédent).
    /// Résolues l'une après l'autre, elles se contredisaient : le câble zigzaguait ou se cassait en plis. Au-delà de 85 % de la courbure permise, le câble durcit.
    float pli2; /* plus grande correction de la dernière passe, au carré */ float3x2 bx, bt; // déplacement et rotation déjà donnés à chaque fiche libre : une passe de plus corrige la précédente
    void Resoudre(float s0, float cMax)
    {
        double s = s0; int N = p.Length, Z = N - 2; double ms = 1 / (w * s * s), ep = ms * 1e-5; var Id = double3x3.identity;
        for (int i = 0; i < N; i++) { d2[i] = D(i); float x = math.clamp(math.length(d2[i]) / cMax / .85f - 1, 0, durMax), xa = dur[i]; dur[i] = x = xa + (x - xa) * (x > xa ? durMonte : durBaisse); k[i] = EI / (h * h * h) * (1 + durcit * x * x) * (i == 0 || i == N - 1 ? 2 : 1) * (1 + viscosite / s0); d2[i] -= viscosite / (s0 + viscosite) * d0[i]; } // au connecteur, un demi-tronçon plie ; la gaine résiste aussi à la vitesse de pliage (matière viscoélastique)
        for (int j = 0; j < N - 1; j++) { float3 d = (float3)(p[j + 1] - p[j]); float l = math.max(math.length(d), 1e-7f); dir[j] = d / l; cp[j] = h - l; lam[j] = math.max(0, lam[j]) / l; } // lam : raideur que la tension donne au maillon en travers
        for (int i = 1; i <= Z; i++)
        {
            A[i] = Quatre(Id * (ms + k[i - 1] + 4 * k[i] + k[i + 1]) + Gt(i - 1) + Gt(i), ms * (double3)dir[i - 1], ms * (double3)dir[i - 1], -ep);
            var ap = appui[i]; if (ap.w == 2) appui[i] = 0; else if (ap.w > 0) { double3 n = ap.xyz; double q = ms * dur_; var B = A[i]; B.c0.xyz += n * (n.x * q); B.c1.xyz += n * (n.y * q); B.c2.xyz += n * (n.z * q); A[i] = B; ap.w = 2; appui[i] = ap; } // le système sait que l'obstacle est là : il ne pousse plus le câble dedans
            if (i < Z) U[i] = Quatre(Id * (-2 * k[i] - 2 * k[i + 1]) - Gt(i), -ms * (double3)dir[i], 0, 0);
            y[i] = new double4(-(k[i - 1] * (double3)d2[i - 1] - 2 * k[i] * (double3)d2[i] + k[i + 1] * (double3)d2[i + 1]) - ms * (double3)bz[i], ms * cp[i - 1]);
        }
        // premier connecteur, s'il est libre : éliminé en tête
        bool l0 = !corps[0].tenu, lf = !corps[1].tenu; double3x4 Fa1 = default, Fb1 = default, Fa2 = default, Fb2 = default; double3 qa = 0, qb = 0;
        if (l0)
        {
            Fiche(0, s, out var P, out var Q, out var R, out var ga, out var gb, out var Xa, out var Y); double k0 = k[0], k1 = k[1]; var G = Gt(0); Inverse6(P, Q, R, out var Ia, out var Ib, out var Ic); double3 c = ms * (double3)dir[0];
            var Ea1 = Lignes(-Id * (k0 + 2 * k1) - G, -c); var Eb1 = Lignes(k0 * Y + 2 * k1 * Xa + math.mul(G, Xa), math.mul(c, Xa)); var Ea2 = Lignes(Id * k1, 0); var Eb2 = Lignes(-k1 * Xa, 0);
            Fa1 = math.mul(Ia, math.transpose(Ea1)) + math.mul(Ib, math.transpose(Eb1)); Fb1 = math.mul(math.transpose(Ib), math.transpose(Ea1)) + math.mul(Ic, math.transpose(Eb1));
            Fa2 = math.mul(Ia, math.transpose(Ea2)) + math.mul(Ib, math.transpose(Eb2)); Fb2 = math.mul(math.transpose(Ib), math.transpose(Ea2)) + math.mul(Ic, math.transpose(Eb2));
            qa = math.mul(Ia, ga) + math.mul(Ib, gb); qb = math.mul(math.transpose(Ib), ga) + math.mul(Ic, gb);
            A[1] -= math.mul(Ea1, Fa1) + math.mul(Eb1, Fb1); U[1] -= math.mul(Ea1, Fa2) + math.mul(Eb1, Fb2); A[2] -= math.mul(Ea2, Fa2) + math.mul(Eb2, Fb2);
            y[1] -= math.mul(Ea1, qa) + math.mul(Eb1, qb); y[2] -= math.mul(Ea2, qa) + math.mul(Eb2, qb);
        }
        // dernier connecteur : ses liens avec les deux derniers points, et la tension du dernier maillon
        double3x3 TP = Id, TQ = default, TR = Id; double3 ta = 0, tb = 0, ua = 0, ub = 0; double4x3 Ka3 = default, Kb3 = default, Ka2 = default, Kb2 = default; double4 Kl2 = new double4(-ms * (double3)dir[N - 2], 0), Kl3 = 0; double tt = -ep, tl = ms * cp[N - 2];
        if (lf)
        {
            Fiche(1, s, out TP, out TQ, out TR, out ta, out tb, out var Xa, out var Y); double k0 = k[N - 1], k1 = k[N - 2]; var G = Gt(N - 2); double3 c = ms * (double3)dir[N - 2];
            Ka2 = Lignes(-Id * (k0 + 2 * k1) - G, 0); Kb2 = Lignes(k0 * Y + 2 * k1 * Xa + math.mul(G, Xa), 0); Ka3 = Lignes(Id * k1, 0); Kb3 = Lignes(-k1 * Xa, 0); ua = c; ub = -math.mul(c, Xa);
        }
        for (int i = 1; i <= Z; i++)
        {
            var S = A[i]; // symétrie rétablie à chaque point : sinon l'arrondi croît de façon exponentielle le long du câble
            var I = Inverse4((S + math.transpose(S)) * .5); y1[i] = math.mul(I, y[i]);
            if (i < Z) { var Ut = math.transpose(U[i]); X1[i] = math.mul(I, U[i]); A[i + 1] -= math.mul(Ut, X1[i]); y[i + 1] -= math.mul(Ut, y1[i]);
                if (i < Z - 1) { double kv = k[i + 1]; var X = new double4x4(I.c0 * kv, I.c1 * kv, I.c2 * kv, 0); X2[i] = X; U[i + 1] -= math.mul(Ut, X); A[i + 2] -= new double4x4(new double4(X.c0.xyz, 0), new double4(X.c1.xyz, 0), new double4(X.c2.xyz, 0), 0) * kv; y[i + 2] -= new double4(y1[i].xyz * kv, 0); }
                else { Ka2 -= math.mul(Ut, math.mul(I, Ka3)); Kb2 -= math.mul(Ut, math.mul(I, Kb3)); } }
            if (i >= Z - 1)
            {
                var Ka = i == Z ? Ka2 : Ka3; var Kb = i == Z ? Kb2 : Kb3; var Kl = i == Z ? Kl2 : Kl3; var Ja = math.mul(I, Ka); var Jb = math.mul(I, Kb); var Jl = math.mul(I, Kl);
                if (lf) { TP -= math.mul(math.transpose(Ka), Ja); TQ -= math.mul(math.transpose(Ka), Jb); TR -= math.mul(math.transpose(Kb), Jb); ua -= math.mul(math.transpose(Ka), Jl); ub -= math.mul(math.transpose(Kb), Jl); ta -= math.mul(math.transpose(Ka), y1[i]); tb -= math.mul(math.transpose(Kb), y1[i]); }
                tt -= math.dot(Kl, Jl); tl -= math.dot(Kl, y1[i]); if (i == Z) { Ka2 = Ja; Kb2 = Jb; Kl2 = Jl; } else { Ka3 = Ja; Kb3 = Jb; Kl3 = Jl; }
            }
        }
        double3 ra = 0, rb = 0; double la;
        if (lf)
        {
            Inverse6((TP + math.transpose(TP)) * .5, TQ, (TR + math.transpose(TR)) * .5, out var Ia, out var Ib, out var Ic); double3 va = math.mul(Ia, ua) + math.mul(Ib, ub), vb = math.mul(math.transpose(Ib), ua) + math.mul(Ic, ub);
            la = (tl - math.dot(va, ta) - math.dot(vb, tb)) / (tt - math.dot(ua, va) - math.dot(ub, vb)); ra = math.mul(Ia, ta) + math.mul(Ib, tb) - va * la; rb = math.mul(math.transpose(Ib), ta) + math.mul(Ic, tb) - vb * la;
        }
        else la = tl / tt;
        pli2 = 0; double4 z1 = 0, z2 = 0; lam[N - 2] = (float)(ms * la);
        for (int i = Z; i > 0; i--)
        {
            double4 z = y1[i]; if (i < Z) z -= math.mul(X1[i], z1); if (i < Z - 1) z -= math.mul(X2[i], z2); if (i == Z) z -= math.mul(Ka2, ra) + math.mul(Kb2, rb) + Kl2 * la; if (i == Z - 1) z -= math.mul(Ka3, ra) + math.mul(Kb3, rb) + Kl3 * la;
            var u = (float3)z.xyz; p[i] += z.xyz; bz[i] += u; lam[i - 1] = (float)(ms * z.w); pli2 = math.max(pli2, math.lengthsq(u)); z2 = z1; z1 = z;
        }
        if (l0) Bouger(0, qa - math.mul(Fa1, z1) - math.mul(Fa2, z2), qb - math.mul(Fb1, z1) - math.mul(Fb2, z2)); if (lf) Bouger(1, ra, rb); Caler(0); Caler(1);
    }
    double3x3 Gt(int j) { double3 d = dir[j]; double g = lam[j]; return new double3x3(g * (new double3(1, 0, 0) - d * d.x), g * (new double3(0, 1, 0) - d * d.y), g * (new double3(0, 0, 1) - d * d.z)); }
    void Bouger(int e, double3 dx, double3 th2) { var c = corps[e]; var d = (float3)dx; c.X += dx; var th = (float3)th2; float a = math.length(th); if (a > .5f) th *= .5f / a; bx[e] += d; bt[e] += th; c.q = math.normalize(new quaternion(c.q.value + .5f * math.mul(new quaternion(new float4(th, 0)), c.q).value)); corps[e] = c; }
    /// Inertie, rigidité et efforts d'un connecteur libre : P, Q, R pour (déplacement, rotation).
    void Fiche(int e, double s, out double3x3 P, out double3x3 Q, out double3x3 R, out double3 ga, out double3 gb, out double3x3 Xa, out double3x3 Y)
    {
        var c = corps[e]; int o = e == 0 ? 0 : p.Length - 1, u = e == 0 ? 1 : -1; double k0 = k[o], k1 = k[o + u]; var G = Gt(e == 0 ? 0 : p.Length - 2); double3 ra = math.rotate(c.q, ancre[e]), rb = math.rotate(c.q, fantome[e]); Xa = Croix(ra); Y = 2 * Xa - Croix(rb);
        var rot = new double3x3(new float3x3(c.q)); var J = math.mul(rot, math.mul(Diago(1 / c.iI, s), math.transpose(rot))); double m = 1 / (c.im * s * s); var GX = math.mul(G, Xa);
        P = double3x3.identity * (m + k0 + k1) + G; Q = -k0 * Y - k1 * Xa - GX; R = J + k0 * math.mul(math.transpose(Y), Y) + math.mul(math.transpose(Xa), k1 * Xa + GX);
        double3 fa = 2 * k0 * (double3)d2[o] - k1 * (double3)d2[o + u], fb = -k0 * (double3)d2[o]; ga = fa + fb - m * (double3)bx[e]; gb = math.cross(ra, fa) + math.cross(rb, fb) - math.mul(J, (double3)bt[e]);
    }
    static double3x3 Diago(float3 a, double s) => new double3x3(a.x / (s * s), 0, 0, 0, a.y / (s * s), 0, 0, 0, a.z / (s * s));
    static double4x4 Quatre(double3x3 a, double3 col, double3 lig, double d) => new double4x4(new double4(a.c0, lig.x), new double4(a.c1, lig.y), new double4(a.c2, lig.z), new double4(col, d));
    static double4x3 Lignes(double3x3 a, double3 l) => new double4x3(new double4(a.c0, l.x), new double4(a.c1, l.y), new double4(a.c2, l.z));
    static void Inverse6(double3x3 P, double3x3 Q, double3x3 R, out double3x3 Ia, out double3x3 Ib, out double3x3 Ic) { var Pi = math.inverse(P); var PQ = math.mul(Pi, Q); Ic = math.inverse(R - math.mul(math.transpose(Q), PQ)); Ib = -math.mul(PQ, Ic); Ia = Pi - math.mul(Ib, math.transpose(PQ)); }
    static double4x4 Inverse4(double4x4 M) { var a = math.inverse(new double3x3(M.c0.xyz, M.c1.xyz, M.c2.xyz)); double3 b = M.c3.xyz, ab = math.mul(a, b); double d = 1 / (M.c3.w - math.dot(b, ab)); return Quatre(new double3x3(a.c0 + ab * (ab.x * d), a.c1 + ab * (ab.y * d), a.c2 + ab * (ab.z * d)), -ab * d, -ab * d, d); }
    static double3x3 Croix(double3 a) => new double3x3(0, -a.z, a.y, a.z, 0, -a.x, -a.y, a.x, 0);

    void Croisement(int2 q)
    {
        double3 o = p[q.x]; float3 a = 0, b = (float3)(p[q.x + 1] - o), c = (float3)(p[q.y] - o), d = (float3)(p[q.y + 1] - o); ProchesSegments(a, b, c, d, out float s, out float t);
        float3 e = math.lerp(a, b, s) - math.lerp(c, d, t); float l = math.length(e), man = 2 * rayon - l; if (man <= 0 || l < 1e-8f) return; e /= l;
        int N = p.Length; float wa = q.x == 0 ? 0 : w, wb = w, wc = w, wd = q.y + 1 == N - 1 ? 0 : w;
        float kc = man / math.max(wa * (1 - s) * (1 - s) + wb * s * s + wc * (1 - t) * (1 - t) + wd * t * t, 1e-9f);
        float le = math.length(kc * e); if (le > 1e-9f) { float3 ne = math.normalize(kc * e); Croiser(q.x, ne, wa * (1 - s) * le); Croiser(q.x + 1, ne, wb * s * le); Croiser(q.y, -ne, wc * (1 - t) * le); Croiser(q.y + 1, -ne, wd * t * le); } // le système connaît aussi l'autre brin
        p[q.x] += wa * (1 - s) * kc * e; p[q.x + 1] += wb * s * kc * e; p[q.y] -= wc * (1 - t) * kc * e; p[q.y + 1] -= wd * t * kc * e;
    }

    public static void ProchesSegments(float3 a, float3 b, float3 c, float3 d, out float s, out float t)
    {
        float3 u = b - a, v = d - c, r = a - c; float A = math.dot(u, u), E = math.dot(v, v), F = math.dot(v, r), B = math.dot(u, v), C = math.dot(u, r), D = A * E - B * B;
        s = D > 1e-16f ? math.saturate((B * F - C * E) / D) : 0; t = (B * s + F) / E;
        if (t < 0) { t = 0; s = math.saturate(-C / A); } else if (t > 1) { t = 1; s = math.saturate((B - C) / A); }
    }

    float Mu(float l) => l < .02f * dt / sousPas ? muArret : mu; // sous 2 cm/s, frottement à l'arrêt
    void Croiser(int i, float3 n, float e) { if (i > 0 && i < p.Length - 1 && e > 1e-8f) Appuyer(i, n, e); }
    /// Un point touche : renvoie la force d'appui réelle, en multiples de celle que montre l'enfoncement e, pour le frottement.
    float Appuyer(int i, float3 n, float e)
    {
        var a = appui[i]; if (a.w == 0) { appui[i] = new float4(n, 1); return 1; } if (a.w < 2) return 1; if (math.dot(a.xyz, n) < .95f) return 1;
        a.w = 3; appui[i] = a; bz[i] -= n * (e * dur_); return 1 + dur_; // la réaction de l'obstacle est acquise : la passe suivante part de là
    }
    void Toucher(Contact ct)
    {
        int N = p.Length;
        if (ct.i < N)
        {
            double3 x = p[ct.i]; float e = (float)(ct.d - math.dot((double3)ct.n, x)); if (e <= 0) return; x += (double3)(ct.n * e); touche[ct.i] = 1; float f = Appuyer(ct.i, ct.n, e);
            float3 t = (float3)(x - prev[ct.i]); t -= ct.n * math.dot(ct.n, t); float l = math.length(t); if (l > 1e-9f) x -= (double3)(t * math.min(1, Mu(l) * e * f / l)); p[ct.i] = x; return;
        }
        int m = ct.i - N, b = 2 * m / coins.Length;
        if (b > 1) // milieu d'un tronçon : évite de couper une arête vive
        {
            int j = m - coins.Length; float wa = j == 0 ? 0 : 1, wb = j + 1 == N - 1 ? 0 : 1; double3 x = (p[j] + p[j + 1]) * .5; float e = (float)(ct.d - math.dot((double3)ct.n, x)); if (e <= 0) return; float f = math.max(j == 0 ? 0 : Appuyer(j, ct.n, e), j + 1 == N - 1 ? 0 : Appuyer(j + 1, ct.n, e));
            float3 dx = ct.n * e, t = (float3)(x - (prev[j] + prev[j + 1]) * .5) + dx; t -= ct.n * math.dot(ct.n, t); float l = math.length(t); if (l > 1e-9f) dx -= t * math.min(1, Mu(l) * e * f / l);
            dx *= 2 / (wa + wb); p[j] += wa * dx; p[j + 1] += wb * dx; return;
        } var c = corps[b]; if (c.tenu) return;
        float3 bas = -ct.n * coins[m].w, r = math.rotate(c.q, coins[m].xyz); float pen = (float)(ct.d - math.dot((double3)ct.n, c.X + (double3)r)); if (pen <= 0) return; touche[N + b] = 1;
        Pousser(ref c, 1, r, ct.n * pen / Poids(c, 1, r, ct.n)); r = math.rotate(c.q, coins[m].xyz) + bas;
        float3 g_ = (float3)(c.X - c.XP) + r - (math.rotate(c.qp, coins[m].xyz) + math.rotate(math.mul(c.qp, math.conjugate(c.q)), bas)); g_ -= ct.n * math.dot(ct.n, g_); float lg = math.length(g_);
        if (lg > 1e-9f) { float3 n = g_ / lg; Pousser(ref c, 1, r, -n * math.min(lg, Mu(lg) * pen) / Poids(c, 1, r, n)); }
        corps[b] = c; Caler(b);
    }
}

/// Peau du câble : tube lisse autour de la chaîne, texte de gaine toujours à l'endroit.
/// Orientation d'un câble plat le long de son axe : liée aux deux connecteurs, à plat là où il est posé, lissée entre les deux. Aspect seulement, sans effet sur les efforts.
[BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast)]
public struct VrillePlat : IJob
{
    [ReadOnly] public NativeArray<float3> p; [ReadOnly] public NativeArray<byte> touche; public NativeArray<float> phi, angle; public float3 avant, apres, haut, hautB; public int passes;
    static float Angle(float3 de, float3 vers, float3 t) => math.atan2(math.dot(math.cross(de, vers), t), math.dot(de, vers));
    static float Proche(float a, float pres) => a + math.PI * math.round((pres - a) / math.PI); // un câble plat est le même à un demi-tour près
    public void Execute()
    {
        int N = p.Length; var but = new NativeArray<float>(N, Allocator.Temp); var tenu = new NativeArray<bool>(N, Allocator.Temp); float3 up = haut, t = 0;
        for (int i = 0; i < N; i++)
        {
            float3 a = i == 0 ? avant : p[i - 1], b = i == N - 1 ? apres : p[i + 1]; t = math.normalize(b - a); up = math.normalize(up - t * math.dot(up, t));
            if (i > 3 && i < N - 4 && touche[i] != 0 && math.abs(t.y) < .7f) { float3 v = math.normalize(new float3(0, 1, 0) - t * t.y); but[i] = Angle(up, v, t); tenu[i] = true; }
        }
        float3 hb = math.normalize(hautB - t * math.dot(hautB, t)); angle[0] = Proche(Angle(up, hb, t), angle[0]); phi[0] = 0; phi[N - 1] = angle[0];
        if (passes > 100) for (int i = 1; i < N - 1; i++) phi[i] = angle[0] * i / (N - 1);
        for (int k = 0; k < passes; k++) for (int j = 1; j < N - 1; j++) { int i = (k & 1) == 0 ? j : N - 1 - j; float m = (phi[i - 1] + phi[i + 1]) * .5f; phi[i] = tenu[i] ? math.lerp(m, Proche(but[i], m), .3f) : m; }
    }
}

[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true, FloatMode = FloatMode.Fast)]
public struct PeauCable : IJob
{
    [ReadOnly] public NativeArray<float3> p; public float3 avant, apres, haut, origine; public int sub, cotes; public float rayon;
    [ReadOnly] public NativeArray<float> phi; public float plat;
    [WriteOnly] public NativeArray<float3> pos, nor; [WriteOnly] public NativeArray<float4> tan;
    float3 P(int i) => i < 0 ? avant : i >= p.Length ? apres : p[i];
    public void Execute()
    {
        int A = (p.Length - 1) * sub + 3; float3 up = haut;
        for (int a = 0; a < A; a++)
        {
            float3 c, t;
            if (a == 0) { t = math.normalize(p[0] - avant); c = p[0] - t * .003f; }
            else if (a == A - 1) { t = math.normalize(apres - p[p.Length - 1]); c = p[p.Length - 1] + t * .003f; }
            else
            {
                int i = math.min((a - 1) / sub, p.Length - 2); float u = (a - 1 - i * sub) / (float)sub; float3 p0 = P(i - 1), p1 = P(i), p2 = P(i + 1), p3 = P(i + 2);
                c = .5f * (2 * p1 + (p2 - p0) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u + (3 * p1 - p0 - 3 * p2 + p3) * u * u * u);
                t = math.normalize(p2 - p0 + 2 * (2 * p0 - 5 * p1 + 4 * p2 - p3) * u + 3 * (3 * p1 - p0 - 3 * p2 + p3) * u * u);
            }
            up = math.normalize(up - t * math.dot(up, t)); float3 hau = up;
            if (plat > 0) { float f = math.clamp((a - 1f) / sub, 0, p.Length - 1); int j = math.min((int)f, p.Length - 2); hau = math.rotate(quaternion.AxisAngle(t, math.lerp(phi[j], phi[j + 1], f - j)), up); }
            float3 cote = math.cross(-hau, t);
            for (int k = 0; k <= cotes; k++) { math.sincos(2 * math.PI * ((float)k / cotes - .5f), out float si, out float co); float3 n = hau * co + cote * si; float3 dec = plat > 0 && k > 0 && k < cotes && 2 * k != cotes ? cote * (plat * math.sign(si)) : 0; int q = a * (cotes + 1) + k; pos[q] = c + dec + n * rayon - origine; nor[q] = n; tan[q] = new float4(t, -1); }
        }
    }
}

public class CableSouple : MonoBehaviour
{
    [Header("Fiche 08")] public float longueur = .9107f; public float masseLineique = .042f, rayon = .003f, rayonMini = .024f, masseBout = .005375f, frottement = .4f, frottementArret = .5f;
    [Header("Hypothèses de souplesse, à valider à l'œil")] public float raideur = 1e-3f; public float amorti = 1.2f; [System.NonSerialized] public float amortiInterne = 30, viscosite = .01f, durcit = 1000, durMonte = .5f, durBaisse = .02f, durMax = 9, amortiMain = 6, precision = 5e-5f, precisionMain = 2e-5f; [System.NonSerialized] public int passes = 6, sousPas = 12; // réglages du calcul : jamais enregistrés dans une scène
    [System.NonSerialized] public float appuiDur = 30; NativeArray<float4> appui;
    // raideur en N·m², viscosité en s
    public Transform boutA, boutB; public Material gaine; public LayerMask obstacles = ~0; [System.NonSerialized] public float vitesseMain = 3, rotationMain = 720; // m/s, °/s : la main ne peut pas téléporter un bout
    public bool Fige { get; private set; }
    public float VitesseMax { get; private set; }
    public NativeArray<float3> Points => p;

    // forme du connecteur, en mm dans son repère ; valeurs par défaut : cordon Legrand 0 517 62
    [Header("Connecteur (mm)")] public Vector3 Centre = new(0, 3.3f, -20f); public Vector3 Ancre = new(0, 3.3f, -44.65f); public float longueurBout = 45;
    public Vector3[] Coins = { new(-5.84f,0,0), new(5.84f,0,0), new(-5.84f,6.6f,0), new(5.84f,6.6f,0), new(-5.84f,0,-21.65f), new(5.84f,0,-21.65f), new(-5.84f,6.6f,-21.65f), new(5.84f,6.6f,-21.65f),
        new(-6.4f,-1.2f,-21.65f), new(6.4f,-1.2f,-21.65f), new(-6.4f,7.8f,-21.65f), new(6.4f,7.8f,-21.65f), new(-6.4f,-1.2f,-28.25f), new(6.4f,-1.2f,-28.25f), new(-6.4f,7.8f,-28.25f), new(6.4f,7.8f,-28.25f),
        new(-4.3f,3.3f,-44.65f), new(4.3f,3.3f,-44.65f), new(0,-1f,-44.65f), new(0,7.6f,-44.65f), new(-3.1f,12.9f,-15f), new(3.1f,12.9f,-15f) };
    // sphères dans le corps du connecteur : x, y, z, rayon (mm). Elles arrêtent les arêtes qui passeraient entre les coins
    public Vector4[] Corps = { new(-2.54f,3.3f,-3.3f,3.3f), new(2.54f,3.3f,-3.3f,3.3f), new(-2.54f,3.3f,-7.3f,3.3f), new(2.54f,3.3f,-7.3f,3.3f), new(-2.54f,3.3f,-11.3f,3.3f), new(2.54f,3.3f,-11.3f,3.3f), new(-2.54f,3.3f,-15.3f,3.3f), new(2.54f,3.3f,-15.3f,3.3f), new(-2.54f,3.3f,-19.3f,3.3f), new(2.54f,3.3f,-19.3f,3.3f),
        new(-1.9f,3.3f,-24.9f,4.5f), new(1.9f,3.3f,-24.9f,4.5f), new(0,3.3f,-29f,4.3f), new(0,3.3f,-33f,4.3f), new(0,3.3f,-37f,4.3f), new(0,3.3f,-41f,4.3f) };
    /// Forme et masse d'un connecteur, dans son repère, en mm et en kg. Le bout A prend les champs ci-dessus ; le bout B aussi, sauf si « boutsDifferents ».
    [Serializable] public class FormeBout { public Vector3 Centre, Ancre; public float longueur, masse; public Vector3[] Coins = { }; public Vector4[] Corps = { }; }
    [Tooltip("Longueur d'un maillon (m). 10 mm pour les cordons fins, 15 à 20 mm pour les cordons secteur, plus gros et plus longs.")] public float maille = .01f;
    public bool boutsDifferents; public FormeBout formeB = new();
    [Tooltip("Câble plat : demi-largeur ajoutée de chaque côté de l'axe (m). La section garde l'épaisseur 2 x rayon.")] public float plat;
    FormeBout Forme(int e) => e == 1 && boutsDifferents ? formeB : new FormeBout { Centre = Centre, Ancre = Ancre, longueur = longueurBout, masse = masseBout, Coins = Coins, Corps = Corps };
    readonly FormeBout[] fo = new FormeBout[2]; float3 AncreC(int e) => (fo[e].Ancre - fo[e].Centre) * .001f;
    static readonly int[] Subs = { 3, 2, 1 }, Cotes = { 20, 10, 6 };

    NativeArray<float3> p, v, dir; NativeArray<double3> pd, prev; NativeArray<float4> coins; NativeArray<PasCable.Corps> corps; NativeArray<PasCable.Contact> contacts; NativeArray<PasCable.Boite> boites; NativeArray<int2> candidats; NativeArray<int2> paires; NativeArray<float> lam, cp, kk; NativeArray<float3> d2, d0, bz; NativeArray<float> dur; NativeArray<double4> sy, sy1; NativeArray<double4x4> sA, sU, sX1, sX2; NativeArray<byte> touche;
    public static int MaxObstacles = 1024; public static int Debordements; Collider[] voisins = new Collider[MaxObstacles]; SphereCollider sonde; Vector3[] repere; float fenetre; public double MsContacts { get; private set; } public double MsCalcul { get; private set; } public int Demis { get; private set; } public int Obstacles => nb_; Collider[][] propres; Mesh[] peaux; LODGroup lod; float h, calme; NativeArray<float3>[] mp, mn; NativeArray<float4>[] mt;
    Transform Bout(int e) => e == 0 ? boutA : boutB;

    /// Pose le câble le long d'un axe (repère monde), connecteurs alignés sur ses extrémités.
    public void Poser(Vector3[] axe, Vector3 hautA, Vector3 hautB)
    {
        Liberer(); if (voisins.Length != MaxObstacles) voisins = new Collider[MaxObstacles]; int S = Mathf.Max(6, Mathf.RoundToInt(longueur / maille)), N = S + 1; h = longueur / S; var A = Allocator.Persistent; for (int e = 0; e < 2; e++) fo[e] = Forme(e); int nf = Mathf.Max(fo[0].Coins.Length + fo[0].Corps.Length, fo[1].Coins.Length + fo[1].Corps.Length); tc = null;
        p = new(N, A); pd = new(N, A); appui = new(N, A); v = new(N, A); prev = new(N, A); dir = new(N, A); lam = new(N, A); cp = new(N, A); kk = new(N, A); d2 = new(N, A); d0 = new(N, A); bz = new(N, A); dur = new(N, A); sy = new(N, A); sy1 = new(N, A); sA = new(N, A); sU = new(N, A); sX1 = new(N, A); sX2 = new(N, A); touche = new(N + 2, A); corps = new(2, A); contacts = new(8192, A); boites = new(MaxObstacles, A); candidats = new(MaxObstacles * 32, A); paires = new(2048, A); coins = new(2 * nf, A); phi = new(N, A); angleB = 0;
        for (int e = 0; e < 2; e++) for (int i = 0; i < nf; i++) { var f = fo[e]; int j = i - f.Coins.Length; coins[e * nf + i] = j < 0 ? new float4((f.Coins[i] - f.Centre) * .001f, .0001f) : j < f.Corps.Length ? new float4(((Vector3)f.Corps[j] - f.Centre) * .001f, f.Corps[j].w * .001f) : new float4((f.Coins[0] - f.Centre) * .001f, .0001f); }
        float tot = 0; for (int i = 1; i < axe.Length; i++) tot += (axe[i] - axe[i - 1]).magnitude;
        int k = 1; float fait = 0; for (int i = 0; i < N; i++) { float s = tot * i / S; while (k < axe.Length - 1 && fait + (axe[k] - axe[k - 1]).magnitude < s) { fait += (axe[k] - axe[k - 1]).magnitude; k++; } p[i] = Vector3.LerpUnclamped(axe[k - 1], axe[k], (s - fait) / (axe[k] - axe[k - 1]).magnitude); }
        for (int e = 0; e < 2; e++)
        {
            Vector3 b = p[e == 0 ? 0 : N - 1], d = (b - (Vector3)p[e == 0 ? 1 : N - 2]).normalized; var q = Quaternion.LookRotation(d, e == 0 ? hautA : hautB); float mb = fo[e].masse, lb = fo[e].longueur;
            var c = new PasCable.Corps { q = q, x = b - q * (Vector3)AncreC(e), im = 1 / mb, iI = 12 / mb / new float3(lb * lb * 1e-6f + 1e-4f, lb * lb * 1e-6f + 1e-4f, 2.4e-4f) }; c.x0 = c.x1 = c.x; c.q0 = c.q1 = c.q; corps[e] = c;
        }
        propres = new[] { boutA.GetComponentsInChildren<Collider>(), boutB.GetComponentsInChildren<Collider>() }; foreach (var l in propres) foreach (var q in l) q.excludeLayers |= 1 << Joueur.Couche; // la fiche tenue ne repousse pas celui qui la tient
        foreach (var t in new[] { boutA, boutB }) if (t.TryGetComponent<Rigidbody>(out var rb)) rb.isKinematic = true;
        var o = new GameObject("Sonde") { hideFlags = HideFlags.HideAndDontSave }; o.transform.position = new Vector3(0, -5000, 0); sonde = o.AddComponent<SphereCollider>(); sonde.isTrigger = true;
        CreerPeau(); Reveiller(); PlacerBouts(); Habiller(true);
    }

    readonly bool[] libre = new bool[2]; static readonly RaycastHit[] touches = new RaycastHit[64];
    /// Vrai : bout promené à la main, qui bute et glisse sur la matière. Faux : bout guidé vers une prise.
    public void Promener(int e, bool oui) => libre[e] = oui;
    /// Point à viser pour mener le bout jusqu'à « but » : tout droit si c'est dégagé, sinon par la ligne du regard, qui passe forcément par l'ouverture.
    public Vector3 Passage(int e, Vector3 but, Vector3 oeil)
    {
        Vector3 d = (Vector3)corps[e].x; if (Degage(e, d, but)) return but; int N = p.Length; Vector3 au = p[e == 0 ? N - 1 : 0]; bool fixe = corps[1 - e].tenu;
        for (int k = 1; k <= 12; k++) { var q = Vector3.Lerp(but, oeil, k * .07f); if ((!fixe || Vector3.Distance(q, au) < longueur * .9f) && Degage(e, d, q)) return q; }
        for (int i = N - 4; i >= 6; i -= 3) { Vector3 q = p[e == 0 ? i : N - 1 - i]; if (Degage(e, d, q, .002f)) return q; } // sinon la fiche revient par où passe son câble
        return Vector3.Lerp(but, oeil, .84f);
    }
    bool Degage(int e, Vector3 a, Vector3 b, float r = .0055f)
    {
        Vector3 d = b - a; float l = d.magnitude; if (l < 1e-4f) return true; int n = Physics.SphereCastNonAlloc(a, r, d / l, touches, l, obstacles, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (touches[i].distance > 0 && !Ignore(touches[i].collider)) return false; return true;
    }
    bool Ignore(Collider c) => c is CharacterController || Autre(c) || Array.IndexOf(propres[0], c) >= 0 || Array.IndexOf(propres[1], c) >= 0;
    /// Le bout promené bute sur la matière et glisse le long ; le départ du câble, lui, est tenu par les contacts du câble.
    Vector3 Balayer(int e, Vector3 x0, Vector3 x1)
    {
        for (int k = 0; k < 3; k++)
        {
            Vector3 d = x1 - x0; float l = d.magnitude; if (l < 1e-5f) return x0; int n = Physics.SphereCastNonAlloc(x0, .006f, d / l, touches, l + .001f, obstacles, QueryTriggerInteraction.Ignore), i0 = -1;
            for (int i = 0; i < n; i++) { var h = touches[i]; if (h.distance <= 0 || Ignore(h.collider)) continue; if (i0 < 0 || h.distance < touches[i0].distance) i0 = i; }
            if (i0 < 0) return x1; var c = touches[i0]; Vector3 p0 = x0 + d / l * Mathf.Max(0, c.distance - .001f); x1 = p0 + Vector3.ProjectOnPlane(x1 - p0, c.normal); x0 = p0;
        }
        return x0;
    }
    readonly float[] elan = { 1, 1 }; readonly bool[] cede = new bool[2]; /// Vrai : la main cède quand le câble est tendu. Faux : bout fixé dans un port.
    public void Ceder(int e, bool oui) => cede[e] = oui;
    Vector3 Freiner(int e, Vector3 x0, Vector3 x1) { x1 = Retenir(e, x0, x1); return libre[e] ? Balayer(e, x0, x1) : x1; }
    Vector3 Retenir(int e, Vector3 x0, Vector3 x1)
    {
        if (!cede[e]) return x1; int N = p.Length; { Vector3 ba = (Vector3)p[e == 0 ? 0 : N - 1] - x0, au = p[e == 0 ? N - 1 : 0], ec = x1 + ba - au; float mx = longueur * .985f; if (corps[1 - e].tenu && ec.magnitude > mx) x1 = x0 + Vector3.ClampMagnitude(au + ec.normalized * mx - ba - x0, vitesseMain * .02f); } /* jamais plus loin que la longueur du cordon */ float L = 0; for (int i = 1; i < N; i++) L += math.distance(p[i - 1], p[i]); float trop = L - longueur * 1.003f; if (trop <= 0) { elan[e] = Mathf.Min(1, elan[e] * 1.4f); Vector3 av = x1 - x0, ve = ((Vector3)p[e == 0 ? 3 : N - 4] - (Vector3)p[e == 0 ? 0 : N - 1]).normalized; float so = Mathf.Max(0, -Vector3.Dot(av, ve)), mxs = Mathf.Max(.0008f, vitesseMain * .02f * elan[e]); if (elan[e] < 1 && so > mxs) av += ve * (so - mxs); return x0 + av; } elan[e] = .03f; // tendu : la main relâche, puis reprend doucement
        Vector3 vers = ((Vector3)p[e == 0 ? 3 : N - 4] - (Vector3)p[e == 0 ? 0 : N - 1]).normalized, d = x1 - x0; d -= vers * Mathf.Min(0, Vector3.Dot(d, vers)); return x0 + d + vers * Mathf.Min(trop * .7f, .02f);
    }
    public void Tenir(int e, Vector3 pos, Quaternion rot) { var c = corps[e]; c.tenu = true; c.x0 = c.x; c.q0 = c.q; corps[e] = c; cibleX[e] = pos + rot * (fo[e].Centre * .001f); cibleQ[e] = rot; if (Fige) Reveiller(); }
    readonly Vector3[] cibleX = new Vector3[2]; readonly Quaternion[] cibleQ = new Quaternion[2];
    public void Lacher(int e) { var c = corps[e]; c.tenu = false; corps[e] = c; Reveiller(); }
    int lent; public void Reveiller() { calme = lent = 0; Fige = false; if (lod) lod.ForceLOD(0); }

    /// Au repos tout de suite, dans sa forme actuelle : plus aucun calcul avant qu'une main ou un choc ne le réveille.
    public void Dormir() { calme = lent = 0; Fige = true; vuPret = false; for (int i = 0; i < v.Length; i++) v[i] = 0; for (int e = 0; e < 2; e++) { var c = corps[e]; c.v = c.w = 0; c.x0 = c.x1 = c.x; c.q0 = c.q1 = c.q; corps[e] = c; } PlacerBouts(); Habiller(true); if (lod) lod.ForceLOD(-1); }
    /// Laisse pendre des cordons jusqu'au repos avant la première image, au lieu de les montrer en train de tomber.
    public static void Stabiliser(List<CableSouple> l, float duree)
    {
        l.RemoveAll(c => !c || c.Fige || !c.p.IsCreated); if (l.Count == 0) return; Physics.SyncTransforms(); var t = System.Diagnostics.Stopwatch.StartNew(); int n = 0, total = l.Count; var am = l.Select(c => c.amorti).ToArray(); var vifs = l.ToList();
        for (; n < duree / .02f && vifs.Count > 0 && t.ElapsedMilliseconds < 2500; n++) { if (n is 40 or 110) foreach (var c in l) c.amorti = Mathf.Max(n == 40 ? 8 : 25, c.amorti); PasGroupe(vifs, .02f); vifs.RemoveAll(c => c.Fige); }
        for (int i = 0; i < l.Count; i++) l[i].amorti = am[i]; float reste = vifs.Select(c => c.VitesseMax).DefaultIfEmpty().Max(); foreach (var c in vifs) c.Dormir(); foreach (var c in l) if (c.Fige) c.Habiller(true); Debug.Log($"CORDON stabilisés : {total} cordons, {n} pas, {t.ElapsedMilliseconds} ms, {vifs.Count} encore mobiles ({reste * 1000:F0} mm/s)");
    }

    [HideInInspector] public Vector3[] memoire = { }, memPos = { }; [HideInInspector] public Quaternion[] memRot = { }; [HideInInspector] public float memAngle;
    /// Garde la forme posée dans la scène : au lancement, le câble la reprend sans rien recalculer.
    public void Memoriser() { memoire = new Vector3[p.Length]; for (int i = 0; i < p.Length; i++) memoire[i] = p[i]; memPos = new[] { boutA.position, boutB.position }; memRot = new[] { boutA.rotation, boutB.rotation }; memAngle = angleB; }
    [System.NonSerialized] public bool scelleB; // bout B vissé ou enfoncé pour toujours : le cordon du switch, dans sa prise d'alimentation
    public void Reposer()
    {
        Poser(memoire, memRot[0] * Vector3.up, memRot[1] * Vector3.up); angleB = memAngle; for (int i = 0; i < p.Length && i < memoire.Length; i++) p[i] = memoire[i];
        for (int e = 0; e < 2; e++) { var c = corps[e]; c.q = c.q0 = c.q1 = memRot[e]; c.x = c.x0 = c.x1 = memPos[e] + memRot[e] * (fo[e].Centre * .001f); corps[e] = c; } if (scelleB) { var c = corps[1]; c.tenu = true; corps[1] = c; cibleX[1] = c.x; cibleQ[1] = c.q; cede[1] = false; } PlacerBouts(); Fige = true; Habiller(true); if (lod) lod.ForceLOD(-1);
    }
    void Start() { if (!p.IsCreated && memoire.Length > 6) Reposer(); }

    void FixedUpdate() { if (p.IsCreated && !Fige) CalculGroupe.Inscrire(this); }
    void LateUpdate() { if (!p.IsCreated || Fige) return; Imager(); Habiller(false); }

    // --- Image : le calcul avance 50 fois par seconde, l'écran bien plus souvent. Le câble affiché glisse d'un pas à l'autre, et la fiche tenue reste collée à la main.
    [System.NonSerialized] public float retard; NativeArray<float3> vu; bool vuPret; float3[] av0; readonly PasCable.Corps[] ac0 = new PasCable.Corps[2]; readonly Vector3[] mainX = new Vector3[2]; readonly Quaternion[] mainQ = new Quaternion[2]; readonly int[] mainVue = { -9, -9 }; readonly float[] colle = new float[2];
    /// Câble tel qu'il est affiché.
    public NativeArray<float3> Image => vuPret ? vu : p;
    /// Pose de la main à cette image, pour un bout porté librement.
    public void Suivre(int e, Vector3 pos, Quaternion rot) { mainX[e] = pos + rot * (fo[e].Centre * .001f); mainQ[e] = rot; mainVue[e] = Time.frameCount; }
    /// Remet les fiches à leur place calculée avant tout calcul.
    public void Rendre() { if (vuPret && p.IsCreated) { vuPret = false; PlacerBouts(); } }
    void Imager()
    {
        int N = p.Length; if (av0 == null || av0.Length != N) return; if (!vu.IsCreated) { vu = new(N, Allocator.Persistent); if (!TryGetComponent<AvantCalcul>(out _)) gameObject.AddComponent<AvantCalcul>().cable = this; }
        float a = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime); for (int i = 0; i < N; i++) vu[i] = math.lerp(av0[i], p[i], a);
        for (int e = 0; e < 2; e++)
        {
            var c = corps[e]; Vector3 x = math.lerp(ac0[e].x, c.x, a); Quaternion q = math.slerp(ac0[e].q, c.q, a);
            bool suit = c.tenu && libre[e] && cede[e] && mainVue[e] >= Time.frameCount - 1 && ((Vector3)c.x - cibleX[e]).sqrMagnitude < (enRetard[e] ? .0625f : 2.5e-5f); colle[e] = Mathf.MoveTowards(colle[e], suit ? 1 : 0, Time.deltaTime / .12f); // retenue ou butée, la fiche garde sa place calculée
            if (colle[e] > 0)
            {
                float g = Mathf.SmoothStep(0, 1, colle[e]); Vector3 dx = mainX[e] - x; retard = Mathf.Max(retard, dx.magnitude); dx = Vector3.ClampMagnitude(dx, .25f) * g; /* à 3 m/s et 60 images par seconde, le calcul a déjà 10 cm de retard */ Quaternion dq = Quaternion.Slerp(Quaternion.identity, mainQ[e] * Quaternion.Inverse(q), g); float D = Mathf.Min(.6f, longueur * .7f);
                for (int k = 0; k < N; k++) { float s = k * h; if (s > D) break; int i = e == 0 ? k : N - 1 - k; float w = 1 - Mathf.SmoothStep(0, 1, s / D), r = 1 - Mathf.SmoothStep(0, 1, s / .12f); Vector3 u = (Vector3)vu[i] - x; vu[i] += (float3)(dx * w + (r > 0 ? (dq * u - u) * r : Vector3.zero)); }
                x += dx; q = dq * q;
            }
            Bout(e).SetPositionAndRotation(x - q * (fo[e].Centre * .001f), q);
        }
        vuPret = true;
    }
    void OnDestroy() => Liberer();

    /// Un pas de calcul ; doublé quand le câble va vite, pour suivre les arêtes sans s'y enfoncer.
    public void Pas(float dt)
    {
        int n = Debut(); for (int i = 0; i < n && !Fige; i++) DemiPas(dt / n, sousPas);
    }
    int Debut() { if (Fige) return 0; if (av0 == null || av0.Length != p.Length) av0 = new float3[p.Length]; p.CopyTo(av0); corps.CopyTo(ac0); return VitesseMax > 2 ? 2 : 1; }

    /// Le même pas pour plusieurs cordons : les contacts restent l'un après l'autre, le calcul se répartit sur les cœurs du processeur. Aucun cordon ne lit les données d'un autre, le résultat est donc le même.
    public static void PasGroupe(List<CableSouple> l, float dt)
    {
        if (l.Count == 1) { l[0].Pas(dt); return; }
        foreach (var c in l) c.moities = c.Debut();
        for (int i = 0; i < 2; i++)
        {
            foreach (var c in l) if (c.actif = i < c.moities && !c.Fige) { int nc = c.Avant(dt / c.moities); c.attendu = nc; c.tache = c.Travail(dt / c.moities, nc, c.sousPas).Schedule(); }
            JobHandle.ScheduleBatchedJobs();
            foreach (var c in l) if (c.actif) { long t = System.Diagnostics.Stopwatch.GetTimestamp(); c.tache.Complete(); c.MsCalcul += (System.Diagnostics.Stopwatch.GetTimestamp() - t) * 1e3 / System.Diagnostics.Stopwatch.Frequency; }
            foreach (var c in l) if (c.actif) c.Apres(dt / c.moities, c.attendu, c.sousPas);
        }
    }
    int moities, attendu; bool actif; JobHandle tache;

    public bool EnMain => corps[0].tenu && cede[0] || corps[1].tenu && cede[1]; // porté à la main, donc regardé de près
    PasCable Travail(float dt, int nc, int sousPas) => new PasCable { p = pd, pf = p, v = v, prev = prev, corps = corps, coins = coins, contacts = contacts, nContacts = nc, boites = boites, nBoites = nb_, candidats = candidats, paires = paires, dir = dir, lam = lam, cp = cp, k = kk, d2 = d2, d0 = d0, bz = bz, dur = dur, durMonte = durMonte, durBaisse = durBaisse, durMax = durMax, y = sy, y1 = sy1, A = sA, U = sU, X1 = sX1, X2 = sX2, touche = touche, appui = appui, dur_ = appuiDur, h = h, w = 1 / (masseLineique * h), EI = raideur, rayon = rayon, rayonMini = rayonMini * 1.04f,
            mu = frottement * (1 + Mathf.Clamp(tasse - .5f, 0, 8)), muArret = frottementArret * (1 + Mathf.Clamp(tasse - .5f, 0, 8)), dt = dt, amorti = EnMain ? Mathf.Max(amorti, amortiMain) : amorti, amortiInterne = amortiInterne, viscosite = viscosite, durcit = durcit, passes = passes, precision = EnMain ? precisionMain : precision, sousPas = sousPas, g = Physics.gravity, ancre = new float3x2(AncreC(0), AncreC(1)), fantome = new float3x2(AncreC(0) + new float3(0, 0, h), AncreC(1) + new float3(0, 0, h)) };

    float tasse; // secondes passées presque immobile, lâché : l'adhérence s'installe et la dérive lente s'arrête
    float3[] avP, avV; PasCable.Corps[] avC; public static int Traversees; // état d'avant le pas ; pas refaits
    /// Longueur sur longueur nominale ; infini si le calcul a divergé.
    float Etire()
    {
        for (int e = 0; e < 2; e++) if (!math.all(math.isfinite(corps[e].x)) || !math.all(math.isfinite(corps[e].q.value))) return float.PositiveInfinity;
        float L = 0; for (int i = 0; i < p.Length; i++) { if (!math.all(math.isfinite(v[i]))) return float.PositiveInfinity; if (i > 0) L += math.distance(p[i - 1], p[i]); } return math.isfinite(L) ? L / longueur : float.PositiveInfinity;
    }

    readonly bool[] enRetard = new bool[2]; // rien ne retient la fiche, la main va seulement plus vite qu'elle : elle reste collée à l'image
    void DemiPas(float dt, int sousPas)
    {
        int nc = Avant(dt); long t = System.Diagnostics.Stopwatch.GetTimestamp(); Travail(dt, nc, sousPas).Run(); MsCalcul += (System.Diagnostics.Stopwatch.GetTimestamp() - t) * 1e3 / System.Diagnostics.Stopwatch.Frequency; Apres(dt, nc, sousPas);
    }
    int Avant(float dt)
    {
        for (int e = 0; e < 2; e++) { var c = corps[e]; if (!c.tenu) continue; Quaternion q1 = Quaternion.RotateTowards(c.q0, cibleQ[e], rotationMain * dt); Vector3 vise = Vector3.MoveTowards(c.x0, cibleX[e], vitesseMain * dt); c.x1 = Freiner(e, c.x0, vise); enRetard[e] = ((Vector3)c.x1 - vise).sqrMagnitude < 1e-6f; c.q1 = q1; corps[e] = c; }
        if (avP == null || avP.Length != p.Length) { avP = new float3[p.Length]; avV = new float3[v.Length]; avC = new PasCable.Corps[corps.Length]; } long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); int nc = Contacts(dt); long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
        p.CopyTo(avP); v.CopyTo(avV); corps.CopyTo(avC); MsContacts += (t1 - t0) * 1e3 / System.Diagnostics.Stopwatch.Frequency; return nc;
    }
    void Apres(float dt, int nc, int sousPas)
    {
        bool sain = Etire() < 1.02f;
        if (!sain && nb_ + nc > 0)
        {   // câble pincé sur le bord d'une tôle : le pas est refait sans les tôles minces, puis sans rien ; il n'est jamais étiré
            Traversees++; int n = 0; for (int i = 0; i < nb_; i++) if (math.cmin(boites[i].h) > .0105f || boites[i].propre >= 0) boites[n++] = boites[i];
            for (int k = 0; k < 2 && !sain; k++) { p.CopyFrom(avP); v.CopyFrom(avV); corps.CopyFrom(avC); var w = Travail(dt, k == 0 ? nc : 0, sousPas); w.nBoites = k == 0 ? n : 0; w.Run(); sain = Etire() < 1.02f; }
            if (!sain) sain = Etire() < 1.25f;
        }
        if (!sain) {
            Reprises++; elan[0] = elan[1] = .03f; p.CopyFrom(avP); corps.CopyFrom(avC); for (int i = 0; i < v.Length; i++) { v[i] = 0; lam[i] = dur[i] = 0; } for (int e = 0; e < 2; e++) { var c = corps[e]; c.v = c.w = 0; c.x0 = c.x1 = c.x; c.q0 = c.q1 = c.q; corps[e] = c; } } // dernier état sain
        Demis++; float m = 0; for (int i = 1; i < p.Length - 1; i++) m = Mathf.Max(m, math.lengthsq(v[i])); bool bouge = false;
        for (int e = 0; e < 2; e++) { var c = corps[e]; m = Mathf.Max(m, math.lengthsq(c.v)); if (c.tenu) { bouge |= math.distance(c.x0, c.x1) > 1e-5f; c.x0 = c.x1; c.q0 = c.q1; corps[e] = c; } }
        VitesseMax = Mathf.Sqrt(m); float moy = 0; for (int i = 1; i < p.Length - 1; i++) moy += math.lengthsq(v[i]); moy = Mathf.Sqrt(moy / p.Length); tasse = bouge || EnMain || moy > .3f ? 0 : Mathf.Max(0, moy < .06f ? tasse + dt : tasse - dt); PlacerBouts(); // posé = aucun point déplacé de plus de 0,5 mm pendant deux fenêtres de 0,4 s
        if (bouge) { calme = lent = 0; fenetre = 0; }
        if ((fenetre += dt) >= .4f)
        {
            fenetre = 0; float dep = 0; repere ??= new Vector3[0]; bool neuf = repere.Length != p.Length + 2; if (neuf) repere = new Vector3[p.Length + 2];
            for (int i = 0; i < repere.Length; i++) { Vector3 x = i < p.Length ? p[i] : Bout(i - p.Length).position; dep = Mathf.Max(dep, (x - repere[i]).sqrMagnitude); repere[i] = x; }
            calme = !neuf && dep < 2.5e-7f ? calme + 1 : 0; lent = !neuf && dep < (tasse > 4 ? 3.6e-5f : 4e-6f) ? lent + 1 : 0; // lent : moins de 2 mm par fenêtre, soit 5 mm/s ; huit fenêtres de suite = dérive résiduelle du calcul, le frottement réel tiendrait
        }
        if (calme >= 2 || lent >= 8) { Fige = true; vuPret = false; for (int i = 0; i < v.Length; i++) v[i] = 0; for (int e = 0; e < 2; e++) { var c = corps[e]; c.v = c.w = 0; corps[e] = c; } Habiller(true); if (lod) lod.ForceLOD(-1); }
    }

    /// En jeu, les fiches des autres cordons ne retiennent pas celui-ci : les câbles d'un tas se croisent déjà librement.
    public static bool IgnorerAutres; static readonly Dictionary<Collider, CableSouple> proprio = new(); bool Autre(Collider c) { if (!proprio.TryGetValue(c, out var q)) proprio[c] = q = c.GetComponentInParent<CableSouple>(); return q && q != this; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void EnJeu() { IgnorerAutres = true; proprio.Clear(); Reprises = Traversees = 0; }
    /// Paume qui retient ce cordon le temps qu'il se pose ; oubliée dès qu'on le reprend en main.
    public (Vector3 c, Vector3 h, Quaternion q)? plaque;
    readonly Collider[] qui = new Collider[4096]; public static int Reprises; int nb_; float3[] tp, tv; float4[] tc;
    int Contacts(float dt)
    {
        int n = 0, N = this.p.Length; tp ??= new float3[N]; if (tp.Length != N) tp = new float3[N]; if (tv == null || tv.Length != N) tv = new float3[N]; this.p.CopyTo(tp); this.v.CopyTo(tv); var p = tp; var v = tv; tc ??= coins.ToArray(); // copies : lecture bien plus rapide
        var b = new Bounds(p[0], Vector3.zero); for (int i = 1; i < N; i++) b.Encapsulate(p[i]); b.Expand(.12f + 2 * VitesseMax * dt);
        int nv = Physics.OverlapBoxNonAlloc(b.center, b.extents, voisins, Quaternion.identity, obstacles, QueryTriggerInteraction.Ignore); if (nv == voisins.Length) Debordements++; // des obstacles manqueraient
        nb_ = 0; if (EnMain) plaque = null; if (plaque is { } pl) { qui[nb_] = null; boites[nb_++] = new PasCable.Boite { c = pl.c, h = pl.h, q = pl.q, propre = -1 }; }
        for (int k = 0; k < nv; k++)
        {
            var col = voisins[k]; if (IgnorerAutres && Autre(col)) continue; int prop = Array.IndexOf(propres[0], col) >= 0 ? 0 : Array.IndexOf(propres[1], col) >= 0 ? 1 : -1; var bo = col.bounds; float3 bmin = bo.min, bmax = bo.max; Vector3 ctp = col.transform.position; Quaternion ctr = col.transform.rotation;
            if (col is BoxCollider bx) { if (nb_ < boites.Length) { qui[nb_] = col; boites[nb_++] = new PasCable.Boite { c = col.transform.TransformPoint(bx.center), h = math.abs((float3)Vector3.Scale(bx.size, col.transform.lossyScale)) * .5f, q = ctr, propre = prop }; } continue; } // boîtes : traitées dans le calcul optimisé
            float3 na = 0; bool ta = false; // le milieu d'un tronçon n'est testé que là où la surface change (arête)
            for (int i = 1; i < N - 1; i++)
            {
                bool tb = false; float3 nb = 0; if (!(prop == 0 && i < 4 || prop == 1 && i > N - 5)) { tb = Ajouter(i, p[i], v[i], rayon); if (tb) nb = contacts[n - 1].n; }
                if (prop < 0 && (ta || tb) && !(ta && tb && math.dot(na, nb) > .999f)) Ajouter(N + coins.Length + i - 1, (p[i - 1] + p[i]) * .5f, (v[i - 1] + v[i]) * .5f, rayon);
                ta = tb; na = nb;
            }
            if (prop < 0) for (int e = 0; e < 2; e++)
            {
                var c = corps[e]; float mg = .035f + (math.length(c.v) + 10 * dt) * dt; if (c.tenu || math.any(c.x < bmin - mg) || math.any(c.x > bmax + mg)) continue;
                int K = tc.Length / 2; for (int m = e * K; m < (e + 1) * K; m++) { float3 r = math.rotate(c.q, tc[m].xyz); Ajouter(N + m, c.x + r, c.v + math.cross(c.w, r), tc[m].w); }
            }
            bool Ajouter(int id, float3 x, float3 vit, float ray)
            {
                float R = ray + .002f + (math.length(vit) + 10 * dt) * dt; if (n >= contacts.Length || math.any(x < bmin - R) || math.any(x > bmax + R)) return false; sonde.radius = R;
                if (!Physics.ComputePenetration(sonde, x, Quaternion.identity, col, ctp, ctr, out var d, out float dist)) return false;
                contacts[n++] = new PasCable.Contact { i = id, n = d, d = math.dot(d, x) - (R - dist) + ray }; return true;
            }
        }
        return n;
    }

    void PlacerBouts() { for (int e = 0; e < 2; e++) { var c = corps[e]; Quaternion q = c.q; Bout(e).SetPositionAndRotation((Vector3)c.x - q * (fo[e].Centre * .001f), q); } }

    // part du périmètre parcourue : sur un câble plat, les deux grandes faces occupent l'essentiel du tour
    float Tour(float w) { if (plat <= 0) return w; float b = 2 * Mathf.PI * rayon, t = b + 4 * plat; return (w * b + (w <= 0 ? 0 : w < .5f ? plat : w == .5f ? 2 * plat : w < 1 ? 3 * plat : 4 * plat)) / t; }
    NativeArray<float> phi; float angleB;

    void CreerPeau()
    {
        var racine = transform.Find("Gaine")?.gameObject; if (racine) DestroyImmediate(racine); racine = new GameObject("Gaine"); racine.transform.SetParent(transform, false); racine.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        lod = racine.AddComponent<LODGroup>(); peaux = new Mesh[3]; mp = new NativeArray<float3>[3]; mn = new NativeArray<float3>[3]; mt = new NativeArray<float4>[3]; var lods = new LOD[3]; float[] seuils = { .25f, .08f, .005f };
        for (int l = 0; l < 3; l++)
        {
            int A = (p.Length - 1) * Subs[l] + 3, C = Cotes[l]; var u0 = new Vector2[A * (C + 1)]; var u1 = new Vector2[u0.Length]; var tr = new int[(A - 1) * C * 6]; int q = 0;
            for (int a = 0; a < A; a++) for (int k = 0; k <= C; k++) { float s = 1000 * (a == 0 ? -.003f : a == A - 1 ? longueur + .003f : (a - 1f) / Subs[l] * h), w = Tour((float)k / C); int i = a * (C + 1) + k; u0[i] = new Vector2(s / 250, w); u1[i] = new Vector2(s / 4, w * 5);
                if (a < A - 1 && k < C) { int j = i + C + 1; tr[q++] = i; tr[q++] = i + 1; tr[q++] = j + 1; tr[q++] = i; tr[q++] = j + 1; tr[q++] = j; } }
            mp[l] = new(u0.Length, Allocator.Persistent); mn[l] = new(u0.Length, Allocator.Persistent); mt[l] = new(u0.Length, Allocator.Persistent);
            var m = peaux[l] = new Mesh { name = "Gaine_LOD" + l }; m.MarkDynamic(); m.SetVertices(mp[l]); m.uv = u0; m.uv2 = u1; m.triangles = tr;
            var o = new GameObject("Gaine_LOD" + l); o.transform.SetParent(racine.transform, false); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = gaine; lods[l] = new LOD(seuils[l], new Renderer[] { r });
        }
        lod.SetLODs(lods);
    }

    public void Habiller(bool tout)
    {
        if (tout) vuPret = false; var p = Image;
        float3 av = boutA.TransformPoint(fo[0].Ancre * .001f + new Vector3(0, 0, h)), ap = boutB.TransformPoint(fo[1].Ancre * .001f + new Vector3(0, 0, h));
        if (plat > 0) { var an = new NativeArray<float>(1, Allocator.TempJob); an[0] = angleB; new VrillePlat { p = p, touche = touche, phi = phi, angle = an, avant = av, apres = ap, haut = boutA.up, hautB = boutB.up, passes = tout ? 600 : 12 }.Run(); angleB = an[0]; an.Dispose(); }
        float3 o = p[p.Length / 2]; lod.transform.SetPositionAndRotation(o, Quaternion.identity);
        for (int l = 0; l < (tout ? 3 : 1); l++)
        {
            new PeauCable { p = p, avant = av, apres = ap, phi = phi, plat = plat, haut = boutA.up, origine = o, sub = Subs[l], cotes = Cotes[l], rayon = rayon, pos = mp[l], nor = mn[l], tan = mt[l] }.Run();
            peaux[l].SetVertices(mp[l]); peaux[l].SetNormals(mn[l]); peaux[l].SetTangents(mt[l]); peaux[l].RecalculateBounds();
        }
        if (tout) lod.RecalculateBounds();
    }

    public void Liberer()
    {
        if (!p.IsCreated) return; p.Dispose(); pd.Dispose(); appui.Dispose(); v.Dispose(); prev.Dispose(); dir.Dispose(); lam.Dispose(); cp.Dispose(); kk.Dispose(); d2.Dispose(); d0.Dispose(); bz.Dispose(); dur.Dispose(); if (vu.IsCreated) vu.Dispose(); vuPret = false; sy.Dispose(); sy1.Dispose(); sA.Dispose(); sU.Dispose(); sX1.Dispose(); sX2.Dispose(); touche.Dispose(); corps.Dispose(); contacts.Dispose(); boites.Dispose(); candidats.Dispose(); paires.Dispose(); coins.Dispose(); phi.Dispose();
        for (int l = 0; l < 3; l++) { mp[l].Dispose(); mn[l].Dispose(); mt[l].Dispose(); DestroyImmediate(peaux[l]); }
        if (sonde) DestroyImmediate(sonde.gameObject);
    }
}
