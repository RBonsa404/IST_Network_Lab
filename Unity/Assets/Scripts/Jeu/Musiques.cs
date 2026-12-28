using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

/// Musiques, voix et clavier. Chaque lieu a son thème, qui se fond dans le suivant et s'efface derrière les voix. Une réplique retrouve sa voix par son texte : changer le texte coupe la voix, jamais de phrase fausse.
public class Musiques : MonoBehaviour
{
    static Musiques moi; readonly AudioSource[] voies = new AudioSource[2]; int la; string theme; ResourceRequest charge; string chargee; AudioSource voix, fanfare, frappe; float finFrappe; static Dictionary<string, string> table; static Affichage vue; float fort;
    public static readonly List<string> Dites = new(); // pour l'essai automatique
    public static string Theme => moi ? moi.theme : null; public static bool Parle => moi && moi.voix.isPlaying;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Naitre() { if (moi) return; var o = new GameObject("Musiques"); DontDestroyOnLoad(o); moi = o.AddComponent<Musiques>(); }
    AudioSource S(bool boucle) { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = boucle; s.spatialBlend = 0; return s; }
    void Awake() { voies[0] = S(true); voies[1] = S(true); voix = S(false); fanfare = S(false); frappe = S(true); voix.priority = 0; foreach (var v in voies) { v.ignoreListenerPause = true; v.volume = 0; v.priority = 10; } fanfare.ignoreListenerPause = true; }

    // ------------------------------------------------------------------ thèmes
    static string Vouloir(out float v)
    {
        v = .5f; if (EcranLabo.Ouvert) { v = .28f; return EcranLabo.Ouvert.EnCrise ? "mus_crise" : "mus_maison"; } if (SalleReseau.Actif) { v = .2f; return SalleReseau.Actif.EnCrise ? "mus_crise" : "mus_maison"; }
        if (!Ecrans.Actif || !Ecrans.Actif.isActiveAndEnabled) return null; if (!Ecrans.Actif.EnJeu) return "mus_accueil"; v = Ecrans.Actif.Ouvert ? .12f : .2f; return HeureJeu.Minutes > 18 * 60 + 20 ? "mus_nuit" : "mus_travail";
    }
    void Update()
    {
        float dt = Mathf.Min(.1f, Time.unscaledDeltaTime); string t = Vouloir(out float v); if (t != theme && charge == null) { theme = t; la ^= 1; voies[la].Stop(); if (t != null) { charge = Resources.LoadAsync<AudioClip>("Sons/" + t); chargee = t; } }
        if (charge != null && charge.isDone) { var c = charge.asset as AudioClip; charge = null; if (c && chargee == theme) { voies[la].clip = c; voies[la].volume = 0; voies[la].Play(); } }
        fort = Mathf.MoveTowards(fort, voix.isPlaying || fanfare.isPlaying ? .3f : 1, dt * 2); float but = v * Reglages.A.musique * fort; voies[la].volume = Mathf.MoveTowards(voies[la].volume, theme == null ? 0 : but, dt * .22f); var o = voies[la ^ 1]; o.volume = Mathf.MoveTowards(o.volume, 0, dt * .16f); if (o.volume <= 0 && o.isPlaying) o.Stop();
        fanfare.volume = .7f * Reglages.A.musique; voix.volume = Reglages.A.voix; if (frappe.isPlaying || Time.unscaledTime < finFrappe) { frappe.volume = Mathf.MoveTowards(frappe.volume, Time.unscaledTime < finFrappe ? .5f * Reglages.A.bruitages : 0, dt * 9); if (!frappe.isPlaying) { if (!frappe.clip) frappe.clip = Sons.Prendre("clavier"); if (frappe.clip) { frappe.time = Random.Range(0, frappe.clip.length * .9f); frappe.Play(); } } else if (frappe.volume <= 0) frappe.Stop(); }
    }
    /// Un morceau court, par-dessus : logo, niveau réussi, fin du prologue.
    public static void Fanfare(string n) { if (!moi) return; var c = Sons.Prendre(n); if (!c) return; moi.fanfare.Stop(); moi.fanfare.clip = c; moi.fanfare.volume = .7f * Reglages.A.musique; moi.fanfare.Play(); }
    /// Charge d'avance ce que l'ouverture fera entendre, pour qu'aucune image ne l'attende.
    public static void Preparer(string fanfare) { if (!moi) return; if (!moi.frappe.clip) moi.frappe.clip = Sons.Prendre("clavier"); if (moi.frappe.clip) moi.frappe.clip.LoadAudioData(); var c = Sons.Prendre(fanfare); if (c) c.LoadAudioData(); foreach (var n in new[] { "cable_prise_1", "cable_prise_2", "cable_prise_3" }) { var p = Resources.Load<AudioClip>("Sons/" + n); if (p) p.LoadAudioData(); } }
    /// Des touches de clavier, le temps d'une frappe.
    public static void Frapper(float duree = .22f) { if (moi) moi.finFrappe = Time.unscaledTime + duree; }
    public static bool Frappe => moi && moi.frappe.isPlaying; // pour l'essai automatique

    // ------------------------------------------------------------------ voix
    static string Net(string t) { var s = new StringBuilder(); foreach (char c in t.ToLowerInvariant()) if (char.IsLetterOrDigit(c)) s.Append(c); return s.ToString(); }
    /// Dit cette phrase si sa voix existe. Rend sa durée, 0 sinon.
    public static float Parler(string t)
    {
        if (!moi || string.IsNullOrEmpty(t)) return 0; if (table == null) { table = new(); var a = Resources.Load<TextAsset>("Sons/Voix/table"); if (a) foreach (var l in a.text.Split('\n')) { int k = l.IndexOf('\t'); if (k > 0) table[Net(l[(k + 1)..])] = l[..k]; } }
        if (!table.TryGetValue(Net(t), out var id)) return 0; if (id.StartsWith("elle_")) { if (!vue) vue = FindAnyObjectByType<Affichage>(); if (vue && vue.Heros == 1) id = "lui_" + id[5..]; } var c = Resources.Load<AudioClip>("Sons/Voix/" + id); if (!c) return 0; moi.voix.Stop(); moi.voix.clip = c; moi.voix.volume = Reglages.A.voix; moi.voix.Play(); Dites.Add(id); return c.length;
    }
    public static void Taire() { if (moi) moi.voix.Stop(); }
}
