using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// Traits et pastilles dessinés en un seul maillage : câble, liaisons, nœuds.
[ExecuteAlways] public class Traits : MaskableGraphic
{
    public Action<VertexHelper> dessin; protected override void OnPopulateMesh(VertexHelper v) { v.Clear(); dessin?.Invoke(v); }
    public static void Quad(VertexHelper v, Vector2 a, Vector2 b, float e, Color32 c) { var n = b - a; if (n.sqrMagnitude < 1e-6f) return; n = new Vector2(-n.y, n.x).normalized; var m = n * (e / 2 + .7f); n *= Mathf.Max(0, e / 2 - .7f); var z = c; z.a = 0; int i = v.currentVertCount; v.AddVert(a - m, z, Vector2.zero); v.AddVert(b - m, z, Vector2.zero); v.AddVert(a - n, c, Vector2.zero); v.AddVert(b - n, c, Vector2.zero); v.AddVert(a + n, c, Vector2.zero); v.AddVert(b + n, c, Vector2.zero); v.AddVert(a + m, z, Vector2.zero); v.AddVert(b + m, z, Vector2.zero); for (int k = 0; k < 6; k += 2) { v.AddTriangle(i + k, i + k + 2, i + k + 3); v.AddTriangle(i + k, i + k + 3, i + k + 1); } }
    public static void Rond(VertexHelper v, Vector2 p, float r, Color32 centre, Color32 bord, int n = 20) { int i = v.currentVertCount; v.AddVert(p, centre, Vector2.zero); for (int k = 0; k <= n; k++) { float a = k * Mathf.PI * 2 / n; v.AddVert(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, bord, Vector2.zero); if (k > 0) v.AddTriangle(i, i + k, i + k + 1); } }
}

/// L'ouverture : un seul réseau. Une impulsion court sur une même fibre, monte vers chaque logo et l'allume ; la caméra glisse de l'un à l'autre, puis recule : le club, l'IST et DEDSEC sont branchés sur la même ligne, qui se resserre pour donner le jeu.
public class Ouverture : MonoBehaviour
{
    public const float Duree = 6.8f; const float ECART = 640, BUS = -262; static readonly float[] arrive = { .45f, 2.25f, 4.02f }, allume = { .56f, 2.36f, 4.13f }, monte = { .62f, .62f, .28f }, part = { 1.75f, 3.30f, 6.05f }; // le coup de la musique tombe à 4,4 s, sur DEDSEC
    class Marque { public RectTransform r; public Material m; public Image halo; public float bas; public CanvasGroup g; }
    readonly List<Marque> marques = new(); RectTransform monde, loin; Traits fibre; Image eclair; Text mot; float t, zoom = 1, cam; CanvasGroup tout; bool sonne;

    public static Ouverture Creer(Transform pere, Texture2D club, Texture2D ist, Texture2D dedsec)
    {
        var mi = Vector2.one / 2; var z = Kit.Plein("Ouverture", pere); var o = z.gameObject.AddComponent<Ouverture>(); o.tout = z.gameObject.AddComponent<CanvasGroup>(); var h = new System.Random(24); var halo = Halo();
        o.loin = Kit.Zone("Loin", z, mi, mi, new(-2000, -1000), new(2000, 1000)); o.loin.gameObject.AddComponent<Canvas>(); var fond = o.loin.gameObject.AddComponent<Traits>(); fond.raycastTarget = false; var pts = new List<Vector3>(); for (int i = 0; i < 120; i++) pts.Add(new((float)h.NextDouble() * 3600 - 1800, (float)h.NextDouble() * 1500 - 750, (float)h.NextDouble()));
        fond.dessin = v => { for (int i = 0; i < pts.Count; i++) { float a = .25f + .75f * pts[i].z; for (int j = i + 1; j < pts.Count; j++) { float d = ((Vector2)pts[i] - (Vector2)pts[j]).magnitude; if (d < 230) Traits.Quad(v, pts[i], pts[j], 1.4f, new Color(.32f, .55f, 1, .13f * a * (1 - d / 230))); } Traits.Rond(v, pts[i], 2 + 3 * pts[i].z, new Color(.5f, .7f, 1, .32f * a), new Color(.5f, .7f, 1, .10f * a), 10); } };
        o.monde = Kit.Zone("Monde", z, mi, mi, Vector2.zero, Vector2.zero); o.monde.gameObject.AddComponent<Canvas>(); var x3 = new[] { club, ist, dedsec }; var haut = new[] { 410f, 268f, 410f };
        for (int i = 0; i < 3; i++) { var ha = Kit.Zone("Halo", o.monde, mi, mi, new((i - 1) * ECART - 520, -430), new((i - 1) * ECART + 520, 450)).gameObject.AddComponent<Image>(); ha.sprite = halo; ha.raycastTarget = false; ha.color = Color.clear; o.marques.Add(new Marque { halo = ha }); }
        o.fibre = Kit.Zone("Fibre", o.monde, mi, mi, new(-2400, -1000), new(2400, 1000)).gameObject.AddComponent<Traits>(); o.fibre.raycastTarget = false; o.fibre.dessin = o.Fibre;
        for (int i = 0; i < 3; i++)
        {
            var q = o.marques[i]; float H = haut[i], L = H * x3[i].width / x3[i].height; var c = new Vector2((i - 1) * ECART, 12); q.bas = c.y - H / 2 - 10; q.r = Kit.Zone("Marque", o.monde, mi, mi, c - new Vector2(L, H) / 2, c + new Vector2(L, H) / 2); q.g = q.r.gameObject.AddComponent<CanvasGroup>(); var im = q.r.gameObject.AddComponent<RawImage>(); im.texture = x3[i]; im.raycastTarget = false; x3[i].wrapMode = TextureWrapMode.Clamp; var sh = Resources.Load<Shader>("Shaders/LogoEclat"); if (sh) im.material = q.m = new Material(sh);
        }
        o.mot = Kit.Zone("Presentent", o.monde, mi, mi, new(-400, BUS - 120), new(400, BUS - 60)).Texte("présentent", 30, new Color(.72f, .82f, 1, 0), TextAnchor.MiddleCenter, false);
        o.eclair = Kit.Zone("Eclair", z, mi, mi, new(-1500, -1100), new(1500, 1100)).gameObject.AddComponent<Image>(); o.eclair.sprite = halo; o.eclair.raycastTarget = false; o.eclair.color = Color.clear; o.Regler(0); return o;
    }
    static Sprite Halo() { const int N = 128; var x = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var c = new Color[N * N]; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { float r = new Vector2(i - 63.5f, j - 63.5f).magnitude / 63.5f, a = Mathf.Clamp01(1 - r); c[j * N + i] = new(1, 1, 1, a * a * (3 - 2 * a)); } x.SetPixels(c); x.Apply(); return Sprite.Create(x, new Rect(0, 0, N, N), Vector2.one / 2); }
    static float Doux(float x) { x = Mathf.Clamp01(x); return x * x * x * (x * (6 * x - 15) + 10); } float Entre(float a, float b) => Doux((t - a) / (b - a));
    /// Place de l'impulsion sur la fibre : elle arrive toujours juste avant la caméra.
    float Impulsion() { if (t < arrive[0]) return Mathf.Lerp(-ECART - 1100, -ECART, 1 - Mathf.Pow(1 - t / arrive[0], 2)); if (t < part[0]) return -ECART; if (t < arrive[1]) return Mathf.Lerp(-ECART, 0, Entre(part[0], arrive[1])); if (t < part[1]) return 0; if (t < arrive[2]) return Mathf.Lerp(0, ECART, Entre(part[1], arrive[2])); return ECART; }
    void Fibre(VertexHelper v)
    {
        float serre = 1 - Entre(6.15f, 6.65f), p = Impulsion(), fin = Entre(4.4f, 5.6f); Color froid = new(.16f, .26f, .48f, .55f); float A = -ECART - 1300, B = ECART + 1300;
        for (float x = A; x < B; x += 26) { float lu = x < p ? 1 : 0; float q = Mathf.Clamp01(1 - (p - x) / 700) * lu; if (t > 4.4f) { lu = Mathf.Max(lu, x < Mathf.Lerp(ECART, B, fin) ? 1 : 0); float o1 = Mathf.Repeat(t * 900 - x, 1300); q = Mathf.Max(q * (1 - fin), .55f * Mathf.Clamp01(1 - o1 / 260)); } Color c = Color.Lerp(froid, Color.Lerp(new Color(.24f, .52f, 1, .9f), Kit.Or, q), lu); Vector2 a = new(x * serre, BUS), b = new((x + 26.5f) * serre, BUS); if (lu > 0) Traits.Quad(v, a, b, 16, new Color(c.r, c.g, c.b, .13f + .15f * q)); Traits.Quad(v, a, b, 3.6f, c); }
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * ECART * serre, k = Mathf.Clamp01((t - arrive[i]) / (allume[i] - arrive[i])), haut = Mathf.Lerp(BUS, marques[i].bas, 1); Traits.Quad(v, new(x, BUS), new(x, haut), 3.2f, froid); if (k > 0) { Traits.Quad(v, new(x, BUS), new(x, Mathf.Lerp(BUS, haut, k)), 3.6f, Color.Lerp(Kit.Or, new Color(.24f, .52f, 1, .9f), Mathf.Clamp01((t - allume[i]) / .9f))); }
            float bat = Mathf.Clamp01(1 - (t - arrive[i]) / .5f) * (t > arrive[i] ? 1 : 0); if (bat > 0) Traits.Rond(v, new(x, BUS), 20 + 70 * (1 - bat), new Color(1, .75f, .3f, 0), new Color(1, .75f, .3f, .5f * bat), 32); Traits.Rond(v, new(x, BUS), 12, t > arrive[i] ? Kit.Or : froid, t > arrive[i] ? Kit.Or : froid, 24); Traits.Rond(v, new(x, BUS), 5.5f, Kit.Nuit, Kit.Nuit, 18);
        }
        if (t < arrive[2] + .1f) { var a = new Vector2(p, BUS); Traits.Rond(v, a, 90, new Color(1, .74f, .28f, .5f), new Color(1, .68f, .12f, 0), 28); Traits.Rond(v, a, 9, Color.white, new Color(1, .85f, .5f, 1)); }
    }
    /// Tout l'écran se déduit du temps : on peut s'arrêter à n'importe quel instant.
    public void Regler(float s)
    {
        t = s; float recul = Entre(5.0f, 5.9f), fin = Entre(6.1f, 6.75f); cam = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(-ECART, 0, Entre(1.75f, 2.5f)), ECART, Entre(3.30f, 4.12f)), 0, recul); float pres = 1.72f + .05f * Mathf.Sin(s * .9f) - .10f * (Entre(1.75f, 2.1f) - Entre(2.1f, 2.5f)) - .10f * (Entre(3.30f, 3.7f) - Entre(3.7f, 4.12f)); // la caméra respire et prend un peu de champ pendant les glissements
        zoom = Mathf.Lerp(pres, .93f, recul) * (1 - .25f * fin); monde.localScale = new(zoom, zoom, 1); monde.anchoredPosition = new(-cam * zoom, 0); float zl = 1 + (zoom - 1) * .25f; loin.localScale = new(zl, zl, 1); loin.anchoredPosition = new(-cam * zoom * .28f, 0); fibre.SetVerticesDirty();
        for (int i = 0; i < 3; i++)
        {
            var q = marques[i]; float k = Mathf.Clamp01((s - allume[i]) / monte[i]), vif = Mathf.Clamp01(1 - (s - allume[i] - monte[i]) / .8f); float e = Doux(k); if (q.m) { q.m.SetFloat("_Montre", Mathf.Lerp(-.25f, 1.25f, k)); q.m.SetFloat("_Vif", k > 0 && k < 1 ? 1 : vif * (k >= 1 ? .6f : 0)); q.m.SetFloat("_Reflet", Mathf.Lerp(-.6f, 2.2f, Mathf.Clamp01((s - 5.35f - .1f * i) / .7f))); }
            q.g.alpha = (q.m ? 1 : e) * (1 - Entre(6.05f, 6.4f)); q.r.anchoredPosition = new((i - 1) * ECART * (1 - .12f * fin), 12 - 14 * (1 - e)); q.halo.rectTransform.anchoredPosition = new((i - 1) * ECART * (1 - fin), 10); q.halo.color = new Color(.14f, .34f, .95f, (.10f + .10f * vif) * e * (1 - fin));
        }
        float coup = s > 4.36f ? Mathf.Clamp01(1 - (s - 4.36f) / .5f) * .045f : 0; eclair.color = new Color(.45f, .68f, 1, Mathf.Max(coup, .13f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((s - 6.3f) / .5f)))); mot.color = new(.72f, .82f, 1, .9f * Entre(5.4f, 5.8f) * (1 - Entre(6.05f, 6.3f))); tout.alpha = 1 - Entre(6.35f, 6.78f);
        if (!sonne && s > arrive[0] && s < 1.2f) { sonne = true; Sons.Jouer("cable_prise", .8f); }
    }
    /// Passer : saute au départ vers le logo suivant.
    public static float Suivant(float s) { foreach (var p in part) if (s < p) return p; return Duree; }
    void OnDestroy() { foreach (var q in marques) if (q.m) Destroy(q.m); }
}
