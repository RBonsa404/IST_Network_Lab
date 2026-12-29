using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

/// Le plan de l'étage, relevé tout seul d'après les murs et les meubles de la scène. Il sert à la mini-carte et aux chemins que prennent le Mentor et le trait du guide.
public class Plan : MonoBehaviour
{
    public const float C = .1f; const float Large = .24f; /* corps d'une personne : hypothèse */ public static Plan A { get; private set; }
    public class Etage { public int n, l, h; public float sol; public Rect r; public byte[] cases; /* 0 libre, 1 meuble, 2 mur */ public byte[] gene; /* 0 large, 1 serré, 2 fermé */ public Texture2D image; public bool pret; }
    Rect r; float hauteur; readonly Dictionary<int, Etage> etages = new(); bool releve; readonly Collider[] vus = new Collider[24]; readonly Dictionary<Collider, bool> compte = new();
    public Transform joueur;

    public static Plan Creer(Rect r, Transform joueur, float hauteur = 3.6f) { if (A) return A; var o = new GameObject("Plan"); A = o.AddComponent<Plan>(); A.r = r; A.hauteur = hauteur; A.joueur = joueur; return A; }
    void OnDestroy() { if (A == this) A = null; foreach (var e in etages.Values) if (e.image) Destroy(e.image); }
    public int Niveau(float y) => Mathf.RoundToInt((y - .1f) / hauteur);
    public Etage Ici => joueur && etages.TryGetValue(Niveau(joueur.position.y), out var e) && e.pret ? e : null;
    void Update() { if (releve || !joueur || Time.timeSinceLevelLoad < 1.2f) return; int n = Niveau(joueur.position.y); if (Mathf.Abs(joueur.position.y - n * hauteur) < .4f && !etages.ContainsKey(n)) StartCoroutine(Relever(n)); }

    /// Ce qui bouge ne compte pas : gens, portes, cordons.
    bool Compte(Collider c) { if (compte.TryGetValue(c, out bool v)) return v; return compte[c] = !(c.GetComponentInParent<Personnage>() || c.GetComponentInParent<Joueur>() || c.GetComponentInParent<PorteBattante>() || c.GetComponentInParent<PorteCoffret>() || c.GetComponentInParent<CableSouple>() || c.GetComponentInParent<Technicien>() && c.isTrigger); }
    bool Plein(Vector3 p, Vector3 demi) { if (!Physics.CheckBox(p, demi, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) return false; int k = Physics.OverlapBoxNonAlloc(p, demi, vus, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore); for (int i = 0; i < k; i++) if (Compte(vus[i])) return true; return false; }
    IEnumerator Relever(int n)
    {
        releve = true; int l = Mathf.CeilToInt(r.width / C), h = Mathf.CeilToInt(r.height / C); var e = new Etage { n = n, l = l, h = h, sol = n * hauteur, r = new Rect(r.x, r.y, l * C, h * C), cases = new byte[l * h], gene = new byte[l * h] }; etages[n] = e; var m = System.Diagnostics.Stopwatch.StartNew(); Vector3 d = new(C / 2, .3f, C / 2);
        for (int y = 0; y < h; y++) for (int x = 0; x < l; x++)
        {
            var p = new Vector3(r.x + (x + .5f) * C, e.sol + 1.6f, r.y + (y + .5f) * C); bool haut = Plein(p, d); p.y = e.sol + .6f; bool bas = Plein(p, new(C / 2, .42f, C / 2)); e.cases[y * l + x] = (byte)(haut && bas ? 2 : haut || bas ? 1 : 0);
            if (m.Elapsed.TotalMilliseconds > .8) { yield return null; m.Restart(); }
        }
        var t = Task.Run(() => Elargir(e)); while (!t.IsCompleted) yield return null;
        var px = new Color32[l * h]; for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, e.cases[i] switch { 2 => 225, 1 => 70, _ => 0 }); for (int x = 0; x < l; x++) px[x] = px[(h - 1) * l + x] = default; for (int y = 0; y < h; y++) px[y * l] = px[y * l + l - 1] = default;
        e.image = new Texture2D(l, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave }; e.image.SetPixels32(px); e.image.Apply(true, true); e.pret = true; releve = false;
    }
    static void Elargir(Etage e)
    {
        int R = 5; float dur = Large / C, mou = .45f / C; for (int y = 0; y < e.h; y++) for (int x = 0; x < e.l; x++)
        {
            if (e.cases[y * e.l + x] == 0) continue; for (int j = -R; j <= R; j++) for (int i = -R; i <= R; i++) { int a = x + i, b = y + j; if (a < 0 || b < 0 || a >= e.l || b >= e.h) continue; float d = Mathf.Sqrt(i * i + j * j); int k = b * e.l + a; if (d <= dur) e.gene[k] = 2; else if (d <= mou && e.gene[k] == 0) e.gene[k] = 1; }
        }
    }

    // ------------------------------------------------------------------ chemins
    public Etage Pour(float y) => etages.TryGetValue(Niveau(y), out var e) && e.pret ? e : null;
    /// Le chemin à pied entre deux points du même étage, coins arrondis au plus court. Rien si le plan n'est pas prêt ou si tout est fermé.
    public Task<List<Vector3>> Chemin(Vector3 a, Vector3 b) { var e = Pour(a.y); return e == null || Niveau(b.y) != e.n ? Task.FromResult<List<Vector3>>(null) : Task.Run(() => Chercher(e, a, b)); }
    static int Case(Etage e, Vector3 p) { int x = Mathf.Clamp(Mathf.FloorToInt((p.x - e.r.x) / C), 0, e.l - 1), y = Mathf.Clamp(Mathf.FloorToInt((p.z - e.r.y) / C), 0, e.h - 1); return y * e.l + x; }
    static Vector3 Point(Etage e, int k) => new(e.r.x + (k % e.l + .5f) * C, e.sol, e.r.y + (k / e.l + .5f) * C);
    /// La case libre la plus proche.
    static int Libre(Etage e, int k, int max = 14) { if (e.gene[k] < 2) return k; int x0 = k % e.l, y0 = k / e.l, mieux = -1; float md = 1e9f; for (int j = -max; j <= max; j++) for (int i = -max; i <= max; i++) { int x = x0 + i, y = y0 + j; if (x < 0 || y < 0 || x >= e.l || y >= e.h) continue; int q = y * e.l + x; float d = i * i + j * j; if (e.gene[q] < 2 && d < md) { md = d; mieux = q; } } return mieux; }
    public bool EstLibre(Vector3 p) { var e = Pour(p.y); return e != null && e.gene[Case(e, p)] < 2; }
    static List<Vector3> Chercher(Etage e, Vector3 a, Vector3 b)
    {
        int de = Libre(e, Case(e, a)), vers = Libre(e, Case(e, b)); if (de < 0 || vers < 0) return null; int N = e.l * e.h; var g = new float[N]; Array.Fill(g, float.MaxValue); var pere = new int[N]; var clos = new bool[N]; var tas = new List<(float f, int k)>(4096); int vx = vers % e.l, vy = vers / e.l;
        float H(int k) { int dx = Math.Abs(k % e.l - vx), dy = Math.Abs(k / e.l - vy); return Math.Max(dx, dy) + .414f * Math.Min(dx, dy); }
        void Mettre(float f, int k) { tas.Add((f, k)); int i = tas.Count - 1; while (i > 0) { int p = (i - 1) / 2; if (tas[p].f <= tas[i].f) break; (tas[p], tas[i]) = (tas[i], tas[p]); i = p; } }
        int Tirer() { int k = tas[0].k; tas[0] = tas[^1]; tas.RemoveAt(tas.Count - 1); int i = 0; while (true) { int c = 2 * i + 1; if (c >= tas.Count) break; if (c + 1 < tas.Count && tas[c + 1].f < tas[c].f) c++; if (tas[i].f <= tas[c].f) break; (tas[c], tas[i]) = (tas[i], tas[c]); i = c; } return k; }
        g[de] = 0; pere[de] = -1; Mettre(H(de), de); bool trouve = false;
        { int c0 = Case(e, a), x0 = c0 % e.l, y0 = c0 / e.l; for (int j = -4; j <= 4; j++) for (int i = -4; i <= 4; i++) { int u = x0 + i, v = y0 + j, d2 = i * i + j * j; if (d2 > 16 || u < 0 || v < 0 || u >= e.l || v >= e.h) continue; int q = v * e.l + u; if (e.gene[q] == 2 || q == de) continue; float c = 3 * Mathf.Sqrt(d2); if (c < g[q]) { g[q] = c; pere[q] = -1; Mettre(c + H(q), q); } } } // au ras d'un meuble, la case la plus proche peut être une poche fermée : on part aussi des autres, à moins de 40 cm
        while (tas.Count > 0)
        {
            int k = Tirer(); if (clos[k]) continue; clos[k] = true; if (k == vers) { trouve = true; break; } int x = k % e.l, y = k / e.l;
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { if (i == 0 && j == 0) continue; int u = x + i, v = y + j; if (u < 0 || v < 0 || u >= e.l || v >= e.h) continue; int q = v * e.l + u; if (clos[q] || e.gene[q] == 2 || e.gene[y * e.l + u] == 2 || e.gene[v * e.l + x] == 2) continue; float c = g[k] + (i != 0 && j != 0 ? 1.414f : 1) * (e.gene[q] == 1 ? 1.8f : 1); if (c < g[q]) { g[q] = c; pere[q] = k; Mettre(c + H(q), q); } }
        }
        if (!trouve) return null; var l = new List<int>(); for (int k = vers; k >= 0; k = pere[k]) l.Add(k); l.Reverse(); var s = new List<Vector3> { Point(e, l[0]) }; int ici = 0; while (ici < l.Count - 1) { int loin = ici + 1; for (int t = Math.Min(l.Count - 1, ici + 220); t > ici + 1; t -= 2) if (Vue(e, l[ici], l[t])) { loin = t; break; } ici = loin; s.Add(Point(e, l[ici])); } return s;
    }
    static bool Vue(Etage e, int a, int b) { float x0 = a % e.l, y0 = a / e.l, x1 = b % e.l, y1 = b / e.l; int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 2) + 1; int serre = 0; for (int i = 0; i <= n; i++) { float t = i / (float)n; int k = Mathf.RoundToInt(y0 + (y1 - y0) * t) * e.l + Mathf.RoundToInt(x0 + (x1 - x0) * t); if (e.gene[k] == 2) return false; if (e.gene[k] == 1 && ++serre > n / 3 + 4) return false; } return true; }
}
