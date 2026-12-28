using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Routeur Cisco ISR 4331 (fiche 30) : matières, ports GE, MGMT, console, AUX, voyants, contrôles et rendus.
public static partial class ImportCordon
{
    public static void RouteurISR4331()
    {
        F = new Fiche { dossier = "25-Routeur-Cisco-ISR4331" }; const string N = "Routeur_ISR4331"; foreach (var (de, vers, motif) in new[] { ("../Textures/", "Textures", "*.png"), ("../Blender/", "Modeles", "*.fbx") }) { string s_ = Path.GetFullPath(de + F.dossier + (vers == "Modeles" ? "/export" : "")), d_ = D + "/" + vers; Directory.CreateDirectory(d_); foreach (var x in Directory.GetFiles(s_, motif)) File.Copy(x, d_ + "/" + Path.GetFileName(x), true); } Directory.CreateDirectory(M); AssetDatabase.Refresh();
        var op = Mat("Routeur_opaque", Tex("routeur_couleur", true, true), Tex("routeur_masque", false, true), Tex("grain_detail", false, false)); string cp = M + "Acier_peint.physicMaterial"; AssetDatabase.DeleteAsset(cp); var phy = new PhysicsMaterial("Acier_peint") { dynamicFriction = .35f, staticFriction = .45f, bounciness = .1f }; AssetDatabase.CreateAsset(phy, cp);
        string nt = M + "Voyants-eteints.asset"; AssetDatabase.DeleteAsset(nt); var noir = new Texture2D(64, 1, TextureFormat.RGBAHalf, false, true); noir.SetPixels(new Color[64]); noir.Apply(); AssetDatabase.CreateAsset(noir, nt);
        var led = Mat("Voyants", null, null, null); led.SetColor("_BaseColor", new Color(.40f, .43f, .42f)); led.SetFloat("_Smoothness", .6f); led.SetTexture("_EmissiveColorMap", noir); led.SetColor("_EmissiveColor", Color.white * 2.2f); led.SetColor("_EmissiveColorLDR", Color.white); HDMaterial.ValidateMaterial(led); led.EnableKeyword("_EMISSIVE_COLOR_MAP"); EditorUtility.SetDirty(led);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler(N, N, new[] { op, op }, new[] { .30f, .10f, .008f }); var rs = g.GetComponentsInChildren<MeshRenderer>();
        foreach (var n in new[] { "avant", "caches", "capot", "arriere" }) { var dq = Decalque(n, false); foreach (var r in rs.Where(r => r.name.StartsWith("Deco_" + n))) { r.sharedMaterials = new[] { dq }; r.shadowCastingMode = ShadowCastingMode.Off; } }
        var lv = rs.Where(r => r.name.StartsWith("Voyants")).ToArray(); foreach (var r in lv) { r.sharedMaterials = new[] { led }; r.shadowCastingMode = ShadowCastingMode.Off; } var vo = g.AddComponent<VoyantsSwitch>(); vo.rendus = lv;
        Bounds B(string n) => rs.First(r => r.name == n + "_LOD0").bounds; var b = B("Routeur"); V("cote largeur", Mathf.Abs(b.size.x * 1000 - 438.15f) < .7f, $"{b.size.x * 1000:F2} mm pour 438,15 et têtes de vis"); V("cote hauteur", Mathf.Abs(b.size.y * 1000 - 44.45f) < .4f, $"{b.size.y * 1000:F2} mm pour 44,45"); V("19 pouces", Mathf.Abs(B("Equerres").size.x * 1000 - 482.6f) < .05f, $"{B("Equerres").size.x * 1000:F2} mm pour 482,6"); V("ports en +Z", b.max.z * 1000 < 14 && b.min.z * 1000 < -430, $"de {b.min.z * 1000:F1} à {b.max.z * 1000:F1} mm");
        void Port(string n, Vector3 p_, Vector3 av, Vector3 ha) { var po = new GameObject(n); po.transform.SetParent(g.transform, false); po.transform.localPosition = p_ * .001f; po.transform.localRotation = Quaternion.LookRotation(av, ha); po.AddComponent<PortRJ45>(); }
        Port("GE0", new Vector3(204.095f, 24.565f, -3.930f), new Vector3(0, 0, -1), new Vector3(0, 1, 0)); Port("GE1", new Vector3(204.095f, 20.085f, -3.930f), new Vector3(0, 0, -1), new Vector3(0, -1, 0)); Port("MGMT", new Vector3(-157.275f, 25.065f, -424.220f), new Vector3(0, 0, 1), new Vector3(0, 1, 0)); Port("Console_RJ45", new Vector3(-177.875f, 23.935f, -424.220f), new Vector3(0, 0, 1), new Vector3(0, -1, 0)); Port("AUX", new Vector3(-177.875f, 29.465f, -424.220f), new Vector3(0, 0, 1), new Vector3(0, 1, 0));
        { var c14 = new GameObject("C14").transform; c14.SetParent(g.transform, false); c14.localPosition = new Vector3(175.467f, 24.820f, -433.150f) * .001f; } // centre de la prise secteur, au ras de la face
        void Bo(float x0, float x1, float y0, float y1, float z0, float z1) => Boite(g, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), phy);
        const float LL = 219.075f; Bo(-LL, LL, 0, 44.45f, -413, -15); Bo(-LL, 176, 0, 44.45f, -15, 5); Bo(213, LL, 0, 44.45f, -15, 5); Bo(176, 213, 0, 8.5f, -15, 5); Bo(176, 213, 36, 44.45f, -15, 5); Bo(-LL, -187, 0, 44.45f, -433, -413); Bo(-148, LL, 0, 44.45f, -433, -413); Bo(-187, -148, 40, 44.45f, -433, -413); Bo(-187, -148, 0, 12, -433, -413);
        foreach (int s in new[] { -1, 1 }) Boite(g, new Vector3(s * 230, 22, 1), new Vector3(22, 42, 2), phy);
        var rb = g.AddComponent<Rigidbody>(); rb.mass = 5f; rb.isKinematic = true; /* masse : environ 5 kg, fiche revendeur */ var pre = PrefabUtility.SaveAsPrefabAsset(g, $"{D}/{N}.prefab"); Object.DestroyImmediate(g);
        var p = ((GameObject)PrefabUtility.InstantiatePrefab(pre)).transform; p.position = new Vector3(0, .1f, 0); vo = p.GetComponent<VoyantsSwitch>(); V("ports", p.GetComponentsInChildren<PortRJ45>().Length == 5, "GE 0/0/0, GE 0/0/1, MGMT, console, AUX");
        var (cam, sl, vs) = Decor(); AssetDatabase.SaveAssets(); string f = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-"); sl.transform.rotation = Quaternion.Euler(50, 145, 0);
        void Vue(string nom, Vector3 pos, Vector3 vers, float fov, int lod) { foreach (var l in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) l.ForceLOD(lod); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; Image(cam, f + nom + ".png"); }
        foreach (int i in new[] { 0, 1, 4, 5, 8 + 4, 8 + 9, 8 + 3, 8 + 8, 18, 19 }) vo.Regler(i, VoyantsSwitch.Rythme.Fixe, VoyantsSwitch.Vert); vo.Pas(0); // PWR, STAT, TEMP, FAN
        Vector3 ph = new(.75f, .95f, 1.4f), m0 = new(0, .115f, -.2f); Vue("photo", ph, m0, 17, 0); Vue("photo_lod1", ph, m0, 17, 1); Vue("photo_lod2", ph, m0, 17, 2); Vue("ports", new Vector3(.27f, .21f, .28f), new Vector3(.17f, .122f, 0), 20, 0); sl.transform.rotation = Quaternion.Euler(45, -20, 0); Vue("arriere", new Vector3(-.35f, .5f, -1.3f), new Vector3(0, .12f, -.4f), 20, 0); Vue("console", new Vector3(-.24f, .2f, -.75f), new Vector3(-.12f, .122f, -.43f), 22, 0);
        foreach (var l in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) l.ForceLOD(-1); EditorSceneManager.SaveScene(scene, D + "/Scene-validation.unity"); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
