using System.Collections.Generic;
using UnityEngine;

/// Le vent dans les arbres et le drapeau, les milans qui tournent le jour, les chauves-souris au crépuscule.
public class Nature : MonoBehaviour
{
    public Transform arbres; public Material drapeau, plume; public Vector3 mat; /* tête du mât, dans le repère du quartier */ readonly List<(Transform t, Quaternion q, float f)> pres = new(); float prochain; Mesh toile, ailes; Vector3[] pts; Transform[] vols; const int NX = 14, NY = 8; const float LX = 1.35f, LY = .9f, FORCE = .55f; // harmattan léger : hypothèse
    static Nature actif; static readonly Rect[] gazons = { Rect.MinMaxRect(-18.6f, 2.9f, -4, 9.2f), Rect.MinMaxRect(-18.6f, 16.4f, -10.2f, 29.5f), Rect.MinMaxRect(26.4f, 1, 41, 19.5f), Rect.MinMaxRect(-3.5f, -7.4f, 24, -2.2f) }; // repère du plan, comme quartier.py
    /// Marche-t-on sur une pelouse ? Le reste de la cour est pavé.
    public static bool Gazon(Vector3 p) { if (!actif) return false; var l = actif.transform.InverseTransformPoint(p); var q = new Vector2(l.x + 13, 5 - l.z); foreach (var r in gazons) if (r.Contains(q)) return true; return false; }
    void OnEnable() => actif = this;
    void Start()
    {
        toile = new Mesh { name = "Drapeau", hideFlags = HideFlags.DontSave }; pts = new Vector3[(NX + 1) * (NY + 1)]; var uv = new Vector2[pts.Length]; var tr = new List<int>(); for (int j = 0; j <= NY; j++) for (int i = 0; i <= NX; i++) { int k = j * (NX + 1) + i; uv[k] = new((float)i / NX, (float)j / NY); if (i < NX && j < NY) tr.AddRange(new[] { k, k + NX + 1, k + 1, k + 1, k + NX + 1, k + NX + 2 }); } Onduler(0); toile.uv = uv; toile.SetTriangles(tr, 0); toile.RecalculateNormals(); toile.bounds = new Bounds(new(LX / 2, -LY / 2, 0), new(3, 2, 2));
        var d = new GameObject("Drapeau"); d.transform.SetParent(transform, false); d.transform.localPosition = mat; d.transform.localRotation = Quaternion.Euler(0, 35, 0); d.AddComponent<MeshFilter>().sharedMesh = toile; d.AddComponent<MeshRenderer>().sharedMaterial = drapeau;
        ailes = new Mesh { name = "Ailes", hideFlags = HideFlags.DontSave }; ailes.vertices = new Vector3[] { new(0, 0, .32f), new(0, 0, -.10f), new(-.42f, .06f, .10f), new(-.72f, .02f, -.10f), new(-.36f, .03f, -.16f), new(.42f, .06f, .10f), new(.72f, .02f, -.10f), new(.36f, .03f, -.16f), new(-.10f, 0, -.42f), new(.10f, 0, -.42f) }; ailes.triangles = new[] { 0, 1, 2, 2, 1, 4, 2, 4, 3, 0, 5, 1, 5, 7, 1, 5, 6, 7, 1, 9, 8, 0, 2, 1, 2, 4, 1, 2, 3, 4, 0, 1, 5, 5, 1, 7, 5, 7, 6, 1, 8, 9 }; ailes.RecalculateNormals(); ailes.RecalculateBounds();
        vols = new Transform[22]; for (int i = 0; i < vols.Length; i++) { var o = new GameObject(i < 5 ? "Milan" : "Chauve-souris"); o.transform.SetParent(transform, false); o.AddComponent<MeshFilter>().sharedMesh = ailes; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = plume; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; vols[i] = o.transform; }
    }
    void Onduler(float t)
    {
        for (int j = 0; j <= NY; j++) for (int i = 0; i <= NX; i++) { float u = (float)i / NX, w = (float)j / NY, a = u * (.6f + .4f * FORCE); float z = a * (.16f * Mathf.Sin(u * 7 - t * 5.2f + w * .8f) + .07f * Mathf.Sin(u * 13 - t * 8.3f - w * 1.7f)); pts[j * (NX + 1) + i] = new(u * LX * (.9f + .02f * Mathf.Sin(t * 1.3f)), -LY * (1 - w) - u * u * (.34f + .10f * Mathf.Sin(t * .9f)), z); } toile.vertices = pts;
    }
    void Update()
    {
        var c = Camera.main; if (!c) return; var p = c.transform.position; float t = Time.time, souffle = FORCE * (.65f + .35f * Mathf.Sin(t * .37f) * Mathf.Sin(t * .23f + 1));
        if (t >= prochain) { prochain = t + 3; foreach (var x in pres) if (x.t) x.t.localRotation = x.q; pres.Clear(); if (arbres) for (int i = 0; i < arbres.childCount; i++) { var a = arbres.GetChild(i); if ((a.position - p).sqrMagnitude < 55 * 55) pres.Add((a, a.localRotation, a.name.StartsWith("Arbre_4") ? 1.1f : a.name.StartsWith("Arbre_6") ? 2.6f : a.name.StartsWith("Arbre_5") ? 1.6f : .75f)); } }
        foreach (var (a, q, f) in pres) { float k = a.position.x * .7f + a.position.z * .43f; a.localRotation = Quaternion.Euler(f * souffle * (.6f + Mathf.Sin(t * 1.15f + k) + .35f * Mathf.Sin(t * 2.9f + k * 2)), 0, f * souffle * .7f * Mathf.Sin(t * .93f + k * 1.6f)) * q; }
        if ((transform.TransformPoint(mat) - p).sqrMagnitude < 90 * 90) { Onduler(t); toile.RecalculateNormals(); }
        float s = Soir.Hauteur; for (int i = 0; i < vols.Length; i++)
        {
            bool milan = i < 5; var o = vols[i]; bool vu = milan ? s > 1 : s < 3 && s > -9; if (o.gameObject.activeSelf != vu) o.gameObject.SetActive(vu); if (!vu) continue;
            if (milan) { float r = 24 + i * 9, a = t * (8.5f / r) * (i % 2 == 0 ? 1 : -1) + i * 1.9f; float e = i % 2 == 0 ? 1 : -1; o.localPosition = new(Mathf.Cos(a) * r - 12 + i * 9, 38 + i * 6 + 3 * Mathf.Sin(t * .2f + i), Mathf.Sin(a) * r - 10); o.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg + (e > 0 ? 0 : 180), e * 22); o.localScale = Vector3.one; }
            else { float k = i * 1.7f, x = Mathf.Repeat(t * (6 + i % 4) + i * 47, 220) - 110; o.localPosition = new(x, 17 + i % 7 * 2.1f + 1.4f * Mathf.Sin(t * 2.1f + k), i * 9 % 80 - 45 + 5 * Mathf.Sin(t * .8f + k)); o.localRotation = Quaternion.Euler(0, 90 + 25 * Mathf.Cos(t * .8f + k), 0); o.localScale = new(.42f, .42f * (1 + 5 * Mathf.Sin(t * 26 + k)), .30f); }
        }
    }
    void OnDestroy() { if (toile) Destroy(toile); if (ailes) Destroy(ailes); }
}
