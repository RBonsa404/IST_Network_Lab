using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Cordons RJ45 : matières, préfabriqués, contrôles et rendus de validation. Une fiche de réglages par cordon.
public static partial class ImportCordon
{
    class Fiche
    {
        public string dossier, cable; public string[] bouts; public int[] paire1; public bool relief, texte; public float arriere, largeur, rayon, masseBout, masseLineique, longueur, masse; public Action<GameObject, PhysicsMaterial> collisions;
        public float Long => arriere + .8f;
    }
    // fiche 08 : 3,5 g et la part de câble logée dans le connecteur
    static readonly Fiche F051762 = new() { dossier = "01-Cordon-Legrand-051762", cable = "Cable_051762_pose", bouts = new[] { "Connecteur_051762", "Connecteur_051762" }, paire1 = new[] { 4, 4 }, texte = true, arriere = 44.65f, largeur = 12.8f, rayon = 3, masseBout = .0035f + .042f * .04465f, masseLineique = .042f, longueur = .9107f, masse = .049f,
        collisions = (g, m) => { Boite(g, new Vector3(0, 3.3f, -10.825f), new Vector3(11.68f, 6.6f, 21.65f), m); Boite(g, new Vector3(0, 3.3f, -24.95f), new Vector3(12.8f, 9f, 6.6f), m); var c = g.AddComponent<CapsuleCollider>(); c.direction = 2; c.radius = .0043f; c.height = .021f; c.center = new Vector3(0, .0033f, -.03415f); c.sharedMaterial = m; } };
    // fiche 15 : 29 g de câble et 3 g par extrémité ; bout A en T568A (paire verte sur 1-2), bout B en T568B (paire orange)
    static readonly Fiche F45CROSS = new() { dossier = "02-Cordon-croise-StarTech-45CROSS3RD", cable = "Cable_45CROSS3RD_pose", bouts = new[] { "Connecteur_45CROSS3RD_A", "Connecteur_45CROSS3RD_B" }, paire1 = new[] { 5, 4 }, relief = true, arriere = 32.2f, largeur = 12.1f, rayon = 2.75f, masseBout = .003f, masseLineique = .029f / .8496f, longueur = .8496f, masse = .035f,
        collisions = (g, m) => { Boite(g, new Vector3(0, 3.3f, -10.825f), new Vector3(11.68f, 6.6f, 21.65f), m); Boite(g, new Vector3(0, 3.6f, -26.925f), new Vector3(12.1f, 8.8f, 10.55f), m); } };
    static Fiche F; static string D => "Assets/Equipements/" + F.dossier; static string T => D + "/Textures/"; static string M => D + "/Materiaux/";
    public static void Legrand051762() { F = F051762; Executer(); }
    public static void StarTech45CROSS3RD() { F = F45CROSS; Executer(); }
    static bool ok = true;
    [Serializable] class Bout { public string nom; public float[] position, avant, haut; }
    [Serializable] class Pose { public Bout[] bouts; }

    static void V(string nom, bool bon, string detail) { ok &= bon; Debug.Log($"CORDON {nom} {detail} {(bon ? "OK" : "ECART")}"); }

    static Texture2D Tex(string n, bool couleur, bool palette, bool normale = false)
    {
        var i = (TextureImporter)AssetImporter.GetAtPath(T + n + ".png"); if (normale) i.textureType = TextureImporterType.NormalMap;
        i.sRGBTexture = couleur; i.mipmapEnabled = !palette; i.maxTextureSize = 4096; i.alphaSource = TextureImporterAlphaSource.FromInput;
        i.filterMode = palette ? FilterMode.Point : FilterMode.Trilinear; i.anisoLevel = palette ? 0 : 8; i.wrapMode = palette ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        i.textureCompression = palette ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; i.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(T + n + ".png");
    }

    static Material Mat(string n, Texture2D c, Texture2D m, Texture2D g)
    {
        AssetDatabase.DeleteAsset(M + n + ".mat"); var a = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(a, M + n + ".mat");
        if (c) { a.SetTexture("_BaseColorMap", c); a.SetTexture("_MaskMap", m); a.SetFloat("_MetallicRemapMin", 0); a.SetFloat("_MetallicRemapMax", 1); a.SetFloat("_SmoothnessRemapMin", 0); a.SetFloat("_SmoothnessRemapMax", 1); }
        if (g) { a.SetTexture("_DetailMap", g); a.SetFloat("_UVDetail", 1); a.SetFloat("_DetailNormalScale", .35f); a.SetFloat("_DetailAlbedoScale", .5f); a.SetFloat("_DetailSmoothnessScale", .5f); a.SetFloat("_LinkDetailsWithBase", 0); a.SetVector("_UVDetailsMappingMask", new Vector4(0, 1, 0, 0)); }
        HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a); return a;
    }

    static GameObject Modele(string n)
    {
        string p = $"{D}/Modeles/{n}.fbx"; var i = (ModelImporter)AssetImporter.GetAtPath(p);
        i.materialImportMode = ModelImporterMaterialImportMode.None; i.importAnimation = false; i.importCameras = i.importLights = false; i.importNormals = ModelImporterNormals.Import; i.importTangents = ModelImporterTangents.CalculateMikk; i.isReadable = false; i.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<GameObject>(p);
    }

    static GameObject Assembler(string nom, string fbx, Material[] mats, float[] seuils)
    {
        var src = (GameObject)PrefabUtility.InstantiatePrefab(Modele(fbx)); PrefabUtility.UnpackPrefabInstance(src, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        foreach (var a in src.GetComponentsInChildren<LODGroup>()) UnityEngine.Object.DestroyImmediate(a);
        src.name = nom; var rs = src.GetComponentsInChildren<MeshRenderer>().OrderBy(r => r.name).ToArray(); var g = src.AddComponent<LODGroup>();
        foreach (var r in rs) { int n = r.GetComponent<MeshFilter>().sharedMesh.subMeshCount; r.sharedMaterials = n == 1 && Transparent(r.name) ? new[] { mats[1] } : mats.Take(n).ToArray(); }
        var niv = Enumerable.Range(0, 3).Select(k => rs.Where(r => r.name.EndsWith("LOD" + k)).ToArray()).ToArray(); g.SetLODs(niv.Select((n, k) => new LOD(seuils[k], n)).ToArray()); g.RecalculateBounds();
        V("versions allégées", niv.All(n => n.Length > 0), nom + " triangles=" + string.Join("/", niv.Select(n => n.Sum(r => { var m = r.GetComponent<MeshFilter>().sharedMesh; long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.GetIndexCount(s) / 3; return t; }))));
        return src;
    }

    static bool Transparent(string n) => n.StartsWith("Ergot_") || n.StartsWith("Volet_") || n.StartsWith("Porte_verre");
    static void Boite(GameObject g, Vector3 c, Vector3 t, PhysicsMaterial m) { var b = g.AddComponent<BoxCollider>(); b.center = c * .001f; b.size = t * .001f; b.sharedMaterial = m; }

    static void Executer()
    {
        AssetDatabase.Refresh();
        var grain = Tex("grain_detail", false, false);
        var opaque = Mat("Connecteur_opaque", Tex("connecteur_couleur", true, true), Tex("connecteur_masque", false, true), grain);
        var gaine = Mat("Gaine", Tex("gaine_couleur", true, false), Tex("gaine_masque", false, false), grain);
        if (F.relief) { gaine.SetTexture("_NormalMap", Tex("gaine_normale", false, false, true)); gaine.SetFloat("_NormalScale", 1); HDMaterial.ValidateMaterial(gaine); EditorUtility.SetDirty(gaine); }
        var pc = Mat("Polycarbonate", null, null, null);
        HDMaterial.SetSurfaceType(pc, true); pc.SetColor("_BaseColor", new Color(.90f, .93f, .96f, .09f)); pc.SetFloat("_Smoothness", .93f); pc.SetFloat("_EnableBlendModePreserveSpecularLighting", 1); pc.SetFloat("_TransparentDepthPrepassEnable", 0); pc.SetFloat("_ReceivesSSRTransparent", 1);
        pc.SetFloat("_TransparentBackfaceEnable", 1); HDMaterial.ValidateMaterial(pc); pc.SetShaderPassEnabled("ShadowCaster", false); EditorUtility.SetDirty(pc);
        AssetDatabase.DeleteAsset(M + "PVC.physicMaterial"); // hypothèse : frottement PVC usuel, aucune valeur constructeur
        var phy = new PhysicsMaterial("PVC") { dynamicFriction = .4f, staticFriction = .5f, bounciness = .05f }; AssetDatabase.CreateAsset(phy, M + "PVC.physicMaterial");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var pre = new GameObject[2];
        for (int k = 0; k < 2; k++) if (k == 1 && F.bouts[1] == F.bouts[0]) pre[1] = pre[0]; else pre[k] = Connecteur(F.bouts[k], F.paire1[k], opaque, pc, phy);
        var cable = Assembler(F.cable, F.cable, new[] { gaine }, new[] { .25f, .08f, .005f }); PrefabUtility.SaveAsPrefabAsset(cable, D + "/" + F.cable + ".prefab");
        float masse = 2 * F.masseBout + F.masseLineique * F.longueur; V("masse totale", Mathf.Abs(masse - F.masse) < .0002f, $"{masse * 1000:F2} g pour {F.masse * 1000:F0}");

        // cordon complet posé
        var pose = JsonUtility.FromJson<Pose>(File.ReadAllText(D + "/Modeles/pose.json")); var bouts = new GameObject[2];
        for (int i = 0; i < 2; i++)
        {
            var q = pose.bouts[i]; Vector3 v3(float[] a) => new Vector3(a[0], a[1], a[2]);
            bouts[i] = (GameObject)PrefabUtility.InstantiatePrefab(pre[i]); bouts[i].transform.SetPositionAndRotation(v3(q.position), Quaternion.LookRotation(v3(q.avant), v3(q.haut))); bouts[i].GetComponent<Rigidbody>().isKinematic = true;
            var arr = bouts[i].transform.TransformPoint(0, .0033f, -F.arriere * .001f); var mf = cable.GetComponentsInChildren<MeshFilter>().First(m => m.name.EndsWith("LOD0"));
            float dmin = mf.sharedMesh.vertices.Min(p => (mf.transform.TransformPoint(p) - arr).magnitude); V("jonction câble/manchon", dmin < F.rayon * .0012f, $"{q.nom} écart {dmin * 1000:F2} mm (rayon {F.rayon})");
        }
        Rendus(scene, bouts, cable); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }

    static GameObject Connecteur(string nom, int paire1, Material opaque, Material pc, PhysicsMaterial phy)
    {
        var con = Assembler(nom, nom, new[] { opaque, pc }, new[] { .10f, .02f, .003f });
        // cotes : avant = +Z, haut = +Y
        var l0 = con.GetComponentsInChildren<MeshRenderer>().First(r => r.name == nom + "_LOD0"); var b = l0.bounds; foreach (var r in con.GetComponentsInChildren<MeshRenderer>()) if (r.name.EndsWith("LOD0")) b.Encapsulate(r.bounds);
        V("cote longueur", Mathf.Abs(b.size.z * 1000 - F.Long) < .02f, $"{b.size.z * 1000:F3} mm pour {F.Long:F3}"); V("cote largeur", Mathf.Abs(b.size.x * 1000 - F.largeur) < .05f, $"{b.size.x * 1000:F3} mm pour {F.largeur:F3}");
        V("avant en +Z", Mathf.Abs(b.max.z - .0008f) < 2e-5f, $"nez à {b.max.z * 1000:F3} mm pour 0,800"); V("haut en +Y", b.max.y > .012f, $"sommet {b.max.y * 1000:F2} mm");
        // broches 1 et 2 à droite, fiche vue de l'arrière, ergot en haut ; paire marron à gauche
        var me = l0.GetComponent<MeshFilter>().sharedMesh; var uv = me.uv; var vs = me.vertices; var mx = l0.transform.localToWorldMatrix;
        float X(int c) => Enumerable.Range(0, vs.Length).Where(k => Mathf.Abs(uv[k].x - (c + .5f) / 16) < .01f).Select(k => mx.MultiplyPoint(vs[k]).x).DefaultIfEmpty(0).Average() * 1000;
        float p1 = X(paire1), ma = X(7); V("ordre des broches", p1 > 2.4f && ma < -2.4f, $"{nom} paire {(paire1 == 4 ? "orange" : "verte")} x={p1:F2} mm, marron x={ma:F2} mm");
        F.collisions(con, phy);
        var rb = con.AddComponent<Rigidbody>(); rb.mass = F.masseBout; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.interpolation = RigidbodyInterpolation.Interpolate;
        var pre = PrefabUtility.SaveAsPrefabAsset(con, $"{D}/{nom}.prefab"); UnityEngine.Object.DestroyImmediate(con); return pre;
    }

    static (Camera, Light, Volume) Decor()
    {
        var sol = GameObject.CreatePrimitive(PrimitiveType.Plane); sol.name = "Sol neutre"; sol.transform.localScale = Vector3.one * .3f; sol.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Etalonnage/Materiaux/Gris_58.mat");
        var v = new GameObject("Lumiere neutre").AddComponent<Volume>(); v.isGlobal = true; v.priority = 10; v.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Etalonnage/Lumiere-neutre.asset");
        string op = D + "/Ombres-proches.asset"; AssetDatabase.DeleteAsset(op); var pr = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(pr, op);
        var sh = pr.Add<HDShadowSettings>(true); AssetDatabase.AddObjectToAsset(sh, pr); sh.maxShadowDistance.value = 1.5f; var v2 = new GameObject("Ombres proches").AddComponent<Volume>(); v2.isGlobal = true; v2.priority = 11; v2.sharedProfile = pr;
        var s = new GameObject("Soleil"); var sl = s.AddComponent<Light>(); sl.type = LightType.Directional; var hl = s.AddComponent<HDAdditionalLightData>(); s.transform.rotation = Quaternion.Euler(50, -35, 0);
        sl.color = Color.white; sl.useColorTemperature = false; sl.lightUnit = LightUnit.Lux; sl.intensity = .5f * Mathf.PI / Mathf.Sin(50 * Mathf.Deg2Rad); sl.shadows = LightShadows.Soft; hl.SetShadowResolutionOverride(true); hl.SetShadowResolution(4096); hl.angularDiameter = 3;
        // studio photo : ciel à panneaux blancs, pour deux vues à part ; les vues en lumière neutre restent la référence des couleurs
        string cp = D + "/Studio-reflets.asset"; AssetDatabase.DeleteAsset(cp); const int N = 256; var cube = new Cubemap(N, TextureFormat.RGBAHalf, true);
        for (int f = 0; f < 6; f++)
        {
            var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float u = 2 * (x + .5f) / N - 1, w = 2 * (y + .5f) / N - 1;
                var d = (f == 0 ? new Vector3(1, -w, -u) : f == 1 ? new Vector3(-1, -w, u) : f == 2 ? new Vector3(u, 1, w) : f == 3 ? new Vector3(u, -1, -w) : f == 4 ? new Vector3(u, -w, 1) : new Vector3(-u, -w, -1)).normalized;
                float az = Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 90), el = Mathf.Asin(d.y) * Mathf.Rad2Deg;
                float l = el < 0 ? .5f : .12f; if (el > 28 && el < 58 && az > 28 && az < 62) l = 4.5f; if (el > 76) l = 3;
                px[y * N + x] = new Color(l, l, l, 1);
            }
            cube.SetPixels(px, (CubemapFace)f);
        }
        cube.Apply(true); AssetDatabase.CreateAsset(cube, cp);
        string sp = D + "/Studio.asset"; AssetDatabase.DeleteAsset(sp); var ps = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(ps, sp);
        var ve = ps.Add<VisualEnvironment>(true); AssetDatabase.AddObjectToAsset(ve, ps); ve.skyType.value = (int)SkyType.HDRI; ve.skyAmbientMode.value = SkyAmbientMode.Dynamic;
        var sky = ps.Add<HDRISky>(false); AssetDatabase.AddObjectToAsset(sky, ps); sky.hdriSky.overrideState = true; sky.hdriSky.value = cube; sky.skyIntensityMode.overrideState = true; sky.skyIntensityMode.value = SkyIntensityMode.Exposure; sky.exposure.overrideState = true; sky.exposure.value = 0; sky.multiplier.overrideState = true; sky.multiplier.value = 1; sky.updateMode.overrideState = true; sky.updateMode.value = EnvironmentUpdateMode.OnChanged;
        var vs = new GameObject("Studio").AddComponent<Volume>(); vs.isGlobal = true; vs.priority = 12; vs.sharedProfile = ps; vs.enabled = false;
        var cg = new GameObject("Camera"); cg.tag = "MainCamera"; var cam = cg.AddComponent<Camera>(); cg.AddComponent<HDAdditionalCameraData>().antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing; cam.nearClipPlane = .01f; cam.farClipPlane = 10;
        return (cam, sl, vs);
    }

    static void Rendus(UnityEngine.SceneManagement.Scene scene, GameObject[] bouts, GameObject cable)
    {
        var (cam, sl, vs) = Decor(); var cg = cam.gameObject;
        AssetDatabase.SaveAssets(); string o = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-");
        var a = bouts[0].transform; Vector3 c = a.TransformPoint(0, .004f, -.02f);
        void Vue(string nom, Vector3 pos, Vector3 vers, Vector3 haut, float fov, int lod)
        {
            foreach (var g in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) g.ForceLOD(lod);
            cg.transform.position = pos; cg.transform.rotation = Quaternion.LookRotation(vers - pos, haut); cam.fieldOfView = fov; Image(cam, o + nom + ".png");
        }
        Vue("dessus", c + a.up * .25f, c, a.right * -1, 13, 0);
        Vue("trois_quarts", c + (a.forward * .13f + a.right * .11f + a.up * .11f), c, Vector3.up, 13, 0);
        Vue("trois_quarts_lod1", c + (a.forward * .13f + a.right * .11f + a.up * .11f), c, Vector3.up, 13, 1);
        var bc = cable.GetComponentInChildren<MeshRenderer>().bounds.center; Vue("cordon", bc + new Vector3(0, .75f, -.35f), bc, Vector3.up, 38, 0);
        var t = bc; // gros plan sur le texte de la gaine, au début du câble
        if (F.texte) { var deb = a.TransformPoint(0, .0033f, -.04465f - .071f); Vue("texte", deb + a.up * .22f, deb, a.right, 13, 0); }
        else { var b2 = bouts[1].transform; Vector3 c2 = b2.TransformPoint(0, .004f, -.02f); Vue("dessus_B", c2 + b2.up * .25f, c2, b2.right * -1, 13, 0); }
        Vue("echelle_jeu", c + (a.forward * .25f + a.right * .3f + a.up * .4f), c, Vector3.up, 60, -1);
        float soleil = sl.intensity; vs.enabled = true; sl.intensity = soleil * .3f;
        Vue("studio_dessus", c + a.up * .25f, c, a.right * -1, 13, 0);
        Vue("studio_trois_quarts", c + (a.forward * .13f + a.right * .11f + a.up * .11f), c, Vector3.up, 13, 0);
        vs.enabled = false; sl.intensity = soleil;
        foreach (var g in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) g.ForceLOD(-1);
        EditorSceneManager.SaveScene(scene, D + "/Scene-validation.unity");
    }

    static void Image(Camera cam, string f)
    {
        const int W = 3840, H = 1920; var rt = new RenderTexture(W, H, 24, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB); cam.targetTexture = rt; cam.aspect = 2;
        for (int i = 0; i < 24; i++) cam.Render();
        var p = RenderTexture.GetTemporary(W / 2, H / 2, 0, rt.graphicsFormat); Graphics.Blit(rt, p); RenderTexture.active = p; var t = new Texture2D(W / 2, H / 2, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W / 2, H / 2), 0, 0); t.Apply();
        RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(p); File.WriteAllBytes(f, t.EncodeToPNG());
    }
}
