using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// Double prise Legrand Mosaic 0 765 46 (fiche 11) : matières, préfabriqué, ports, contrôles et rendus.
public static partial class ImportCordon
{
    static Material Verre(string n, Color c, float lisse)
    {
        var pc = Mat(n, null, null, null); HDMaterial.SetSurfaceType(pc, true); pc.SetColor("_BaseColor", c); pc.SetFloat("_Smoothness", lisse); pc.SetFloat("_EnableBlendModePreserveSpecularLighting", 1); pc.SetFloat("_TransparentBackfaceEnable", 0); HDMaterial.ValidateMaterial(pc); pc.SetShaderPassEnabled("ShadowCaster", false); EditorUtility.SetDirty(pc); return pc;
    }

    public static void Prise076546()
    {
        F = new Fiche { dossier = "03-Prise-Legrand-Mosaic-076546" }; const string N = "Prise_076546"; AssetDatabase.Refresh();
        var grain = Tex("grain_detail", false, false); var op = Mat("Prise_opaque", Tex("prise_couleur", true, true), Tex("prise_masque", false, true), grain); var pc = Verre("Polycarbonate", new Color(.92f, .97f, .95f, .02f), .93f); var pl = Tex("etiquettes_couleur", true, false);
        AssetDatabase.DeleteAsset(M + "ABS.physicMaterial"); var phy = new PhysicsMaterial("ABS") { dynamicFriction = .35f, staticFriction = .45f, bounciness = .05f }; AssetDatabase.CreateAsset(phy, M + "ABS.physicMaterial"); // hypothèse : frottement usuel d'un plastique
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler(N, "Prise_076546", new[] { op, pc }, new[] { .10f, .02f, .003f });
        Bounds B(string n) => g.GetComponentsInChildren<MeshRenderer>().First(r => r.name == n).bounds; var b = B("Prise_LOD0");
        V("cote hauteur de face", Mathf.Abs(B("Prise_LOD2").size.y * 1000 - 45) < .02f, $"{B("Prise_LOD2").size.y * 1000:F3} mm pour 45"); V("cote largeur de face", Mathf.Abs(B("Prise_LOD2").size.x * 1000 - 106.3f) < .02f, $"{B("Prise_LOD2").size.x * 1000:F3} mm pour 106,3");
        V("façade en +Z", Mathf.Abs(b.max.z * 1000 - 1.5f) < .1f && Mathf.Abs(b.min.z * 1000 + 36) < .2f, $"de {b.min.z * 1000:F2} à {b.max.z * 1000:F2} mm");
        for (int i = 0; i < 2; i++) // G = port de gauche vu de face, donc x positif dans Unity
        {
            string c = i == 0 ? "G" : "D"; float x = i == 0 ? 17.6f : -17.6f; var et = Mat("Etiquette_" + c, pl, null, null); et.SetFloat("_Smoothness", .25f); et.SetTexture("_MaskMap", null); int k = 6 + i; et.SetTextureScale("_BaseColorMap", new Vector2(.25f, .125f)); et.SetTextureOffset("_BaseColorMap", new Vector2(k % 4 * .25f, 1 - (k / 4 + 1) * .125f)); HDMaterial.ValidateMaterial(et); EditorUtility.SetDirty(et);
            g.GetComponentsInChildren<MeshRenderer>().First(r => r.name.StartsWith("Etiquette_" + c)).sharedMaterials = new[] { et };
            var vo = new GameObject("Volet_" + c).transform; vo.SetParent(g.transform, false); foreach (var r in g.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Volet_" + c))) r.transform.SetParent(vo, true);
            V("place du volet " + c, Mathf.Abs(B("Volet_" + c + "_LOD0").center.x * 1000 - x) < .05f, $"x={B("Volet_" + c + "_LOD0").center.x * 1000:F2} mm pour {x:F2}");
            var po = new GameObject("Port_" + c); po.transform.SetParent(g.transform, false); po.transform.localPosition = new Vector3(x, 22.5f - 27.6f - .115f, -11.93f) * .001f; po.transform.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.down); po.AddComponent<PortRJ45>().volet = vo;
            Boite(g, new Vector3(x, 10.75f, -5.5f), new Vector3(13.9f, 23.5f, 11), phy); Boite(g, new Vector3(x, -21, -5.5f), new Vector3(13.9f, 3, 11), phy); Boite(g, new Vector3(x, -4, -24.2f), new Vector3(19.2f, 21, 23.4f), phy);
        }
        Boite(g, new Vector3(38.85f, 0, -5.5f), new Vector3(28.6f, 45, 11), phy); Boite(g, new Vector3(-38.85f, 0, -5.5f), new Vector3(28.6f, 45, 11), phy); Boite(g, new Vector3(0, 0, -5.5f), new Vector3(21.3f, 45, 11), phy);
        var pre = PrefabUtility.SaveAsPrefabAsset(g, $"{D}/{N}.prefab"); Object.DestroyImmediate(g);
        var p = ((GameObject)PrefabUtility.InstantiatePrefab(pre)).transform; p.position = new Vector3(0, .0225f, 0); V("ports", p.GetComponentsInChildren<PortRJ45>().Length == 2, "2 ports");
        var (cam, sl, vs) = Decor(); AssetDatabase.SaveAssets(); string o = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-");
        void Vue(string nom, Vector3 pos, Vector3 vers, float fov, int lod) { p.GetComponent<LODGroup>().ForceLOD(lod); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; Image(cam, o + nom + ".png"); }
        sl.transform.rotation = Quaternion.Euler(50, 145, 0); Vector3 m = p.position; Vue("face", m + new Vector3(0, 0, .4f), m, 9, 0); Vue("trois_quarts", m + new Vector3(.2f, .16f, .32f), m, 11, 0); Vue("trois_quarts_lod1", m + new Vector3(.2f, .16f, .32f), m, 11, 1); Vue("dos", m + new Vector3(-.2f, .16f, -.32f), m, 13, 0);
        foreach (var q in p.GetComponentsInChildren<PortRJ45>()) q.Lever(1); Vue("volets_leves", m + new Vector3(.06f, .03f, .25f), m, 14, 0); foreach (var q in p.GetComponentsInChildren<PortRJ45>()) q.Lever(0);
        Vue("echelle_jeu_lod2", m + new Vector3(.4f, .5f, 1.4f), m, 12, 2); vs.enabled = true; sl.intensity *= .3f; Vue("studio", m + new Vector3(.2f, .16f, .32f), m, 11, 0); vs.enabled = false; sl.intensity /= .3f; p.GetComponent<LODGroup>().ForceLOD(-1);
        EditorSceneManager.SaveScene(scene, D + "/Scene-validation.unity"); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
