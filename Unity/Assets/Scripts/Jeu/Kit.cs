using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Pièces des écrans : textes, boutons, curseurs, listes, interrupteurs, onglets. Une seule charte pour tout le jeu.
public static class Kit
{
    public static readonly Color Nuit = new(.035f, .055f, .10f), Encre = new(.06f, .09f, .15f), Trait = new(1, 1, 1, .10f), Blanc = new(.96f, .97f, .99f), Gris = new(.66f, .72f, .80f), Bleu = new(.16f, .42f, .95f), Or = new(1, .68f, .12f), Rouge = new(.93f, .36f, .30f), Vide = new(0, 0, 0, 0);
    static Font fin, gras; public static Font Fin => fin ? fin : fin = Resources.Load<Font>("Polices/ISTSans-Regular"); public static Font Gras => gras ? gras : gras = Resources.Load<Font>("Polices/ISTSans-Bold");
    static readonly Dictionary<int, Sprite> ronds = new();
    /// Rectangle à coins ronds, étirable, dessiné une fois par rayon.
    public static Sprite Rond(int r)
    {
        if (ronds.TryGetValue(r, out var s) && s) return s; int n = 2 * r + 2; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp }; var p = new Color32[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = Mathf.Max(0, Mathf.Abs(x - (n - 1) / 2f) - 1), dy = Mathf.Max(0, Mathf.Abs(y - (n - 1) / 2f) - 1), a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + .5f); p[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255)); }
        t.SetPixels32(p); t.Apply(); return ronds[r] = Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect, Vector4.one * r);
    }
    public static RectTransform Zone(string n, Transform pere, Vector2 min, Vector2 max, Vector2 a, Vector2 b) { var o = new GameObject(n, typeof(RectTransform)); o.transform.SetParent(pere, false); var r = (RectTransform)o.transform; r.anchorMin = min; r.anchorMax = max; r.offsetMin = a; r.offsetMax = b; return r; }
    /// Cadre placé depuis le coin haut gauche de son parent.
    public static RectTransform Cadre(string n, Transform pere, float x, float y, float l, float h) { var r = Zone(n, pere, new(0, 1), new(0, 1), Vector2.zero, Vector2.zero); r.pivot = new(0, 1); r.anchoredPosition = new(x, -y); r.sizeDelta = new(l, h); return r; }
    public static RectTransform Plein(string n, Transform pere) => Zone(n, pere, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
    public static Image Fond(this RectTransform r, Color c, int rond = 0, bool clic = false) { var i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = clic; if (rond > 0) { i.sprite = Rond(rond); i.type = Image.Type.Sliced; } return i; }
    public static Text Texte(this RectTransform r, string t, int taille, Color c, TextAnchor al = TextAnchor.MiddleLeft, bool g = false) { var x = r.gameObject.AddComponent<Text>(); x.font = g ? Gras : Fin; x.fontSize = taille; x.color = c; x.alignment = al; x.text = t; x.raycastTarget = false; x.lineSpacing = 1.15f; x.horizontalOverflow = HorizontalWrapMode.Wrap; x.verticalOverflow = VerticalWrapMode.Overflow; return x; }
    public static Canvas Toile(string n, int ordre)
    {
        var o = new GameObject(n, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup)); var c = o.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = ordre; var s = o.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new(1920, 1080); s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        if (!EventSystem.current) { var e = new GameObject("Evenements", typeof(EventSystem), typeof(StandaloneInputModule)); UnityEngine.Object.DontDestroyOnLoad(e); } return c;
    }

    public static Bouton Bouton(Transform pere, float x, float y, float l, float h, string t, Action f, bool fort = false, int taille = 26)
    {
        var r = Cadre("Bouton_" + t, pere, x, y, l, h); var im = r.Fond(fort ? Bleu : Vide, 10, true); var b = r.gameObject.AddComponent<Bouton>(); b.fond = im; b.fort = fort; b.agir = f; b.trait = Zone("Trait", r, new(0, .5f), new(0, .5f), new(0, -h * .28f), new(4, h * .28f)).Fond(Or, 2); b.texte = Zone("Texte", r, Vector2.zero, Vector2.one, new(24, 0), new(-16, 0)).Texte(t, taille, Blanc, fort ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, fort); if (fort) b.texte.rectTransform.offsetMin = new(12, 0); b.Peindre(); return b;
    }
    /// Ligne de réglage : nom et explication à gauche, commande à droite.
    public static RectTransform Ligne(Transform pere, ref float y, float l, string nom, string aide)
    {
        var r = Cadre("Ligne_" + nom, pere, 0, y, l, 74); r.Fond(new(1, 1, 1, .035f), 10, true); Cadre("Nom", r, 24, string.IsNullOrEmpty(aide) ? 20 : 10, l * .56f, 32).Texte(nom, 24, Blanc); if (!string.IsNullOrEmpty(aide)) Cadre("Aide", r, 24, 42, l * .58f, 24).Texte(aide, 17, Gris); y += 82; return r;
    }
    public static Liste Liste(RectTransform ligne, string[] choix, int i, Action<int> f)
    {
        float l = ((RectTransform)ligne).sizeDelta.x; var r = Cadre("Liste", ligne, l - 404, 13, 380, 48); r.Fond(new(1, 1, 1, .06f), 8, true); var s = r.gameObject.AddComponent<Liste>(); s.choix = choix; s.change = f;
        Text Fl(string t, float x, int d) { var a = Cadre("Fleche", r, x, 0, 56, 48); a.Fond(Vide, 8, true); var k = a.gameObject.AddComponent<Bouton>(); k.fond = a.GetComponent<Image>(); k.agir = () => s.Tourner(d); return k.texte = Plein("T", a).Texte(t, 30, Blanc, TextAnchor.MiddleCenter); } Fl("‹", 0, -1); Fl("›", 324, 1); s.texte = Zone("Valeur", r, Vector2.zero, Vector2.one, new(56, 0), new(-56, 0)).Texte("", 22, Blanc, TextAnchor.MiddleCenter, true); s.Fixer(i); return s;
    }
    public static Liste Oui(RectTransform ligne, bool v, Action<bool> f) => Liste(ligne, new[] { "Non", "Oui" }, v ? 1 : 0, i => f(i == 1));
    public static Curseur Curseur(RectTransform ligne, float min, float max, float pas, float v, Func<float, string> ecrire, Action<float> f)
    {
        float l = ligne.sizeDelta.x; var r = Cadre("Curseur", ligne, l - 404, 13, 290, 48); r.Fond(Vide, 0, true); var c = r.gameObject.AddComponent<Curseur>(); c.min = min; c.max = max; c.pas = pas; c.change = f; c.ecrire = ecrire; Zone("Rail", r, new(0, .5f), new(1, .5f), new(0, -3), new(0, 3)).Fond(new(1, 1, 1, .16f), 3); c.plein = Zone("Plein", r, new(0, .5f), new(0, .5f), new(0, -3), new(0, 3)); c.plein.Fond(Or, 3); c.bouton = Zone("Bouton", r, new(0, .5f), new(0, .5f), new(-11, -11), new(11, 11)); c.bouton.Fond(Blanc, 11); c.texte = Cadre("Valeur", ligne, l - 104, 13, 84, 48).Texte("", 22, Blanc, TextAnchor.MiddleRight, true); c.Fixer(v, false); return c;
    }
}

public class Bouton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, ISubmitHandler, ISelectHandler, IDeselectHandler
{
    public Image fond, trait; public Text texte; public Action agir; public bool fort, coche; bool dessus; public static Action<string> Son; Selectable s;
    void Awake() { s = gameObject.AddComponent<Selectable>(); s.transition = Selectable.Transition.None; }
    public bool Actif { get => s.interactable; set { s.interactable = value; Peindre(); } }
    public void Peindre()
    {
        bool a = !s || s.interactable, h = (dessus || coche) && a; if (fond) fond.color = fort ? !a ? new(.3f, .34f, .42f, .6f) : h ? new Color(.26f, .52f, 1) : Kit.Bleu : h ? new Color(1, 1, 1, dessus ? .12f : .08f) : Kit.Vide; if (trait) trait.enabled = h && !fort; if (texte) texte.color = !a ? new(.5f, .55f, .62f) : Kit.Blanc;
    }
    void Mettre(bool d) { if (d && !dessus && (!s || s.interactable)) Son?.Invoke("survol"); dessus = d; Peindre(); }
    public void OnPointerEnter(PointerEventData e) => Mettre(true); public void OnPointerExit(PointerEventData e) => Mettre(false); public void OnSelect(BaseEventData e) => Mettre(true); public void OnDeselect(BaseEventData e) => Mettre(false);
    public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) Appuyer(); } public void OnSubmit(BaseEventData e) => Appuyer();
    public void Appuyer() { if (s && !s.interactable) return; Son?.Invoke("clic"); agir?.Invoke(); }
    void OnDisable() { dessus = false; Peindre(); }
}

public class Liste : MonoBehaviour
{
    public string[] choix; public Text texte; public Action<int> change; public int I { get; private set; }
    public void Fixer(int i) { I = Mathf.Clamp(i, 0, choix.Length - 1); texte.text = choix[I]; } public void Tourner(int d) { Fixer((I + d + choix.Length) % choix.Length); change?.Invoke(I); }
}

public class Curseur : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public float min, max, pas; public RectTransform plein, bouton; public Text texte; public Func<float, string> ecrire; public Action<float> change; public float V { get; private set; }
    public void Fixer(float v, bool dire = true) { V = Mathf.Clamp(Mathf.Round(v / pas) * pas, min, max); float x = Mathf.InverseLerp(min, max, V) * ((RectTransform)transform).sizeDelta.x; plein.offsetMax = new(x, 3); bouton.anchoredPosition = new(x, 0); texte.text = ecrire(V); if (dire) change?.Invoke(V); }
    void Suivre(PointerEventData e) { var r = (RectTransform)transform; if (RectTransformUtility.ScreenPointToLocalPointInRectangle(r, e.position, e.pressEventCamera, out var p)) Fixer(Mathf.Lerp(min, max, Mathf.InverseLerp(r.rect.xMin, r.rect.xMax, p.x))); }
    public void OnPointerDown(PointerEventData e) => Suivre(e); public void OnDrag(PointerEventData e) => Suivre(e);
}
