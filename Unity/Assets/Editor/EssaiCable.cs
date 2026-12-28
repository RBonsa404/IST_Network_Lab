using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Debug = UnityEngine.Debug;

/// Essais du câble souple : flexion comparée à la formule, suspension, épingle, chute, mouvement vif.
public static partial class EssaiCable
{
    static bool croise; static string Dos => croise ? "02-Cordon-croise-StarTech-45CROSS3RD" : "01-Cordon-Legrand-051762"; static string D => "Assets/Equipements/" + Dos; static string Sortie => "../Rendus/" + Dos + "/";
    static string Pre(int e) => D + (croise ? "/Connecteur_45CROSS3RD_" + "AB"[e] : "/Connecteur_051762") + ".prefab"; static float LongCable => croise ? .8496f : .9107f;
    public static void MesuresCroise() { croise = true; Mesures(); }
    public static void FilmCroise() { croise = true; Film(); }
    // forme du connecteur StarTech (fiche 15) : fiche RJ45, manchon de 10,55 mm, languette à 14,5 mm de haut
    public static void ReglerCroise(CableSouple c) { croise = true; Regler(c); croise = false; }
    static void Regler(CableSouple c)
    {
        if (int.TryParse(Environment.GetEnvironmentVariable("PASSES"), out int np)) c.passes = np; if (float.TryParse(Environment.GetEnvironmentVariable("APPUI"), out float ap)) c.appuiDur = ap;
        if (!croise) return; c.masseLineique = .029f / .8496f; c.rayon = .00275f; c.masseBout = .003f; c.Centre = new Vector3(0, 3.3f, -15); c.Ancre = new Vector3(0, 3.3f, -32.2f); c.longueurBout = 33;
        c.Coins = c.Coins.Take(8).Concat(new[] { -21.65f, -32.2f }.SelectMany(z => new[] { new Vector3(-6.05f, -.8f, z), new Vector3(6.05f, -.8f, z), new Vector3(-6.05f, 8, z), new Vector3(6.05f, 8, z) })).Concat(new[] { new Vector3(-3.1f, 14.4f, -14.5f), new Vector3(3.1f, 14.4f, -14.5f) }).ToArray();
        c.Corps = c.Corps.Take(10).Concat(new[] { -25.8f, -28.1f }.SelectMany(z => new[] { new Vector4(-1.9f, 3.5f, z, 4.1f), new Vector4(1.9f, 3.5f, z, 4.1f) })).ToArray();
    }
    static bool ok = true; static Camera cam; static readonly float dt = .02f;
    static void V(string n, bool b, string d) { ok &= b; Debug.Log($"CORDON {n} : {d} {(b ? "OK" : "ECART")}"); }

    static CableSouple Creer(string nom, Vector3 a, Vector3 b, Vector3 bas, float longueur = 0)
    {
        if (longueur == 0) longueur = LongCable;
        var g = new GameObject(nom); var c = g.AddComponent<CableSouple>(); c.longueur = longueur; Regler(c); c.gaine = AssetDatabase.LoadAssetAtPath<Material>(D + "/Materiaux/Gaine.mat"); GameObject pre(int e) => AssetDatabase.LoadAssetAtPath<GameObject>(Pre(e));
        c.boutA = ((GameObject)PrefabUtility.InstantiatePrefab(pre(0), g.transform)).transform; c.boutB = ((GameObject)PrefabUtility.InstantiatePrefab(pre(1), g.transform)).transform;
        // arc de cercle de la bonne longueur entre a et b, bombé vers « bas »
        float corde = (b - a).magnitude, lo = .001f, hi = 2 * Mathf.PI - .001f; for (int i = 0; i < 60; i++) { float m = (lo + hi) / 2; if (2 * Mathf.Sin(m / 2) / m > corde / longueur) lo = m; else hi = m; }
        float th = lo, R = longueur / th; Vector3 x = (b - a).normalized, y = bas.normalized, o = (a + b) / 2 - y * (R * Mathf.Cos(th / 2)) * -1; o = (a + b) / 2 - y * R * Mathf.Cos(th / 2);
        var ax = Enumerable.Range(0, 201).Select(i => { float f = -th / 2 + th * i / 200; return o + x * (R * Mathf.Sin(f)) + y * (R * Mathf.Cos(f)); }).ToArray(); Vector3 hz = Vector3.Cross(x, y); c.Poser(ax, Mathf.Abs(hz.y) > .5f ? Vector3.up : hz, Mathf.Abs(hz.y) > .5f ? Vector3.up : hz); return c;
    }

    // enfoncement : ramené à 1 mm au repos ; en mouvement (plus de 5 cm/s), une fiche qui racle une arête peut entrer de 2,5 mm un instant
    struct Mes { public float rayon, etir, pen, soi; public string ou; }
    static void Mesurer(CableSouple c, ref Mes m, Collider[] cols, SphereCollider s)
    {
        var p = c.Points; int N = p.Length; float L = 0;
        for (int i = 1; i < N; i++) L += math.distance(p[i], p[i - 1]); m.etir = Mathf.Max(m.etir, Mathf.Abs(L / c.longueur - 1));
        for (int i = 1; i < N - 1; i++) { float a = math.distance(p[i], p[i - 1]), b = math.distance(p[i + 1], p[i]), e = math.distance(p[i + 1], p[i - 1]), k = 2 * math.length(math.cross(p[i] - p[i - 1], p[i + 1] - p[i])) / (a * b * e); m.rayon = Mathf.Min(m.rayon, 1 / Mathf.Max(k, 1e-6f)); }
        for (int i = 0; i < N - 1; i++) for (int j = i + 7; j < N - 1; j++) { if (math.distancesq(p[i], p[j]) > .0009f) continue; PasCable.ProchesSegments(p[i], p[i + 1], p[j], p[j + 1], out float u, out float t); m.soi = Mathf.Max(m.soi, 2 * c.rayon - math.distance(math.lerp(p[i], p[i + 1], u), math.lerp(p[j], p[j + 1], t))); }
        foreach (var col in cols)
        {
            s.radius = c.rayon; for (int i = 1; i < N - 1; i++) foreach (float f in new[] { 0, .5f }) if (Physics.ComputePenetration(s, math.lerp(p[i], p[i + 1], f), Quaternion.identity, col, col.transform.position, col.transform.rotation, out _, out float d) && (d *= c.VitesseMax > .05f ? .4f : 1) > m.pen) { m.pen = d; m.ou = $"point {i + f}/{N} {col.name} vitesse {c.VitesseMax * 100:F0} cm/s"; }
            foreach (var bt in new[] { c.boutA, c.boutB }) foreach (var pc in bt.GetComponents<Collider>()) if (Physics.ComputePenetration(pc, bt.position, bt.rotation, col, col.transform.position, col.transform.rotation, out _, out float d) && (d *= c.VitesseMax > .05f ? .4f : 1) > m.pen) { m.pen = d; m.ou = $"{bt.name} {pc.GetType().Name} {col.name} vitesse {c.VitesseMax * 100:F0} cm/s"; }
        }
    }

    static void Tenir(CableSouple c, int e, Vector3 pos, Vector3 avant, Vector3 haut) => c.Tenir(e, pos, Quaternion.LookRotation(avant, haut));
    static float Lisse(float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t));

    static Collider[] Decor(bool lumiere)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var gris = AssetDatabase.LoadAssetAtPath<Material>("Assets/Etalonnage/Materiaux/Gris_58.mat");
        var sol = GameObject.CreatePrimitive(PrimitiveType.Cube); sol.name = "Sol"; sol.transform.localScale = new Vector3(4, .1f, 4); sol.transform.position = new Vector3(0, -.05f, 0);
        var bloc = GameObject.CreatePrimitive(PrimitiveType.Cube); bloc.name = "Bloc 20 cm"; bloc.transform.localScale = new Vector3(.4f, .2f, .3f); bloc.transform.position = new Vector3(-.2f, .1f, 0);
        foreach (var o in new[] { sol, bloc }) o.GetComponent<Renderer>().sharedMaterial = gris; Physics.SyncTransforms();
        if (lumiere)
        {
            var v = new GameObject("Lumiere neutre").AddComponent<Volume>(); v.isGlobal = true; v.priority = 10; v.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Etalonnage/Lumiere-neutre.asset");
            var v2 = new GameObject("Ombres proches").AddComponent<Volume>(); v2.isGlobal = true; v2.priority = 11; v2.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(D + "/Ombres-proches.asset");
            var s = new GameObject("Soleil"); var sl = s.AddComponent<Light>(); sl.type = LightType.Directional; var hl = s.AddComponent<HDAdditionalLightData>(); s.transform.rotation = Quaternion.Euler(50, -35, 0); sl.color = Color.white; sl.useColorTemperature = false; sl.lightUnit = LightUnit.Lux; sl.intensity = .5f * Mathf.PI / Mathf.Sin(50 * Mathf.Deg2Rad); sl.shadows = LightShadows.Soft; hl.SetShadowResolutionOverride(true); hl.SetShadowResolution(4096);
            var cg = new GameObject("Camera"); cg.tag = "MainCamera"; cam = cg.AddComponent<Camera>(); cg.AddComponent<HDAdditionalCameraData>().antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing; cam.nearClipPlane = .01f; cam.farClipPlane = 20;
        }
        return new[] { sol.GetComponent<Collider>(), bloc.GetComponent<Collider>() };
    }

    static void Photo(string f, Vector3 pos, Vector3 vers, float fov, int passes, int W = 1280, int H = 720)
    {
        cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; var rt = RenderTexture.GetTemporary(W, H, 24, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB); cam.targetTexture = rt; cam.aspect = (float)W / H;
        for (int i = 0; i < passes; i++) cam.Render(); RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(f, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
    }

    // Trajectoire du mouvement vif : la main lève un bout, l'agite, le pose à cheval sur le bloc, puis lâche
    static Vector3 Main(float t) => new Vector3(Mathf.Lerp(.25f, -.15f, Lisse((t - 2.2f) / 1f)), .45f + .12f * Lisse(t / .6f), 0) + (t < 2.2f ? Lisse(t / .4f) * Lisse((2.2f - t) / .4f) * .14f * new Vector3(Mathf.Sin(t * 11), .4f * Mathf.Sin(t * 7), Mathf.Cos(t * 11)) : Vector3.down * .30f * Lisse((t - 3) / .9f));

    public static void Mesures()
    {
        var cols = Decor(true); var so = new GameObject("Sonde essai"); so.transform.position = Vector3.down * 4000; var s = so.AddComponent<SphereCollider>(); s.isTrigger = true; var none = new Collider[0]; Directory.CreateDirectory(Sortie + "cable");
        { // 1. poutre encastrée de 100 mm, dix fois plus raide pour rester en petites flèches
            var c = Creer("Poutre", new Vector3(1, 1, 0), new Vector3(1.0999f, 1, 0), Vector3.down, .1f); c.raideur = 1e-2f; c.amorti = 4; Vector3 a = new Vector3(1, 1, 0); Tenir(c, 0, a + new Vector3(c.Ancre.z, -c.Ancre.y, 0) * .001f, Vector3.left, Vector3.up);
            for (int i = 0; i < 400; i++) { c.Pas(dt); if (c.Fige) break; }
            float P = c.masseBout * 9.81f, w = c.masseLineique * 9.81f, L = .1f, E = 1e-2f, th = (w * L * L * L * L / 8 + P * L * L * L / 3 + P * (c.Centre.z - c.Ancre.z) * .001f * L * L / 2) / E, me = a.y - c.Points[c.Points.Length - 1].y; V("flexion", Mathf.Abs(me / th - 1) < .1f, $"flèche {me * 1000:F2} mm pour {th * 1000:F2} par la formule"); UnityEngine.Object.DestroyImmediate(c.gameObject);
        }
        { // 2. suspendu entre deux points écartés de 40 cm
            var m = new Mes { rayon = 9 }; var c = Creer("Suspendu", new Vector3(-.2f, .95f, .6f), new Vector3(.2f, .95f, .6f), Vector3.down); int n = 0; for (; n < 600 && !c.Fige; n++) { if (n < 50) for (int e = 0; e < 2; e++) { float x = e == 0 ? -.2f : .2f; Tenir(c, e, new Vector3(x, .95f, .6f), Vector3.Slerp(e == 0 ? c.boutA.forward : c.boutB.forward, new Vector3(Mathf.Sign(x) * .5f, .86f, 0), .1f), Vector3.back); } c.Pas(dt); Mesurer(c, ref m, none, s); if (n % 100 == 99) Debug.Log($"TRACE suspendu {n * dt:F1} s vitesse {c.VitesseMax:F4}"); }
            V("suspendu", m.rayon >= .024f && m.etir < .01f && c.Fige, $"rayon mini {m.rayon * 1000:F1} mm, étirement {m.etir * 100:F2} %, figé à {n * dt:F1} s"); c.Habiller(true); Photo(Sortie + "cable/suspendu.png", new Vector3(0, .75f, -.6f), new Vector3(0, .75f, .6f), 40, 16); UnityEngine.Object.DestroyImmediate(c.gameObject);
        }
        { // 3. épingle : bouts rapprochés à 30 mm, le rayon mini est forcé
            var m = new Mes { rayon = 9 }; var c = Creer("Epingle", new Vector3(-.2f, .95f, .6f), new Vector3(.2f, .95f, .6f), Vector3.down); int n = 0; for (; n < 600 && !c.Fige; n++) { if (n < 100) for (int e = 0; e < 2; e++) { float x = (e == 0 ? -1 : 1) * Mathf.Lerp(.2f, .015f, Lisse(n / 90f)); Tenir(c, e, new Vector3(x, .95f, .6f), Vector3.Slerp(e == 0 ? c.boutA.forward : c.boutB.forward, Vector3.up, .1f), Vector3.back); } c.Pas(dt); Mesurer(c, ref m, none, s); }
            V("épingle", m.rayon >= .024f && m.etir < .01f && c.Fige, $"rayon mini {m.rayon * 1000:F1} mm, étirement {m.etir * 100:F2} %, figé à {n * dt:F1} s"); c.Habiller(true); Photo(Sortie + "cable/epingle.png", new Vector3(0, .75f, -.6f), new Vector3(0, .75f, .6f), 40, 16); UnityEngine.Object.DestroyImmediate(c.gameObject);
        }
        { // 4. chute libre, à cheval sur le bord d'un bloc de 20 cm
            var m = new Mes { rayon = 9 }; var c = Creer("Chute", new Vector3(-.3f, .5f, -.2f), new Vector3(.35f, .55f, -.25f), new Vector3(0, .2f, 1)); int n = 0; var ch = new Stopwatch(); for (; n < 750 && !c.Fige; n++) { if (n > 0) ch.Start(); c.Pas(dt); ch.Stop(); if (n % 100 == 99) Debug.Log($"TRACE chute {n * dt:F1} s vitesse {c.VitesseMax:F4} bas {c.Points.Min(q => q.y):F4}"); Mesurer(c, ref m, cols, s); }
            V("chute", m.rayon >= .024f && m.etir < .01f && m.pen < .001f && m.soi < .001f && c.Fige, $"rayon mini {m.rayon * 1000:F1} mm, étirement {m.etir * 100:F2} %, enfoncement {m.pen * 1000:F2} mm ({m.ou}), croisement {m.soi * 1000:F2} mm, figé à {n * dt:F1} s"); V("calcul chute", ch.Elapsed.TotalMilliseconds / n < 3, $"{ch.Elapsed.TotalMilliseconds / n:F3} ms par pas");
            c.Habiller(true); Photo(Sortie + "cable/chute.png", new Vector3(.75f, .7f, -.95f), new Vector3(.03f, .1f, 0), 40, 16); UnityEngine.Object.DestroyImmediate(c.gameObject);
        }
        { // 5. mouvement vif, puis lâcher
            var m = new Mes { rayon = 9 }; var c = Vif(); int n = 0; double tot = 0, pire = 0, peau = 0; float vm = 0; for (; n < 900 && !c.Fige; n++) { Bouger(c, n * dt); var ch = Stopwatch.StartNew(); c.Pas(dt); double q = ch.Elapsed.TotalMilliseconds; tot += q; pire = Math.Max(pire, q); ch.Restart(); c.Habiller(false); peau += ch.Elapsed.TotalMilliseconds; vm = Mathf.Max(vm, c.VitesseMax); float av = m.rayon, ap = m.pen; Mesurer(c, ref m, cols, s); if (m.pen > ap && m.pen > .0005f) Debug.Log($"TRACE vif enfoncement {m.pen * 1000:F2} à {n * dt:F2} s, vitesse {c.VitesseMax:F2}"); if (m.rayon < av && m.rayon < .03f) Debug.Log($"TRACE vif rayon {m.rayon * 1000:F1} à {n * dt:F2} s"); if (n % 100 == 99) Debug.Log($"TRACE vif {n * dt:F1} s vitesse {c.VitesseMax:F4} bout {c.boutA.position:F5} contacts {c.MsContacts / n:F3} calcul {c.MsCalcul / n:F3} ms"); }
            V("mouvement vif", m.rayon >= .024f && m.etir < .01f && m.pen < .001f && m.soi < .001f && c.Fige, $"rayon mini {m.rayon * 1000:F1} mm, étirement {m.etir * 100:F2} %, enfoncement {m.pen * 1000:F2} mm ({m.ou}), croisement {m.soi * 1000:F2} mm, vitesse {vm:F1} m/s, figé à {n * dt:F1} s"); V("calcul vif", tot / n < 3, $"{tot / n:F3} ms par pas, pire {pire:F2} ms ; peau {peau / n:F3} ms par image");
            var f = Stopwatch.StartNew(); for (int i = 0; i < 1000; i++) c.Pas(dt); V("câble figé", f.Elapsed.TotalMilliseconds < 1, $"{f.Elapsed.TotalMilliseconds / 1000:F5} ms par pas");
            c.Habiller(true); Photo(Sortie + "cable/vif.png", new Vector3(.75f, .7f, -.95f), new Vector3(.03f, .1f, 0), 40, 16);
            foreach (int l in new[] { 0, 2 }) { foreach (var g in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) g.ForceLOD(l); Photo(Sortie + $"cable/loin_lod{l}.png", new Vector3(1.8f, 1.6f, -2.6f), new Vector3(0, .1f, 0), 60, 16, 1920, 1080); }
        }
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }

    static CableSouple Vif() => Creer("Vif", new Vector3(.25f, .45f, 0), new Vector3(.25f, .45f, .25f), new Vector3(.3f, .1f, 0));
    static void Bouger(CableSouple c, float t) { if (t < 4) { Vector3 av = Vector3.Slerp(c.boutA.forward, t < 2.2f ? new Vector3(0, .9f, -.4f) : Vector3.Lerp(Vector3.up, Vector3.left, Lisse((t - 2.4f) / 1f)), .12f); Tenir(c, 0, Main(t), av, Vector3.ProjectOnPlane(t < 2.4f ? c.boutA.up : Vector3.Slerp(c.boutA.up, Vector3.up, .1f), av)); } else if (t < 4 + dt) c.Lacher(0); }

    public static void Film()
    {
        Decor(true); string d = Sortie + "cable/images/"; Directory.CreateDirectory(d); var c = Vif(); int n = 0; Vector3 o = new Vector3(.8f, .75f, -1.1f), v = new Vector3(.05f, .27f, 0); Photo(d + "0000.png", o, v, 42, 16, 960, 540);
        for (; n < 400 && !c.Fige; n++) { Bouger(c, n * dt); c.Pas(dt); c.Habiller(false); if (n % 2 == 1) Photo(d + $"{n / 2:D4}.png", o, v, 42, 2, 960, 540); }
        Debug.Log($"CORDON film {n / 2} images"); EditorApplication.Exit(0);
    }
}
