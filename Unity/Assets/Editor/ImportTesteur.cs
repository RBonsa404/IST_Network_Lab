using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Testeur Fluke MicroScanner2 MS2-100 et adaptateur distant (fiche 10) : matières, écran, touches, prises, contrôles et rendus.
public static partial class ImportCordon
{
    public static void TesteurMS2()
    {
        F = new Fiche { dossier = "10-Testeur-Fluke-MS2-100" }; AssetDatabase.Refresh(); var op = Mat("Testeur_opaque", Tex("testeur_couleur", true, true), Tex("testeur_masque", false, true), Tex("grain_detail", false, false));
        AssetDatabase.DeleteAsset(M + "ABS.physicMaterial"); var phy = new PhysicsMaterial("ABS") { dynamicFriction = .4f, staticFriction = .5f, bounciness = .1f }; AssetDatabase.CreateAsset(phy, M + "ABS.physicMaterial"); // hypothèse : frottement usuel
        var si = (TextureImporter)AssetImporter.GetAtPath(T + "ecran-segments.png"); si.isReadable = true; si.sRGBTexture = false; si.mipmapEnabled = false; si.filterMode = FilterMode.Point; si.textureCompression = TextureImporterCompression.Uncompressed; si.alphaIsTransparency = false; si.npotScale = TextureImporterNPOTScale.None; si.SaveAndReimport(); var sg = AssetDatabase.LoadAssetAtPath<Texture2D>(T + "ecran-segments.png");
        var lcd = Mat("Ecran", null, null, null); lcd.SetTexture("_BaseColorMap", sg); lcd.SetTexture("_EmissiveColorMap", sg); lcd.SetColor("_EmissiveColor", Color.white); lcd.SetColor("_EmissiveColorLDR", Color.white); lcd.SetFloat("_Smoothness", .88f); HDMaterial.ValidateMaterial(lcd); lcd.EnableKeyword("_EMISSIVE_COLOR_MAP"); EditorUtility.SetDirty(lcd);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler("Testeur_MS2-100", "Testeur_MS2-100", new[] { op, op }, new[] { .15f, .04f, .004f }); var a = Assembler("Adaptateur_MS2", "Adaptateur_MS2", new[] { op, op }, new[] { .10f, .03f, .003f });
        foreach (var (n, o) in new[] { ("deco_face", g), ("deco_dos", g), ("deco_adaptateur", a) }) { var q = Decalque(n, false); foreach (var r in o.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Deco_"))) if (n == "deco_dos" == r.name.StartsWith("Deco_dos")) { r.sharedMaterials = new[] { q }; r.shadowCastingMode = ShadowCastingMode.Off; } }
        var rs = g.GetComponentsInChildren<MeshRenderer>(); var te = g.AddComponent<TesteurCable>(); te.segments = sg; te.ecrans = rs.Where(r => r.name.StartsWith("Ecran")).ToArray(); foreach (var r in te.ecrans) { r.sharedMaterials = new[] { lcd }; r.shadowCastingMode = ShadowCastingMode.Off; }
        // chaque touche et sa sérigraphie bougent ensemble
        te.touches = new[] { "PORT", "Haut", "Bas", "MODE", "Marche" }.Select(n => { var t = new GameObject("Touche " + n).transform; t.SetParent(g.transform, false); foreach (var r in rs.Where(r => r.name.StartsWith("Touche_" + n) || r.name.StartsWith("Deco_Touche_" + n))) r.transform.SetParent(t, true); return t; }).ToArray(); V("touches", te.touches.All(t => t.childCount == 6), "cinq touches, trois niveaux et sérigraphie");
        PortRJ45 Port(GameObject o, string n, Vector3 mm, Vector3 av, Vector3 ha) { var p = new GameObject(n).AddComponent<PortRJ45>(); p.transform.SetParent(o.transform, false); p.transform.localPosition = mm * .001f; p.transform.localRotation = Quaternion.LookRotation(av, ha); return p; }
        te.port = Port(g, "RJ45", new Vector3(-14.5f, 129.22f, -13.465f), Vector3.down, Vector3.back); Port(a, "RJ45_distant", new Vector3(-16, 153.58f, -23.535f), Vector3.up, Vector3.forward).adaptateurDistant = true;
        // boîtes en cotes du modèle : x vers la droite vu de face, h hauteur, p profondeur depuis la face
        void Bo(GameObject o, float x0, float x1, float h0, float h1, float p0, float p1) => Boite(o, new Vector3(-(x0 + x1) / 2, (h0 + h1) / 2, -(p0 + p1) / 2), new Vector3(x1 - x0, h1 - h0, p1 - p0), phy);
        Bo(g, -30, 30, 4, 34, 0, 29); Bo(g, -33.5f, 33.5f, 34, 64, 0, 29); Bo(g, -36.5f, 36.5f, 64, 127.5f, 0, 29); Bo(g, -25, 25, 9, 127.5f, 29, 36); Bo(g, -36, 7.2f, 127.5f, 134, 1, 29); Bo(g, 21.8f, 36, 127.5f, 134, 1, 29); Bo(g, 7.2f, 21.8f, 127.5f, 134, 1, 11.5f); Bo(g, 7.2f, 21.8f, 127.5f, 134, 25.5f, 29); Bo(g, -30.5f, 7.2f, 134, 137, 4.5f, 28); Bo(g, -20, -11.4f, 137, 144, 15.7f, 24.3f);
        Bo(a, -29, 29, 154.6f, 161, 2, 26); Bo(a, -31, -22, 145.8f, 154.6f, 2, 26); Bo(a, -9.4f, 8.6f, 145.8f, 154.6f, 2, 30); Bo(a, 23.6f, 31, 145.8f, 154.6f, 2, 26); Bo(a, -33, 33, 136.4f, 145.8f, 1.2f, 3); Bo(a, -33.6f, -32, 134.6f, 145.6f, 4, 18); Bo(a, 32, 33.6f, 134.6f, 145.6f, 4, 18); Bo(a, -22, 22, 135.6f, 160, 32.2f, 34.4f);
        foreach (var (o, m) in new[] { (g, .318f), (a, .045f) }) { var rb = o.AddComponent<Rigidbody>(); rb.mass = m; rb.isKinematic = true; } // 363 g en tout (fiche 10) ; partage entre les deux : hypothèse
        var pg = PrefabUtility.SaveAsPrefabAsset(g, D + "/Testeur_MS2-100.prefab"); var pa = PrefabUtility.SaveAsPrefabAsset(a, D + "/Adaptateur_MS2.prefab"); Object.DestroyImmediate(g); Object.DestroyImmediate(a);

        g = (GameObject)PrefabUtility.InstantiatePrefab(pg); a = (GameObject)PrefabUtility.InstantiatePrefab(pa); te = g.GetComponent<TesteurCable>(); Physics.SyncTransforms();
        Bounds B(GameObject o) { var l = o.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.EndsWith("LOD0")).ToArray(); var b = l[0].bounds; foreach (var r in l) b.Encapsulate(r.bounds); return b; }
        var b1 = B(g); var b2 = B(a); V("largeur", Mathf.Abs(b1.size.x * 1000 - 76) < .15f, $"{b1.size.x * 1000:F2} mm pour 76"); V("hauteur, adaptateur en place", Mathf.Abs(b2.max.y * 1000 - 163) < .1f && Mathf.Abs(b1.min.y) < .0001f, $"{b2.max.y * 1000:F2} mm pour 163"); V("épaisseur", Mathf.Abs(b1.min.z * 1000 + 36) < .1f, $"{-b1.min.z * 1000:F2} mm pour 36");
        float pen = 0; foreach (var u in g.GetComponentsInChildren<Collider>()) foreach (var w in a.GetComponentsInChildren<Collider>()) if (Physics.ComputePenetration(u, u.transform.position, u.transform.rotation, w, w.transform.position, w.transform.rotation, out _, out float e)) { if (e > .0001f) Debug.Log($"CORDON contact {((BoxCollider)u).center * 1000} {((BoxCollider)w).center * 1000} {e * 1000:F2}"); pen = Mathf.Max(pen, e); } V("collisions, adaptateur rangé", pen < .0002f, $"{pen * 1000:F2} mm");
        te.Pas(0); V("éteint", !te.Allume && !te.Segment(54), "écran vide"); te.Appuyer(TesteurCable.Touche.Marche, 0); te.Pas(.1f); V("allumé, rien de branché", te.Segment(54) && te.Segment(33) && !te.Segment(5), "appareil et prise RJ45 affichés"); te.Appuyer(TesteurCable.Touche.Port, 1); te.Pas(1.1f); V("touche PORT", te.Segment(32) && !te.Segment(33), "coaxial"); te.Appuyer(TesteurCable.Touche.Mode, 2); te.Pas(2.1f); V("touche MODE", te.Segment(9), "tonalité"); te.Pas(700); V("extinction automatique", !te.Allume, "après 10 minutes"); te.Enfoncer(TesteurCable.Touche.Marche, true); V("course d'une touche", Mathf.Abs(te.touches[4].localPosition.z * 1000 + .5f) < .01f, "0,5 mm vers l'arrière"); te.Enfoncer(TesteurCable.Touche.Marche, false);

        var (cam, sl, vs) = Decor(); AssetDatabase.SaveAssets(); string f = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-"); sl.transform.rotation = Quaternion.Euler(40, 160, 0);
        void Vue(string nom, Vector3 pos, Vector3 vers, float fov, int lod) { foreach (var l in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) l.ForceLOD(lod); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; Image(cam, f + nom + ".png"); }
        Vector3 c0 = new(0, .082f, -.015f), ph = new(-.10f, .16f, .52f); Vue("eteint", ph, c0, 20, 0); te.Appuyer(TesteurCable.Touche.Marche, 0); te.Pas(.1f); Vue("photo", ph, c0, 20, 0); Vue("photo_lod1", ph, c0, 20, 1); Vue("photo_lod2", ph, c0, 20, 2); Vue("dos", new Vector3(.2f, .18f, -.5f), c0, 20, 0); a.transform.position = new Vector3(0, .06f, 0); Vue("dessus", new Vector3(-.12f, .28f, .28f), new Vector3(0, .14f, -.01f), 26, 0);
        foreach (var l in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) l.ForceLOD(-1); EditorSceneManager.SaveScene(scene, D + "/Scene-validation.unity"); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
