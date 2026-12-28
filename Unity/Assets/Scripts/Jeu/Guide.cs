using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

/// Montre toujours quoi faire et où aller : un repère sur la chose à atteindre, des coins autour d'elle quand on est devant, et une mini-carte avec le chemin.
/// Tout est dessiné avec l'interface : rien ne change dans la scène, et les deux versions l'ont.
public class Guide : MonoBehaviour
{
    public struct Cible { public Vector3 p; public string nom; public float taille; /* où se mettre pour bien le voir ; vide : juste à côté */ public Vector3? ici; public Vector3 Sol => ici ?? p; public Cible(Vector3 p, string nom, float taille = .3f) { this.p = p; this.nom = nom; this.taille = taille; ici = null; } }
    public static Guide A { get; private set; }
    /// Ce qu'il faut atteindre, relu à chaque image ; rien quand il n'y a rien à montrer.
    public Func<Cible?> vise; public Func<Vector3?> mentor; public Func<bool> cache; /* pendant un trajet, pas de carte */ public event Action Relance; public const float Patience = 25; // s sans progrès avant de rappeler : hypothèse
    public Cible? Vue { get; private set; } public bool Montre => epingle.gameObject.activeSelf || coins.gameObject.activeSelf; public bool CarteVisible => carte.gameObject.activeSelf && dessin.enabled; public int Points { get; private set; }
    static readonly Color Or = new(1, .60f, .12f), Bleu = new(.40f, .72f, 1); RectTransform racine, epingle, coins, carte, tourne; RawImage dessin; Text etiquette; Pointe fleche, moi; Image pastille, vers, lui; readonly List<Image> trait = new(); readonly Image[] barres = new Image[8]; Main main; float depuis, fort; Task<List<Vector3>> calcul; List<Vector3> chemin; Vector3 calculeDe, calculeVers; float prochain;
    const float Rayon = 118, Echelle = 14; // pixels, pixels par mètre

    public void Naitre(Transform pere, Main m)
    {
        A = this; main = m; racine = (RectTransform)pere; Vector2 mi = Vector2.one / 2; Image I(string n, Transform p, Vector2 t, Color c, int rond) { var r = Kit.Zone(n, p, mi, mi, -t / 2, t / 2); return r.Fond(c, rond); }
        coins = Kit.Zone("Guide_coins", racine, mi, mi, Vector2.zero, Vector2.zero); for (int i = 0; i < 8; i++) barres[i] = I("Coin", coins, Vector2.one, Or, 0);
        epingle = Kit.Zone("Guide_repere", racine, mi, mi, Vector2.zero, Vector2.zero); I("Ombre", epingle, new(32, 32), new(.05f, .08f, .13f, .85f), 16); pastille = I("Rond", epingle, new(22, 22), Or, 11); fleche = Kit.Zone("Pointe", epingle, mi, mi, new(-11, -9), new(11, 9)).gameObject.AddComponent<Pointe>(); fleche.color = Or; fleche.raycastTarget = false; var e = Kit.Zone("Nom", epingle, mi, mi, new(-240, -58), new(240, -20)); etiquette = e.Texte("", 20, Color.white, TextAnchor.UpperCenter, true); var o = e.gameObject.AddComponent<Shadow>(); o.effectColor = new(0, 0, 0, .85f); o.effectDistance = new(1.5f, -1.5f);
        carte = Kit.Zone("Mini_carte", racine, Vector2.zero, Vector2.zero, new(32, 36), new(32 + 2 * Rayon, 36 + 2 * Rayon)); carte.Fond(new(.05f, .08f, .13f, .74f), (int)Rayon); carte.gameObject.AddComponent<Mask>().showMaskGraphic = true; tourne = Kit.Zone("Plan", carte, mi, mi, Vector2.zero, Vector2.zero); dessin = tourne.gameObject.AddComponent<RawImage>(); dessin.raycastTarget = false; dessin.enabled = false;
        for (int i = 0; i < 26; i++) { var t = I("Trait", carte, new(5, 5), Or, 2); t.gameObject.SetActive(false); trait.Add(t); } vers = I("But", carte, new(15, 15), Or, 7); lui = I("Mentor", carte, new(13, 13), Bleu, 6); moi = Kit.Zone("Moi", carte, mi, mi, new(-8, -9), new(8, 11)).gameObject.AddComponent<Pointe>(); moi.color = Color.white; moi.raycastTarget = false;
        foreach (var z in new[] { epingle, coins, carte }) z.gameObject.AddComponent<Fondu>(); epingle.gameObject.SetActive(false); coins.gameObject.SetActive(false); carte.gameObject.SetActive(false); epingle.SetAsFirstSibling(); coins.SetAsFirstSibling(); carte.SetAsFirstSibling();
    }
    void OnDestroy() { if (A == this) A = null; }
    static readonly Dictionary<Transform, (Vector3 c, float t)> centres = new();
    /// Le milieu d'un objet, tel qu'on le voit.
    /// La face avant d'un appareil monté dans une baie, et la place d'où on la voit.
    public static Cible? Face(Transform t, string nom, Transform baie, float recul = 1.15f)
    {
        if (Sur(t, nom) is not { } c || !baie) return Sur(t, nom); var av = Vector3.ProjectOnPlane(baie.forward, Vector3.up).normalized; Bounds b = default; bool un = false; foreach (var r in t.GetComponentsInChildren<Renderer>()) if (r.enabled && r is not ParticleSystemRenderer && r.bounds.size.y < .2f) { if (un) b.Encapsulate(r.bounds); else { b = r.bounds; un = true; } } // ses cordons, hauts et pendants, ne comptent pas
        if (un) { c.p = b.center + av * Mathf.Min(Mathf.Abs(b.extents.x * av.x) + Mathf.Abs(b.extents.z * av.z), .5f); c.taille = Mathf.Clamp(b.size.y * 1.8f, .05f, .22f); } c.ici = Devant(baie, recul); return c;
    }
    public static Vector3 Devant(Transform baie, float recul = 1.15f) => baie.position + Vector3.ProjectOnPlane(baie.forward, Vector3.up).normalized * recul;
    static readonly RaycastHit[] touches = new RaycastHit[16];
    /// Rien d'opaque entre l'œil et l'objet : ni porte, ni mur, ni flanc de baie.
    public static bool Degage(Vector3 o, Cible c)
    {
        var v = c.p - o; float d = v.magnitude, marge = c.ici != null ? .12f : c.taille * .55f + .12f; if (d < marge) return true; int n = Physics.RaycastNonAlloc(o, v / d, touches, d - marge, ~(1 << Joueur.Couche), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) { var t = touches[i].collider; if (t.GetComponentInParent<Personnage>() || t.GetComponentInParent<CableSouple>()) continue; if (t.GetComponentInParent<PorteBattante>() is { } po && (po.name.StartsWith("Baie_") || po.GetComponentsInParent<Transform>().Any(x => x.name.StartsWith("Baie_")))) continue; /* porte de baie : perforée, on voit à travers */ return false; } return true;
    }
    public static Cible? Sur(Transform t, string nom)
    {
        if (!t) return null; if (!centres.TryGetValue(t, out var x)) { if (centres.Count > 200) centres.Clear(); Bounds b = default; bool un = false; foreach (var r in t.GetComponentsInChildren<Renderer>()) { if (!r.enabled || r is ParticleSystemRenderer) continue; if (!un) { b = r.bounds; un = true; } else b.Encapsulate(r.bounds); } if (!un) b = new Bounds(t.position, Vector3.one * .1f); var s = b.size; centres[t] = x = (t.InverseTransformPoint(b.center), Mathf.Clamp(Mathf.Max(Mathf.Min(s.x, s.z), s.y), .04f, .9f)); } return new Cible(t.TransformPoint(x.c), nom, x.t);
    }
    /// Un pas de fait : on oublie l'attente.
    public void Avance() { depuis = Time.time; fort = 0; }

    void LateUpdate()
    {
        if (!main || !main.oeil) return; bool on = Reglages.A.guide && !Ecrans.Bloque && main.oeil.isActiveAndEnabled && !main.suspendu; Vue = on && vise != null ? vise() : null; Carte(on); if (Vue is not { } c) { epingle.gameObject.SetActive(false); coins.gameObject.SetActive(false); depuis = Time.time; return; }
        if (Time.time - depuis > Patience) { depuis = Time.time; fort = 6; Relance?.Invoke(); } fort = Mathf.Max(0, fort - Time.deltaTime);
        var o = main.oeil.transform; var d = c.p - o.position; float dist = d.magnitude, avant = Vector3.Dot(d, o.forward); Vector2 taille = racine.rect.size; float k = taille.y / main.oeil.pixelHeight; var s = main.oeil.WorldToScreenPoint(c.p); Vector2 pos = new Vector2(s.x - main.oeil.pixelRect.center.x, s.y - main.oeil.pixelRect.center.y) * k; bool devant = avant > .05f; float bat = .5f + .5f * Mathf.Sin(Time.time * (fort > 0 ? 9 : 3.2f));
        float bx = taille.x / 2 - 120, by = taille.y / 2 - 150; bool dedans = devant && Mathf.Abs(pos.x) < bx && Mathf.Abs(pos.y) < by; bool pres = dedans && dist < 2.4f;
        coins.gameObject.SetActive(pres); if (pres)
        {
            float px = Mathf.Clamp(c.taille / Mathf.Max(avant, .2f) / (2 * Mathf.Tan(main.oeil.fieldOfView * Mathf.Deg2Rad / 2)) * taille.y, 34, 460) + 8 + 6 * bat, b = Mathf.Clamp(px * .24f, 10, 34); coins.anchoredPosition = pos; float a = .65f + .35f * bat;
            for (int i = 0; i < 4; i++) { float sx = i % 2 == 0 ? -1 : 1, sy = i < 2 ? -1 : 1; var h = barres[2 * i].rectTransform; h.sizeDelta = new(b, 3); h.anchoredPosition = new(sx * (px / 2 - b / 2), sy * px / 2); var v = barres[2 * i + 1].rectTransform; v.sizeDelta = new(3, b); v.anchoredPosition = new(sx * px / 2, sy * (px / 2 - b / 2)); barres[2 * i].color = barres[2 * i + 1].color = new(Or.r, Or.g, Or.b, a); }
        }
        epingle.gameObject.SetActive(!pres); if (pres) return;
        if (dedans) { epingle.anchoredPosition = pos + Vector2.up * 34; fleche.rectTransform.anchoredPosition = new(0, -21); fleche.rectTransform.localRotation = Quaternion.Euler(0, 0, 180); }
        else { Vector2 v = devant ? pos : -pos; if (!devant && Mathf.Abs(v.y) < 60) v.y = -60; v = v.sqrMagnitude < 1 ? Vector2.down : v.normalized; float t = Mathf.Min(bx / Mathf.Max(.001f, Mathf.Abs(v.x)), by / Mathf.Max(.001f, Mathf.Abs(v.y))); epingle.anchoredPosition = v * t; fleche.rectTransform.anchoredPosition = v * 27; fleche.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 90); }
        float g = 1 + (fort > 0 ? .35f : .10f) * bat; pastille.rectTransform.localScale = Vector3.one * g; string nom = $"{c.nom}   {(dist < 10 ? dist.ToString("F0") : Mathf.Round(dist).ToString())} m"; if (etiquette.text != nom) etiquette.text = nom;
    }

    void Carte(bool on)
    {
        var e = on && Plan.A && cache?.Invoke() != true ? Plan.A.Ici : null; carte.gameObject.SetActive(e != null); if (e == null) return; if (dessin.texture != e.image) { dessin.texture = e.image; dessin.enabled = true; dessin.color = new(.80f, .88f, 1, 1); }
        var o = main.transform; float cap = main.oeil.transform.eulerAngles.y; Vector3 ici = o.position; tourne.sizeDelta = e.r.size * Echelle; tourne.pivot = new((ici.x - e.r.x) / e.r.width, (ici.z - e.r.y) / e.r.height); tourne.anchoredPosition = Vector2.zero; tourne.localRotation = Quaternion.Euler(0, 0, cap); float cs = Mathf.Cos(cap * Mathf.Deg2Rad), sn = Mathf.Sin(cap * Mathf.Deg2Rad); Vector2 V(Vector3 p) { float x = (p.x - ici.x) * Echelle, y = (p.z - ici.z) * Echelle; return new(x * cs - y * sn, x * sn + y * cs); } static Vector2 Bord(Vector2 v, float r) => v.magnitude > r ? v.normalized * r : v;
        var m = mentor?.Invoke(); lui.gameObject.SetActive(m != null); if (m is { } q) lui.rectTransform.anchoredPosition = Bord(V(q), Rayon - 9); vers.gameObject.SetActive(Vue != null); Points = 0; if (Vue is { } c)
        {
            vers.rectTransform.anchoredPosition = Bord(V(c.p), Rayon - 10); vers.rectTransform.localScale = Vector3.one * (1 + .18f * Mathf.Sin(Time.time * 4)); if (calcul != null && calcul.IsCompleted) { chemin = calcul.Result; calcul = null; }
            float loin = Vector3.Distance(Vector3.ProjectOnPlane(c.Sol, Vector3.up), Vector3.ProjectOnPlane(ici, Vector3.up)); if (loin < (c.ici != null ? .7f : 1.8f) || Plan.A.Niveau(c.p.y - .9f) != e.n && Plan.A.Niveau(c.p.y) != e.n) chemin = null; else if (calcul == null && Time.time > prochain && (chemin == null || Vector3.Distance(calculeDe, ici) > .8f || Vector3.Distance(calculeVers, c.Sol) > .4f)) { prochain = Time.time + .6f; calculeDe = ici; calculeVers = c.Sol; calcul = Plan.A.Chemin(ici, new Vector3(c.Sol.x, ici.y, c.Sol.z)); }
            if (chemin != null) { float saut = .62f, av = saut; for (int i = 1; i < chemin.Count && Points < trait.Count; i++) { float L = Vector3.Distance(chemin[i - 1], chemin[i]); for (; av < L && Points < trait.Count; av += saut) { var v = V(Vector3.Lerp(chemin[i - 1], chemin[i], av / L)); if (v.magnitude > Rayon - 8) continue; if (v.magnitude < 12) continue; trait[Points].rectTransform.anchoredPosition = v; Points++; } av -= L; } }
        }
        else { chemin = null; calcul = null; }
        for (int i = 0; i < trait.Count; i++) if (trait[i].gameObject.activeSelf != i < Points) trait[i].gameObject.SetActive(i < Points);
    }
}

/// Une pointe de flèche, vers le haut.
public class Pointe : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper v) { v.Clear(); var r = rectTransform.rect; void P(float x, float y) => v.AddVert(new Vector3(r.x + x * r.width, r.y + y * r.height), color, Vector2.zero); P(0, 0); P(.5f, 1); P(1, 0); P(.5f, .24f); v.AddTriangle(0, 1, 3); v.AddTriangle(3, 1, 2); }
}

/// Rien ne surgit à l'écran : ce qui apparaît vient en fondu.
[RequireComponent(typeof(CanvasGroup))]
public class Fondu : MonoBehaviour { CanvasGroup g; void OnEnable() { if (!g) g = GetComponent<CanvasGroup>(); g.alpha = 0; g.blocksRaycasts = false; } void Update() { if (g.alpha < 1) g.alpha = Mathf.MoveTowards(g.alpha, 1, Time.unscaledDeltaTime / .35f); } }
