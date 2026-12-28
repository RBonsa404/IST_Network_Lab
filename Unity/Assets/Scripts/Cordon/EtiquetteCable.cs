using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

/// Étiquette drapeau (fiche 23) : ruban de 12 mm collé autour du cordon, les deux faces dos à dos, le même texte des deux côtés. Suit le cordon.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class EtiquetteCable : MonoBehaviour
{
    public const string Signes = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-/.:·_+()>#&"; const int Col = 12, Lig = 5;
    public CableSouple cable; public bool boutB; public float distance = .06f; // distance à la sortie du connecteur (m)
    public float drapeau = .030f, ruban = .012f, epaisseur = .00032f; // ruban de 12 mm [Brother] ; longueur et épaisseur : hypothèses
    [SerializeField] string texte = "P01"; Vector3 cote = Vector3.right; Mesh m; bool pose;
    public string Texte { get => texte; set { texte = value.ToUpperInvariant(); Construire(); } }

    void Start() { if (!m) Construire(); }
    void LateUpdate() { if (cable && (!pose || !cable.Fige)) Suivre(); }
    void OnDestroy() { if (m) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); } }

    /// Place l'étiquette sur le cordon. Le drapeau reste à l'horizontale et son bord libre descend au niveau du bas du cordon : posé au sol, il le touche sans le traverser.
    public void Suivre()
    {
        var p = cable.Image; if (!p.IsCreated) return; int S = p.Length - 1; float u = Mathf.Clamp(distance / cable.longueur, 0, 1) * S; if (boutB) u = S - u; int i = Mathf.Clamp((int)u, 0, S - 1);
        Vector3 a = p[i], b = p[i + 1], t = (b - a).normalized; Vector3 h = Vector3.Cross(Vector3.up, t); if (h.magnitude > .15f) { h.Normalize(); cote = Vector3.Dot(h, cote) < 0 ? -h : h; } else cote = Vector3.ProjectOnPlane(cote, t).normalized;
        Vector3 n = Vector3.Cross(t, cote); if (n.y < 0) { n = -n; t = -t; } float chute = Mathf.Asin(Mathf.Clamp01((cable.rayon - epaisseur) / (cable.rayon + drapeau))) * Mathf.Rad2Deg;
        transform.SetPositionAndRotation(Vector3.Lerp(a, b, u - i), Quaternion.LookRotation(t, n) * Quaternion.Euler(0, 0, 0)); Vector3 dehors = transform.right; if (Vector3.Dot(dehors, cote) < 0) transform.rotation = Quaternion.LookRotation(-t, n); transform.rotation = Quaternion.AngleAxis(-chute, transform.forward) * transform.rotation; pose = cable.Fige;
    }

    /// Maillage : manchon autour du cordon, drapeau, puis un carré par caractère sur chaque face.
    public void Construire()
    {
        if (!m) m = new Mesh { name = "Etiquette", hideFlags = HideFlags.DontSave }; m.Clear(); var P = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var I = new List<int>(); float r = (cable ? cable.rayon : .003f) + epaisseur * .5f, z = ruban / 2, e = epaisseur / 2, x1 = r + drapeau; var fond = new Vector2(.5f / Col, 1 - .5f / Lig);
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 u0, Vector2 u1) { int k = P.Count; P.AddRange(new[] { a, b, c, d }); for (int q = 0; q < 4; q++) N.Add(n); U.AddRange(new[] { u0, new Vector2(u0.x, u1.y), u1, new Vector2(u1.x, u0.y) }); bool s = Vector3.Dot(Vector3.Cross(b - a, c - a), n) > 0; I.AddRange(s ? new[] { k, k + 1, k + 2, k, k + 2, k + 3 } : new[] { k, k + 2, k + 1, k, k + 3, k + 2 }); }
        const int K = 16; for (int k = 0; k < K; k++) { float a = 2 * Mathf.PI * k / K, b = 2 * Mathf.PI * (k + 1) / K; Vector3 A = new(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0), B = new(Mathf.Cos(b) * r, Mathf.Sin(b) * r, 0), Z = new(0, 0, z); int o = P.Count; Face(A - Z, A + Z, B + Z, B - Z, (A + B).normalized, fond, fond); N[o] = N[o + 1] = A.normalized; N[o + 2] = N[o + 3] = B.normalized; }
        float x0 = r * .9f; foreach (int s in new[] { 1, -1 }) Face(new(x0, s * e, -z), new(x0, s * e, z), new(x1, s * e, z), new(x1, s * e, -z), Vector3.up * s, fond, fond);
        Face(new(x1, -e, -z), new(x1, -e, z), new(x1, e, z), new(x1, e, -z), Vector3.right, fond, fond); foreach (int s in new[] { 1, -1 }) Face(new(x0, -e, s * z), new(x0, e, s * z), new(x1, e, s * z), new(x1, -e, s * z), Vector3.forward * s, fond, fond);
        int L = texte.Length; if (L > 0)
        {
            float l = Mathf.Min((drapeau - .004f) / L, .0052f), h = Mathf.Min(l * 1.4f, ruban - .003f), d = r + .002f + (drapeau - .004f - l * L) / 2, y = e + .00004f;
            for (int k = 0; k < L; k++)
            {
                int c = Mathf.Max(0, Signes.IndexOf(texte[k])); if (c == 0) continue; float u0 = (c % Col) / (float)Col, v1 = 1 - (c / Col) / (float)Lig; Vector2 bas = new(u0, v1 - 1f / Lig), haut = new(u0 + 1f / Col, v1); float a = d + k * l, b = a + l;
                foreach (int s in new[] { 1, -1 }) Face(new(a, s * y, -s * h / 2), new(a, s * y, s * h / 2), new(b, s * y, s * h / 2), new(b, s * y, -s * h / 2), Vector3.up * s, bas, haut);
            }
        }
        m.SetVertices(P); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(I, 0); m.RecalculateBounds(); m.RecalculateTangents(); GetComponent<MeshFilter>().sharedMesh = m;
    }
}
