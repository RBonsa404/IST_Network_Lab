using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// La cabine d'ascenseur de la Maison du Réseau. Elle cache les chargements : on y lit sa mission pendant que la salle se prépare, et les portes s'ouvrent quand tout est prêt.
/// Porte vitrée, comme la KONE Monospace Vitré : pendant le trajet, la gaine défile (béton, numéro peint, dos des portes palières, hublots dont la lumière balaie la cabine).
/// Mouvement réel d'un petit ascenseur : 1 m/s, 0,8 m/s², à-coup de 1 m/s³. Afficheur à points avec flèche qui défile ; un gong en montée, deux en descente.
public class Cabine : MonoBehaviour
{
    public Transform[] portes, palier; /* gauche, droite */ public Collider[] barrieres; public Transform parois, gaine; public Transform[] paliers, voiles; public Transform[] numeros; /* 1 et 2, peints sous leur palier */ public Renderer[] cuits; public Transform[] vantaux; public Collider[] seuils; /* dans la Maison : les portes palières de chaque étage (gauche, droite) et leurs barrières */ public bool fixe; /* la vraie cabine : elle ne montre que le palier où elle est arrêtée */ const float Course = .535f;
    /// Ce que le trajet laisse à l'arrivée : d'où le joueur regardait.
    public static bool Arrivee; public static float Lacet, Tangage; public static bool Suite; /* la descente vient d'avoir lieu dans la Maison : on reprend l'image où elle en est */ public static bool Directe; public static readonly bool Ancien = Array.IndexOf(Environment.GetCommandLineArgs(), "-ancien") >= 0; // Directe : les essais automatiques vont droit à la baie
    public static readonly Vector3 Place = new(0, 0, .22f);
    public const float V = 1, A = .8f, J = 1, Etg = 3.6f, Pas = 1.2f, Tj = A / J, Tc = V / A - Tj, Ta = 2 * Tj + Tc; public float Vitesse { get; private set; } public float Duree { get; private set; }
    public static readonly string[] Noms = { "Rez-de-chaussée", "Premier étage", "Deuxième étage" }; public int Niveau { get; private set; } = 1; public bool Ouverte => ouvert > .5f; [NonSerialized] public Action<int> choisir; Transform[] battants; Vector3[] r0; Element[] boutons;
    Text etage, titre, mission, lieu, etat; RawImage fleche; Image[] ronds; Text[] chiffres; Vector3[] p0, q0, v0; Vector3 c0; float ouvert; GameObject ecran, touches; MaterialPropertyBlock bloc; Color emis; AudioSource moteur, voix; static AudioClip gong, ronfle; static Texture2D points; static readonly int Emis = Shader.PropertyToID("_EmissiveColor");

    void Awake()
    {
        if (!parois) parois = transform; if (parois != transform) parois.localPosition += Vector3.up * .003f; if (gaine) gaine.localPosition += Vector3.forward * .002f; /* pareil dans les deux cabines : passer de l'une à l'autre ne se voit pas ; à l'étage, le sol de la cabine et le carrelage se confondaient et clignotaient (écart d'arrêt : hypothèse) */ c0 = parois.localPosition; p0 = Pos(portes); if (vantaux is { Length: > 0 }) { v0 = Pos(vantaux); Caler(Niveau); } else q0 = Pos(palier); if (paliers != null) { battants = Battants(paliers); r0 = Pos(battants); } bloc = new(); if (cuits is { Length: > 0 }) emis = cuits[0].sharedMaterial.GetColor(Emis); if (gaine) Reposer();
        var r = Toile("Ecran_mission", new(480, 1240), new(.8752f, 1.63f, -.72f), out ecran); r.gameObject.AddComponent<Image>().color = new(.030f, .055f, .12f); Text T(float x, float y, float l, float h, int t, Color k, bool gras) { var z = Kit.Cadre("T", r, x, y, l, h); return z.Texte("", t, k, TextAnchor.UpperLeft, gras); }
        etage = T(34, 40, 412, 210, 170, Kit.Blanc, true); etage.alignment = TextAnchor.MiddleCenter; Kit.Cadre("Barre", r, 34, 280, 412, 6).Fond(Kit.Or); lieu = T(34, 310, 412, 80, 30, Kit.Or, false); titre = T(34, 396, 412, 210, 50, Kit.Blanc, true); mission = T(34, 620, 412, 430, 36, new(.80f, .87f, .97f), false); etat = T(34, 1120, 412, 60, 30, Kit.Gris, false);
        fleche = Kit.Cadre("Fleche", r, 268, 66, 158, 158).gameObject.AddComponent<RawImage>(); fleche.texture = Points(); fleche.color = Kit.Or; fleche.raycastTarget = false; fleche.gameObject.SetActive(false);
        ronds = new Image[3]; chiffres = new Text[3]; var b = Toile("Touches", new(120, 440), new(.8695f, 1.045f, -.72f), out touches); for (int k = 0; k < 3; k++) { var z = Kit.Cadre("Bouton_" + k, b, 18, 178 + 85 * (2 - k) * 2 - 170, 84, 84); ronds[k] = z.Fond(Color.clear, 42); chiffres[k] = Kit.Cadre("N", z, 0, 0, 84, 84).Texte(k.ToString(), 46, new(.05f, .06f, .08f), TextAnchor.MiddleCenter, true); }
        moteur = Source(ronfle ??= Sons.Prendre("cabine_moteur") ?? Ronfler(), true); voix = Source(gong ??= Sons.Prendre("cabine_gong") ?? Sonner(), false);
    }
    RectTransform Toile(string n, Vector2 t, Vector3 p, out GameObject o) { o = new GameObject(n, typeof(Canvas)); o.transform.SetParent(parois, false); o.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace; var r = (RectTransform)o.transform; r.sizeDelta = t; r.localScale = Vector3.one * .0005f; r.localPosition = p; r.localRotation = Quaternion.LookRotation(Vector3.right); return r; }
    AudioSource Source(AudioClip c, bool boucle) { var o = new GameObject("Son", typeof(AudioSource)); o.transform.SetParent(transform, false); o.transform.localPosition = new(0, 2.2f, 0); var s = o.GetComponent<AudioSource>(); s.clip = c; s.loop = boucle; s.playOnAwake = false; s.spatialBlend = .6f; s.volume = boucle ? 0 : .35f * Reglages.A.bruitages; return s; }
    static Vector3[] Pos(Transform[] t) { t ??= new Transform[0]; var p = new Vector3[t.Length]; for (int i = 0; i < p.Length; i++) p[i] = t[i].localPosition; return p; }

    static Transform[] Battants(Transform[] l) { var t = new Transform[l.Length * 2]; for (int i = 0; i < l.Length; i++) { t[2 * i] = l[i].Find("Gaine_vantail_G"); t[2 * i + 1] = l[i].Find("Gaine_vantail_D"); } return t; }
    /// La cabine est à cet étage : elle entraîne les portes de ce palier-là.
    public void Caler(int n)
    {
        Niveau = n; if (vantaux is not { Length: > 0 }) return; for (int i = 0; i < vantaux.Length; i++) if (vantaux[i]) vantaux[i].localPosition = v0[i]; foreach (var c in seuils) if (c) c.enabled = true; palier = new[] { vantaux[2 * n], vantaux[2 * n + 1] }; q0 = new[] { v0[2 * n], v0[2 * n + 1] }; if (barrieres is { Length: > 0 }) barrieres = new[] { barrieres[0], seuils[n] };
        var p = transform.position; p.y = n * Etg; transform.position = p; if (gaine && battants != null) Reposer();
    }
    /// À l'arrêt : le palier de l'étage, et rien d'autre dans la vraie cabine.
    void Reposer() { if (!fixe) { Defiler(0, 1, Etg, Niveau, Niveau == 2 ? 1 : Niveau + 1); return; } for (int i = 0; i < paliers.Length; i++) { paliers[i].gameObject.SetActive(i == Niveau); paliers[i].localPosition = Vector3.zero; } foreach (var v in voiles) v.gameObject.SetActive(false); foreach (var x in numeros) x.gameObject.SetActive(false); }
    /// Les trois boutons de la cabine se pressent.
    public void Commander(Action<int> f)
    {
        choisir = f; if (boutons != null) return; boutons = new Element[3]; for (int k = 0; k < 3; k++) { int q = k; var o = new GameObject("Bouton_" + k, typeof(BoxCollider)); o.transform.SetParent(parois, false); o.transform.localPosition = new(.872f, .96f + .085f * k, -.72f); o.GetComponent<BoxCollider>().size = new(.03f, .075f, .075f); var e = boutons[k] = o.AddComponent<Element>(); e.nom = Noms[k]; e.role = "Bouton de l'ascenseur"; e.geste = "Clic : y aller"; e.agir = () => choisir?.Invoke(q); }
    }
    public void Refuser(string t) { foreach (var e in boutons) e.geste = t; CancelInvoke(nameof(Redire)); Invoke(nameof(Redire), 3); } void Redire() { foreach (var e in boutons) e.geste = "Clic : y aller"; }
    public Vector3 Touche(int k) => parois.TransformPoint(.872f, .96f + .085f * k, -.72f);
    public void Allumer(int k, bool oui) => Appel(k, oui); public void Gong() => voix.Play(); public void Tourner(bool oui) { if (oui) { moteur.volume = .05f; moteur.pitch = .9f; moteur.Play(); } else moteur.Stop(); }

    /// Hors de la cabine, ni écran ni touches : rien à calculer.
    public void Vivante(bool oui) { ecran.SetActive(oui); touches.SetActive(oui); }
    public void Mission(string l, string t, string m) { lieu.text = l; titre.text = t; mission.text = m; }
    public void Etage(string e, string s) { etage.text = e; etat.text = s; Bouger(0, 0); }
    void Bouger(int sens, float t)
    {
        fleche.gameObject.SetActive(sens != 0); etage.rectTransform.sizeDelta = new(sens != 0 ? 230 : 412, 210); if (sens == 0) return; fleche.uvRect = new(0, sens > 0 ? -t * .6f : t * .6f, 1, sens);
    }
    void Appel(int k, bool allume) { ronds[k].color = allume ? new(1, .62f, .10f, .85f) : Color.clear; }

    /// 0 : fermées ; 1 : ouvertes. Le palier suit la cabine : c'est elle qui entraîne sa porte.
    public void Regler(float f)
    {
        ouvert = f; void B(Transform[] t, Vector3[] p) { for (int i = 0; i < p.Length; i++) if (t[i]) t[i].localPosition = p[i] + t[i].parent.InverseTransformVector(transform.right * ((i == 0 ? -1 : 1) * (Course * f - .0025f))); } B(portes, p0); B(palier, q0); if (battants != null) for (int i = 0; i < 2; i++) { int b = 2 * Niveau + i; if (battants[b]) battants[b].localPosition = r0[b] + battants[b].parent.InverseTransformVector(transform.right * ((i == 0 ? -1 : 1) * Course * f)); } if (barrieres != null) foreach (var c in barrieres) if (c) c.enabled = f < .9f;
    }
    public IEnumerator Bouger(bool ouvrir, float duree = 1.9f) { float a = ouvert, b = ouvrir ? 1 : 0; Sons.Jouer("cabine_porte", .55f, transform.position + Vector3.up); for (float t = 0; t < 1; t += Time.deltaTime / duree) { Regler(Mathf.Lerp(a, b, Mathf.SmoothStep(0, 1, t))); yield return null; } Regler(b); }

    // ------------------------------------------------------------------ le trajet
    /// Chemin parcouru depuis l'arrêt, t secondes après le départ : l'accélération monte, tient, puis retombe.
    public static float X(float t)
    {
        t = Mathf.Clamp(t, 0, Ta); if (t < Tj) return J * t * t * t / 6; float x1 = J * Tj * Tj * Tj / 6, v1 = J * Tj * Tj / 2, u = t - Tj; if (u < Tc) return x1 + v1 * u + A * u * u / 2; float x2 = x1 + v1 * Tc + A * Tc * Tc / 2, v2 = v1 + A * Tc; u -= Tc; return x2 + v2 * u + A * u * u / 2 - J * u * u * u / 6;
    }
    static float Acc(float t) => Mathf.Clamp(Mathf.Min(J * t, J * (Ta - t)), 0, A);
    /// D'un étage à un autre. Si la suite n'est pas prête, la croisière continue dans la gaine, sans rien montrer d'autre.
    public IEnumerator Voyage(int de, int vers, Func<bool> pret)
    {
        bool monte = vers > de; int sg = monte ? 1 : -1, nb = Mathf.Abs(vers - de), vu_ = de; Niveau = de; Regler(0); float s = 0, L = nb * Etg, t = 0, u = 0, total = 0, choc = 0; int phase = 0; Appel(vers, true); Etage(de.ToString(), Noms[de]); Defiler(0, sg, L, de, vers); for (float w = 0; w < .7f; w += Film.Dt) yield return null;
        // on ne part que quand tout est prêt et que l'image est régulière depuis presque une seconde : pendant la montée, l'ordinateur n'a plus rien d'autre à faire
        if (!Ancien && !Film.En) { etat.text = "On part dans un instant"; float h = Time.realtimeSinceStartup; while (!pret() && Time.realtimeSinceStartup - h < 90) yield return null; GC.Collect(); yield return Calme(.8f, 6); }
        moteur.Play(); float vu = 0;
        while (true)
        {
            float brut = Film.Dt; vu = vu <= 0 || Ancien || Film.En ? brut : Mathf.Lerp(vu, brut, .2f); /* une image en retard ne fait pas sauter la gaine */ float dt = Mathf.Min(Ancien ? .05f : .034f, vu), av = s, acc = 0; total += dt; if (phase == 0) { t += dt; s = X(t); acc = Acc(t); if (t >= Ta) phase = 1; }
            else if (phase == 1) { s += V * dt; if (!pret() && L - s < 2.4f + V * dt) L += Pas; if (L - s <= X(Ta)) { phase = 2; u = X(Ta) - (L - s); s = L - X(Ta - u); } }
            else { u += dt; s = L - X(Ta - u); acc = -Acc(u); if (u >= Ta) break; }
            Vitesse = dt > 0 ? (s - av) / dt : 0; Defiler(s, sg, L, de, vers); choc = Mathf.Lerp(choc, acc, dt * 9); float v = Mathf.Clamp01(Vitesse); // les parois bougent un peu autour du joueur : appui au départ, légèreté au freinage, et un balancement lent, jamais un tremblement
            parois.localPosition = !Ancien ? c0 + new Vector3(Mathf.Sin(total * 2.1f) * .0008f * v, sg * choc * .010f, 0) : c0 + new Vector3((Mathf.PerlinNoise(total * 11, 3) - .5f) * .0022f * v, sg * choc * .010f + (Mathf.PerlinNoise(total * 17, 7) - .5f) * .0016f * v, 0); int la = de + sg * Mathf.Clamp(Mathf.RoundToInt((s - (L - nb * Etg)) / Etg), 0, nb); if (la != vu_) { vu_ = la; etage.text = la.ToString(); } etat.text = monte ? "Montée" : "Descente"; Bouger(sg, total); moteur.volume = .10f * v; moteur.pitch = .55f + .45f * v; yield return null;
        }
        Duree = total; Vitesse = 0; moteur.Stop(); parois.localPosition = c0; Niveau = vers; Defiler(L, sg, L, de, vers); Eclairer(0); Etage(vers.ToString(), Noms[vers]); Appel(vers, false); voix.Play(); if (!monte) { yield return new WaitForSecondsRealtime(.45f); voix.Play(); }
    }
    /// Attend que l'image soit régulière pendant « tenue » secondes, sans dépasser « max ».
    public static IEnumerator Calme(float tenue, float max) { float h = Time.realtimeSinceStartup, bon = h; while (Time.realtimeSinceStartup - bon < tenue && Time.realtimeSinceStartup - h < max) { yield return null; if (Time.unscaledDeltaTime > .024f) bon = Time.realtimeSinceStartup; } }
    /// À l'arrêt, portes fermées, pendant que l'étage se prépare.
    public void Attendre(bool monte) { Niveau = 0; if (gaine) Reposer(); Etage("0", monte ? "On part dans un instant" : "Rez-de-chaussée"); Appel(1, monte); }
    /// Pose les morceaux de gaine autour de la cabine, après s mètres sur L.
    void Defiler(float s, int sg, float L, int de, int vers)
    {
        if (!gaine) return; float a = -sg * s, b = a + sg * L; float lum = 0; int n = sg * Mathf.RoundToInt(L / Pas), r = Mathf.CeilToInt((-2.4f - a) / Pas), bas = Mathf.Min(de, vers), haut = Mathf.Max(de, vers);
        for (int f = 0; f < paliers.Length; f++) { bool la = f >= bas && f <= haut; if (paliers[f].gameObject.activeSelf != la) paliers[f].gameObject.SetActive(la); float y = f == vers ? b : a + (f - de) * Etg; if (la) paliers[f].localPosition = Vector3.up * y; if (f == 0) continue; var nu = numeros[f - 1]; if (nu.gameObject.activeSelf != la) nu.gameObject.SetActive(la); nu.localPosition = Vector3.up * (y - Pas); }
        bool Pris(int r) { if (r is 0 or 1 || r == n || r == n + 1) return true; for (int f = bas + 1; f < haut; f++) { int k = (f - de) * 3; if (r == k || r == k + 1) return true; } return false; }
        foreach (var v in voiles) { while (Pris(r)) r++; float y = a + r * Pas; v.localPosition = Vector3.up * y; float e = (y + .62f - 1.15f) / .42f; lum += Mathf.Exp(-e * e); r++; } Eclairer(lum);
    }
    void Eclairer(float l) { if (cuits == null) return; bloc.SetVector(Emis, emis * (Color.white + new Color(.16f, .14f, .10f) * l)); /* SetColor convertirait une valeur déjà linéaire */ foreach (var c in cuits) c.SetPropertyBlock(l > .001f ? bloc : null); }

    // ------------------------------------------------------------------ afficheur et sons provisoires, calculés
    static Texture2D Points()
    {
        if (points) return points; const int n = 16, c = 10; points = new Texture2D(n * c, n * c, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
        for (int y = 0; y < n * c; y++) for (int x = 0; x < n * c; x++) { int i = x / c, j = y / c; float d = Mathf.Abs(i - 7.5f), dx = x % c - 4.5f, dy = y % c - 4.5f; bool on = j < 12 && (j >= 5 ? d <= 11.5f - j : d < 2.6f); points.SetPixel(x, y, new(1, 1, 1, dx * dx + dy * dy < 17 ? on ? 1 : .07f : 0)); } points.Apply(true); return points;
    }
    static AudioClip Sonner() { const int f = 44100; var d = new float[f * 2]; for (int i = 0; i < d.Length; i++) { float t = i / (float)f; d[i] = .5f * Mathf.Min(1, t * 400) * (Mathf.Sin(t * 2 * Mathf.PI * 659.3f) * Mathf.Exp(-t * 2.6f) + .35f * Mathf.Sin(t * 2 * Mathf.PI * 1318.5f) * Mathf.Exp(-t * 4.5f) + .12f * Mathf.Sin(t * 2 * Mathf.PI * 2637) * Mathf.Exp(-t * 9)); } var c = AudioClip.Create("Gong", d.Length, 1, f, false); c.SetData(d, 0); return c; }
    static AudioClip Ronfler()
    {
        const int f = 44100, n = f * 2, k = f / 4; var h = new System.Random(5); var b = new float[n + k]; float a = 0; for (int i = 0; i < b.Length; i++) { a += ((float)h.NextDouble() * 2 - 1 - a) * .035f; b[i] = a; } var d = new float[n];
        for (int i = 0; i < n; i++) { float t = i / (float)f, m = i < k ? i / (float)k : 1, br = i < k ? b[i] * m + b[n + i] * (1 - m) : b[i]; d[i] = br * 1.8f + .16f * Mathf.Sin(t * 2 * Mathf.PI * 98) + .10f * Mathf.Sin(t * 2 * Mathf.PI * 196) + .04f * Mathf.Sin(t * 2 * Mathf.PI * 441); } var c = AudioClip.Create("Moteur", n, 1, f, false); c.SetData(d, 0); return c;
    }
}
