using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Coffret Legrand Linkeo 6 462 02 (fiche 07) : préfabriqué, porte, verrou, montants réglables, contrôles et rendus.
public static partial class ImportCordon
{
    static Material Decalque(string n, bool metal)
    {
        var a = Mat(n, null, null, null); var t = Tex(n.ToLower(), true, false); a.SetTexture("_BaseColorMap", t); a.SetFloat("_Smoothness", .35f); a.SetFloat("_AlphaCutoffEnable", 1); a.SetFloat("_AlphaCutoff", .5f); a.SetFloat("_DoubleSidedEnable", 1); HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a); return a;
    }

    public static void Coffret646202()
    {
        F = new Fiche { dossier = "04-Coffret-Legrand-Linkeo-646202" }; const string N = "Coffret_646202"; AssetDatabase.Refresh();
        var op = Mat("Coffret_opaque", Tex("coffret_couleur", true, true), Tex("coffret_masque", false, true), Tex("grain_detail", false, false)); var pc = Verre("Verre", new Color(.80f, .92f, .87f, .03f), .96f);
        AssetDatabase.DeleteAsset(M + "Acier_peint.physicMaterial"); var phy = new PhysicsMaterial("Acier_peint") { dynamicFriction = .35f, staticFriction = .45f, bounciness = .1f }; AssetDatabase.CreateAsset(phy, M + "Acier_peint.physicMaterial"); // hypothèse : frottement usuel
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler(N, N, new[] { op, pc }, new[] { .30f, .08f, .005f }); var rs = g.GetComponentsInChildren<MeshRenderer>();
        foreach (var n in new[] { "Logo", "Serigraphie", "Reperes" }) { var dq = Decalque(n, false); foreach (var r in rs.Where(r => r.name.StartsWith(n))) { r.sharedMaterials = new[] { dq }; r.shadowCastingMode = ShadowCastingMode.Off; } }
        // x Unity = -x vu de face ; z = 452 - profondeur
        Transform Noeud(string n, Vector3 mm, Transform parent, params string[] pieces) { var t = new GameObject(n).transform; t.SetParent(parent, false); t.position = mm * .001f; foreach (var r in rs.Where(r => pieces.Any(p => r.name.StartsWith(p + "_LOD")))) r.transform.SetParent(t, true); return t; }
        const float xp = -(37 - 302.5f), xs = -(526 - 302.5f); var porte = Noeud("Porte", new Vector3(xp, 0, 452 - 9.6f), g.transform, "Porte_verre", "Porte_ferrures", "Serigraphie"); var came = Noeud("Came", new Vector3(xs, 312.5f, 452), porte, "Came"); var cle = Noeud("Cle", new Vector3(xs, 312.5f, 452), porte, "Cle"); var mt = Noeud("Montants", new Vector3(0, 0, 452 - 120.8f), g.transform, "Montant_G", "Montant_D", "Reperes_G", "Reperes_D");
        Bounds B(string n) { var l = rs.Where(r => r.name == n + "_LOD0").Select(r => r.bounds).ToArray(); return l[0]; }
        var b = B("Coffret"); V("cote hauteur", Mathf.Abs(b.size.y * 1000 - 625) < .1f, $"{b.size.y * 1000:F2} mm pour 625"); V("cote largeur", Mathf.Abs(b.size.x * 1000 - 607.9f) < .1f, $"{b.size.x * 1000:F2} mm pour 605 et têtes de vis"); V("façade en +Z", Mathf.Abs(b.min.z) < .0002f && b.max.z > .45f, $"de {b.min.z * 1000:F2} à {b.max.z * 1000:F2} mm");
        V("sous porte", Mathf.Abs((B("Porte_verre").min.z - B("Montant_G").max.z) * 1000 - 109) < .3f, $"{(B("Porte_verre").min.z - B("Montant_G").max.z) * 1000:F2} mm pour 109");
        void Bo(GameObject o, float x, float y, float z, float l, float h, float p) => Boite(o, new Vector3(x, y, z) - o.transform.position * 1000, new Vector3(l, h, p), phy);
        foreach (var (opn, y) in new[] { ("Opercule_haut", 624f), ("Opercule_bas", 1f) }) { var no = Noeud(opn, new Vector3(0, y, 73), g.transform, opn); float yc = y < 9 ? -2 : 627; Bo(no.gameObject, 0, yc, 73, 300, 8, 50); Bo(g, 0, yc, 24, 605, 8, 48); Bo(g, 0, yc, 275, 605, 8, 354); foreach (int s in new[] { -1, 1 }) Bo(g, s * 226.25f, yc, 73, 152.5f, 8, 50); /* 8 mm vers le dehors : un câble ne traverse pas la tôle */ } /* opercules défonçables, entrée de 300 x 50 */ Bo(g, 304.5f, 312.5f, 226, 8, 621, 452); Bo(g, -304.5f, 312.5f, 226, 8, 621, 452); Bo(g, 0, 312.5f, 2.2f, 601, 621, 4.4f); Bo(g, 0, 607.5f, 441, 601, 33, 17); Bo(g, 0, 17.5f, 441, 601, 33, 17); Bo(g, 290.5f, 312.5f, 442, 24, 555, 17); Bo(g, -290.5f, 312.5f, 442, 24, 555, 17);
        foreach (int s in new[] { -1, 1 }) { Bo(g, s * 264, 44, 225, 75, 20, 406); Bo(g, s * 264, 581, 225, 75, 20, 406); Bo(mt.gameObject, s * 243.2f, 312.5f, 330.2f, 36.5f, 553, 2); Bo(mt.gameObject, s * 230, 312.5f, 305, 10, 510, 49); }
        Bo(porte.gameObject, -(29 + 573.6f) / 2 + 302.5f, 312.4f, 442.4f, 544.6f, 545.6f, 4.2f); var rb = porte.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.mass = 3.3f;
        V("parois", g.GetComponentsInChildren<BoxCollider>().Length == 26, $"{g.GetComponentsInChildren<BoxCollider>().Length} boîtes de collision pour 26");
        var pf = g.AddComponent<PorteCoffret>(); pf.porte = porte; pf.came = came; pf.cle = cle; var pre = PrefabUtility.SaveAsPrefabAsset(g, $"{D}/{N}.prefab"); Object.DestroyImmediate(g);

        var c = ((GameObject)PrefabUtility.InstantiatePrefab(pre)).transform; pf = c.GetComponent<PorteCoffret>(); const float dt = .02f; void Tenir(float nm, float sec) { for (float t = 0; t < sec; t += dt) { pf.Pousser(nm); pf.Pas(dt); } }
        Tenir(5, 1); V("porte verrouillée", pf.Angle == 0, $"angle {pf.Angle:F1}° sous 5 N·m"); V("clé tournée", pf.Tourner(false), "déverrouillée"); Tenir(0, .5f); V("came", Mathf.Abs(pf.Came - 90) < .1f, $"{pf.Came:F0}°"); Tenir(.5f, 3); V("ouverture", Mathf.Abs(pf.Angle - 115) < 1, $"{pf.Angle:F1}° pour 115");
        Physics.SyncTransforms(); var vb = c.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Porte_verre_LOD0").bounds; float B_ = (302.5f + vb.max.x * 1000); V("cote B, porte à 115°", Mathf.Abs(B_ - 795) < 2.5f, $"{B_:F1} mm pour 795"); V("verrou porte ouverte", !pf.Tourner(true), "refusé"); 
        Tenir(-.5f, 3); V("fermeture", pf.Fermee, $"{pf.Angle:F1}°"); pf.Tourner(true); Tenir(0, .5f); V("clé retirée", pf.Prendre() && !pf.Tourner(false), "plus de déverrouillage sans clé"); pf.clePresente = true;

        var (cam, sl, vs) = Decor(); foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.sharedProfile.TryGet<HDShadowSettings>(out var hs) && v.name == "Ombres proches") hs.maxShadowDistance.value = 6; sl.transform.rotation = Quaternion.Euler(45, 150, 0);
        AssetDatabase.SaveAssets(); string o = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-"); Vector3 m = new(0, .31f, .22f);
        void Vue(string nom, Vector3 pos, Vector3 vers, float fov, int lod) { c.GetComponent<LODGroup>().ForceLOD(lod); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vers - pos)); cam.fieldOfView = fov; Image(cam, o + nom + ".png"); }
        Tenir(0, .02f); Vector3 ph = new(.95f, 1.35f, 2.9f); Vue("photo", ph, m, 17, 0); Vue("photo_lod1", ph, m, 17, 1); Vue("photo_lod2", ph, m, 17, 2); Vue("face", new Vector3(0, .31f, 3), new Vector3(0, .31f, 0), 15, 0); vs.enabled = true; sl.intensity *= .3f; Vue("studio", ph, m, 17, 0); vs.enabled = false; sl.intensity /= .3f;
        pf.Tourner(false); Tenir(0, .5f); Tenir(.5f, 3); Vue("ouvert", new Vector3(-.9f, 1.0f, 2.5f), new Vector3(.12f, .3f, .2f), 24, 0); Vue("montant", new Vector3(-.02f, .5f, 1.0f), new Vector3(-.24f, .42f, .33f), 22, 0);
        c.GetComponent<LODGroup>().ForceLOD(-1); EditorSceneManager.SaveScene(scene, D + "/Scene-validation.unity"); Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }
}
