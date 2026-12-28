using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
#if !CLUB_LEGER
using UnityEngine.Rendering.HighDefinition;
#endif

/// Le poste du technicien : portable d'après le HP ProBook 450 G9, desserte à roulettes, câble console et adaptateur, prêts à poser derrière une baie.
public static partial class ImportCordon
{
#if !CLUB_LEGER
    static Material Simple(string n, Color c, float lisse, float metal, float nits = 0, Texture t = null)
    {
        var a = Mat(n, null, null, null); a.SetColor("_BaseColor", nits > 0 ? c * .3f : c); a.SetFloat("_Smoothness", lisse); a.SetFloat("_Metallic", metal); if (nits > 0) { if (t) a.SetTexture("_EmissiveColorMap", t); a.SetColor("_EmissiveColor", (t ? Color.white : c) * nits); a.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; } HDMaterial.ValidateMaterial(a); if (t) a.EnableKeyword("_EMISSIVE_COLOR_MAP"); EditorUtility.SetDirty(a); return a;
    }
    public static void PosteTechnicien()
    {
        F = new Fiche { dossier = "33-Portable-et-desserte" }; foreach (var (de, vers, motif) in new[] { ("../Textures/", "Textures", "*.png"), ("../Blender/", "Modeles", "*.fbx") }) { string s = Path.GetFullPath(de + F.dossier + (vers == "Modeles" ? "/export" : "")), d = D + "/" + vers; Directory.CreateDirectory(d); foreach (var x in Directory.GetFiles(s, motif)) File.Copy(x, d + "/" + Path.GetFileName(x), true); } Directory.CreateDirectory(M); AssetDatabase.Refresh();
        Color C(float r, float g, float b) => new(r / 255, g / 255, b / 255); var ta = Tex("console_attente", true, false); var tp = Tex("console_prete", true, false);
        var ma = new System.Collections.Generic.Dictionary<string, Material> { ["Alu_portable"] = Simple("Alu_portable", C(190, 192, 196), .55f, .9f), ["Noir_mat"] = Simple("Noir_mat", C(26, 26, 28), .3f, 0), ["Touche"] = Simple("Touche", C(34, 34, 37), .38f, 0), ["Pave"] = Simple("Pave", C(172, 174, 178), .6f, .9f), ["Noir_brillant"] = Simple("Noir_brillant", C(10, 10, 11), .9f, 0), ["Inox"] = Simple("Inox", C(200, 202, 204), .65f, 1), ["Bleu_usb"] = Simple("Bleu_usb", C(20, 84, 176), .5f, 0), ["Gris_desserte"] = Simple("Gris_desserte", C(124, 128, 132), .45f, 0), ["Plateau_desserte"] = Simple("Plateau_desserte", C(196, 198, 196), .5f, 0), ["Galva"] = Simple("Galva", C(186, 188, 190), .55f, .9f), ["Led_blanche"] = Simple("Led_blanche", Color.white, .5f, 0, 200), ["Dalle_portable"] = Simple("Dalle_portable", Color.white, .6f, 0, 160, ta) };
        GameObject Poser(string f, Transform p) { string c = $"{D}/Modeles/{f}.fbx"; var i = (ModelImporter)AssetImporter.GetAtPath(c); i.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; i.importAnimation = i.importCameras = i.importLights = false; i.importNormals = ModelImporterNormals.Import; i.importTangents = ModelImporterTangents.CalculateMikk; i.SaveAndReimport(); var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(c)); PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); g.name = f; g.transform.SetParent(p, false); int inc = 0; foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { r.sharedMaterials = r.sharedMaterials.Select(m => { if (m && ma.TryGetValue(m.name.Split('.')[0], out var q)) return q; inc++; return ma["Noir_mat"]; }).ToArray(); r.receiveGI = ReceiveGI.LightProbes; } V("matières " + f, inc == 0, inc + " inconnues"); return g; }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var o = new GameObject("Poste_technicien"); var t = o.AddComponent<Technicien>(); var de_ = Poser("Desserte", o.transform); var po = Poser("Portable", o.transform); po.transform.localPosition = new(-.08f, .95f, 0); t.portable = po.transform; t.dalle = po.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Dalle"); t.dalle.shadowCastingMode = ShadowCastingMode.Off; t.attente = ta; t.pret = tp;
        var b = po.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Base").bounds; V("portable", Mathf.Abs(b.size.x - .3594f) < .001f && Mathf.Abs(b.size.z - .2339f) < .004f && b.max.z > -.01f && b.min.z < -.22f, $"{b.size.x * 1000:F1} x {b.size.z * 1000:F1} mm, clavier côté utilisateur"); var ec = t.dalle.bounds; V("écran vers l'utilisateur", ec.center.z > -.01f && ec.min.y > .96f, $"au centre {ec.center}");
        void Bo(Transform p, Vector3 c, Vector3 s) { var x = p.gameObject.AddComponent<BoxCollider>(); x.center = c; x.size = s; }
        Bo(de_.transform, new(0, .9375f, 0), new(.60f, .025f, .45f)); Bo(de_.transform, new(0, .309f, 0), new(.57f, .018f, .42f)); foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Bo(de_.transform, new(i * .27f, .47f, k * .195f), new(.03f, .92f, .03f));
        Bo(po.transform, new(-.0125f, .0085f, -.117f), new(.334f, .013f, .234f)); /* le flanc droit reste libre : la fiche USB y entre */ { var e = new GameObject("Ecran_collision").transform; e.SetParent(po.transform, false); e.localPosition = new(0, .0165f, .0012f); e.localRotation = Quaternion.Euler(20, 0, 0); Bo(e, new(0, .117f, .0025f), new(.359f, .226f, .006f)); }
        CableSouple Cab(string n) { var c = ((GameObject)PrefabUtility.InstantiatePrefab(Pre("08-Console-serie/" + n), o.transform)).GetComponent<CableSouple>(); c.name = n; return c; } t.console = Cab("Cable_console"); t.adaptateur = Cab("Adaptateur_USB_serie"); PrefabUtility.SaveAsPrefabAsset(o, D + "/Poste_technicien.prefab"); AssetDatabase.SaveAssets(); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
#endif
}
