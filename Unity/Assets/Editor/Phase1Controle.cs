using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Phase 1 : contrôle de l'échelle et scène de contrôle en lumière neutre.
/// Lumière réglée pour qu'une surface mate horizontale d'albédo a s'affiche à la valeur linéaire a :
/// exposition HDRP = 1 / (1,2 * 2^EV) ; ciel uniforme L = 0,7 ; soleil E.cos = 0,5.pi ; L + E.cos/pi = 1,2.
public static class Phase1Controle
{
    const string D = "Assets/Etalonnage";
    const string Scene = D + "/Scene-de-controle.unity";

    static Material Gris(string nom, float v) => Mat(nom, new Color(v, v, v, 1));

    static Material Mat(string nom, Color lineaire)
    {
        string c = $"{D}/Materiaux/{nom}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(c);
        if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, c); }
        m.SetColor("_BaseColor", lineaire.gamma);
        m.SetFloat("_Smoothness", 0); m.SetFloat("_Metallic", 0);
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static T Ajouter<T>(VolumeProfile p) where T : VolumeComponent
    {
        var c = p.Add<T>(true); c.hideFlags = HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(c, p); return c;
    }

    static GameObject Poser(string nom, Vector3 pos)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>($"{D}/Modeles/{nom}.fbx");
        var g = (GameObject)PrefabUtility.InstantiatePrefab(a);
        g.transform.position = pos;
        foreach (var r in g.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m => Gris(m.name, int.Parse(m.name.Substring(5, 2)) / 100f)).ToArray();
        return g;
    }

    static Bounds Boite(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    public static void Executer()
    {
        Directory.CreateDirectory(D + "/Materiaux"); AssetDatabase.Refresh();
        bool ok = true;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cube = Poser("Cube_1m", new Vector3(0, 0, 1.2f));
        var regle = Poser("Regle_1m", Vector3.zero);
        var mire = Poser("Mire_gris", new Vector3(0, 0, -.35f));
        foreach (var (g, d) in new[] { (cube, new Vector3(1, 1, 1)), (regle, new Vector3(1, .0052f, .04f)), (mire, new Vector3(.6f, .005f, .1f)) })
        {
            var b = Boite(g); bool bon = (b.size - d).magnitude < 1e-4f && g.transform.localScale == Vector3.one; ok &= bon;
            Debug.Log($"PHASE1 ECHELLE {g.name} {b.size.ToString("F5")} echelle={g.transform.localScale} bas={b.min.y:F5} {(bon ? "OK" : "ECART")}");
            var c = b.center; g.transform.position -= new Vector3(c.x, 0, 0); // centrer en largeur
        }

        // Mire de couleur : albédos linéaires 0,50 et 0,05 combinés, donc valeurs attendues connues.
        var couleurs = new Dictionary<string, Color> {
            ["Rouge"] = new(.5f, .05f, .05f), ["Vert"] = new(.05f, .5f, .05f), ["Bleu"] = new(.05f, .05f, .5f),
            ["Cyan"] = new(.05f, .5f, .5f), ["Magenta"] = new(.5f, .05f, .5f), ["Jaune"] = new(.5f, .5f, .05f) };
        var plages = new List<(GameObject g, Color c)>();
        foreach (var kv in couleurs)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "Mire_" + kv.Key;
            g.transform.localScale = new Vector3(.1f, .005f, .1f); g.transform.position = new Vector3(-.25f + .1f * plages.Count, .0025f, -.53f);
            g.GetComponent<Renderer>().sharedMaterial = Mat("Couleur_" + kv.Key, kv.Value); plages.Add((g, kv.Value));
        }

        var sol = GameObject.CreatePrimitive(PrimitiveType.Plane); sol.name = "Sol_gris_18"; sol.transform.localScale = Vector3.one * 2;
        sol.transform.position = new Vector3(0, -.0005f, 0);
        sol.GetComponent<Renderer>().sharedMaterial = Gris("Gris_18", .18f);

        string cp = D + "/Lumiere-neutre.asset"; AssetDatabase.DeleteAsset(cp);
        var p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, cp);
        var env = Ajouter<VisualEnvironment>(p); env.skyType.value = (int)SkyType.Gradient; env.skyAmbientMode.value = SkyAmbientMode.Dynamic;
        var ciel = Ajouter<GradientSky>(p); var l = new Color(.7f, .7f, .7f);
        ciel.top.value = l; ciel.middle.value = l; ciel.bottom.value = l; ciel.skyIntensityMode.value = SkyIntensityMode.Exposure; ciel.exposure.value = 0;
        var ex = Ajouter<Exposure>(p); ex.mode.value = ExposureMode.Fixed; ex.fixedExposure.value = 0; ex.compensation.value = 0;
        Ajouter<Tonemapping>(p).mode.value = TonemappingMode.None;
        Ajouter<Bloom>(p).intensity.value = 0; Ajouter<Vignette>(p).intensity.value = 0;
        Ajouter<MotionBlur>(p).intensity.value = 0;
        AssetDatabase.SaveAssets();
        var v = new GameObject("Lumiere neutre").AddComponent<Volume>(); v.isGlobal = true; v.priority = 10; v.sharedProfile = p;

        var s = new GameObject("Soleil"); var sl = s.AddComponent<Light>(); sl.type = LightType.Directional; s.AddComponent<HDAdditionalLightData>();
        s.transform.rotation = Quaternion.Euler(50, -35, 0);
        sl.color = Color.white; sl.useColorTemperature = false; sl.lightUnit = LightUnit.Lux;
        sl.intensity = .5f * Mathf.PI / Mathf.Sin(50 * Mathf.Deg2Rad); sl.shadows = LightShadows.Soft;

        var cg = new GameObject("Camera"); cg.tag = "MainCamera"; var cam = cg.AddComponent<Camera>(); var hd = cg.AddComponent<HDAdditionalCameraData>();
        hd.dithering = false; cam.nearClipPlane = .02f; cam.farClipPlane = 50; cam.fieldOfView = 40;
        cg.transform.position = new Vector3(.9f, 1.25f, -1.9f); cg.transform.LookAt(new Vector3(0, .25f, .45f));
        EditorSceneManager.SaveScene(scene, Scene); AssetDatabase.SaveAssets();

        var sortie = Path.GetFullPath("../Rendus/Etalonnage"); Directory.CreateDirectory(sortie);
        File.WriteAllBytes(sortie + "/scene-de-controle.png", Image(cam, 1920, 1080).EncodeToPNG());

        cg.transform.position = Boite(mire).center + Vector3.up * 1f; cg.transform.rotation = Quaternion.Euler(90, 0, 0);
        var t = Image(cam, 1920, 1080); File.WriteAllBytes(sortie + "/mire-de-dessus.png", t.EncodeToPNG());
        // Critères : gris 18 % à 4 niveaux près (c'est lui qui règle l'exposition), teinte neutre à 2 niveaux près,
        // autres gris à 10 niveaux près (HDRP/Lit n'est pas un diffuseur parfait : reflet de 4 % et diffusion de Disney).
        ok &= Mesurer("complet", cam, mire, t, true);
        foreach (var (g, c) in plages)
        {
            var e = cam.WorldToViewportPoint(g.transform.position + Vector3.up * .0025f);
            var px = t.GetPixels((int)(e.x * t.width) - 10, (int)(e.y * t.height) - 10, 20, 20);
            var lu = new Vector3(px.Average(q => q.r), px.Average(q => q.g), px.Average(q => q.b)) * 255; var att = c.gamma;
            var d = lu - new Vector3(att.r, att.g, att.b) * 255; bool bon = Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y), Mathf.Abs(d.z)) <= 10; ok &= bon;
            Debug.Log($"PHASE1 COULEUR {g.name} attendu={(new Vector3(att.r, att.g, att.b) * 255).ToString("F0")} lu={lu.ToString("F0")} {(bon ? "OK" : "ECART")}");
        }
        s.SetActive(false); Mesurer("ciel seul", cam, mire, Image(cam, 1920, 1080), false); s.SetActive(true);
        ciel.top.value = ciel.middle.value = ciel.bottom.value = Color.black;
        Mesurer("soleil seul", cam, mire, Image(cam, 1920, 1080), false);
        Debug.Log("PHASE1 CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }

    static bool Mesurer(string cas, Camera cam, GameObject mire, Texture2D t, bool juger)
    {
        bool ok = true; float avant = -1;
        var mf = mire.GetComponentInChildren<MeshFilter>(); var mr = mf.GetComponent<Renderer>();
        cam.aspect = (float)t.width / t.height; // sans cela, la visée suit la fenêtre de l'éditeur
        foreach (int i in Enumerable.Range(0, mf.sharedMesh.subMeshCount).OrderBy(k => mr.sharedMaterials[k].name))
        {
            var e = cam.WorldToViewportPoint(mf.transform.TransformPoint(mf.sharedMesh.GetSubMesh(i).bounds.center));
            var px = t.GetPixels((int)(e.x * t.width) - 10, (int)(e.y * t.height) - 10, 20, 20);
            var m = new Color(px.Average(q => q.r), px.Average(q => q.g), px.Average(q => q.b));
            float a = int.Parse(mr.sharedMaterials[i].name.Substring(5, 2)) / 100f, voulu = Mathf.LinearToGammaSpace(a) * 255, lu = m.g * 255;
            float teinte = (Mathf.Max(m.r, m.g, m.b) - Mathf.Min(m.r, m.g, m.b)) * 255;
            bool bon = teinte <= 2.05f && lu > avant && Mathf.Abs(lu - voulu) <= (Mathf.Approximately(a, .18f) ? 4 : 10); avant = lu; ok &= bon;
            Debug.Log($"PHASE1 GRIS [{cas}] albedo={a:F2} attendu={voulu:F0} lu={lu:F1} lineaire={m.linear.g:F4} teinte={teinte:F1} {(juger ? (bon ? "OK" : "ECART") : "")}");
        }
        return ok;
    }

    static Texture2D Image(Camera cam, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB); cam.targetTexture = rt;
        for (int i = 0; i < 40; i++) cam.Render(); // laisse le ciel et l'ambiance se stabiliser
        var a = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = a; cam.targetTexture = null; return t;
    }
}
