using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// Sur un PC neuf, la carte graphique prépare chaque effet la première fois qu'elle le voit, et l'image se fige un instant. Les effets du jeu, relevés à l'avance, sont préparés dès le chargement, peu à peu.
public class Etats : MonoBehaviour
{
    static string Dossier => Path.Combine(Application.streamingAssetsPath, "Etats"); static readonly string releve = Environment.GetEnvironmentVariable("ETATS_RELEVE"); const int LOT = 6; // préparés par image
    GraphicsStateCollection trace; readonly List<GraphicsStateCollection> l = new(); Coroutine c;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Lancer()
    {
        if (Reunir()) return; if (string.IsNullOrEmpty(releve) && (Environment.GetEnvironmentVariable("ETATS") == "non" || !Directory.Exists(Dossier))) return; var o = new GameObject("Etats"); DontDestroyOnLoad(o); o.AddComponent<Etats>();
    }
    /// Outil : réunit les relevés d'un dossier en un seul fichier, puis quitte.
    static bool Reunir()
    {
        var d = Environment.GetEnvironmentVariable("ETATS_FUSION"); if (string.IsNullOrEmpty(d)) return false; var tout = new GraphicsStateCollection(); bool premier = true;
        foreach (var f in Directory.GetFiles(d, "*.graphicsstate").OrderBy(f => f)) { if (Path.GetFileName(f).StartsWith("tout")) continue; if (premier) { tout.LoadFromFile(f); premier = false; } else { var g = new GraphicsStateCollection(); g.LoadFromFile(f); tout.Append(g); } Debug.Log($"Etats : {Path.GetFileName(f)}, réunis {tout.variantCount} variantes, {tout.totalGraphicsStateCount} états"); }
        Debug.Log("Etats : réunion écrite " + tout.SaveToFile(Path.Combine(d, "tout.graphicsstate"))); Application.Quit(); return true;
    }
    void Awake()
    {
        if (!string.IsNullOrEmpty(releve)) { trace = new GraphicsStateCollection(); Debug.Log("Etats : relevé " + (trace.BeginTrace() ? "commencé" : "impossible")); Application.quitting += Garder; return; }
        SceneManager.sceneLoaded += Arriver;
    }
    void OnDestroy() => SceneManager.sceneLoaded -= Arriver;
    void Garder() { if (!trace) return; trace.EndTrace(); bool ok = trace.SaveToFile(releve); Debug.Log($"Etats : {trace.variantCount} variantes, {trace.totalGraphicsStateCount} états, écrits {ok}"); trace = null; }
    /// Les effets d'une scène ne sont connus qu'une fois la scène chargée : on reprend la liste à chaque arrivée.
    void Arriver(Scene s, LoadSceneMode m) { if (s.buildIndex == 0) return; if (c != null) StopCoroutine(c); c = StartCoroutine(Preparer(s.name)); }
    IEnumerator Preparer(string scene)
    {
        yield return null; foreach (var x in l) if (x) Destroy(x); l.Clear(); float h = Time.realtimeSinceStartup;
        foreach (var f in Directory.GetFiles(Dossier, "*.graphicsstate").OrderBy(f => f)) { GraphicsStateCollection g = null; try { g = new GraphicsStateCollection(); if (!g.LoadFromFile(f) || g.graphicsDeviceType != SystemInfo.graphicsDeviceType) { Destroy(g); g = null; } } catch (Exception e) { Debug.LogWarning("Etats : " + e.Message); g = null; } if (g) l.Add(g); yield return null; }
        int n = 0; foreach (var g in l) { int avant = -1; while (!g.isWarmedUp && g.completedWarmupCount != avant) { avant = g.completedWarmupCount; var j = g.WarmUpProgressively(LOT, default(JobHandle)); JobHandle.ScheduleBatchedJobs(); float t = 0; while (!j.IsCompleted && t < 5) { t += Time.unscaledDeltaTime; yield return null; } j.Complete(); yield return null; } n += g.completedWarmupCount; }
        Debug.Log($"Etats : {scene}, {n} effets prêts sur {l.Sum(g => g.totalGraphicsStateCount)} en {Time.realtimeSinceStartup - h:F1} s"); c = null;
    }
}
