using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Switch Cisco Catalyst 9200L-24T-4G (fiche 05) : matières, 24 ports, console et MGMT à l'arrière, voyants, contrôles et rendus.
public static partial class ImportCordon
{
    public static void SwitchC9200L()
    {
        F = new Fiche { dossier = "06-Switch-Cisco-C9200L-24T-4G" }; const string N = "Switch_C9200L-24T-4G"; AssetDatabase.Refresh();
        var op = Mat("Switch_opaque", Tex("switch_couleur", true, true), Tex("switch_masque", false, true), Tex("grain_detail", false, false));
        AssetDatabase.DeleteAsset(M + "Acier_peint.physicMaterial"); var phy = new PhysicsMaterial("Acier_peint") { dynamicFriction = .35f, staticFriction = .45f, bounciness = .1f }; AssetDatabase.CreateAsset(phy, M + "Acier_peint.physicMaterial"); // hypothèse : frottement usuel
        string nt = M + "Voyants-eteints.asset"; AssetDatabase.DeleteAsset(nt); var noir = new Texture2D(64, 1, TextureFormat.RGBAHalf, false, true); noir.SetPixels(new Color[64]); noir.Apply(); AssetDatabase.CreateAsset(noir, nt);
        var led = Mat("Voyants", null, null, null); led.SetColor("_BaseColor", new Color(.50f, .54f, .57f)); led.SetFloat("_Smoothness", .6f); led.SetTexture("_EmissiveColorMap", noir); led.SetColor("_EmissiveColor", Color.white * 2.2f); led.SetColor("_EmissiveColorLDR", Color.white); HDMaterial.ValidateMaterial(led); led.EnableKeyword("_EMISSIVE_COLOR_MAP"); EditorUtility.SetDirty(led);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler(N, N, new[] { op, op }, new[] { .30f, .10f, .008f }); var rs = g.GetComponentsInChildren<MeshRenderer>();
        foreach (var n in new[] { "face", "capot", "arriere" }) { var dq = Decalque(n, false); foreach (var r in rs.Where(r => r.name.StartsWith("Deco_" + n))) { r.sharedMaterials = new[] { dq }; r.shadowCastingMode = ShadowCastingMode.Off; } }
        var lv = rs.Where(r => r.name.StartsWith("Voyants")).ToArray(); foreach (var r in lv) { r.sharedMaterials = new[] { led }; r.shadowCastingMode = ShadowCastingMode.Off; } var vo = g.AddComponent<VoyantsSwitch>(); vo.rendus = lv;
        Bounds B(string n) => rs.First(r => r.name == n + "_LOD0").bounds; var b = B("Switch"); V("cote largeur", Mathf.Abs(b.size.x * 1000 - 445) < .05f, $"{b.size.x * 1000:F2} mm pour 445"); V("cote hauteur", Mathf.Abs(b.size.y * 1000 - 44.2f) < .05f, $"{b.size.y * 1000:F2} mm pour 44 et têtes de vis"); V("cote profondeur", Mathf.Abs((5 - b.min.z * 1000) - 329) < .1f, $"{5 - b.min.z * 1000:F1} mm pour 329"); V("19 pouces", Mathf.Abs(B("Equerres").size.x * 1000 - 482.6f) < .05f, $"{B("Equerres").size.x * 1000:F2} mm pour 482,6"); V("façade en +Z", Mathf.Abs(b.max.z * 1000 - 5.6f) < .2f, $"{b.max.z * 1000:F2} mm");
        void Port(string n, float x, float y, float z, Vector3 av, Vector3 ha) { var po = new GameObject(n); po.transform.SetParent(g.transform, false); po.transform.localPosition = new Vector3(x, y, z) * .001f; po.transform.localRotation = Quaternion.LookRotation(av, ha); po.AddComponent<PortRJ45>(); }
        for (int i = 0; i < 24; i++) { int c = i / 2; float a = (c < 6 ? 195.1f + 14.04f * c : 285.3f + 14.04f * (c - 6)) - 222.5f; bool h = i % 2 == 0; Port($"Port_{i + 1:00}", -a, h ? 23.115f : 18.135f, -3.93f, Vector3.back, h ? Vector3.up : Vector3.down); }
        { var c14 = new GameObject("C16").transform; c14.SetParent(g.transform, false); c14.localPosition = new Vector3(21.5f, 22.5f, -271.55f) * .001f; } // pose du nez du connecteur C15, à fond (insertions.py)
        Port("Console_RJ45", -194, 22.115f, -274.07f, Vector3.forward, Vector3.up); Port("MGMT", -194, 17.985f, -274.07f, Vector3.forward, Vector3.down);
        // a : depuis le bord gauche de la façade ; p : profondeur depuis la façade
        void Bo(float a0, float a1, float y0, float y1, float p0, float p1) => Boite(g, new Vector3(222.5f - (a0 + a1) / 2, (y0 + y1) / 2, 5 - (p0 + p1) / 2), new Vector3(a1 - a0, y1 - y0, p1 - p0), phy);
        Bo(0, 445, 0, 44, 20, 268); Bo(0, 186.2f, 0, 44, 0, 20); Bo(364.2f, 445, 0, 44, 0, 20); Bo(274, 276.4f, 0, 44, 0, 20); Bo(186.2f, 364.2f, 34.8f, 44, 0, 20); Bo(186.2f, 364.2f, 0, 6.8f, 0, 20); Bo(0, 409, 0, 44, 268, 288); Bo(424, 445, 0, 44, 268, 288); Bo(409, 424, 34.4f, 44, 268, 288); Bo(409, 424, 0, 5.7f, 268, 288); Bo(127, 224, 2, 4.2f, 288, 329);
        foreach (int s in new[] { -1, 1 }) Boite(g, new Vector3(s * 232, 22, 1), new Vector3(18.8f, 41.6f, 2), phy);
        var rb = g.AddComponent<Rigidbody>(); rb.mass = 4.35f; rb.isKinematic = true; var pre = PrefabUtility.SaveAsPrefabAsset(g, $"{D}/{N}.prefab"); Object.DestroyImmediate(g);

        var p = ((GameObject)PrefabUtility.InstantiatePrefab(pre)).transform; p.position = new Vector3(0, .1f, 0); vo = p.GetComponent<VoyantsSwitch>(); var ports = p.GetComponentsInChildren<PortRJ45>(); V("ports", ports.Length == 26, "24, console et MGMT");
        vo.Regler(VoyantsSwitch.Systeme, VoyantsSwitch.Rythme.Clignote, VoyantsSwitch.Vert); vo.Pas(.1f); bool on = vo.Lue(VoyantsSwitch.Systeme).g > .9f; vo.Pas(.6f); V("voyant clignotant", on && vo.Lue(VoyantsSwitch.Systeme).g == 0, "allumé puis éteint"); vo.Regler(0, VoyantsSwitch.Rythme.Lent, VoyantsSwitch.Vert); vo.Pas(2.05f); on = vo.Lue(0).g > .9f; vo.Pas(2.15f); V("voyant 1 000 Mb/s", on && vo.Lue(0).g == 0, "100 ms sur 2 s"); vo.Eteindre(); vo.Pas(0);

        var (cam, sl, vs) = Decor(); AssetDatabase.SaveAssets(); string f = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-"); sl.transform.rotation = Quaternion.Euler(50, 145, 0);
        void Vue(string nom, Vector3 pos, Vector3 vers, float fov, int lod) { foreach (var l in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) l.ForceLOD(lod); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; Image(cam, f + nom + ".png"); }
        Vector3 ph = new(.62f, .85f, 1.35f), m0 = new(0, .115f, -.11f); Vue("photo", ph, m0, 14, 0); Vue("photo_lod1", ph, m0, 14, 1); Vue("photo_lod2", ph, m0, 14, 2); Vue("face", new Vector3(0, .122f, 1.2f), new Vector3(0, .122f, 0), 11.5f, 0); Vue("arriere", new Vector3(-.4f, .45f, -1.15f), new Vector3(0, .115f, -.25f), 18, 0);
        // état d'exemple : système prêt, port 1 en service, port 3 en attente STP
        vo.Regler(VoyantsSwitch.Systeme, VoyantsSwitch.Rythme.Fixe, VoyantsSwitch.Vert); vo.Regler(VoyantsSwitch.Actif, VoyantsSwitch.Rythme.Fixe, VoyantsSwitch.Vert); vo.Regler(VoyantsSwitch.Status, VoyantsSwitch.Rythme.Fixe, VoyantsSwitch.Vert); vo.Regler(VoyantsSwitch.Balise, VoyantsSwitch.Rythme.Fixe, VoyantsSwitch.Bleu); foreach (int n in new[] { 1, 2, 5, 14 }) vo.Regler(VoyantsSwitch.Port(n), VoyantsSwitch.Rythme.Fixe, VoyantsSwitch.Vert); vo.Regler(VoyantsSwitch.Port(3), VoyantsSwitch.Rythme.Fixe, VoyantsSwitch.Orange); vo.Pas(0);
        Vue("voyants_gauche", new Vector3(.25f, .2f, .3f), new Vector3(.165f, .12f, 0), 20, 0); Vue("voyants_ports", new Vector3(-.02f, .19f, .33f), new Vector3(-.06f, .115f, 0), 24, 0);
        // coffret du local : panneau en 2U, switch en 4U, montants avancés d'un cran de 30 mm
        var cof = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipements/04-Coffret-Legrand-Linkeo-646202/Coffret_646202.prefab")); var mt = cof.transform.Find("Montants"); mt.position += Vector3.forward * .03f; float zm = cof.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Montant_G_LOD0").bounds.max.z;
        Vector3 U(int u) => new(0, .0458f + (12 - u) * .04445f + .0002f, zm); p.position = U(4); var pan = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipements/05-Panneau-Legrand-LCS3-033761/Panneau_033761.prefab")); pan.transform.position = U(2);
        float zar = p.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Switch_LOD0").bounds.min.z * 1000 - 4.2f; V("place derrière le switch", zar > 30, $"{zar:F1} mm avant le fond, montants avancés de 30 mm");
        foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.sharedProfile.TryGet<HDShadowSettings>(out var hs) && v.name == "Ombres proches") hs.maxShadowDistance.value = 6; sl.transform.rotation = Quaternion.Euler(45, 150, 0);
        var pf = cof.GetComponent<PorteCoffret>(); pf.Tourner(false); for (float t = 0; t < 4; t += .02f) { pf.Pousser(t < .5f ? 0 : .5f); pf.Pas(.02f); } Vue("coffret", new Vector3(-.55f, .85f, 1.9f), new Vector3(.03f, .37f, .2f), 22, 0);
        foreach (var l in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) l.ForceLOD(-1); EditorSceneManager.SaveScene(scene, D + "/Scene-validation.unity"); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
