using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// Cherche ce qui coûte des images dans la salle : la même rotation de caméra, une partie du jeu éteinte à chaque fois. Lancer avec -profil <dossier>.
public class EssaiProfil : MonoBehaviour
{
    string d; StreamWriter j;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Lancer() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-profil"); if (i < 0) return; var o = new GameObject("EssaiProfil"); DontDestroyOnLoad(o); o.AddComponent<EssaiProfil>().d = a[i + 1]; }
    IEnumerator Start()
    {
        Directory.CreateDirectory(d); j = new StreamWriter(d + "/profil.txt"); Cabine.Directe = true; yield return new WaitForSecondsRealtime(2); SalleReseau.Entrer(20, false); while (!SalleReseau.Actif || SalleReseau.Actif.Partie == null) yield return null; yield return new WaitForSecondsRealtime(4); var s = SalleReseau.Actif; s.AllerDevant(); var jo = s.joueur; jo.bloque = true; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
        float duree = Environment.GetEnvironmentVariable("PROFIL") == "tout" ? 3 : 5;
        IEnumerator Mesurer(string n)
        {
            yield return new WaitForSecondsRealtime(.6f); var im = new List<float>(); var ft = new FrameTiming[1]; double cp = 0, cr = 0, gp = 0; int nt = 0; int gc = GC.CollectionCount(0); long mem = GC.GetTotalMemory(false); float y0 = jo.transform.eulerAngles.y; for (float t = 0; t < duree; t += Time.unscaledDeltaTime) { jo.Regarder(y0 + 360 * t / duree, 6); jo.Avancer(Vector2.zero, false, false, Time.deltaTime); yield return null; im.Add(Time.unscaledDeltaTime * 1000); FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { nt++; cp += ft[0].cpuMainThreadFrameTime; cr += ft[0].cpuRenderThreadFrameTime; gp += ft[0].gpuFrameTime; } }
            var tri = im.OrderBy(x => x).ToList(); var lents = im.Select((x, i) => (x, i)).Where(q => q.x > 15).Select(q => $"{q.i}:{q.x:F0}"); j.WriteLine($"{n} : {1000 / im.Average():F0} i/s, moitié {tri[tri.Count / 2]:F1} ms, 99 % {tri[(int)(tri.Count * .99f)]:F1} ms, pire {tri[^1]:F0}, jeu {cp / Mathf.Max(1, nt):F1}, dessin {cr / Mathf.Max(1, nt):F1}, carte {gp / Mathf.Max(1, nt):F1}, ramassages {GC.CollectionCount(0) - gc}, mémoire {(GC.GetTotalMemory(false) - mem) / 1024} Ko ; images lentes {string.Join(" ", lents.Take(30))}"); j.Flush();
        }
        IEnumerator Image(string n) { jo.Regarder(0, 6); yield return new WaitForSecondsRealtime(.7f); ScreenCapture.CaptureScreenshot(d + "/" + n + ".png"); yield return new WaitForSecondsRealtime(.3f); }
        IEnumerator Sans<T>(string n) where T : Behaviour { var l = FindObjectsByType<T>(FindObjectsSortMode.None).Where(x => x.enabled).ToList(); foreach (var x in l) x.enabled = false; yield return Mesurer($"sans {n} ({l.Count})"); foreach (var x in l) if (x) x.enabled = true; }
#if !CLUB_LEGER
        if (Environment.GetEnvironmentVariable("PROFIL") == "marques")
        {
            // construction de développement : temps de chaque tâche du fil principal
            var noms = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>(); Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(noms); var rec = new List<(string n, Unity.Profiling.ProfilerRecorder r)>();
            foreach (var h in noms) { var q = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h); if (q.UnitType != Unity.Profiling.ProfilerMarkerDataUnit.TimeNanoseconds) continue; rec.Add((q.Category + " / " + q.Name, new Unity.Profiling.ProfilerRecorder(h, 1, Unity.Profiling.ProfilerRecorderOptions.Default | Unity.Profiling.ProfilerRecorderOptions.CollectOnlyOnCurrentThread | Unity.Profiling.ProfilerRecorderOptions.StartImmediately))); }
            yield return Mesurer("mise en route"); var som = new double[rec.Count]; var fois = new double[rec.Count]; int im = 0; float y1 = jo.transform.eulerAngles.y; for (float t = 0; t < 10; t += Time.unscaledDeltaTime) { jo.Regarder(y1 + 72 * t, 6); jo.Avancer(Vector2.zero, false, false, Time.deltaTime); yield return null; im++; for (int i = 0; i < rec.Count; i++) if (rec[i].r.Count > 0) { var e = rec[i].r.GetSample(rec[i].r.Count - 1); som[i] += e.Value; fois[i] += e.Count; } }
            j.WriteLine($"{im} images, {rec.Count} tâches suivies"); foreach (var i in Enumerable.Range(0, rec.Count).OrderByDescending(i => som[i]).Take(140)) j.WriteLine($"{som[i] / im / 1e6:F3} ms  x{fois[i] / im:F1}  {rec[i].n}"); foreach (var (_, r) in rec) r.Dispose(); j.Close(); Application.Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("PROFIL") is { Length: > 0 } quoi)
        {
            // comparaisons en alternance dans la même partie : l'état de la machine (secteur, chaleur) pèse autant des deux côtés
            var rp = (UnityEngine.Rendering.HighDefinition.HDRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; var fr = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; var champ = typeof(UnityEngine.Rendering.HighDefinition.HDRenderPipelineAsset).GetField("m_RenderPipelineSettings", fr); var valide = typeof(UnityEngine.Rendering.HighDefinition.HDRenderPipelineAsset).GetMethod("OnValidate", fr);
            void Carte(bool cache, Vector4 petits) { var r = (UnityEngine.Rendering.HighDefinition.RenderPipelineSettings)champ.GetValue(rp); r.gpuResidentDrawerSettings.enableOcclusionCullingInCameras = cache; r.gpuResidentDrawerSettings.shadowSmallMeshScreenPercentages = petits; champ.SetValue(rp, r); if (valide != null) valide.Invoke(rp, null); else j.WriteLine("OnValidate absent"); }
            var vs = FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None).Where(v => v.isGlobal && v.enabled).SelectMany(v => v.profile.components.Where(c => c.active)).ToList(); var lampes = FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled).ToList(); var ombrees = lampes.Where(l => l.shadows != LightShadows.None).ToList(); var gens = FindObjectsByType<Personnage>(FindObjectsSortMode.None).SelectMany(q => q.GetComponentsInChildren<Renderer>()).Where(r => r.enabled).ToList();
            void Effet(string t, bool oui) { foreach (var c in vs) if (c.GetType().Name == t) c.active = oui; }
            var essais = new List<(string n, Action<bool> coupe)> { ("caché par les murs", o => Carte(o, Vector4.zero)), ("petites ombres", o => Carte(false, o ? new Vector4(.2f, .4f, .8f, 1.5f) : Vector4.zero)) };
            foreach (var t in vs.Select(c => c.GetType().Name).Distinct().Where(t => t is "ScreenSpaceReflection" or "ScreenSpaceAmbientOcclusion" or "Fog" or "ContactShadows" or "VolumetricClouds" or "Bloom" or "MicroShadowing")) essais.Add(("sans " + t, o => Effet(t, !o)));
            essais.Add(("sans ombre du soleil", o => { foreach (var l in ombrees) if (l && l.type == LightType.Directional) l.shadows = o ? LightShadows.None : LightShadows.Soft; })); essais.Add(($"sans ombre des {ombrees.Count(l => l.type != LightType.Directional)} lampes", o => { foreach (var l in ombrees) if (l && l.type != LightType.Directional) l.shadows = o ? LightShadows.None : LightShadows.Soft; }));
            essais.Add(($"sans les {lampes.Count(l => l.type != LightType.Directional)} lampes", o => { foreach (var l in lampes) if (l && l.type != LightType.Directional) l.enabled = !o; })); essais.Add(("sans personnages", o => { foreach (var r in gens) if (r) r.enabled = !o; }));
            if (quoi != "tout") essais = essais.Where(e => quoi.Split(',').Any(q => e.n.Contains(q))).ToList(); yield return Mesurer("mise en route"); yield return Image("avant");
            foreach (var (n, coupe) in essais) for (int k = 0; k < (quoi == "tout" ? 1 : 3); k++) { yield return Mesurer("   témoin"); coupe(true); yield return Mesurer(n); if (k == 0 && n.Length < 20) yield return Image(n); coupe(false); }
            j.Close(); Application.Quit(); yield break;
        }
#endif
        yield return Mesurer("tout, premier tour"); yield return Mesurer("tout"); yield return Sans<Sons>("sons"); yield return Sans<SalleReseau>("salle"); yield return Sans<Soir>("soir"); yield return Sans<Main>("main"); yield return Sans<CableSouple>("cordons"); yield return Sans<Branchement>("fiches"); yield return Sans<VoyantsSwitch>("voyants"); yield return Sans<Affichage>("affichage"); yield return Sans<Etages>("étages"); yield return Sans<Canvas>("écrans plats"); yield return Sans<Light>("lampes"); yield return Mesurer("tout, à la fin");
        jo.Regarder(jo.transform.eulerAngles.y, 6); j.Close(); Application.Quit();
    }
}
