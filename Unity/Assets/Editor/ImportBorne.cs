using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Borne Wi-Fi Cisco Catalyst 9115AXI (fiche 33) et serveur Dell PowerEdge R250 (fiche 34).
public static partial class ImportCordon
{
    static void Chercher() { foreach (var (de, vers, motif) in new[] { ("../Textures/", "Textures", "*.png"), ("../Blender/", "Modeles", "*.fbx") }) { string s_ = Path.GetFullPath(de + F.dossier + (vers == "Modeles" ? "/export" : "")), d_ = D + "/" + vers; Directory.CreateDirectory(d_); foreach (var x in Directory.GetFiles(s_, motif)) File.Copy(x, d_ + "/" + Path.GetFileName(x), true); } Directory.CreateDirectory(M); AssetDatabase.Refresh(); }
    static Material Voyant(string n, Color c, float nits) { var a = Mat(n, null, null, null); a.SetColor("_BaseColor", c * .3f); a.SetFloat("_Smoothness", .6f); a.SetColor("_EmissiveColor", c * nits); a.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a); return a; }
    static void Vues(GameObject g, Vector3 tour, params (string nom, Vector3 pos, Vector3 vers, float fov, int lod)[] vs) { var (cam, sl, vol) = Decor(); AssetDatabase.SaveAssets(); sl.transform.rotation = Quaternion.Euler(tour); string f = Path.GetFullPath("../Rendus/" + F.dossier + "/unity-"); foreach (var v in vs) { Forcer(v.lod); cam.nearClipPlane = .01f; cam.transform.SetPositionAndRotation(v.pos, Quaternion.LookRotation(v.vers - v.pos)); cam.fieldOfView = v.fov; Image(cam, f + v.nom + ".png"); } Forcer(-1); EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), D + "/Scene-validation.unity"); }

    public static void BorneWifi()
    {
        F = new Fiche { dossier = "28-Borne-Cisco-C9115AXI" }; const string N = "Borne_C9115AXI"; Chercher(); var op = Mat("Borne_opaque", Tex("borne_couleur", true, true), Tex("borne_masque", false, true), Tex("grain_detail", false, false)); var phy = Phy("Plastique", .35f, .45f, .1f); // hypothèse : frottement usuel
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler(N, N, new[] { op, op }, new[] { .12f, .03f, .002f }); var ma = Decalque("marque_borne", false); ma.SetFloat("_DoubleSidedEnable", 0); HDMaterial.ValidateMaterial(ma); var vo = Voyant("Voyant_borne", new Color(.15f, 1, .3f), 60); // vert : marche normale, aucun client (guide, tableau 2)
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { if (r.name.StartsWith("Deco_")) r.sharedMaterials = new[] { ma }; else if (r.name.StartsWith("Voyant")) r.sharedMaterials = new[] { vo }; else continue; r.shadowCastingMode = ShadowCastingMode.Off; }
        var b = g.GetComponentsInChildren<MeshRenderer>().First(r => r.name == N + "_LOD0").bounds; V("cotes", Mathf.Abs(b.size.x * 1000 - 203) < .2f && Mathf.Abs(b.size.y * 1000 - 203) < .2f && Mathf.Abs(b.size.z * 1000 - 38) < .3f, $"{b.size.x * 1000:F1} × {b.size.y * 1000:F1} × {b.size.z * 1000:F1} mm pour 203 × 203 × 38"); V("face en +Z", b.max.z > .037f && b.min.z > -.001f, $"{b.min.z * 1000:F1} à {b.max.z * 1000:F1} mm");
        Boite(g, new Vector3(0, 0, 21), new Vector3(196, 196, 34), phy); PrefabUtility.SaveAsPrefabAssetAndConnect(g, $"{D}/{N}.prefab", InteractionMode.AutomatedAction); g.transform.position = Vector3.up * .11f; Vues(g, new Vector3(50, 200, 0), ("photo", new(.25f, .32f, .55f), new(0, .11f, .02f), 24, 0), ("dos", new(-.2f, .5f, -.38f), new(0, .13f, 0), 26, 0), ("photo_lod2", new(.25f, .32f, .55f), new(0, .11f, .02f), 24, 2));
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }

    public static void ServeurR250()
    {
        F = new Fiche { dossier = "29-Serveur-Dell-R250" }; const string N = "Serveur_R250"; Chercher(); var op = Mat("Serveur_opaque", Tex("serveur_couleur", true, true), Tex("serveur_masque", false, true), Tex("grain_detail", false, false)); var phy = Phy("Metal", .3f, .4f, .1f);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler(N, N, new[] { op, op }, new[] { .20f, .05f, .003f }); Material D1(string n) { var a = Decalque(n, false); a.SetFloat("_DoubleSidedEnable", 0); HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a); return a; } var gr = D1("grille_serveur"); var ma = D1("marque_serveur"); var vo = Voyant("Voyant_serveur", new Color(.12f, .32f, 1), 90);
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { if (r.name.StartsWith("Deco_grille")) r.sharedMaterials = new[] { gr }; else if (r.name.StartsWith("Deco_")) r.sharedMaterials = new[] { ma }; else if (r.name.StartsWith("Voyant")) r.sharedMaterials = new[] { vo }; else continue; r.shadowCastingMode = ShadowCastingMode.Off; }
        var b = g.GetComponentsInChildren<MeshRenderer>().First(r => r.name == N + "_LOD0").bounds; V("cotes", Mathf.Abs(b.size.x * 1000 - 482) < .1f && Mathf.Abs(b.size.y * 1000 - 42.8f) < .1f && Mathf.Abs(b.size.z * 1000 - 598.64f) < .2f, $"{b.size.x * 1000:F1} × {b.size.y * 1000:F1} × {b.size.z * 1000:F1} mm pour 482 × 42,8 × 598,64"); V("avant en +Z", Mathf.Abs(b.max.z * 1000 - 35.64f) < .1f, $"{b.max.z * 1000:F2} mm pour 35,64");
        Boite(g, new Vector3(0, 22.2f, -267), new Vector3(434, 42.8f, 535), phy); Boite(g, new Vector3(0, 22.2f, 17.8f), new Vector3(482, 42.8f, 35.6f), phy); PrefabUtility.SaveAsPrefabAssetAndConnect(g, $"{D}/{N}.prefab", InteractionMode.AutomatedAction); Vues(g, new Vector3(50, 200, 0), ("photo", new(.42f, .40f, .75f), new(0, .01f, -.12f), 34, 0), ("face", new(-.06f, .06f, .42f), new(-.05f, .02f, 0), 30, 0), ("arriere", new(-.4f, .35f, -1.1f), new(0, .01f, -.4f), 30, 0));
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }

    public static void Onduleur()
    {
        F = new Fiche { dossier = "30-Onduleur-APC-SMT1500RMI2U" }; const string N = "Onduleur_SMT1500"; Chercher(); var op = Mat("Onduleur_opaque", Tex("onduleur_couleur", true, true), Tex("onduleur_masque", false, true), Tex("grain_detail", false, false)); var phy = Phy("Metal", .3f, .4f, .1f);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler(N, N, new[] { op, op }, new[] { .20f, .05f, .003f }); var ma = Decalque("marque_onduleur", false); ma.SetFloat("_DoubleSidedEnable", 0); HDMaterial.ValidateMaterial(ma); EditorUtility.SetDirty(ma);
        var ec = Mat("Ecran_onduleur", null, null, null); ec.SetColor("_BaseColor", new Color(.01f, .012f, .016f)); ec.SetFloat("_Smoothness", .85f); ec.SetTexture("_EmissiveColorMap", Tex("ecran_onduleur", true, false)); ec.SetColor("_EmissiveColor", Color.white * 70); ec.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; HDMaterial.ValidateMaterial(ec); ec.EnableKeyword("_EMISSIVE_COLOR_MAP"); EditorUtility.SetDirty(ec);
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { if (r.name.StartsWith("Deco_")) r.sharedMaterials = new[] { ma }; else if (r.name.StartsWith("Voyant")) r.sharedMaterials = new[] { ec }; else continue; r.shadowCastingMode = ShadowCastingMode.Off; }
        var b = g.GetComponentsInChildren<MeshRenderer>().First(r => r.name == N + "_LOD0").bounds; V("cotes", Mathf.Abs(b.size.x * 1000 - 482.6f) < .1f && Mathf.Abs(b.size.y * 1000 - 86.4f) < .3f && b.size.z * 1000 is > 456.8f and < 468, $"{b.size.x * 1000:F1} × {b.size.y * 1000:F1} × {b.size.z * 1000:F1} mm, connecteurs compris");
        Boite(g, new Vector3(0, 44.5f, -210), new Vector3(432, 86, 420), phy); Boite(g, new Vector3(0, 44.5f, 18), new Vector3(430, 86, 36), phy); PrefabUtility.SaveAsPrefabAssetAndConnect(g, $"{D}/{N}.prefab", InteractionMode.AutomatedAction); Vues(g, new Vector3(50, 200, 0), ("photo", new(.42f, .40f, .85f), new(0, .03f, -.08f), 34, 0), ("face", new(-.14f, .10f, .42f), new(-.13f, .045f, 0), 28, 0), ("arriere", new(-.4f, .35f, -1.0f), new(0, .03f, -.35f), 30, 0));
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }

    static Material Decor1(string n) { var a = Decalque(n, false); a.SetFloat("_DoubleSidedEnable", 0); HDMaterial.ValidateMaterial(a); EditorUtility.SetDirty(a); return a; }
    static Material Lumiere(string n, string image, Color fond, float nits) { var a = Mat(n, null, null, null); a.SetColor("_BaseColor", fond); a.SetFloat("_Smoothness", .7f); a.SetTexture("_EmissiveColorMap", Tex(image, true, false)); a.SetColor("_EmissiveColor", Color.white * nits); a.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; HDMaterial.ValidateMaterial(a); a.EnableKeyword("_EMISSIVE_COLOR_MAP"); EditorUtility.SetDirty(a); return a; }

    public static void Telephone7821()
    {
        F = new Fiche { dossier = "31-Telephone-Cisco-7821" }; const string N = "Telephone_7821"; Chercher(); var op = Mat("Telephone_opaque", Tex("telephone_couleur", true, true), Tex("telephone_masque", false, true), Tex("grain_detail", false, false)); var phy = Phy("Plastique", .35f, .45f, .1f);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler(N, N, new[] { op, op }, new[] { .16f, .045f, .006f }); var to = Decor1("touches_telephone"); var ma = Decor1("marque_telephone"); var ec = Lumiere("Ecran_telephone", "ecran_telephone", new Color(.1f, .11f, .12f), 55); // hypothèse : luminance d'un petit écran rétroéclairé
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { if (r.name.StartsWith("Ecran")) r.sharedMaterials = new[] { ec }; else if (r.name.StartsWith("Deco_touches")) r.sharedMaterials = new[] { to }; else if (r.name.StartsWith("Deco_")) r.sharedMaterials = new[] { ma }; else continue; r.shadowCastingMode = ShadowCastingMode.Off; }
        var b = g.GetComponentsInChildren<MeshRenderer>().First(r => r.name == N + "_LOD0").bounds; V("cotes", Mathf.Abs(b.size.x * 1000 - 239.8f) < .5f && Mathf.Abs(b.min.y) < .0002f && Mathf.Abs(b.size.y * 1000 - 188.6f) < .5f, $"{b.size.x * 1000:F1} × {b.size.y * 1000:F1} × {b.size.z * 1000:F1} mm, cordon et pied compris");
        Boite(g, new Vector3(0, 60, -20), new Vector3(207, 120, 130), phy); PrefabUtility.SaveAsPrefabAssetAndConnect(g, $"{D}/{N}.prefab", InteractionMode.AutomatedAction); Vues(g, new Vector3(50, 200, 0), ("photo", new(.26f, .38f, .56f), new(.012f, .075f, -.02f), 26, 0), ("photo_lod1", new(.26f, .38f, .56f), new(.012f, .075f, -.02f), 26, 1), ("arriere", new(-.3f, .26f, -.56f), new(0, .075f, -.04f), 26, 0));
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }

    public static void PareFeu1010()
    {
        F = new Fiche { dossier = "32-Pare-feu-Cisco-FPR1010" }; const string N = "Pare_feu_FPR1010"; Chercher(); var op = Mat("Parefeu_opaque", Tex("parefeu_couleur", true, true), Tex("parefeu_masque", false, true), Tex("grain_detail", false, false)); var phy = Phy("Metal", .3f, .4f, .1f);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var g = Assembler(N, N, new[] { op, op }, new[] { .16f, .045f, .004f }); var vo = Lumiere("Voyants_parefeu", "voyants_parefeu", new Color(.4f, .43f, .42f), 60); var de = new[] { "ports", "dessus", "face" }.ToDictionary(n => n, n => Decor1(n + "_parefeu")); // une seule fois : Mat efface la matière du même nom
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { if (r.name.StartsWith("Voyants")) r.sharedMaterials = new[] { vo }; else if (r.name.StartsWith("Deco_")) r.sharedMaterials = new[] { de[r.name.Split("_LOD")[0].Substring(5)] }; else continue; r.shadowCastingMode = ShadowCastingMode.Off; }
        var b = g.GetComponentsInChildren<MeshRenderer>().First(r => r.name == N + "_LOD0").bounds; V("cotes", Mathf.Abs(b.size.x * 1000 - 199.4f) < .1f && Mathf.Abs(b.size.y * 1000 - 46.2f) < .1f && Mathf.Abs(b.size.z * 1000 - 205) < .1f, $"{b.size.x * 1000:F1} × {b.size.y * 1000:F1} × {b.size.z * 1000:F1} mm pour 199,4 × 46,2 × 205"); V("matières posées", g.GetComponentsInChildren<MeshRenderer>().All(r => r.sharedMaterials.All(m => m)), "aucune vide");
        Boite(g, new Vector3(0, 23.1f, -112), new Vector3(199, 46, 184), phy); PrefabUtility.SaveAsPrefabAssetAndConnect(g, $"{D}/{N}.prefab", InteractionMode.AutomatedAction); Vues(g, new Vector3(50, 200, 0), ("photo", new(.2f, .24f, .40f), new(0, .01f, -.07f), 30, 0), ("face", new(-.03f, .06f, .3f), new(-.02f, .024f, 0), 30, 0), ("arriere", new(-.26f, .22f, -.58f), new(0, .015f, -.12f), 24, 0));
        Debug.Log("CORDON CONTROLE " + (ok ? "OK" : "ECART")); EditorApplication.Exit(ok ? 0 : 3);
    }

    /// Une borne au plafond de chaque pièce de vie ou de cours, à plus de 60 cm d'un luminaire ; dans les couloirs, une tous les 12 m. Portée et nombre : hypothèse, une étude radio les règle sur un vrai chantier.
    static void PoserBornes(Transform bat, PlanM pl)
    {
        var gr = new GameObject("Bornes").transform; gr.SetParent(bat, false); int n = 0, mal = 0; foreach (var p in pl.pieces.Where(p => p.genre != "tech" && p.nom != "Escalier" && p.nom != "Ascenseur" && p.nom != "Magasin"))
        {
            var lu = pl.luminaires.Where(l => l.etage == p.etage && l.piece == p.nom).ToArray(); int k = Mathf.Max(1, Mathf.RoundToInt((p.x1 - p.x0) / 12)); for (int i = 0; i < k; i++)
            {
                float cx = p.x0 + (p.x1 - p.x0) * (i + .5f) / k, cz = (p.z0 + p.z1) / 2; Vector2 pris = default; float note = float.MaxValue; for (int a = -12; a <= 12; a++) for (int c = -6; c <= 6; c++) { var q = new Vector2(cx + a * .15f, cz + c * .15f); if (q.y < p.z0 + .3f || q.y > p.z1 - .3f || lu.Any(l => Mathf.Max(Mathf.Abs(l.x - q.x), Mathf.Abs(l.z - q.y)) < .5f)) continue; float d = (q - new Vector2(cx, cz)).sqrMagnitude; if (d < note) { note = d; pris = q; } }
                if (note > 1e6f) { mal++; continue; } var t = Mettre(gr, "28-Borne-Cisco-C9115AXI/Borne_C9115AXI", new(pris.x, p.y + p.haut, pris.y), Vector3.down, $"Borne_{p.etage}_{p.nom}_{i}"); n++; foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) { r.receiveGI = ReceiveGI.LightProbes; GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.OccludeeStatic); }
            }
        }
        V("bornes Wi-Fi", mal == 0 && n > 15, $"{n} posées, {mal} sans place");
    }
}
