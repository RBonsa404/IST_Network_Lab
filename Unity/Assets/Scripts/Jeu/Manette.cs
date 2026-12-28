using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.UI;
using Vieux = UnityEngine.Input;

/// Clavier, souris et manette derrière les mêmes appels : le reste du jeu ne sait pas ce que le joueur tient.
public static class Entree
{
    /// Essais automatiques : souris et manette branchées ignorées, sinon un geste fait tourner la vue et fausse le contrôle.
    public static readonly bool Sourd = System.Environment.GetCommandLineArgs().Any(a => a is "-aventure" or "-salle" or "-prologue" or "-calme" or "-mesure");
    public static bool GetKey(KeyCode k) => Vieux.GetKey(k) || Manette.Touche(k);
    public static bool GetKeyDown(KeyCode k) => Vieux.GetKeyDown(k) || Manette.Touche(k);
    public static bool GetMouseButton(int i) => Vieux.GetMouseButton(i) || Manette.Bouton(i, 0);
    public static bool GetMouseButtonDown(int i) => Vieux.GetMouseButtonDown(i) || Manette.Bouton(i, 1);
    public static bool GetMouseButtonUp(int i) => Vieux.GetMouseButtonUp(i) || Manette.Bouton(i, -1);
    public static float GetAxisRaw(string n) => Sourd ? 0 : Vieux.GetAxisRaw(n) + Manette.Regard(n);
    public static Vector3 mousePosition => Manette.Active ? (Vector3)Manette.Curseur : Vieux.mousePosition;
    public static Vector2 mouseScrollDelta => Vieux.mouseScrollDelta + Vector2.up * Manette.Molette;
    public static string inputString => Vieux.inputString + Manette.Texte;
    public static bool anyKeyDown => Vieux.anyKeyDown || Manette.Quelconque;
}

/// Ce que les menus lisent : le curseur mené au stick, ou la souris.
public class EntreeMenus : BaseInput
{
    public override bool mousePresent => true; public override Vector2 mousePosition => Entree.mousePosition; public override Vector2 mouseScrollDelta => Entree.mouseScrollDelta;
    public override bool GetMouseButton(int i) => Entree.GetMouseButton(i); public override bool GetMouseButtonDown(int i) => Entree.GetMouseButtonDown(i); public override bool GetMouseButtonUp(int i) => Entree.GetMouseButtonUp(i);
    public override float GetAxisRaw(string n) => Manette.Active ? 0 : base.GetAxisRaw(n); public override bool GetButtonDown(string n) => !Manette.Active && base.GetButtonDown(n);
}

/// DualSense, DualShock 4, Xbox et toute manette reconnue. En jeu : sticks et gâchettes. Dans les menus : un curseur au stick, et la croix qui saute de bouton en bouton. Pour écrire : un clavier à l'écran.
[DefaultExecutionOrder(-2000)] // avant tout ce qui lit une commande
public class Manette : MonoBehaviour
{
    public static bool Active { get; private set; } public static Vector2 Marche { get; private set; } public static Vector2 Curseur { get; private set; } public static float Molette { get; private set; } public static string Texte { get; private set; } = ""; public static bool Quelconque { get; private set; }
    static Gamepad g; static readonly HashSet<KeyCode> touches = new(); static Vector2 regard; static readonly int[] souris = new int[2]; static readonly bool[] tenue = new bool[2]; static bool accroupi, course; static bool EnJeu => Cursor.lockState == CursorLockMode.Locked;
    public const float Zone = .14f, Lacet = 170, Tangage = 115, Vitesse = 1250; // zone morte, degrés par seconde, points par seconde : hypothèses, à régler en jouant

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Naitre() { if (Application.isBatchMode || moi) return; var o = new GameObject("Manette"); DontDestroyOnLoad(o); moi = o.AddComponent<Manette>(); } static Manette moi;
    void Awake() { Branchement.Tous += Sentir; InputSystem.onDeviceChange += Changer; } void OnDestroy() { Branchement.Tous -= Sentir; InputSystem.onDeviceChange -= Changer; Taire(); } void OnApplicationFocus(bool la) { if (!la) Taire(); }
    bool perdue; void Changer(InputDevice d, InputDeviceChange c) { if (d is Gamepad && d == g && c is InputDeviceChange.Disconnected or InputDeviceChange.Removed) { perdue = Active; Active = false; g = null; } } // manette débranchée ou à plat : le jeu se met en pause

    // ------------------------------------------------------------------ ce que lit Entree
    public static bool Touche(KeyCode k) => touches.Contains(k);
    /// 0 : tenu, 1 : vient d'être pressé, -1 : vient d'être relâché.
    public static bool Bouton(int i, int quand) => i < 2 && (quand == 0 ? tenue[i] : souris[i] == quand);
    public static float Regard(string axe) => axe == "Mouse X" ? regard.x : axe == "Mouse Y" ? regard.y : 0;
    static bool Dispo => Active && g != null && EnJeu;
    public static bool Tenue(Geste q) => Dispo && q switch { Geste.Courir => g.leftShoulder.isPressed || course, Geste.Accroupi => accroupi, _ => Pour(q)?.isPressed ?? false };
    public static bool Appui(Geste q) => Dispo && (Pour(q)?.wasPressedThisFrame ?? false);
    static ButtonControl Pour(Geste q) => q switch { Geste.Changer => g.buttonNorth, Geste.Ranger => g.rightShoulder, Geste.Lot => g.buttonWest, Geste.Carnet => g.dpad.left, Geste.Suivante => g.dpad.right, _ => null };

    // ------------------------------------------------------------------ noms des boutons
    static bool Sony => g is DualShockGamepad;
    static string B(string t, string c) => $"<color=#{c}>{t}</color>";
    static string Sud => Sony ? B("\uE001", "8FB8F5") : B("A", "7CC96B"); static string Est => Sony ? B("\uE002", "F0776C") : B("B", "EE6A5F"); static string Ouest => Sony ? B("\uE003", "E79BD0") : B("X", "6FA8F2"); static string Nord => Sony ? B("\uE004", "63D2B4") : B("Y", "F2C44C");
    static string L1 => Sony ? "L1" : "LB"; static string R1 => Sony ? "R1" : "RB"; static string L2 => Sony ? "L2" : "LT"; static string R2 => Sony ? "R2" : "RT";
    public static string Nom(Geste q) => q switch { Geste.Avancer or Geste.Reculer or Geste.Gauche or Geste.Droite => "Stick gauche", Geste.Courir => L1, Geste.Accroupi => Est, Geste.Changer => Nord, Geste.Ranger => R1, Geste.Lot => Ouest, Geste.Carnet => "Croix gauche", Geste.Suivante => "Croix droite", Geste.Pause => Sony ? "Options" : "Menu", _ => Sud };
    /// Une phrase écrite pour la souris, redite pour la manette tenue.
    public static string Traduire(string t) => !Active || string.IsNullOrEmpty(t) ? t : t.Replace("Clic droit", L2).Replace("Clic gauche", Sud).Replace("Clic", Sud).Replace("Molette", "Croix haut et bas").Replace("Souris", "Stick droit");
    public static string Commandes => $"Stick gauche : marcher. Stick droit : regarder. {Sud} ou {R2} : prendre ou appuyer. {L2} : voir de près. {Est} : s'accroupir. {Nom(Geste.Carnet)} : carnet.";

    // ------------------------------------------------------------------ chaque image
    void Update()
    {
        if (Film.En) return; // pendant un tournage, une manette branchée n'affiche ni curseur ni clavier
        touches.Clear(); Texte = ""; Molette = 0; Quelconque = false; regard = Marche = Vector2.zero; bool[] avant = { tenue[0], tenue[1] }; tenue[0] = tenue[1] = false;
        if (perdue) { perdue = false; if (EnJeu) touches.Add(KeyCode.Escape); }
        if (!Entree.Sourd) foreach (var x in Gamepad.all) if (Agit(x)) { if (g != x || !Active) { g = x; Active = true; if (!EnJeu) Curseur = Vieux.mousePosition; } Quelconque |= Pressee(x); }
        if (Active && (g == null || !g.added || SourisOuClavier())) { Active = false; accroupi = course = false; if (!EnJeu) Cursor.visible = true; }
        var es = EventSystem.current; if (es && es.currentInputModule is StandaloneInputModule m && !(m.inputOverride is EntreeMenus)) m.inputOverride = m.gameObject.AddComponent<EntreeMenus>();
        if (Active) { if (EnJeu) { ecrit = false; Jouer(); } else { accroupi = course = false; Cursor.visible = false; Menus(); } }
        for (int i = 0; i < 2; i++) souris[i] = tenue[i] == avant[i] ? 0 : tenue[i] ? 1 : -1; Montrer(); if (Time.unscaledTime > finVibre) Taire();
    }
    static bool Pressee(Gamepad x) { foreach (var c in new ButtonControl[] { x.buttonSouth, x.buttonEast, x.buttonWest, x.buttonNorth, x.startButton, x.selectButton, x.leftShoulder, x.rightShoulder, x.leftTrigger, x.rightTrigger, x.leftStickButton, x.rightStickButton, x.dpad.up, x.dpad.down, x.dpad.left, x.dpad.right }) if (c.wasPressedThisFrame) return true; return false; }
    static bool Agit(Gamepad x) => Pressee(x) || x.leftStick.ReadValue().magnitude > .3f || x.rightStick.ReadValue().magnitude > .3f;
    static bool SourisOuClavier() { var k = Keyboard.current; var s = Mouse.current; return k != null && k.anyKey.wasPressedThisFrame || s != null && (s.delta.ReadValue().sqrMagnitude > 9 || s.leftButton.wasPressedThisFrame || s.rightButton.wasPressedThisFrame); }
    static Vector2 Stick(StickControl s, float courbe) { var v = s.ReadUnprocessedValue(); float l = v.magnitude; return l < Zone ? Vector2.zero : v / l * Mathf.Pow(Mathf.Clamp01((l - Zone) / (.95f - Zone)), courbe); }

    void Jouer()
    {
        float dt = Mathf.Min(.05f, Time.unscaledDeltaTime); Marche = Stick(g.leftStick, 1.2f); var r = Stick(g.rightStick, 1.8f); regard = new Vector2(r.x * Lacet, r.y * Tangage) * dt / 1.6f; // 1,6 : le regard passe par la même sensibilité que la souris
        tenue[0] = g.buttonSouth.isPressed || g.rightTrigger.isPressed; tenue[1] = g.leftTrigger.isPressed; if (g.buttonEast.wasPressedThisFrame) accroupi = !accroupi; if (g.leftStickButton.wasPressedThisFrame) course = !course; if (Marche == Vector2.zero) course = false;
        if (g.startButton.wasPressedThisFrame) touches.Add(KeyCode.Escape); Molette = Repeter(new Vector2(0, g.dpad.ReadValue().y)).y;
    }

    // ------------------------------------------------------------------ menus
    float prochain; Vector2 dernier; readonly List<RaycastResult> dessous = new();
    /// Un appui, puis une répétition si la direction reste tenue.
    Vector2 Repeter(Vector2 v) { var d = v.magnitude < .5f ? Vector2.zero : Mathf.Abs(v.x) > Mathf.Abs(v.y) ? new Vector2(Mathf.Sign(v.x), 0) : new Vector2(0, Mathf.Sign(v.y)); float t = Time.unscaledTime; if (d == Vector2.zero) { dernier = d; return d; } if (d != dernier) { dernier = d; prochain = t + .38f; return d; } if (t < prochain) return Vector2.zero; prochain = t + .09f; return d; }
    GameObject Sous(Vector2 p) { var es = EventSystem.current; if (!es) return null; dessous.Clear(); es.RaycastAll(new PointerEventData(es) { position = p }, dessous); return dessous.Count > 0 ? dessous[0].gameObject : null; }
    static bool Clicable(GameObject o) => o && (ExecuteEvents.GetEventHandler<IPointerClickHandler>(o) || ExecuteEvents.GetEventHandler<IPointerDownHandler>(o));
    void Menus()
    {
        if (Ecrire()) return; float dt = Mathf.Min(.05f, Time.unscaledDeltaTime), e = Screen.height / 1080f; var ici = Sous(Curseur); var v = Stick(g.leftStick, 1.6f) * (Vitesse * e * dt * (Clicable(ici) ? .55f : 1)); Curseur = new Vector2(Mathf.Clamp(Curseur.x + v.x, 0, Screen.width - 1), Mathf.Clamp(Curseur.y + v.y, 0, Screen.height - 1));
        var d = Repeter(g.dpad.ReadValue()); if (d != Vector2.zero) Aller(d, ici); Molette += Stick(g.rightStick, 1.4f).y * dt * 14;
        var li = ici ? ici.GetComponentInParent<Liste>() : null; if (li && g.buttonSouth.wasPressedThisFrame && !ici.GetComponentInParent<Bouton>()) { li.Tourner(1); global::Bouton.Son?.Invoke("clic"); return; }
        tenue[0] = g.buttonSouth.isPressed || g.rightTrigger.isPressed; tenue[1] = g.leftTrigger.isPressed; if (g.buttonEast.wasPressedThisFrame || g.startButton.wasPressedThisFrame) touches.Add(KeyCode.Escape);
    }
    /// La croix : règle le curseur ou la liste visés, sinon saute au bouton voisin, sinon fait défiler.
    void Aller(Vector2 d, GameObject ici)
    {
        if (d.x != 0 && ici) { if (ici.GetComponentInParent<Curseur>() is { } cu) { cu.Fixer(cu.V + d.x * cu.pas); return; } if (ici.GetComponentInParent<Liste>() is { } l) { l.Tourner((int)d.x); global::Bouton.Son?.Invoke("clic"); return; } }
        var vus = new HashSet<GameObject>(); var choix = new List<(float s, Vector2 p, GameObject o)>(); var moi_ = ici ? Porteur(ici) : null; var coins = new Vector3[4];
        foreach (var b in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (!(b is IPointerClickHandler || b is IPointerDownHandler || b is Liste) || !b.isActiveAndEnabled || b is Selectable s && !s.IsInteractable() || !(b.transform is RectTransform t)) continue; var o = Porteur(b.gameObject); if (o == moi_ || !vus.Add(o)) continue;
            ((RectTransform)o.transform).GetWorldCorners(coins); var c = o.GetComponentInParent<Canvas>(); var cam = c && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null; Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, coins[0]), z = RectTransformUtility.WorldToScreenPoint(cam, coins[2]); if (z.x - a.x > Screen.width * .7f && z.y - a.y > Screen.height * .5f) continue;
            var p = (a + z) / 2; var q = p - Curseur; float le = Vector2.Dot(q, d), co = Mathf.Abs(d.x * q.y - d.y * q.x); if (le < 6) continue; choix.Add((le + co * 2.4f, p, o));
        }
        choix.Sort((x, y) => x.s.CompareTo(y.s)); foreach (var (_, p, o) in choix) { var v = Sous(p); if (v && (v.transform.IsChildOf(o.transform) || Porteur(v) == o)) { Curseur = p; return; } } // le premier vraiment visible
        if (d.y != 0) Molette = d.y * 2;
    }
    static GameObject Porteur(GameObject o) { if (o.GetComponentInParent<Liste>() is { } l) return l.gameObject; return ExecuteEvents.GetEventHandler<IPointerClickHandler>(o) ?? ExecuteEvents.GetEventHandler<IPointerDownHandler>(o) ?? o; }

    // ------------------------------------------------------------------ clavier à l'écran
    static int demande = -9; static string saisie = ""; static Func<string> aide; bool ecrit, ferme, maj; int lig = 2, col = 0; string saisieVue; string[] mots = { }; InputField champ;
    /// À appeler tant qu'un écran attend du texte. « propositions » : les mots possibles à cet endroit, ceux que donnerait la touche « ? ».
    public static void Attendre(string ligne, Func<string> propositions) { demande = Time.frameCount; saisie = ligne; aide = propositions; }
    static readonly string[] bas = { "1234567890", "azertyuiop", "qsdfghjklm", "wxcvbn.-/:" }, hauts = { "!@#$%&*()=", "AZERTYUIOP", "QSDFGHJKLM", "WXCVBN,_\\;" }; static readonly string[] speciales = { "Maj", "?", "◄", "►", "▲", "▼", "Espace", "Tab", "Effacer", "Entrée" };
    bool Ecrire()
    {
        var o = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null; champ = o ? o.GetComponent<InputField>() : null; if (champ && !champ.isFocused) champ = null; bool veut = champ || demande >= Time.frameCount - 1;
        if (!veut) { ferme = ecrit = false; return false; } if (ferme) { ecrit = false; if (g.buttonNorth.wasPressedThisFrame) ferme = false; return false; } if (!ecrit) { ecrit = true; saisieVue = null; lig = 2; col = 0; return true; }
        if (champ) { saisie = champ.text; aide = null; } if (saisie != saisieVue) { saisieVue = saisie; mots = Proposer(); if (lig == 0 && mots.Length == 0) lig = 2; }
        var d = Repeter(g.dpad.ReadValue().magnitude > .5f ? g.dpad.ReadValue() : g.leftStick.ReadValue()); if (d != Vector2.zero) { int l0 = mots.Length > 0 ? 0 : 1; lig += (int)-d.y; if (lig < l0) lig = 5; if (lig > 5) lig = l0; int n = lig == 0 ? mots.Length : 10; col = d.x != 0 ? (col + (int)d.x + n) % n : Mathf.Min(col, n - 1); }
        Molette += Stick(g.rightStick, 1.4f).y * Mathf.Min(.05f, Time.unscaledDeltaTime) * 14; var s = g.buttonSouth.wasPressedThisFrame;
        if (g.buttonEast.wasPressedThisFrame) { ferme = true; if (champ) champ.DeactivateInputField(); } else if (g.buttonWest.wasPressedThisFrame) Taper("\b"); else if (g.buttonNorth.wasPressedThisFrame) Taper(" "); else if (g.leftShoulder.wasPressedThisFrame) maj = !maj; else if (g.rightShoulder.wasPressedThisFrame) touches.Add(KeyCode.Tab); else if (g.rightTrigger.wasPressedThisFrame || g.startButton.wasPressedThisFrame) Taper("\n"); else if (s && lig == 0) Choisir(mots[col]); else if (s && lig < 5) { Taper((maj ? hauts : bas)[lig - 1][col].ToString()); if (lig > 1) maj = false; }
        else if (s) switch (col) { case 0: maj = !maj; break; case 1: Taper("?"); break; case 2: touches.Add(KeyCode.LeftArrow); break; case 3: touches.Add(KeyCode.RightArrow); break; case 4: touches.Add(KeyCode.UpArrow); break; case 5: touches.Add(KeyCode.DownArrow); break; case 6: Taper(" "); break; case 7: touches.Add(KeyCode.Tab); break; case 8: Taper("\b"); break; case 9: Taper("\n"); break; }
        return true;
    }
    static string[] Proposer() { if (aide == null || saisie.Length == 0 || saisie[^1] == ' ') return Array.Empty<string>(); var a = aide(); return string.IsNullOrEmpty(a) || a[0] == '%' ? Array.Empty<string>() : a.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries).Take(6).ToArray(); }
    void Choisir(string m) { int k = saisie.LastIndexOf(' ') + 1; Taper(new string('\b', saisie.Length - k) + m + " "); lig = 2; col = 0; }
    void Taper(string t)
    {
        global::Bouton.Son?.Invoke("survol"); if (!champ) { Texte += t; if (t == "\n") touches.Add(KeyCode.Return); return; }
        if (t == "\n") { champ.DeactivateInputField(); touches.Add(KeyCode.Return); return; } string x = champ.text; if (t == "\b") { if (x.Length > 0) champ.text = x[..^1]; } else champ.text = x + t; champ.caretPosition = champ.text.Length;
    }

    // ------------------------------------------------------------------ dessin
    Canvas toile; RectTransform pointe, clavier; Text aideTouches; readonly List<(Image f, Text t)>[] cases = new List<(Image, Text)>[6];
    void Montrer()
    {
        bool la = Active && !EnJeu && !Film.En; if (!la && !toile) return; if (!toile) Dessiner(); toile.enabled = la; if (!la) return; pointe.gameObject.SetActive(!ecrit); pointe.position = Curseur; clavier.gameObject.SetActive(ecrit); if (!ecrit) { if (hautClavier) Placer(false); return; } if (champ) { champ.GetComponent<RectTransform>().GetWorldCorners(coins); float bord = 416 * toile.scaleFactor; if (coins[0].y < bord != hautClavier) Placer(coins[0].y < bord); } else if (hautClavier) Placer(false);
        for (int l = 0; l < 6; l++) for (int c = 0; c < cases[l].Count; c++)
        {
            var (f, t) = cases[l][c]; if (l == 0) { bool y = c < mots.Length; f.gameObject.SetActive(y); if (y) t.text = mots[c]; } else if (l < 5) t.text = (maj ? hauts : bas)[l - 1][c].ToString(); bool ici = l == lig && c == col; f.color = ici ? Kit.Bleu : l == 5 && c == 0 && maj ? new Color(1, .68f, .12f, .55f) : new Color(1, 1, 1, l == 0 ? .16f : .08f);
        }
        aideTouches.text = $"{Sud} taper     {Ouest} effacer     {Nord} espace     {L1} majuscule     {R1} compléter     {R2} entrée     {Est} fermer le clavier";
    }
    // le clavier passe en haut quand il cacherait le champ à remplir
    bool hautClavier; static readonly Vector3[] coins = new Vector3[4]; void Placer(bool haut) { hautClavier = haut; clavier.anchorMin = clavier.anchorMax = new(.5f, haut ? 1 : 0); clavier.offsetMin = new(-560, haut ? -398 : 18); clavier.offsetMax = new(560, haut ? -18 : 398); }
    /// Hauteur d'écran, en pixels, cachée par le clavier ; 0 s'il est fermé.
    public static float Cache => moi && moi.ecrit && moi.toile && !moi.hautClavier ? 398 * moi.toile.scaleFactor : 0;
    void Dessiner()
    {
        toile = Kit.Toile("Manette", 32000); DontDestroyOnLoad(toile.gameObject); toile.GetComponent<GraphicRaycaster>().enabled = false; var r = toile.transform; pointe = Kit.Zone("Pointe", r, Vector2.zero, Vector2.zero, new(-15, -15), new(15, 15)); pointe.Fond(new(0, 0, 0, .55f), 15); Kit.Zone("Anneau", pointe, Vector2.zero, Vector2.one, new(3, 3), new(-3, -3)).Fond(Kit.Blanc, 12); Kit.Zone("Coeur", pointe, Vector2.zero, Vector2.one, new(9, 9), new(-9, -9)).Fond(Kit.Bleu, 6);
        clavier = Kit.Zone("Clavier", r, new(.5f, 0), new(.5f, 0), new(-560, 18), new(560, 398)); clavier.Fond(new(.035f, .055f, .10f, .95f), 14); for (int l = 0; l < 6; l++) { cases[l] = new(); int n = l == 0 ? 6 : 10; float w = 1088f / n; for (int c = 0; c < n; c++) { var k = Kit.Cadre("Touche", clavier, 16 + c * w, 14 + l * 53, w - 6, 47); var f = k.Fond(new(1, 1, 1, .08f), 8); var t = Kit.Plein("T", k).Texte(l == 5 ? speciales[c] : "", l is 0 or 5 ? 20 : 25, Kit.Blanc, TextAnchor.MiddleCenter); cases[l].Add((f, t)); } }
        aideTouches = Kit.Cadre("Aide", clavier, 16, 336, 1088, 34).Texte("", 19, Kit.Gris, TextAnchor.MiddleCenter);
    }

    // ------------------------------------------------------------------ vibrations : l'ergot qui claque se sent dans les mains
    static float finVibre; static bool vibre; static void Sentir(PortRJ45 p, bool enclenche, bool force) { if (enclenche) Vibrer(.15f, .75f, .06f); else Vibrer(force ? .8f : .2f, .4f, force ? .16f : .05f); }
    public static void Vibrer(float lourd, float vif, float duree) { if (!Active || g == null || !Reglages.A.vibration || !EnJeu) return; g.SetMotorSpeeds(lourd, vif); vibre = true; finVibre = Time.unscaledTime + duree; }
    static void Taire() { if (!vibre) return; vibre = false; g?.SetMotorSpeeds(0, 0); }
}
