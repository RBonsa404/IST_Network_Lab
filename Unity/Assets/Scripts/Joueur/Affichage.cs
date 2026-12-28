using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Input = Entree;

/// Point de visée, objet visé, objectif, paroles, carnet et bilan.
public class Affichage : MonoBehaviour
{
    public Main main; [System.NonSerialized] public bool muet; Text nom, geste, role, but, aide, qui, dit, page, titre; Image fondVise, point, fondBut, fondDit, fondPage; string n0, g0, r0; Font f; Transform racine; float fin; Canvas toile; bool cache; readonly List<(string qui, string quoi)> file = new(); (string qui, string quoi) dite_; float loin, attente;
    public bool CarnetOuvert => fondPage.gameObject.activeSelf; public bool Parle => fondDit.gameObject.activeSelf || file.Count > 0; public string But => but.text; public System.Func<string> carnet; public event System.Action CarnetVu; public System.Func<string, bool, int> presence; /* 0 : il peut parler ; 1 : on attend d'être près de lui ; 2 : pareil, mais on n'attend pas longtemps */ public System.Action<string> tait; public string AttendQui { get; private set; } public Transform Racine => racine; public System.Func<string, float, string, string> aLaParole; // reçoit qui parle et combien de temps, rend le nom à écrire

    T Creer<T>(string n, Transform pere, Vector2 ancre, Vector2 p, Vector2 t) where T : Graphic { var o = new GameObject(n, typeof(RectTransform)); o.transform.SetParent(pere, false); var r = (RectTransform)o.transform; r.anchorMin = r.anchorMax = r.pivot = ancre; r.anchoredPosition = p; r.sizeDelta = t; var g = o.AddComponent<T>(); g.raycastTarget = false; return g; }
    Text Ligne(string n, Transform pere, Vector2 ancre, Vector2 p, Vector2 t, int taille, Color k, TextAnchor al, bool ombre = true) { var x = Creer<Text>(n, pere, ancre, p, t); x.font = f; x.fontSize = taille; x.color = k; x.alignment = al; x.lineSpacing = 1.12f; if (ombre) { var o = x.gameObject.AddComponent<Shadow>(); o.effectColor = new Color(0, 0, 0, .8f); o.effectDistance = new Vector2(1.5f, -1.5f); } return x; }

    void Awake()
    {
        var c = new GameObject("Affichage", typeof(Canvas), typeof(CanvasScaler)); racine = c.transform; c.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; var s = c.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 1; f = Kit.Fin; toile = c.GetComponent<Canvas>();
        Vector2 mi = Vector2.one / 2, hg = new(0, 1), bc = new(.5f, 0); point = Creer<Image>("Point", racine, mi, Vector2.zero, Vector2.one * 5); var ce = TextAnchor.MiddleCenter;
        fondVise = Creer<Image>("Fond_vise", racine, mi, new(0, -92), new(400, 104)); fondVise.sprite = Kit.Rond(10); fondVise.type = Image.Type.Sliced; fondVise.color = new Color(.05f, .08f, .13f, .62f); nom = Ligne("Nom", racine, mi, new(0, -58), new(1200, 44), 28, Color.white, ce); geste = Ligne("Geste", racine, mi, new(0, -92), new(1200, 40), 22, new Color(.72f, .86f, 1), ce); role = Ligne("Role", racine, mi, new(0, -146), new(820, 60), 21, new Color(.95f, .92f, .82f), TextAnchor.UpperCenter);
        fondBut = Creer<Image>("Fond_but", racine, hg, new(32, -32), new(620, 62)); fondBut.color = new Color(.05f, .08f, .13f, .72f); var ba = Creer<Image>("Barre", fondBut.transform, new(0, .5f), Vector2.zero, new(5, 62)); ba.color = new Color(.95f, .55f, .16f); but = Ligne("But", fondBut.transform, hg, new(22, -10), new(580, 56), 24, Color.white, TextAnchor.UpperLeft, false); aide = Ligne("Comment", fondBut.transform, hg, new(22, -44), new(580, 40), 20, new Color(.72f, .86f, 1), TextAnchor.UpperLeft, false);
        fondDit = Creer<Image>("Fond_dit", racine, bc, new(0, 56), new(1080, 118)); fondDit.color = new Color(.05f, .08f, .13f, .78f); qui = Ligne("Qui", fondDit.transform, hg, new(28, -12), new(1000, 30), 21, new Color(1, .72f, .38f), TextAnchor.MiddleLeft, false); dit = Ligne("Dit", fondDit.transform, hg, new(28, -44), new(1024, 66), 24, Color.white, TextAnchor.UpperLeft, false);
        fondPage = Creer<Image>("Carnet", racine, mi, Vector2.zero, new(1180, 860)); fondPage.color = new Color(.965f, .95f, .90f, .985f); var ma = Creer<Image>("Marge", fondPage.transform, new(0, .5f), new(64, 0), new(2, 860)); ma.color = new Color(.85f, .45f, .42f, .8f);
        titre = Ligne("Titre", fondPage.transform, hg, new(90, -28), new(1040, 50), 32, new Color(.12f, .2f, .36f), TextAnchor.MiddleLeft, false); page = Ligne("Page", fondPage.transform, hg, new(90, -92), new(1040, 740), 22, new Color(.13f, .15f, .2f), TextAnchor.UpperLeft, false);
        Reglages.Change += Habiller; Habiller(); fondBut.gameObject.SetActive(false); fondDit.gameObject.SetActive(false); fondPage.gameObject.SetActive(false);
    }

    void OnDestroy() => Reglages.Change -= Habiller;
    /// Sous-titres selon les réglages : taille, fond, ou rien.
    void Habiller()
    {
        var A = Reglages.A; float k = new[] { .84f, 1, 1.25f, 1.5f }[Mathf.Clamp(A.tailleTexte, 0, 3)]; dit.fontSize = Mathf.RoundToInt(24 * k); qui.fontSize = Mathf.RoundToInt(21 * k); float l = Mathf.Min(1500, 1080 * Mathf.Sqrt(k)), hq = 30 * k; qui.rectTransform.sizeDelta = new Vector2(l - 56, hq); dit.rectTransform.anchoredPosition = new Vector2(28, -14 - hq); dit.rectTransform.sizeDelta = new Vector2(l - 56, 66 * k); float hd = Mathf.Max(66 * k, dit.preferredHeight); fondDit.rectTransform.sizeDelta = new Vector2(l, 22 + hq + hd); fondDit.color = new Color(.05f, .08f, .13f, A.fondTexte);
        float al = A.sousTitres ? 1 : 0; foreach (var c in fondDit.GetComponentsInChildren<CanvasRenderer>(true)) c.SetAlpha(al);
    }
    public void Cacher(bool oui) { cache = oui; if (toile) toile.enabled = !oui; }
    public void Definir(int h, string p) { Heros = h; Prenom = p ?? ""; }
    /// Quoi faire, et en dessous comment le faire.
    public void Fixer(string t, string comment = null)
    {
        but.text = t = Manette.Traduire(t); aide.text = comment = Manette.Traduire(comment) ?? ""; fondBut.gameObject.SetActive(!string.IsNullOrEmpty(t)); // la consigne s'affiche toujours entière : le cadre grandit avec elle
        float l = Mathf.Min(760, Mathf.Max(but.preferredWidth, aide.preferredWidth) + 4); but.rectTransform.sizeDelta = new Vector2(l, 56); float hb = but.preferredHeight; but.rectTransform.sizeDelta = new Vector2(l, hb + 4); bool c = comment.Length > 0; aide.enabled = c; aide.rectTransform.sizeDelta = new Vector2(l, 56); float ha = c ? aide.preferredHeight : 0; aide.rectTransform.sizeDelta = new Vector2(l, ha + 4); aide.rectTransform.anchoredPosition = new Vector2(22, -14 - hb); float h = Mathf.Max(52, 20 + hb + (c ? ha + 6 : 0)); fondBut.rectTransform.sizeDelta = new Vector2(l + 44, h); ((RectTransform)fondBut.transform.GetChild(0)).sizeDelta = new Vector2(5, h);
    }
    public void Dire(string q, string t) { if (!string.IsNullOrEmpty(t)) file.Add((q, t)); }
    /// Les paroles de cette personne qui attendent encore n'ont plus de sens : l'histoire a avancé.
    public void Oublier(string q) => file.RemoveAll(x => x.qui == q);
    /// Plus rien à dire : les paroles en attente sont oubliées.
    public void Taire() { file.Clear(); fin = 0; if (dite_.qui != null) tait?.Invoke(dite_.qui); dite_ = default; Musiques.Taire(); }
    public void Montrer(string t, string contenu) { titre.text = t; page.text = contenu; fondPage.gameObject.SetActive(true); }
    public void Fermer() => fondPage.gameObject.SetActive(false);
    public void Carnet() { Sons.Jouer("carnet", .6f); if (CarnetOuvert) Fermer(); else if (carnet != null) { Montrer($"Carnet de chantier     {HeureJeu.Texte}", carnet()); CarnetVu?.Invoke(); } }
    /// Pour lire plus vite : passe à la parole suivante.
    public void Suivante() { if (AttendQui != null && file.Count > 0) { file.RemoveAt(0); return; } fin = 0; if (dite_.qui != null) tait?.Invoke(dite_.qui); dite_ = default; Musiques.Taire(); }

    void Update()
    {
        if (Ecrans.Bloque) return; if (Choisit) { if (!main.pilote) LireChoix(); return; }
        if (!main.pilote) { if (!muet && Touches.Appui(Geste.Carnet)) Carnet(); if (Touches.Appui(Geste.Suivante)) Suivante(); }
        if (Time.time < fin)
        {
            // on s'éloigne de celui qui parle : il s'arrête. Le Mentor reprendra sa phrase quand on reviendra
            int la = dite_.qui != null && presence != null ? presence(dite_.qui, true) : 0; loin = la == 0 ? 0 : loin + Time.deltaTime; if (loin < 1 || fin - Time.time < 1.5f) return; loin = 0; fin = 0; Musiques.Taire(); tait?.Invoke(dite_.qui); if (la == 1) file.Insert(0, dite_); dite_ = default; fondDit.gameObject.SetActive(false); return;
        }
        dite_ = default; AttendQui = null; if (file.Count == 0) { attente = 0; if (fondDit.gameObject.activeSelf) fondDit.gameObject.SetActive(false); return; }
        int pres = presence != null ? presence(file[0].qui, false) : 0; if (pres != 0) { if (fondDit.gameObject.activeSelf) fondDit.gameObject.SetActive(false); attente += Time.deltaTime; if (pres == 2 && attente > 6) { attente = 0; file.RemoveAt(0); return; } AttendQui = file[0].qui; return; }
        attente = 0; var (q, t) = dite_ = file[0]; file.RemoveAt(0); float dite = Musiques.Parler(t), du = dite > 0 ? dite + .35f : Mathf.Max(3, t.Length / 15f); qui.text = aLaParole != null ? aLaParole(q, du, t) : q; dit.text = t = Manette.Traduire(t); fondDit.gameObject.SetActive(true); Habiller(); fin = Time.time + du; // environ 15 signes par seconde : vitesse de lecture usuelle des sous-titres
    }
    // ------------------------------------------------------------------ choix du héros : le joueur ne se verra plus ensuite, le jeu est à la première personne
    public bool Choisit { get; private set; } public int Heros { get; private set; } public string Prenom { get; private set; } = ""; Image ecranChoix; readonly Image[] cadres = new Image[2]; Text champNom;
    public void Choisir(Texture elle, Texture lui)
    {
        Choisit = true; Vector2 mi = Vector2.one / 2; ecranChoix = Creer<Image>("Choix", racine, mi, Vector2.zero, new(2600, 1300)); ecranChoix.color = new Color(.045f, .06f, .085f, 1); var ce = TextAnchor.MiddleCenter;
        Ligne("Titre", ecranChoix.transform, mi, new(0, 455), new(1400, 60), 40, Color.white, ce, false).text = "Qui êtes-vous ?"; for (int i = 0; i < 2; i++) { cadres[i] = Creer<Image>("Cadre", ecranChoix.transform, mi, new(i == 0 ? -230 : 230, 60), new(412, 692)); var im = Creer<RawImage>("Portrait", cadres[i].transform, mi, Vector2.zero, new(400, 680)); im.texture = i == 0 ? elle : lui; im.uvRect = new Rect(.0f, .02f, 1, .96f); }
        champNom = Ligne("Prenom", ecranChoix.transform, mi, new(0, -345), new(1400, 50), 32, new Color(1, .78f, .45f), ce, false); Ligne("Aide", ecranChoix.transform, mi, new(0, -430), new(1500, 70), 23, new Color(.72f, .8f, .9f), ce, false).text = "Flèches gauche et droite, ou clic : choisir.   Écrire son prénom au clavier.   Entrée : commencer."; Marquer();
    }
    void Marquer() { for (int i = 0; i < 2; i++) cadres[i].color = i == Heros ? new Color(.95f, .55f, .16f) : new Color(.16f, .2f, .27f); champNom.text = "Prénom : " + (Prenom.Length > 0 ? Prenom : "…"); }
    public void Commencer(int heros = -1, string prenom = null) { if (!Choisit) return; if (heros >= 0) Heros = heros; if (prenom != null) Prenom = prenom; Choisit = false; Destroy(ecranChoix.gameObject); }
    void LireChoix()
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow)) Heros = 0; if (Input.GetKeyDown(KeyCode.RightArrow)) Heros = 1; if (Input.GetMouseButtonDown(0)) for (int i = 0; i < 2; i++) if (RectTransformUtility.RectangleContainsScreenPoint(cadres[i].rectTransform, Input.mousePosition)) Heros = i;
        foreach (char k in Input.inputString) { if (k == '\b') { if (Prenom.Length > 0) Prenom = Prenom[..^1]; } else if (k is '\n' or '\r') { Commencer(); return; } else if (Prenom.Length < 16 && (char.IsLetter(k) || k is '-' or ' ' or '\'')) Prenom += Prenom.Length == 0 ? char.ToUpper(k) : k; } Marquer();
    }

    void LateUpdate() { bool c = CarnetOuvert || Choisit || Ecrans.Bloque; main.suspendu = c; string n = c ? null : main.Vise, g = c ? null : main.Geste, r = c ? null : main.Role; if (n != n0) nom.text = n0 = n; g = Manette.Traduire(g); if (g != g0) geste.text = g0 = g; if (r != r0) role.text = r0 = r; role.enabled = Reglages.A.aide; { bool ro = role.enabled && !string.IsNullOrEmpty(role.text), ge = !string.IsNullOrEmpty(geste.text); fondVise.enabled = !string.IsNullOrEmpty(nom.text) && !c; if (fondVise.enabled) { float l = Mathf.Max(nom.preferredWidth, ge ? geste.preferredWidth : 0, ro ? Mathf.Min(820, role.preferredWidth) : 0), bas = ro ? 124 + role.preferredHeight : ge ? 114 : 82; var rt = fondVise.rectTransform; rt.sizeDelta = new Vector2(l + 44, bas - 34); rt.anchoredPosition = new Vector2(0, -(bas + 34) / 2); } } point.enabled = !c; point.color = n != null ? new Color(.45f, .78f, 1) : new Color(1, 1, 1, .55f); }
}
