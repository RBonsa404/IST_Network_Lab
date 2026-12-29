using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Fluidité automatique : quand la carte graphique ne suit plus, l'image perd un peu de finesse ; elle la retrouve dès que la carte respire. Rien ne change sur un PC qui suit.
public class Fluide : MonoBehaviour
{
    /// Part de la finesse choisie par le joueur : 1 tant que tout va bien.
    public static float Part { get; private set; } = 1; public static event Action Change;
    const float PAS = .1f, BAS = .6f, FENETRE = 1.5f; static readonly float vise = float.TryParse(Environment.GetEnvironmentVariable("FLUIDE_CIBLE"), out var c) ? c : 0; // essai : impose une cadence
    readonly FrameTiming[] ft = new FrameTiming[1]; float t, attente = 4, repos; double carte; int n, nc, lents, larges; bool monte;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Lancer() { var o = new GameObject("Fluidite"); DontDestroyOnLoad(o); o.AddComponent<Fluide>(); }
    void OnEnable() => SceneManager.sceneLoaded += Arriver; void OnDisable() => SceneManager.sceneLoaded -= Arriver;
    void Arriver(Scene s, LoadSceneMode m) { attente = 4; Vider(); } void Vider() { t = 0; carte = 0; n = nc = 0; }
    static void Mettre(float v) { v = Mathf.Clamp(v, BAS, 1); if (Mathf.Abs(v - Part) < .01f) return; Part = v; Debug.Log($"Fluidité : finesse à {v * 100:F0} % de celle choisie"); Change?.Invoke(); }

    void Update()
    {
        var A = Reglages.A; if (!A.fluide) { if (Part < 1) Mettre(1); return; } float d = Time.unscaledDeltaTime; repos -= d; if (d > .25f || !Application.isFocused) { attente = 1.5f; Vider(); return; } // un chargement, ou le jeu derrière une autre fenêtre
        if ((attente -= d) > 0) return; FrameTimingManager.CaptureFrameTimings(); t += d; n++; if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) { carte += ft[0].gpuFrameTime; nc++; } if (t < FENETRE) return;
        float image = t * 1000 / n, gpu = nc > 0 ? (float)(carte / nc) : 0; Vider(); if (gpu <= 0) return; // carte qui ne dit pas son temps : on ne touche à rien
        float hz = (float)Screen.currentResolution.refreshRateRatio.value, cadence = vise > 0 ? vise : Mathf.Min(A.ips > 0 ? A.ips : 60, hz > 20 ? hz : 60), but = 1000 / cadence;
        bool lent = image > but * 1.12f && gpu > but * .95f, large = gpu < but * .62f; lents = lent ? lents + 1 : 0; larges = large ? larges + 1 : 0;
        if (lents >= 2 && Part > BAS + .01f && A.echelle * (Part - PAS) > .44f) { if (monte) repos = 60; monte = false; Mettre(Part - PAS); lents = larges = 0; attente = .5f; }
        else if (larges >= 4 && Part < 1 && repos <= 0) { monte = true; Mettre(Part + PAS); larges = 0; attente = .5f; }
        else if (larges >= 8) monte = false;
    }
}

/// Images par seconde, en haut à droite, quand le joueur le demande.
public class Compteur : MonoBehaviour
{
    UnityEngine.UI.Text x; float t; int n;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Lancer() { var o = new GameObject("Compteur"); DontDestroyOnLoad(o); o.AddComponent<Compteur>(); }
    void Update()
    {
        bool oui = Reglages.A.compteur; if (x && x.enabled != oui) x.enabled = oui; if (!oui) return;
        if (!x) { var c = Kit.Toile("Images_par_seconde", 200); c.transform.SetParent(transform); x = Kit.Zone("Nombre", c.transform, Vector2.one, Vector2.one, new(-190, -52), new(-22, -12)).Texte("", 24, new(1, .78f, .32f), TextAnchor.MiddleRight, true); }
        t += Time.unscaledDeltaTime; n++; if (t < .5f) return; x.text = $"{n / t:F0} i/s" + (Fluide.Part < .99f ? $"  ·  {Fluide.Part * 100:F0} %" : ""); t = 0; n = 0;
    }
}
