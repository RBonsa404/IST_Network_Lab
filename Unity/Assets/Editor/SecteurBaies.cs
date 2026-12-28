using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Alimentation des baies : chaque appareil a son cordon, du connecteur arrière jusqu'à l'onduleur, au bandeau ou au bandeau vertical. Un maillage par type de baie, sans calcul en jeu.
/// Bandeau vertical : APC AP8853, 1791 x 56 x 44 mm, 36 C13 et 6 C19 (fiche du constructeur). Longueurs, passages et liens : hypothèses.
public static partial class ImportCordon
{
    const string SB = "Assets/Equipements/39-Secteur-baies/"; const float RC = .0036f;

    class Pelote
    {
        public readonly Dictionary<Material, List<CombineInstance>>[] niv = { new(), new() }; public readonly List<(string n, List<Vector3> l, float r)> traces = new(); public int fin; readonly List<Material> mats = new();
        /// Écarte les cordons qui se touchent : chaque déplacement est étalé le long du fil, les bouts ne bougent pas.
        public void Ecarter()
        {
            var b = traces.Select(t => t.l.ToArray()).ToArray(); var d = b.Select(x => new Vector3[x.Length]).ToArray(); float Poids(int t, int i) => Mathf.Clamp01((Mathf.Min(i, b[t].Length - 1 - i) - 1) / 6f);
            for (int e = 0; e < 160; e++)
            {
                bool touche = false; for (int i = 0; i < b.Length; i++) for (int j = i + 1; j < b.Length; j++) { float mini = traces[i].r + traces[j].r + .0009f; for (int x = 0; x < b[i].Length; x++) { var px = traces[i].l[x]; for (int y = 0; y < b[j].Length; y++) { var u = px - traces[j].l[y]; float q = u.sqrMagnitude; if (q > mini * mini) continue; float w1 = Poids(i, x), w2 = Poids(j, y); if (w1 + w2 < .01f) continue; q = Mathf.Sqrt(q); u = q < 1e-5f ? Vector3.up : u / q; float m = (mini - q) * .6f / (w1 + w2); d[i][x] += u * (m * w1); d[j][y] -= u * (m * w2); touche = true; } } }
                if (!touche) break;
                for (int t = 0; t < b.Length; t++) for (int r = 0; r < 2; r++) { var c = (Vector3[])d[t].Clone(); for (int i = 0; i < c.Length; i++) d[t][i] = (c[Mathf.Max(i - 1, 0)] * .25f + c[i] * .5f + c[Mathf.Min(i + 1, c.Length - 1)] * .25f) * (Poids(t, i) > 0 ? 1 : 0); }
                for (int t = 0; t < b.Length; t++) for (int i = 0; i < b[t].Length; i++) traces[t].l[i] = b[t][i] + d[t][i];
            }
            for (int t = 0; t < b.Length; t++) { var (n, l, r) = traces[t]; Mettre(0, mats[t], Tuyau(l, r, fin == 0 ? 8 : 6, fin == 0 ? .016f : .020f), 0, Matrix4x4.identity); Mettre(1, mats[t], Tuyau(l, r, 4, .05f), 0, Matrix4x4.identity); }
        }
        public void Mettre(int k, Material m, Mesh me, int sub, Matrix4x4 x) { if (!niv[k].TryGetValue(m, out var l)) niv[k][m] = l = new(); l.Add(new CombineInstance { mesh = me, subMeshIndex = sub, transform = x }); }
        public void Pose(string pre, Vector3 p, Quaternion q) { var o = Pre(pre); var inv = o.transform.worldToLocalMatrix; foreach (var r in o.GetComponentsInChildren<MeshRenderer>(true)) for (int k = 0; k < 2; k++) if (r.name.EndsWith("LOD" + (k == 0 ? fin : 2))) { var me = r.GetComponent<MeshFilter>().sharedMesh; for (int s = 0; s < me.subMeshCount; s++) Mettre(k, r.sharedMaterials[Mathf.Min(s, r.sharedMaterials.Length - 1)], me, s, Matrix4x4.TRS(p, q, Vector3.one) * inv * r.transform.localToWorldMatrix); } }
        public void Bloc(Material m, Vector3 c, Vector3 t, bool loin = true) { var me = BlocMail(); for (int k = 0; k < (loin ? 2 : 1); k++) Mettre(k, m, me, 0, Matrix4x4.TRS(c, Quaternion.identity, t)); }
        public void Fil(string n, Material m, List<Vector3> l, float r) { traces.Add((n, l, r)); mats.Add(m); }
    }
    static Mesh blocM; static Mesh BlocMail() { if (blocM) return blocM; var g = GameObject.CreatePrimitive(PrimitiveType.Cube); blocM = g.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(g); return blocM; }
    /// Tube suivant une courbe, repère transporté sans torsion.
    static Mesh Tuyau(List<Vector3> l, float r, int n, float pas)
    {
        var q = new List<Vector3> { l[0] }; float a = 0; for (int i = 1; i < l.Count; i++) { a += (l[i] - l[i - 1]).magnitude; if (a >= pas || i == l.Count - 1) { q.Add(l[i]); a = 0; } }
        var v = new List<Vector3>(); var no = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); Vector3 d = (q[1] - q[0]).normalized, u = Vector3.Cross(d, Mathf.Abs(d.y) < .9f ? Vector3.up : Vector3.right).normalized; float s = 0;
        for (int i = 0; i < q.Count; i++)
        {
            var e = (q[Mathf.Min(i + 1, q.Count - 1)] - q[Mathf.Max(i - 1, 0)]).normalized; u = (Quaternion.FromToRotation(d, e) * u).normalized; u = (u - e * Vector3.Dot(u, e)).normalized; d = e; var w = Vector3.Cross(d, u); if (i > 0) s += (q[i] - q[i - 1]).magnitude;
            for (int k = 0; k <= n; k++) { float g = 2 * Mathf.PI * k / n; var x = u * Mathf.Cos(g) + w * Mathf.Sin(g); v.Add(q[i] + x * r); no.Add(x); uv.Add(new(k / (float)n * .02f, s)); }
            if (i > 0) for (int k = 0; k < n; k++) { int b = (i - 1) * (n + 1) + k, c = i * (n + 1) + k; t.AddRange(new[] { b, b + 1, c, c, b + 1, c + 1 }); }
        }
        var m = new Mesh { name = "Fil" }; m.SetVertices(v); m.SetNormals(no); m.SetUVs(0, uv); m.SetTriangles(t, 0); if (Vector3.Dot(Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]), no[t[0]]) < 0) { t.Reverse(); m.SetTriangles(t, 0); } m.RecalculateTangents(); return m;
    }
    static Material MatS(string n, Color c, float lisse, float nits = 0) { string p = SB + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, p); } m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", lisse); if (nits > 0) m.SetColor("_EmissiveColor", c * nits); m.enableInstancing = true; HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m; }

    /// Cordons d'une baie garnie. Le bandeau passe à l'arrière, prises vers la porte arrière, comme on le monte derrière des appareils à prise arrière.
    static GameObject CordonsBaie(Transform baie, int sens, float chemin, string cle)
    {
        string pf = SB + "Cordons_" + cle + ".prefab"; var gn = AssetDatabase.LoadAssetAtPath<Material>(EQ + "14-Courant-et-cordons/Materiaux/Gaine_noire.mat"); var lien = MatS("Lien", new(.02f, .02f, .022f), .2f); var P = new Pelote();
        Vector3 L(Transform t, Vector3 mm) => baie.InverseTransformPoint(t.TransformPoint(mm * .001f)); Transform[] De(string n) => baie.Cast<Transform>().Where(t => t.name.Contains(n)).OrderByDescending(t => t.localPosition.y).ToArray();
        var bp = De("Bandeau").First(); var on = De("Onduleur").FirstOrDefault(); var sv = De("Serveur"); P.fin = sv.Length > 0 ? 1 : 0; var app = new List<(string n, string con, Vector3 nez)>();
        foreach (var t in De("Switch")) app.Add((t.name, "IEC_C15", baie.InverseTransformPoint(t.GetComponentsInChildren<Transform>().First(x => x.name == "C16").position)));
        foreach (var t in De("Routeur")) app.Add((t.name, "IEC_C13", L(t, new(175.467f, 24.82f, -433.15f + 17))));
        const string CC = "14-Courant-et-cordons/"; var av = Quaternion.identity; Vector3 ar = Vector3.back; float An(string c) => c == "IEC_C15" ? .0515f : .079f; List<Vector3> Cb(params Vector3[] q) => Courbe(q); Vector3 v(float x, float y, float z) => new(x, y, z);
        var feu = De("Pare_feu").FirstOrDefault(); if (feu && on)
        {   // bloc d'alimentation externe du pare-feu, posé à côté de lui
            float y = feu.localPosition.y; var b = v(.165f, y + .016f, .22f); P.Bloc(lien, b, v(.062f, .032f, .13f)); var f = L(feu, new(83, 17, 0)); P.Bloc(lien, f + v(0, 0, .009f), v(.0105f, .0125f, .020f)); P.Fil("bloc", gn, Cb(f + v(0, 0, .018f), f + v(.004f, -.002f, .034f), f + v(.040f, -.010f, .036f), v(.140f, y + .003f, .405f), v(.158f, y + .003f, .34f), v(.165f, y + .012f, .300f), v(.165f, y + .016f, .284f)), .0022f); app.Add(("Bloc", "IEC_C13", b + v(0, 0, -.065f + .017f)));
        }
        app = app.OrderBy(a => a.nez.y).ToList(); var pr = bp.GetComponentsInChildren<PriseSecteur>().OrderBy(x => x.name).ToArray(); int prise = 0; float yb = bp.localPosition.y;
        (Vector3 s, Vector3 d) Cee(PriseSecteur p) { var q = Quaternion.Inverse(baie.rotation) * p.transform.rotation; var c = baie.InverseTransformPoint(p.transform.position); P.Pose("07-Bandeau-Legrand-LCS3-646822/Fiche_CEE77", c, q); return (c + q * (v(-34.58f, 0, -39.92f) * .001f), q * v(-.907f, 0, -.42f).normalized); }
        Vector3 Voie(int i, float x, int cote) => v(x + cote * -.0085f * (1 - i % 2), 0, -.330f - .0085f * (i / 2));
        void Liens(float x, int n, float y0, float y1) { if (n == 0) return; float cx = x + (x > 0 ? -1 : 1) * (n > 1 ? .00425f : .0085f), cz = -.330f - .00425f * ((n - 1) / 2), ax = .0062f + (n > 1 ? .00425f : 0), az = .0062f + .00425f * ((n - 1) / 2); for (float y = y0; y < y1; y += .28f) { var l = new List<Vector3>(); for (int k = 0; k <= 16; k++) { float a = 2 * Mathf.PI * k / 16; l.Add(v(cx + ax * Mathf.Cos(a), y, cz + az * Mathf.Sin(a))); } for (int e = -2; e <= 2; e++) P.Mettre(0, lien, Tuyau(l.Select(p => p + Vector3.up * (.0028f * e)).ToList(), .0016f, 5, .001f), 0, Matrix4x4.identity); } }
        for (int i = 0; i < app.Count; i++)
        {
            var (n, con, nez) = app[i]; P.Pose(CC + con, nez, av); var S = nez + ar * An(con); float y = S.y;
            if (on && i < 4)
            {   // onduleur : quatre prises C13, cordon C13-C14
                var o = L(on, new(i < 2 ? 8 : 40, i % 2 == 0 ? 25.4f : 51.4f, -421.7f + 18)); P.Pose(CC + "IEC_C13", o, av); var T = o + ar * .079f; var w = Voie(i, .204f, 1); float yh = Mathf.Max(y - .09f, T.y + .16f), pz = S.z - .055f; bool bloc = n == "Bloc";
                P.Fil(n, gn, bloc ? Cb(S, v(.163f, y - .001f, .035f), v(.142f, y - .016f, -.070f), v(.095f, T.y + .026f, -.128f), T + v(.030f, .006f, -.070f), T + v(.003f, 0, -.030f), T) : Cb(S, S + v(0, -.002f, -.045f), v(Mathf.Lerp(S.x, w.x, .55f), y - .022f, Mathf.Lerp(pz, w.z, .5f)), v(w.x, yh, w.z), v(w.x, Mathf.Lerp(yh, T.y + .16f, .5f), w.z), v(w.x, T.y + .15f, w.z), v(.150f - .012f * i, T.y + .035f + .008f * i, -.235f - .012f * i), T + v(.014f, .009f, -.078f), T + v(.001f, .001f, -.03f), T), RC);
            }
            else
            {
                var (T, d) = Cee(pr[7 - prise]); var w = Voie(prise, .204f, 1); prise++; float yh = y - .10f;
                P.Fil(n, gn, Cb(S, S + v(0, -.002f, -.045f), v(Mathf.Lerp(S.x, w.x, .55f), y - .022f, Mathf.Lerp(S.z - .055f, w.z, .5f)), v(w.x, yh, w.z), v(w.x, Mathf.Lerp(yh, yb + .34f, .5f), w.z), v(w.x, yb + .28f, w.z), v(Mathf.Lerp(w.x, T.x, .30f), yb + .175f + .010f * prise, w.z - .006f), v(Mathf.Lerp(w.x, T.x, .75f), yb + .125f + .010f * prise, -.332f - .004f * prise), v(T.x - .022f, yb + .092f + .004f * prise, -.350f), T + d * .044f + v(.002f, .010f, 0), T + d * .018f, T), RC);
            }
        }
        int nd = on ? Mathf.Min(app.Count(a => a.n != "Bloc"), 4) : 0; if (on) { if (nd > 0) Liens(.204f, nd, on.localPosition.y + .30f, app.Where(a => a.n != "Bloc").Min(a => a.nez.y) - .10f); } else Liens(.204f, prise, yb + .36f, app.Min(a => a.nez.y) - .14f);
        if (on) { var o = L(on, new(77, 47.4f, -422 + 17)); P.Pose(CC + "IEC_C13", o, av); var S = o + ar * .079f; var (T, d) = Cee(pr[0]); P.Fil("onduleur", gn, Cb(S, v(.075f, S.y - .012f, -.085f), v(.045f, yb + .060f, -.140f), v(-.030f, yb + .072f, -.205f), v(-.105f, yb + .112f, -.275f), v(-.165f, yb + .112f, -.326f), T + d * .046f + v(.002f, .012f, .002f), T + d * .018f, T), .0042f); }
        // arrivée du bandeau : par le passage de câbles du toit, dans le chemin de câbles
        float zc = -.22f, ty = chemin; Vector3 dep = baie.InverseTransformPoint(bp.TransformPoint(v(.2125f, .02215f, -.0442f))); List<Vector3> Monte(Vector3 a, Vector3 b, float x, float z, float dec) => Cb(a, b, v(x, b.y + .10f, z), v(x, (b.y + 1.75f) / 2, z), v(x, 1.80f, z), v(Mathf.Lerp(x, dec, .4f), 1.895f, zc + .02f), v(dec, 1.965f, zc), v(dec, 2.03f, zc), v(dec, (2 + ty) / 2, zc), v(dec + sens * .05f, ty - .005f, zc), v(dec + sens * .12f, ty + .018f, zc + .006f), v(dec + sens * .26f, ty + .015f, zc + .006f), v(dec + sens * .34f, ty + .006f, zc + .004f));
        P.Fil("arrivée", gn, Monte(dep, dep + v(.004f, .004f, .04f), -.205f, -.185f, -.068f), .0042f);
        if (sv.Length > 0)
        {
            var no = MatS("Pdu_noir", new(.022f, .022f, .024f), .45f); var cr = MatS("Pdu_creux", new(.004f, .004f, .004f), .3f); var ec = MatS("Pdu_ecran", new(.20f, .42f, .55f), .8f, 120); var gr = MatS("Pdu_gris", new(.16f, .16f, .17f), .4f); const float H = 1.791f, y0 = .055f, fx = .178f, pz = -.392f;
            P.Bloc(no, v(fx + .022f, y0 + H / 2, pz), v(.044f, H, .056f)); foreach (float y in new[] { y0 + .25f, y0 + H - .25f }) P.Bloc(gr, v(fx + .040f, y, pz + .035f), v(.006f, .05f, .018f));
            var pos = new List<float>(); float c = y0 + .045f; void C19() { P.Bloc(gr, v(fx - .0004f, c, pz), v(.0012f, .026f, .033f), false); P.Bloc(cr, v(fx - .0008f, c, pz), v(.0010f, .021f, .028f), false); c += .040f; }
            for (int ba = 0; ba < 2; ba++) { for (int k = 0; k < 18; k++) { pos.Add(c); c += .0355f; if (k % 6 == 5) C19(); } if (ba == 0) { c += .01f; P.Bloc(gr, v(fx - .0005f, c + .035f, pz), v(.0015f, .085f, .046f)); P.Bloc(ec, v(fx - .0013f, c + .045f, pz), v(.0006f, .030f, .034f)); foreach (int s in new[] { -1, 1 }) P.Bloc(no, v(fx - .0015f, c + .012f, pz + s * .010f), v(.002f, .008f, .010f), false); c += .10f; } }
            V("prises du bandeau vertical", pos.Count == 36 && c < y0 + H, $"{pos.Count} C13, haut à {c - y0:F3} m pour {H}"); var libres = new List<float>(pos); foreach (var t in sv.OrderBy(t => t.localPosition.y))
            {
                var nez = L(t, new(144.5f, 22.2f, -534.3f + 18)); P.Pose(CC + "IEC_C13", nez, av); var S = nez + ar * .079f; float y = libres.OrderBy(x => Mathf.Abs(x - S.y)).First(); libres.Remove(y); var o = v(fx + .018f, y, pz); P.Pose(CC + "IEC_C13", o, Quaternion.LookRotation(Vector3.right, Vector3.up)); var T = o + Vector3.left * .079f; float m = (S.y + y) / 2;
                P.Fil(t.name, gn, Cb(S, S + v(-.003f, -.003f, -.045f), v(.095f, m - .020f, -.285f), v(.048f, m - .024f, -.352f), T + v(-.045f, -.006f, .004f), T + v(-.02f, 0, 0), T), .0034f);
            }
            foreach (float y in libres) { P.Bloc(gr, v(fx - .0004f, y, pz), v(.0012f, .022f, .030f), false); P.Bloc(cr, v(fx - .0008f, y, pz), v(.0010f, .0165f, .0245f), false); }
            P.Fil("arrivée 0U", gn, Cb(v(fx + .02f, y0 + H, pz), v(fx + .019f, y0 + H + .030f, pz + .003f), v(.176f, 1.918f, -.355f), v(.120f, 1.945f, -.285f), v(.078f, 1.975f, -.232f), v(.072f, 2.04f, zc), v(.072f, (2 + ty) / 2, zc), v(.072f + sens * .05f, ty - .003f, zc - .01f), v(.072f + sens * .13f, ty + .022f, zc - .012f), v(.072f + sens * .28f, ty + .018f, zc - .012f), v(.072f + sens * .36f, ty + .008f, zc - .010f)), .0065f);
        }
        P.Ecarter();
        // deux cordons ne se traversent pas ; aucun ne sort de la baie, sauf par le toit
        float pire = 9; string ou = ""; for (int i = 0; i < P.traces.Count; i++) for (int j = i + 1; j < P.traces.Count; j++) { var a = P.traces[i]; var b = P.traces[j]; foreach (var x in a.l) if (x.y < 2) foreach (var z in b.l) { float e = (x - z).magnitude - a.r - b.r; if (e < pire) { pire = e; ou = $"{a.n}/{b.n} {x * 1000:F0}"; } } }
        float serre = 9; string os = ""; foreach (var t in P.traces) for (int i = 3; i < t.l.Count - 3; i++) { Vector3 a = t.l[i - 3], b = t.l[i], c2 = t.l[i + 3]; float s = Vector3.Cross(b - a, c2 - a).magnitude, r = s < 1e-9f ? 9 : (b - a).magnitude * (c2 - b).magnitude * (c2 - a).magnitude / (2 * s); if (r / t.r < serre) { serre = r / t.r; os = $"{t.n} {b * 1000:F0}"; } }
        V("cordons " + cle, pire > -.0015f && serre > 5, $"{P.traces.Count} cordons, écart le plus faible {pire * 1000:F1} mm ({ou}), courbure la plus serrée {serre:F1} rayons ({os})");
        var g = new GameObject("Cordons_secteur"); string am = SB + "Cordons_" + cle + ".asset"; AssetDatabase.DeleteAsset(am); var lods = new LOD[2]; bool un = false;
        for (int k = 0; k < 2; k++)
        {
            var subs = new List<CombineInstance>(); var ms = new List<Material>(); foreach (var (m, l) in P.niv[k]) { var me = new Mesh { indexFormat = IndexFormat.UInt32 }; me.CombineMeshes(l.ToArray(), true, true); subs.Add(new CombineInstance { mesh = me, transform = Matrix4x4.identity }); ms.Add(m); }
            var to = new Mesh { name = $"Cordons_{cle}_LOD{k}", indexFormat = IndexFormat.UInt32 }; to.CombineMeshes(subs.ToArray(), false, false); to.RecalculateBounds(); if (!un) { AssetDatabase.CreateAsset(to, am); un = true; } else AssetDatabase.AddObjectToAsset(to, am);
            var o = new GameObject("Cordons_LOD" + k); o.transform.SetParent(g.transform, false); o.AddComponent<MeshFilter>().sharedMesh = to; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = ms.ToArray(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; lods[k] = new LOD(k == 0 ? .42f : .10f, new Renderer[] { r }); Debug.Log($"CORDON {cle} LOD{k} {to.triangles.Length / 3} triangles, {ms.Count} matières");
        }
        var lg = g.AddComponent<LODGroup>(); lg.SetLODs(lods); lg.RecalculateBounds(); var pre = PrefabUtility.SaveAsPrefabAsset(g, pf); Object.DestroyImmediate(g); return pre;
    }

    static readonly Dictionary<string, GameObject> faits = new();
    static void Alimenter(Transform baie, bool labo)
    {
        foreach (var x in baie.Cast<Transform>().Where(x => x.name.StartsWith("Cordons_secteur")).ToArray()) Object.DestroyImmediate(x.gameObject);
        var bp = baie.Cast<Transform>().First(x => x.name.Contains("Bandeau")); bp.localPosition = new(0, bp.localPosition.y, BAIE_AR); bp.localRotation = Quaternion.Euler(0, 180, 0); bp.GetComponent<BandeauPrises>().ferme = true; EditorUtility.SetDirty(bp.GetComponent<BandeauPrises>());
        int sens = baie.right.x > 0 ? -1 : 1; string cle = string.Join("", baie.Cast<Transform>().Where(x => x.name.StartsWith("U") && x.name[1] is >= '0' and <= '9').OrderBy(x => x.name).Select(x => x.name.Substring(1, 2) + x.name[4]))  + (baie.Find("Pare_feu") ? "F" : "") + (labo ? "l" : "h") + (sens > 0 ? "s" : "n"); cle = (labo ? "Labo_" : "Salle_") + Hash128.Compute(cle).ToString().Substring(0, 6);
        if (!faits.TryGetValue(cle, out var pre)) faits[cle] = pre = CordonsBaie(baie, sens, labo ? 2.35f : 2.5f, cle); var o = (GameObject)PrefabUtility.InstantiatePrefab(pre, baie); o.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); foreach (var r in o.GetComponentsInChildren<Renderer>()) GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.OccludeeStatic);
    }

    /// Essai : une baie de chaque genre, portes arrière ouvertes.
    public static void EssaiSecteur()
    {
        Directory.CreateDirectory(SB); F = new Fiche { dossier = "39-Secteur-baies" }; AssetDatabase.Refresh(); faits.Clear(); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var pre = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipements/26-Baie-APC-AR3100/Baie_AR3100.prefab"); var genres = new[] { "Labo", "Repartiteur", "Coeur", "Serveurs", "Operateurs" }; var bs = new List<Transform>();
        for (int i = 0; i < genres.Length; i++) { var b = new GameObject("Baie_" + genres[i]).transform; b.position = new(i * 1.6f, 0, 0); var q = ((GameObject)PrefabUtility.InstantiatePrefab(pre)).transform; q.SetParent(b, false); Garnir(b, genres[i]); Physics.SyncTransforms(); Alimenter(b, i == 0); foreach (int k in new[] { 1, 2 }) q.GetComponent<PorteBattante>().Placer(k, 115); bs.Add(b); }
        var (cam, sl, vs) = Decor(); foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.sharedProfile && v.sharedProfile.TryGet(out HDShadowSettings sh)) sh.maxShadowDistance.value = 8; sl.transform.rotation = Quaternion.Euler(24, 8, 0); GameObject.Find("Sol neutre").transform.localScale = Vector3.one * 3; string f = Path.GetFullPath("../Rendus/39-Secteur-baies/"); Directory.CreateDirectory(f);
        void Vue(string n, Vector3 p, Vector3 c, float fov) { cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(c - p)); cam.fieldOfView = fov; Image(cam, f + n + ".png"); }
        for (int i = 0; i < bs.Count; i++) { var o = bs[i].position; Vue(genres[i] + "_entier", o + new Vector3(.25f, 1.25f, -2.4f), o + new Vector3(0, 1.05f, 0), 50); Vue(genres[i] + "_haut", o + new Vector3(-.12f, 1.78f, -1.05f), o + new Vector3(.05f, 1.62f, 0), 40); Vue(genres[i] + "_bas", o + new Vector3(-.10f, .62f, -1.15f), o + new Vector3(0, .20f, -.2f), 38); }
        EditorSceneManager.SaveScene(scene, SB + "Scene-validation.unity"); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }

    /// Face arrière du chambranle, côté gaine : aucune lampe ne l'atteint et elle paraît noire quand les portes s'ouvrent. Une tôle l'habille, dans la teinte cuite de la cabine.
    static void HabillerPalier()
    {
        foreach (var x in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x.name == "Habillage_palier").ToArray()) Object.DestroyImmediate(x.gameObject);
        var cab = Object.FindObjectsByType<Cabine>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(c => c.fixe); var cu = cab.GetComponentsInChildren<MeshRenderer>(true).First(x => x.name == "Cabine").sharedMaterial;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x.name.Contains("_Ascenseur_porte")).OrderBy(x => x.name).ToArray()) Habiller(r, cab, cu);
    }
    static void Habiller(MeshRenderer r, Cabine cab, Material cu)
    {
        var vs = r.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => r.transform.TransformPoint(v)).ToArray(); float zc = cab.transform.position.z > r.bounds.center.z ? vs.Max(v => v.z) : vs.Min(v => v.z), se = Mathf.Sign(cab.transform.position.z - r.bounds.center.z); var dos = vs.Where(v => Mathf.Abs(v.z - zc) < .002f).ToArray(); float X(float x) => Mathf.Round(x * 1000) / 1000; var xs = dos.Select(v => X(v.x)).Distinct().OrderBy(x => x).ToArray(); var ys = dos.Select(v => X(v.y)).Distinct().OrderBy(y => y).ToArray(); Debug.Log($"CORDON chambranle côté gaine z {zc:F3} x {string.Join(" ", xs)} y {string.Join(" ", ys)}"); V("chambranle relevé", xs.Length == 4 && ys.Length == 3, $"{xs.Length} x {ys.Length}"); if (xs.Length != 4 || ys.Length != 3) return;
        var m = new Mesh { name = "Habillage_palier" }; var p = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); float z = zc + se * .0012f; void Face(float x0, float x1, float y0, float y1, float v0, float v1) { int b = p.Count; p.AddRange(new Vector3[] { new(x0, y0, z), new(x1, y0, z), new(x1, y1, z), new(x0, y1, z) }); foreach (var v in new[] { v0, v0, v1, v1 }) uv.Add(new(1713f / 2048, v / 2048)); t.AddRange(se > 0 ? new[] { b, b + 1, b + 2, b, b + 2, b + 3 } : new[] { b, b + 2, b + 1, b, b + 3, b + 2 }); }
        Face(xs[0], xs[3], ys[1], ys[2], 45, 60); Face(xs[0], xs[1], ys[0], ys[1], 122, 200); Face(xs[2], xs[3], ys[0], ys[1], 122, 200); var o = new GameObject("Habillage_palier"); m.SetVertices(p); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); string am = SB + $"Habillage_{r.name[..2]}.asset"; AssetDatabase.DeleteAsset(am); AssetDatabase.CreateAsset(m, am); o.AddComponent<MeshFilter>().sharedMesh = m; var q = o.AddComponent<MeshRenderer>(); q.sharedMaterial = cu; q.shadowCastingMode = ShadowCastingMode.Off; V("habillage tourné vers la cabine", Mathf.Sign(m.normals[0].z) == se, $"normale {m.normals[0].z:F0}");
    }

    /// Pose dans la Maison, et chambranle d'ascenseur en inox comme ses vantaux.
    public static void SecteurMaison()
    {
        Directory.CreateDirectory(SB); F = new Fiche { dossier = "39-Secteur-baies" }; faits.Clear(); var scene = EditorSceneManager.OpenScene(SCENE_M); int n = 0, ch = 0; foreach (var t in GameObject.Find("Mobilier").GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Baie_") && t.name != "Baie_AR3100").ToArray()) { if (!t.Cast<Transform>().Any(x => x.name.Contains("Bandeau"))) continue; Alimenter(t, t.name.Contains("Labo")); n++; }
        var ino = AssetDatabase.LoadAssetAtPath<Material>(MA + "Materiaux/Inox.mat"); foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (r.name.Contains("Ascenseur_porte")) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) { Debug.Log($"CORDON chambranle {r.name} {ms[i].name}"); if (ms[i].name == "Metal_noir") { if (!ino) ino = ms.FirstOrDefault(m => m.name == "Inox"); ms[i] = ino; ch++; } } r.sharedMaterials = ms; EditorUtility.SetDirty(r); }
        HabillerPalier(); V("baies alimentées", n == 41, $"{n} baies, {faits.Count} modèles de cordons"); V("chambranles en inox", ino, $"{ch}"); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
    /// Vitres de la loge : un verre antireflet, comme aux guichets, sinon la tache de soleil de la salle cache le visage du gardien.
    static Material VerreLoge() { const string f = "Assets/Equipements/19-Decor/Vitre_loge.mat"; var v = AssetDatabase.LoadAssetAtPath<Material>(BA + "Materiaux/Vitre.mat"); var m = AssetDatabase.LoadAssetAtPath<Material>(f); if (!m) { m = new Material(v); AssetDatabase.CreateAsset(m, f); } else m.CopyPropertiesFromMaterial(v); m.SetFloat("_MaterialID", 4); m.SetColor("_SpecularColor", new Color(.006f, .006f, .006f)); HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m; }
    public static void LogeClub()
    {
        F = new Fiche { dossier = "19-Decor" }; var scene = EditorSceneManager.OpenScene("Assets/Scenes/Club.unity"); var m = VerreLoge(); int n = 0; foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.name == "Vitre" && r.GetComponentsInParent<Transform>(true).Any(t => t.name.Contains("oge")))) { r.sharedMaterial = m; n++; }
        V("vitres de la loge", n > 1, $"{n} panneaux"); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
