using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Baie APC NetShelter SX AR3100 42U (fiche 31) : matières, tôle perforée, portes, collisions, contrôles et rendus. Origine au sol, avant vers +Z.
public static partial class ImportCordon
{
    const float BAIE_U1 = .085f, BAIE_AV = .444f, BAIE_AR = -.2926f, U19 = .04445f;
    public static void BaieAR3100()
    {
        F = new Fiche { dossier = "26-Baie-APC-AR3100" }; const string N = "Baie_AR3100"; foreach (var (de, vers, motif) in new[] { ("../Textures/", "Textures", "*.png"), ("../Blender/", "Modeles", "*.fbx") }) { string s_ = Path.GetFullPath(de + F.dossier + (vers == "Modeles" ? "/export" : "")), d_ = D + "/" + vers; Directory.CreateDirectory(d_); foreach (var x in Directory.GetFiles(s_, motif)) File.Copy(x, d_ + "/" + Path.GetFileName(x), true); } Directory.CreateDirectory(M); AssetDatabase.Refresh();
        var op = Mat("Baie_opaque", Tex("baie_couleur", true, true), Tex("baie_masque", false, true), Tex("grain_detail", false, false)); string cp = M + "Acier_peint.physicMaterial"; AssetDatabase.DeleteAsset(cp); var phy = new PhysicsMaterial("Acier_peint") { dynamicFriction = .35f, staticFriction = .45f, bounciness = .1f }; AssetDatabase.CreateAsset(phy, cp);
        var pt = Tex("perforation", true, false); { var i = (TextureImporter)AssetImporter.GetAtPath(T + "perforation.png"); i.alphaIsTransparency = true; i.mipMapsPreserveCoverage = true; i.alphaTestReferenceValue = .5f; i.SaveAndReimport(); }
        var pe = Mat("Perforation", null, null, null); pe.SetTexture("_BaseColorMap", pt); pe.SetFloat("_Smoothness", .35f); pe.SetFloat("_AlphaCutoffEnable", 1); pe.SetFloat("_AlphaCutoff", .5f); HDMaterial.ValidateMaterial(pe); EditorUtility.SetDirty(pe); var nu = Decalque("Numeros", false); var pl = Decalque("Plaque", false); pl.SetFloat("_DoubleSidedEnable", 0); HDMaterial.ValidateMaterial(pl); EditorUtility.SetDirty(pl); /* la marque ne se lit pas par derrière */
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler(N, N, new[] { op }, new[] { .55f, .16f, .01f }); var rs = g.GetComponentsInChildren<MeshRenderer>();
        foreach (var r in rs) { if (r.name.StartsWith("Perfo") && !r.name.EndsWith("LOD2")) r.sharedMaterials = new[] { pe }; if (r.name.StartsWith("Numeros")) { r.sharedMaterials = new[] { nu }; r.shadowCastingMode = ShadowCastingMode.Off; } if (r.name.StartsWith("Plaque")) { r.sharedMaterials = new[] { pl }; r.shadowCastingMode = ShadowCastingMode.Off; } }
        var b = rs.First(r => r.name == "Caisse_LOD0").bounds; foreach (var r in rs.Where(r => r.name.EndsWith("LOD0"))) b.Encapsulate(r.bounds); V("encombrement", Mathf.Abs(b.size.x - .6f) < .0015f && Mathf.Abs(b.size.y - 1.991f) < .001f && Mathf.Abs(b.size.z - 1.07f) < .004f && Mathf.Abs(b.min.y) < .001f, $"{b.size.x * 1000:F1} x {b.size.y * 1000:F1} x {b.size.z * 1000:F1} mm pour 600 x 1991 x 1070");
        var mo = rs.First(r => r.name == "Montants_LOD0").bounds; V("montants", Mathf.Abs(mo.max.z - BAIE_AV) < .001f && Mathf.Abs(mo.min.z + .442f) < .002f, $"avant {mo.max.z * 1000:F1} mm pour 444"); V("avant en +Z", rs.First(r => r.name == "Plaque_LOD0").bounds.center.z > .5f, "plaque de marque côté +Z");
        foreach (int s in new[] { -1, 1 }) { Boite(g, new(s * 292, 995, 0), new(16, 1910, 1010), phy); foreach (int k in new[] { -1, 1 }) Boite(g, new(s * 265, 1007, k * 480), new(38, 1935, 50), phy); foreach (float z in new[] { BAIE_AV * 1000 - 1, BAIE_AR * 1000 + 1 }) Boite(g, new(s * 234, 1018, z), new(18, 1867, 2), phy); }
        Boite(g, new(0, 1983, 0), new(600, 16, 1015), phy); foreach (int k in new[] { -1, 1 }) Boite(g, new(0, 62, k * 482), new(492, 45, 45), phy); foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Boite(g, new(s * 240, 20, k * 450), new(60, 40, 90), phy);
        var portes = g.AddComponent<PorteBattante>(); portes.inertie = 1.4f; portes.frottement = .5f; portes.amorti = 1; portes.ouvertureMax = 120; var va = new List<PorteBattante.Vantail>(); // hypothèse : porte d'environ 12 kg
        foreach (var (nom, x, z, sens, larg, noms) in new[] { ("Axe_avant", .292f, .508f, 1, 590f, new[] { "Porte_avant", "Perfo_avant", "Plaque" }), ("Axe_arriere_1", .292f, -.513f, -1, 292f, new[] { "Porte_arriere_gauche", "Perfo_arriere_gauche" }), ("Axe_arriere_2", -.292f, -.513f, 1, 292f, new[] { "Porte_arriere_droite", "Perfo_arriere_droite" }) })
        {
            var ax = new GameObject(nom).transform; ax.SetParent(g.transform, false); ax.localPosition = new(x, 0, z); foreach (var r in rs.Where(r => noms.Any(n => r.name.StartsWith(n)))) r.transform.SetParent(ax, true);
            Boite(ax.gameObject, new(-Mathf.Sign(x) * (larg / 2 - 6), 1014, z > 0 ? 14 : -11), new(larg, 1937, z > 0 ? 24 : 22), phy); var rb = ax.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.mass = z > 0 ? 12 : 6; va.Add(new PorteBattante.Vantail { axe = ax, sens = sens });
        }
        portes.vantaux = va.ToArray(); var pre = PrefabUtility.SaveAsPrefabAsset(g, $"{D}/{N}.prefab"); Object.DestroyImmediate(g);
        var p = ((GameObject)PrefabUtility.InstantiatePrefab(pre)).transform; var pb = p.GetComponent<PorteBattante>(); Garnir(p, "Repartiteur"); Physics.SyncTransforms();
        for (int i = 0; i < 3; i++) { pb.Placer(i, 100); Physics.SyncTransforms(); var c = pb.vantaux[i].axe.GetComponentsInChildren<MeshRenderer>().First(r => r.name.StartsWith("Porte") && r.name.EndsWith("LOD0")).bounds; V("ouverture " + i, i == 0 ? c.max.z > 1.05f : c.min.z < -.78f, $"de {c.min.z:F2} à {c.max.z:F2} m"); pb.Placer(i, 0); }
        var (cam, sl, vs) = Decor(); AssetDatabase.SaveAssets(); string f = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-"); Directory.CreateDirectory(Path.GetDirectoryName(f)); sl.transform.rotation = Quaternion.Euler(40, 160, 0); foreach (var v in vs ? new[] { vs } : new Volume[0]) { } foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.sharedProfile && v.sharedProfile.TryGet(out HDShadowSettings sh)) sh.maxShadowDistance.value = 8;
        void Vue(string nom, Vector3 pos, Vector3 vers, float fov, int lod) { foreach (var l in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) l.ForceLOD(lod); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; Image(cam, f + nom + ".png"); }
        Vector3 ph = new(1.6f, 1.7f, 3.2f), m0 = new(0, 1, 0); Vue("photo", ph, m0, 40, 0); Vue("photo_lod1", ph, m0, 40, 1); Vue("photo_lod2", ph, m0, 40, 2); pb.Placer(0, 105); Vue("ouverte", new(.2f, 1.6f, 3.1f), m0, 42, 0); Vue("garnie", new(-.35f, 1.75f, 1.35f), new(0, 1.65f, .44f), 38, 0); pb.Placer(1, 100); pb.Placer(2, 100); sl.transform.rotation = Quaternion.Euler(40, -20, 0); Vue("arriere", new(-1.2f, 1.7f, -3.1f), m0, 42, 0);
        foreach (var l in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) l.ForceLOD(-1); EditorSceneManager.SaveScene(scene, D + "/Scene-validation.unity"); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }

    /// Pose dans une baie les appareils 19 pouces déjà modélisés. U compté depuis le bas.
    static int Garnir(Transform baie, string genre)
    {
        const string PA = "05-Panneau-Legrand-LCS3-033761/Panneau_033761", SW = "06-Switch-Cisco-C9200L-24T-4G/Switch_C9200L-24T-4G", RO = "25-Routeur-Cisco-ISR4331/Routeur_ISR4331", BP = "07-Bandeau-Legrand-LCS3-646822/Bandeau_646822", PF = "12-Passe-fils-Legrand-646520/Passe_fils_646520", ON = "30-Onduleur-APC-SMT1500RMI2U/Onduleur_SMT1500", SV = "29-Serveur-Dell-R250/Serveur_R250";
        (int u, string p)[] plan = genre switch
        {
            "Labo" => new[] { (40, PA), (39, PF), (38, SW), (37, PF), (36, SW), (34, RO), (32, RO), (30, RO), (2, BP) },
            "Operateurs" => new[] { (40, PA), (39, PF), (38, RO), (36, RO), (3, ON), (2, BP) },
            "Coeur" => new[] { (41, PA), (40, PF), (39, PA), (38, PF), (37, SW), (35, SW), (33, RO), (31, RO), (3, ON), (2, BP) },
            "Serveurs" => new[] { (41, PA), (40, PF), (39, SW) }.Concat(new[] { 37, 36, 35, 34, 32, 31, 30, 29, 27, 26, 25, 24, 22, 21, 20, 19, 17, 16, 15, 14, 12, 11, 10, 9 }.Select(u => (u, SV))).Concat(new[] { (3, ON), (2, BP) }).ToArray(),
            _ => new[] { (41, PA), (40, PF), (39, SW), (38, PF), (37, PA), (36, PF), (35, SW), (3, ON), (2, BP) }
        };
        int n = 0; foreach (var (u, p) in plan) { var a = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipements/" + p + ".prefab"); if (!a) { V("appareil", false, p); continue; } var t = ((GameObject)PrefabUtility.InstantiatePrefab(a)).transform; t.name = $"U{u:00}_{a.name}"; t.SetParent(baie, false); t.localPosition = new(0, BAIE_U1 + (u - 1) * U19, BAIE_AV + (p == PF ? .001f : 0)); foreach (var rb in t.GetComponentsInChildren<Rigidbody>()) rb.isKinematic = true; if (p == RO && genre is "Labo" or "Coeur" && t.name.Contains("Routeur")) MonterSfp(t); n++; }
        if (genre == "Operateurs") { var a = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipements/32-Pare-feu-Cisco-FPR1010/Pare_feu_FPR1010.prefab"); var t = ((GameObject)PrefabUtility.InstantiatePrefab(a)).transform; t.name = "Pare_feu"; t.SetParent(baie, false); t.localPosition = new(0, BAIE_U1 + 2 * U19 + .0885f, BAIE_AV - .02f); n++; } // posé sur l'onduleur
        return n;
    }
}
