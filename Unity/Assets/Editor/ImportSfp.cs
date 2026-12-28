using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// Module SFP cuivre 1000BASE-T GLC-T (fiche 32) : il donne une prise RJ45 au port GE 0/0/2 du routeur.
public static partial class ImportCordon
{
    public static void ModuleSfp()
    {
        F = new Fiche { dossier = "27-Module-SFP-GLC-T" }; const string N = "Module_GLC_T"; foreach (var (de, vers, motif) in new[] { ("../Textures/", "Textures", "*.png"), ("../Blender/", "Modeles", "*.fbx") }) { string s_ = Path.GetFullPath(de + F.dossier + (vers == "Modeles" ? "/export" : "")), d_ = D + "/" + vers; Directory.CreateDirectory(d_); foreach (var x in Directory.GetFiles(s_, motif)) File.Copy(x, d_ + "/" + Path.GetFileName(x), true); } Directory.CreateDirectory(M); AssetDatabase.Refresh();
        var op = Mat("Sfp_opaque", Tex("sfp_couleur", true, true), Tex("sfp_masque", false, true), Tex("grain_detail", false, false)); var phy = Phy("Metal", .3f, .4f, .1f); // hypothèse : frottement usuel
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler(N, N, new[] { op, op }, new[] { .08f, .02f, .002f }); var et = Decalque("etiquette_sfp", false); foreach (var r in g.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Deco_"))) { r.sharedMaterials = new[] { et }; r.shadowCastingMode = ShadowCastingMode.Off; }
        var b = g.GetComponentsInChildren<MeshRenderer>().First(r => r.name == N + "_LOD0").bounds; V("cote hauteur", Mathf.Abs(b.size.y * 1000 - 14) < .05f, $"{b.size.y * 1000:F2} mm pour 14"); V("cote longueur", Mathf.Abs(b.min.z * 1000 + 47) < .05f && b.max.z * 1000 is > 21 and < 23, $"de {b.min.z * 1000:F2} à {b.max.z * 1000:F2} mm ; corps de 47, port et anse devant");
        var po = new GameObject("GE2").transform; po.SetParent(g.transform, false); po.localPosition = new Vector3(0, 1.715f, 13.07f) * .001f; po.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up); po.gameObject.AddComponent<PortRJ45>();
        void Bo(float x0, float x1, float y0, float y1, float z0, float z1) => Boite(g, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), phy);
        Bo(-6.7f, 6.7f, -2.8f, 1.4f, .1f, 21); Bo(-6.7f, 6.7f, 0, 8.5f, -14, 0); foreach (int s in new[] { -1, 1 }) { Bo(Mathf.Min(s * 6, s * 6.7f), Mathf.Max(s * 6, s * 6.7f), 1.4f, 8.5f, .1f, 21); Bo(Mathf.Min(s * 3.3f, s * 6.7f), Mathf.Max(s * 3.3f, s * 6.7f), 8.6f, 11.2f, .1f, 21); }
        var pre = PrefabUtility.SaveAsPrefabAsset(g, $"{D}/{N}.prefab"); Object.DestroyImmediate(g); var ro = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipements/25-Routeur-Cisco-ISR4331/Routeur_ISR4331.prefab")); ro.transform.position = Vector3.up * .1f; var m = MonterSfp(ro.transform); V("monté dans le routeur", m.GetComponentInChildren<PortRJ45>().name == "GE2", $"port en {m.GetComponentInChildren<PortRJ45>().transform.position * 1000:F1}");
        var p = ((GameObject)PrefabUtility.InstantiatePrefab(pre)).transform; p.position = new Vector3(0, .0028f, .6f); var (cam, sl, vs) = Decor(); AssetDatabase.SaveAssets(); string f = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-"); sl.transform.rotation = Quaternion.Euler(50, 145, 0);
        void Vue(string nom, Vector3 pos, Vector3 vers, float fov, int lod) { Forcer(lod); cam.nearClipPlane = .01f; cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; Image(cam, f + nom + ".png"); }
        for (int k = 0; k < 3; k++) Vue("photo" + (k == 0 ? "" : "_lod" + k), p.position + new Vector3(.11f, .10f, .16f), p.position + new Vector3(0, .004f, -.01f), 22, k); Vue("routeur", new Vector3(.27f, .19f, .24f), new Vector3(.19f, .122f, 0), 18, 0);
        Forcer(-1); EditorSceneManager.SaveScene(scene, D + "/Scene-validation.unity"); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
    /// Module enfoncé dans la cage du bas, GE 0/0/2, retourné comme sur les cages superposées. Place vérifiée dans Blender : 0 contact.
    static Transform MonterSfp(Transform routeur) { var t = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipements/27-Module-SFP-GLC-T/Module_GLC_T.prefab"))).transform; t.name = "Module_SFP_GE2"; t.SetParent(routeur, false); t.localPosition = new Vector3(184.691f, 18.742f, 5.05f) * .001f; t.localRotation = Quaternion.Euler(0, 0, 180); return t; }
}
