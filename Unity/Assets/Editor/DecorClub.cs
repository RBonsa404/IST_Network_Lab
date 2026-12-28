using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Décor du scénario : loge du gardien, horloge du hall, banderoles du concours, plaques de porte, poussière du local. À jouer après Local et avant Cuisson.
public static partial class ImportCordon
{
    const string DE = "Assets/Equipements/19-Decor/";

    static Mesh Feuille(string nom, float l, float h, int nx, int ny, System.Func<float, float, float> relief, Rect uv)
    {
        var v = new Vector3[(nx + 1) * (ny + 1)]; var t = new Vector2[v.Length]; var f = new System.Collections.Generic.List<int>(); // vue de face (+Z) : la droite du texte est du côté -X
        for (int j = 0, k = 0; j <= ny; j++) for (int i = 0; i <= nx; i++, k++) { float a = (float)i / nx, b = (float)j / ny; v[k] = new Vector3((.5f - a) * l, (b - .5f) * h, relief(a, b)); t[k] = new Vector2(uv.x + a * uv.width, uv.y + b * uv.height); if (i < nx && j < ny) f.AddRange(new[] { k, k + nx + 1, k + 1, k + 1, k + nx + 1, k + nx + 2 }); }
        var m = new Mesh { name = nom, vertices = v, uv = t, triangles = f.ToArray() }; m.RecalculateNormals(); if (m.normals[0].z < 0) { m.triangles = f.ToArray().Reverse().ToArray(); m.RecalculateNormals(); } m.RecalculateTangents(); m.RecalculateBounds(); AssetDatabase.DeleteAsset(DE + nom + ".asset"); AssetDatabase.CreateAsset(m, DE + nom + ".asset"); return m;
    }
    static Transform Plat(Transform pere, string nom, Mesh m, Material ma, Vector3 p, Quaternion q, bool ombre)
    {
        var o = new GameObject(nom); o.transform.SetParent(pere, false); o.transform.SetPositionAndRotation(p, q); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = ma; r.shadowCastingMode = ombre ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; GameObjectUtility.SetStaticEditorFlags(o, StaticEditorFlags.ReflectionProbeStatic); return o.transform;
    }

    public static void DecorClub()
    {
        F = new Fiche { dossier = "19-Decor" }; AssetDatabase.Refresh(); var op = Mat("Decor_opaque", Tex("decor_couleur", true, true), Tex("decor_masque", false, true), Tex("grain_detail", false, false)); var bois = Phy("Menuiserie", .35f, .45f, .1f); var vitre = VerreLoge();
        Material Imprime(string n, float lisse, bool deux) { var m = Mat(n, Tex(n, true, false), null, null); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", lisse); if (deux) m.SetFloat("_DoubleSidedEnable", 1); HDMaterial.ValidateMaterial(m); return m; }
        // loge : menuiserie, vitres, collisions ; porte fermée
        var lo = new GameObject("Loge"); foreach (var (n, s) in new[] { ("Loge", new[] { .3f, .1f, .01f }), ("Porte_loge", new[] { .3f, .1f, .01f }) }) { var o = Assembler(n + "_corps", n, new[] { op, op }, s); o.transform.SetParent(lo.transform, false); foreach (var r in o.GetComponentsInChildren<MeshRenderer>()) { GameObjectUtility.SetStaticEditorFlags(r.gameObject, r.name.EndsWith("LOD0") ? StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic : 0); r.receiveGI = ReceiveGI.LightProbes; } }
        void Verre(float x0, float y0, float x1, float y1, float z0, float z1) { var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "Vitre"; Object.DestroyImmediate(q.GetComponent<Collider>()); q.transform.SetParent(lo.transform, false); q.transform.localPosition = new Vector3(-(x0 + x1) / 2, (z0 + z1) / 2, -(y0 + y1) / 2) * .001f; bool cote = Mathf.Abs(x1 - x0) < 1; q.transform.localRotation = Quaternion.Euler(0, cote ? 90 : 0, 0); q.transform.localScale = new Vector3((cote ? y1 - y0 : x1 - x0) * .001f, (z1 - z0) * .001f, 1); q.GetComponent<MeshRenderer>().sharedMaterial = vitre; q.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; }
        Verre(50, 25, 775, 25, 1025, 2050); Verre(825, 25, 1575, 25, 1225, 2050); Verre(1625, 25, 2350, 25, 1025, 2050); Verre(25, 50, 25, 710, 1025, 2050); Verre(25, 853, 25, 1557, 1025, 1956);
        Boite(lo, new Vector3(-1200, 1050, -25), new Vector3(2400, 2100, 50), bois); Boite(lo, new Vector3(-25, 1050, -875), new Vector3(50, 2100, 1650), bois); Boite(lo, new Vector3(-1200, 1039, 125), new Vector3(920, 28, 250), bois); Garder(lo);
        // horloge
        var ho = new GameObject("Horloge"); var hc = Assembler("Boitier", "Horloge", new[] { op, op }, new[] { .08f, .03f, .003f }); hc.transform.SetParent(ho.transform, false); var hs = ho.AddComponent<Horloge>(); Transform Ai(string n) { var a = Assembler(n, n, new[] { op, op }, new[] { .05f, .02f, .004f }); a.transform.SetParent(ho.transform, false); return a.transform; } hs.heures = Ai("Aiguille_heures"); hs.minutes = Ai("Aiguille_minutes"); hs.secondes = Ai("Aiguille_secondes"); hs.Placer(HeureJeu.Debut); Garder(ho);

        // pose dans le club
        var scene = EditorSceneManager.OpenScene(SCENE); foreach (var x in scene.GetRootGameObjects().Where(x => x.name == "Decor")) Object.DestroyImmediate(x); var de = new GameObject("Decor").transform; Vector3 N = Vector3.forward, S = Vector3.back, E = Vector3.right, O = Vector3.left; Transform Po(string p, Vector3 pos, Vector3 av) { var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p.Contains("/") ? "Assets/Equipements/" + p + ".prefab" : DE + p + ".prefab"), de); o.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(av)); return o.transform; }
        Po("Loge", W(2.4f, 11.3f), N); Po("15-Mobilier/Bureau", W(1.0f, 11.3f + .05f + .72f), S); Po("15-Mobilier/Chaise", W(1.0f, 12.0f), N); Po("Horloge", W(2.5f, 6, 2.30f), S);
        // banderoles : bâche ondulée de 0,5 mm, tenue par des punaises en haut et en bas
        var pu = Mat("Punaise", null, null, null); pu.SetColor("_BaseColor", new Color(.55f, .56f, .57f)); pu.SetFloat("_Metallic", 1); pu.SetFloat("_Smoothness", .7f); HDMaterial.ValidateMaterial(pu); int nb = 0;
        void Banderole(string n, float l, Vector3 p, Vector3 av)
        {
            var g = new GameObject(n).transform; g.SetParent(de, false); g.SetPositionAndRotation(p, Quaternion.LookRotation(av)); int pas = Mathf.RoundToInt(l / .5f); var m = Feuille(n, l, .45f, pas * 12, 8, (a, b) => .0015f + .011f * Mathf.Pow(Mathf.Sin(a * pas * Mathf.PI), 2) * (.6f + .4f * Mathf.Sin(a * 23 + b * 4)), new Rect(0, 0, 1, 1)); var t = Plat(g, "Bache", m, Imprime(n, .42f, true), p, g.rotation, true);
            for (int i = 0; i <= pas; i++) foreach (float y in new[] { -.21f, .21f }) { float x = Mathf.Clamp((float)i / pas, .006f / l, 1 - .006f / l); var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); c.name = "Punaise"; Object.DestroyImmediate(c.GetComponent<Collider>()); c.transform.SetParent(g, false); c.transform.localPosition = new Vector3((.5f - x) * l, y, .0025f); c.transform.localRotation = Quaternion.Euler(90, 0, 0); c.transform.localScale = new Vector3(.010f, .0012f, .010f); c.GetComponent<MeshRenderer>().sharedMaterial = pu; c.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; } nb++;
        }
        Banderole("banderole_1", 4, W(13, 1, 2.51f), S); Banderole("banderole_2", 2, W(7, 3.6f, 2.52f), E); Banderole("banderole_3", 1.8f, W(8, 9.2f, 2.45f), S);
        // plaques : 400 x 75 mm, 3 mm d'épaisseur, à 1,55 m du sol, à côté de chaque porte
        var pl = Imprime("plaques", .35f, false); void Plaque(int n, Vector3 p, Vector3 av) { var g = Plat(de, "Plaque_" + n, Feuille("plaque_" + n, .40f, .075f, 1, 1, (a, b) => .003f, new Rect(0, 1 - (n * 192 + 192) / 1024f, 1, 192 / 1024f)), pl, p, Quaternion.LookRotation(av), false); g.name = "Plaque"; }
        Plaque(0, W(9.02f, 9.2f, 1.55f), S); Plaque(1, W(21.12f, 9.2f, 1.55f), S); Plaque(2, W(20.68f, 9.2f, 1.55f), S); Plaque(3, W(7.18f, 11.2f, 1.55f), N); Plaque(3, W(15.78f, 11.2f, 1.55f), N); Plaque(4, W(2.4f, 11.68f, .93f), E);
        // poussière : voile transparent posé à 0,4 mm sur le dessus du coffret et les tablettes
        var po = Mat("poussiere", Tex("poussiere", true, false), null, null); po.SetFloat("_SurfaceType", 1); po.SetFloat("_BlendMode", 0); po.SetFloat("_Smoothness", .05f); po.SetColor("_BaseColor", new Color(1, 1, 1, .8f)); po.SetFloat("_EnableBlendModePreserveSpecularLighting", 0); HDMaterial.ValidateMaterial(po); int voiles = 0;
        void Voile(string n, Bounds b, float y) { var m = Feuille("voile_" + n, b.size.x - .004f, b.size.z - .004f, 1, 1, (a, c) => 0, new Rect(.1f, .1f, Mathf.Min(.9f, b.size.x), Mathf.Min(.9f, b.size.z))); Plat(de, "Poussiere_" + n, m, po, new Vector3(b.center.x, y + .0004f, b.center.z), Quaternion.Euler(-90, 0, 0), false); voiles++; }
        var cof = Object.FindFirstObjectByType<PorteCoffret>(); var bc = cof.GetComponentsInChildren<BoxCollider>().Where(c => !c.transform.IsChildOf(cof.porte)).Select(c => c.bounds).OrderByDescending(b => b.max.y).ThenByDescending(b => b.size.x * b.size.z).First(); Voile("coffret", bc, bc.max.y);
        var et = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).First(x => x.name == "Etagere"); int k = 0; foreach (var b in et.GetComponentsInChildren<BoxCollider>().Select(c => c.bounds).Where(b => b.size.y < .05f && b.size.x * b.size.z > .08f).OrderBy(b => b.max.y)) Voile("tablette_" + ++k, b, b.max.y);
        Physics.SyncTransforms(); var lb = de.Find("Loge").GetComponentsInChildren<BoxCollider>(); int touche = lb.Sum(c => Physics.OverlapBox(c.bounds.center, c.bounds.extents - Vector3.one * .002f).Count(q => !q.transform.IsChildOf(de) && q.name != "Sol")); V("loge séparée du reste", touche == 0, touche + " contacts"); V("décor", nb == 3 && voiles >= 4, $"{nb} banderoles, {voiles} voiles de poussière");
        EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); string sor = "../Rendus/19-Decor/"; System.IO.Directory.CreateDirectory(sor); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
