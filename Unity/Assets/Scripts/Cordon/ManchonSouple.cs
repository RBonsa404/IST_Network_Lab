using System.Collections.Generic;
using UnityEngine;

/// Manchon antitraction souple : il suit les premiers centimètres du cordon, derrière le connecteur.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ManchonSouple : MonoBehaviour
{
    public CableSouple cable; public bool boutB = true; public float longueur = .0275f, rayon = .0047f, bague = .0055f; public int bagues = 6; Mesh m; bool pose;
    void LateUpdate() { if (cable && (!pose || !cable.Fige)) Suivre(); }
    void OnDestroy() { if (m) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); } }

    public void Suivre()
    {
        var p = cable.Image; if (!p.IsCreated) return; if (!m) m = new Mesh { name = "Manchon", hideFlags = HideFlags.DontSave }; int N = p.Length; Vector3 P(int i) => p[boutB ? N - 1 - i : i]; float pas = cable.longueur / (N - 1); var V = new List<Vector3>(); var Q = new List<Vector3>(); var I = new List<int>(); const int C = 16; var rep = Quaternion.identity; bool premier = true; Vector3 t0 = Vector3.zero;
        void Anneau(float s, float r, bool relie)
        {
            float u = s / pas; int i = Mathf.Clamp((int)u, 0, N - 3); float f = u - i; Vector3 a = P(Mathf.Max(i - 1, 0)), b = P(i), c = P(i + 1), d = P(i + 2); if (i == 0) a = 2 * b - c; Vector3 x = .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f), t = (c - a + 2 * (2 * a - 5 * b + 4 * c - d) * f + 3 * (3 * b - a - 3 * c + d) * f * f).normalized;
            rep = premier ? Quaternion.LookRotation(t, Mathf.Abs(t.y) > .9f ? Vector3.right : Vector3.up) : Quaternion.FromToRotation(t0, t) * rep; premier = false; t0 = t; int o = V.Count; for (int k = 0; k <= C; k++) { float w = 2 * Mathf.PI * k / C; Vector3 n = rep * new Vector3(Mathf.Cos(w), Mathf.Sin(w), 0); V.Add(x + n * r); Q.Add(n); }
            if (relie) for (int k = 0; k < C; k++) { int e = o - C - 1 + k, g = o + k; I.AddRange(new[] { e, e + 1, g + 1, e, g + 1, g }); }
        }
        Anneau(0, rayon, false); float dl = longueur / bagues; for (int k = 0; k < bagues; k++) { float s = k * dl; Anneau(s + dl * .2f, rayon, true); Anneau(s + dl * .2f, bague, true); Anneau(s + dl * .75f, bague, true); Anneau(s + dl * .75f, rayon, true); }
        Anneau(longueur, rayon, true); Anneau(longueur, cable.rayon * .9f, true); transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); m.Clear(); m.SetVertices(V); m.SetNormals(Q); m.SetTriangles(I, 0); m.RecalculateBounds(); m.RecalculateTangents(); GetComponent<MeshFilter>().sharedMesh = m; pose = cable.Fige;
    }
}
