using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Input = Entree;

/// Les réglages du joueur, gardés d'une partie à l'autre dans un fichier du dossier de l'utilisateur.
[Serializable]
public class Reglages
{
    // image
    public int rendu = -1; /* version où les réglages ont été faits : 0 légère, 1 complète */ public int niveau = -1; // -1 : choisi au premier lancement selon la machine ; 0 à 3 : bas, moyen, élevé, ultra ; 4 : personnalisé
    public int largeur, hauteur, plein = 1, ips = 60; public bool synchro = true; public bool avis; /* réglages baissés pour la machine : à dire une fois au joueur */ public float echelle = 1, champ = 62, luminosite = 1;
    public int ombres = 2, textures = 2, lissage = 2, reflets = 1, relief = 1, details = 2, personnages = 2; public bool occlusion = true, halo = true, fluide = true;
    // son
    public float general = 1, voix = 1, musique = .6f, ambiance = .8f, bruitages = .9f; public bool muetFond = true;
    // jeu
    public float souris = 1; public bool vibration = true, inverser, sousTitres = true, compteur, aide = true, flux = true, guide = true; public int tailleTexte = 1; public float fondTexte = .78f, balancement = .5f;
    public int[] touches = Array.Empty<int>();

    static Reglages a; public static Reglages A => a ??= Lire(); public static event Action Change;
    static readonly int essai = Array.IndexOf(Environment.GetCommandLineArgs(), "-qualite"); /* essais : « -qualite n » impose un niveau sans lire ni toucher les réglages du joueur */
    static string Chemin => essai >= 0 || Environment.GetEnvironmentVariable("ESSAI_VRAM") != null ? Path.Combine(Path.GetTempPath(), "istnl-essai-reglages.json") : Path.Combine(Application.persistentDataPath, "reglages.json");
    static Reglages Lire()
    {
        if (essai >= 0) { var e = new Reglages(); e.Prendre(Mathf.Clamp(int.Parse(Environment.GetCommandLineArgs()[essai + 1]), 0, 3)); e.niveau = 4; e.rendu = Rendu.Complet ? 1 : 0; e.ips = 0; e.synchro = false; e.fluide = false; return e; }
        try { if (File.Exists(Chemin)) { var r = JsonUtility.FromJson<Reglages>(File.ReadAllText(Chemin)); if (r != null) { r.touches ??= Array.Empty<int>(); if (r.niveau < 0) r.Adapter(); return r; } } } catch (Exception e) { Debug.LogWarning("Réglages illisibles, valeurs d'origine : " + e.Message); }
        var n = new Reglages(); n.Adapter(); return n;
    }
    public static void Garder() { try { var t = Chemin + ".neuf"; File.WriteAllText(t, JsonUtility.ToJson(A, true)); if (File.Exists(Chemin)) File.Replace(t, Chemin, null); else File.Move(t, Chemin); } catch (Exception e) { Debug.LogWarning("Réglages non gardés : " + e.Message); } }
    public static void Appliquer() => Change?.Invoke();

    /// Premier lancement : la beauté et la limite d'images qui conviennent à la machine. Si elles ont dû baisser, l'accueil le dit au joueur, qui reste libre de tout remonter.
    public void Adapter() { int n = Conseil(); Prendre(n); rendu = Rendu.Complet ? 1 : 0; ips = n == 0 ? 30 : n == 1 ? Rendu.Complet ? 45 : 60 : 0; avis = Rendu.Complet && n < 2; }

    /// Réglages d'origine d'un niveau : ce que chaque option vaut, du plus léger au plus beau.
    public void Prendre(int n)
    {
        niveau = n; ombres = new[] { 0, 1, 2, 3 }[n]; textures = new[] { 0, 1, 2, 2 }[n]; lissage = new[] { 0, 1, 2, 2 }[n]; reflets = n == 0 ? 0 : 1; relief = n == 0 ? 0 : 1; details = new[] { 0, 1, 2, 3 }[n]; personnages = new[] { 0, 1, 2, 2 }[n]; occlusion = halo = n >= 2; echelle = n == 0 ? .75f : n == 1 && Rendu.Complet ? .85f : 1;    }

    static bool Integree(string g) => g.Contains("intel") && !g.Contains("arc") || g.Contains("radeon(tm) graphics") || g.Contains("vega") || g.Contains("microsoft basic");
    /// Mémoire graphique en Mo ; 0 pour une puce intégrée. ESSAI_VRAM : fait semblant, pour les essais.
    public static int Memoire { get { if (int.TryParse(Environment.GetEnvironmentVariable("ESSAI_VRAM"), out var v)) return v; return Integree(SystemInfo.graphicsDeviceName.ToLowerInvariant()) ? 0 : SystemInfo.graphicsMemorySize; } }
    /// Niveau conseillé dans la version ouverte. 2,3 Go mesurés au plus beau en 1080p, et 30 images par seconde suffisent.
    public static int Conseil() { int v = Memoire; return v < 1500 || SystemInfo.systemMemorySize < 6000 ? 0 : v < 2800 ? 1 : v < 5500 ? 2 : 3; }
}

public enum Geste { Avancer, Reculer, Gauche, Droite, Courir, Accroupi, Changer, Ranger, Tourner, Carnet, Suivante, Pause, Lot }

/// Touches du clavier, modifiables. Les flèches marchent toujours, et W / A tant qu'aucun geste ne les utilise.
public static class Touches
{
    public static readonly string[] Noms = { "Avancer", "Reculer", "Aller à gauche", "Aller à droite", "Marcher vite", "S'accroupir", "Changer de bout", "Ranger et étiqueter", "Utiliser", "Ouvrir le carnet", "Parole suivante", "Pause", "Lot de cordons" };
    static readonly KeyCode[] origine = { KeyCode.Z, KeyCode.S, KeyCode.Q, KeyCode.D, KeyCode.LeftShift, KeyCode.C, KeyCode.Tab, KeyCode.R, KeyCode.E, KeyCode.N, KeyCode.Return, KeyCode.Escape, KeyCode.F };
    static readonly Dictionary<Geste, KeyCode[]> secours = new() { [Geste.Avancer] = new[] { KeyCode.UpArrow, KeyCode.W }, [Geste.Reculer] = new[] { KeyCode.DownArrow }, [Geste.Gauche] = new[] { KeyCode.LeftArrow, KeyCode.A }, [Geste.Droite] = new[] { KeyCode.RightArrow }, [Geste.Accroupi] = new[] { KeyCode.LeftControl } };
    static KeyCode[] t; static KeyCode[] T { get { if (t != null) return t; t = (KeyCode[])origine.Clone(); var g = Reglages.A.touches; if (g.Length == t.Length) for (int i = 0; i < t.Length; i++) t[i] = (KeyCode)g[i]; return t; } }
    public static KeyCode De(Geste g) => T[(int)g];
    static bool Libre(KeyCode k) => Array.IndexOf(T, k) < 0;
    public static bool Tenue(Geste g) { if (Manette.Tenue(g)) return true; if (Input.GetKey(De(g))) return true; if (secours.TryGetValue(g, out var s)) foreach (var k in s) if (Libre(k) && Input.GetKey(k)) return true; return false; }
    public static bool Appui(Geste g) { if (Manette.Appui(g)) return true; if (Input.GetKeyDown(De(g))) return true; if (secours.TryGetValue(g, out var s)) foreach (var k in s) if (Libre(k) && Input.GetKeyDown(k)) return true; return false; }
    /// Donne une touche à un geste. Si un autre l'avait, les deux échangent : aucun geste ne reste sans touche.
    public static void Donner(Geste g, KeyCode k) { int i = (int)g, j = Array.IndexOf(T, k); if (j >= 0 && j != i) T[j] = T[i]; T[i] = k; Reglages.A.touches = Array.ConvertAll(T, x => (int)x); }
    public static void Origine() { t = (KeyCode[])origine.Clone(); Reglages.A.touches = Array.Empty<int>(); }
    public static string Nom(Geste g) => Manette.Active ? Manette.Nom(g) : Nom(De(g));
    public static string Nom(KeyCode k) => k switch { KeyCode.LeftShift => "Maj gauche", KeyCode.RightShift => "Maj droite", KeyCode.LeftControl => "Ctrl gauche", KeyCode.RightControl => "Ctrl droite", KeyCode.LeftAlt => "Alt", KeyCode.Return => "Entrée", KeyCode.Escape => "Échap", KeyCode.Space => "Espace", KeyCode.Tab => "Tab", KeyCode.Backspace => "Retour", KeyCode.UpArrow => "Flèche haut", KeyCode.DownArrow => "Flèche bas", KeyCode.LeftArrow => "Flèche gauche", KeyCode.RightArrow => "Flèche droite", >= KeyCode.Alpha0 and <= KeyCode.Alpha9 => ((int)k - (int)KeyCode.Alpha0).ToString(), >= KeyCode.Keypad0 and <= KeyCode.Keypad9 => "Pavé " + ((int)k - (int)KeyCode.Keypad0), _ => k.ToString() };
}
