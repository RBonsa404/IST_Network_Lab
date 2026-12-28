using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Tous les sons du jeu. Un fichier déposé dans Resources/Sons, au nom prévu par le document 27, remplace le son provisoire calculé ici.
public class Sons : MonoBehaviour
{
    const int F = 44100; static Sons moi; readonly Dictionary<string, AudioClip[]> clips = new(); AudioSource proche, ici, dehors, ronron, rue; string bruit; TesteurCable testeur; bool lu; Prologue recit; Bounds salle; AudioSource[] poses; int tour;
    PorteBattante[] portes = { }; bool[] surRue = { }; AudioLowPassFilter mur; float ouverte; float[][] angles; PorteCoffret coffret; float angleCoffret; BandeauPrises[] bandeaux = { }; bool[] fermes; PriseSecteur[] prises = { }; Transform[] fiches; ReseauClub reseau; ReseauClub.Phase phase; Joueur joueur; Main main; Dehors lieu; bool occupee; Vector3 avant; float marche, chercher = -1; int pied; string fond, air;
    public static readonly List<string> Joues = new(); // pour l'essai automatique

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Lancer() { if (moi) return; var o = new GameObject("Sons"); DontDestroyOnLoad(o); moi = o.AddComponent<Sons>(); }
    void Awake()
    {
        AudioSource S(bool boucle, float espace) { var o = new GameObject("Voie", typeof(AudioSource)); o.transform.SetParent(transform, false); var s = o.GetComponent<AudioSource>(); s.playOnAwake = false; s.loop = boucle; s.spatialBlend = espace; s.minDistance = .5f; s.maxDistance = 12; s.dopplerLevel = 0; return s; }
        proche = S(false, 0); ici = S(true, 0); dehors = S(true, 0); ronron = S(true, 1); rue = S(true, 0); mur = rue.gameObject.AddComponent<AudioLowPassFilter>(); mur.cutoffFrequency = 22000; poses = new AudioSource[6]; for (int i = 0; i < 6; i++) poses[i] = S(false, 1); foreach (var n in Noms) Clip(n);
        Volume(); Reglages.Change += Volume; Bouton.Son += Menu; Branchement.Tous += Brancher; SceneManager.sceneLoaded += Scene; chercher = .3f;
    }
    static void Volume() => AudioListener.volume = Application.isFocused || !Reglages.A.muetFond ? Reglages.A.general : 0;
    void OnDestroy() { Reglages.Change -= Volume; Bouton.Son -= Menu; Branchement.Tous -= Brancher; SceneManager.sceneLoaded -= Scene; }
    void Scene(Scene s, LoadSceneMode m) => chercher = .3f;
    void Menu(string n) => Dire(n switch { "survol" => "menu_survol", "etape" => "menu_valide", "retour" => "menu_retour", _ => "menu_clic" }, n == "survol" ? .35f : .7f);
    void Brancher(PortRJ45 p, bool mis, bool force) => Dire(mis ? "rj45_clic" : "rj45_retrait", 1, p.transform.position);

    static float Vol => Reglages.A.bruitages;
    void Dire(string n, float v, Vector3? ou = null) { var c = Clip(n); if (!c) return; if (Joues.Count < 4000) Joues.Add(n); if (ou == null) { proche.PlayOneShot(c, v * Vol); return; } var s = poses[tour++ % poses.Length]; s.transform.position = ou.Value; s.clip = c; s.volume = v * Vol; s.pitch = UnityEngine.Random.Range(.96f, 1.04f); s.Play(); }

    void Chercher()
    {
        portes = FindObjectsByType<PorteBattante>(FindObjectsSortMode.None); angles = Array.ConvertAll(portes, p => Array.ConvertAll(p.vantaux, v => v.angle)); coffret = FindAnyObjectByType<PorteCoffret>(); angleCoffret = coffret ? coffret.Angle : 0; bandeaux = FindObjectsByType<BandeauPrises>(FindObjectsSortMode.None); fermes = Array.ConvertAll(bandeaux, b => b.ferme); prises = FindObjectsByType<PriseSecteur>(FindObjectsSortMode.None); fiches = Array.ConvertAll(prises, p => p.Fiche);
        reseau = FindAnyObjectByType<ReseauClub>(); phase = reseau ? reseau.Etat : default; joueur = FindAnyObjectByType<Joueur>(); main = joueur ? joueur.GetComponent<Main>() : null; lieu = FindAnyObjectByType<Dehors>(); testeur = FindAnyObjectByType<TesteurCable>(FindObjectsInactive.Include); lu = false; recit = FindAnyObjectByType<Prologue>(); salle = default; if (recit && recit.postes.Length > 0) { salle = new Bounds(recit.postes[0].transform.position, Vector3.zero); foreach (var u in recit.postes) salle.Encapsulate(u.transform.position); salle.Expand(new Vector3(3, 6, 3)); } occupee = main && main.Occupee; if (joueur) avant = joueur.transform.position; surRue = Array.ConvertAll(portes, p => { bool a = Dedans(p.transform.position + p.transform.forward * .9f), b = Dedans(p.transform.position - p.transform.forward * .9f); return a != b; });
    }
    void Update()
    {
        if (chercher >= 0 && (chercher -= Time.unscaledDeltaTime) < 0) Chercher(); float dt = Time.unscaledDeltaTime;
        if (chercher < 0 && joueur)
        {
            for (int k = 0; k < portes.Length; k++) if (portes[k]) for (int i = 0; i < portes[k].vantaux.Length; i++) { float a = portes[k].Angle(i), b = angles[k][i]; if (b < .5f && a >= .5f) Dire("porte_ouvre", .8f, portes[k].vantaux[i].axe.position + Vector3.up); else if (b >= .5f && a < .5f) Dire("porte_ferme", .9f, portes[k].vantaux[i].axe.position + Vector3.up); angles[k][i] = a; }
            if (coffret) { float a = coffret.Angle; if (angleCoffret < .5f && a >= .5f) Dire("coffret_ouvre", .7f, coffret.porte.position); else if (angleCoffret >= .5f && a < .5f) Dire("coffret_ferme", .8f, coffret.porte.position); angleCoffret = a; }
            for (int i = 0; i < bandeaux.Length; i++) if (bandeaux[i] && bandeaux[i].ferme != fermes[i]) { fermes[i] = bandeaux[i].ferme; Dire("interrupteur", .9f, bandeaux[i].transform.position); }
            for (int i = 0; i < prises.Length; i++) if (prises[i] && prises[i].Fiche != fiches[i]) { fiches[i] = prises[i].Fiche; Dire("secteur_branche", fiches[i] ? .9f : .5f, prises[i].transform.position); }
            if (main && main.Occupee != occupee) { occupee = main.Occupee; Dire(occupee ? "cable_prise" : "cable_pose", .5f); }
            if (testeur && testeur.isActiveAndEnabled) { var l = testeur.Lue; bool la = testeur.Allume && l.branche && l.adaptateur; if (la && !lu) { bool bon = true; foreach (float x in l.ouvert) bon &= x <= 0; Dire(bon ? "testeur_bip" : "testeur_defaut", .7f, testeur.transform.position); } lu = la; }
            // un pas tous les 72 cm, comme le balancement de la tête ; un déplacement brusque n'est pas une marche
            var p = joueur.transform.position; float d = new Vector2(p.x - avant.x, p.z - avant.z).magnitude; avant = p; if (d < 4 * dt + .02f) marche += d; if (marche >= .72f) { marche -= .72f; pied ^= 1; Dire(Dedans(p) || !Nature.Gazon(p) ? "pas_carrelage" : "pas_terre", (joueur.Accroupi ? .12f : .3f) * (pied == 0 ? 1 : .88f), p); }
        }
        // les fonds : dehors selon l'heure, dedans selon la pièce
        bool jeu = joueur && (!Ecrans.Actif || Ecrans.Actif.EnJeu || SalleReseau.Actif), dd = jeu && Dedans(joueur.transform.position); string v = !jeu || dd ? null : HeureJeu.Minutes > 18 * 60 + 20 ? "amb_cour_nuit" : "amb_cour_jour", w = !dd ? null : SalleReseau.Actif ? "amb_serveurs" : recit && recit.local.Contains(joueur.transform.position + Vector3.up) ? "amb_local" : recit && salle.Contains(joueur.transform.position) ? "amb_salle" : "amb_couloir"; // la ville : à travers un mur il ne reste que le grave ; une porte ouverte sur la cour la laisse entrer
        { float o = 0; if (dd) for (int k = 0; k < portes.Length; k++) if (portes[k] && k < surRue.Length && surRue[k]) { float a = 0; for (int i = 0; i < portes[k].vantaux.Length; i++) a = Mathf.Max(a, portes[k].Angle(i)); o = Mathf.Max(o, Mathf.Clamp01(a / 70) * Mathf.Clamp01(1.15f - Vector3.Distance(portes[k].transform.position, joueur.transform.position) / 9)); } ouverte = Mathf.MoveTowards(ouverte, !dd ? 1 : .8f * o, dt * 2); mur.cutoffFrequency = 420 * Mathf.Pow(22000 / 420f, ouverte); }
        Fond(rue, jeu ? "amb_rue" : null, ref bruit, (HeureJeu.Minutes > 18 * 60 + 20 ? .07f : .16f) * Mathf.Lerp(.45f, 1, ouverte), dt); Fond(dehors, v, ref air, .5f, dt); Fond(ici, w, ref fond, SalleReseau.Actif ? .5f : .35f, dt);
        if (reseau) { var e = reseau.Etat; if (e != phase) { if (e == ReseauClub.Phase.Autotest) Dire("switch_demarre", .7f, reseau.transform.position); phase = e; } bool on = e != ReseauClub.Phase.Eteint; if (on && !ronron.isPlaying) { ronron.clip = Clip("switch_marche"); ronron.transform.position = reseau.transform.position; ronron.Play(); } ronron.volume = Mathf.MoveTowards(ronron.volume, on ? .35f * Reglages.A.ambiance : 0, dt * .25f); if (!on && ronron.volume <= 0) ronron.Stop(); } else if (ronron.isPlaying) ronron.Stop();
    }
    bool Dedans(Vector3 p) { if (!lieu) return SalleReseau.Actif; p.y += 1; foreach (var b in lieu.pieces) if (b.Contains(p)) return true; return false; }
    void Fond(AudioSource s, string veut, ref string a, float fort, float dt) { float but = veut != null && veut == a ? fort * Reglages.A.ambiance : 0; s.volume = Mathf.MoveTowards(s.volume, but, dt * .5f); if (veut != a && s.volume <= 0) { a = veut; if (a == null) s.Stop(); else { s.clip = Clip(a); s.Play(); } } }

    // ------------------------------------------------------------------ sons provisoires, calculés
    public static readonly string[] Noms = { "menu_survol", "menu_clic", "menu_valide", "rj45_clic", "rj45_retrait", "cable_prise", "cable_pose", "secteur_branche", "interrupteur", "switch_demarre", "switch_marche", "coffret_ouvre", "coffret_ferme", "porte_ouvre", "porte_ferme", "pas_carrelage", "pas_terre", "porte_verrou", "coffret_cle", "cles", "carnet", "etiquette", "chaise", "testeur_bip", "testeur_defaut", "amb_cour_jour", "amb_cour_nuit", "amb_couloir", "amb_serveurs" };
    readonly Dictionary<string, int> dernier = new();
    /// Une prise au hasard parmi celles gardées (nom, ou nom_1, nom_2…), jamais deux fois la même de suite.
    AudioClip Clip(string n)
    {
        if (!clips.TryGetValue(n, out var l)) { var p = new List<AudioClip>(); var c = Resources.Load<AudioClip>("Sons/" + n); if (c) p.Add(c); for (int i = 1; i < 13; i++) { c = Resources.Load<AudioClip>($"Sons/{n}_{i}"); if (!c) break; p.Add(c); } if (p.Count == 0) { var d = Calculer(n); c = AudioClip.Create(n, d.Length, 1, F, false); c.SetData(d, 0); p.Add(c); } clips[n] = l = p.ToArray(); }
        if (l.Length == 1) return l[0]; int k = UnityEngine.Random.Range(0, l.Length); if (dernier.TryGetValue(n, out int v) && v == k) k = (k + 1) % l.Length; dernier[n] = k; return l[k];
    }
    /// Un son livré, ou rien.
    public static AudioClip Prendre(string n) => Resources.Load<AudioClip>("Sons/" + n) is { } c && c ? c : Resources.Load<AudioClip>($"Sons/{n}_{UnityEngine.Random.Range(1, 3)}");
    public static void Jouer(string n, float v = 1, Vector3? ou = null) { if (moi) moi.Dire(n, v, ou); }
    public static float[] Calculer(string n)
    {
        var h = new System.Random(n.Length * 31 + n[0] + n[^1] * 7); float B() => (float)h.NextDouble() * 2 - 1; const float T = 2 * Mathf.PI;
        float[] Vide(float s) => new float[(int)(s * F)];
        // un choc : du bruit filtré entre deux fréquences, qui s'éteint, et des résonances du matériau
        void Choc(float[] d, float t0, float fort, float bas, float haut, float duree, params float[] modes) { float a = 0, b = 0, ka = 1 - Mathf.Exp(-T * haut / F), kb = 1 - Mathf.Exp(-T * bas / F); int i0 = (int)(t0 * F); for (int i = 0; i0 + i < d.Length && i < duree * 8 * F; i++) { float t = i / (float)F, x = B(); a += (x - a) * ka; b += (a - b) * kb; float y = (a - b) * Mathf.Exp(-t / duree) * 1.6f; foreach (var f in modes) y += .28f * Mathf.Sin(T * f * t) * Mathf.Exp(-t / (duree * 1.8f)); d[i0 + i] += y * fort * Mathf.Min(1, t * 3000); } }
        void Frotte(float[] d, float t0, float s, float fort, float bas, float haut) { float a = 0, b = 0, g = 0, ka = 1 - Mathf.Exp(-T * haut / F), kb = 1 - Mathf.Exp(-T * bas / F); int i0 = (int)(t0 * F), m = (int)(s * F); for (int i = 0; i < m && i0 + i < d.Length; i++) { a += (B() - a) * ka; b += (a - b) * kb; if (i % 700 == 0) g = .4f + .6f * (float)h.NextDouble(); d[i0 + i] += (a - b) * fort * g * Mathf.Sin(Mathf.PI * i / m); } }
        void Note(float[] d, float t0, float f, float fort, float tenue) { int i0 = (int)(t0 * F); for (int i = 0; i0 + i < d.Length; i++) { float t = i / (float)F; d[i0 + i] += fort * Mathf.Sin(T * f * t) * Mathf.Exp(-t / tenue) * Mathf.Min(1, t * 500); } }
        // un souffle continu ; la fin se fond dans le début, la boucle ne claque pas
        float[] Souffle(float s, float bas, float haut, float fort, float vague, params float[] raies) { int m = (int)(s * F), k = F; var x = new float[m + k]; float a = 0, b = 0, ka = 1 - Mathf.Exp(-T * haut / F), kb = 1 - Mathf.Exp(-T * bas / F); for (int i = 0; i < x.Length; i++) { a += (B() - a) * ka; b += (a - b) * kb; x[i] = (a - b) * fort; } var d = new float[m]; for (int i = 0; i < m; i++) { float q = i < k ? i / (float)k : 1, y = i < k ? x[i] * Mathf.Sqrt(q) + x[m + i] * Mathf.Sqrt(1 - q) : x[i], t = i / (float)m; y *= 1 - vague * (.5f + .3f * Mathf.Sin(T * 2 * t) + .2f * Mathf.Sin(T * 5 * t + 1)); foreach (var f in raies) y += .012f * Mathf.Sin(T * Mathf.Round(f * s) * t); d[i] = y; } return d; }
        float[] r;
        switch (n)
        {
            case "menu_survol": r = Vide(.08f); Note(r, 0, 1900, .10f, .012f); return r;
            case "menu_clic": r = Vide(.15f); Choc(r, 0, .35f, 400, 3500, .006f, 900); return r;
            case "menu_valide": r = Vide(.7f); Note(r, 0, 659.3f, .22f, .16f); Note(r, .09f, 987.8f, .22f, .22f); return r;
            case "rj45_clic": r = Vide(.25f); Frotte(r, 0, .05f, .25f, 1500, 7000); Choc(r, .05f, .8f, 1800, 9000, .004f, 3400, 5200); Choc(r, .062f, .4f, 900, 5000, .006f, 2100); return r;
            case "rj45_retrait": r = Vide(.3f); Choc(r, 0, .5f, 1500, 8000, .004f, 2900); Frotte(r, .03f, .12f, .4f, 1200, 6000); return r;
            case "cable_prise": r = Vide(.35f); Frotte(r, 0, .3f, .45f, 300, 2600); return r;
            case "cable_pose": r = Vide(.35f); Choc(r, .02f, .4f, 120, 1500, .02f, 240); Frotte(r, .05f, .22f, .25f, 300, 2400); return r;
            case "secteur_branche": r = Vide(.4f); Frotte(r, 0, .12f, .4f, 400, 3000); Choc(r, .12f, .9f, 150, 2600, .014f, 320, 780); return r;
            case "interrupteur": r = Vide(.2f); Choc(r, 0, .9f, 500, 5000, .006f, 1300, 2300); Choc(r, .018f, .4f, 300, 3000, .008f, 800); return r;
            case "coffret_ouvre": r = Vide(.8f); Choc(r, 0, .4f, 500, 4000, .01f, 1100); Frotte(r, .05f, .6f, .12f, 400, 1800); return r;
            case "coffret_ferme": r = Vide(.6f); Choc(r, 0, .9f, 180, 3200, .025f, 410, 960, 1730); return r;
            case "porte_ouvre": r = Vide(1); Choc(r, 0, .5f, 400, 3500, .010f, 620); Choc(r, .07f, .4f, 300, 2500, .012f, 480); Frotte(r, .12f, .7f, .10f, 250, 1200); return r;
            case "porte_ferme": r = Vide(.8f); Choc(r, 0, .9f, 60, 900, .05f, 95, 170); Choc(r, .03f, .5f, 500, 3800, .008f, 740); return r;
            case "pas_carrelage": r = Vide(.3f); Choc(r, 0, .7f, 90, 1400, .014f, 130); Choc(r, .055f, .35f, 400, 3200, .012f); return r;
            case "pas_terre": r = Vide(.35f); Choc(r, 0, .5f, 60, 700, .022f); Frotte(r, .01f, .16f, .5f, 900, 5000); return r;
            case "choc_plastique": r = Vide(.35f); Choc(r, 0, .7f, 300, 4200, .010f, 620, 1480); Choc(r, .035f, .25f, 500, 4000, .007f, 900); return r;
            case "choc_bois": r = Vide(.4f); Choc(r, 0, .8f, 90, 1900, .016f, 185, 410); Choc(r, .045f, .25f, 150, 1600, .012f, 260); return r;
            case "choc_metal": r = Vide(.7f); Choc(r, 0, .6f, 500, 7000, .008f, 1250, 2730, 4120); Note(r, 0, 1250, .07f, .09f); Note(r, 0, 2730, .045f, .07f); return r;
            case "switch_marche": return Souffle(6, 180, 2200, .30f, .05f, 118, 236, 472);
            case "switch_demarre": { r = Souffle(6, 180, 2600, .34f, 0); for (int i = 0; i < r.Length; i++) { float t = i / (float)F, m = t < .4f ? 0 : t < 1.4f ? (t - .4f) * 1.5f : Mathf.Max(0, 1.5f - (t - 1.4f) * .33f); r[i] *= m * .7f; } Choc(r, .02f, .6f, 700, 5000, .005f, 1800); return r; }
            case "ventilateur": return Souffle(5, 60, 700, .30f, .35f, 100); // air brassé, et le 100 Hz du moteur sur le secteur
            case "amb_couloir": return Souffle(8, 40, 260, .30f, .15f, 100, 200);
            case "amb_serveurs": return Souffle(8, 90, 1500, .34f, .06f, 98, 147, 196, 294);
            case "amb_cour_jour": { r = Souffle(12, 150, 900, .26f, .6f); for (int k = 0; k < 14; k++) { float t0 = .3f + 11 * (float)h.NextDouble(), f0 = 2600 + 1800 * (float)h.NextDouble(); int cris = 2 + h.Next(4); for (int c = 0; c < cris; c++) { int i0 = (int)((t0 + c * .13f) * F), m = (int)(.07f * F); float ph = 0; for (int i = 0; i < m && i0 + i < r.Length; i++) { float q = i / (float)m; ph += T * (f0 + 700 * Mathf.Sin(Mathf.PI * q)) / F; r[i0 + i] += .035f * Mathf.Sin(ph) * Mathf.Sin(Mathf.PI * q); } } } return r; }
            case "amb_cour_nuit": { r = Souffle(12, 120, 600, .16f, .4f); foreach (var (f, pas, g) in new[] { (4300f, .5f, .035f), (4750f, .75f, .022f), (3900f, 1.2f, .018f) }) for (float t0 = pas * .3f; t0 < 11.8f; t0 += pas) for (int c = 0; c < 3; c++) { int i0 = (int)((t0 + c * .035f) * F), m = (int)(.022f * F); for (int i = 0; i < m && i0 + i < r.Length; i++) r[i0 + i] += g * Mathf.Sin(T * f * i / F) * Mathf.Sin(Mathf.PI * i / m); } return r; }
        }
        return Vide(.05f);
    }
}
