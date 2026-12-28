using UnityEngine;
using UnityEngine.UI;

/// Le logo du jeu, vivant : des paquets circulent entre les trois nœuds, et les quatre fils dorés se remplissent à mesure que le jeu se charge.
public class LogoAnime : MonoBehaviour
{
    public float avance; float vu; RectTransform[] caches, paquets; Image[] im; CanvasGroup g; const float E = 1024; float c;
    static readonly Vector2[] N = { new(512, 196), new(300, 372), new(724, 372) };
    public static LogoAnime Creer(Transform pere, Texture2D icone, Texture2D mot, float cote)
    {
        var z = Kit.Zone("Logo_jeu", pere, Vector2.one / 2, Vector2.one / 2, new(-cote / 2, -cote / 2 + 130), new(cote / 2, cote / 2 + 130)); var l = z.gameObject.AddComponent<LogoAnime>(); l.g = z.gameObject.AddComponent<CanvasGroup>(); l.c = cote; var i = Kit.Plein("Icone", z).gameObject.AddComponent<RawImage>(); i.texture = icone; i.raycastTarget = false;
        l.caches = new RectTransform[4]; float[] x = { 300, 441, 583, 724 }; for (int k = 0; k < 4; k++) { l.caches[k] = l.Point(z, 46, 1); l.caches[k].GetComponent<Image>().color = new(.075f, .165f, .36f); l.caches[k].pivot = new(.5f, 1); l.caches[k].anchoredPosition = l.P(new(x[k], k is 0 or 3 ? 430 : 388)); }
        l.paquets = new RectTransform[6]; l.im = new Image[6]; for (int k = 0; k < 6; k++) { l.paquets[k] = l.Point(z, 26, 26); l.im[k] = l.paquets[k].GetComponent<Image>(); }
        var m = Kit.Zone("Nom", pere, Vector2.one / 2, Vector2.one / 2, new(-420, -290), new(420, -290 + 840f * mot.height / mot.width)).gameObject.AddComponent<RawImage>(); m.texture = mot; m.raycastTarget = false; m.transform.SetParent(z, true); return l;
    }
    Vector2 P(Vector2 p) => new((p.x - E / 2) * c / E, (E / 2 - p.y) * c / E);
    RectTransform Point(Transform z, float l, float h) { var o = new GameObject("Point", typeof(RectTransform)); o.transform.SetParent(z, false); var r = (RectTransform)o.transform; r.anchorMin = r.anchorMax = r.pivot = Vector2.one / 2; r.sizeDelta = new Vector2(l, h) * c / E; var i = o.AddComponent<Image>(); i.raycastTarget = false; if (h > 2) i.sprite = Kit.Rond(12); return r; }
    public float Alpha { set => g.alpha = value; } public bool Plein => vu > .995f;
    void Update()
    {
        vu = Mathf.MoveTowards(vu, avance, Film.Dt * .9f); for (int k = 0; k < 4; k++) { float f = Mathf.Clamp01(vu * 1.6f - k * .2f); caches[k].sizeDelta = new Vector2(46, (1 - f) * (k is 0 or 3 ? 294 : 336)) * c / E; }
        for (int k = 0; k < 6; k++) { float t = (Film.En ? Time.time : Time.unscaledTime) * .55f + k / 6f; int n = Mathf.FloorToInt(t * 1.0f + k); t -= Mathf.Floor(t); int a = ((n + k) % 3 + 3) % 3, b = (a + 1 + (k & 1)) % 3; paquets[k].anchoredPosition = P(Vector2.Lerp(N[a], N[b], Mathf.SmoothStep(0, 1, t))); im[k].color = new(1, 1, 1, Mathf.Clamp01(Mathf.Sin(t * Mathf.PI) * 2.2f - .5f)); }
    }
}
