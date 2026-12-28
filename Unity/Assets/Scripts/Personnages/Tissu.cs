using System;
using System.Linq;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Jobs;

/// Un pas d'image du tissu, pour tout un personnage : le corps bouge, les points suivent par leur fil, leur inertie et leurs appuis.
[BurstCompile(CompileSynchronously = true, DisableSafetyChecks = true, FloatMode = FloatMode.Fast)]
public struct PasTissu : IJob
{
    public struct Info { public int deb, R, K, c0, nc; public float jeu, tenue; }
    public struct Env { public float3 o0, o1; public quaternion q0, q1; public float bas, haut; public float3 o; public quaternion q, inv; }
    public const int H = Personnage.Enveloppe.H, A = Personnage.Enveloppe.A; const float MARGE = .004f; const int TOURS = 8;
    public NativeArray<float3> x, v, but, der, lieu, doux; public NativeArray<quaternion> tour; public NativeArray<Env> env; public NativeArray<float> mesure; // écart, fond, étirement, et le nœud le plus étiré
    [ReadOnly] public NativeArray<float> haut, cote, b1, b2, rayon; [ReadOnly] public NativeArray<Info> infos; [ReadOnly] public NativeArray<int> contacts; [ReadOnly] public NativeArray<float4> poids; [ReadOnly] public NativeArray<int4> osi; [ReadOnly] public NativeArray<float3> attache; [ReadOnly] public NativeArray<float4x4> mats; [ReadOnly] public NativeArray<quaternion> repere; public float dt; public bool caler, releve;

    float Profondeur(int k, float3 p, float marge, out float3 so)
    {
        so = default; var e = env[k]; p -= e.o; if (math.lengthsq(p) > (e.haut + .45f) * (e.haut + .45f)) return 0; var d = math.rotate(e.inv, p); float L = e.haut - e.bas, y = (d.y - e.bas) / L, f = .035f / L; if (y <= -f || y >= 1 + f) return 0; float l = math.length(d.xz); if (l > .4f) return 0;
        float h = math.saturate(y) * (H - 1), a = math.frac(math.atan2(d.x, d.z) / (2 * math.PI)) * A; int h0 = math.min((int)h, H - 2), a0 = (int)a % A, a1 = (a0 + 1) % A, b = k * H * A; h -= h0; a = math.frac(a); float R = math.lerp(math.lerp(rayon[b + h0 * A + a0], rayon[b + h0 * A + a1], a), math.lerp(rayon[b + (h0 + 1) * A + a0], rayon[b + (h0 + 1) * A + a1], a), h);
        float bord = math.saturate(math.min(y + f, 1 + f - y) / f), t = (R + marge) * bord - l; if (t <= 0) return 0; so = math.rotate(e.q, new float3(d.x, 0, d.z) / math.max(l, 1e-4f)); return t;
    }
    /// Un fil : raide quand on l'étire, souple quand on le tasse (c'est ce qui fait les plis).
    void Lien(int a, int b, float l, float tend, float tasse, float wa, float wb) { var d = x[b] - x[a]; float m = math.length(d); if (m < 1e-6f) return; d *= (m - l) / m * (m > l ? tend : tasse); x[a] += d * wa; x[b] -= d * wb; }
    /// Tout près de la couture, le tissu suit la peau elle-même : l'enveloppe, plus grossière, ne prend la main qu'au troisième rang.
    static float Part(in Info g, int i) => math.saturate(((i - g.deb) / g.K - (g.R > 5 ? 1 : 0)) / 2f) /* une manche courte n'a que quatre rangs : elle s'appuie plus tôt */;
    void Contact(in Info g, int i, float3 p0, float frotte)
    {
        float part = Part(g, i); if (part <= 0) return;
        for (int c = 0; c < g.nc; c++) { float h = Profondeur(contacts[g.c0 + c], x[i], MARGE, out var so) * part; if (h <= 0) continue; var p = x[i] + so * math.min(h, .012f); /* il ressort sans bond */ var gl = p - p0; gl -= so * math.dot(gl, so); x[i] = p - gl * frotte; }
    }
    public static quaternion Repere(NativeArray<float3> x, int deb, int R, int K, int r, int c)
    {
        int i = deb + r * K + c; var bas = (r < R - 1 ? x[i + K] : x[i]) - (r > 0 ? x[i - K] : x[i]); var t = x[deb + r * K + (c + 1) % K] - x[deb + r * K + (c + K - 1) % K]; return quaternion.LookRotationSafe(math.normalizesafe(math.cross(bas, t), new float3(0, 0, 1)), math.normalizesafe(-bas, new float3(0, 1, 0)));
    }
    public void Execute()
    {
        int n = x.Length; for (int i = 0; i < n; i++) { float3 p = 0; for (int k = 0; k < 4; k++) if (poids[i][k] > 0) p += poids[i][k] * math.transform(mats[osi[i][k]], attache[i * 4 + k]); but[i] = p; }
        if (caler) { for (int i = 0; i < n; i++) { x[i] = der[i] = but[i]; v[i] = 0; doux[i] = 0; } }
        else
        {
            int pas = math.clamp((int)math.ceil(dt * 110), 1, 6); float h = math.min(dt, .05f) / pas; var av = new NativeArray<float3>(n, Allocator.Temp); var but1 = new NativeArray<float3>(n, Allocator.Temp);
            for (int s = 1; s <= pas; s++)
            {
                float f = s / (float)pas; for (int k = 0; k < env.Length; k++) { var e = env[k]; e.o = math.lerp(e.o0, e.o1, f); e.q = math.slerp(e.q0, e.q1, f); e.inv = math.inverse(e.q); env[k] = e; } float frein = math.exp(-9 * h);
                for (int gi = 0; gi < infos.Length; gi++)
                {
                    var g = infos[gi]; int K = g.K, a0 = g.deb, a1 = g.deb + g.R * K; float tire = 1 - math.exp(-g.tenue * h);
                    for (int i = a0; i < a1; i++) { var b = but1[i] = math.lerp(der[i], but[i], f); av[i] = x[i]; if (i < a0 + K) { x[i] = b; continue; } var w = v[i] * frein; float m = math.length(w); if (m > 4) w *= 4 / m; x[i] += w * h + (b - x[i]) * tire; }
                    for (int t = 0; t < TOURS; t++)
                    {
                        for (int r = 1; r < g.R; r++) for (int c = 0; c < K; c++) { int i = a0 + r * K + c, d = a0 + r * K + (c + 1) % K; float w = r == 1 ? 0 : .5f; Lien(i, d, cote[i], 1, .35f, .5f, .5f); Lien(i - K, i, haut[i], 1, .6f, w, 1 - w); Lien(d - K, i, b1[i], .35f, .12f, w, 1 - w); Lien(i - K, d, b2[i], .35f, .12f, w, 1 - w); }
                        for (int i = a0 + K; i < a1; i++) { float libre = .02f + g.jeu * math.pow(((i - a0) / K) / (float)(g.R - 1), 1.3f); var e = x[i] - but1[i]; float m = math.length(e); if (m > libre) x[i] = but1[i] + e * (libre / m); if (t % 3 == 1) Contact(g, i, av[i], .15f); }
                    }
                    // le fil ne s'allonge pas : on redescend chaque colonne depuis la couture, sans jamais entrer dans le corps
                    for (int t = 0; t < 5; t++) for (int i = a0 + K; i < a1; i++) { float w = i < a0 + 2 * K || t == 4 ? 0 : .5f; Lien(i - K, i, haut[i] * 1.01f, 1, 0, w, 1 - w); if (t > 1) Contact(g, i, av[i], 0); }
                    for (int i = a0 + K; i < a1; i++) Lien(i - K, i, haut[i] * 1.15f, 1, 0, 0, 1);
                    for (int i = a0; i < a1; i++) v[i] = (x[i] - av[i]) / h;
                }
            }
            for (int i = 0; i < n; i++) der[i] = but[i];
        }
        for (int gi = 0; gi < infos.Length; gi++) { var g = infos[gi]; for (int r = 0; r < g.R; r++) for (int c = 0; c < g.K; c++) { int i = g.deb + r * g.K + c; lieu[i] = x[i]; } }
        if (!caler) { float s = 1 - math.exp(-dt / .06f); for (int gi = 0; gi < infos.Length; gi++) { var g = infos[gi]; for (int i = g.deb; i < g.deb + g.R * g.K; i++) { doux[i] += (x[i] - but[i] - doux[i]) * s; var p = but[i] + doux[i]; if (Part(g, i) >= 1) for (int c = 0; c < g.nc; c++) { float e = Profondeur(contacts[g.c0 + c], p, -.0003f, out var so); if (e > 0) p += so * e; } lieu[i] = p; } } } // l'étoffe a de l'épaisseur : pas de frisson d'un millimètre
        for (int gi = 0; gi < infos.Length; gi++) { var g = infos[gi]; for (int r = 0; r < g.R; r++) for (int c = 0; c < g.K; c++) { int i = g.deb + r * g.K + c; tour[i] = math.mul(Repere(lieu, g.deb, g.R, g.K, r, c), repere[i]); } }
        if (releve && !caler) for (int gi = 0; gi < infos.Length; gi++) { var g = infos[gi]; for (int i = g.deb + g.K; i < g.deb + g.R * g.K; i++) { mesure[0] = math.max(mesure[0], math.distance(x[i], but[i])); float e = math.distance(x[i], x[i - g.K]) / haut[i] - 1; if (e > mesure[2]) { mesure[2] = e; mesure[3] = i; } if (Part(g, i) >= 1) for (int c = 0; c < g.nc; c++) { float q = Profondeur(contacts[g.c0 + c], lieu[i], 0, out _); if (q > mesure[1]) { mesure[1] = q; mesure[4] = i; mesure[5] = contacts[g.c0 + c]; } } } }
    }
}
[BurstCompile] public struct PoserTissu : IJobParallelForTransform { [ReadOnly] public NativeArray<float3> lieu; [ReadOnly] public NativeArray<quaternion> tour; public void Execute(int i, TransformAccess t) => t.SetPositionAndRotation(lieu[i], tour[i]); }

/// Le tissu des habits : une grille de points par pan de chemise, manche et jambe de pantalon. Chaque point a son inertie, tient à ses voisins par le fil,
/// et s'appuie sur le corps. Les os du maillage suivent la grille. Calcul hors du fil principal, même mouvement à 30 comme à 144 images par seconde.
[DefaultExecutionOrder(50)]
public class Tissu : MonoBehaviour
{
    [Serializable] public class Grille
    {
        public string nom; public int rangs, cols; public Transform[] noeuds; public Transform[] os; public float[] poids; public Vector3[] attache; // quatre os du corps par nœud, et la place du nœud vue de chacun
        public int[] contacts; public float jeu = .05f, tenue = 3; // jeu : écart permis en bas de grille, en mètres ; tenue : rappel vers la forme cousue, par seconde
    }
    [Serializable] public class Pose { public Vector3[] p; public Quaternion[] q; } public Pose[] rot0 = Array.Empty<Pose>(); // la forme cousue, relevée à l'import, vue du personnage
    public Grille[] grilles = Array.Empty<Grille>(); public Personnage.Enveloppe[] corps = Array.Empty<Personnage.Enveloppe>(); public Renderer[] vus = Array.Empty<Renderer>();
    PasTissu j; TransformAccessArray acces; JobHandle fil; Transform[] os; bool pret, calme = true; Camera oeil; [NonSerialized] public bool releve, toujours; // essai : mesures
    public int Nombre => j.x.Length; public Vector3 Lieu(int i) { fil.Complete(); return j.lieu[i]; } public Vector3 But(int i) { fil.Complete(); return j.but[i]; } public Vector3 Ecart(int i) { fil.Complete(); return j.x[i] - j.but[i]; } public (float ecart, float fond, float etire, string ou) Mesures { get { fil.Complete(); return (j.mesure[0], j.mesure[1], j.mesure[2], Nom((int)j.mesure[3]) + (j.mesure[1] > .001f ? $" ; dedans : {Nom((int)j.mesure[4])} dans {corps[(int)j.mesure[5]].os.name}" : "")); } }
    public string Nom(int i) { int k = 0; while (k < j.infos.Length - 1 && i >= j.infos[k + 1].deb) k++; i -= j.infos[k].deb; return $"{grilles[k].nom} rang {i / grilles[k].cols} colonne {i % grilles[k].cols}"; }
    public void Effacer() { fil.Complete(); for (int i = 0; i < 6; i++) j.mesure[i] = 0; }

    public void Preparer()
    {
        if (pret) return; pret = true; const Allocator P = Allocator.Persistent; int n = grilles.Sum(g => g.rangs * g.cols), nc = grilles.Sum(g => g.contacts.Length); os = grilles.SelectMany(g => g.os).Distinct().ToArray(); var rang = os.Select((t, i) => (t, i)).ToDictionary(o => o.t, o => o.i);
        j = new PasTissu { x = new(n, P), v = new(n, P), but = new(n, P), der = new(n, P), lieu = new(n, P), tour = new(n, P), env = new(corps.Length, P), mesure = new(6, P), doux = new(n, P), haut = new(n, P), cote = new(n, P), b1 = new(n, P), b2 = new(n, P), rayon = new(corps.SelectMany(e => e.r).ToArray(), P), infos = new(grilles.Length, P), contacts = new(grilles.SelectMany(g => g.contacts).ToArray(), P), poids = new(n, P), osi = new(n, P), attache = new(n * 4, P), mats = new(os.Length, P), repere = new(n, P) };
        int d0 = 0, c0 = 0; for (int gi = 0; gi < grilles.Length; gi++)
        {
            var g = grilles[gi]; int K = g.cols, m = g.rangs * K; j.infos[gi] = new() { deb = d0, R = g.rangs, K = K, c0 = c0, nc = g.contacts.Length, jeu = g.jeu, tenue = g.tenue }; c0 += g.contacts.Length; for (int i = 0; i < m; i++) { j.lieu[d0 + i] = rot0[gi].p[i]; float4 w = 0; int4 o = 0; for (int k = 0; k < 4; k++) { w[k] = g.poids[i * 4 + k]; o[k] = rang[g.os[i * 4 + k]]; j.attache[(d0 + i) * 4 + k] = g.attache[i * 4 + k]; } j.poids[d0 + i] = w; j.osi[d0 + i] = o; } var l = j.lieu;
            for (int r = 0; r < g.rangs; r++) for (int c = 0; c < K; c++) { int i = d0 + r * K + c, d = d0 + r * K + (c + 1) % K; j.cote[i] = math.distance(l[i], l[d]); if (r > 0) { j.haut[i] = math.distance(l[i], l[i - K]); j.b1[i] = math.distance(l[i], l[d - K]); j.b2[i] = math.distance(l[d], l[i - K]); } j.repere[i] = math.mul(math.inverse(PasTissu.Repere(l, d0, g.rangs, K, r, c)), (quaternion)rot0[gi].q[i - d0]); } d0 += m;
        }
        acces = new TransformAccessArray(grilles.SelectMany(g => g.noeuds).ToArray()); for (int k = 0; k < corps.Length; k++) j.env[k] = new() { bas = corps[k].bas, haut = corps[k].haut };
    }
    void OnDestroy() => Liberer();
    public void Liberer() { if (!pret) return; pret = false; fil.Complete(); acces.Dispose(); j.x.Dispose(); j.v.Dispose(); j.but.Dispose(); j.der.Dispose(); j.lieu.Dispose(); j.doux.Dispose(); j.tour.Dispose(); j.env.Dispose(); j.mesure.Dispose(); j.haut.Dispose(); j.cote.Dispose(); j.b1.Dispose(); j.b2.Dispose(); j.rayon.Dispose(); j.infos.Dispose(); j.contacts.Dispose(); j.poids.Dispose(); j.osi.Dispose(); j.attache.Dispose(); j.mats.Dispose(); j.repere.Dispose(); }
    /// Après un déplacement d'un bloc : le tissu repart de sa forme cousue, sans élan.
    public void Remettre() => calme = true;
    bool Vu() { if (toujours || vus.Length == 0) return true; foreach (var r in vus) if (r && r.isVisible) return true; return false; }
    bool Proche() { if (toujours) return true; if (!oeil) oeil = Camera.main; return !oeil || (oeil.transform.position - transform.position).sqrMagnitude < 144; }
    void LateUpdate() => Avancer(Time.deltaTime);
    Vector3 place;
    public void Avancer(float dt)
    {
        if (dt <= 0) return; if (!Vu()) { calme = true; return; } if (!pret) Preparer(); fil.Complete(); bool proche = Proche(); if ((transform.position - place).sqrMagnitude > .09f) calme = true; place = transform.position; // déplacé d'un bloc
        for (int i = 0; i < os.Length; i++) j.mats[i] = os[i].localToWorldMatrix; for (int k = 0; k < corps.Length; k++) { var c = corps[k]; var e = j.env[k]; float3 o = c.os.TransformPoint(c.c); quaternion q = c.os.rotation * c.q; e.o0 = calme ? o : e.o1; e.q0 = calme ? q : e.q1; e.o1 = o; e.q1 = q; j.env[k] = e; }
        j.dt = dt; j.caler = calme || !proche; j.releve = releve; calme = !proche; fil = new PoserTissu { lieu = j.lieu, tour = j.tour }.Schedule(acces, j.Schedule()); JobHandle.ScheduleBatchedJobs();
    }
    void OnDisable() { if (pret) fil.Complete(); calme = true; }
}
